using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AdlibComposer.Audio.Chips;
using AdlibComposer.Audio.Cpu;
using AdlibComposer.Formats;

namespace AdlibComposer.Audio;

/// <summary>
/// hoot YMZ280B 보드 — 스스로 도는 칩으로 재생.
/// <para><b>케이브 (driver cave: ddonpach · uopoko · guwange · gaia · korokoro · crusherm)</b>: 사운드 CPU가 없다 — 메인 68000 (16MHz) 게임 프로그램을 그대로 돌린다 (MAME atlus/cave.cpp).
/// hoot처럼 게임 ROM의 본 고리 자리에 우편함 고리를 덧씌운다 (패치 바이트는 hoot.exe의 게임별 표 그대로): 7F0000h (깃발, 읽으면 0) · 7F0004h (곡 코드)를 보다가
/// 깃발이 서면 게임의 소리 함수를 부른다. 지도는 RAM · YMZ280B (16.9344MHz, gaia 16MHz) · IRQ 원인 레지스터 (+4를 읽으면 수직 귀선 IRQ 지움)만 — 나머지는 읽기 0 · 쓰기 무시.
/// 수직 귀선 IRQ = 15625 / 271.5 Hz (레벨 1, korokoro · crusherm 레벨 2), YMZ280B IRQ도 같은 줄.</para>
/// <para><b>에이팅 Battle Bakraid (driver eighting, type bbakraid)</b>: Z80 5.333MHz (MAME toaplan/raizing_batrider.cpp), ROM 0000h~BFFFh, RAM C000h~FFFFh,
/// 포트 48h · 4Ah = 메인 CPU 래치 둘 (쓰면 NMI, 포트 46h가 지움), 80h · 81h = YMZ280B, IRQ 444Hz (RST 38h). 곡 요청 = 래치 (명령, 곡 코드) + NMI.</para>
/// </summary>
public static class HootCave
{
    public const double CaveCpuClock = 16000000, YmzClock = 16934400, GaiaYmzClock = 16000000;
    public const double BakraidCpuClock = 32000000.0 / 6;
    public const double DefaultSeconds = 180, DefaultFade = 4, BootSeconds = 1, MaxBootSeconds = 8;
    public const int OutputRate = 44100;

    /// <summary>게임별 차림: hoot 패치 (ROM 주소 → 바이트) · RAM · YMZ · IRQ 원인 자리 · IRQ 레벨.</summary>
    public sealed class Game
    {
        public string Type = "";
        public (int At, string Hex)[] Patches = Array.Empty<(int, string)>();
        public int Ram = 0x100000, Ymz = 0x300000, IrqCause = 0x800000, IrqLevel = 1;
        public double YmzClock = HootCave.YmzClock;
        /// <summary>우편함 고리 (패치 첫 조각)의 시작 · 끝 — PC가 여기 들어오면 준비 끝.</summary>
        public int LoopStart => Patches[0].At;
        public int LoopEnd => Patches[0].At + Patches[0].Hex.Replace(" ", "").Length / 2;
        /// <summary>고리의 tst.w (a6) (4A56h) 자리 — 요청은 여기서만 넣는다.</summary>
        public int LoopTst
        {
            get
            {
                string h = Patches[0].Hex.Replace(" ", "");
                for (int i = 0; i + 4 <= h.Length; i += 4) if (h.Substring(i, 4) == "4a56") return Patches[0].At + i / 2;
                return -1;
            }
        }
    }

