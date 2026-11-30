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

    public static void Run(Action<string, bool, string> check)
    {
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
