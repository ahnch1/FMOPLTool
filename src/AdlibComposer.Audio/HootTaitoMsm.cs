using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AdlibComposer.Audio.Cpu;
using AdlibComposer.Formats;

namespace AdlibComposer.Audio;

/// <summary>
/// hoot 타이토 Z80 + AY (YM2149) + MSM5232 사운드 보드 (driver taito, type flstory · nycaptor · msisaac · buggychl): 사운드 CPU를 흉내 낸다.
/// <para>배치는 MAME 드라이버 (taito/flstory.cpp · 40love.cpp · nycaptor.cpp · wyvernf0.cpp · msisaac.cpp · buggychl.cpp)의 sound_map을 따른다.
/// 공통: Z80 4MHz, AY · MSM5232 2MHz (축전기 1µF), 명령 래치를 메인이 쓰면 "래치 있음 AND NMI 켬"일 때 NMI (input_merger), 래치를 읽으면 내려감.
/// 소리 → 메인 래치는 메인이 늘 바로 읽은 것으로 (없는 것으로) 둔다. TA7630 음량 · 음색 조절과 DAC는 아직 소리에 넣지 않음.</para>
/// <para>곡: 부팅 1초 뒤 명령, 180초를 AY (×1 또는 ×2) + MSM5232 (이 프로그램 안 명령 C9h) VGM으로.</para>
/// </summary>
public static class HootTaitoMsm
{
    public const double CpuClock = 4000000, AyClock = 2000000, MsmClock = 2000000;
    public const double DefaultSeconds = 180, DefaultFade = 4;

    /// <summary>보드 배치 (MAME sound_map).</summary>
    public sealed class Layout
    {
        public string Name;
        public int RomEnd, RamStart, RamEnd;          // ROM 0000h~RomEnd-1, RAM [RamStart, RamEnd)
        public int[] Ay;                               // AY 주소 (짝 = 주소, +1 = 자료)
        public bool Ym2149;
        public int Msm;                                // MSM5232 0~0Dh
        public int LatchRead, NmiOn, NmiOff, Status = -1;
        public bool NmiOnAtStart;
        public double IrqHz;
        public int StatusPending, StatusEmpty;         // 상태 읽기: 래치 있음이면 StatusPending, 없으면 StatusEmpty (bit)
        public int SoundOn = 0xEF;                     // 드라이버의 "소리 켬" 명령 (메인 CPU가 처음에 보냄)
    }

    private static readonly double Irq122 = 8000000.0 / 0x10000;   // 이산 카운터 ~122Hz

    public static readonly Layout FlStory = new Layout
    {
        Name = "flstory", RomEnd = 0xC000, RamStart = 0xC000, RamEnd = 0xC800, Ay = new[] { 0xC800 }, Ym2149 = true, Msm = 0xCA00,
        LatchRead = 0xD800, NmiOn = 0xDA00, NmiOff = 0xDC00, Status = 0xDA00, StatusPending = 0, StatusEmpty = 1, NmiOnAtStart = true, IrqHz = Irq122,
    };
    public static readonly Layout NyCaptor = new Layout
    {
        Name = "nycaptor", RomEnd = 0xC000, RamStart = 0xC000, RamEnd = 0xC800, Ay = new[] { 0xC800, 0xC802 }, Ym2149 = false, Msm = 0xC900,
        LatchRead = 0xD000, NmiOn = 0xD200, NmiOff = 0xD400, NmiOnAtStart = true, IrqHz = Irq122,
    };
    public static readonly Layout MsIsaac = new Layout
    {
        Name = "msisaac", RomEnd = 0x4000, RamStart = 0x4000, RamEnd = 0x4800, Ay = new[] { 0x8000, 0x8002 }, Ym2149 = false, Msm = 0x8010,
        LatchRead = 0xC000, NmiOn = 0xC001, NmiOff = 0xC002, NmiOnAtStart = false, IrqHz = 60,
    };
    public static readonly Layout BuggyChl = new Layout
    {
        Name = "buggychl", RomEnd = 0x4000, RamStart = 0x4000, RamEnd = 0x4800, Ay = new[] { 0x4800, 0x4802 }, Ym2149 = true, Msm = 0x4810,
        LatchRead = 0x5000, NmiOn = 0x5001, NmiOff = 0x5002, Status = 0x5001, StatusPending = 0, StatusEmpty = 1, NmiOnAtStart = true, IrqHz = 4000000.0 / 2 / 256 / 64, SoundOn = 0xFF,
    };

