using System;
using System.Collections.Generic;
using System.IO;
using AdlibComposer.Audio.Chips;
using AdlibComposer.Audio.Cpu;
using AdlibComposer.Formats;

namespace AdlibComposer.Audio;

/// <summary>
/// hoot 아이렘 M92 · M107 (driver irem, type m92): 암호 V35 사운드 CPU + YM2151 + GA20.
/// <para>MAME irem/m92.cpp sound_map: ROM 00000h~1FFFFh (sl0 짝 · sh0 홀 바이트), RAM A0000h~A3FFFh, GA20 A8000h~A803Fh (짝 주소), YM2151 A8040h · A8042h,
/// 래치 A8044h (읽기 = 곡 코드, 쓰기 = 받음), 답 A8046h, FFFF0h~ = ROM 1FFF0h. V35 14.318181MHz (내부 클럭 = ÷ PCK), YM2151 · GA20 3.579545MHz.
/// YM2151 IRQ → INTP0, 래치 → INTP1 (올라갈 때). 명령 바이트는 게임마다 표로 풂 (hoot subtype → <see cref="IremCpu"/>).</para>
/// <para>V35 내부 (MAME v25 · v25sfr): 데이터 접근 FFE00h~FFEFFh = 내부 RAM, FFF00h~FFFFFh = SFR (명령 읽기는 늘 프로그램 공간). 인터럽트 우선도 (EXIC · TMIC · ISPR · FINT),
/// 타이머 0 · 1 (간격 · 한 번), 시간 기준 INTTB. 레지스터 뱅크 · 매크로 서비스는 없음 (진단으로 셈).</para>
/// </summary>
public static class HootIremM92
{
    public const int OutputRate = 44100;
    public const double Xtal = 14318181, ChipClock = 14318181 / 4.0;
    public const double DefaultSeconds = 180, DefaultFade = 4;

    public static bool Handles(string driver, string type)
    {
        return string.Equals((driver ?? "").Trim(), "irem", StringComparison.OrdinalIgnoreCase) && string.Equals((type ?? "").Trim(), "m92", StringComparison.OrdinalIgnoreCase);
    }

    public static VgmSong Load(string path)
    {
        string file = ChipSongs.FilePart(path);
        NezM3u.SplitTrack(path, out int n);
        var e = HootArchive.Load(file);
        if (e.Titles.Count == 0) throw new InvalidDataException("hoot 항목에 곡 목록(titlelist)이 없습니다.");
        n = Math.Max(0, Math.Min(n, e.Titles.Count - 1));
        var (code, title) = e.Titles[n];
        string dir = Path.GetDirectoryName(Path.GetFullPath(file));
        var w = new VgmWriter { Title = title, Game = e.Name, System = "Irem M92 (hoot)" };
        w.Wait((long)Math.Round((DefaultSeconds + DefaultFade) * VgmSong.Rate));
        var v = VgmFormat.Read(w.ToArray());
        v.FilePath = path;
        v.FadeSeconds = DefaultFade;
        v.SelfRunningName = "Irem M92 (V35 + YM2151 + GA20)";
        Func<string, byte[]> read = name => { string f = HootArchive.FindFile(dir, name); return f != null ? File.ReadAllBytes(f) : null; };
        var pre = System.Threading.Tasks.Task.Run(() => StartMachine(e, read, code));
        int taken = 0;
        v.SelfRunning = () => new Chip(() => System.Threading.Interlocked.Exchange(ref taken, 1) == 0 ? pre.GetAwaiter().GetResult() : StartMachine(e, read, code), v.SelfRunningName);
        v.SourceFormat = "hoot irem m92 (V35 + YM2151 + GA20, 곡 코드 0x" + code.ToString("X2") + ", 길이 " + DefaultSeconds + "초 고정)";
        return v;
    }

    private static Board StartMachine(HootArchive.Entry e, Func<string, byte[]> read, int code) { var m = Boot(e, read); m.Request(code); return m; }

    public static double BootSeconds = 1.0;
    public static double OpmLevel = 0.75, PcmLevel = 1.2;

