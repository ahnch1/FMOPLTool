using System;
using System.IO;
using System.Linq;
using AdlibComposer.Audio;
using AdlibComposer.Formats;

namespace AdlibComposer.SelfTest;

/// <summary>hoot 남코 System 12 · ND-1 (HootNamcoH8, H8/3002 + C352): 실제 zip, 진단 (HOOT_ZIP · HOOT_SONGS · HOOT_PC · HOOT_RAM · HOOT_PEEK · HOOT_WAV · HOOT_TRACE).</summary>
public static class HootNamcoH8Tests
{
    public static void Run(Action<string, bool, string> check)
    {
        check("hoot namco system12·nd1: playable, own board", HootArchive.Playable("namco", "system12") && HootNamcoH8.Handles("Namco", "nd1") && !HootNamcoH8.Handles("namco", "system22"), "");
        CpuCheck(check);
        string root = SopTests.FindDir("_incoming");
        string want = Environment.GetEnvironmentVariable("HOOT_ZIP");
        foreach (string name in want != null ? want.Split(',') : new[] { "finlflng", "abcheck" })
        {
            string zip = root == null ? null : Path.Combine(root, "Hootarchive", "roms", name + ".zip");
            if (zip == null || !File.Exists(zip)) { Console.WriteLine("SKIP  hoot " + name + " (zip not found)"); continue; }
            string dir = ZipFolder.Extract(zip);
            var all = Directory.GetFiles(dir, "*" + HootArchive.Extension).Select(HootArchive.Load).Where(x => HootNamcoH8.Handles(x.Driver, x.Type)).ToList();
            if (all.Count == 0) { check("hoot " + name + ": .hoot entry", false, "none"); continue; }
            foreach (var hoot in all)
            {
                if (hoot.Titles.Count == 0) continue;
                if (Environment.GetEnvironmentVariable("HOOT_SONGS") != null)
                {
                    foreach (var t in hoot.Titles) Console.WriteLine("  " + hoot.Archive + " 0x" + t.Code.ToString("X2") + " " + Measure(hoot, dir, t.Code, 8).note + " | " + t.Title);
                    continue;
                }
                var first = hoot.Titles.FirstOrDefault(t => t.Title.IndexOf("stop", StringComparison.OrdinalIgnoreCase) < 0 && !t.Title.TrimStart().StartsWith("="));   // "===== 게임 =====" 머리줄은 곡이 아님
                if (first.Title == null) first = hoot.Titles.First();
                var r = Measure(hoot, dir, first.Code, 8);
                check("hoot " + hoot.Archive + ": song 0x" + first.Code.ToString("X2") + " makes sound in 8 s", r.sound, r.note);
            }
        }
    }

    private sealed class RamBus : AdlibComposer.Audio.Cpu.IH8Bus
    {
        public readonly byte[] M = new byte[0x100000];
        public byte Read8(int a) { return M[a & 0xFFFFF]; }
        public void Write8(int a, byte v) { M[a & 0xFFFFF] = v; }
        public ushort Read16(int a) { return (ushort)(Read8(a) << 8 | Read8(a + 1)); }
        public void Write16(int a, ushort v) { Write8(a, (byte)(v >> 8)); Write8(a + 1, (byte)v); }
        public byte PortIn(int p) { return 0xFF; }
        public void PortOut(int p, byte v) { }
    }

    /// <summary>H8/300H 코어: 리셋 벡터 · mov.l #imm · add.l · shll.l · jsr / rts (스택) · mov.l @abs24.</summary>
    private static void CpuCheck(Action<string, bool, string> check)
    {
        var bus = new RamBus();
        byte[] prog =
        {
            0x7a, 0x07, 0x00, 0x0f, 0xff, 0x00,             // mov.l #0FFF00, sp
            0x7a, 0x00, 0x12, 0x34, 0x56, 0x78,             // mov.l #12345678, er0
            0x7a, 0x01, 0x00, 0x00, 0x00, 0x10,             // mov.l #10, er1
            0x0a, 0x90,                                     // add.l er1, er0
            0x10, 0x30,                                     // shll.l er0
            0x5e, 0x00, 0x01, 0x40,                         // jsr 000140
            0x01, 0x00, 0x6b, 0xa0, 0x00, 0x00, 0x02, 0x00, // mov.l er0, @000200
            0x01, 0x00, 0x6b, 0xa2, 0x00, 0x00, 0x02, 0x04, // mov.l er2, @000204
            0x40, 0xfe,                                     // bra $
        };
        bus.M[2] = 0x01;   // 리셋 벡터 = 000100h
        Array.Copy(prog, 0, bus.M, 0x100, prog.Length);
        bus.M[0x140] = 0x7a; bus.M[0x141] = 0x02; bus.M[0x145] = 0x05;   // mov.l #5, er2
        bus.M[0x146] = 0x54; bus.M[0x147] = 0x70;                         // rts
        var cpu = new AdlibComposer.Audio.Cpu.H8300H(bus);
        cpu.RunUntil(2000);
        string got = string.Join(" ", Enumerable.Range(0x200, 8).Select(a => bus.M[a].ToString("X2")));
        check("H8/300H core: add.l · shll.l · jsr/rts · mov.l @abs24", got == "24 68 AD 10 00 00 00 05" && cpu.Illegal == 0 && cpu.PC == 0x12a, got + ", PC " + cpu.PC.ToString("X6") + ", illegal " + cpu.Illegal);
    }

