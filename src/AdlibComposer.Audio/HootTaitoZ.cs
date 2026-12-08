using System;
using System.Collections.Generic;
using System.IO;
using AdlibComposer.Audio.Chips;
using AdlibComposer.Audio.Cpu;
using AdlibComposer.Formats;

namespace AdlibComposer.Audio;

/// <summary>
/// hoot 타이토 Z 시스템 Battle Shark · Space Gun (driver taito, type bshark · spacegun): 사운드 Z80이 없다 — 서브 68000 (CPU B, 12MHz) 프로그램이 YM2610 (8MHz)을 직접 몬다. v2.5.50~
/// <para>기계 (MAME taito/taito_z.cpp bshark_cpub_map · spacegun_cpub_map): ROM (code0 = 짝 바이트 · code1 = 홀 바이트), YM2610 (낱말 아래 바이트: 주소 0 · 데이터 0 · 주소 1 · 데이터 1), 수직 귀선 IRQ4 (60Hz, HOLD).
/// bshark: RAM 108000h~10BFFFh, 나눈 RAM 110000h~113FFFh, 팬 400000h, YM2610 600000h, 도로 칩 800000h (RAM으로). spacegun: RAM 20C000h~20FFFFh, 나눈 RAM 210000h~21FFFFh, YM2610 C00000h, 팬 C20000h.</para>
/// <para>메인 CPU 없이 (hoot.exe 타이토 Z 클래스: "spacegun" = 0 · "bshark" = 1).
/// bshark: 부팅 뒤 나눈 RAM [112DC0h] = 3, 명령 고리 버퍼 두 포인터 [112E8Eh] = 00112E4Fh · [112E92h] = 00112E4Eh, [112E4Eh] = EFh. 곡 = 읽기 포인터 ([112E95h]) 다음 칸 (8Eh 넘으면 4Eh)에 코드를 쓰고 [112E91h] = 그 칸.
/// spacegun: ROM B74h = NOP · B9Eh = BRA (hoot 패치), 곡 = 프레임 하나 동안 [210DC0h] 낱말 = 코드, 다른 프레임은 00EFh.</para>
/// </summary>
public static class HootTaitoZ
{
    public const int OutputRate = 44100;
    public const double CpuClock = 12000000, OpnbClock = 8000000;
    public const double DefaultSeconds = 180, DefaultFade = 4, BootSeconds = 1;

    public static bool Handles(string driver, string type)
    {
        return string.Equals((driver ?? "").Trim(), "taito", StringComparison.OrdinalIgnoreCase) && Layouts.ContainsKey((type ?? "").Trim());
    }

    public sealed class Layout
    {
        public bool RingBuffer;
        public double BootSeconds = HootTaitoZ.BootSeconds;
        public int RamBase, RamSize, SharedBase, SharedSize, YmBase, PanBase, RoadBase = -1;
        public (int Start, int Length)[] Ignore = Array.Empty<(int, int)>();   // 쓰기를 버릴 곳 (I/O · 총 · ADC)
        public (int At, byte[] Bytes)[] Patches = Array.Empty<(int, byte[])>();
    }

    public static readonly Dictionary<string, Layout> Layouts = new Dictionary<string, Layout>(StringComparer.OrdinalIgnoreCase)
    {
        ["bshark"] = new Layout { RingBuffer = true, RamBase = 0x108000, RamSize = 0x4000, SharedBase = 0x110000, SharedSize = 0x4000, YmBase = 0x600000, PanBase = 0x400000, RoadBase = 0x800000 },
        ["spacegun"] = new Layout { RamBase = 0x20C000, RamSize = 0x4000, SharedBase = 0x210000, SharedSize = 0x10000, YmBase = 0xC00000, PanBase = 0xC20000, BootSeconds = 2.5,   // 롬 합계 · RAM 시험이 길다 (곡 작업은 2.1초쯤부터)
            Ignore = new[] { (0x800000, 0x10), (0xE00000, 0x10), (0xF00000, 0x10) },
            Patches = new[] { (0xB74, new byte[] { 0x4E, 0x71 }), (0xB9E, new byte[] { 0x60 }) } },
    };

