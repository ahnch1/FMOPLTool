using System;
using System.IO;
using System.Linq;
using AdlibComposer.Audio;
using AdlibComposer.Audio.Chips;
using AdlibComposer.Audio.Cpu;
using AdlibComposer.Formats;

namespace AdlibComposer.SelfTest;

/// <summary>hoot 타이토 ZN · G-Net ZOOM (HootTaitoZoom, MN10200 + ZSG-2): MN10200 · ZSG-2 자체 검사 + 실제 zip, 진단 (HOOT_ZIP · HOOT_SONGS · HOOT_PC · HOOT_WAV · HOOT_PEEK 주소,길이).</summary>
public static class HootTaitoZoomTests
{
    public static void Run(Action<string, bool, string> check)
    {
        check("hoot taito zn · gnet: playable, own board", HootArchive.Playable("taito", "zn") && HootArchive.Playable("taito", "gnet") && HootTaitoZoom.Handles("Taito", "gnet") && !HootTaitoZoom.Handles("capcom", "zn"), "");
        CpuCheck(check);
        ZsgCheck(check);
        string root = SopTests.FindDir("_incoming");
        string want = Environment.GetEnvironmentVariable("HOOT_ZIP");
        foreach (string name in want != null ? want.Split(',') : new[] { "raystorm", "raycris" })
        {
            string zip = root == null ? null : Path.Combine(root, "Hootarchive", "roms", name + ".zip");
            if (zip == null || !File.Exists(zip)) { Console.WriteLine("SKIP  hoot " + name + " (zip not found)"); continue; }
            string dir = ZipFolder.Extract(zip);
            var all = Directory.GetFiles(dir, "*" + HootArchive.Extension).Select(HootArchive.Load).Where(x => HootTaitoZoom.Handles(x.Driver, x.Type)).ToList();
            if (all.Count == 0) { check("hoot " + name + ": .hoot entry", false, "none"); continue; }
            foreach (var hoot in all)
            {
                if (hoot.Titles.Count == 0) continue;
                if (Environment.GetEnvironmentVariable("HOOT_SONGS") != null)
                {
                    foreach (var t in hoot.Titles) Console.WriteLine("  " + hoot.Archive + " 0x" + t.Code.ToString("X2") + " " + Measure(hoot, dir, t.Code, Environment.GetEnvironmentVariable("HOOT_SEC") is string sec ? double.Parse(sec) : 8).note + " | " + t.Title);
                    continue;
                }
                // "Stop" · "[STOP]" = 멈춤 명령 (소리 없음이 맞음). raystorm 0x00 (타이틀)은 드라이버가 곡 0을 멈춤으로 봐 무음 — 알려진 빈틈 (docs/total-todo.md p4-d)
                var first = hoot.Titles.First(t => t.Title.IndexOf("stop", StringComparison.OrdinalIgnoreCase) < 0 && !(hoot.Archive == "raystorm" && t.Code == 0));
                var r = Measure(hoot, dir, first.Code, 8);
                check("hoot " + hoot.Archive + ": song 0x" + first.Code.ToString("X2") + " makes sound in 8 s", r.sound, r.note);
            }
        }
    }

    private sealed class Mem : IMn10200Bus
    {
        public readonly byte[] M = new byte[0x1000000];
        public byte Read8(uint a) => M[a & 0xFFFFFF];
        public void Write8(uint a, byte v) => M[a & 0xFFFFFF] = v;
        public ushort Read16(uint a) => (ushort)(M[a & 0xFFFFFF] | M[(a + 1) & 0xFFFFFF] << 8);
        public void Write16(uint a, ushort v) { M[a & 0xFFFFFF] = (byte)v; M[(a + 1) & 0xFFFFFF] = (byte)(v >> 8); }
        public byte PortIn(int p) => 0xFF;
        public void PortOut(int p, byte v) { }
    }

    /// <summary>MN10200: 즉치 · 더하기 (부호 늘림) · 절대 주소 저장 · 제자리 분기.</summary>
    private static void CpuCheck(Action<string, bool, string> check)
    {
        var bus = new Mem();
        byte[] prog =
        {
            0x80, 0xFB,         // mov -5, d0  (부호 늘림 → FFFFFB)
            0x85, 0x07,         // mov 7, d1
            0x94,               // add d1, d0  → 2
            0xC0, 0x00, 0x01,   // mov d0, (0100h)
            0xEA, 0xFE,         // bra 제자리
        };
        Array.Copy(prog, 0, bus.M, 0x80000, prog.Length);
        var cpu = new Mn10200(bus);
        cpu.RunUntil(200);
        check("MN10200: imm8 sign-extend · add · store · bra", bus.M[0x100] == 2 && bus.M[0x101] == 0 && cpu.PC == 0x80008 && cpu.Illegals == 0,
            "mem " + bus.M[0x100].ToString("X2") + bus.M[0x101].ToString("X2") + " PC " + cpu.PC.ToString("X6") + " illegal " + cpu.Illegals);
    }