    public static Board Boot(HootArchive.Entry e, Func<string, byte[]> file)
    {
        var rom = new byte[0x20000];
        var pcm = new byte[0x100000];
        int pcmLen = 0;
        var missing = new List<string>();
        var un = new HashSet<string>();
        foreach (var (type, off0, text) in e.Roms)
        {
            int off = (int)Math.Max(0, off0);
            var d = file(text);
            if (d == null) { missing.Add(text); continue; }
            switch (type)
            {
                case "code":
                    for (int i = 0; i < d.Length && off + 2 * i < rom.Length; i++) rom[off + 2 * i] = d[i];   // offset 0 = 짝, 1 = 홀
                    break;
                case "pcm":
                    Array.Copy(d, 0, pcm, off, Math.Min(d.Length, pcm.Length - off));
                    pcmLen = Math.Max(pcmLen, off + d.Length);
                    break;
                default: un.Add(type); break;
            }
        }
        if (pcmLen > 0 && pcmLen < pcm.Length) Array.Resize(ref pcm, pcmLen);
        int sub = (int)e.Option("subtype", 0);
        // hoot 기본 opm_mix 120h · pcm_mix 2D0h = MAME 비 (YM2151 0.4 : GA20 1.0) → 기본값을 1로 보고 넘치지 않게 줄임
        var m = new Board(rom, pcm, IremCpu.Table(sub), e.Option("opm_mix", 0x120) / (double)0x120 * OpmLevel, e.Option("pcm_mix", 0x2D0) / (double)0x2D0 * PcmLevel);
        m.Missing.AddRange(missing);
        foreach (var u in un) m.Unsupported.Add(u);
        m.RunSeconds(BootSeconds);
        return m;
    }

    public sealed class Chip : ISoundChip, ISelfRunningChip
    {
        private readonly Func<Board> boot;
        private readonly string name;
        private Board m;
        private bool failed;
        public Chip(Func<Board> boot, string name) { this.boot = boot; this.name = name; }
        public Board Board { get { return m; } }
        private bool Ensure()
        {
            if (m != null) return true;
            if (failed) return false;
            try { m = boot(); return true; } catch (Exception) { failed = true; return false; }
        }
        public string Name { get { return name; } }
        public int NativeRate { get { return OutputRate; } }
        public int ChannelCount { get { return 12; } }
        public string ChannelLabel(int ch) { return ch < 8 ? "FM " + (ch + 1) : "GA20 " + (ch - 7); }
        public void Reset() { }
        public void Write(int port, int reg, int value) { }
        public void Generate(out int left, out int right)
        {
            if (!Ensure()) { left = right = 0; return; }
            m.Generate(out left, out right);
        }
        public void Skip(double seconds) { if (!Ensure()) return; long k = (long)(seconds * OutputRate); for (long i = 0; i < k; i++) m.Generate(out _, out _); }
        public int VoicesUsed { get { return 0; } }
        public void SetMute(int ch, bool mute)
        {
            if (!Ensure()) return;
            if (ch < 8) m.Opm.SetMute(ch, mute); else if (ch < 12) m.Pcm.Muted[ch - 8] = mute;
        }
        public void SetPitch(int ch, double ratio) { }
        public double ChannelFrequency(int ch) { return m != null && ch < 8 ? m.Opm.ChannelFrequency(ch) : 0; }
        public float ChannelLevel(int ch) { return m == null ? 0 : ch < 8 ? m.Opm.ChannelLevel(ch) : m.Pcm.Level(ch - 8); }
        public bool ChannelActive(int ch) { return m != null && (ch < 8 ? m.Opm.ChannelActive(ch) : m.Pcm.Active(ch - 8)); }
    }

    public sealed class Board : IX86Bus
    {
        // V35 인터럽트 원천 (비트)
        private const int INTTU0 = 1, INTTU1 = 2, INTTU2 = 4, INTP0 = 8, INTP1 = 16, INTP2 = 32, INTTB = 64, INTD0 = 128, INTD1 = 256;

        public readonly byte[] Rom, Ram = new byte[0x4000];
        public readonly X86 Cpu;
        public readonly Ym2151 Opm = new Ym2151(ChipClock);
        public readonly IremGA20 Pcm;
        public readonly List<string> Missing = new List<string>();
        public readonly HashSet<string> Unsupported = new HashSet<string>();
        public readonly Dictionary<int, int> OtherReads = new Dictionary<int, int>(), OtherWrites = new Dictionary<int, int>(), SfrWrites = new Dictionary<int, int>();
        public Dictionary<int, int> PcCount;
        public readonly long[] Taken = new long[32];
        public long OpmWrites, LatchReads, BankIrqs, MacroIrqs, InternalRamWrites;
        public int Replies;