    public static VgmSong Load(string path)
    {
        string file = ChipSongs.FilePart(path);
        NezM3u.SplitTrack(path, out int n);
        var e = HootArchive.Load(file);
        if (e.Titles.Count == 0) throw new InvalidDataException("hoot 항목에 곡 목록(titlelist)이 없습니다.");
        n = Math.Max(0, Math.Min(n, e.Titles.Count - 1));
        var (code, title) = e.Titles[n];
        string dir = Path.GetDirectoryName(Path.GetFullPath(file));
        var w = new VgmWriter { Title = title, Game = e.Name, System = "Taito Z System (hoot)" };
        w.Wait((long)Math.Round((DefaultSeconds + DefaultFade) * VgmSong.Rate));
        var v = VgmFormat.Read(w.ToArray());
        v.FilePath = path;
        v.FadeSeconds = DefaultFade;
        v.SelfRunningName = "Taito Z System (68000 + YM2610)";
        Func<string, byte[]> read = name => { string f = HootArchive.FindFile(dir, name); return f != null ? File.ReadAllBytes(f) : null; };
        var pre = System.Threading.Tasks.Task.Run(() => StartMachine(e, read, code));
        int taken = 0;
        v.SelfRunning = () => new Chip(() => System.Threading.Interlocked.Exchange(ref taken, 1) == 0 ? pre.GetAwaiter().GetResult() : StartMachine(e, read, code));
        v.SourceFormat = "hoot taito " + e.Type.Trim() + " (서브 68000 + YM2610, 곡 코드 0x" + code.ToString("X2") + ", 길이 " + DefaultSeconds + "초 고정)";
        return v;
    }

    private static Board StartMachine(HootArchive.Entry e, Func<string, byte[]> read, int code) { var m = Boot(e, read); m.Request(code); return m; }

    public static Board Boot(HootArchive.Entry e, Func<string, byte[]> file)
    {
        var even = new byte[0x40000];
        var odd = new byte[0x40000];
        byte[] adpcmA = null, adpcmB = null;
        var missing = new List<string>();
        var un = new HashSet<string>();
        foreach (var (type, off, text) in e.Roms)
        {
            var d = file(text);
            if (d == null) { missing.Add(text); continue; }
            switch (type)
            {
                case "code0": Array.Copy(d, 0, even, off, Math.Min(d.Length, even.Length - off)); break;
                case "code1": Array.Copy(d, 0, odd, off, Math.Min(d.Length, odd.Length - off)); break;
                case "adpcma": adpcmA = d; break;
                case "adpcmb": adpcmB = d; break;
                default: un.Add(type); break;
            }
        }
        var rom = new byte[0x80000];
        for (int i = 0; i < 0x40000; i++) { rom[2 * i] = even[i]; rom[2 * i + 1] = odd[i]; }
        var lay = Layouts[e.Type.Trim()];
        foreach (var (at, bytes) in lay.Patches) Array.Copy(bytes, 0, rom, at, bytes.Length);
        var m = new Board(rom, e.Option("opnb_mix", 0x100) / 256.0, lay);
        if (adpcmA != null) m.Opnb.LoadAdpcmA(adpcmA, 0);
        if (adpcmB != null) m.Opnb.LoadAdpcm(adpcmB, 0);
        m.Missing.AddRange(missing);
        foreach (var u in un) m.Unsupported.Add(u);
        m.RunSeconds(lay.BootSeconds);
        m.HootInit();
        m.RunSeconds(0.1);
        return m;
    }

    public sealed class Chip : ISoundChip, ISelfRunningChip
    {
        private readonly Func<Board> boot;
        private Board m;
        private bool failed;
        public Chip(Func<Board> boot) { this.boot = boot; }
        public Board Board { get { return m; } }
        private bool Ensure()
        {
            if (m != null) return true;
            if (failed) return false;
            try { m = boot(); return true; } catch (Exception) { failed = true; return false; }
        }
        public string Name { get { return "Taito Z System (68000 + YM2610)"; } }
        public int NativeRate { get { return OutputRate; } }
        public int ChannelCount { get { return Ensure() ? m.Opnb.ChannelCount : 0; } }
        public string ChannelLabel(int ch) { return Ensure() ? m.Opnb.ChannelLabel(ch) : ""; }
        public void Reset() { }
        public void Write(int port, int reg, int value) { }
        public void Generate(out int left, out int right)
        {
            if (!Ensure()) { left = right = 0; return; }
            m.Generate(out left, out right);
        }
        public void Skip(double seconds) { if (!Ensure()) return; long k = (long)(seconds * OutputRate); for (long i = 0; i < k; i++) m.Generate(out _, out _); }
        public int VoicesUsed { get { return 0; } }
        public void SetMute(int ch, bool mute) { if (Ensure()) m.Opnb.SetMute(ch, mute); }
        public void SetPitch(int ch, double ratio) { }
        public double ChannelFrequency(int ch) { return m != null ? m.Opnb.ChannelFrequency(ch) : 0; }
        public float ChannelLevel(int ch) { return m != null ? m.Opnb.ChannelLevel(ch) : 0; }
        public bool ChannelActive(int ch) { return m != null && m.Opnb.ChannelActive(ch); }
    }

