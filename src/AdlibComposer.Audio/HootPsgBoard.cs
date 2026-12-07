using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AdlibComposer.Audio.Cpu;
using AdlibComposer.Formats;

namespace AdlibComposer.Audio;

/// <summary>
/// hoot 아케이드 Z80 + AY-3-8910 · SN76489 옛 보드 (U1-e3 · U1-f, v2.5.21): 사운드 CPU (또는 소리만 맡는 Z80 프로그램)를 흉내 낸다. 배치는 <see cref="Layout"/> 하나 (MAME 사운드 맵을 옮김).
/// <para>칩 자리는 메모리나 I/O 포트 (<see cref="Layout.Io"/>). AY는 셋까지 (셋째는 VGM에 AY가 둘뿐이라 YM2203 SSG로 — 클럭 × 4), SN76489는 둘까지 (VGM 50h · 30h).
/// 명령 = 래치 읽기 자리 (또는 AY 포트 A) + IRQ (hold) 또는 NMI. 주기 IRQ · NMI (가림 쓰기 자리), 코나미 타이머 읽기 (표 [(사이클 ÷ 분주) mod 10]).
/// 코나미 SN 래치: <see cref="Layout.SnLatch"/>에 쓴 값을 <see cref="Layout.SnTrigger"/> 읽기 · 쓰기 때 SN에 씀 (MAME konami sn76496_latch_w · sn76496_w).</para>
/// <para>곡: rom code = Z80 ROM. 부팅 1초 뒤 명령, 180초를 AY · SN VGM으로.</para>
/// </summary>
public static class HootPsgBoard
{
    public const double DefaultSeconds = 180, DefaultFade = 4;
    /// <summary>코나미 타이머 표 (MAME timeplt_audio · trackfld_audio): 0 1 2 3 4 9 A B A D.</summary>
    private static readonly int[] KonamiTimer = { 0x00, 0x10, 0x20, 0x30, 0x40, 0x90, 0xA0, 0xB0, 0xA0, 0xD0 };

    public sealed class Layout
    {
        public string Name = "PSG board";
        public int RomEnd = 0x4000, RamStart = 0x4000, RamEnd = 0x4400, RamMask = 0x3FF, CodeBase;
        /// <summary>칩 · 래치 자리가 Z80 I/O 포트 (아래 8비트)면 true.</summary>
        public bool Io;
        /// <summary>명령 읽기 자리 (-1 = 없음 — AY 포트 A로 받을 때).</summary>
        public int Latch = -1;
        /// <summary>명령이 NMI (아니면 IRQ hold). Poll = 신호 없음 (폴링).</summary>
        public bool LatchNmi, Poll;
        /// <summary>읽으면 래치를 0으로 지우는 자리 · 쓰면 IRQ를 내리는 자리 (-1 = 없음).</summary>
        public int LatchClear = -1;
        /// <summary>AY마다: 주소 쓰기 · 자료 쓰기 · 자료 읽기 자리 (-1 = 없음). 자료 = 주소 + 1 같은 보드도 그대로 적음.</summary>
        public int[] AyAddr = new int[0], AyData = new int[0], AyRead = new int[0];
        /// <summary>AY 포트 A가 명령인 칩 번호 · 포트 B가 코나미 타이머인 칩 번호 (-1 = 없음).</summary>
        public int AyCmdChip = -1, AyTimerChip = -1;
        /// <summary>SN76489마다 쓰기 자리.</summary>
        public int[] Sn = new int[0];
        /// <summary>코나미 SN 래치: 값을 쓰는 자리, 칩마다 실제로 쓰게 하는 자리 (읽기 · 쓰기 모두).</summary>
        public int SnLatch = -1;
        public int[] SnTrigger = new int[0];
        /// <summary>타이머 읽기 자리 (-1 = 없음). 값 = TimerTable이면 코나미 표 [(사이클 ÷ TimerDiv) mod 10], 아니면 ((사이클 ÷ TimerDiv) &amp; TimerAnd) &lt;&lt; TimerShl.
        /// circusc = (÷1024 &amp; 0Fh) &lt;&lt; 1, mikie = ÷512, trackfld = ÷1024 &amp; 0Fh, hyperspt = ÷1024 &amp; 3.</summary>
        public int Timer = -1, TimerDiv = 512, TimerAnd = 0xFF, TimerShl;
        public bool TimerTable;
        /// <summary>칩 자리 비교 전에 주소에 거는 마스크 (거울, 메모리 배치만). 0 = 안 씀. circusc · trackfld = E007h.</summary>
        public int ChipMask;
        /// <summary>SN마다 클럭 (비면 SnClock). VGM은 첫 칩 클럭 하나라 다른 칩은 톤 주기를 비율로 고쳐 씀 (Mikie: SN #2 = 3.58MHz).</summary>
        public double[] SnClocks = new double[0];
        /// <summary>주기 IRQ · NMI (Hz, 0 = 없음), 가림 쓰기 자리 (bit0 = 1이면 켬, -1 = 늘 켬).</summary>
        public double IrqHz, NmiHz;
        public int IrqMask = -1, NmiMask = -1;
        /// <summary>그 밖에 읽으면 고정값을 돌려줄 자리 (0 = 기본 FFh).</summary>
        public Dictionary<int, int> Reads = new Dictionary<int, int>();
        public double CpuClock = 3579545, AyClock = 1789772, SnClock = 3579545;
        /// <summary>SN76496 (흰 소음 되먹임 9 · 너비 16) — 아니면 SN76489 (되먹임 3 · 너비 15).</summary>
        public bool Sn76496 = true;
        /// <summary>곡 명령 전에 보낼 바이트 (-1 = 없음).</summary>
        public int PreCommand = -1;
    }

