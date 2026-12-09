using System;
using System.IO;
using System.Linq;
using AdlibComposer.Audio;
using AdlibComposer.Audio.Chips;
using AdlibComposer.Formats;

namespace AdlibComposer.SelfTest;

/// <summary>hoot 아이렘 M92 (HootIremM92, 암호 V35 + YM2151 + GA20): GA20 · NEC 명령 자체 검사 + 실제 zip, 진단 (HOOT_ZIP · HOOT_SONGS · HOOT_PC · HOOT_WAV · HOOT_PEEK 주소,길이).</summary>
public static class HootIremM92Tests
{
    public static void Run(Action<string, bool, string> check)
    {
        check("hoot irem m92: playable, own board", HootArchive.Playable("irem", "m92") && HootIremM92.Handles("Irem", "m92") && !HootIremM92.Handles("irem", "m72"), "");
        Ga20Check(check);
        NecCheck(check);
        string root = SopTests.FindDir("_incoming");
        string want = Environment.GetEnvironmentVariable("HOOT_ZIP");
        foreach (string name in want != null ? want.Split(',') : new[] { "gunforce", "rtypeleo" })
        {
            string zip = root == null ? null : Path.Combine(root, "Hootarchive", "roms", name + ".zip");
            if (zip == null || !File.Exists(zip)) { Console.WriteLine("SKIP  hoot " + name + " (zip not found)"); continue; }
            string dir = ZipFolder.Extract(zip);
            var all = Directory.GetFiles(dir, "*" + HootArchive.Extension).Select(HootArchive.Load).Where(x => HootIremM92.Handles(x.Driver, x.Type)).ToList();
            if (all.Count == 0) { check("hoot " + name + ": .hoot entry", false, "none"); continue; }
            foreach (var hoot in all)
            {
                if (hoot.Titles.Count == 0) continue;
                if (Environment.GetEnvironmentVariable("HOOT_SONGS") != null)
                {
                    foreach (var t in hoot.Titles) Console.WriteLine("  " + hoot.Archive + " 0x" + t.Code.ToString("X2") + " " + Measure(hoot, dir, t.Code, 8).note + " | " + t.Title);
                    continue;
                }
                var first = hoot.Titles.First();
                var r = Measure(hoot, dir, first.Code, 8);
                check("hoot " + hoot.Archive + ": song 0x" + first.Code.ToString("X2") + " makes sound in 8 s", r.sound, r.note);
            }
        }
    }

    private static void Ga20Check(Action<string, bool, string> check)
    {
        var g = new IremGA20(HootIremM92.ChipClock) { Rom = new byte[0x100000] };
        for (int i = 0; i < 64; i++) g.Rom[0x100 + i] = (byte)(0x80 + (i % 2 == 0 ? 0x40 : -0x40));
        g.Rom[0x140] = 0;
        g.Write(0, 0x10); g.Write(1, 0);   // 시작 = 10h << 4 = 100h
        g.Write(4, 0xFF);                   // 빠르기 (counter 100h → FFh에서 바로 다음 바이트)
        g.Write(5, 0xFF);
        g.Write(6, 2);
        int n = 0, peak = 0;
        while (g.Active(0) && n < 1000) { peak = Math.Max(peak, Math.Abs(g.Generate())); n++; }
        check("GA20: plays to the 00h end marker", !g.Active(0) && n == 65 && peak == 0x40 * (255 * 256 / 265), "samples " + n + " peak " + peak + " status " + g.Read(7));
    }

    private sealed class Mem : AdlibComposer.Audio.Cpu.IX86Bus
    {
        public readonly byte[] M = new byte[0x100000];
        public byte Read(int a) { return M[a & 0xFFFFF]; }
        public void Write(int a, byte v) { M[a & 0xFFFFF] = v; }
        public byte In(int p) { return 0xFF; }
        public void Out(int p, byte v) { }
    }

    /// <summary>NEC 0F 명령 (SET1 · CLR1 · TEST1) + 명령 바이트 풀기 표 (피연산자는 풀지 않음).</summary>
    private static void NecCheck(Action<string, bool, string> check)
    {
        var bus = new Mem();
        var table = Enumerable.Range(0, 256).Select(i => (byte)i).ToArray();
        table[0x01] = 0xB0;   // "01" = MOV AL, imm8
        byte[] prog =
        {
            0x01, 0x01,                 // (풀면) MOV AL, 01h — 피연산자 01h는 그대로
            0x0F, 0x1C, 0xC0, 0x05,     // SET1 AL, 5   → 21h
            0x0F, 0x1A, 0xC0, 0x00,     // CLR1 AL, 0   → 20h
            0x0F, 0x18, 0xC0, 0x05,     // TEST1 AL, 5  → ZF = 0
            0xA2, 0x00, 0x02,           // MOV [0200h], AL
            0xF4,                       // HLT
        };
        Array.Copy(prog, 0, bus.M, 0x100, prog.Length);
        var cpu = new AdlibComposer.Audio.Cpu.X86(bus) { Nec = true, OpcodeTable = table };
        cpu.CS = 0; cpu.IP = 0x100; cpu.DS = 0;
        for (int i = 0; i < 20 && !cpu.Halted; i++) cpu.Step();
        check("NEC V30: decrypt opcode only · SET1 · CLR1 · TEST1", bus.M[0x200] == 0x20 && !cpu.GetFlag(AdlibComposer.Audio.Cpu.X86.ZF) && cpu.UnknownOps == 0,
            "mem " + bus.M[0x200].ToString("X2") + " ZF " + cpu.GetFlag(AdlibComposer.Audio.Cpu.X86.ZF) + " unknown " + cpu.UnknownOps);
    }