        private readonly byte[] iram = new byte[0x100];
        private readonly double opmGain, pcmGain;

        // V35 상태
        private int idb = 0xFFE00, pending, unmasked = 0, macro, bank, ispr, irqs, prc = 0x4E, pck = 8, tb = 20;
        private int prioIntp = 7, prioTu = 7, prioD = 7;
        private int tmc0, tmc1, tm0, md0, tm1, md1, intm;
        private readonly byte[] sfr = new byte[0x100];
        private bool intp0, intp1;
        private double clocks;           // 바깥 클럭 (14.318MHz)
        private long lastCycles;
        private double nextTu0 = double.MaxValue, nextTu1 = double.MaxValue, nextTu2 = double.MaxValue, nextTb;
        private double periodTu0;

        // YM2151
        private int opmAddr, timerA, timerB, timerCtl, timerFlags;
        private double nextTimerA = double.MaxValue, nextTimerB = double.MaxValue;
        // 래치
        private int latch;
        private bool latchFull;

        // 소리 (출력 표본마다)
        private readonly double clocksPerSample = Xtal / OutputRate, opmStep, pcmStep;
        private double opmPhase = 1, pcmPhase;
        private int opl, opr, ocl, ocr;
        private double pcmAcc; private int pcmN;

        public Board(byte[] rom, byte[] pcm, byte[] table, double opmGain, double pcmGain)
        {
            Rom = rom; this.opmGain = opmGain; this.pcmGain = pcmGain;
            Pcm = new IremGA20(ChipClock) { Rom = pcm };
            opmStep = (double)Opm.NativeRate / OutputRate;
            pcmStep = Pcm.SampleRate / OutputRate;
            Cpu = new X86(this) { Nec = true, OpcodeTable = table };
            Cpu.CodeRead = a => ProgRead(a);
            Cpu.Fint = Fint;
            Cpu.SfrRead = a => DataRead(a & 0x1FF);
            Cpu.SfrWrite = (a, v) => DataWrite(a & 0x1FF, (byte)v);
            Cpu.Reset();
            nextTb = (double)pck * (1L << tb);
        }

        public void RunSeconds(double s) { long n = (long)(s * OutputRate); for (long i = 0; i < n; i++) Generate(out _, out _); }

        /// <summary>곡 요청: 드라이버는 00h를 한 번 받아야 명령을 받기 시작 ([0319h] = FFh), 그다음 0 아닌 바이트 = 곡 · 효과음 번호.</summary>
        public void Request(int code) { Send(0); Send(code & 0xFF); }

        private readonly Queue<int> toSend = new Queue<int>();

        /// <summary>래치에 한 바이트 (앞 것을 CPU가 받은 뒤 보냄).</summary>
        public void Send(int v) { toSend.Enqueue(v & 0xFF); Pump(); }

        private void Pump()
        {
            if (latchFull || toSend.Count == 0) return;
            latch = toSend.Dequeue(); latchFull = true; SetIntp(1, true);
        }

        private void SetIntp(int n, bool state)
        {
            if (n == 0) { if (state && !intp0) pending |= INTP0; intp0 = state; }
            else { if (state && !intp1) pending |= INTP1; intp1 = state; }
        }

        // ----- 시간 -----

        private void Advance()
        {
            long c = Cpu.Cycles;
            clocks += (c - lastCycles) * (double)pck;
            lastCycles = c;
        }

        private double NextEvent()
        {
            double n = nextTb;
            n = Math.Min(n, Math.Min(nextTu0, Math.Min(nextTu1, nextTu2)));
            return Math.Min(n, Math.Min(nextTimerA, nextTimerB));
        }

        private void Events()
        {
            while (clocks >= nextTb) { nextTb += (double)pck * (1L << tb); pending |= INTTB; }
            if (clocks >= nextTu0) { pending |= INTTU0; nextTu0 = (tmc0 & 1) == 0 && periodTu0 > 0 ? nextTu0 + periodTu0 : double.MaxValue; }
            if (clocks >= nextTu1) { pending |= INTTU1; nextTu1 = double.MaxValue; }
            if (clocks >= nextTu2)
            {
                pending |= INTTU2; if ((tmc0 & 1) == 0) pending |= INTTU1;
                nextTu2 = (tmc1 & 0x80) != 0 ? nextTu2 + Tm1Period(md1) : double.MaxValue;
            }
            if (clocks >= nextTimerA) { nextTimerA += TimerAPeriod; if ((timerCtl & 4) != 0) timerFlags |= 1; }
            if (clocks >= nextTimerB) { nextTimerB += TimerBPeriod; if ((timerCtl & 8) != 0) timerFlags |= 2; }
            SetIntp(0, timerFlags != 0);
            Pump();
        }

