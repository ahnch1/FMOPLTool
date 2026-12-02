using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AdlibComposer.Audio;
using AdlibComposer.Formats;

namespace AdlibComposer.SelfTest;

/// <summary>
/// AHX · HVL (hvl_replay 옮김): 만든 시험 곡 (AHX 판 0 · 1, HVL 판 0 · 1, 4~8채널, 속도 배수, 부곡)으로 원본 기준 프로그램 (tests/refharness/hvl_harness.cpp)의
/// 44,100Hz 출력 SHA와 같은지, 불러오기 · 곡 목록 · 길이.
/// </summary>
public static class HvlTests
{
    /// <summary>기준 프로그램 출력 SHA (곡 k, 부곡, AHX 스테레오, 초).</summary>
    private static readonly (int k, int song, int stereo, double sec, string sha)[] Refs =
    {
        (0, 0, 1, 60, "ae15439170bc3d0d"),
        (1, 0, 1, 60, "231c0653234be754"),
        (1, 1, 1, 60, "b33ca9568ec67621"),
        (2, 0, 0, 60, "266aaef1878795ee"),
        (3, 0, 1, 60, "543c0a6b31a7a5f8"),
        (4, 0, 1, 60, "1882594e8d1c1f6b"),
        (5, 0, 1, 60, "105662ad56036c77"),
    };

    public const int Songs = 6;

