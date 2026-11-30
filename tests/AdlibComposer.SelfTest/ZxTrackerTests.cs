using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AdlibComposer.Audio;
using AdlibComposer.Formats;
using AdlibComposer.Formats.Zx;

namespace AdlibComposer.SelfTest;

/// <summary>
/// ZX AY 트래커 (zxtune 옮김: PT2 · STC · ASC · SQT): zxtune 견본 곡이 기준 프로그램 (tests/refharness/zxay_harness.cpp)의
/// 프레임마다 AY 레지스터 (쓴 레지스터 마스크 + 값) 기록 SHA와 같은지, 불러오기.
/// </summary>
public static class ZxTrackerTests
{
    public const int Frames = 3000;   // 60초

    /// <summary>기준 프로그램 기록 SHA (파일 이름 → SHA, 3000 프레임, 되돌아가며 이어서).</summary>
    private static readonly Dictionary<string, string> Refs = new Dictionary<string, string>
    {
        { "4jour#2.pt2", "f87b4c09f6ff3dc3" },
        { "PITON.pt2", "f67a4528bcdb90b3" },
        { "TOXIC2.stc", "f05283a8b63f1419" },
        { "stracker.stc", "5b9623a07bd5137f" },
        { "BLUEBIRD.asc", "1ca18934d18baa8b" },
        { "SANDRA.asc", "ed4c8c008b6eb2a2" },
        { "taiobyte.sqt", "697ea577c1886f69" },
        { "tsd.sqt", "ac3e5a20ebd3235a" },
    };

    /// <summary>AY (ZXAYEMUL): 기준 프로그램 (zxay_emul_harness.cpp, 3000 프레임) 포트 쓰기 기록 SHA — (libzxtune 안 경로, 곡, SHA).</summary>
    private static readonly (string path, int song, string sha)[] AyRefs =
    {
        ("samples/chiptunes/AY-3-8910/ay/1bit_mod.ay", 0, "cd5b735367759212"),
        ("samples/chiptunes/AY-3-8910/ay/AYMD39.ay", 0, "060f4753c803aea2"),
        ("samples/chiptunes/AY-3-8910/ay/SongInLines5.ay", 0, "0ac4ad911f3fbbb7"),
        ("samples/chiptunes/AY-3-8910/ay/SongInLines5.ay", 3, "bea347348e79d88f"),
        ("samples/chiptunes/AY-3-8910/ay/SongInLines5.ay", 10, "2ab6ce5566c0aa31"),
        ("samples/chiptunes/AY-3-8910/ay/SongInLines5.ay_#9.AY", 0, "a069e9aef4fdf165"),
        ("emscripten/htdocs/music/Platoon.ay", 0, "e9d2710d0cb18235"),
        ("emscripten/htdocs/music/Platoon.ay", 5, "517b84c162452405"),
    };

    private static void RunAy(Action<string, bool, string> check)
    {
        string dir = SopTests.FindDir("_incoming");
        string z = dir == null ? null : Path.Combine(dir, "modizer-master", "libs", "libzxtune", "libzxtune");
        if (z == null || !Directory.Exists(z)) { Console.WriteLine("SKIP  AY (ZXAYEMUL) samples"); return; }
        foreach (var r in AyRefs)
        {
            string f = Path.Combine(z, r.path.Replace('/', Path.DirectorySeparatorChar));
            if (!File.Exists(f)) continue;
            var s = AyEmul.Parse(File.ReadAllBytes(f), r.song);
            string got = s == null ? "parse failed" : EupTests.Sha(System.Text.Encoding.ASCII.GetBytes(AyEmul.Trace(s, Frames)));
            check("AY " + Path.GetFileName(f) + " #" + (r.song + 1) + ": 60 s of Z80 port writes (tick-exact) identical to zxtune + z80ex", got == r.sha, got);
        }
        string pl = Path.Combine(z, "emscripten", "htdocs", "music", "Platoon.ay");
        if (File.Exists(pl))
        {
            var tr = ChipSongs.Tracks(pl);
            check("AY multi-song: file list expands 8 songs", ChipSongs.HasTracks(pl) && tr.Count == 8, tr.Count + " songs");
            var v = ChipSongs.Load(pl + "::1");
            var p = new VgmPlayer(); p.Start(v, 0, null);
            double peak = 0;
            var sw = System.Diagnostics.Stopwatch.StartNew();
            for (int i = 0; i < 44100 * 3; i++) { p.Step(); p.Generate(out double l, out double rr); peak = Math.Max(peak, Math.Abs(l) + Math.Abs(rr)); }
            check("AY load: self-running Z80 + AY plays (3 s)", v.IsPlayable && v.ChipSummary.Contains("Z80") && peak > 0.01 && v.LengthSeconds > 10,
                "[" + v.ChipSummary + "] " + v.LengthSeconds.ToString("0") + " s, peak " + peak.ToString("0.000") + ", " + sw.ElapsedMilliseconds + " ms, " + v.SourceFormat);
        }
    }