    // hoot.exe 케이브 클래스 (게임 번호 = 형식 비교 순서)의 패치 표에서 그대로 옮김 — 7F0000h 우편함 고리 + 게임별 소리 함수 호출
    public static readonly Dictionary<string, Game> Games = new Dictionary<string, Game>(StringComparer.OrdinalIgnoreCase)
    {
        ["ddonpach"] = new Game
        {
            Type = "ddonpach",
            Patches = new[] { (0x5300, "4df9007f000046fc20004a56660a4a6e0002663242566 0f2700 0302e00043f0050f9001013e64eb90006d4004239001014eb301f6bd406000037d040d0404eb90006d49c60c47000302e00063f004eb90006d4004239001014eb301f0c40003364a84eb90006d19460a0") },
        },
        ["guwange"] = new Game
        {
            Type = "guwange", Ram = 0x200000, Ymz = 0x800000, IrqCause = 0x300000,
            Patches = new[] { (0x6cd4, "4df9007f000046fc20004a56660442566 0f87000302e00043f00723d74024eb900092294301f6be208c0001f42414eb90009213660d4") },
        },
        ["uopoko"] = new Game
        {
            Type = "uopoko", IrqCause = 0x600000,
            Patches = new[] { (0x5c2, "4df9007f000046fc20004a566604425660f87000302e00043f004eb900007b56301f6be608c0000c42410680800005004eb9000079f060d2") },
        },
        ["gaia"] = new Game
        {
            Type = "gaia", YmzClock = GaiaYmzClock,
            Patches = new[] { (0x3bc, "4eb90000292c4df9007f000046fc20004a566604425660f87000302e00043f004eb9000029ce301f6bea08c0001f42414eb900002a1a60dc"), (0x29ca, "4e75") },
        },
        ["korokoro"] = new Game
        {
            Type = "korokoro", Ram = 0x300000, Ymz = 0x240000, IrqCause = 0x1c0000, IrqLevel = 2,
            Patches = new[] { (0xb58, "4df9007f000046fc20004a566604425660f87000302e00043f00702e4eb900004d4a301f6be408c0001f42414eb900004d4a60d6") },
        },
        ["crusherm"] = new Game
        {
            Type = "crusherm", Ram = 0x340000, Ymz = 0x240000, IrqCause = 0x300000, IrqLevel = 2,
            Patches = new[] { (0xd3e, "4df9007f000046fc20004a566604425660f87000302e00043f0070004eb900004b1c301f6be408c0001f42414eb900004b1c60d6") },
        },
    };

    public static bool Handles(string driver, string type)
    {
        string d = (driver ?? "").Trim().ToLowerInvariant(), t = (type ?? "").Trim().ToLowerInvariant();
        return d == "cave" && Games.ContainsKey(t) || d == "eighting" && t == "bbakraid";
    }