    private sealed class Resampler
    {
        private readonly double inc;
        private double phase = 1;
        private int pl, pr, cl, cr;
        public Resampler(double rate) { inc = rate / OutputRate; }
        public void Next(Func<(int, int)> step, out double l, out double r)
        {
            phase += inc;
            while (phase >= 1) { phase -= 1; pl = cl; pr = cr; (cl, cr) = step(); }
            l = pl + (cl - pl) * phase; r = pr + (cr - pr) * phase;
        }
    }

    public sealed class Board : IM68kBus
    {
        public readonly byte[] Rom;
        public readonly Layout L;
        public readonly byte[] Ram, Shared, Road = new byte[0x2000];
        public readonly M68000 Cpu;
        public readonly OpnChip Opnb = new OpnChip(OpnChip.Variant.Ym2610, OpnbClock);
        public readonly List<string> Missing = new List<string>();
        public readonly HashSet<string> Unsupported = new HashSet<string>();
        public readonly Dictionary<int, int> OtherReads = new Dictionary<int, int>(), OtherWrites = new Dictionary<int, int>();
        public Dictionary<int, int> PcCount, SharedReads, OpnRegs;
        public long Irqs, Commands, OpnWrites;

        private readonly double gain;
        private readonly Resampler rs;
        private readonly long vblankPeriod = (long)(CpuClock / 60);
        private long nextVblank;
        private bool irqPending;
        private double cycleFrac;
        private readonly int[] opnAddr = new int[2];

        private int pendingCode = -1;

        public Board(byte[] rom, double gain, Layout layout)
        {
            Rom = rom; this.gain = gain; L = layout;
            Ram = new byte[L.RamSize]; Shared = new byte[L.SharedSize];
            rs = new Resampler(Opnb.NativeRate);
            Cpu = new M68000(this);
            Cpu.Reset();
            nextVblank = vblankPeriod;
        }

        private int Sh(int a) { return a - 0x110000; }

        /// <summary>hoot 타이토 Z 클래스의 나눈 RAM 채우기.</summary>
        public void HootInit()
        {
            if (!L.RingBuffer) { Shared[0xDC0] = 0x00; Shared[0xDC1] = 0xEF; return; }
            Shared[Sh(0x112DC0)] = 0x03;
            byte[] p1 = { 0x00, 0x11, 0x2E, 0x4F }, p2 = { 0x00, 0x11, 0x2E, 0x4E };
            Array.Copy(p1, 0, Shared, Sh(0x112E8E), 4);
            Array.Copy(p2, 0, Shared, Sh(0x112E92), 4);
            Shared[Sh(0x112E4E)] = 0xEF;
        }

        /// <summary>곡 요청 (hoot과 같이): 읽기 포인터 다음 칸에 코드.</summary>
        public void Request(int code)
        {
            Commands++;
            if (!L.RingBuffer) { pendingCode = code & 0xFFFF; return; }
            int idx = Shared[Sh(0x112E95)] + 1;
            if (idx > 0x8E) idx = 0x4E;
            Shared[Sh(0x112DFF) + idx] = (byte)code;
            Shared[Sh(0x112E91)] = (byte)idx;
        }

        public void RunSeconds(double s) { long n = (long)(s * OutputRate); for (long i = 0; i < n; i++) Generate(out _, out _); }