    // ---- 배치 (MAME 사운드 맵) ----
    public static readonly Dictionary<string, Layout> Layouts = new Dictionary<string, Layout>
    {
        // ---- U1-e3 코나미 (v2.5.21) — 사운드 Z80 3.58MHz, 명령 = 래치 + IRQ hold ----
        // circusc: ROM ~3FFFh, RAM 4000h~43FFh (거울 ~5FFFh), 6000h 명령, 8000h 타이머 ((사이클 >> 9) & 1Eh), A000h SN 래치 · A001h · A002h SN #1 · #2에 씀, A003h DAC (버림). SN 1.79MHz × 2
        ["konami/circusc"] = new Layout { Name = "Konami Circus Charlie", RomEnd = 0x4000, RamStart = 0x4000, RamEnd = 0x6000, RamMask = 0x3FF, ChipMask = 0xE007, Latch = 0x6000, Timer = 0x8000, TimerDiv = 1024, TimerAnd = 0xF, TimerShl = 1, SnLatch = 0xA000, SnTrigger = new[] { 0xA001, 0xA002 }, SnClock = 14318181 / 8.0, Sn76496 = false },
        // mikie: ROM ~3FFFh, RAM 4000h~43FFh, 8002h SN #1 (1.79MHz), 8003h 명령, 8004h SN #2 (3.58MHz), 8005h 타이머 (사이클 ÷ 512)
        ["konami/mikie"] = new Layout { Name = "Konami Mikie", RomEnd = 0x4000, RamStart = 0x4000, RamEnd = 0x4400, RamMask = 0x3FF, Latch = 0x8003, Timer = 0x8005, TimerDiv = 512, Sn = new[] { 0x8002, 0x8004 }, SnClocks = new[] { 14318181 / 8.0, 14318181 / 4.0 }, Sn76496 = false },
        // trackfld: ROM ~3FFFh, RAM 4000h~43FFh (거울), 6000h 명령, 8000h 타이머 (÷1024 & 0Fh), A000h SN 래치, C000h SN에 씀 (읽기도), E000h DAC, E002h VLM 바쁨 (0). SN 1.79MHz
        ["konami/trackfld"] = new Layout { Name = "Konami Track & Field", RomEnd = 0x4000, RamStart = 0x4000, RamEnd = 0x6000, RamMask = 0x3FF, ChipMask = 0xE007, Latch = 0x6000, Timer = 0x8000, TimerDiv = 1024, TimerAnd = 0xF, SnLatch = 0xA000, SnTrigger = new[] { 0xC000 }, Reads = new Dictionary<int, int> { [0xE002] = 0 }, SnClock = 14318181 / 8.0, Sn76496 = false },
        // hyperspt: ROM ~3FFFh, RAM 4000h~4FFFh, 6000h 명령, 8000h 타이머 (÷1024 & 3, bit2 = VLM 바쁨 0), E001h SN 래치 · E002h SN에 씀, E000h DAC · A000h · C000h~ VLM (버림)
        ["konami/hyperspt"] = new Layout { Name = "Konami Hyper Sports", RomEnd = 0x4000, RamStart = 0x4000, RamEnd = 0x5000, RamMask = 0xFFF, Latch = 0x6000, Timer = 0x8000, TimerDiv = 1024, TimerAnd = 3, SnLatch = 0xE001, SnTrigger = new[] { 0xE002 }, SnClock = 14318181 / 8.0, Sn76496 = false },
        // sbasketb: hyperspt와 같은 사운드 맵, ROM ~1FFFh
        ["konami/sbasketb"] = new Layout { Name = "Konami Super Basketball", RomEnd = 0x2000, RamStart = 0x4000, RamEnd = 0x4400, RamMask = 0x3FF, Latch = 0x6000, Timer = 0x8000, TimerDiv = 1024, TimerAnd = 3, SnLatch = 0xE001, SnTrigger = new[] { 0xE002 }, SnClock = 14318181 / 8.0, Sn76496 = false },
    };

