using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AdlibComposer.Formats;

namespace AdlibComposer.Player;

/// <summary>hoot 목록의 한 단계: 맨 위 (제작사들) → 제작사 (장비들) → 장비 (게임들) → 게임 (곡들).</summary>
public enum HootLevel { Root, Maker, Machine, Game }

/// <summary>hoot 목록 트리의 한 곳 (<see cref="HootCatalog.Entries"/>로 그 아래 줄).</summary>
public sealed class HootNode
{
    public HootLevel Level { get; set; }
    public string Maker { get; set; } = "";
    public string Machine { get; set; } = "";
    /// <summary>게임 단계의 게임.</summary>
    public HootGame Game { get; set; }
    /// <summary>이 곳 아래의 게임 모두.</summary>
    public List<HootGame> Games { get; set; } = new List<HootGame>();
}

/// <summary>hoot 게임의 곡 하나 (목록 줄의 <see cref="FolderEntry.Tag"/>): 곡 번호 = 곡 목록에서 효과음 범위를 뺀 차례.</summary>
public sealed class HootSongRef
{
    public HootGame Game { get; set; }
    public int Index { get; set; }
}

/// <summary>
/// 화면 없는 hoot 목록 (Windows Hoot 페이지 트리와 같은 기준, 안드로이드 Jukebox가 쓴다):
/// 목록 폴더(xml · xml_new …, 제작사마다 .xml)를 읽어 제작사 → 장비 → 게임 → 곡으로 줄을 만든다.
/// 아카이브 zip은 데이터 폴더(비면 목록 폴더의 위 폴더) 아래 모든 폴더에서 찾는다 (archive="a,b"면 첫 zip a).
/// <para>곡 재생: <see cref="Prepare"/>가 zip을 캐시에 풀고 그 게임 항목을 .hoot 파일로 쓴다 → <see cref="SongPaths"/>를 재생 목록으로.</para>
/// </summary>
public sealed class HootCatalog
{
    private readonly Dictionary<string, string> zips;
    /// <summary>준비한 게임 → .hoot 파일 (곡 줄 경로를 바로 실제 경로로).</summary>
    private readonly System.Collections.Concurrent.ConcurrentDictionary<HootGame, string> prepared = new System.Collections.Concurrent.ConcurrentDictionary<HootGame, string>();

    /// <summary>목록 폴더, 또는 목록 파일 하나 (.xml — <see cref="IsFile"/>).</summary>
    public string ListDir { get; }
    /// <summary>목록이 xml 파일 하나인가 (hoot.xml · hoot_new.xml · 직접 만든 목록 …).</summary>
    public bool IsFile { get; }
    public string DataRoot { get; }
    public IReadOnlyList<HootGame> Games { get; }
    /// <summary>맨 위 곳 (제작사들).</summary>
    public HootNode Root { get; }

    private HootCatalog(string listDir, string dataRoot, List<HootGame> games, Dictionary<string, string> zips)
    {
        ListDir = listDir;
        IsFile = File.Exists(listDir);
        DataRoot = dataRoot;
        Games = games;
        this.zips = zips;
        Root = new HootNode { Level = HootLevel.Root, Games = games };
    }

    /// <summary>
    /// 목록의 기본 데이터 폴더: 목록 폴더면 위 폴더 (Hootarchive/xml_new → Hootarchive).
    /// 목록 파일이면 그 파일의 폴더 (Hootarchive/hoot.xml → Hootarchive), 그 폴더가 xml* 목록 폴더면 그 위 (Hootarchive/xml_new/a.xml → Hootarchive).
    /// </summary>
    public static string DefaultDataRoot(string listDir)
    {
        string d = (listDir ?? "").TrimEnd('/', '\\');
        if (IsListFile(d))
        {
            string dir = Path.GetDirectoryName(d) ?? d;
            return Path.GetFileName(dir).StartsWith("xml", StringComparison.OrdinalIgnoreCase) ? Path.GetDirectoryName(dir) ?? dir : dir;
        }
        return Path.GetDirectoryName(d) ?? d;
    }

    /// <summary>hoot 목록 파일 (.xml, 있는 파일)인가.</summary>
    public static bool IsListFile(string path)
    {
        try { return path != null && path.EndsWith(".xml", StringComparison.OrdinalIgnoreCase) && File.Exists(path); }
        catch (Exception) { return false; }
    }

