using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AdlibComposer.Audio.Chips;
using AdlibComposer.Audio.Cpu;
using AdlibComposer.Formats;

namespace AdlibComposer.Audio;

/// <summary>
/// hoot 세가 MultiPCM 보드 둘 — 스스로 도는 칩으로 재생.
/// <para><b>Model 1 사운드 보드</b> (driver sega, type model2: Virtua Fighter · Wing War · Daytona USA · Virtua Cop — MAME shared/segam1audio.cpp):
/// 68000 10MHz, ROM 000000h~03FFFFh (낱말 바이트 바꿈) + 080000h~09FFFFh (= ROM 020000h~ 거울), i8251 UART C20000h (홀수 바이트: +1 데이터 · +3 상태 / 제어, 받으면 IRQ2),
/// MultiPCM #1 C40000h (+ 뱅크 C50000h) · #2 C60000h (+ 뱅크 C70000h) (표본 공간 000000h~0FFFFFh 그대로, 100000h~1FFFFFh = 뱅크 × 1MB), YM3438 D00000h (8MHz, IRQ 선 없음 — 타이머를 폴링),
/// RAM F00000h~F0FFFFh. 곡 요청 = 메인 CPU → UART 31250bps: [pre_cmd][코드 위 바이트][코드 아래 바이트] (세가 Model 2 · 3 SCSP 드라이버와 같은 Ax 명령).</para>
/// <para><b>System Multi 32</b> (type system_multi: OutRunners · Stadium Cross · Title Fight · Hard Dunk — MAME segas32.cpp multi32_sound_map):
/// Z80 8.05MHz, ROM 0000h~9FFFh, A000h~BFFFh 뱅크 (포트 A0h, 8KB), MultiPCM C000h~ (10MHz, 뱅크 포트 B0h: 아래 3비트 = 100000h~17FFFFh, 위 3비트 = 180000h~1FFFFFh, 512KB 단위 — scross는 둘 다 아래 3비트),
/// YM3438 포트 80h~83h (IRQ = RST 38h, 타이머가 박자), 공유 RAM E000h~FFFFh. 드라이버는 MIDI 음원 (포트 F0h · F1h = 8251식 UART, MAME에는 없음)에 시퀀서 둘을 붙인 것 —
/// 본 고리가 E700h (시퀀서 A, 트랙 E900h~) · E800h (B)를 보고 0이 아니면 곡 표에서 곡을 시작한다. hoot 곡 코드 → E700h.</para>
/// </summary>
public static class HootSegaMultiPcm
{
    public const double M1CpuClock = 10000000, M1OpnClock = 8000000, PcmClock = 10000000;
    public const double S32Clock = 8053975;
    public const double DefaultSeconds = 180, DefaultFade = 4, BootSeconds = 2, MaxBootSeconds = 8;
    public const int OutputRate = 44100;

    public static bool Handles(string driver, string type)
    {
        if (!string.Equals((driver ?? "").Trim(), "sega", StringComparison.OrdinalIgnoreCase)) return false;
        string t = (type ?? "").Trim().ToLowerInvariant();
        return t == "model2" || t == "system_multi";
    }

    private static bool IsMulti32(string type) { return string.Equals((type ?? "").Trim(), "system_multi", StringComparison.OrdinalIgnoreCase); }