        private double TimerAPeriod { get { return Math.Max(1, 64.0 * (1024 - timerA) * 4); } }        // YM 클럭 = 바깥 ÷ 4
        private double TimerBPeriod { get { return Math.Max(1, 1024.0 * (256 - timerB) * 4); } }
        private double Tm1Period(int md) { return (double)pck * (md + 1) * ((tmc1 & 0x40) != 0 ? 128 : 6); }

        private void CheckInterrupt()
        {
            int p = pending & unmasked;
            if (p == 0 || !Cpu.GetFlag(X86.IF)) return;
            for (int i = 0; i < 8; i++)
            {
                if ((ispr & (1 << i)) != 0) return;
                int src = 0, vec = 0;
                if (prioTu == i) { if ((p & INTTU0) != 0) { src = INTTU0; vec = 28; } else if ((p & INTTU1) != 0) { src = INTTU1; vec = 29; } else if ((p & INTTU2) != 0) { src = INTTU2; vec = 30; } }
                if (src == 0 && prioD == i) { if ((p & INTD0) != 0) { src = INTD0; vec = 20; } else if ((p & INTD1) != 0) { src = INTD1; vec = 21; } }
                if (src == 0 && prioIntp == i) { if ((p & INTP0) != 0) { src = INTP0; vec = 24; } else if ((p & INTP1) != 0) { src = INTP1; vec = 25; } else if ((p & INTP2) != 0) { src = INTP2; vec = 26; } }
                if (src == 0 && i == 7 && (p & INTTB) != 0) { src = INTTB; vec = 31; }
                if (src == 0) continue;
                if ((macro & src) != 0) { MacroIrqs++; pending &= ~src; return; }
                if ((bank & src) != 0) BankIrqs++;
                if (!Cpu.HardwareInterrupt(vec)) return;
                pending &= ~src;
                irqs = vec; ispr |= 1 << i; Taken[vec]++;
                return;
            }
        }

        private void Fint()
        {
            for (int t = 1; t < 0x100; t <<= 1) if ((ispr & t) != 0) { ispr &= ~t; break; }
        }

        public void Generate(out int left, out int right)
        {
            double end = clocks + clocksPerSample;
            while (clocks < end)
            {
                double stop = Math.Min(end, NextEvent());
                while (clocks < stop)
                {
                    CheckInterrupt();
                    if (PcCount != null) { int pc = X86.Linear(Cpu.CS, Cpu.IP); PcCount.TryGetValue(pc, out int k); PcCount[pc] = k + 1; }
                    Cpu.Step();
                    Advance();
                }
                Events();
            }
            opmPhase += opmStep;
            while (opmPhase >= 1) { opmPhase -= 1; opl = ocl; opr = ocr; Opm.Generate(out ocl, out ocr); }
            double t = Math.Min(1, opmPhase / opmStep);
            double fl = opl + (ocl - opl) * t, fr = opr + (ocr - opr) * t;
            pcmPhase += pcmStep;
            while (pcmPhase >= 1) { pcmPhase -= 1; pcmAcc += Pcm.Generate(); pcmN++; }
            double ga = pcmN > 0 ? pcmAcc / pcmN / 4.0 : 0;
            pcmAcc = 0; pcmN = 0;
            left = (int)Math.Clamp(fl * opmGain + ga * pcmGain, -32768, 32767);
            right = (int)Math.Clamp(fr * opmGain + ga * pcmGain, -32768, 32767);
        }

        // ----- 메모리 -----

        private static void Count(Dictionary<int, int> d, int k) { d.TryGetValue(k, out int c); d[k] = c + 1; }

        private int ProgRead(int a)
        {
            a &= 0xFFFFF;
            if (a < 0x20000) return Rom[a];
            if (a >= 0xA0000 && a < 0xA4000) return Ram[a - 0xA0000];
            if (a >= 0xFFFF0) return Rom[0x1FFF0 + (a & 0xF)];
            if (a >= 0xA8000 && a < 0xA8040) return (a & 1) == 0 ? Pcm.Read((a - 0xA8000) >> 1) : 0;
            if (a == 0xA8042) return timerFlags;
            if (a == 0xA8040) return 0;
            if (a == 0xA8044) { LatchReads++; return latch; }
            Count(OtherReads, a);
            return 0xFF;
        }