    /// <summary>폴더에 hoot 목록(.xml)이 있는가.</summary>
    public static bool IsListFolder(string dir)
    {
        try { return Directory.Exists(dir) && Directory.EnumerateFiles(dir, "*.xml").Any(); }
        catch (Exception) { return false; }
    }

    /// <summary>
    /// 목록 폴더 (안의 *.xml 모두) 또는 목록 파일 하나 (.xml)를 읽고 데이터 폴더 아래 zip 색인을 만든다 (수 초 — 뒤 스레드에서). 읽지 못한 xml은 <paramref name="errors"/>에.
    /// </summary>
    public static HootCatalog Load(string listDir, string dataRoot = null, List<string> errors = null)
    {
        bool file = IsListFile(listDir);
        if (!file && !Directory.Exists(listDir)) throw new DirectoryNotFoundException("hoot 목록 폴더 · 파일이 없습니다: " + listDir);
        string root = string.IsNullOrEmpty(dataRoot) ? DefaultDataRoot(listDir) : dataRoot;
        var games = file
            ? HootLists.ReadFile(listDir, Path.GetFileName(Path.GetDirectoryName(listDir) ?? ""), 0)
            : HootLists.ReadFolder(listDir, null, 0, errors);
        return new HootCatalog(listDir, root, games, IndexZips(root));
    }

    /// <summary>폴더 아래 모든 *.zip (이름 → 경로, 대소문자 무시, 같은 이름이면 먼저 찾은 것). 읽을 수 없는 폴더는 건너뛴다.</summary>
    public static Dictionary<string, string> IndexZips(string root)
    {
        var d = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var queue = new Queue<string>();
        if (Directory.Exists(root)) queue.Enqueue(root);
        while (queue.Count > 0)
        {
            string cur = queue.Dequeue();
            try
            {
                foreach (var f in Directory.EnumerateFiles(cur, "*.zip"))
                {
                    string k = Path.GetFileNameWithoutExtension(f);
                    if (!d.ContainsKey(k)) d[k] = f;
                }
                foreach (var s in Directory.EnumerateDirectories(cur)) queue.Enqueue(s);
            }
            catch (Exception) { }
        }
        return d;
    }

    /// <summary>archive 값의 첫 zip 이름 ("rona_msx,fmpac_msx" → "rona_msx"). 뒤 zip들은 재생할 때 같은 폴더에서 (<see cref="HootArchive.Files"/>).</summary>
    public static string FirstArchive(string archive)
    {
        string a = archive ?? "";
        int c = a.IndexOf(',');
        return (c >= 0 ? a.Substring(0, c) : a).Trim();
    }

    /// <summary>게임의 아카이브 zip 경로 (없으면 null).</summary>
    public string ZipOf(HootGame g)
    {
        string a = FirstArchive(g.Archive);
        return a.Length > 0 && zips.TryGetValue(a, out var p) ? p : null;
    }

    /// <summary>곡 파일(아카이브 zip)이 있는가 (곡 목록이 비어도 없음으로 본다).</summary>
    public bool Has(HootGame g) { return g.Titles.Count > 0 && ZipOf(g) != null; }

    /// <summary>이 앱이 재생하는 드라이버인가.</summary>
    public static bool Playable(HootGame g) { return HootArchive.PlayableGame(g.Driver, g.DriverType, g.Options.ContainsKey("midiout")); }

    public static string MakerOf(HootGame g) { return Path.GetFileNameWithoutExtension(g.File); }
    public static string MachineOf(HootGame g) { return g.Platform.Length > 0 ? g.Platform : g.AliasType.Length > 0 ? g.AliasType : "(기계 모름)"; }

    /// <summary>게임 이름에서 앞의 [기계]를 뗀 것.</summary>
    public static string GameText(HootGame g)
    {
        string n = g.Name;
        if (g.Platform.Length > 0)
        {
            int close = n.IndexOf(']');
            if (n.TrimStart().StartsWith("[") && close > 0) n = n.Substring(close + 1).Trim();
        }
        return n.Length > 0 ? n : "(이름 없음)";
    }

    /// <summary>게임 줄 색: 곡 파일 없음 = Missing, 아직 재생하지 못하는 기종 = Unsupported.</summary>
    public EntryShade ShadeOf(HootGame g) { return !Has(g) ? EntryShade.Missing : !Playable(g) ? EntryShade.Unsupported : EntryShade.Normal; }