    /// <summary>"항목.hoot::n" → 곡 (길이만 든 VGM + 스스로 도는 보드).</summary>
    public static VgmSong Load(string path)
    {
        string file = ChipSongs.FilePart(path);
        NezM3u.SplitTrack(path, out int n);
        var e = HootArchive.Load(file);
        if (e.Titles.Count == 0) throw new InvalidDataException("hoot 항목에 곡 목록(titlelist)이 없습니다.");
        n = Math.Max(0, Math.Min(n, e.Titles.Count - 1));
        var (code, title) = e.Titles[n];
        string dir = Path.GetDirectoryName(Path.GetFullPath(file));
        bool multi = IsMulti32(e.Type);
        string sys = multi ? "Sega System Multi 32" : "Sega Model 1 sound board";
        var w = new VgmWriter { Title = title, Game = e.Name, System = sys + " (hoot)" };
        w.Wait((long)Math.Round((DefaultSeconds + DefaultFade) * VgmSong.Rate));
        var v = VgmFormat.Read(w.ToArray());
        v.FilePath = path;
        v.FadeSeconds = DefaultFade;
        v.SelfRunningName = sys + (multi ? " (YM3438 + MultiPCM)" : " (YM3438 + MultiPCM × 2)");
        Func<string, byte[]> read = name => { string f = HootArchive.FindFile(dir, name); return f != null ? File.ReadAllBytes(f) : null; };
        var pre = System.Threading.Tasks.Task.Run(() => StartMachine(e, read, code));
        int taken = 0;
        v.SelfRunning = () => new Chip(() => System.Threading.Interlocked.Exchange(ref taken, 1) == 0 ? pre.GetAwaiter().GetResult() : StartMachine(e, read, code), multi);
        v.SourceFormat = "hoot sega " + e.Type + " (" + (multi ? "Z80" : "68000") + " + YM3438 + MultiPCM" + (multi ? "" : " × 2") + ", 곡 코드 0x" + code.ToString("X2") + ", 길이 " + DefaultSeconds + "초 고정)";
        return v;
    }

    private static Board StartMachine(HootArchive.Entry e, Func<string, byte[]> read, int code) { var m = Boot(e, read); m.Request(code); return m; }

    /// <summary>스스로 도는 칩: 보드를 출력 표본마다 돌린다. 채널 = YM3438 6 + MultiPCM 28 (Model 1은 × 2).</summary>
    public sealed class Chip : ISoundChip, ISelfRunningChip
    {
        private readonly Func<Board> boot;
        private readonly bool multi;
        private Board m;
        private bool failed;
        public Chip(Func<Board> boot, bool multi) { this.boot = boot; this.multi = multi; }
        public Board Board { get { return m; } }
        private bool Ensure()
        {
            if (m != null) return true;
            if (failed) return false;
            try { m = boot(); return true; } catch (Exception) { failed = true; return false; }
        }
        public string Name { get { return multi ? "Sega System Multi 32 (Z80 + YM3438 + MultiPCM)" : "Sega Model 1 sound (68000 + YM3438 + MultiPCM × 2)"; } }
        public int NativeRate { get { return OutputRate; } }
        public int ChannelCount { get { return 6 + (multi ? 28 : 56); } }
        public string ChannelLabel(int ch) { return ch < 6 ? "FM" + (ch + 1) : multi ? "PCM" + (ch - 5) : (ch < 34 ? "A" : "B") + ((ch - 6) % 28 + 1); }
        public void Reset() { }
        public void Write(int port, int reg, int value) { }
        public void Generate(out int left, out int right)
        {
            if (!Ensure()) { left = right = 0; return; }
            m.Generate(out left, out right);
        }
        public void Skip(double seconds) { if (!Ensure()) return; long n = (long)(seconds * OutputRate); for (long i = 0; i < n; i++) m.Generate(out _, out _); }
        public int VoicesUsed { get { return 0; } }
        private MultiPcm PcmOf(int ch, out int slot) { slot = (ch - 6) % 28; return m == null || ch < 6 ? null : ch < 34 ? m.Pcm1 : m.Pcm2; }
        public void SetMute(int ch, bool mute)
        {
            if (!Ensure() || ch < 0 || ch >= ChannelCount) return;
            if (ch < 6) { m.Opn.SetMute(ch, mute); return; }
            var p = PcmOf(ch, out int s); if (p != null) p.Muted[s] = mute;
        }
        public void SetPitch(int ch, double ratio) { }
        public double ChannelFrequency(int ch) { if (m == null) return 0; if (ch < 6) return m.Opn.ChannelFrequency(ch); var p = PcmOf(ch, out int s); return p != null ? p.SlotFrequency(s) : 0; }
        public float ChannelLevel(int ch) { if (m == null) return 0; if (ch < 6) return m.Opn.ChannelLevel(ch); var p = PcmOf(ch, out int s); return p != null ? p.SlotLevel(s) : 0; }
        public bool ChannelActive(int ch) { if (m == null) return false; if (ch < 6) return m.Opn.ChannelActive(ch); var p = PcmOf(ch, out int s); return p != null && p.SlotActive(s); }
    }

