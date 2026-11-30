using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AdlibComposer.Audio.Cpu;
using AdlibComposer.Formats;

namespace AdlibComposer.Audio;

/// <summary>
/// hoot 타이토 Z80 + YM2203 사운드 보드 (driver taito, type lsasquad · kabukiz …): 사운드 CPU를 흉내 낸다.
/// <para>배치는 MAME 드라이버 sound_map을 따른다.
/// lsasquad (taito/lsasquad.cpp): Z80 3MHz, ROM ~7FFFh, RAM 8000h~87FFh, YM2203 A000h · A001h (3MHz, IRQ → INT), AY C000h · C001h (3MHz), 래치 D000h,
/// NMI 끔 D400h · 켬 D800h (input_merger: 래치 있음 AND 켬 → NMI), D800h 읽기 = bit0 래치 있음 · bit1 소리 → 메인 (늘 0).
/// kabukiz (taito/tnzs.cpp tnzsb 보드의 셋째 CPU): Z80 6MHz, ROM ~7FFFh + 뱅크 8000h~BFFFh (16KB × 8, YM2203 포트 A 쓰기), RAM E000h~FFFFh,
/// YM2203 I/O 00h · 01h (3MHz, 타이머 → NMI), 래치 I/O 02h (메인이 쓰면 IRQ hold).</para>
/// <para>곡: 부팅 1초 뒤 명령, 180초를 YM2203 (+ AY) VGM으로.</para>
/// </summary>
public static class HootTaitoOpn
{
    public const double DefaultSeconds = 180, DefaultFade = 4;

    public enum Cmd { LatchNmi, LatchIrq }

    public sealed class Layout
    {
        public string Name;
        public double CpuClock, OpnClock, AyClock;
        public int RomEnd = 0x8000, RamStart, RamEnd;
        public int BankStart = -1, BankSize = 0x4000;   // 뱅크 창 (없으면 −1), 롬 안 뱅크 n = n × BankSize
        public int Opn = -1, OpnIo = -1, Ay = -1;       // 메모리 · I/O 자리 (없으면 −1)
        public int Latch = -1, LatchIo = -1, NmiOn = -1, NmiOff = -1, Status = -1;
        public Cmd Command;
        public bool OpnTimerNmi;                         // YM2203 타이머가 NMI (아니면 INT)
        public bool NmiOnAtStart = true;
        public double IrqHz;                             // 주기 INT (0 = 없음)
        public int SoundOn = -1;                         // 부팅 때 보낼 "소리 켬" 명령 (없으면 −1) — lsasquad EFh (EEh = 끔)
    }

    public static readonly Layout LsaSquad = new Layout
    {
        Name = "lsasquad", CpuClock = 3000000, OpnClock = 3000000, AyClock = 3000000, RamStart = 0x8000, RamEnd = 0x8800,
        Opn = 0xA000, Ay = 0xC000, Latch = 0xD000, NmiOff = 0xD400, NmiOn = 0xD800, Status = 0xD800, Command = Cmd.LatchNmi, SoundOn = 0xEF,
    };
    public static readonly Layout KabukiZ = new Layout
    {
        Name = "kabukiz", CpuClock = 6000000, OpnClock = 3000000, RamStart = 0xE000, RamEnd = 0x10000, BankStart = 0x8000,
        OpnIo = 0x00, LatchIo = 0x02, Command = Cmd.LatchIrq, OpnTimerNmi = true,
    };

    public static Layout LayoutOf(string type)
    {
        switch ((type ?? "").Trim().ToLowerInvariant())
        {
            case "lsasquad": return LsaSquad;
            case "kabukiz": return KabukiZ;
            default: return null;
        }
    }

    public static bool Handles(string driver, string type)
    {
        return string.Equals((driver ?? "").Trim(), "taito", StringComparison.OrdinalIgnoreCase) && LayoutOf(type) != null;
    }

    public static VgmSong Render(HootArchive.Entry e, string dir, int code, double seconds = DefaultSeconds, double fade = DefaultFade)
    {
        var m = Boot(e, name => { string f = HootArchive.FindFile(dir, name); return f != null ? File.ReadAllBytes(f) : null; });
        m.Play(code);
        m.RunSeconds(seconds);
        return m.ToVgm(seconds, fade);
    }

