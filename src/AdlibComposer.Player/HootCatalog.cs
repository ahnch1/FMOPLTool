using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AdlibComposer.Formats;

namespace AdlibComposer.Player;

/// <summary>hoot 목록 한 줄의 상태 (색): 재생 가능 · 곡 파일(zip) 없음 · 곡 파일은 있지만 아직 재생 못 하는 기종.</summary>
public enum HootMark { Normal, Missing, NotYet }

/// <summary>hoot 목록 줄이 가리키는 곳: 제작사 · 장비 · 게임 · 곡 번호 (단계까지만 채움, 곡이 아니면 Song = -1).</summary>
public sealed class HootRef
{
    public string Maker, Machine;
    public HootGame Game;
    public int Song = -1;
}

/// <summary>
/// 화면 없는 hoot 목록 (Windows Jukebox의 [hoot] 트리와 같은 기준): xml 폴더(제작사마다 .xml 하나: xml · xml_new …)를 읽어
/// 제작사 → 장비 → 게임 → 곡 단계로 줄을 만든다. 아카이브 zip은 데이터 폴더(비면 xml 폴더의 위 폴더) 아래 모든 폴더에서 찾는다.
/// <para>제작사 = xml 파일 이름, 장비 = 게임 이름 앞의 [기계] (없으면 driveralias type), 게임 = 나머지 이름, 곡 = titlelist의 title (range = 효과음은 뺀다).</para>
/// <para>곡 재생: <see cref="Prepare"/>가 zip을 풀고 그 항목을 .hoot 파일로 써서 "항목.hoot::n" 경로를 준다.
/// 흉내 낼 수 없는 항목 · 곡 파일이 zip에 없는 항목은 zip을 푼 폴더를 준다 (안의 KSS · NSF · SPC · MDX … 는 폴더 목록에서 그대로 재생).</para>
/// <para>안드로이드는 대소문자를 가리는 파일 시스템: xml · zip 찾기는 대소문자 무시.</para>
/// </summary>
public sealed class HootCatalog
{
    private static readonly EnumerationOptions AnyCase = new EnumerationOptions { MatchCasing = MatchCasing.CaseInsensitive, IgnoreInaccessible = true };
    private static readonly EnumerationOptions AnyCaseDeep = new EnumerationOptions { MatchCasing = MatchCasing.CaseInsensitive, IgnoreInaccessible = true, RecurseSubdirectories = true };
    private static readonly StringComparer Cmp = StringComparer.OrdinalIgnoreCase;

    public string ListDir { get; private set; }
    public string DataRoot { get; private set; }
    public IReadOnlyList<HootGame> Games { get { return games; } }
    /// <summary>읽지 못한 목록 파일 ("파일: 까닭").</summary>
    public IReadOnlyList<string> Errors { get { return errors; } }

    private List<HootGame> games = new List<HootGame>();
    private readonly List<string> errors = new List<string>();
    private Dictionary<string, string> zips = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

    private HootCatalog() { }

    /// <summary>
    /// hoot 목록 폴더 읽기 (수 초 걸릴 수 있다: 뒤 스레드에서). data = 아카이브 zip을 찾는 폴더 (null · 빈 값 = xml 폴더의 위 폴더).
    /// </summary>
    public static HootCatalog Load(string listDir, string data = null)
    {
        var c = new HootCatalog { ListDir = listDir };
        c.DataRoot = string.IsNullOrEmpty(data) ? Path.GetDirectoryName(listDir.TrimEnd('/', '\\')) ?? listDir : data;
        foreach (var f in Directory.EnumerateFiles(listDir, "*.xml", AnyCase).OrderBy(x => x, Cmp))
        {
            try { c.games.AddRange(HootLists.ReadFile(f, Path.GetFileName(listDir.TrimEnd('/', '\\')), 0)); }
            catch (Exception ex) { c.errors.Add(Path.GetFileName(f) + ": " + ex.Message); }
        }
        try
        {
            foreach (var f in Directory.EnumerateFiles(c.DataRoot, "*.zip", AnyCaseDeep))
            {
                string k = Path.GetFileNameWithoutExtension(f);
                if (!c.zips.ContainsKey(k)) c.zips[k] = f;
            }
        }
        catch (Exception) { }
        return c;
    }

    /// <summary>
    /// 폴더가 hoot 목록 폴더인가: 그 안에 *.xml이 있으면 그 폴더, 아니면 아래 xml_new · xml 폴더 (hoot 배포본 맨 위를 골랐을 때). 없으면 null.
    /// </summary>
    public static string FindListDir(string dir)
    {
        if (string.IsNullOrEmpty(dir) || !Directory.Exists(dir)) return null;
        try
        {
            foreach (var name in new[] { "xml_new", "xml" })
            {
                var sub = Directory.EnumerateDirectories(dir, name, AnyCase).FirstOrDefault();
                if (sub != null && HasXml(sub)) return sub;
            }
            if (HasXml(dir)) return dir;
        }
        catch (Exception) { }
        return null;
    }