    /// <summary>낱말마다 바이트 바꿈 (MAME LOAD16_WORD_SWAP).</summary>
    private static void CopySwapped(byte[] src, byte[] dst, long off)
    {
        for (long i = 0; i + 1 < src.Length && off + i + 1 < dst.Length; i += 2) { dst[off + i] = src[i + 1]; dst[off + i + 1] = src[i]; }
    }

    private static byte[] Region(List<(long off, byte[] d)> roms, long min)
    {
        long size = roms.Count == 0 ? 0 : roms.Max(p => p.off + p.d.Length);
        long pow = min; while (pow < size) pow <<= 1;
        var r = new byte[pow];
        foreach (var (off, d) in roms) Array.Copy(d, 0, r, off, Math.Min(d.Length, r.Length - off));
        // 작은 ROM 하나 (titlef 2MB)는 영역 끝까지 거울
        if (roms.Count == 1 && roms[0].off == 0) for (long at = roms[0].d.Length; at + roms[0].d.Length <= r.Length; at += roms[0].d.Length) Array.Copy(roms[0].d, 0, r, at, roms[0].d.Length);
        return r;
    }

    public static Board Boot(HootArchive.Entry e, Func<string, byte[]> file)
    {
        bool multi = IsMulti32(e.Type);
        var pcm0 = new List<(long, byte[])>();
        var pcm1 = new List<(long, byte[])>();
        var codes = new List<(long, byte[])>();
        var missing = new List<string>();
        var unsupported = new HashSet<string>();
        foreach (var (type, off, text) in e.Roms)
        {
            var d = file(text);
            if (d == null) { missing.Add(text); continue; }
            switch (type)
            {
                case "code": codes.Add((off, d)); break;
                case "pcm": case "pcm0": pcm0.Add((off, d)); break;
                case "pcm1": pcm1.Add((off, d)); break;
                default: unsupported.Add(type); break;
            }
        }
        Board m;
        if (multi)
        {
            var code = new byte[0x80000];
            foreach (var (off, d) in codes) Array.Copy(d, 0, code, off, Math.Min(d.Length, code.Length - off));
            // 코드 롬이 512KB보다 작으면 거울 (titlef 128KB)
            int len = codes.Count == 1 ? codes[0].Item2.Length : code.Length;
            for (int at = len; at + len <= code.Length; at += len) Array.Copy(code, 0, code, at, len);
            m = new Multi32Board(code, Region(pcm0, 0x200000), e.Archive == "scross");
        }
        else
        {
            var rom = new byte[0x40000];
            foreach (var (off, d) in codes) CopySwapped(d, rom, off);
            m = new Model1Board(rom, Region(pcm0, 0x400000), Region(pcm1, 0x400000), e.Option("pre_cmd", 0xA0));
        }
        m.Missing.AddRange(missing);
        foreach (var u in unsupported) m.Unsupported.Add(u);
        double t = 0;
        while (t < MaxBootSeconds && !m.Ready) { m.RunSeconds(0.05); t += 0.05; }
        if (t < BootSeconds) { m.RunSeconds(BootSeconds - t); t = BootSeconds; }
        m.BootTime = t;
        return m;
    }

    /// <summary>칩 하나의 표본율 → 44.1kHz (앞 · 뒤 표본 선형 보간).</summary>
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