    public static Machine Boot(HootArchive.Entry e, Func<string, byte[]> file)
    {
        var lay = LayoutOf(e.Type) ?? LsaSquad;
        var rom = new byte[0x20000];
        var missing = new List<string>();
        var unsupported = new HashSet<string>();
        bool any = false;
        foreach (var (type, off, text) in e.Roms)
        {
            if (type != "code") { unsupported.Add(type); continue; }
            if (off < 0 || off >= rom.Length) { unsupported.Add(type + " offset " + off); continue; }
            var d = file(text);
            if (d == null) { missing.Add(text); continue; }
            Array.Copy(d, 0, rom, off, (int)Math.Min(d.Length, rom.Length - off));
            any = true;
        }
        if (!any) missing.Add("(code)");
        var m = new Machine(lay, rom);
        m.Missing.AddRange(missing);
        foreach (var u in unsupported) m.Unsupported.Add(u);
        m.RunSeconds(1);
        if (lay.SoundOn >= 0) { m.Send(lay.SoundOn); m.RunSeconds(0.1); }   // 메인 CPU가 처음에 보내는 "소리 켬" (그 전에는 곡 명령을 받아도 소리 없음)
        return m;
    }

    public sealed class Machine : IZ80Bus
    {
        public readonly Layout L;
        public readonly byte[] Rom, Ram;
        public readonly Z80 Cpu;
        public readonly List<string> Missing = new List<string>();
        public readonly HashSet<string> Unsupported = new HashSet<string>();
        /// <summary>칩 쓰기: chip 0 = YM2203, 2 = AY.</summary>
        public readonly List<(double t, int chip, int reg, int val)> Log = new List<(double, int, int, int)>();
        public int Irqs, Nmis, LatchReads;
        public readonly Dictionary<int, int> OtherWrites = new Dictionary<int, int>(), OtherReads = new Dictionary<int, int>();

        private int latch, bank;
        private bool pending, nmiOn, nmiLine, latchIrq;
        private int opnAddr, ayAddr;
        private readonly int[] opnReg = new int[0x100];
        private long playStart = -1;
        private readonly double irqCycles;
        private double nextIrq;
        private bool periodicIrq;
        private int timerA, timerB, timerCtl, timerFlags;
        private long nextTimerA = long.MaxValue, nextTimerB = long.MaxValue;
        private readonly int[] last = Enumerable.Repeat(-1, 0x300).ToArray();

        public Machine(Layout layout, byte[] rom)
        {
            L = layout;
            Rom = rom;
            Ram = new byte[layout.RamEnd - layout.RamStart];
            nmiOn = layout.NmiOnAtStart;
            irqCycles = layout.IrqHz > 0 ? layout.CpuClock / layout.IrqHz : double.MaxValue;
            nextIrq = irqCycles;
            Cpu = new Z80(this);
            Cpu.PC = 0; Cpu.SP = 0xFFFF; Cpu.Im = 1;
        }

        public void Play(int code)
        {
            var init = Log.Select(x => (0.0, x.chip, x.reg, x.val)).ToList();
            Log.Clear();
            Log.AddRange(init);
            playStart = Cpu.Cycles;
            Send(code & 0xFF);
        }

        /// <summary>메인 CPU가 명령 래치를 씀.</summary>
        public void Send(int code)
        {
            latch = code;
            pending = true;
            if (L.Command == Cmd.LatchIrq) latchIrq = true;
            UpdateNmi();
        }

        private bool NmiWanted { get { return (L.Command == Cmd.LatchNmi && pending && nmiOn) || (L.OpnTimerNmi && timerFlags != 0); } }

        private void UpdateNmi()
        {
            bool line = NmiWanted;
            if (line && !nmiLine)
            {
                Nmis++;
                Cpu.Halted = false;
                Cpu.Iff2 = Cpu.Iff1;
                Cpu.Iff1 = false;
                Push(Cpu.PC);
                Cpu.PC = 0x66;
                Cpu.Cycles += 11;
            }
            nmiLine = line;
        }

