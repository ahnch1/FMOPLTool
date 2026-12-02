using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using AdlibComposer.Audio;
using AdlibComposer.Formats;
using AdlibComposer.Player;

namespace AdlibComposer.SelfTest;

/// <summary>
/// 안드로이드 Jukebox의 hoot 목록 (<see cref="HootCatalog"/>): 제작사 → 장비 → 게임 → 곡 줄, zip 찾기 (archive="a,b" = 첫 zip),
/// 곡 파일 없음 · 아직 못 함 표시, 찾기, 재생 준비 (.hoot 파일 + 곡 경로). 만든 목록 + 있으면 _incoming/Hootarchive/xml_new.
/// </summary>
public static class PlayerHootTests
{
    private const string Header = "<?xml version=\"1.0\" encoding=\"Shift_JIS\"?>\r\n<gamelist date=\"2005/09/25\">\r\n";

    private static string Game(string name, string driver, string type, string archive, string rom, params string[] titles)
    {
        var sb = new StringBuilder("\t<game>\r\n\t\t<name>" + name + "</name>\r\n\t\t<driver type=\"" + type + "\">" + driver + "</driver>\r\n");
        sb.Append("\t\t<romlist archive=\"" + archive + "\">\r\n\t\t\t<rom type=\"file\" offset=\"0\">" + rom + "</rom>\r\n\t\t</romlist>\r\n\t\t<titlelist>\r\n");
        foreach (var t in titles) sb.Append(t.StartsWith("range") ? "\t\t\t<range min=\"0x80\" max=\"0x8f\">SE %d</range>\r\n" : "\t\t\t<title code=\"0x" + t.Substring(0, 2) + "\">" + t.Substring(3) + "</title>\r\n");
        sb.Append("\t\t</titlelist>\r\n\t</game>\r\n");
        return sb.ToString();
    }