    /// <summary>두 보드의 같은 부분: YM3438 (타이머는 여기서) + MultiPCM 1~2 + 섞기.</summary>
    public abstract class Board
    {
        public readonly OpnChip Opn;
        public readonly MultiPcm Pcm1, Pcm2;
        public double BootTime;
        public readonly List<string> Missing = new List<string>();
        public readonly HashSet<string> Unsupported = new HashSet<string>();
        public readonly Dictionary<int, int> OtherReads = new Dictionary<int, int>(), OtherWrites = new Dictionary<int, int>();
        public Dictionary<int, int> PcCount;
        public long TimerIrqs, Commands;

        protected readonly double cpuClock, opnClock;
        private readonly double fmGain, pcmGain;
        /// <summary>모노로 섞기 (System Multi 32: 캐비닛 둘이 각자 모노 스피커 — 게임이 팬으로 한쪽 화면에 보냄).</summary>
        protected bool Mono;
        private readonly Resampler rsOpn, rsPcm1, rsPcm2;
        private readonly int[] opnAddr = new int[2];
        private int timerA, timerB, timerCtl;
        protected int timerFlags;
        private long nextTimerA = long.MaxValue, nextTimerB = long.MaxValue;
        private double cycleFrac;

        protected Board(double cpuClock, double opnClock, bool two, double fmGain, double pcmGain)
        {
            this.cpuClock = cpuClock; this.opnClock = opnClock; this.fmGain = fmGain; this.pcmGain = pcmGain;
            Opn = new OpnChip(OpnChip.Variant.Ym2612, opnClock);
            Pcm1 = new MultiPcm(PcmClock);
            if (two) Pcm2 = new MultiPcm(PcmClock);
            rsOpn = new Resampler(Opn.NativeRate);
            rsPcm1 = new Resampler(Pcm1.SampleRate);
            if (two) rsPcm2 = new Resampler(Pcm2.SampleRate);
        }

        /// <summary>사운드 프로그램이 명령을 받을 준비가 됐는지.</summary>
        public abstract bool Ready { get; }
        public abstract void Request(int code);
        protected abstract long Cycles { get; }
        protected abstract void RunCpu(long cycles);

        // ---- YM3438
        private long TimerAPeriod { get { return Math.Max(1, (long)(144.0 * (1024 - timerA) / opnClock * cpuClock)); } }
        private long TimerBPeriod { get { return Math.Max(1, (long)(144.0 * 16 * (256 - timerB) / opnClock * cpuClock)); } }
        protected long NextTimer { get { return Math.Min(nextTimerA, nextTimerB); } }

        protected void TickTimers(long now)
        {
            if (now >= nextTimerA) { nextTimerA += TimerAPeriod; if ((timerCtl & 4) != 0) { timerFlags |= 1; TimerIrqs++; } }
            if (now >= nextTimerB) { nextTimerB += TimerBPeriod; if ((timerCtl & 8) != 0) { timerFlags |= 2; TimerIrqs++; } }
        }

        protected int OpnStatus { get { return timerFlags; } }

        /// <summary>YM3438 오프셋 0~3 (0 · 2 = 주소, 1 · 3 = 데이터).</summary>
        protected void OpnPort(int offset, int v)
        {
            int p = (offset >> 1) & 1;
            if ((offset & 1) == 0) { opnAddr[p] = v; return; }
            int reg = opnAddr[p];
            if (p == 0)
            {
                switch (reg)
                {
                    case 0x24: timerA = (timerA & 3) | (v << 2); return;
                    case 0x25: timerA = (timerA & 0x3FC) | (v & 3); return;
                    case 0x26: timerB = v; return;
                    case 0x27:
                        int old = timerCtl;
                        timerCtl = v;
                        if ((v & 0x10) != 0) timerFlags &= ~1;
                        if ((v & 0x20) != 0) timerFlags &= ~2;
                        if ((v & 1) != 0 && (old & 1) == 0) nextTimerA = Cycles + TimerAPeriod; else if ((v & 1) == 0) nextTimerA = long.MaxValue;
                        if ((v & 2) != 0 && (old & 2) == 0) nextTimerB = Cycles + TimerBPeriod; else if ((v & 2) == 0) nextTimerB = long.MaxValue;
                        Opn.Write(0, 0x27, v & 0xC0);
                        return;
                }
            }
            Opn.Write(p, reg, v);
        }