    /// <summary>재생 곡 수 (효과음 범위 뺌).</summary>
    public static int SongCount(HootGame g) { return g.Titles.Count(t => !t.Code.StartsWith("range:")); }

    // ---------------------------------------------------------------- 목록 줄

    /// <summary>
    /// 한 곳의 아래 줄: 맨 위 → 제작사, 제작사 → 장비 (<see cref="EntryKind.Folder"/>, Tag = <see cref="HootNode"/>),
    /// 장비 → 게임 (<see cref="EntryKind.Multi"/>, Tag = 게임 단계 <see cref="HootNode"/>),
    /// 게임 → 곡 (<see cref="EntryKind.Track"/>, Tag = <see cref="HootSongRef"/>, Path = 아직 안 푼 자리 표시 "hoot:…" — <see cref="SongPaths"/>로 바꾼다)
    /// + 효과음 범위 (<see cref="EntryKind.Note"/>, 누를 수 없음).
    /// </summary>
    public List<FolderEntry> Entries(HootNode node)
    {
        var cmp = StringComparer.OrdinalIgnoreCase;
        var l = new List<FolderEntry>();
        switch (node.Level)
        {
            case HootLevel.Root:
                // 목록 파일 하나 (제작사 = 파일 이름 하나뿐): 맨 위부터 장비
                if (IsFile) return Entries(new HootNode { Level = HootLevel.Maker, Maker = MakerOf(node.Games.FirstOrDefault() ?? new HootGame()), Games = node.Games });
                foreach (var grp in node.Games.GroupBy(MakerOf, cmp).OrderBy(x => x.Key, cmp))
                    l.Add(Group(grp.Key, new HootNode { Level = HootLevel.Maker, Maker = grp.Key, Games = grp.ToList() }));
                break;
            case HootLevel.Maker:
                foreach (var grp in node.Games.GroupBy(MachineOf, cmp).OrderBy(x => x.Key, cmp))
                    l.Add(Group(grp.Key, new HootNode { Level = HootLevel.Machine, Maker = node.Maker, Machine = grp.Key, Games = grp.ToList() }));
                break;
            case HootLevel.Machine:
                foreach (var g in node.Games.OrderBy(GameText, cmp)) l.Add(GameEntry(g, GameText(g)));
                break;
            case HootLevel.Game:
                l.AddRange(SongEntries(node.Game));
                break;
        }
        return l;
    }

    /// <summary>게임 하나의 곡 줄: 준비한 게임이면 경로 = "파일.hoot::번호", 아니면 자리 표시 "hoot:…".</summary>
    public List<FolderEntry> SongEntries(HootGame g)
    {
        var l = new List<FolderEntry>();
        var shade = ShadeOf(g);
        prepared.TryGetValue(g, out string hoot);
        int i = 0;
        foreach (var (code, text) in g.Titles)
        {
            if (code.StartsWith("range:"))
            {
                l.Add(new FolderEntry { Kind = EntryKind.Note, Path = "", Name = "효과음 " + code.Substring(6) + "  " + text, Detail = "효과음", Shade = EntryShade.Unsupported });
                continue;
            }
            var r = new HootSongRef { Game = g, Index = i };
            l.Add(new FolderEntry { Kind = EntryKind.Track, Path = hoot != null ? hoot + "::" + i : Placeholder(g, i), Name = code + "  " + text, Tag = r, Shade = shade });
            i++;
        }
        return l;
    }

    private static string Placeholder(HootGame g, int i) { return "hoot:" + g.File + "#" + g.Index + "::" + i; }

    private FolderEntry GameEntry(HootGame g, string name)
    {
        var shade = ShadeOf(g);
        string state = shade == EntryShade.Missing ? (g.Titles.Count == 0 ? "곡 목록 없음" : "zip 없음") : shade == EntryShade.Unsupported ? "아직 못 함" : "";
        return new FolderEntry
        {
            Kind = EntryKind.Multi,
            Path = "hoot:" + g.File + "#" + g.Index,
            Name = name,
            Detail = SongCount(g) + "곡" + (state.Length > 0 ? " · " + state : ""),
            Tag = new HootNode { Level = HootLevel.Game, Maker = MakerOf(g), Machine = MachineOf(g), Game = g, Games = new List<HootGame> { g } },
            Shade = shade,
        };
    }

