using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using AdlibComposer.Audio.Chips;
using AdlibComposer.Formats;
using AdlibComposer.Formats.Pmd;

namespace AdlibComposer.SelfTest;

/// <summary>
/// M3-3b: PMD86 (P86) — PMDWin (pmdmini-master)의 pcm86 경로 · p86drv.cpp를 옮긴 것을 원본 기준 프로그램 (tests/refharness/pmdwin_harness.cpp) 기록과 대조.
/// </summary>
public static class P86Tests
{
    // PMDWin 기준 프로그램 기록 (60초, "use_p86 n" · "i" · "p…" 줄만, 끝의 "i" 뺌)의 SHA-256 앞 16자리. 2026-12-01: avg2 23곡 모두 120초까지 줄마다 같음.
    private static readonly (string song, string sha)[] Refs =
    {
        ("AVG2CHB_.M", "5cdfbb96081fa2f6"), ("AVG2KYB_.M", "3e7b49d5505abdb6"), ("AVG2AYB.M", "9b9e0cf6666f88f3"),
        ("AVG2S2B.M", "63b68f27b54ae373"), ("AVG2ELB_.M", "d1852d52a1ab4f86"),
    };
    // pmdwin_harness.cpp --mix86 CMLPCM9.P86 (pmdmini 판 음량표, 44,100Hz 3초) 출력 줄의 SHA.
    private const string MixRef = "a30103641fe44d06";