        protected static void Count(Dictionary<int, int> d, int k) { d.TryGetValue(k, out int c); d[k] = c + 1; }

        public void RunSeconds(double s) { long n = (long)(s * OutputRate); for (long i = 0; i < n; i++) Generate(out _, out _); }

        /// <summary>출력 표본 하나 (44.1kHz): CPU를 돌리고, 칩 셋을 각자 표본율로 돌려 보간해 섞는다 (MAME 경로 크기 비율).</summary>
        public void Generate(out int left, out int right)
        {
            cycleFrac += cpuClock / OutputRate;
            long c = (long)cycleFrac;
            cycleFrac -= c;
            RunCpu(c);
            rsOpn.Next(() => { Opn.Generate(out int l, out int r); return (l, r); }, out double fl, out double fr);
            rsPcm1.Next(() => { Pcm1.Step(out int l, out int r); return (l, r); }, out double pl, out double pr);
            if (Pcm2 != null) { rsPcm2.Next(() => { Pcm2.Step(out int l, out int r); return (l, r); }, out double ql, out double qr); pl += ql; pr += qr; }
            double l = fl * fmGain + pl * pcmGain, r = fr * fmGain + pr * pcmGain;
            if (Mono) l = r = l + r;
            left = (int)Math.Clamp(l, -32768, 32767);
            right = (int)Math.Clamp(r, -32768, 32767);
        }
    }

    // ------------------------------------------------------------ Model 1 사운드 보드 (68000)

    public sealed class Model1Board : Board, IM68kBus
    {
        public readonly byte[] Rom;
        public readonly byte[] Ram = new byte[0x10000];
        public readonly byte[] PcmRom1, PcmRom2;
        public readonly M68000 Cpu;
        private readonly int preCmd;
        private int bank1, bank2;

        // i8251
        private readonly Queue<int> rx = new Queue<int>();
        private int rxData, uartCommand;
        private bool rxReady, expectMode = true;
        private long nextRx;
        private const long RxByteCycles = (long)(M1CpuClock * 10 / 31250);
        public readonly Dictionary<int, int> UartReadPcs = new Dictionary<int, int>();
        public readonly List<int> TxBytes = new List<int>();

        public Model1Board(byte[] rom, byte[] pcm1, byte[] pcm2, int preCmd) : base(M1CpuClock, M1OpnClock, true, 0.30, 0.5)
        {
            Rom = rom; PcmRom1 = pcm1; PcmRom2 = pcm2; this.preCmd = preCmd;
            Pcm1.ReadByte = a => PcmByte(PcmRom1, bank1, a);
            Pcm2.ReadByte = a => PcmByte(PcmRom2, bank2, a);
            Cpu = new M68000(this);
            Cpu.Reset();
        }

        private static int PcmByte(byte[] r, int bank, int a)
        {
            if (a < 0x100000) return r[a % r.Length];
            if (a < 0x200000) return r[(bank * 0x100000 + (a - 0x100000)) % r.Length];
            return 0;
        }

        /// <summary>UART 받기를 켰는지 (명령 bit2 RxE).</summary>
        public override bool Ready { get { return (uartCommand & 4) != 0; } }

        public void SendBytes(params int[] bytes) { foreach (int b in bytes) rx.Enqueue(b & 0xFF); }

        /// <summary>hoot 곡 코드: [pre_cmd][위 바이트][아래 바이트].</summary>
        public override void Request(int code) { Commands++; SendBytes(preCmd, (code >> 8) & 0x7F, code & 0x7F); }

        protected override long Cycles { get { return Cpu.Cycles; } }