    public static Layout LayoutOf(string driver, string type)
    {
        string d = (driver ?? "").Trim().ToLowerInvariant(), t = (type ?? "").Trim().ToLowerInvariant();
        return Layouts.TryGetValue(d + "/" + t, out var l) ? l : null;
    }

    public static bool Handles(string driver, string type) { return LayoutOf(driver, type) != null; }

    public static VgmSong Render(HootArchive.Entry e, string dir, int code, double seconds = DefaultSeconds, double fade = DefaultFade)
    {
        var m = Boot(e, name => { string f = HootArchive.FindFile(dir, name); return f != null ? File.ReadAllBytes(f) : null; });
        m.Play(code);
        m.RunSeconds(seconds);
        return m.ToVgm(seconds, fade);
    }

    public static Machine Boot(HootArchive.Entry e, Func<string, byte[]> file)
    {
        var L = LayoutOf(e.Driver, e.Type) ?? new Layout();
        var rom = new byte[Math.Max(L.RomEnd, 0x100)];
        var missing = new List<string>();
        var unsupported = new HashSet<string>();
        bool any = false;
        foreach (var (type, off, text) in e.Roms)
        {
            if (type != "code") { unsupported.Add(type); continue; }
            var d = file(text);
            if (d == null) { missing.Add(text); continue; }
            long o = off - L.CodeBase;
            if (o < 0 || o >= rom.Length) { unsupported.Add(type + " offset " + off); continue; }
            Array.Copy(d, 0, rom, o, (int)Math.Min(d.Length, rom.Length - o));
            any = true;
        }
        if (!any) missing.Add("(code)");
        var m = new Machine(L, rom);
        m.Missing.AddRange(missing);
        foreach (var u in unsupported) m.Unsupported.Add(u);
        m.RunSeconds(1);
        return m;
    }

    public sealed class Machine : IZ80Bus
    {
        public readonly Layout L;
        public readonly byte[] Rom, Ram;
        public readonly Z80 Cpu;
        public readonly List<string> Missing = new List<string>();
        public readonly HashSet<string> Unsupported = new HashSet<string>();
        /// <summary>칩 쓰기: chip 0~2 = AY #1~#3 (reg, val), 3 · 4 = SN #1 · #2 (0, 바이트).</summary>
        public readonly List<(double t, int chip, int reg, int val)> Log = new List<(double, int, int, int)>();
        public int Irqs, Nmis, LatchReads;
        public readonly Dictionary<int, int> OtherWrites = new Dictionary<int, int>(), OtherReads = new Dictionary<int, int>();
        public Dictionary<int, int> PcCount;