        private bool Internal(int a) { return (a & 0xFFE00) == idb && ((prc & 0x40) != 0 || (a & 0x100) != 0) || a == 0xFFFFF; }

        public byte Read(int a)
        {
            a &= 0xFFFFF;
            if (Internal(a)) return (byte)DataRead(a & 0x1FF);
            return (byte)ProgRead(a);
        }

        public void Write(int a, byte v)
        {
            a &= 0xFFFFF;
            if (Internal(a)) { DataWrite(a & 0x1FF, v); return; }
            if (a >= 0xA0000 && a < 0xA4000) { Ram[a - 0xA0000] = v; return; }
            if (a >= 0xA8000 && a < 0xA8040) { if ((a & 1) == 0) Pcm.Write((a - 0xA8000) >> 1, v); return; }
            if (a == 0xA8040) { opmAddr = v; return; }
            if (a == 0xA8042) { OpmWrite(opmAddr, v); return; }
            if (a == 0xA8044) { latchFull = false; SetIntp(1, false); return; }   // 받음 → 다음 바이트는 Events에서
            if (a == 0xA8046) { Replies++; return; }
            if ((a & 1) != 0 && a >= 0xA8000 && a < 0xA8048) return;
            Count(OtherWrites, a);
        }

        public byte In(int port) { Count(OtherReads, 0x100000 | port); return 0xFF; }
        public void Out(int port, byte value) { Count(OtherWrites, 0x100000 | port); }

        private void OpmWrite(int reg, int v)
        {
            OpmWrites++;
            switch (reg)
            {
                case 0x10: timerA = (timerA & 3) | (v << 2); break;
                case 0x11: timerA = (timerA & 0x3FC) | (v & 3); break;
                case 0x12: timerB = v; break;
                case 0x14:
                    {
                        Advance();
                        int old = timerCtl;
                        timerCtl = v;
                        if ((v & 0x10) != 0) timerFlags &= ~1;
                        if ((v & 0x20) != 0) timerFlags &= ~2;
                        if ((v & 1) != 0 && (old & 1) == 0) nextTimerA = clocks + TimerAPeriod; else if ((v & 1) == 0) nextTimerA = double.MaxValue;
                        if ((v & 2) != 0 && (old & 2) == 0) nextTimerB = clocks + TimerBPeriod; else if ((v & 2) == 0) nextTimerB = double.MaxValue;
                        SetIntp(0, timerFlags != 0);
                        return;
                    }
            }
            Opm.Write(0, reg, v);
        }

        // ----- V35 내부 RAM · SFR (오프셋 0~1FFh) -----

        private int IrqControl(int src, int prio)
        {
            return ((pending & src) != 0 ? 0x80 : 0) | ((unmasked & src) != 0 ? 0 : 0x40) | ((macro & src) != 0 ? 0x20 : 0) | ((bank & src) != 0 ? 0x10 : 0) | prio;
        }

        private void SetIrqControl(int src, int d)
        {
            if ((d & 0x80) != 0) pending |= src; else pending &= ~src;
            if ((d & 0x40) != 0) unmasked &= ~src; else unmasked |= src;
            if ((d & 0x20) != 0) macro |= src; else macro &= ~src;
            if ((d & 0x10) != 0) bank |= src; else bank &= ~src;
        }

        private int DataRead(int o)
        {
            if (o < 0x100) return iram[o];
            Advance();
            switch (o)
            {
                case 0x140: return intm;
                case 0x14C: return IrqControl(INTP0, prioIntp);
                case 0x14D: return IrqControl(INTP1, 7);
                case 0x14E: return IrqControl(INTP2, 7);
                case 0x180: return tm0 & 0xFF;
                case 0x181: return tm0 >> 8;
                case 0x182: return md0 & 0xFF;
                case 0x183: return md0 >> 8;
                case 0x188: return tm1 & 0xFF;
                case 0x189: return tm1 >> 8;
                case 0x18A: return md1 & 0xFF;
                case 0x18B: return md1 >> 8;
                case 0x190: return tmc0;
                case 0x191: return tmc1;
                case 0x19C: return IrqControl(INTTU0, prioTu);
                case 0x19D: return IrqControl(INTTU1, 7);
                case 0x19E: return IrqControl(INTTU2, 7);
                case 0x1AC: return IrqControl(INTD0, prioD);
                case 0x1AD: return IrqControl(INTD1, 7);
                case 0x1EB: return prc;
                case 0x1EC: return IrqControl(INTTB, 7) & 0xC7;
                case 0x1EF: return irqs;
                case 0x1FC: return ispr;
                case 0x1FF: return idb >> 12;
            }
            return sfr[o & 0xFF];
        }

