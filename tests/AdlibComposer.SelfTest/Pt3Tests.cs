using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AdlibComposer.Audio;
using AdlibComposer.Formats;

namespace AdlibComposer.SelfTest;

/// <summary>
/// PT3 (libpt3 옮김): _incoming의 실제 PT3 (zxtune 견본 · modizer 견본, 터보사운드 포함)이 기준 프로그램 (tests/refharness/pt3_harness.c)의
/// 프레임마다 AY 레지스터 기록 SHA와 같은지, 불러오기 (AY 하나 · 둘, 루프).
/// </summary>
public static class Pt3Tests
{
    public const int Frames = 3000;   // 60초

    /// <summary>기준 프로그램 기록 SHA (파일 이름 → SHA, 3000 프레임).</summary>
    private static readonly Dictionary<string, string> Refs = new Dictionary<string, string>
    {
        { "Lat_mix2.pt3", "838431be43401ad9" },
        { "Speccy2.pt3", "387374e390e5ac74" },
        { "WeBberTS.pt3", "180b62437be8b652" },
        { "Cj Splinter - World of Dizzy (Ring of Zaks) (2013).pt3", "705251aaf5d0a535" },
        { "Cj Splinter, MmcM - Stellar one (2011) (DiHalt 2011, 1).pt3", "8b1277b494d36f71" },
        { "KUVO - Say goodbye (6ch) (2023).pt3", "76a050e9c7b3ffd6" },
        { "Pator - Last Minute Accident (2023) (speccy.pl party 2023.1, 1).pt3", "90ebb9f5ee6e5fa8" },
        { "Sauron - OOOPS!.pt3", "568cbd10e7d76dad" },
    };

    public static void Run(Action<string, bool, string> check)
    {
        var files = Files();
        if (files.Count == 0) { Console.WriteLine("SKIP  PT3 real files (_incoming not found)"); return; }
        foreach (var f in files)
        {
            string name = Path.GetFileName(f);
            if (!Refs.TryGetValue(name, out string want)) continue;
            string got = EupTests.Sha(System.Text.Encoding.ASCII.GetBytes(Pt3Format.Trace(File.ReadAllBytes(f), Frames)));
            check("PT3 " + name + ": 60 s of AY registers identical to libpt3", got == want, got);
        }
        // 불러오기: 하나짜리 · 터보사운드
        var one = files.FirstOrDefault(f => Path.GetFileName(f) == "Speccy2.pt3");
        if (one != null)
        {
            var v = ChipSongs.Load(one);
            check("PT3 load: AY 1.75 MHz, loop, plays", v.IsPlayable && v.AyClock > 1749000 && v.AyClock < 1751000 && v.AyClock2 == 0 && v.LengthSeconds > 10 && v.LoopOffset > 0,
                "[" + v.ChipSummary + "] " + v.LengthSeconds.ToString("0.0") + " s, " + v.SourceFormat);
        }
        var ts = files.FirstOrDefault(f => File.ReadAllBytes(f).Length > 4 && System.Text.Encoding.ASCII.GetString(File.ReadAllBytes(f), File.ReadAllBytes(f).Length - 4, 4) == "02TS");
        if (ts != null)
        {
            var v = ChipSongs.Load(ts);
            check("PT3 TurboSound (02TS): two AY chips", v.AyClock2 > 0 && v.ChipSummary.Contains("×2"), "[" + v.ChipSummary + "] " + v.SourceFormat);
        }
    }

    public static List<string> Files()
    {
        string dir = SopTests.FindDir("_incoming");
        if (dir == null) return new List<string>();
        return Directory.GetFiles(dir, "*.pt3", SearchOption.AllDirectories).OrderBy(x => Path.GetFileName(x), StringComparer.Ordinal).ToList();
    }

    /// <summary>--pt3trace 곡 출력.txt [프레임]: 기준 프로그램과 같은 기록.</summary>
    public static int TraceCli(string[] args)
    {
        int frames = args.Length > 3 ? int.Parse(args[3]) : Frames;
        string t = Pt3Format.Trace(File.ReadAllBytes(args[1]), frames);
        File.WriteAllText(args[2], t);
        Console.WriteLine("trace " + EupTests.Sha(System.Text.Encoding.ASCII.GetBytes(t)));
        return 0;
    }
}