        public byte Read8(uint addr)
        {
            int a = (int)(addr & 0xFFFFFF);
            if (a < 0x40000) return Rom[a];
            if (a >= 0x80000 && a < 0xA0000) return Rom[0x20000 + (a - 0x80000)];
            if (a >= 0xF00000 && a < 0xF10000) return Ram[a - 0xF00000];
            if ((a & 0xFFFFF8) == 0xC20000)
            {
                if ((a & 1) == 0) return 0;
                Count(UartReadPcs, (int)Cpu.PC);
                if ((a & 2) != 0) return (byte)(0x80 | 0x04 | 0x01 | (rxReady ? 0x02 : 0));
                rxReady = false;
                return (byte)rxData;
            }
            if ((a & 0xFFFFF8) == 0xD00000) return (a & 1) != 0 ? (byte)OpnStatus : (byte)0;
            if ((a & 0xFFFFF0) == 0xC40000 || (a & 0xFFFFF0) == 0xC60000) return 0;
            Count(OtherReads, a);   // MAME에 없는 자리 (드라이버는 키 온마다 C00001h를 읽음) — MAME처럼 0
            return 0;
        }

        public ushort Read16(uint addr) { int a = (int)(addr & 0xFFFFFE); return (ushort)((Read8((uint)a) << 8) | Read8((uint)a + 1)); }

        public void Write8(uint addr, byte value)
        {
            int a = (int)(addr & 0xFFFFFF);
            if (a >= 0xF00000 && a < 0xF10000) { Ram[a - 0xF00000] = value; return; }
            if ((a & 0xFFFFF8) == 0xC40000) { if ((a & 1) != 0) Pcm1.Write((a - 0xC40000) >> 1, value); return; }
            if ((a & 0xFFFFF8) == 0xC60000) { if ((a & 1) != 0) Pcm2.Write((a - 0xC60000) >> 1, value); return; }
            if ((a & 0xFFFFF8) == 0xD00000) { if ((a & 1) != 0) OpnPort((a - 0xD00000) >> 1, value); return; }
            if (a == 0xC50000 || a == 0xC50001) { if ((a & 1) != 0) bank1 = value & 3; return; }
            if (a == 0xC70000 || a == 0xC70001) { if ((a & 1) != 0) bank2 = value & 3; return; }
            if ((a & 0xFFFFF8) == 0xC20000)
            {
                if ((a & 1) == 0) return;
                if ((a & 2) == 0) { if (TxBytes.Count < 4096) TxBytes.Add(value); return; }
                if (expectMode) { expectMode = false; return; }
                uartCommand = value;
                if ((value & 0x40) != 0) { expectMode = true; uartCommand = 0; }
                return;
            }
            if (a == 0xC40012 || a == 0xC40013 || a < 0xA0000) return;
            Count(OtherWrites, a);
        }

        public void Write16(uint addr, ushort value) { Write8(addr, (byte)(value >> 8)); Write8(addr + 1, (byte)value); }

        public int Acknowledge(int level) { return -1; }

        protected override void RunCpu(long cycles)
        {
            long end = Cpu.Cycles + cycles;
            while (Cpu.Cycles < end)
            {
                long now = Cpu.Cycles;
                TickTimers(now);
                if (!rxReady && rx.Count > 0 && now >= nextRx && (uartCommand & 4) != 0) { rxData = rx.Dequeue(); rxReady = true; nextRx = now + RxByteCycles; }
                Cpu.IrqLevel = rxReady && (uartCommand & 4) != 0 ? 2 : 0;
                if (PcCount != null) { int k = (int)(Cpu.PC & 0xFFFFFF); PcCount.TryGetValue(k, out int pc); PcCount[k] = pc + 1; }
                Cpu.Step();
            }
        }
    }

    // ------------------------------------------------------------ System Multi 32 (Z80)

    public sealed class Multi32Board : Board, IZ80Bus
    {
        public readonly byte[] Code, PcmRom;
        public readonly byte[] Ram = new byte[0x2000];
        public readonly Z80 Cpu;
        private readonly bool scross;
        private int romBank, pcmLo, pcmHi;