        private void DataWrite(int o, byte d)
        {
            if (o < 0x100) { iram[o] = d; InternalRamWrites++; return; }
            Advance();
            Count(SfrWrites, o);
            sfr[o & 0xFF] = d;
            switch (o)
            {
                case 0x140: intm = d & 0x55; return;
                case 0x14C: SetIrqControl(INTP0, d); prioIntp = d & 7; return;
                case 0x14D: SetIrqControl(INTP1, d); return;
                case 0x14E: SetIrqControl(INTP2, d); return;
                case 0x180: tm0 = (tm0 & 0xFF00) | d; return;
                case 0x181: tm0 = (tm0 & 0xFF) | d << 8; return;
                case 0x182: md0 = (md0 & 0xFF00) | d; return;
                case 0x183: md0 = (md0 & 0xFF) | d << 8; return;
                case 0x188: tm1 = (tm1 & 0xFF00) | d; if ((tmc1 & 0x80) != 0) nextTu2 = clocks + Tm1Period(tm1); return;
                case 0x189: tm1 = (tm1 & 0xFF) | d << 8; if ((tmc1 & 0x80) != 0) nextTu2 = clocks + Tm1Period(tm1); return;
                case 0x18A: md1 = (md1 & 0xFF00) | d; return;
                case 0x18B: md1 = (md1 & 0xFF) | d << 8; return;
                case 0x190: Tmc0(d); return;
                case 0x191: tmc1 = d & 0xC0; nextTu2 = (d & 0x80) != 0 ? clocks + Tm1Period(md1) : double.MaxValue; return;
                case 0x19C: SetIrqControl(INTTU0, d); prioTu = d & 7; return;
                case 0x19D: SetIrqControl(INTTU1, d); return;
                case 0x19E: SetIrqControl(INTTU2, d); return;
                case 0x1AC: SetIrqControl(INTD0, d); prioD = d & 7; return;
                case 0x1AD: SetIrqControl(INTD1, d); return;
                case 0x1EB:
                    {
                        int[] tbs = { 10, 13, 16, 20 }, cks = { 2, 4, 8, 8 };
                        prc = d; tb = tbs[(d >> 2) & 3]; pck = cks[d & 3];
                        nextTb = clocks + (double)pck * (1L << tb);
                        return;
                    }
                case 0x1EC: SetIrqControl(INTTB, d & 0xC0); return;
                case 0x1FF: idb = (d << 12) | 0xE00; return;   // 내부 RAM · SFR 창 옮김
            }
        }

        private void Tmc0(int d)
        {
            tmc0 = d;
            if ((d & 1) != 0)   // 한 번
            {
                nextTu0 = (d & 0x80) != 0 && tm0 != 0 ? clocks + (double)pck * tm0 * ((d & 0x40) != 0 ? 128 : 12) : double.MaxValue;
                nextTu1 = (d & 0x20) != 0 && md0 != 0 ? clocks + (double)pck * md0 * ((d & 0x10) != 0 ? 128 : 12) : double.MaxValue;
                periodTu0 = 0;
            }
            else if ((d & 0x80) != 0)   // 간격
            {
                periodTu0 = (double)pck * (md0 + 1) * ((d & 0x40) != 0 ? 128 : 6);
                nextTu0 = clocks + periodTu0; nextTu1 = double.MaxValue; tm0 = md0;
            }
            else { nextTu0 = nextTu1 = double.MaxValue; }
        }

        public string Info()
        {
            return "pck " + pck + " prc " + prc.ToString("X2") + " tmc0 " + tmc0.ToString("X2") + " md0 " + md0 + " tmc1 " + tmc1.ToString("X2") + " md1 " + md1
                + " unmasked " + unmasked.ToString("X") + " pending " + pending.ToString("X") + " ispr " + ispr.ToString("X2") + " prio p/tu " + prioIntp + "/" + prioTu
                + " ym TA " + timerA + " TB " + timerB + " ctl " + timerCtl.ToString("X2");
        }
    }
}