    public static void Run(Action<string, bool, string> check)
    {
        RunAy(check);
        var files = Files();
        if (files.Count == 0) { Console.WriteLine("SKIP  ZX tracker samples (_incoming/.../libzxtune/samples not found)"); return; }
        foreach (var f in files)
        {
            string name = Path.GetFileName(f);
            if (!Refs.TryGetValue(name, out string want)) continue;
            var t = ZxTrackers.Parse(File.ReadAllBytes(f), Path.GetExtension(f));
            string got = t == null ? "parse failed" : EupTests.Sha(System.Text.Encoding.ASCII.GetBytes(ZxTrackers.Trace(t, Frames)));
            check(t?.Format + " " + name + ": 60 s of AY registers identical to zxtune", got == want, got);
        }
        foreach (var ext in ZxTrackers.Extensions)
        {
            var f = files.FirstOrDefault(x => string.Equals(Path.GetExtension(x), ext, StringComparison.OrdinalIgnoreCase));
            if (f == null) continue;
            var v = ChipSongs.Load(f);
            check(ext + " load: AY 1.75 MHz, plays", v.IsPlayable && v.AyClock > 1749000 && v.AyClock < 1751000 && v.LengthSeconds > 5, "[" + v.ChipSummary + "] " + v.LengthSeconds.ToString("0.0") + " s, " + v.SourceFormat);
        }
    }

    public static List<string> Files()
    {
        string dir = SopTests.FindDir("_incoming");
        if (dir == null) return new List<string>();
        string s = Path.Combine(dir, "modizer-master", "libs", "libzxtune", "libzxtune", "samples", "chiptunes", "AY-3-8910");
        if (!Directory.Exists(s)) return new List<string>();
        return ZxTrackers.Extensions.SelectMany(e => Directory.GetFiles(Path.Combine(s, e.TrimStart('.')), "*" + e)).OrderBy(x => Path.GetFileName(x), StringComparer.Ordinal).ToList();
    }

    /// <summary>--aytrace 곡.ay 출력.txt 프레임 [곡]: 기준 프로그램 (zxay_emul_harness.cpp)과 같은 포트 쓰기 기록.</summary>
    public static int AyTraceCli(string[] args)
    {
        int song = args.Length > 4 ? int.Parse(args[4]) : 0;
        var s = AyEmul.Parse(File.ReadAllBytes(args[1]), song);
        if (s == null) { Console.WriteLine("parse failed"); return 1; }
        string t = AyEmul.Trace(s, int.Parse(args[3]));
        File.WriteAllText(args[2], t);
        Console.WriteLine("frames " + s.Frames + " trace " + EupTests.Sha(System.Text.Encoding.ASCII.GetBytes(t)));
        return 0;
    }

    /// <summary>--zxtrace 곡 출력.txt [프레임]: 기준 프로그램과 같은 기록.</summary>
    public static int TraceCli(string[] args)
    {
        int frames = args.Length > 3 ? int.Parse(args[3]) : Frames;
        var t = ZxTrackers.Parse(File.ReadAllBytes(args[1]), Path.GetExtension(args[1]));
        if (t == null) { Console.WriteLine("parse failed"); return 1; }
        string s = ZxTrackers.Trace(t, frames);
        File.WriteAllText(args[2], s);
        var (fr, loop) = TrackCursor.Info(t.Model);
        Console.WriteLine("frames " + fr + " loop " + loop + " trace " + EupTests.Sha(System.Text.Encoding.ASCII.GetBytes(s)));
        return 0;
    }
}