        private void Push(int v)
        {
            Cpu.SP = (Cpu.SP - 2) & 0xFFFF;
            Write(Cpu.SP, (byte)v); Write((Cpu.SP + 1) & 0xFFFF, (byte)(v >> 8));
        }

        private long TimerAPeriod { get { return Math.Max(1, (long)(72.0 * (1024 - timerA) / L.OpnClock * L.CpuClock)); } }
        private long TimerBPeriod { get { return Math.Max(1, (long)(1152.0 * (256 - timerB) / L.OpnClock * L.CpuClock)); } }

        public void RunSeconds(double s) { Run((long)(L.CpuClock * s)); }

        public void Run(long cycles)
        {
            long end = Cpu.Cycles + cycles;
            while (Cpu.Cycles < end)
            {
                long now = Cpu.Cycles;
                if (now >= nextIrq) { nextIrq += irqCycles; periodicIrq = true; }
                bool tick = false;
                if (now >= nextTimerA) { nextTimerA += TimerAPeriod; if ((timerCtl & 4) != 0) { timerFlags |= 1; tick = true; } }
                if (now >= nextTimerB) { nextTimerB += TimerBPeriod; if ((timerCtl & 8) != 0) { timerFlags |= 2; tick = true; } }
                if (tick && L.OpnTimerNmi) UpdateNmi();
                bool line = periodicIrq || latchIrq || (!L.OpnTimerNmi && timerFlags != 0);
                if (line && Cpu.Iff1)
                {
                    periodicIrq = false; latchIrq = false;   // hold: 받으면 내려감 (YM2203 타이머는 깃발을 지울 때까지)
                    Irqs++;
                    Cpu.Halted = false;
                    Cpu.Iff1 = Cpu.Iff2 = false;
                    Push(Cpu.PC);
                    Cpu.PC = 0x38;
                    Cpu.Cycles += 13;
                }
                if (Cpu.Halted)
                {
                    long next = Math.Min((long)Math.Ceiling(nextIrq), Math.Min(nextTimerA, nextTimerB));
                    Cpu.Cycles = Math.Max(Cpu.Cycles + 1, Math.Min(end, next));
                    continue;
                }
                Cpu.Step();
            }
        }

        private byte OpnRead(int a)
        {
            if ((a & 1) == 0) return (byte)(timerFlags & 3);   // 상태 (바쁨 없음)
            return (byte)(opnAddr < 0x10 ? opnReg[opnAddr] : 0);   // SSG 레지스터 되읽기
        }

        public byte Read(int a)
        {
            a &= 0xFFFF;
            if (a < L.RomEnd) return Rom[a];
            if (L.BankStart >= 0 && a >= L.BankStart && a < L.BankStart + L.BankSize) return Rom[(bank * L.BankSize + a - L.BankStart) % Rom.Length];
            if (a >= L.RamStart && a < L.RamEnd) return Ram[a - L.RamStart];
            if (L.Opn >= 0 && (a & ~1) == L.Opn) return OpnRead(a);
            if (a == L.Latch) return ReadLatch();
            if (a == L.Status) return (byte)(pending ? 1 : 0);   // bit0 = 래치 있음, bit1 = 소리 → 메인 (늘 비어 있음)
            if (a >= 0xE000 && a < 0xF000) return 0;   // 진단 ROM 자리
            OtherReads.TryGetValue(a, out int c); OtherReads[a] = c + 1;
            return 0xFF;
        }

        private byte ReadLatch()
        {
            LatchReads++;
            pending = false;
            UpdateNmi();
            return (byte)latch;
        }

        public void Write(int a, byte v)
        {
            a &= 0xFFFF;
            if (a >= L.RamStart && a < L.RamEnd) { Ram[a - L.RamStart] = v; return; }
            if (a < L.RomEnd || (L.BankStart >= 0 && a >= L.BankStart && a < L.BankStart + L.BankSize)) return;
            if (L.Opn >= 0 && (a & ~1) == L.Opn) { OpnPort(a & 1, v); return; }
            if (L.Ay >= 0 && a == L.Ay) { ayAddr = v & 15; return; }
            if (L.Ay >= 0 && a == L.Ay + 1) { if (ayAddr < 14) Emit(2, ayAddr, v); return; }
            if (a == L.NmiOn) { nmiOn = true; UpdateNmi(); return; }
            if (a == L.NmiOff) { nmiOn = false; UpdateNmi(); return; }
            if (a == L.Latch) return;   // 소리 → 메인 래치
            OtherWrites.TryGetValue(a, out int c); OtherWrites[a] = c + 1;
        }