    private static bool HasXml(string dir)
    {
        try { return Directory.EnumerateFiles(dir, "*.xml", AnyCase).Any(); } catch (Exception) { return false; }
    }

    // ---------------------------------------------------------------- 상태

    /// <summary>게임의 곡 파일(아카이브 zip)이 있는가 (곡 목록이 비어도 없음으로 본다).</summary>
    public bool Has(HootGame g) { return g.Titles.Count > 0 && g.Archive.Length > 0 && zips.ContainsKey(g.Archive); }

    public static bool Playable(HootGame g) { return HootArchive.PlayableGame(g.Driver, g.DriverType, g.Options.ContainsKey("midiout")); }

    public HootMark MarkOf(HootGame g) { return !Has(g) ? HootMark.Missing : !Playable(g) ? HootMark.NotYet : HootMark.Normal; }

    /// <summary>아카이브 zip 경로 (없으면 null).</summary>
    public string ZipOf(HootGame g) { return g.Archive.Length > 0 && zips.TryGetValue(g.Archive, out var p) ? p : null; }

    public static string MakerOf(HootGame g) { return Path.GetFileNameWithoutExtension(g.File); }
    public static string MachineOf(HootGame g) { return g.Platform.Length > 0 ? g.Platform : g.AliasType.Length > 0 ? g.AliasType : "(기계 모름)"; }

    /// <summary>게임 이름 ("[기계] " 뗀 것).</summary>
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

    /// <summary>곡 수 (효과음 range 빼고).</summary>
    public static int SongCount(HootGame g) { return g.Titles.Count(t => !t.Code.StartsWith("range:")); }

    /// <summary>찾기: 게임 이름 · 제작사 · 아카이브 · 별칭에 든 글자 (빈 값 = 전부).</summary>
    public IEnumerable<HootGame> Filter(string query)
    {
        string q = (query ?? "").Trim();
        if (q.Length == 0) return games;
        return games.Where(g => g.Name.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0 || MakerOf(g).IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0
            || g.Archive.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0 || g.Alias.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0);
    }

    // ---------------------------------------------------------------- 단계

    /// <summary>묶음 줄 오른쪽 글: "n" · 섞여 있으면 "n · 재생 p · 없음 m".</summary>
    public string GroupDetail(IList<HootGame> list, out HootMark mark)
    {
        int missing = list.Count(g => !Has(g)), playable = list.Count(g => Has(g) && Playable(g));
        string counts = list.Count.ToString();
        if (playable > 0 && playable < list.Count) counts += " · 재생 " + playable;
        if (missing > 0 && missing < list.Count) counts += " · 없음 " + missing;
        mark = missing == list.Count ? HootMark.Missing : playable == 0 ? HootMark.NotYet : HootMark.Normal;
        return counts;
    }

    /// <summary>제작사 이름들 (이름 순).</summary>
    public List<(string Name, List<HootGame> Games)> Makers(string query = null)
    {
        return Filter(query).GroupBy(MakerOf, Cmp).OrderBy(x => x.Key, Cmp).Select(x => (x.Key, x.ToList())).ToList();
    }

    /// <summary>제작사 하나의 장비들.</summary>
    public List<(string Name, List<HootGame> Games)> Machines(string maker, string query = null)
    {
        return Filter(query).Where(g => Cmp.Equals(MakerOf(g), maker)).GroupBy(MachineOf, Cmp).OrderBy(x => x.Key, Cmp).Select(x => (x.Key, x.ToList())).ToList();
    }

    /// <summary>제작사 · 장비의 게임들 (이름 순). maker · machine이 null이면 거르지 않는다.</summary>
    public List<HootGame> GamesOf(string maker, string machine, string query = null)
    {
        return Filter(query).Where(g => (maker == null || Cmp.Equals(MakerOf(g), maker)) && (machine == null || Cmp.Equals(MachineOf(g), machine)))
            .OrderBy(GameText, Cmp).ToList();
    }

    /// <summary>게임의 곡들 (코드 · 제목, 효과음 range 빼고). 순서 번호 = "항목.hoot::번호"의 번호.</summary>
    public static List<(string Code, string Title)> Songs(HootGame g)
    {
        return g.Titles.Where(t => !t.Code.StartsWith("range:")).ToList();
    }

    /// <summary>게임 설명 (여러 줄): 이름 · 드라이버 · 아카이브 · 재생 방식.</summary>
    public string GameInfo(HootGame g)
    {
        string zip = g.Archive.Length == 0 ? "없음 (romlist archive 없음)" : g.Archive + ".zip" + (ZipOf(g) != null ? "" : " — 파일 없음");
        var l = new List<string> { g.Name, "드라이버: " + g.Driver + (g.DriverType.Length > 0 ? " / " + g.DriverType : "") + " · 아카이브: " + zip };
        if (!Playable(g)) l.Add("아직 재생 못 하는 기종 — 누르면 zip을 폴더 목록으로 엽니다");
        else if (g.Options.ContainsKey("midiout")) l.Add("DOS 흉내 → MIDI (FM · MT-32)");
        return string.Join("\n", l);
    }