        private int latch, snLatch;
        private bool irqLine, nmiLine, irqOn, nmiOn;
        private readonly int[] ayAddr = new int[3];
        private readonly int[,] ayReg = new int[3, 16], ayLast = new int[3, 16];
        private double nextIrq = double.MaxValue, nextNmi = double.MaxValue;
        private long playStart = -1;

        public Machine(Layout l, byte[] rom)
        {
            L = l; Rom = rom; Ram = new byte[Math.Max(0x100, l.RamMask + 1)];
            for (int c = 0; c < 3; c++) for (int r = 0; r < 16; r++) ayLast[c, r] = -1;
            irqOn = l.IrqMask < 0; nmiOn = l.NmiMask < 0;
            if (l.IrqHz > 0) nextIrq = l.CpuClock / l.IrqHz;
            if (l.NmiHz > 0) nextNmi = l.CpuClock / l.NmiHz;
            Cpu = new Z80(this);
            Cpu.PC = 0; Cpu.SP = 0xFFFF; Cpu.Im = 1;
        }

        public void Play(int code)
        {
            var init = Log.Select(x => (0.0, x.chip, x.reg, x.val)).ToList();
            Log.Clear();
            Log.AddRange(init);
            playStart = Cpu.Cycles;
            if (L.PreCommand >= 0) { Send(L.PreCommand); RunSeconds(0.05); }
            Send(code & 0xFF);
        }

        private void Send(int v)
        {
            latch = v;
            if (L.Poll) return;
            if (L.LatchNmi) nmiLine = true; else irqLine = true;
        }

        private void Push(int v)
        {
            Cpu.SP = (Cpu.SP - 2) & 0xFFFF;
            Write(Cpu.SP, (byte)v); Write((Cpu.SP + 1) & 0xFFFF, (byte)(v >> 8));
        }

        public void RunSeconds(double s) { Run((long)(L.CpuClock * s)); }

        public void Run(long cycles)
        {
            long end = Cpu.Cycles + cycles;
            while (Cpu.Cycles < end)
            {
                double now = Cpu.Cycles;
                if (now >= nextIrq) { nextIrq += L.CpuClock / L.IrqHz; if (irqOn) irqLine = true; }
                if (now >= nextNmi) { nextNmi += L.CpuClock / L.NmiHz; if (nmiOn) nmiLine = true; }
                if (nmiLine)
                {
                    nmiLine = false;
                    Nmis++;
                    Cpu.Halted = false;
                    Cpu.Iff2 = Cpu.Iff1; Cpu.Iff1 = false;
                    Push(Cpu.PC);
                    Cpu.PC = 0x66;
                    Cpu.Cycles += 11;
                }
                if (irqLine && Cpu.Iff1)
                {
                    irqLine = false;   // hold
                    Irqs++;
                    Cpu.Halted = false;
                    Cpu.Iff1 = Cpu.Iff2 = false;
                    Push(Cpu.PC);
                    if (Cpu.Im == 2) { int v = (Cpu.I << 8) | 0xFF; Cpu.PC = Read(v) | (Read((v + 1) & 0xFFFF) << 8); }
                    else Cpu.PC = 0x38;
                    Cpu.Cycles += 13;
                }
                if (Cpu.Halted && !irqLine && !nmiLine)
                {
                    double next = Math.Min(end, Math.Min(nextIrq, nextNmi));
                    Cpu.Cycles = Math.Max(Cpu.Cycles + 4, (long)Math.Ceiling(next));
                    continue;
                }
                if (PcCount != null) { PcCount.TryGetValue(Cpu.PC, out int pc); PcCount[Cpu.PC] = pc + 1; }
                Cpu.Step();
            }
        }

        private int TimerValue()
        {
            if (L.TimerTable) return KonamiTimer[(int)(Cpu.Cycles / L.TimerDiv % 10)];
            return (int)((Cpu.Cycles / L.TimerDiv) & L.TimerAnd) << L.TimerShl;
        }