        public void Generate(out int left, out int right)
        {
            cycleFrac += CpuClock / OutputRate;
            long c = (long)cycleFrac;
            cycleFrac -= c;
            RunCpu(c);
            rs.Next(() => { Opnb.Generate(out int l, out int r); return (l, r); }, out double fl, out double fr);
            left = (int)Math.Clamp(fl * gain, -32768, 32767);
            right = (int)Math.Clamp(fr * gain, -32768, 32767);
        }

        private void RunCpu(long cycles)
        {
            long end = Cpu.Cycles + cycles;
            while (Cpu.Cycles < end)
            {
                if (Cpu.Cycles >= nextVblank)
                {
                    nextVblank += vblankPeriod; irqPending = true; Irqs++;
                    if (!L.RingBuffer && Commands > 0)
                    {
                        // hoot spacegun: 프레임마다 [210DC0h] = 요청 코드 (한 번) 또는 00EFh
                        int w = pendingCode >= 0 ? pendingCode : 0x00EF;
                        pendingCode = -1;
                        Shared[0xDC0] = (byte)(w >> 8); Shared[0xDC1] = (byte)w;
                    }
                }
                Cpu.IrqLevel = irqPending ? 4 : 0;
                if (PcCount != null) { int pc = (int)(Cpu.PC & 0xFFFFFF); PcCount.TryGetValue(pc, out int n); PcCount[pc] = n + 1; }
                if (Cpu.Stopped && !irqPending) { Cpu.Cycles = Math.Min(end, nextVblank); continue; }
                Cpu.Step();
            }
        }

        public int Acknowledge(int level) { if (level == 4) irqPending = false; return -1; }

        private static void Count(Dictionary<int, int> d, int k) { d.TryGetValue(k, out int c); d[k] = c + 1; }

        public byte Read8(uint addr)
        {
            int a = (int)(addr & 0xFFFFFF);
            if (a < Rom.Length) return Rom[a];
            if (a >= L.RamBase && a < L.RamBase + L.RamSize) return Ram[a - L.RamBase];
            if (a >= L.SharedBase && a < L.SharedBase + L.SharedSize) { if (SharedReads != null) Count(SharedReads, a); return Shared[a - L.SharedBase]; }
            if (L.RoadBase >= 0 && a >= L.RoadBase && a < L.RoadBase + 0x2000) return Road[a - L.RoadBase];
            if (a >= L.YmBase && a < L.YmBase + 0x10) return 0;   // YM2610 상태 (바쁨 아님 · 깃발 없음)
            Count(OtherReads, a);
            return 0xFF;
        }

        public ushort Read16(uint addr) { return (ushort)(Read8(addr & ~1u) << 8 | Read8(addr | 1)); }

        public void Write8(uint addr, byte v)
        {
            int a = (int)(addr & 0xFFFFFF);
            if (a >= L.RamBase && a < L.RamBase + L.RamSize) { Ram[a - L.RamBase] = v; return; }
            if (a >= L.SharedBase && a < L.SharedBase + L.SharedSize) { Shared[a - L.SharedBase] = v; return; }
            if (L.RoadBase >= 0 && a >= L.RoadBase && a < L.RoadBase + 0x2000) { Road[a - L.RoadBase] = v; return; }
            if (a >= L.YmBase && a < L.YmBase + 8)
            {
                if ((a & 1) == 0) return;
                int off = (a >> 1) & 3, port = off >> 1;
                if ((off & 1) == 0) opnAddr[port] = v;
                else { OpnWrites++; if (OpnRegs != null) Count(OpnRegs, (port << 16) | (opnAddr[port] << 8) | (opnAddr[port] == 0x28 || opnAddr[port] >= 0xB4 && opnAddr[port] <= 0xB6 || port == 1 && (opnAddr[port] <= 0x01 || opnAddr[port] >= 0x08 && opnAddr[port] <= 0x0D) ? v : 0)); Opnb.Write(port, opnAddr[port], v); }
                return;
            }
            if (a >= L.PanBase && a < L.PanBase + 8) return;   // 팬 (필터 음량 — 뺌)
            if (a >= L.YmBase + 0xC && a < L.YmBase + 0x10) return;
            foreach (var (st, len) in L.Ignore) if (a >= st && a < st + len) return;
            Count(OtherWrites, a & 0xFFFFF0);
        }

        public void Write16(uint addr, ushort v) { Write8(addr & ~1u, (byte)(v >> 8)); Write8(addr | 1, (byte)v); }
    }
}
