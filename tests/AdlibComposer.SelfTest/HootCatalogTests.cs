using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using AdlibComposer.Formats;
using AdlibComposer.Player;

namespace AdlibComposer.SelfTest;

/// <summary>
/// 안드로이드 Jukebox의 hoot 목록 (AdlibComposer.Player.HootCatalog): 제작사 → 장비 → 게임 → 곡 단계, 곡 파일 없음 · 아직 못 함 표시, 찾기,
/// 재생 준비 (zip 풀기 → .hoot 항목 → "항목.hoot::n"), 흉내 못 하는 항목은 zip 폴더. 대소문자 섞인 파일 이름 (안드로이드).
/// </summary>
public static class HootCatalogTests
{
    private static string Game(string name, string driver, string type, string archive, int titles, bool range = false)
    {
        var sb = new StringBuilder();
        sb.Append("<game>\r\n\t\t<name>" + name + "</name>\r\n\t\t<driver type=\"" + type + "\">" + driver + "</driver>\r\n");
        sb.Append("\t\t<romlist archive=\"" + archive + "\">\r\n\t\t\t<rom type=\"file\" offset=\"0\">A.BIN</rom>\r\n\t\t</romlist>\r\n\t\t<titlelist>\r\n");
        for (int i = 0; i < titles; i++) sb.Append("\t\t\t<title code=\"0x" + (0x10 + i).ToString("x2") + "\">Song " + (i + 1) + "</title>\r\n");
        if (range) sb.Append("\t\t\t<range min=\"0x80\" max=\"0x90\">SE %02x</range>\r\n");
        sb.Append("\t\t</titlelist>\r\n\t</game>");
        return sb.ToString();
    }

    private static void WriteList(string path, params string[] games)
    {
        File.WriteAllText(path, "<?xml version=\"1.0\" encoding=\"utf-8\"?>\r\n<gamelist date=\"2005/09/25\">\r\n\t" + string.Join("\r\n\t", games) + "\r\n</gamelist>\r\n", new UTF8Encoding(true));
    }

