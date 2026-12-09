using System;
using System.IO;
using System.Linq;
using AdlibComposer.Audio;
using AdlibComposer.Audio.Cpu;
using AdlibComposer.Formats;

namespace AdlibComposer.SelfTest;

/// <summary>hoot 남코 System 11 · 22 · NB-1 (HootNamcoC352, M37702 + C352): 실제 zip, 진단 (HOOT_ZIP · HOOT_SONGS · HOOT_PC · HOOT_RAM · HOOT_WAV · HOOT_DIS "주소,개수").</summary>
public static class HootNamcoC352Tests
{
    public static void Run(Action<string, bool, string> check)
    {
        check("hoot namco system11·22·nb1: playable, own board", HootArchive.Playable("namco", "system11") && HootNamcoC352.Handles("Namco", "system22") && HootNamcoC352.Handles("namco", "nb1") && !HootNamcoC352.Handles("namco", "system2"), "");
        CpuChecks(check);

        string root = SopTests.FindDir("_incoming");
        string want = Environment.GetEnvironmentVariable("HOOT_ZIP");
        foreach (string name in want != null ? want.Split(',') : new[] { "tekken", "ridgerac", "gslugrsj" })
        {
            string zip = root == null ? null : Path.Combine(root, "Hootarchive", "roms", name + ".zip");
            if (zip == null || !File.Exists(zip)) { Console.WriteLine("SKIP  hoot " + name + " (zip not found)"); continue; }
            string dir = ZipFolder.Extract(zip);
            var all = Directory.GetFiles(dir, "*" + HootArchive.Extension).Select(HootArchive.Load).Where(x => HootNamcoC352.Handles(x.Driver, x.Type)).ToList();
            if (all.Count == 0) { check("hoot " + name + ": .hoot entry", false, "none"); continue; }
            foreach (var hoot in all)
            {
                if (hoot.Titles.Count == 0) continue;
                if (Environment.GetEnvironmentVariable("HOOT_SONGS") != null)
                {
                    foreach (var t in hoot.Titles) Console.WriteLine("  " + hoot.Archive + " 0x" + t.Code.ToString("X2") + " " + Measure(hoot, dir, t.Code, 8).note + " | " + t.Title);
                    continue;
                }
                var first = hoot.Titles.FirstOrDefault(t => t.Title.IndexOf("stop", StringComparison.OrdinalIgnoreCase) < 0);
                if (first.Title == null) first = hoot.Titles.First();
                var r = Measure(hoot, dir, first.Code, 8);
                check("hoot " + hoot.Archive + ": song 0x" + first.Code.ToString("X2") + " makes sound in 8 s", r.sound, r.note);
            }
        }
    }

    /// <summary>M37710 명령 몇 개를 작은 프로그램으로 확인.</summary>
    private static void CpuChecks(Action<string, bool, string> check)
    {
        // 리셋 벡터 C000h: CLM SEP#10? → REP #30 (16비트), LDA #1234, CLC, ADC #0FFF, STA 0300h, SEM, LDA #FF, INC, STA 0302h, LDX #0005, DEX, BNE -3, STX 0304h, STP
        byte[] prog =
        {
            0xC2, 0x30, 0xA9, 0x34, 0x12, 0x18, 0x69, 0xFF, 0x0F, 0x8D, 0x00, 0x03, 0xF8, 0xA9, 0xFF, 0x1A, 0x3A, 0x8D, 0x02, 0x03,
            0xA2, 0x05, 0x00, 0xCA, 0xD0, 0xFD, 0x8E, 0x04, 0x03,
            0xD8, 0xA9, 0x10, 0x00, 0x89, 0x09, 0x30, 0x00, 0x8D, 0x06, 0x03, 0x42, 0x8D, 0x08, 0x03, 0xDB,
        };
        var bus = new TestBus();
        Array.Copy(prog, 0, bus.Mem, 0xC000, prog.Length);
        bus.Mem[0xFFFE] = 0x00; bus.Mem[0xFFFF] = 0xC0;
        var cpu = new M37710(bus);
        cpu.Reset();
        for (int i = 0; i < 100 && cpu.Stopped == 0; i++) cpu.Step();
        int w(int a) => bus.Mem[a] | bus.Mem[a + 1] << 8;
        // 1234h + 0FFFh = 2233h; 8비트 FF → INC 00 → DEC FF 저장 (A 아래 바이트); X = 0; 10h × 30h = 0300h (A), B = 0
        bool ok = w(0x300) == 0x2233 && bus.Mem[0x302] == 0xFF && w(0x304) == 0 && w(0x306) == 0x0300 && w(0x308) == 0 && cpu.Unimplemented == 0;
        check("M37710: 16/8-bit ALU, loop, MPY", ok, "300h=" + w(0x300).ToString("X4") + " 302h=" + bus.Mem[0x302].ToString("X2") + " 304h=" + w(0x304).ToString("X4") + " 306h=" + w(0x306).ToString("X4") + " 308h=" + w(0x308).ToString("X4"));
    }