    public static void Run(Action<string, bool, string> check)
    {
        // 읽기
        var a0 = Hvl.Parse(MakeSong(0));
        check("AHX parse: THX v0, 4 channels, instruments, positions", a0 != null && !a0.IsHvl && a0.Channels == 4 && a0.InstrumentNr == 6 && a0.PositionNr > 0, a0 == null ? "null" : a0.Name + " " + a0.PositionNr);
        var h3 = Hvl.Parse(MakeSong(3));
        check("HVL parse: v1, 8 channels, mix gain, stereo", h3 != null && h3.IsHvl && h3.Channels == 8 && h3.Version == 1 && h3.MixGain == (90 << 8) / 100, h3 == null ? "null" : h3.Channels + " ch");
        check("AHX / HVL parse rejects other data", Hvl.Parse(new byte[64]) == null && Hvl.Parse(System.Text.Encoding.ASCII.GetBytes("HVL\u0005" + new string('\0', 60))) == null, "");

        // 원본과 표본 하나까지
        foreach (var r in Refs)
        {
            if (r.sha.Length == 0) continue;
            var pcm = Hvl.RenderPcm(MakeSong(r.k), r.song, r.sec, r.stereo);
            string s = EupTests.Sha(pcm);
            check("AHX/HVL test song " + r.k + " (song " + r.song + ", stereo " + r.stereo + "): " + r.sec + " s identical to hvl_replay", s == r.sha, s);
        }

        // 불러오기 · 곡 목록 · 길이
        string dir = Path.Combine(Path.GetTempPath(), "fmopl_hvl_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try
        {
            string f1 = Path.Combine(dir, "test1.ahx"), f0 = Path.Combine(dir, "test0.ahx");
            File.WriteAllBytes(f1, MakeSong(1));
            File.WriteAllBytes(f0, MakeSong(0));
            var tr = ChipSongs.Tracks(f1);
            check("AHX with subsong: file list shows main song + subsong", ChipSongs.HasTracks(f1) && tr.Count == 2 && !ChipSongs.HasTracks(f0), tr.Count + " tracks");
            var v = ChipSongs.Load(f1 + "::1");
            var p = new VgmPlayer(); p.Start(v, 0, null);
            double peak = 0;
            for (int i = 0; i < 44100 * 2; i++) { p.Step(); p.Generate(out double l, out double rr); peak = Math.Max(peak, Math.Abs(l) + Math.Abs(rr)); }
            check("AHX load: self-running chip plays, length from song end + fade", v.IsPlayable && v.ChipSummary.Contains("AHX") && v.LengthSeconds > 3 && v.FadeSeconds == Hvl.FadeSeconds && peak > 0.01,
                "[" + v.ChipSummary + "] " + v.LengthSeconds.ToString("0.0") + " s, peak " + peak.ToString("0.000") + ", " + v.SourceFormat);
            Hvl.Render(MakeSong(1), 0, out int irqs);
            // 곡 1: 위치 8개 × 16줄 × 속도 6, 배수 2 → 8 × 16 × 6 = 768 irq (끝 = 위치 8 → 되돌아감)
            check("AHX length = hvl_GetPlayTime irqs (8 positions × 16 rows × speed 6)", irqs == 8 * 16 * 6, irqs.ToString());
        }
        finally { try { Directory.Delete(dir, true); } catch (IOException) { } }
    }

    // ------------------------------------------------------------ 시험 곡

    private sealed class Rng
    {
        private uint s;
        public Rng(int seed) { s = (uint)seed * 2654435761u + 1; }
        public int Next(int n) { s = s * 1664525 + 1013904223; return (int)((s >> 8) % (uint)n); }
    }

    private sealed class Ple { public int Wave, Fixed, Note, Fx0, P0, Fx1, P1; }

    private sealed class Ins
    {
        public string Name;
        public int Vol = 64, WaveLen = 3, FilterSpeed, FilterLower = 1, FilterUpper = 63, Af = 1, Av = 64, Df = 10, Dv = 48, Sf = 10, Rf = 20, Rv = 0;
        public int VibDelay, VibDepth, VibSpeed, HardCut, HardCutRelease, SqLower = 0x20, SqUpper = 0x40, SqSpeed = 1, PlSpeed = 2;
        public List<Ple> Pl = new List<Ple>();
    }

    /// <summary>
    /// 시험 곡 k: 0 = AHX 판 0, 1 = AHX 판 1 (부곡 하나, 속도 배수 2), 2 = AHX 판 1 (위치 뛰기 · 끝 F00), 3 = HVL 판 1 8채널 (링 변조 · 팬 · EF1),
    /// 4 = HVL 판 0 4채널 (잡음 · 필터 · 사각 변조), 5 = HVL 판 1 6채널 (속도 배수 3, 하드 컷, 음 늦춤 · 자르기).
    /// </summary>
    public static byte[] MakeSong(int k)
    {
        bool hvl = k >= 3;
        int ver = k == 0 || k == 4 ? 0 : 1;
        int chans = k == 3 ? 8 : k == 5 ? 6 : 4;
        int mult = k == 1 ? 2 : k == 5 ? 3 : 1;
        var rng = new Rng(17 + k * 101);
        var ins = Instruments(k, hvl);
        int trkl = 16, posn = 8, trkn = 9;
        // 트랙: 0 = 비움 (머리 깃발), 1~9 = 음 + 효과
        var tracks = new List<int[,]>();
        for (int t = 0; t <= trkn; t++)
        {
            var st = new int[trkl, 6];
            if (t > 0)
                for (int j = 0; j < trkl; j++)
                {
                    if (rng.Next(3) == 0) continue;
                    st[j, 0] = 13 + rng.Next(36);
                    st[j, 1] = 1 + rng.Next(ins.Count);
                    PickFx(rng, k, hvl, t, j, trkl, out st[j, 2], out st[j, 3]);
                    if (hvl && rng.Next(3) == 0) PickFx(rng, k, hvl, t, j, trkl, out st[j, 4], out st[j, 5]);
                    // 원본 버그 피하기: 하드 컷 놓기 악기 (4)를 싣는 줄의 음 자르기 (ECx)는 놓기 길이 0으로 나눔 (원본이 멈춤)
                    for (int f = 2; f <= 4; f += 2)
                        if (st[j, 1] == 4 && st[j, f] == 0xe && (st[j, f + 1] & 0xf0) == 0xc0) { st[j, f] = 0; st[j, f + 1] = 0; }
                }
            tracks.Add(st);
        }
        // 마지막 위치 끝: 곡 2 = F00 (멈춤)
        if (k == 2) { tracks[9][trkl - 1, 2] = 0xf; tracks[9][trkl - 1, 3] = 0; }
        if (k == 2) { tracks[3][5, 2] = 0xb; tracks[3][5, 3] = 0x05; }   // 위치 5로 뛰기 (앞으로)
        if (k == 3) { tracks[2][7, 2] = 0xd; tracks[2][7, 3] = 0x04; } // 다음 위치 4줄부터
        // 첫 줄: 속도 6
        tracks[1][0, 2] = 0xf; tracks[1][0, 3] = 6;
        var pos = new int[posn, chans, 2];
        for (int i = 0; i < posn; i++)
            for (int c = 0; c < chans; c++)
            {
                pos[i, c, 0] = i == 0 && c == 0 ? 1 : (k == 2 && i == posn - 1 && c == 0 ? 9 : rng.Next(trkn + 1));
                pos[i, c, 1] = rng.Next(5) == 0 ? rng.Next(13) - 6 : 0;
            }
        if (k == 2) pos[posn - 1, 0, 0] = 9;
        var subs = k == 1 ? new[] { 4 } : new int[0];

        var b = new List<byte>();
        b.AddRange(System.Text.Encoding.ASCII.GetBytes(hvl ? "HVL" : "THX"));
        b.Add((byte)ver);
        b.Add(0); b.Add(0);   // 이름 자리 (나중에)
        b.Add((byte)(0x80 | ((mult - 1) << 5) | (posn >> 8)));
        b.Add((byte)posn);
        int restart = k == 3 ? 2 : 1;
        if (hvl) { b.Add((byte)(((chans - 4) << 2) | (restart >> 8))); b.Add((byte)restart); }
        else { b.Add((byte)(restart >> 8)); b.Add((byte)restart); }
        b.Add((byte)trkl); b.Add((byte)trkn); b.Add((byte)ins.Count); b.Add((byte)subs.Length);
        if (hvl) { b.Add(90); b.Add((byte)(k == 4 ? 3 : 2)); }
        foreach (var s in subs) { b.Add((byte)(s >> 8)); b.Add((byte)s); }
        for (int i = 0; i < posn; i++)
            for (int c = 0; c < chans; c++) { b.Add((byte)pos[i, c, 0]); b.Add(unchecked((byte)(sbyte)pos[i, c, 1])); }
        for (int t = 1; t <= trkn; t++)
            for (int j = 0; j < trkl; j++)
            {
                var st = tracks[t];
                if (hvl)
                {
                    if (st[j, 0] == 0 && st[j, 1] == 0 && st[j, 2] == 0 && st[j, 3] == 0 && st[j, 4] == 0 && st[j, 5] == 0) { b.Add(0x3f); continue; }
                    b.Add((byte)st[j, 0]); b.Add((byte)st[j, 1]); b.Add((byte)((st[j, 2] << 4) | st[j, 4])); b.Add((byte)st[j, 3]); b.Add((byte)st[j, 5]);
                }
                else
                {
                    b.Add((byte)((st[j, 0] << 2) | (st[j, 1] >> 4)));
                    b.Add((byte)(((st[j, 1] & 0xf) << 4) | st[j, 2]));
                    b.Add((byte)st[j, 3]);
                }
            }
        foreach (var x in ins)
        {
            b.Add((byte)x.Vol);
            b.Add((byte)(((x.FilterSpeed & 0x1f) << 3) | x.WaveLen));
            b.Add((byte)x.Af); b.Add((byte)x.Av); b.Add((byte)x.Df); b.Add((byte)x.Dv); b.Add((byte)x.Sf); b.Add((byte)x.Rf); b.Add((byte)x.Rv);
            b.Add(0); b.Add(0); b.Add(0);
            b.Add((byte)(((x.FilterSpeed & 0x20) << 2) | x.FilterLower));
            b.Add((byte)x.VibDelay);
            b.Add((byte)((x.HardCutRelease << 7) | (x.HardCut << 4) | x.VibDepth));
            b.Add((byte)x.VibSpeed); b.Add((byte)x.SqLower); b.Add((byte)x.SqUpper); b.Add((byte)x.SqSpeed); b.Add((byte)x.FilterUpper);
            b.Add((byte)x.PlSpeed); b.Add((byte)x.Pl.Count);
            foreach (var e in x.Pl)
            {
                if (hvl)
                {
                    b.Add((byte)e.Fx0); b.Add((byte)((e.Fx1 << 3) | e.Wave)); b.Add((byte)((e.Fixed << 6) | e.Note)); b.Add((byte)e.P0); b.Add((byte)e.P1);
                }
                else
                {
                    int Code(int f) { return f == 12 ? 6 : f == 15 ? 7 : f; }
                    b.Add((byte)((Code(e.Fx1) << 5) | (Code(e.Fx0) << 2) | (e.Wave >> 1)));
                    b.Add((byte)(((e.Wave & 1) << 7) | (e.Fixed << 6) | e.Note));
                    b.Add((byte)e.P0); b.Add((byte)e.P1);
                }
            }
        }
        int nameAt = b.Count;
        b[4] = (byte)(nameAt >> 8); b[5] = (byte)nameAt;
        b.AddRange(System.Text.Encoding.ASCII.GetBytes("Test song " + k)); b.Add(0);
        foreach (var x in ins) { b.AddRange(System.Text.Encoding.ASCII.GetBytes(x.Name)); b.Add(0); }
        return b.ToArray();
    }

    private static void PickFx(Rng rng, int k, bool hvl, int t, int j, int trkl, out int fx, out int p)
    {
        fx = 0; p = 0;
        switch (rng.Next(16))
        {
            case 0: fx = 1; p = 1 + rng.Next(8); break;              // 위로
            case 1: fx = 2; p = 1 + rng.Next(8); break;              // 아래로
            case 2: fx = 3; p = 4 + rng.Next(20); break;             // 음으로 미끄러짐
            case 3: fx = 4; p = rng.Next(2) == 0 ? 1 + rng.Next(0x3f) : 0x41 + rng.Next(0x3e); break;   // 필터
            case 4: fx = 5; p = rng.Next(2) == 0 ? 0x10 : 0x02; break;
            case 5: if (hvl || k > 0) { fx = 7; p = rng.Next(256); } break;   // 팬
            case 6: fx = 9; p = rng.Next(0x40); break;               // 사각 자리
            case 7: fx = 0xa; p = rng.Next(2) == 0 ? 0x20 : 0x03; break;
            case 8: fx = 0xc; p = new[] { rng.Next(0x41), 0x50 + rng.Next(0x41), 0xa0 + rng.Next(0x41) }[rng.Next(3)]; break;
            case 9: fx = 0xe; p = 0x10 | rng.Next(16); break;        // 미세 위로
            case 10: fx = 0xe; p = 0x20 | rng.Next(16); break;
            case 11: fx = 0xe; p = 0x40 | rng.Next(16); break;       // 비브라토 깊이
            case 12: fx = 0xe; p = (rng.Next(2) == 0 ? 0xa0 : 0xb0) | rng.Next(16); break;
            case 13: fx = 0xe; p = 0xc0 | (1 + rng.Next(4)); break;  // 음 자르기
            case 14: fx = 0xe; p = 0xd0 | (1 + rng.Next(4)); break;  // 음 늦춤
            case 15: if (hvl && k != 4) { fx = 0xe; p = 0xf1; } break;   // 1.5: 조옮김 고정
        }
    }

    private static List<Ins> Instruments(int k, bool hvl)
    {
        var l = new List<Ins>();
        // 1: 세모 + 필터 오르내림
        var a = new Ins { Name = "tri filter", WaveLen = 2, FilterSpeed = 3, FilterLower = 8, FilterUpper = 50, VibDelay = 4, VibDepth = 3, VibSpeed = 12 };
        a.Pl.Add(new Ple { Wave = 1, Fx0 = 4, P0 = 0xf0 });
        a.Pl.Add(new Ple { Wave = 0, Fx0 = 0, P0 = 20 });
        l.Add(a);
        // 2: 톱니 + 음표 아르페지오 · 성능 미끄럼
        var s = new Ins { Name = "saw arp", WaveLen = 4, Af = 3, Av = 60, Df = 6, Dv = 40, Sf = 4, Rf = 12, Rv = 0, PlSpeed = 1 };
        s.Pl.Add(new Ple { Wave = 2, Note = 0 });
        s.Pl.Add(new Ple { Note = 4, Fx0 = 1, P0 = 3 });
        s.Pl.Add(new Ple { Note = 7, Fx0 = 2, P0 = 2 });
        s.Pl.Add(new Ple { Note = 0, Fx0 = 5, P0 = 1 });
        l.Add(s);
        // 3: 사각 변조
        var q = new Ins { Name = "pwm", WaveLen = 5, SqLower = 0x10, SqUpper = 0x70, SqSpeed = 2, Af = 2, Av = 50, Df = 20, Dv = 30, Sf = 30, Rf = 30 };
        q.Pl.Add(new Ple { Wave = 3, Fx0 = 4, P0 = 0x0f, Fx1 = 3, P1 = 0x30 });
        q.Pl.Add(new Ple { Fx0 = 12, P0 = 0x60 });
        l.Add(q);
        // 4: 잡음 북 (고정 음, 빠른 감쇠, 하드 컷)
        var n = new Ins { Name = "noise", WaveLen = 1, Af = 1, Av = 64, Df = 3, Dv = 10, Sf = 1, Rf = 4, Rv = 0, HardCut = 2, HardCutRelease = 1, PlSpeed = 1 };
        n.Pl.Add(new Ple { Wave = 4, Fixed = 1, Note = 30 });
        n.Pl.Add(new Ple { Wave = 1, Fixed = 1, Note = 12, Fx0 = 2, P0 = 8 });
        n.Pl.Add(new Ple { Fx0 = 15, P0 = 3 });
        l.Add(n);
        // 5: 세모 + 필터 고정 · 사각 · 판 0이면 필터 켬 지워짐
        var f = new Ins { Name = "filter", WaveLen = 3, FilterSpeed = 40, FilterLower = 4, FilterUpper = 60, HardCut = 3, VibDepth = 5, VibSpeed = 20 };
        f.Pl.Add(new Ple { Wave = 1, Fx0 = 4, P0 = 0x1f, Fx1 = 0, P1 = 40 });
        f.Pl.Add(new Ple { Wave = 3, Fx0 = 3, P0 = 0x20 });
        f.Pl.Add(new Ple { Wave = 2, Fx0 = 0, P0 = 10 });
        l.Add(f);
        // 6: HVL = 링 변조 · 팬 / AHX = 톱니 + 부피
        var r = new Ins { Name = hvl ? "ring" : "saw vol", WaveLen = 3, Af = 4, Av = 64, Df = 8, Dv = 50, Sf = 8, Rf = 8, Rv = 10 };
        if (hvl)
        {
            r.Pl.Add(new Ple { Wave = 2, Fx0 = 7, P0 = 0x8c, Fx1 = 9, P1 = 0xc0 });
            r.Pl.Add(new Ple { Fx0 = 8, P0 = 0x18, Fx1 = 9, P1 = 0x40 });
            r.Pl.Add(new Ple { Fx0 = 7, P0 = 0 });
        }
        else
        {
            r.Pl.Add(new Ple { Wave = 2, Fx0 = 12, P0 = 0xb0 });
            r.Pl.Add(new Ple { Fx0 = 12, P0 = 0x30 });
        }
        l.Add(r);
        return l;
    }

    // ------------------------------------------------------------ 기준 프로그램 대조 (명령줄)

    /// <summary>--hvlmake 폴더: 시험 곡 0~5 (test0.ahx … test5.hvl).</summary>
    public static int Make(string dir)
    {
        Directory.CreateDirectory(dir);
        for (int k = 0; k < Songs; k++) File.WriteAllBytes(Path.Combine(dir, "test" + k + (k >= 3 ? ".hvl" : ".ahx")), MakeSong(k));
        return 0;
    }

    /// <summary>--hvlpcm 곡 출력.pcm 초 [부곡] [AHX스테레오]: 기준 프로그램과 같은 출력.</summary>
    public static int PcmCli(string[] args)
    {
        double sec = double.Parse(args[3], System.Globalization.CultureInfo.InvariantCulture);
        int song = args.Length > 4 ? int.Parse(args[4]) : 0, st = args.Length > 5 ? int.Parse(args[5]) : 1;
        var pcm = Hvl.RenderPcm(File.ReadAllBytes(args[1]), song, sec, st, args.Length > 6 ? Convert.ToInt32(args[6], 16) : 0);
        File.WriteAllBytes(args[2], pcm);
        Console.WriteLine("pcm " + EupTests.Sha(pcm));
        return 0;
    }
}