    private static void WriteZip(string path, params string[] files)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        using (var z = ZipFile.Open(path, ZipArchiveMode.Create))
            foreach (var f in files)
                using (var s = z.CreateEntry(f).Open()) s.Write(new byte[] { 1, 2, 3, 4 }, 0, 4);
    }

    public static void Run(Action<string, bool, string> report)
    {
        void check(string name, bool ok, string detail = "") { report(name, ok, detail); }
        string root = Path.Combine(Path.GetTempPath(), "FMOPLTool-hootcat-" + Guid.NewGuid().ToString("N").Substring(0, 8));
        string oldCache = ZipFolder.CacheBase;
        try
        {
            string xml = Path.Combine(root, "xml_new");
            Directory.CreateDirectory(xml);
            WriteList(Path.Combine(xml, "falcom.xml"),
                Game("[PC-9801] Ys (イース) (OPN)", "pc98dos", "opn", "ys_pc98", 3, range: true),
                Game("[PC-9801] Sorcerian (OPN)", "pc98dos", "opn", "sorc_pc98", 2),
                Game("[PC-8801] Xanadu", "pc88", "opn", "xanadu_pc88", 2));
            WriteList(Path.Combine(xml, "Konami.XML"),     // 대문자 확장자 (안드로이드는 대소문자를 가린다)
                Game("[ARCADE] Strange Board", "zzunknown", "foo", "strange", 1));
            WriteZip(Path.Combine(root, "pc98", "Ys_PC98.zip"), "YS.BIN");   // 대소문자 다른 zip 이름
            WriteZip(Path.Combine(root, "pc88", "xanadu_pc88.zip"), "X.BIN");
            WriteZip(Path.Combine(root, "arcade", "strange.zip"), "s.bin");
            ZipFolder.CacheBase = Path.Combine(root, "cache");

            check("HootCatalog: FindListDir picks xml_new under archive root", HootCatalog.FindListDir(root) == xml, HootCatalog.FindListDir(root) ?? "null");
            check("HootCatalog: FindListDir of list folder itself", HootCatalog.FindListDir(xml) == xml);
            check("HootCatalog: FindListDir none", HootCatalog.FindListDir(Path.Combine(root, "pc98")) == null);

            var cat = HootCatalog.Load(xml);
            check("HootCatalog: data root = parent of list folder", cat.DataRoot == root, cat.DataRoot);
            check("HootCatalog: reads all lists (any-case .xml)", cat.Games.Count == 4 && cat.Errors.Count == 0, cat.Games.Count + " / " + string.Join("; ", cat.Errors));

            var makers = cat.Makers();
            check("HootCatalog: makers sorted", makers.Select(m => m.Name).SequenceEqual(new[] { "falcom", "Konami" }), string.Join(",", makers.Select(m => m.Name)));
            var machines = cat.Machines("falcom");
            check("HootCatalog: machines of maker", machines.Select(m => m.Name).SequenceEqual(new[] { "PC-8801", "PC-9801" }), string.Join(",", machines.Select(m => m.Name)));
            var games = cat.GamesOf("falcom", "PC-9801");
            check("HootCatalog: games sorted, platform stripped", games.Select(HootCatalog.GameText).SequenceEqual(new[] { "Sorcerian (OPN)", "Ys (イース) (OPN)" }),
                string.Join(",", games.Select(HootCatalog.GameText)));
            var ys = games[1];
            var sorc = games[0];
            var strange = cat.GamesOf("Konami", null)[0];

            check("HootCatalog: zip found case-insensitively", cat.Has(ys) && cat.MarkOf(ys) == HootMark.Normal);
            check("HootCatalog: missing zip marked", !cat.Has(sorc) && cat.MarkOf(sorc) == HootMark.Missing);
            check("HootCatalog: unplayable driver marked", cat.MarkOf(strange) == HootMark.NotYet);
            string d1 = cat.GroupDetail(machines[1].Games, out var m1);
            check("HootCatalog: group detail counts", d1 == "2 · 재생 1 · 없음 1" && m1 == HootMark.Normal, d1);
            cat.GroupDetail(cat.Machines("Konami")[0].Games, out var m2);
            check("HootCatalog: group with nothing playable = NotYet", m2 == HootMark.NotYet);

            check("HootCatalog: songs skip SE range", HootCatalog.Songs(ys).Count == 3 && HootCatalog.SongCount(ys) == 3);
            check("HootCatalog: filter by name / archive / maker",
                cat.Filter("ys").Count() == 1 && cat.Filter("XANADU_pc88").Count() == 1 && cat.Filter("konami").Count() == 1 && cat.Filter("").Count() == 4);

            // ---- 재생 준비
            string hoot = cat.Prepare(ys, out string zipDir, out string note);
            check("HootCatalog: prepare writes .hoot entry in extracted zip", hoot != null && File.Exists(hoot) && hoot.EndsWith(HootArchive.Extension, StringComparison.OrdinalIgnoreCase)
                && zipDir == null && hoot.StartsWith(ZipFolder.CacheBase, StringComparison.Ordinal), hoot ?? note);
            string again = cat.Prepare(ys, out _, out _);
            check("HootCatalog: prepare again reuses same entry", again == hoot, again);
            var paths = HootCatalog.SongPaths(hoot, ys);
            check("HootCatalog: song paths = entry::0..n-1", paths.SequenceEqual(new[] { hoot + "::0", hoot + "::1", hoot + "::2" }), string.Join(" ", paths));
            check("HootCatalog: song paths are songs", paths.All(SongFolder.IsSong));

            // ---- 목록 줄 (안드로이드)
            var me = cat.MakerEntries();
            check("HootCatalog entries: makers", me.Count == 2 && me.All(e => e.Kind == EntryKind.Folder && e.Hoot != null && e.Hoot.Game == null) && me[1].Mark == HootMark.NotYet);
            var ge = cat.GameEntries("falcom", "PC-9801");
            check("HootCatalog entries: games carry game + mark", ge.Count == 2 && ge[0].Mark == HootMark.Missing && ge[1].Hoot.Game == ys && ge[1].Detail == "3", string.Join(", ", ge.Select(e => e.Name + "/" + e.Detail)));
            var found = cat.GameEntries(null, null, "xanadu");
            check("HootCatalog entries: search shows maker · machine", found.Count == 1 && found[0].Detail == "falcom · PC-8801 · 2", found.Count > 0 ? found[0].Detail : "");
            var se0 = cat.SongEntries(ys, null);
            check("HootCatalog entries: unprepared songs have no path", se0.Count == 3 && se0.All(e => e.Path == "" && e.Kind == EntryKind.Track) && se0[2].Hoot.Song == 2 && se0[0].Detail == "0x10",
                string.Join(", ", se0.Select(e => e.Name + "/" + e.Detail)));
            var se1 = cat.SongEntries(ys, hoot);
            check("HootCatalog entries: prepared songs = playlist", SongFolder.Playlist(se1).SequenceEqual(paths));

            string none = cat.Prepare(strange, out zipDir, out note);
            check("HootCatalog: unplayable → zip folder", none == null && zipDir != null && Directory.Exists(zipDir) && note != null, note ?? "");
            bool threw = false;
            try { cat.Prepare(sorc, out _, out _); } catch (FileNotFoundException) { threw = true; }
            check("HootCatalog: missing zip throws", threw);
        }
        finally
        {
            ZipFolder.CacheBase = oldCache;
            try { Directory.Delete(root, true); } catch (Exception) { }
        }
    }
}