    /// <summary>묶음 줄: 이름 + "n" 또는 "n · 재생 p · 없음 m". 모두 없으면 Missing, 재생할 게임이 없으면 Unsupported.</summary>
    private FolderEntry Group(string name, HootNode node)
    {
        var list = node.Games;
        int missing = list.Count(g => !Has(g)), playable = list.Count(g => Has(g) && Playable(g));
        string counts = list.Count.ToString();
        if (playable > 0 && playable < list.Count) counts += " · 재생 " + playable;
        if (missing > 0 && missing < list.Count) counts += " · 없음 " + missing;
        return new FolderEntry
        {
            Kind = EntryKind.Folder,
            Path = "hoot:" + node.Maker + "/" + node.Machine,
            Name = name,
            Detail = counts,
            Tag = node,
            Shade = missing == list.Count ? EntryShade.Missing : playable == 0 ? EntryShade.Unsupported : EntryShade.Normal,
        };
    }

    /// <summary>
    /// 찾기: <paramref name="node"/> 아래 게임 중 이름 · 제작사 · 아카이브 · 별칭에 낱말이 모두 든 것 (대소문자 무시) → 게임 줄 (이름 = 제작사 › 게임, 오른쪽 = 장비).
    /// 게임 단계면 그 곡 줄 안에서 거른다.
    /// </summary>
    public List<FolderEntry> Search(HootNode node, string query, int max, out bool truncated)
    {
        truncated = false;
        var words = (query ?? "").Split((char[])null, StringSplitOptions.RemoveEmptyEntries);
        if (words.Length == 0) return Entries(node);
        if (node.Level == HootLevel.Game) return SongFolder.Filter(SongEntries(node.Game), query);
        var cmp = StringComparer.OrdinalIgnoreCase;
        var l = new List<FolderEntry>();
        foreach (var g in node.Games.OrderBy(MakerOf, cmp).ThenBy(GameText, cmp))
        {
            string hay = g.Name + " " + MakerOf(g) + " " + g.Archive + " " + g.Alias;
            if (!words.All(w => hay.IndexOf(w, StringComparison.OrdinalIgnoreCase) >= 0)) continue;
            if (l.Count >= max) { truncated = true; break; }
            var e = GameEntry(g, MakerOf(g) + " › " + GameText(g));
            e.Detail = MachineOf(g) + " · " + e.Detail;
            l.Add(e);
        }
        return l;
    }

    // ---------------------------------------------------------------- 재생

    /// <summary>
    /// 게임을 재생할 준비: 아카이브 zip을 캐시에 풀고 (처음이면 시간이 걸림) 게임 항목을 .hoot 파일로 쓴다 → 그 경로.
    /// 못 하면 null + <paramref name="error"/>. 아직 재생하지 못하는 기종이면 null + <paramref name="zipToOpen"/> = 폴더처럼 열 zip (안의 KSS · NSF · SPC … 는 그대로 재생).
    /// </summary>
    public string Prepare(HootGame g, out string error, out string zipToOpen)
    {
        error = null;
        zipToOpen = null;
        string zip = ZipOf(g);
        if (zip == null) { error = "곡 파일이 없습니다: " + (FirstArchive(g.Archive).Length > 0 ? FirstArchive(g.Archive) + ".zip (" + DataRoot + " 아래)" : "목록에 archive 없음"); return null; }
        if (!Playable(g)) { error = g.Driver + " / " + g.DriverType + "는 아직 재생하지 못합니다 — zip을 폴더로 엽니다"; zipToOpen = zip; return null; }
        string dir = ZipFolder.Extract(zip);
        string missing = HootArchive.MissingRom(dir, g.Raw);
        if (missing != null) { error = "곡 파일이 zip에 없습니다: " + missing + " — zip을 폴더로 엽니다"; zipToOpen = zip; return null; }
        string path = HootArchive.WriteEntry(dir, g.Raw, FirstArchive(g.Archive));
        prepared[g] = path;
        return path;
    }

    /// <summary>준비한 .hoot 파일의 곡 경로들 ("파일::번호", 곡 줄 차례) = 재생 목록.</summary>
    public static List<string> SongPaths(string hootFile, HootGame g)
    {
        int n = SongCount(g);
        var l = new List<string>(n);
        for (int i = 0; i < n; i++) l.Add(hootFile + "::" + i);
        return l;
    }
}