    /// <summary>ZSG-2: 한 채널 건반 누름 → 오른쪽 출력에 소리, 끝 → 멈춤.</summary>
    private static void ZsgCheck(Action<string, bool, string> check)
    {
        var rom = new byte[0x1000];
        for (int i = 4; i < 0x400; i += 4) { rom[i] = 0x00; rom[i + 1] = 0x20; rom[i + 2] = 0x20; rom[i + 3] = 0x20; }   // 같은 양의 값 (강조 필터 = 적분기라 직류가 커짐), shift 0
        var z = new Zsg2(rom);
        z.Write(0x0, 0x0100);   // start low = 01
        z.Write(0x1, 0x0000);   // start high · page 0
        z.Write(0x4, 0x4000);   // 빠르기
        z.Write(0x6, 0x00F0);   // 끝
        z.Write(0x5, 0x1FEF);   // loop low = EFh (끝 바로 앞 → 돌지 않고 멈춤), 오른쪽 이득 1Fh
        z.Write(0x8, 0x8000);   // 저역 필터 시간 상수 (처음, 0이면 무음)
        z.Write(0xc, 0x8000);   // 저역 필터 목표 (램프가 목표로 가므로 같게)
        z.Write(0x7, 0x0000);   // loop high = 0, 왼쪽 이득 0
        z.Write(0xe, 0xFFFF);   // 목표 볼륨
        z.Write(0xf, 0x00F0);   // 램프 빠르게
        z.Write(0x300, 1);      // 건반 누름 ch 0
        var o = new int[4]; int peakR = 0, peakL = 0, n = 0;
        while (z.Active > 0 && n < 100000) { z.Generate(o); peakR = Math.Max(peakR, Math.Abs(o[3])); peakL = Math.Max(peakL, Math.Abs(o[2])); n++; }
        check("ZSG-2: key on plays on the right only, stops at end", peakR > 1000 && peakL == 0 && z.Active == 0 && z.KeyOns == 1, "peak R " + peakR + " L " + peakL + " samples " + n);
    }

    public static (bool sound, string note) Measure(HootArchive.Entry e, string dir, int code, double seconds)
    {
        Func<string, byte[]> rd = name => { string f = HootArchive.FindFile(dir, name); return f != null ? File.ReadAllBytes(f) : null; };
        if (Environment.GetEnvironmentVariable("HOOT_BOOT") is string bs) HootTaitoZoom.BootSeconds = double.Parse(bs, System.Globalization.CultureInfo.InvariantCulture);
        HootTaitoZoom.SwapGnetPcm = Environment.GetEnvironmentVariable("HOOT_NOSWAP") == null;
        var m = HootTaitoZoom.Boot(e, rd);
        if (Environment.GetEnvironmentVariable("HOOT_PC") != null) m.PcCount = new System.Collections.Generic.Dictionary<int, int>();
        if (Environment.GetEnvironmentVariable("HOOT_TRACE") is string tr) { m.Trace = new System.Collections.Generic.List<string>(); m.TraceLeft = int.Parse(tr); }
        if (Environment.GetEnvironmentVariable("HOOT_SET") is string st)
        {
            foreach (var kv in st.Split(',')) { var p2 = kv.Split('='); m.Shared[Convert.ToInt32(p2[0], 16)] = (byte)(p2[1] == "c" ? code : Convert.ToInt32(p2[1], 16)); }
            m.Irq0();
        }
        else m.Request(code);
        double peak = 0, sum = 0; long n = (long)(seconds * 44100), clip = 0;
        string wav = Environment.GetEnvironmentVariable("HOOT_WAV");
        var pcm = wav != null ? new System.Collections.Generic.List<short>() : null;
        for (long i = 0; i < n; i++)
        {
            m.Generate(out int l, out int r); double a = Math.Max(Math.Abs(l), Math.Abs(r)) / 32768.0; peak = Math.Max(peak, a); sum += a; if (a >= 0.999) clip++;
            if (pcm != null) { pcm.Add((short)l); pcm.Add((short)r); }
        }
        if (pcm != null) HootSetaTests.WriteWav(Path.Combine(wav, e.Archive + "_" + code.ToString("X2") + ".wav"), pcm);
        string note = "peak " + peak.ToString("0.000") + " avg " + (sum / n).ToString("0.0000") + " clipped " + clip + ", " + m.Info()
            + (m.SharedReads.Count > 0 ? ", shared r " + string.Join(" ", m.SharedReads.OrderBy(x => x.Key).Take(16).Select(x => x.Key.ToString("X2") + ":" + x.Value)) : "")
            + (m.SharedWrites.Count > 0 ? ", shared w " + string.Join(" ", m.SharedWrites.OrderBy(x => x.Key).Take(16).Select(x => x.Key.ToString("X2") + ":" + x.Value)) : "")
            + (m.OtherWrites.Count > 0 ? ", other w " + string.Join(" ", m.OtherWrites.OrderByDescending(x => x.Value).Take(6).Select(x => x.Key.ToString("X6") + ":" + x.Value)) : "")
            + (m.OtherReads.Count > 0 ? ", other r " + string.Join(" ", m.OtherReads.OrderByDescending(x => x.Value).Take(6).Select(x => x.Key.ToString("X6") + ":" + x.Value)) : "")
            + (m.Missing.Count > 0 ? ", missing " + string.Join(" ", m.Missing) : "") + (m.Unsupported.Count > 0 ? ", unsupported " + string.Join(" ", m.Unsupported) : "");
        if (m.Trace != null) File.WriteAllLines(Path.Combine(Path.GetTempPath(), "zoomtrace.txt"), m.Trace);
        if (m.PcCount != null) note += "\n    PCs " + string.Join(" ", m.PcCount.OrderByDescending(x => x.Value).Take(24).Select(x => x.Key.ToString("X6") + ":" + x.Value));
        if (Environment.GetEnvironmentVariable("HOOT_PEEK") is string pk)
        {
            var p = pk.Split(',');
            uint at = Convert.ToUInt32(p[0], 16); int cnt = p.Length > 1 ? int.Parse(p[1]) : 64;
            for (int i = 0; i < cnt; i += 16) note += "\n    " + (at + i).ToString("X6") + " " + string.Join(" ", Enumerable.Range(0, 16).Select(k => m.Read8(at + (uint)(i + k)).ToString("X2")));
        }
        return (peak > 0.01, note);
    }
}