        public Multi32Board(byte[] code, byte[] pcm, bool scross) : base(S32Clock, S32Clock, false, 0.15, 0.35)
        {
            Code = code; PcmRom = pcm; this.scross = scross;
            Mono = true;
            Pcm1.ReadByte = PcmByte;
            Cpu = new Z80(this);
            Cpu.PC = 0; Cpu.SP = 0xFFFF; Cpu.Im = 1;
        }

        private int PcmByte(int a)
        {
            if (a < 0x100000) return PcmRom[a % PcmRom.Length];
            if (a < 0x180000) return PcmRom[(pcmLo * 0x80000 + (a - 0x100000)) % PcmRom.Length];
            if (a < 0x200000) return PcmRom[(pcmHi * 0x80000 + (a - 0x180000)) % PcmRom.Length];
            return 0;
        }

        /// <summary>초기화가 끝났는지 (시퀀서 상태 E740h를 1로 둠 — orunners · scross · titlef · harddunk 모두).</summary>
        public override bool Ready { get { return Ram[0x740] != 0; } }

        /// <summary>hoot 곡 코드 → 시퀀서 A 요청 칸 E700h.</summary>
        public override void Request(int code) { Commands++; Ram[0x700] = (byte)code; }

        protected override long Cycles { get { return Cpu.Cycles; } }

        public byte Read(int a)
        {
            a &= 0xFFFF;
            if (a < 0xA000) return Code[a];
            if (a < 0xC000) return Code[(romBank * 0x2000 + (a - 0xA000)) % Code.Length];
            if (a >= 0xE000) return Ram[a - 0xE000];
            return 0;
        }

        public void Write(int a, byte v)
        {
            a &= 0xFFFF;
            if (a >= 0xE000) { Ram[a - 0xE000] = v; return; }
            if (a >= 0xC000) { Pcm1.Write(a - 0xC000, v); return; }
            Count(OtherWrites, a);
        }

        public byte In(int port)
        {
            port &= 0xFF;
            if ((port & 0xF0) == 0x80) return (byte)OpnStatus;
            Count(OtherReads, port);
            return 0xFF;
        }

        public void Out(int port, byte v)
        {
            port &= 0xFF;
            if ((port & 0xF0) == 0x80) { OpnPort(port & 3, v); return; }
            if ((port & 0xF0) == 0xA0) { romBank = v & 0x3F; return; }
            if ((port & 0xF0) == 0xB0) { if (scross) pcmLo = pcmHi = v & 7; else { pcmHi = (v >> 3) & 7; pcmLo = v & 7; } return; }
            if ((port & 0xF0) == 0xC0 || (port & 0xF8) == 0xD0 || port == 0xF1) return;
            Count(OtherWrites, 0x10000 | port);
        }

        private void Push(int v)
        {
            Cpu.SP = (Cpu.SP - 2) & 0xFFFF;
            Write(Cpu.SP, (byte)v); Write((Cpu.SP + 1) & 0xFFFF, (byte)(v >> 8));
        }

        protected override void RunCpu(long cycles)
        {
            long end = Cpu.Cycles + cycles;
            while (Cpu.Cycles < end)
            {
                TickTimers(Cpu.Cycles);
                if (timerFlags != 0 && Cpu.Iff1)
                {
                    Cpu.Halted = false;
                    Cpu.Iff1 = Cpu.Iff2 = false;
                    Push(Cpu.PC);
                    Cpu.PC = 0x38;
                    Cpu.Cycles += 13;
                }
                if (Cpu.Halted) { Cpu.Cycles = Math.Max(Cpu.Cycles + 1, Math.Min(end, NextTimer)); continue; }
                if (PcCount != null) { int k = Cpu.PC & 0xFFFF; PcCount.TryGetValue(k, out int pc); PcCount[k] = pc + 1; }
                Cpu.Step();
            }
        }
    }
}