    /// <summary>엉뚱한 곳으로 뛸 때까지 한 명령씩 돌리고 마지막 명령들을 보인다.</summary>
    private static string Trace(HootArchive.Entry e, string dir)
    {
        double keep = HootNamcoC352.BootSeconds;
        HootNamcoC352.BootSeconds = 0;
        var m = HootNamcoC352.Boot(e, name => { string f = HootArchive.FindFile(dir, name); return f != null ? File.ReadAllBytes(f) : null; });
        HootNamcoC352.BootSeconds = keep;
        var c = m.Cpu;
        var ring = new string[48]; int k = 0;
        for (long i = 0; i < 20000000; i++)
        {
            int pc = (int)(c.PG | c.PC);
            bool ok = pc >= 0xC000 && pc < 0x10000 || pc >= 0x200000 && pc < 0x280000 || pc >= 0xBE00 && pc < 0xC000;
            if (!ok) break;
            ring[k++ % ring.Length] = pc.ToString("X6") + " " + M37710Dis.One(a => c.Peek(a), pc, c.FlagM, c.FlagX).text + "   A=" + c.A.ToString("X4") + " B=" + c.B.ToString("X4") + " X=" + c.X.ToString("X4") + " Y=" + c.Y.ToString("X4") + " S=" + c.S.ToString("X4") + " DT=" + (c.DT >> 16).ToString("X2") + " DP=" + c.DPR.ToString("X4") + " P=" + c.Ps.ToString("X2");
            if ((i & 1023) == 0) { m.Generate(out _, out _); continue; }
            c.Step();
        }
        var sb = new System.Text.StringBuilder("trace end at " + (c.PG | c.PC).ToString("X6"));
        for (int j = 0; j < ring.Length; j++) { var t = ring[(k + j) % ring.Length]; if (t != null) sb.Append("\n    " + t); }
        return sb.ToString();
    }

    private sealed class TestBus : IM37710Bus
    {
        public readonly byte[] Mem = new byte[0x10000];
        public byte Read8(int a) { return a < Mem.Length ? Mem[a] : (byte)0; }
        public void Write8(int a, byte v) { if (a < Mem.Length) Mem[a] = v; }
        public ushort Read16(int a) { return (ushort)(Read8(a) | Read8(a + 1) << 8); }
        public void Write16(int a, ushort v) { Write8(a, (byte)v); Write8(a + 1, (byte)(v >> 8)); }
        public byte PortIn(int p) { return 0; }
    }

    public static (bool sound, string note) Measure(HootArchive.Entry e, string dir, int code, double seconds)
    {
        if (Environment.GetEnvironmentVariable("HOOT_TRACE") != null) return (false, Trace(e, dir));
        var m = HootNamcoC352.Boot(e, name => { string f = HootArchive.FindFile(dir, name); return f != null ? File.ReadAllBytes(f) : null; });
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
        string note = "peak " + peak.ToString("0.000") + " avg " + (sum / n).ToString("0.0000") + ", c352 writes " + m.PcmWrites + " keyons " + m.Pcm.KeyOns + ", PC " + (c.PG | c.PC).ToString("X6") + " stop " + c.Stopped + " unimpl " + c.Unimplemented
            + ", irq " + string.Join("/", new[] { M37710.LineIrq0, M37710.LineIrq2, M37710.LineTimerA0, M37710.LineTimerB0, M37710.LineAdc }.Select(k => c.Taken[k]))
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
        if (Environment.GetEnvironmentVariable("HOOT_DIS") is string ds)
        {
            var p = ds.Split(',');
            int at = Convert.ToInt32(p[0], 16), cnt = p.Length > 1 ? int.Parse(p[1]) : 40;
            bool m8 = c.FlagM, x8 = c.FlagX;
            for (int i = 0; i < cnt; i++)
            {
                var (t, len) = M37710Dis.One(a => c.Peek(a), at, m8, x8);
                note += "\n    " + at.ToString("X6") + "  " + t;
                at += len;
            }
        }
        return (peak > 0.01, note);
    }
}