        private int AyRead(int chip)
        {
            int r = ayAddr[chip];
            if (chip == L.AyCmdChip && r == 14) { LatchReads++; return latch; }
            if (chip == L.AyTimerChip && r == 15) return KonamiTimer[(int)(Cpu.Cycles / L.TimerDiv % 10)];
            return ayReg[chip, r];
        }

        private void AyWrite(int chip, int v)
        {
            int r = ayAddr[chip];
            ayReg[chip, r] = v;
            if (r >= 14) return;
            if (r != 13 && ayLast[chip, r] == v) return;
            ayLast[chip, r] = v;
            Emit(chip, r, v);
        }

        private void Emit(int chip, int reg, int val)
        {
            if (playStart < 0) playStart = Cpu.Cycles;
            Log.Add((Math.Max(0, (Cpu.Cycles - playStart) * VgmSong.Rate / L.CpuClock), chip, reg, val));
        }

        private readonly int[] snReg = new int[2];
        private readonly int[,] snTone = new int[2, 4];

        /// <summary>SN 쓰기. 클럭이 첫 칩과 다르면 톤 주기를 (첫 칩 클럭 ÷ 이 칩 클럭)배로 고쳐 latch + data 두 바이트로 씀.</summary>
        private void SnWrite(int chip, int v)
        {
            double clk = chip < L.SnClocks.Length ? L.SnClocks[chip] : L.SnClock, clk0 = L.SnClocks.Length > 0 ? L.SnClocks[0] : L.SnClock;
            if (Math.Abs(clk - clk0) < 1) { Emit(3 + chip, 0, v); return; }
            int r;
            if ((v & 0x80) != 0) { r = (v >> 4) & 7; snReg[chip] = r; if ((r & 1) != 0 || r == 6) { Emit(3 + chip, 0, v); return; } snTone[chip, r >> 1] = (snTone[chip, r >> 1] & 0x3F0) | (v & 15); }
            else { r = snReg[chip]; if ((r & 1) != 0 || r == 6) { Emit(3 + chip, 0, v); return; } snTone[chip, r >> 1] = (snTone[chip, r >> 1] & 15) | ((v & 0x3F) << 4); }
            int p = (int)Math.Round(snTone[chip, r >> 1] * clk0 / clk);
            p = Math.Max(1, Math.Min(0x3FF, p));
            Emit(3 + chip, 0, 0x80 | (r << 4) | (p & 15));
            Emit(3 + chip, 0, (p >> 4) & 0x3F);
        }

        /// <summary>칩 자리 읽기 (메모리 · 포트 공통). 못 찾으면 null.</summary>
        private int? ChipRead(int a)
        {
            if (a == L.Latch) { LatchReads++; return latch; }
            if (a == L.LatchClear) { latch = 0; return 0; }
            if (a == L.Timer) return TimerValue();
            for (int i = 0; i < L.AyRead.Length; i++) if (a == L.AyRead[i]) return AyRead(i);
            for (int i = 0; i < L.SnTrigger.Length; i++) if (a == L.SnTrigger[i]) { SnWrite(i, snLatch); return 0xFF; }
            if (L.Reads.TryGetValue(a, out int v)) return v;
            return null;
        }

        private bool ChipWrite(int a, int v)
        {
            bool hit = false;
            for (int i = 0; i < L.AyAddr.Length; i++) if (a == L.AyAddr[i]) { ayAddr[i] = v & 15; hit = true; }
            for (int i = 0; i < L.AyData.Length; i++) if (a == L.AyData[i]) { AyWrite(i, v); hit = true; }
            if (hit) return true;
            for (int i = 0; i < L.Sn.Length; i++) if (a == L.Sn[i]) { SnWrite(i, v); return true; }
            if (a == L.SnLatch) { snLatch = v; return true; }
            for (int i = 0; i < L.SnTrigger.Length; i++) if (a == L.SnTrigger[i]) { SnWrite(i, snLatch); return true; }
            if (a == L.IrqMask) { irqOn = (v & 1) != 0; if (!irqOn) irqLine = false; return true; }
            if (a == L.NmiMask) { nmiOn = (v & 1) != 0; return true; }
            if (a == L.LatchClear) { latch = 0; return true; }
            return false;
        }