    public static Layout LayoutOf(string type)
    {
        switch ((type ?? "").Trim().ToLowerInvariant())
        {
            case "flstory": return FlStory;
            case "nycaptor": return NyCaptor;
            case "msisaac": return MsIsaac;
            case "buggychl": return BuggyChl;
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
        var lay = LayoutOf(e.Type) ?? FlStory;
        var rom = new byte[0x10000];
        var missing = new List<string>();
        var unsupported = new HashSet<string>();
        bool any = false;
        foreach (var (type, off, text) in e.Roms)
        {
            if (type != "code") { unsupported.Add(type); continue; }
            if (off < 0 || off >= 0x10000) { unsupported.Add(type + " offset " + off); continue; }
            var d = file(text);
            if (d == null) { missing.Add(text); continue; }
            Array.Copy(d, 0, rom, off, (int)Math.Min(d.Length, 0x10000 - off));
            any = true;
        }
        if (!any) missing.Add("(code)");
        var m = new Machine(lay, rom);
        m.Missing.AddRange(missing);
        foreach (var u in unsupported) m.Unsupported.Add(u);
        m.RunSeconds(1);
        // 이 무렵 타이토 사운드 드라이버는 "소리 켬" 명령 (EFh — EEh = 끔, EAh~EDh = 음량 단계; buggychl은 FFh · FEh) 전에는 곡 명령을 받아도
        // 소리를 안 낸다 (victnine · nycaptor · buggychl 디스어셈블) — 메인 CPU가 처음에 보내는 것
        m.Send(lay.SoundOn);
        m.RunSeconds(0.1);
        return m;
    }

    public sealed class Machine : IZ80Bus
    {
        public readonly Layout L;
        public readonly byte[] Rom;
        public readonly byte[] Ram;
        public readonly Z80 Cpu;
        public readonly List<string> Missing = new List<string>();
        public readonly HashSet<string> Unsupported = new HashSet<string>();
        /// <summary>쓰기: chip 0 · 1 = AY, 2 = MSM5232.</summary>
        public readonly List<(double t, int chip, int reg, int val)> Log = new List<(double, int, int, int)>();
        public int Irqs, Nmis, LatchReads;
        public readonly Dictionary<int, int> OtherWrites = new Dictionary<int, int>(), OtherReads = new Dictionary<int, int>();

        private int latch;
        private bool pending, nmiOn, nmiLine;
        private readonly int[] ayAddr = new int[2];
        private readonly int[,] ayReg = new int[2, 16];
        private readonly int[,] last = new int[3, 16];
        private long playStart = -1;
        private readonly double irqCycles;
        private double nextIrq;
        private bool irqLine;

        public Machine(Layout layout, byte[] rom)
        {
            L = layout;
            Rom = rom;
            Ram = new byte[layout.RamEnd - layout.RamStart];
            for (int c = 0; c < 3; c++) for (int r = 0; r < 16; r++) last[c, r] = -1;
            nmiOn = layout.NmiOnAtStart;
            irqCycles = CpuClock / layout.IrqHz;
            Cpu = new Z80(this);
            Cpu.PC = 0; Cpu.SP = 0xFFFF; Cpu.Im = 1;
            nextIrq = irqCycles;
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
            UpdateNmi();
        }

        /// <summary>input_merger (모두 높음): 래치 있음 AND NMI 켬 → 올라갈 때 NMI.</summary>
        private void UpdateNmi()
        {
            bool line = pending && nmiOn;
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

        public void RunSeconds(double s) { Run((long)(CpuClock * s)); }

        public void Run(long cycles)
        {
            long end = Cpu.Cycles + cycles;
            while (Cpu.Cycles < end)
            {
                if (Cpu.Cycles >= nextIrq) { nextIrq += irqCycles; irqLine = true; }
                if (irqLine && Cpu.Iff1)
                {
                    irqLine = false;   // irq0_line_hold: 받으면 내려감
                    Irqs++;
                    Cpu.Halted = false;
                    Cpu.Iff1 = Cpu.Iff2 = false;
                    Push(Cpu.PC);
                    Cpu.PC = 0x38;
                    Cpu.Cycles += 13;
                }
                if (Cpu.Halted) { Cpu.Cycles = Math.Max(Cpu.Cycles + 1, Math.Min(end, (long)Math.Ceiling(nextIrq))); continue; }
                Cpu.Step();
            }
        }

        public byte Read(int a)
        {
            a &= 0xFFFF;
            if (a < L.RomEnd) return Rom[a];
            if (a >= L.RamStart && a < L.RamEnd) return Ram[a - L.RamStart];
            if (a == L.LatchRead) { LatchReads++; pending = false; UpdateNmi(); return (byte)latch; }
            if (a == L.Status) return (byte)(pending ? L.StatusPending : L.StatusEmpty);   // 소리 → 메인 래치는 늘 비어 있음 (bit1 = 0)
            if (a >= 0xE000 && a < 0xF000) return Rom[a];   // 진단 ROM 자리 (비어 있음)
            OtherReads.TryGetValue(a, out int c); OtherReads[a] = c + 1;
            return 0xFF;
        }

        public void Write(int a, byte v)
        {
            a &= 0xFFFF;
            if (a < L.RomEnd) return;
            if (a >= L.RamStart && a < L.RamEnd) { Ram[a - L.RamStart] = v; return; }
            for (int i = 0; i < L.Ay.Length; i++)
            {
                if (a == L.Ay[i]) { ayAddr[i] = v & 15; return; }
                if (a == L.Ay[i] + 1) { AyWrite(i, ayAddr[i], v); return; }
            }
            if (a >= L.Msm && a <= L.Msm + 0x0D) { Chip(2, a - L.Msm, v); return; }
            if (a == L.NmiOn) { nmiOn = true; UpdateNmi(); return; }
            if (a == L.NmiOff) { nmiOn = false; UpdateNmi(); return; }
            if (a == L.LatchRead) return;   // 소리 → 메인 래치
            OtherWrites.TryGetValue(a, out int c); OtherWrites[a] = c + 1;
        }

        public byte In(int port) { return 0xFF; }
        public void Out(int port, byte v) { }

        private void AyWrite(int chip, int reg, int v)
        {
            ayReg[chip, reg] = v;
            if (reg >= 14) return;   // 포트 A · B = TA7630 음량 (아직 안 씀)
            Chip(chip, reg, v);
        }

        private void Chip(int chip, int reg, int v)
        {
            if (!(chip < 2 && reg == 13) && last[chip, reg] == v && chip < 2) return;
            last[chip, reg] = v;
            if (playStart < 0) playStart = Cpu.Cycles;
            Log.Add((Math.Max(0, (Cpu.Cycles - playStart) * VgmSong.Rate / CpuClock), chip, reg, v));
        }

        public VgmSong ToVgm(double seconds, double fade)
        {
            var w = new VgmWriter { System = "Taito Z80 + AY + MSM5232 (hoot)", Notes = "hoot taito " + L.Name };
            w.SetClock(VgmWriter.ClockAy8910, AyClock, L.Ay.Length > 1 ? 0x40000000u : 0);
            if (L.Ym2149) w.SetHeaderByte(0x78, 0x10);
            double total = seconds * VgmSong.Rate;
            long at = 0;
            foreach (var x in Log.OrderBy(x => x.t))
            {
                long ts = (long)Math.Min(total, Math.Max(0, x.t));
                if (ts > at) { w.Wait(ts - at); at = ts; }
                if (x.chip <= 1) w.Write(0xA0, x.reg | (x.chip << 7), x.val);
                else w.Write(new byte[] { Msm5232Command, (byte)x.reg, (byte)x.val, 0 });
            }
            if ((long)total > at) w.Wait((long)total - at);
            var v = VgmFormat.Read(w.ToArray());
            v.FadeSeconds = Math.Max(0, Math.Min(fade, seconds / 2));
            v.Msm5232Clock = MsmClock;
            if (Log.Count == 0) v.UnsupportedChips.Add("(칩 쓰기 없음)");
            return v;
        }
    }

    /// <summary>VGM 안 MSM5232 명령 (이 프로그램 안에서만): C9h rr vv 00.</summary>
    public const byte Msm5232Command = 0xC9;
}