    private static string Sha16(string s) { return Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(Encoding.ASCII.GetBytes(s))).ToLowerInvariant().Substring(0, 16); }

    private static string Normalize(string trace)
    {
        var lines = trace.Replace("\r", "").Split('\n').Where(l => l.Length > 0 && (l.StartsWith("use_p86") || l == "i" || l[0] == 'p'))
            .Select(l => l.StartsWith("use_p86") ? l.Split(" pps")[0] : l).ToList();
        while (lines.Count > 0 && lines[^1] == "i") lines.RemoveAt(lines.Count - 1);
        return string.Join("\n", lines) + "\n";
    }

    public static void Run(Action<string, bool, string> check)
    {
        // P86 머리: 시작 = 파일 위치 − 0x610, 크기 24bit
        var f = new byte[P86Data.HeaderSize + 8];
        Encoding.ASCII.GetBytes("PCM86 DATA").CopyTo(f, 0);
        f[0x10] = 0x12; f[0x11] = 0x06; f[0x12] = 0; f[0x13] = 5; f[0x14] = 0; f[0x15] = 0;   // 음색 0: 0x612, 5
        var d = new P86Data();
        check("P86: header start = file offset - 0x610, 24-bit size", d.Load(f) && d.Start[0] == 2 && d.Size[0] == 5 && d.Pcm.Length == 8, d.Start[0] + " " + d.Size[0]);

        // 섞기: 음량 15 · 가운데 · 원래 속도 (o3g = 16.54kHz × 1.0 → 44.1kHz에서 0.375걸음)
        var chip = new P86Chip(d, 44100);
        f[P86Data.HeaderSize + 2] = 0x40;   // +64
        d.Load(f);
        chip.Write(0, P86Recorder.FnNeiro, 0); chip.Write(0, P86Recorder.FnPan, 3); chip.Write(0, P86Recorder.FnVol, 15);
        chip.Write(0, P86Recorder.FnOnteiLo, 0); chip.Write(0, P86Recorder.FnOnteiHi, 1 | 4 << 8); chip.Write(0, P86Recorder.FnPlay, 0);
        chip.Generate(out int l0, out int r0);
        check("P86 chip: linear volume table (sample x vol x 16), centre pan", l0 == 64 * 15 * 16 && r0 == l0, l0 + " " + r0);
        int n = 1; for (; n < 100 && chip.ChannelActive(0); n++) chip.Generate(out _, out _);
        check("P86 chip: stops at end of sample (5 bytes at 0.375/step)", n > 5 && n < 20, n.ToString());

        string inc = SopTests.FindDir("_incoming");
        string dir = inc == null ? null : Path.Combine(inc, "Hootarchive", "pc98");
        string zip = dir == null ? null : Path.Combine(dir, "avg2.zip");
        if (zip == null || !File.Exists(zip)) { Console.WriteLine("SKIP  P86 real files (_incoming/Hootarchive/pc98/avg2.zip not found)"); return; }
        string folder = ZipFolder.Extract(zip);
        string Find(string name) { return Directory.GetFiles(folder, "*", SearchOption.AllDirectories).FirstOrDefault(x => string.Equals(Path.GetFileName(x), name, StringComparison.OrdinalIgnoreCase)); }

        int same = 0, tried = 0; var diffs = new List<string>();
        foreach (var (song, sha) in Refs)
        {
            string p = Find(song);
            if (p == null) { diffs.Add(song + " missing"); continue; }
            tried++;
            string got = Sha16(Normalize(PmdFormat.TraceP86(File.ReadAllBytes(p), PcFiles.Finder(p), 60)));
            if (got == sha) same++; else diffs.Add(song + " " + got);
        }
        check("P86: PMD86 part calls identical to PMDWin pcm86main (60 s, " + tried + " songs)", tried > 0 && same == tried && diffs.Count == 0, same + "/" + tried + (diffs.Count > 0 ? " — " + string.Join("; ", diffs) : ""));

        string bank = Find("CMLPCM9.P86");
        string mix = bank == null ? "" : Sha16(Mix(File.ReadAllBytes(bank), true));
        check("P86: mixing identical to PMDWin p86drv.cpp Mix (pmdmini volume table, 3 s)", mix == MixRef, mix);

        // 재생: P86을 고르고 (메모 CMLPCM9.P86), 86 PCM 칩이 소리를 냄
        string s1 = Find("AVG2CHB_.M");
        if (s1 != null)
        {
            var v = PmdFormat.Render(File.ReadAllBytes(s1), PcFiles.Finder(s1), "AVG2CHB_", out string info, 20);
            check("P86: render picks P86 (memo .P86) and records 86 PCM calls", v.P86 != null && v.SourceFormat.StartsWith("PMD86") && info.Contains("p86 calls="), v.SourceFormat + " | " + info);
            // 같은 곡을 86 PCM 없이 (DAh 무시) 재생한 것과의 차이 = 86 PCM 소리
            double Diff()
            {
                var a = new AdlibComposer.Audio.VgmPlayer(); a.Start(v, 0, null);
                var w = PmdFormat.Render(File.ReadAllBytes(s1), PcFiles.Finder(s1), "AVG2CHB_", out _, 20);
                w.P86 = null;
                var b = new AdlibComposer.Audio.VgmPlayer(); b.Start(w, 0, null);
                double sum = 0;
                for (int i = 0; i < 44100 * 10; i++)
                {
                    a.Step(); a.Generate(out double l1, out double r1);
                    b.Step(); b.Generate(out double l2, out double r2);
                    sum += (l1 - l2) * (l1 - l2);
                }
                return Math.Sqrt(sum / (44100 * 10));
            }
            double diff = Diff();
            check("P86: VgmPlayer plays the 86 PCM part (DAh commands)", diff > 0.001, diff.ToString("0.0000"));
        }
    }
    /// <summary>--p86trace 곡 출력 [초]: PMDWin 기준과 같은 형식 (use_p86 줄 · 타이머 B마다 "i" · P86 호출 "p…").</summary>
    public static int TraceCli(string[] args)
    {
        double sec = args.Length > 3 ? double.Parse(args[3], System.Globalization.CultureInfo.InvariantCulture) : 60;
        File.WriteAllText(args[2], PmdFormat.TraceP86(File.ReadAllBytes(args[1]), PcFiles.Finder(args[1]), sec));
        return 0;
    }

    /// <summary>pmdwin_harness.cpp --mix86과 같은 차례의 호출 → 44,100Hz 3초 "왼 오른" 줄. oldTable = pmdmini 판 음량표 (원본 대조용).</summary>
    public static string Mix(byte[] bank, bool oldTable)
    {
        var data = new P86Data();
        if (!data.Load(bank)) return "load failed\n";
        var chip = new P86Chip(data, 44100, oldTable);
        var rec = new List<(int fn, int v)>();
        void W(int fn, int v) { chip.Write(0, fn, v); }
        void Neiro(int n) { W(P86Recorder.FnNeiro, n); }
        void Pan(int f, int d) { W(P86Recorder.FnPan, (f & 0xff) | (d & 0xff) << 8); }
        void Vol(int v) { W(P86Recorder.FnVol, v); }
        void Ontei(int r, uint o) { W(P86Recorder.FnOnteiLo, (int)(o & 0xffff)); W(P86Recorder.FnOnteiHi, (int)(o >> 16) | r << 8); }
        void Loop(int a, int b, int c, bool adpcm) { W(P86Recorder.FnLoopStart, a); W(P86Recorder.FnLoopEnd, b); W(adpcm ? P86Recorder.FnReleaseAdpcm : P86Recorder.FnRelease, c); }
        var sb = new StringBuilder();
        int pos = 0;
        void Run(int n) { for (int i = 0; i < n; i++) { chip.Generate(out int l, out int r); sb.Append(l).Append(' ').Append(r).Append('\n'); } pos += n; }
        Neiro(0); Pan(3, 0); Vol(12); Ontei(4, 0x4AADC & 0x1fffff); W(P86Recorder.FnPlay, 0); Run(22050);
        Neiro(1); Pan(1, 64); Loop(100, -50, 0x8000 - 0x10000, false); Vol(15); Ontei(5, 0x10000); W(P86Recorder.FnPlay, 0); Run(22050);
        W(P86Recorder.FnKeyoff, 0); Run(11025);
        Neiro(2); Pan(2 | 4, 100); Loop(-200, 0, 300, false); Vol(9); Ontei(3, 0xAADC); W(P86Recorder.FnPlay, 0); Run(22050);
        W(P86Recorder.FnKeyoff, 0); Run(22050);
        Neiro(0); Pan(7, 0); Loop(2, -1, 0x8000 - 0x10000, true); Vol(5); Ontei(7, 0x1C000); W(P86Recorder.FnPlay, 0); Run(44100 * 3 - pos);
        return sb.ToString();
    }

    /// <summary>--pmdopna 곡 출력.raw 초: OPNA (이 프로그램 YM2608)만 44,100Hz 스테레오 16bit — PMDWin (fmgen) 출력과 크기 비교용 (P86Chip.FmBalance).</summary>
    public static int OpnaCli(string[] args)
    {
        double sec = double.Parse(args[3], System.Globalization.CultureInfo.InvariantCulture);
        var v = PmdFormat.Render(File.ReadAllBytes(args[1]), PcFiles.Finder(args[1]), "x", out _, sec);
        var chip = new OpnChip(OpnChip.Variant.Ym2608, v.Ym2608Clock);
        chip.Reset();
        double ratio = chip.NativeRate / 44100.0, due = 0, frac = 0;
        long made = 0;
        int pl = 0, pr = 0, cl = 0, cr = 0;
        var d = v.Data;
        using (var o = new BinaryWriter(File.Create(args[2])))
        {
            for (int p = v.DataOffset; p < v.DataEnd && d[p] != 0x66;)
            {
                int c = d[p], wait = 0;
                if (c == 0x56) chip.Write(0, d[p + 1], d[p + 2]);
                else if (c == 0x57) chip.Write(1, d[p + 1], d[p + 2]);
                else if (c == 0x61) wait = d[p + 1] | d[p + 2] << 8;
                else if (c == 0x62) wait = 735; else if (c == 0x63) wait = 882;
                else if (c >= 0x70 && c <= 0x7F) wait = (c & 15) + 1;
                due += wait;
                for (; made < (long)due; made++)
                {
                    // 칩 속도 → 44,100Hz (VgmPlayer처럼 직선 보간)
                    frac += ratio;
                    while (frac >= 1) { pl = cl; pr = cr; chip.Generate(out cl, out cr); frac -= 1; }
                    o.Write(AdlibComposer.Audio.SoundChips.Clip((int)(pl + (cl - pl) * frac)));
                    o.Write(AdlibComposer.Audio.SoundChips.Clip((int)(pr + (cr - pr) * frac)));
                }
                int len = VgmFormat.CommandLength(d, p);
                if (len <= 0) break;
                p += len;
            }
        }
        return 0;
    }

    /// <summary>--p86mix 묶음.P86 출력 [new]: 기본은 pmdmini 판 음량표 (기준 프로그램과 같게).</summary>
    public static int MixCli(string[] args)
    {
        File.WriteAllText(args[2], Mix(File.ReadAllBytes(args[1]), !(args.Length > 3 && args[3] == "new")));
        return 0;
    }
}