    private static void Zip(string path, string entry, byte[] data)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        using var z = ZipFile.Open(path, ZipArchiveMode.Create);
        using var s = z.CreateEntry(entry).Open();
        s.Write(data, 0, data.Length);
    }

    public static void Run(Action<string, bool, string> check)
    {
        string root = Path.Combine(Path.GetTempPath(), "FMOPLTool-hootcat-" + Guid.NewGuid().ToString("N").Substring(0, 8));
        try
        {
            string list = Path.Combine(root, "xml_new");
            Directory.CreateDirectory(list);
            File.WriteAllBytes(Path.Combine(list, "maker.xml"), HootLists.ShiftJis.GetBytes(Header
                + Game("[PC-9801] Alpha (OPN)", "pc98dos", "opn", "alpha_98", "A.BIN", "10 First", "11 Second", "range")
                + Game("[PC-9801] Beta (OPN)", "pc98dos", "opn", "beta_98", "B.BIN", "10 Only")
                + Game("[MSX] Gamma (PSG)", "msx", "kss", "gamma_msx,fmpac_msx", "GAMMA.KSS", "00 One", "01 Two")
                + Game("[MSX] Delta (PSG)", "msx", "kss", "delta_msx", "DELTA.KSS", "00 One")
                + Game("[Foo] Epsilon", "nobody", "x", "eps", "E.BIN", "00 One")
                + "</gamelist>\r\n"));
            File.WriteAllBytes(Path.Combine(list, "other.xml"), HootLists.ShiftJis.GetBytes(Header + Game("[X1] Zeta (OPM)", "x1", "opm", "zeta", "Z.BIN", "00 Z") + "</gamelist>\r\n"));
            Zip(Path.Combine(root, "pc98", "alpha_98.zip"), "A.BIN", new byte[] { 1, 2, 3 });
            Zip(Path.Combine(root, "msx", "GAMMA_MSX.zip"), "GAMMA.KSS", new byte[] { 4 });   // 대문자 이름도
            Zip(Path.Combine(root, "msx", "delta_msx.zip"), "OTHER.KSS", new byte[] { 5 });   // 목록의 파일이 zip에 없음
            Zip(Path.Combine(root, "etc", "eps.zip"), "E.BIN", new byte[] { 6 });

            check("Hoot catalog: list folder test", HootCatalog.IsListFolder(list) && !HootCatalog.IsListFolder(Path.Combine(root, "pc98")), "");
            check("Hoot catalog: data root = parent of list folder", HootCatalog.DefaultDataRoot(list + Path.DirectorySeparatorChar) == root, HootCatalog.DefaultDataRoot(list));
            check("Hoot catalog: first archive of a,b", HootCatalog.FirstArchive(" rona_msx , fmpac_msx") == "rona_msx" && HootCatalog.FirstArchive("x") == "x" && HootCatalog.FirstArchive(null) == "", "");

            var cat = HootCatalog.Load(list);
            check("Hoot catalog: games read", cat.Games.Count == 6 && cat.DataRoot == root, cat.Games.Count + " " + cat.DataRoot);

            // 목록 파일 하나 (안드로이드: 설정에서 .xml 파일로 등록): 그 파일만, 데이터 폴더 = 파일 폴더 (xml* 목록 폴더면 그 위), 맨 위 = 장비
            string oneFile = Path.Combine(list, "maker.xml"), rootFile = Path.Combine(root, "mylist.xml");
            File.Copy(Path.Combine(list, "other.xml"), rootFile);
            check("Hoot catalog file: list file test", HootCatalog.IsListFile(oneFile) && !HootCatalog.IsListFile(list) && !HootCatalog.IsListFile(Path.Combine(root, "none.xml")), "");
            check("Hoot catalog file: data root (xml_new/a.xml → parent, root/a.xml → root)",
                HootCatalog.DefaultDataRoot(oneFile) == root && HootCatalog.DefaultDataRoot(rootFile) == root, HootCatalog.DefaultDataRoot(oneFile) + " | " + HootCatalog.DefaultDataRoot(rootFile));
            var fcat = HootCatalog.Load(oneFile);
            var fTop = fcat.Entries(fcat.Root);
            check("Hoot catalog file: only that file, top = machines", fcat.IsFile && !cat.IsFile && fcat.Games.Count == 5 && fcat.DataRoot == root
                && fTop.Select(e => e.Name).SequenceEqual(new[] { "Foo", "MSX", "PC-9801" }), fcat.Games.Count + " " + string.Join(", ", fTop.Select(e => e.Name)));
            var rcat = HootCatalog.Load(rootFile);
            check("Hoot catalog file: other name at data root", rcat.Games.Count == 1 && rcat.DataRoot == root && rcat.Entries(rcat.Root).Select(e => e.Name).SequenceEqual(new[] { "X1" }), rcat.Games.Count + " " + rcat.DataRoot);
            File.Delete(rootFile);

            var makers = cat.Entries(cat.Root);
            check("Hoot catalog: makers (xml files), sorted, counts",
                makers.Select(e => e.Name + "|" + e.Detail).SequenceEqual(new[] { "maker|5 · 재생 3 · 없음 1", "other|1" }) && makers.All(e => e.Kind == EntryKind.Folder && e.Tag is HootNode),
                string.Join(", ", makers.Select(e => e.Name + "|" + e.Detail)));
            check("Hoot catalog: maker with no zip at all = missing shade", makers[1].Shade == EntryShade.Missing && makers[0].Shade == EntryShade.Normal, "");

            var machines = cat.Entries((HootNode)makers[0].Tag);
            check("Hoot catalog: machines from [..] prefix", machines.Select(e => e.Name).SequenceEqual(new[] { "Foo", "MSX", "PC-9801" }), string.Join(", ", machines.Select(e => e.Name)));
            check("Hoot catalog: machine with no playable game = unsupported", machines[0].Shade == EntryShade.Unsupported, machines[0].Shade.ToString());

            var pcGames = cat.Entries((HootNode)machines[2].Tag);
            check("Hoot catalog: games (name without [machine]), shades",
                pcGames.Select(e => e.Name + "|" + e.Shade + "|" + e.Detail).SequenceEqual(new[] { "Alpha (OPN)|Normal|2곡", "Beta (OPN)|Missing|1곡 · zip 없음" }) && pcGames.All(e => e.Kind == EntryKind.Multi),
                string.Join(", ", pcGames.Select(e => e.Name + "|" + e.Shade + "|" + e.Detail)));

            var msxGames = cat.Entries((HootNode)machines[1].Tag);
            check("Hoot catalog: archive a,b found by first zip (case-insensitive)", msxGames.First(e => e.Name.StartsWith("Gamma")).Shade == EntryShade.Normal, "");

            var alpha = (HootNode)pcGames[0].Tag;
            var songs = cat.Entries(alpha);
            check("Hoot catalog: songs + sound-effect range note",
                songs.Count == 3 && songs[0].Kind == EntryKind.Track && songs[0].Name == "0x10  First" && ((HootSongRef)songs[1].Tag).Index == 1
                && songs[2].Kind == EntryKind.Note && !songs[2].IsPlayable && SongFolder.Playlist(songs).Count == 2,
                string.Join(", ", songs.Select(e => e.Kind + ":" + e.Name)));

            // 재생 준비: zip을 풀고 .hoot 파일 → 곡 경로 (곡 번호 = HootSongs.Tracks 차례)
            string hoot = cat.Prepare(alpha.Game, out string err, out string open);
            var paths = HootCatalog.SongPaths(hoot ?? "", alpha.Game);
            int tracks = hoot != null ? HootSongs.Tracks(hoot).Count : -1;
            check("Hoot catalog: prepare writes .hoot in unzipped folder",
                hoot != null && File.Exists(hoot) && hoot.EndsWith(HootArchive.Extension) && ZipFolder.IsCachePath(hoot) && open == null
                && paths.SequenceEqual(new[] { hoot + "::0", hoot + "::1" }) && tracks == 2,
                (hoot ?? err) + " tracks=" + tracks);
            check("Hoot catalog: prepare again = same file", cat.Prepare(alpha.Game, out _, out _) == hoot, "");
            check("Hoot catalog: song rows of a prepared game carry real paths", SongFolder.Playlist(cat.Entries(alpha)).SequenceEqual(paths) && songs[0].Path.StartsWith("hoot:"), "");

            var beta = ((HootNode)pcGames[1].Tag).Game;
            check("Hoot catalog: missing zip → error", cat.Prepare(beta, out err, out open) == null && err.Contains("beta_98.zip") && open == null, err ?? "");
            var eps = cat.Games.First(g => g.Archive == "eps");
            check("Hoot catalog: unsupported driver → zip to open as folder", cat.Prepare(eps, out err, out open) == null && open != null && open.EndsWith("eps.zip"), err ?? "");
            var delta = cat.Games.First(g => g.Archive == "delta_msx");
            check("Hoot catalog: rom missing in zip → zip to open", cat.Prepare(delta, out err, out open) == null && open != null && err.Contains("DELTA.KSS"), err ?? "");

            // 찾기
            var found = cat.Search(cat.Root, "MAKER alp", 100, out bool cut);
            check("Hoot catalog: search all words in name · maker", !cut && found.Count == 1 && found[0].Name == "maker › Alpha (OPN)" && found[0].Detail.StartsWith("PC-9801") && found[0].Tag is HootNode, string.Join(", ", found.Select(e => e.Name)));
            found = cat.Search(cat.Root, "fmpac", 100, out cut);
            check("Hoot catalog: search by archive", found.Count == 1 && found[0].Name.Contains("Gamma"), string.Join(", ", found.Select(e => e.Name)));
            found = cat.Search(cat.Root, "o", 2, out cut);
            check("Hoot catalog: search max → truncated", cut && found.Count == 2, found.Count.ToString());
            found = cat.Search(alpha, "second", 100, out cut);
            check("Hoot catalog: search in a game filters songs", found.Count == 1 && found[0].Kind == EntryKind.Track, string.Join(", ", found.Select(e => e.Name)));
            check("Hoot catalog: empty search = whole level", cat.Search(cat.Root, " ", 100, out cut).Count == 2, "");
        }
        finally
        {
            try { Directory.Delete(root, true); } catch (Exception) { }
        }
        Real(check);
    }

    /// <summary>실제 hoot 목록: _incoming/Hootarchive/xml_new (없으면 SKIP).</summary>
    private static void Real(Action<string, bool, string> check)
    {
        string inc = SopTests.FindDir("_incoming");
        string list = inc == null ? null : Path.Combine(inc, "Hootarchive", "xml_new");
        if (list == null || !Directory.Exists(list)) { Console.WriteLine("SKIP  real hoot catalog (_incoming/Hootarchive/xml_new not found)"); return; }
        var errors = new List<string>();
        var cat = HootCatalog.Load(list, null, errors);
        int has = cat.Games.Count(cat.Has), playable = cat.Games.Count(g => cat.Has(g) && HootCatalog.Playable(g));
        var multi = cat.Games.Where(g => g.Archive.Contains(',')).ToList();
        check("Hoot catalog (real): read xml_new", cat.Games.Count > 9000 && errors.Count == 0 && has > 8000 && playable > 5000,
            "games " + cat.Games.Count + " · zip " + has + " · playable " + playable + " · errors " + errors.Count);
        check("Hoot catalog (real): a,b archives found", multi.Count > 0 && multi.Count(cat.Has) >= multi.Count - 2, multi.Count(cat.Has) + " / " + multi.Count);

        var g0 = cat.Games.FirstOrDefault(g => g.Archive == "yumenosi_98" && g.Driver == "pc98dos");
        if (g0 == null) { Console.WriteLine("SKIP  real hoot catalog play (yumenosi_98 not in list)"); return; }
        string hoot = cat.Prepare(g0, out string err, out _);
        var paths = HootCatalog.SongPaths(hoot ?? "", g0);
        check("Hoot catalog (real): prepare Yume no Sei", hoot != null && HootSongs.Tracks(hoot).Count == paths.Count && paths.Count > 0, hoot ?? err);
        if (hoot == null) return;
        var engine = new AudioEngine();
        var session = new JukeboxSession(engine, new PlayerSettings());
        bool ok = session.Load(paths[0], out err);
        check("Hoot catalog (real): first song loads in Jukebox session", ok && session.HasSong && session.LengthSeconds > 1, err ?? session.LengthSeconds.ToString("0.0"));
    }
}