    private static bool IsBakraid(string type) { return string.Equals((type ?? "").Trim(), "bbakraid", StringComparison.OrdinalIgnoreCase); }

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
        bool bak = IsBakraid(e.Type);
        string sys = bak ? "Eighting Battle Bakraid sound" : "Cave 68000";
        var w = new VgmWriter { Title = title, Game = e.Name, System = sys + " (hoot)" };
        w.Wait((long)Math.Round((DefaultSeconds + DefaultFade) * VgmSong.Rate));
        var v = VgmFormat.Read(w.ToArray());
        v.FilePath = path;
        v.FadeSeconds = DefaultFade;
        v.SelfRunningName = sys + " (YMZ280B)";
        Func<string, byte[]> read = name => { string f = HootArchive.FindFile(dir, name); return f != null ? File.ReadAllBytes(f) : null; };
        var pre = System.Threading.Tasks.Task.Run(() => StartMachine(e, read, code));
        int taken = 0;
        v.SelfRunning = () => new Chip(() => System.Threading.Interlocked.Exchange(ref taken, 1) == 0 ? pre.GetAwaiter().GetResult() : StartMachine(e, read, code));
        v.SourceFormat = "hoot " + e.Driver + " " + e.Type + " (" + (bak ? "Z80" : "68000 게임 프로그램 + hoot 패치") + " + YMZ280B, 곡 코드 0x" + code.ToString("X2") + ", 길이 " + DefaultSeconds + "초 고정)";
        return v;
    }

    private static Board StartMachine(HootArchive.Entry e, Func<string, byte[]> read, int code) { var m = Boot(e, read); m.Request(code); return m; }

    /// <summary>스스로 도는 칩: 보드를 출력 표본마다 돌린다. 채널 = YMZ280B 8음.</summary>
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
        public string Name { get { return "YMZ280B board (hoot)"; } }
        public int NativeRate { get { return OutputRate; } }
        public int ChannelCount { get { return 8; } }
        public string ChannelLabel(int ch) { return "PCM" + (ch + 1); }
        public void Reset() { }
        public void Write(int port, int reg, int value) { }
        public void Generate(out int left, out int right)
        {
            if (!Ensure()) { left = right = 0; return; }
            m.Generate(out left, out right);
        }
        public void Skip(double seconds) { if (!Ensure()) return; long k = (long)(seconds * OutputRate); for (long i = 0; i < k; i++) m.Generate(out _, out _); }
        public int VoicesUsed { get { return 0; } }
        public void SetMute(int ch, bool mute) { if (Ensure() && ch >= 0 && ch < 8) m.Ymz.Muted[ch] = mute; }
        public void SetPitch(int ch, double ratio) { }
        public double ChannelFrequency(int ch) { return m != null ? m.Ymz.SlotFrequency(ch) : 0; }
        public float ChannelLevel(int ch) { return m != null ? m.Ymz.SlotLevel(ch) / 255f : 0; }
        public bool ChannelActive(int ch) { return m != null && m.Ymz.SlotActive(ch); }
    }

    private static byte[] HexBytes(string hex)
    {
        hex = hex.Replace(" ", "");
        var b = new byte[hex.Length / 2];
        for (int i = 0; i < b.Length; i++) b[i] = Convert.ToByte(hex.Substring(i * 2, 2), 16);
        return b;
    }

    private static byte[] Region(List<(long off, byte[] d)> roms, long min)
    {
        long size = roms.Count == 0 ? 0 : roms.Max(p => p.off + p.d.Length);
        long pow = min; while (pow < size) pow <<= 1;
        var r = new byte[pow];
        foreach (var (off, d) in roms) Array.Copy(d, 0, r, off, Math.Min(d.Length, r.Length - off));
        return r;
    }

    public static Board Boot(HootArchive.Entry e, Func<string, byte[]> file)
    {
        var pcm = new List<(long, byte[])>();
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
                case "pcm": pcm.Add((off, d)); break;
                default: unsupported.Add(type); break;
            }
        }
        if (codes.Count == 0) throw new InvalidDataException("hoot 항목에 code ROM이 없습니다: " + string.Join(", ", missing));
        Board m;
        double gain = e.Option("pcm_mix", 0x100) / 256.0;
        if (IsBakraid(e.Type))
        {
            var code = new byte[0xC000];
            foreach (var (off, d) in codes) Array.Copy(d, 0, code, off, Math.Min(d.Length, Math.Max(0, code.Length - off)));
            m = new BakraidBoard(code, Region(pcm, 0x100000), gain);
        }
        else
        {
            var g = Games[e.Type.Trim()];
            var rom = new byte[0x100000];
            if (codes.Count == 1)
            {
                // 파일 하나 = 낱말 바이트 바꿈 (MAME LOAD16_WORD_SWAP: korokoro · crusherm)
                var d = codes[0].Item2;
                for (int i = 0; i + 1 < d.Length && i + 1 < rom.Length; i += 2) { rom[i] = d[i + 1]; rom[i + 1] = d[i]; }
            }
            else
                foreach (var (off, d) in codes)
                    for (int i = 0; i < d.Length && off + i * 2 < rom.Length; i++) rom[off + i * 2] = d[i];   // LOAD16_BYTE (offset 0 = 짝수, 1 = 홀수)
            foreach (var (at, hex) in g.Patches) { var p = HexBytes(hex); Array.Copy(p, 0, rom, at, p.Length); }
            m = new CaveBoard(g, rom, Region(pcm, 0x100000), gain);
        }
        m.Missing.AddRange(missing);
        foreach (var u in unsupported) m.Unsupported.Add(u);
        double t = 0;
        while (t < MaxBootSeconds && !m.Ready) { m.RunSeconds(0.05); t += 0.05; }
        if (t < BootSeconds) { m.RunSeconds(BootSeconds - t); t = BootSeconds; }
        m.BootTime = t;
        return m;
    }

    /// <summary>두 보드의 같은 부분: YMZ280B (내부 표본율 → 44.1kHz는 구간 평균) + 섞기.</summary>
    public abstract class Board
    {
        public readonly Ymz280b Ymz;
        public double BootTime;
        public readonly List<string> Missing = new List<string>();
        public readonly HashSet<string> Unsupported = new HashSet<string>();
        public readonly Dictionary<int, int> OtherReads = new Dictionary<int, int>(), OtherWrites = new Dictionary<int, int>();
        public Dictionary<int, int> PcCount;
        public long Irqs, Commands;

        protected readonly double cpuClock;
        private readonly double gain;
        private double cycleFrac, ymzFrac;

        protected Board(double cpuClock, double ymzClock, byte[] pcm, double gain)
        {
            this.cpuClock = cpuClock; this.gain = gain;
            Ymz = new Ymz280b(ymzClock) { Rom = pcm };
        }

        public abstract bool Ready { get; }
        public abstract void Request(int code);
        protected abstract void RunCpu(long cycles);

        protected static void Count(Dictionary<int, int> d, int k) { d.TryGetValue(k, out int c); d[k] = c + 1; }

        public void RunSeconds(double s) { long n = (long)(s * OutputRate); for (long i = 0; i < n; i++) Generate(out _, out _); }

        /// <summary>출력 표본 하나 (44.1kHz): CPU를 돌리고 YMZ280B 표본을 그 구간만큼 뽑아 평균.</summary>
        public void Generate(out int left, out int right)
        {
            cycleFrac += cpuClock / OutputRate;
            long c = (long)cycleFrac;
            cycleFrac -= c;
            RunCpu(c);
            ymzFrac += Ymz.SampleRate / OutputRate;
            int k = (int)ymzFrac;
            ymzFrac -= k;
            long sl = 0, sr = 0;
            for (int i = 0; i < k; i++) { Ymz.Step(out int l, out int r); sl += l; sr += r; }
            double dl = k > 0 ? (double)sl / k * gain : 0, dr = k > 0 ? (double)sr / k * gain : 0;
            left = (int)Math.Clamp(dl, -32768, 32767);
            right = (int)Math.Clamp(dr, -32768, 32767);
        }
    }

    // ------------------------------------------------------------ 케이브 (메인 68000 + hoot 패치)

    public sealed class CaveBoard : Board, IM68kBus
    {
        public readonly Game Game;
        public readonly byte[] Rom;
        public readonly byte[] Ram = new byte[0x10000];
        public readonly M68000 Cpu;
        /// <summary>우편함 7F0000h~7F0007h (낱말 넷: 깃발 0 · 깃발 1 · 코드 0 · 코드 1).</summary>
        public readonly int[] Mailbox = new int[4];
        private bool vblank;
        private long nextVblank;
        private readonly long vblankPeriod;
        private bool reachedLoop;
        /// <summary>진단: 요청 뒤 명령 PC (null이면 안 모음).</summary>
        public List<int> Trace;
        public int YmzWrites;

        public CaveBoard(Game g, byte[] rom, byte[] pcm, double gain) : base(CaveCpuClock, g.YmzClock, pcm, gain)
        {
            Game = g; Rom = rom; loopTst = g.LoopTst;
            vblankPeriod = (long)(CaveCpuClock * 271.5 / 15625);
            nextVblank = vblankPeriod;
            Cpu = new M68000(this);
            Cpu.Reset();
        }

        /// <summary>게임 초기화를 지나 우편함 고리에 들어왔는지.</summary>
        public override bool Ready { get { return reachedLoop; } }

        /// <summary>hoot 곡 코드 → 7F0004h, 깃발 7F0000h (CPU가 고리의 tst에 올 때).</summary>
        public override void Request(int code) { Commands++; pending = code & 0xFFFF; }
        private int pending = -1;
        private readonly int loopTst;

        private int IrqCauseRead(int off)
        {
            int r = 0x0003;
            if (vblank) r ^= 1;
            if (off == 4) vblank = false;
            return r;
        }

        public ushort Read16(uint addr)
        {
            int a = (int)(addr & 0xFFFFFE);
            if (a < Rom.Length) return (ushort)((Rom[a] << 8) | Rom[a + 1]);
            if (a >= Game.Ram && a < Game.Ram + 0x10000) { int o = a - Game.Ram; return (ushort)((Ram[o] << 8) | Ram[o + 1]); }
            if (a >= 0x7F0000 && a < 0x7F0008)
            {
                int i = (a - 0x7F0000) >> 1;
                int v = Mailbox[i];
                if (i < 2) Mailbox[i] = 0;
                return (ushort)v;
            }
            if (a >= Game.IrqCause && a < Game.IrqCause + 8) return (ushort)IrqCauseRead(a - Game.IrqCause);
            if (a >= Game.Ymz && a < Game.Ymz + 4) return (ushort)Ymz.Read((a - Game.Ymz) >> 1);
            Count(OtherReads, a);
            return 0xFFFF;   // 입력 · DIP (낮음 = 눌림) — 아무것도 안 누름
        }

        public byte Read8(uint addr)
        {
            ushort w = Read16(addr & ~1u);
            return (addr & 1) != 0 ? (byte)w : (byte)(w >> 8);
        }

        public void Write8(uint addr, byte value)
        {
            int a = (int)(addr & 0xFFFFFF);
            if (a >= Game.Ram && a < Game.Ram + 0x10000) { Ram[a - Game.Ram] = value; return; }
            if (a >= Game.Ymz && a < Game.Ymz + 4) { if ((a & 1) != 0) { Ymz.Write((a - Game.Ymz) >> 1, value); YmzWrites++; } return; }
            if (a >= 0x7F0004 && a < 0x7F0008) { int i = (a - 0x7F0000) >> 1; Mailbox[i] = (a & 1) != 0 ? (Mailbox[i] & 0xFF00) | value : (Mailbox[i] & 0xFF) | (value << 8); return; }
            if (a >= 0x7F0000 && a < 0x7F0004) return;   // 깃발: 읽으면 지워짐 — 고리의 clr.w가 tst와 clr 사이에 온 요청을 지우지 않게 무시
            Count(OtherWrites, a & 0xFFF000);
        }

        public void Write16(uint addr, ushort value)
        {
            int a = (int)(addr & 0xFFFFFE);
            if (a >= Game.Ram && a < Game.Ram + 0x10000) { Ram[a - Game.Ram] = (byte)(value >> 8); Ram[a - Game.Ram + 1] = (byte)value; return; }
            if (a >= Game.Ymz && a < Game.Ymz + 4) { Ymz.Write((a - Game.Ymz) >> 1, value & 0xFF); YmzWrites++; return; }
            if (a >= 0x7F0004 && a < 0x7F0008) { Mailbox[(a - 0x7F0000) >> 1] = value; return; }
            if (a >= 0x7F0000 && a < 0x7F0004) return;
            Count(OtherWrites, a & 0xFFF000);
        }

        public int Acknowledge(int level) { return -1; }

        protected override void RunCpu(long cycles)
        {
            long end = Cpu.Cycles + cycles;
            while (Cpu.Cycles < end)
            {
                long now = Cpu.Cycles;
                if (now >= nextVblank) { nextVblank += vblankPeriod; vblank = true; Irqs++; }
                Cpu.IrqLevel = vblank || Ymz.Irq ? Game.IrqLevel : 0;
                int pc = (int)(Cpu.PC & 0xFFFFFF);
                if (!reachedLoop && pc >= Game.LoopStart && pc < Game.LoopEnd) reachedLoop = true;
                // 고리의 clr.w (a6)도 깃발을 읽어 지우므로 (68000 clr = 읽고 씀), 요청은 tst.w (a6) 바로 앞에서만 넣는다
                if (pending >= 0 && pc == loopTst) { Mailbox[2] = pending; Mailbox[0] = 1; pending = -1; }
                if (PcCount != null) { PcCount.TryGetValue(pc, out int k); PcCount[pc] = k + 1; }
                if (Trace != null && Commands > 0 && Trace.Count < 20000 && (Trace.Count == 0 || Trace[^1] != pc)) Trace.Add(pc);
                Cpu.Step();
            }
        }
    }

    // ------------------------------------------------------------ 에이팅 Battle Bakraid (Z80)

    public sealed class BakraidBoard : Board, IZ80Bus
    {
        public readonly byte[] Code;
        public readonly byte[] Ram = new byte[0x4000];
        public readonly Z80 Cpu;
        private int latch0, latch1;
        private bool nmiLine, nmiPending;
        private long nextIrq;
        private readonly long irqPeriod;
        private bool irqPending;
        public readonly List<int> Replies = new List<int>();

        public BakraidBoard(byte[] code, byte[] pcm, double gain) : base(BakraidCpuClock, YmzClock, pcm, gain)
        {
            Code = code;
            irqPeriod = 12000;   // 32MHz / 6 / 12000 Hz
            nextIrq = irqPeriod;
            Cpu = new Z80(this);
            Cpu.PC = 0; Cpu.SP = 0xFFFF; Cpu.Im = 1;
        }

        /// <summary>초기화가 끝나 IRQ를 켰는지 (EI 뒤 본 고리).</summary>
        public override bool Ready { get { return Cpu.Iff1 && Cpu.Cycles > BakraidCpuClock / 2; } }

        /// <summary>hoot 곡 코드: 래치 0 = 명령 (위 바이트, 없으면 1), 래치 1 = 곡 번호 (아래 바이트), 그리고 NMI.</summary>
        public override void Request(int code) { Commands++; int c = (code >> 8) & 0xFF; Send(c != 0 ? c : 1, code & 0xFF); }

        public void Send(int l0, int l1) { latch0 = l0 & 0xFF; latch1 = l1 & 0xFF; if (!nmiLine) nmiPending = true; nmiLine = true; }

        public byte Read(int a)
        {
            a &= 0xFFFF;
            if (a < 0xC000) return Code[a];
            return Ram[a - 0xC000];
        }

        public void Write(int a, byte v)
        {
            a &= 0xFFFF;
            if (a >= 0xC000) { Ram[a - 0xC000] = v; return; }
            Count(OtherWrites, a);
        }

        public byte In(int port)
        {
            port &= 0xFF;
            if (port == 0x48) return (byte)latch0;
            if (port == 0x4A) return (byte)latch1;
            if (port == 0x80 || port == 0x81) return (byte)Ymz.Read(port & 1);
            Count(OtherReads, port);
            return 0xFF;
        }

        public void Out(int port, byte v)
        {
            port &= 0xFF;
            if (port == 0x80 || port == 0x81) { Ymz.Write(port & 1, v); return; }
            if (port == 0x46) { nmiLine = false; return; }
            if (port == 0x40 || port == 0x42) { if (Replies.Count < 4096) Replies.Add(v); return; }
            if (port == 0x44) return;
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
                if (Cpu.Cycles >= nextIrq) { nextIrq += irqPeriod; irqPending = true; }
                if (nmiPending)
                {
                    nmiPending = false;
                    Cpu.Halted = false;
                    Cpu.Iff2 = Cpu.Iff1; Cpu.Iff1 = false;
                    Push(Cpu.PC);
                    Cpu.PC = 0x66;
                    Cpu.Cycles += 11;
                }
                else if (irqPending && Cpu.Iff1)
                {
                    irqPending = false; Irqs++;
                    Cpu.Halted = false;
                    Cpu.Iff1 = Cpu.Iff2 = false;
                    Push(Cpu.PC);
                    Cpu.PC = 0x38;
                    Cpu.Cycles += 13;
                }
                if (Cpu.Halted) { Cpu.Cycles = Math.Max(Cpu.Cycles + 1, Math.Min(end, nextIrq)); continue; }
                if (PcCount != null) { int k = Cpu.PC & 0xFFFF; PcCount.TryGetValue(k, out int pc); PcCount[k] = pc + 1; }
                Cpu.Step();
            }
        }
    }
}