    public static (bool sound, string note) Measure(HootArchive.Entry e, string dir, int code, double seconds)
    {
        Func<string, byte[]> rd = name => { string f = HootArchive.FindFile(dir, name); return f != null ? File.ReadAllBytes(f) : null; };
        if (Environment.GetEnvironmentVariable("HOOT_TRACE") is string tr) return (false, Trace(e, rd, tr));
        var m = HootNamcoH8.Boot(e, rd);
        if (Environment.GetEnvironmentVariable("HOOT_PC") != null) m.PcCount = new System.Collections.Generic.Dictionary<int, int>();
        if (Environment.GetEnvironmentVariable("HOOT_RAM") != null) { m.SharedReads = new System.Collections.Generic.Dictionary<int, int>(); m.SharedWrites = new System.Collections.Generic.Dictionary<int, int>(); }
        m.Request(code);
        double peak = 0, sum = 0; long n = (long)(seconds * 44100);
        string wav = Environment.GetEnvironmentVariable("HOOT_WAV");
        var pcm = wav != null ? new System.Collections.Generic.List<short>() : null;
        for (long i = 0; i < n; i++)
        {
            m.Generate(out int l, out int r); double a = Math.Max(Math.Abs(l), Math.Abs(r)) / 32768.0; peak = Math.Max(peak, a); sum += a;
            if (pcm != null) { pcm.Add((short)l); pcm.Add((short)r); }
        }
        if (pcm != null) HootSetaTests.WriteWav(Path.Combine(wav, e.Archive + "_" + code.ToString("X2") + ".wav"), pcm);
        var c = m.Cpu;
        string note = "peak " + peak.ToString("0.000") + " avg " + (sum / n).ToString("0.0000") + ", c352 writes " + m.PcmWrites + " keyons " + m.Pcm.KeyOns + ", PC " + c.PC.ToString("X6") + " sleep " + c.Sleeping + " illegal " + c.Illegal
            + ", irq " + string.Join(" ", Enumerable.Range(0, 64).Where(k => c.Taken[k] > 0).Select(k => k + ":" + c.Taken[k]))
            + ", timers " + string.Join("/", c.Timer.Select(t => t.Fires))
            + (c.IoWrites.Count > 0 ? ", io w " + string.Join(" ", c.IoWrites.OrderByDescending(x => x.Value).Take(8).Select(x => x.Key.ToString("X2") + ":" + x.Value)) : "")
            + (c.IoReads.Count > 0 ? ", io r " + string.Join(" ", c.IoReads.OrderByDescending(x => x.Value).Take(8).Select(x => x.Key.ToString("X2") + ":" + x.Value)) : "")
            + (m.OtherWrites.Count > 0 ? ", other " + string.Join(" ", m.OtherWrites.OrderByDescending(x => x.Value).Take(5).Select(x => x.Key.ToString("X6") + ":" + x.Value)) : "")
            + (m.OtherReads.Count > 0 ? ", reads " + string.Join(" ", m.OtherReads.OrderByDescending(x => x.Value).Take(5).Select(x => x.Key.ToString("X6") + ":" + x.Value)) : "")
            + (m.Missing.Count > 0 ? ", missing " + string.Join(" ", m.Missing) : "") + (m.Unsupported.Count > 0 ? ", unsupported " + string.Join(" ", m.Unsupported) : "");
        if (m.PcCount != null) note += "\n    PCs " + string.Join(" ", m.PcCount.OrderByDescending(x => x.Value).Take(32).Select(x => x.Key.ToString("X6") + ":" + x.Value));
        if (m.SharedReads != null)
        {
            note += "\n    shared reads " + string.Join(" ", m.SharedReads.OrderByDescending(x => x.Value).Take(40).Select(x => x.Key.ToString("X4") + ":" + x.Value));
            note += "\n    shared writes " + string.Join(" ", m.SharedWrites.OrderBy(x => x.Key).Take(80).Select(x => x.Key.ToString("X4") + ":" + x.Value));
        }
        if (Environment.GetEnvironmentVariable("HOOT_PEEK") is string pk)
        {
            var p = pk.Split(',');
            int at = Convert.ToInt32(p[0], 16), cnt = p.Length > 1 ? int.Parse(p[1]) : 64;
            for (int i = 0; i < cnt; i += 16) note += "\n    " + (at + i).ToString("X6") + " " + string.Join(" ", Enumerable.Range(0, 16).Select(k => c.Peek(at + i + k).ToString("X2")));
        }
        return (peak > 0.01, note);
    }

    /// <summary>한 명령씩 돌려 마지막 명령들 (HOOT_TRACE = 명령 수).</summary>
    private static string Trace(HootArchive.Entry e, Func<string, byte[]> rd, string arg)
    {
        double keep = HootNamcoH8.BootSeconds;
        HootNamcoH8.BootSeconds = 0;
        var m = HootNamcoH8.Boot(e, rd);
        HootNamcoH8.BootSeconds = keep;
        var c = m.Cpu;
        long count = long.TryParse(arg, out long v) && v > 1 ? v : 2000000;
        var ring = new string[64]; int k = 0;
        for (long i = 0; i < count; i++)
        {
            int pc = (int)c.PC;
            ring[k++ % ring.Length] = pc.ToString("X6") + " " + c.Disassemble(pc) + "   " + string.Join(" ", Enumerable.Range(0, 8).Select(r => c.Er(r).ToString("X8")));
            if (pc >= 0x80000 && pc < 0xFFFD10 || c.Illegal > 0) break;
            if ((i & 255) == 0) { m.Generate(out _, out _); continue; }
            c.Step();
        }
        var sb = new System.Text.StringBuilder("trace end at " + c.PC.ToString("X6") + " illegal " + c.Illegal);
        for (int j = 0; j < ring.Length; j++) { var t = ring[(k + j) % ring.Length]; if (t != null) sb.Append("\n    " + t); }
        return sb.ToString();
    }
}