        public byte In(int port)
        {
            port &= 0xFF;
            if (L.OpnIo >= 0 && (port & ~1) == L.OpnIo) return OpnRead(port);
            if (port == L.LatchIo) return ReadLatch();
            return 0xFF;
        }

        public void Out(int port, byte v)
        {
            port &= 0xFF;
            if (L.OpnIo >= 0 && (port & ~1) == L.OpnIo) { OpnPort(port & 1, v); return; }
            OtherWrites.TryGetValue(0x10000 | port, out int c); OtherWrites[0x10000 | port] = c + 1;
        }

        private void OpnPort(int a1, int v)
        {
            if (a1 == 0) { opnAddr = v; return; }
            int reg = opnAddr;
            if (reg < 0x10) opnReg[reg] = v;
            switch (reg)
            {
                case 0x0E: if (L.BankStart >= 0 && v != 0xFF) bank = v & 7; return;   // 포트 A = 뱅크 (kabukiz sound_bank_w)
                case 0x0F: return;   // 포트 B (kabukiz DAC — 아직 안 씀)
                case 0x24: timerA = (timerA & 3) | (v << 2); return;
                case 0x25: timerA = (timerA & 0x3FC) | (v & 3); return;
                case 0x26: timerB = v; return;
                case 0x27:
                    {
                        int old = timerCtl;
                        timerCtl = v;
                        if ((v & 0x10) != 0) timerFlags &= ~1;
                        if ((v & 0x20) != 0) timerFlags &= ~2;
                        if ((v & 1) != 0 && (old & 1) == 0) nextTimerA = Cpu.Cycles + TimerAPeriod; else if ((v & 1) == 0) nextTimerA = long.MaxValue;
                        if ((v & 2) != 0 && (old & 2) == 0) nextTimerB = Cpu.Cycles + TimerBPeriod; else if ((v & 2) == 0) nextTimerB = long.MaxValue;
                        if (L.OpnTimerNmi) UpdateNmi();
                        Emit(0, reg, v & 0xC0);
                        return;
                    }
            }
            Emit(0, reg, v);
        }

        private void Emit(int chip, int reg, int val)
        {
            bool keep = chip == 0 && (reg == 0x28 || reg == 0x0D || (reg >= 0xA0 && reg <= 0xAE)) || chip == 2 && reg == 13;   // 27h는 모드 비트만 내므로 같으면 버림 (kabukiz는 타이머 NMI마다 다시 씀)
            if (!keep && last[chip << 8 | reg] == val) return;
            last[chip << 8 | reg] = val;
            if (playStart < 0) playStart = Cpu.Cycles;
            Log.Add((Math.Max(0, (Cpu.Cycles - playStart) * VgmSong.Rate / L.CpuClock), chip, reg, val));
        }

        public VgmSong ToVgm(double seconds, double fade)
        {
            var w = new VgmWriter { System = "Taito Z80 + YM2203 (hoot)", Notes = "hoot taito " + L.Name };
            w.SetClock(VgmWriter.ClockYm2203, L.OpnClock);
            bool ay = Log.Any(x => x.chip == 2);
            if (ay) w.SetClock(VgmWriter.ClockAy8910, L.AyClock);
            double total = seconds * VgmSong.Rate;
            long at = 0;
            foreach (var x in Log.OrderBy(x => x.t))
            {
                long ts = (long)Math.Min(total, Math.Max(0, x.t));
                if (ts > at) { w.Wait(ts - at); at = ts; }
                if (x.chip == 0) w.Write(0x55, x.reg, x.val); else w.Write(0xA0, x.reg, x.val);
            }
            if ((long)total > at) w.Wait((long)total - at);
            var v = VgmFormat.Read(w.ToArray());
            v.FadeSeconds = Math.Max(0, Math.Min(fade, seconds / 2));
            if (Log.Count == 0) v.UnsupportedChips.Add("(칩 쓰기 없음)");
            return v;
        }
    }
}