    // ---------------------------------------------------------------- 목록 줄 (안드로이드 목록)

    /// <summary>제작사 줄들.</summary>
    public List<FolderEntry> MakerEntries()
    {
        return Makers().Select(m => Group(m.Name, m.Games, "🏢 ", new HootRef { Maker = m.Name })).ToList();
    }

    /// <summary>제작사 하나의 장비 줄들.</summary>
    public List<FolderEntry> MachineEntries(string maker)
    {
        return Machines(maker).Select(m => Group(m.Name, m.Games, "🖥 ", new HootRef { Maker = maker, Machine = m.Name })).ToList();
    }

    /// <summary>게임 줄들: 제작사 · 장비 안 (query = null), 또는 찾기 결과 (제작사 · 장비를 오른쪽에).</summary>
    public List<FolderEntry> GameEntries(string maker, string machine, string query = null)
    {
        bool search = !string.IsNullOrWhiteSpace(query);
        return GamesOf(maker, machine, query).Select(g => new FolderEntry
        {
            Kind = EntryKind.Multi, Path = "", Name = GameText(g), Icon = "▸ ", Mark = MarkOf(g),
            Detail = (search ? MakerOf(g) + " · " + MachineOf(g) + " · " : "") + SongCount(g),
            Hoot = new HootRef { Maker = MakerOf(g), Machine = MachineOf(g), Game = g },
        }).ToList();
    }

    /// <summary>게임의 곡 줄들. 준비한 항목 파일(prepared)이 있으면 그 곡 경로, 없으면 경로 없음 (누르면 <see cref="Prepare"/>).</summary>
    public List<FolderEntry> SongEntries(HootGame g, string prepared)
    {
        var paths = prepared != null ? SongPaths(prepared, g) : null;
        var songs = Songs(g);
        var mark = MarkOf(g);
        var l = new List<FolderEntry>();
        for (int i = 0; i < songs.Count; i++)
            l.Add(new FolderEntry
            {
                Kind = EntryKind.Track, Path = paths != null && i < paths.Count ? paths[i] : "", Name = (i + 1).ToString("00") + "  " + songs[i].Title,
                Detail = songs[i].Code, Mark = mark, Hoot = new HootRef { Maker = MakerOf(g), Machine = MachineOf(g), Game = g, Song = i },
            });
        return l;
    }

    private FolderEntry Group(string name, List<HootGame> list, string icon, HootRef r)
    {
        string detail = GroupDetail(list, out var mark);
        return new FolderEntry { Kind = EntryKind.Folder, Path = "", Name = name, Icon = icon, Detail = detail, Mark = mark, Hoot = r };
    }

    // ---------------------------------------------------------------- 재생 준비

    /// <summary>
    /// 곡 재생 준비: zip을 (아직이면) 캐시에 풀고 그 항목을 .hoot 파일로 쓴다 → 항목 파일 경로 (곡 = "경로::번호").
    /// 흉내 낼 수 없는 항목이거나 곡 파일이 zip에 없으면 null이고 zipDir = 푼 폴더 (폴더 목록에서 열 것), note = 까닭.
    /// zip이 없으면 예외 (FileNotFoundException).
    /// </summary>
    public string Prepare(HootGame g, out string zipDir, out string note)
    {
        zipDir = null; note = null;
        string zip = ZipOf(g) ?? throw new FileNotFoundException("곡 파일이 없습니다: " + g.Archive + ".zip (" + DataRoot + " 아래)");
        string dir = ZipFolder.Extract(zip);
        if (!Playable(g))
        {
            zipDir = dir;
            note = g.Driver + (g.DriverType.Length > 0 ? " / " + g.DriverType : "") + "는 아직 hoot 항목으로 재생하지 않습니다 — zip을 폴더로 엽니다";
            return null;
        }
        string missing = HootArchive.MissingRom(dir, g.Raw);
        if (missing != null)
        {
            zipDir = dir;
            note = "곡 파일이 zip에 없습니다 (" + missing + ") — zip을 폴더로 엽니다";
            return null;
        }
        return HootArchive.WriteEntry(dir, g.Raw, g.Archive);
    }

    /// <summary>준비한 항목 파일의 곡 경로들 (순서대로) = 재생 목록. 곡 수는 엔진이 읽는 그대로 (제목 없이 range · bgm만 있는 항목도).</summary>
    public static List<string> SongPaths(string hootFile, HootGame g)
    {
        int n;
        try { n = AdlibComposer.Audio.HootSongs.Tracks(hootFile).Count; } catch (Exception) { n = SongCount(g); }
        var l = new List<string>(n);
        for (int i = 0; i < n; i++) l.Add(hootFile + "::" + i);
        return l;
    }
}