        public byte Read(int a)
        {
            a &= 0xFFFF;
            if (a < L.RomEnd) return Rom[a];
            if (a >= L.RamStart && a < L.RamEnd) return Ram[(a - L.RamStart) & L.RamMask];
            if (!L.Io) { var v = ChipRead(L.ChipMask != 0 ? a & L.ChipMask : a); if (v.HasValue) return (byte)v.Value; }
            OtherReads.TryGetValue(a, out int c); OtherReads[a] = c + 1;
            return 0xFF;
        }

        public void Write(int a, byte v)
        {
            a &= 0xFFFF;
            if (a >= L.RamStart && a < L.RamEnd) { Ram[(a - L.RamStart) & L.RamMask] = v; return; }
            if (a < L.RomEnd) return;
            if (!L.Io && ChipWrite(L.ChipMask != 0 ? a & L.ChipMask : a, v)) return;
            OtherWrites.TryGetValue(a, out int c); OtherWrites[a] = c + 1;
        }

        public byte In(int p)
        {
            if (!L.Io) return 0xFF;
            var v = ChipRead(p & 0xFF);
            if (v.HasValue) return (byte)v.Value;
            OtherReads.TryGetValue(0x10000 | (p & 0xFF), out int c); OtherReads[0x10000 | (p & 0xFF)] = c + 1;
            return 0xFF;
        }

        public void Out(int p, byte v)
        {
            if (!L.Io) return;
            if (ChipWrite(p & 0xFF, v)) return;
            OtherWrites.TryGetValue(0x10000 | (p & 0xFF), out int c); OtherWrites[0x10000 | (p & 0xFF)] = c + 1;
        }

        public VgmSong ToVgm(double seconds, double fade)
        {
            var w = new VgmWriter { System = L.Name + " (hoot)", Notes = "hoot psg board" };
            int ays = L.AyData.Length, sns = Math.Max(L.Sn.Length, L.SnTrigger.Length);
            if (ays > 0) w.SetClock(VgmWriter.ClockAy8910, L.AyClock, ays >= 2 ? 0x40000000u : 0);
            if (ays > 2) w.SetClock(VgmWriter.ClockYm2203, L.AyClock * 4);   // 셋째 AY = YM2203 SSG (SSG 클럭 = 마스터 ÷ 4)
            if (sns > 0) w.SetClock(VgmWriter.ClockSn76489, L.SnClocks.Length > 0 ? L.SnClocks[0] : L.SnClock, sns >= 2 ? 0x40000000u : 0);
            if (sns > 0) { w.SetHeaderByte(0x28, (byte)(L.Sn76496 ? 0x06 : 0x03)); w.SetHeaderByte(0x2A, (byte)(L.Sn76496 ? 16 : 15)); }   // 흰 소음 되먹임 · 시프트 너비
            double total = seconds * VgmSong.Rate;
            long at = 0;
            if (ays > 2) { w.Write(0x55, 0x07, 0x3F); for (int ch = 0; ch < 3; ch++) w.Write(0x55, 0x08 + ch, 0); }   // YM2203 FM은 안 씀 · SSG 조용히 시작
            foreach (var x in Log.OrderBy(x => x.t))
            {
                long ts = (long)Math.Min(total, Math.Max(0, x.t));
                if (ts > at) { w.Wait(ts - at); at = ts; }
                if (x.chip < 2) w.Write(0xA0, x.reg | (x.chip << 7), x.val);
                else if (x.chip == 2) w.Write(0x55, x.reg, x.val);
                else w.Write(new byte[] { (byte)(x.chip == 3 ? 0x50 : 0x30), (byte)x.val });
            }
            if ((long)total > at) w.Wait((long)total - at);
            var v = VgmFormat.Read(w.ToArray());
            v.FadeSeconds = Math.Max(0, Math.Min(fade, seconds / 2));
            if (Log.Count == 0) v.UnsupportedChips.Add("(칩 쓰기 없음)");
            return v;
        }
    }
}