    public static (bool sound, string note) Measure(HootArchive.Entry e, string dir, int code, double seconds)
    {
        Func<string, byte[]> rd = name => { string f = HootArchive.FindFile(dir, name); return f != null ? File.ReadAllBytes(f) : null; };
        var m = HootIremM92.Boot(e, rd);
        if (Environment.GetEnvironmentVariable("HOOT_PC") != null) m.PcCount = new System.Collections.Generic.Dictionary<int, int>();
        m.Request(code);
        double peak = 0, sum = 0; long n = (long)(seconds * 44100), clip = 0;
        string wav = Environment.GetEnvironmentVariable("HOOT_WAV");
        var pcm = wav != null ? new System.Collections.Generic.List<short>() : null;
        for (long i = 0; i < n; i++)
        {
            m.Generate(out int l, out int r); double a = Math.Max(Math.Abs(l), Math.Abs(r)) / 32768.0; peak = Math.Max(peak, a); sum += a; if (a >= 0.999) clip++;
            if (pcm != null) { pcm.Add((short)l); pcm.Add((short)r); }
        }
        if (pcm != null) HootSetaTests.WriteWav(Path.Combine(wav, e.Archive + "_" + code.ToString("X2") + ".wav"), pcm);
        var c = m.Cpu;
        string note = "peak " + peak.ToString("0.000") + " avg " + (sum / n).ToString("0.0000") + " clipped " + clip + ", opm writes " + m.OpmWrites + " ga20 keyons " + m.Pcm.KeyOns + ", latch reads " + m.LatchReads + " replies " + m.Replies
            + ", PC " + c.CS.ToString("X4") + ":" + c.IP.ToString("X4") + " halted " + c.Halted + " unknown " + c.UnknownOps + (c.LastUnknown >= 0 ? " (" + c.LastUnknown.ToString("X2") + " at " + c.LastUnknownAt.ToString("X5") + ")" : "")
            + ", irq " + string.Join(" ", Enumerable.Range(0, 32).Where(k => m.Taken[k] > 0).Select(k => k + ":" + m.Taken[k]))
            + ", bank ops " + c.NecBankOps + " bank irqs " + m.BankIrqs + " macro " + m.MacroIrqs + " iram w " + m.InternalRamWrites + ", " + m.Info()
            + (m.SfrWrites.Count > 0 ? ", sfr w " + string.Join(" ", m.SfrWrites.OrderBy(x => x.Key).Select(x => x.Key.ToString("X3") + ":" + x.Value)) : "")
            + (m.OtherWrites.Count > 0 ? ", other w " + string.Join(" ", m.OtherWrites.OrderByDescending(x => x.Value).Take(6).Select(x => x.Key.ToString("X5") + ":" + x.Value)) : "")
            + (m.OtherReads.Count > 0 ? ", other r " + string.Join(" ", m.OtherReads.OrderByDescending(x => x.Value).Take(6).Select(x => x.Key.ToString("X5") + ":" + x.Value)) : "")
            + (m.Missing.Count > 0 ? ", missing " + string.Join(" ", m.Missing) : "") + (m.Unsupported.Count > 0 ? ", unsupported " + string.Join(" ", m.Unsupported) : "");
        if (m.PcCount != null) note += "\n    PCs " + string.Join(" ", m.PcCount.OrderByDescending(x => x.Value).Take(24).Select(x => x.Key.ToString("X5") + ":" + x.Value));
        if (Environment.GetEnvironmentVariable("HOOT_PEEK") is string pk)
        {
            var p = pk.Split(',');
            int at = Convert.ToInt32(p[0], 16), cnt = p.Length > 1 ? int.Parse(p[1]) : 64;
            for (int i = 0; i < cnt; i += 16) note += "\n    " + (at + i).ToString("X5") + " " + string.Join(" ", Enumerable.Range(0, 16).Select(k => m.Read(at + i + k).ToString("X2")));
        }
        return (peak > 0.01, note);
    }
}
