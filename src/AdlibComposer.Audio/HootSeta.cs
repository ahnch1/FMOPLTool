using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AdlibComposer.Audio.Chips;
using AdlibComposer.Audio.Cpu;
using AdlibComposer.Formats;

namespace AdlibComposer.Audio;

/// <summary>
/// hoot 세타 계열 X1-010 보드 — 스스로 도는 칩으로 재생.
/// <para>사운드 CPU가 없다 (MAME seta/seta.cpp · seta2.cpp) — 메인 68000 게임 프로그램을 그대로 돌린다. hoot.exe 세타 클래스 (26게임, 형식 비교 순서 = 게임 번호)의
/// 게임별 패치를 그대로 옮김: ① 본 고리 자리 = [초기화 호출] + <c>move #$2000,sr; bra *</c> (놀이 고리), ② 수직 귀선 처리기 자리 = 소리 박자 함수만 부르고 RTE,
/// ③ E00000h (hoot이 붙인 4KB) = 명령 처리기: <c>move.w #코드,d0</c> (E0000Dh에 코드) → 게임의 곡 / 효과음 함수 → RTE.
/// 곡 요청 = E0000Dh에 코드를 쓰고 E00000h로 예외 진입.</para>
/// <para>지도 (hoot와 같음): ROM 000000h~1FFFFFh, RAM 창 (게임별 900000h · F00000h · 200000h · 100000h ~ +1MB/2MB), X1-010 (게임별 100000h · C00000h · D00000h · B00000h, 낱말 아래 바이트),
/// uPD71054 (8254) 타이머 (madshark · magspeed · msgundam, 1MHz 카운터 0 → IRQ4), 나머지 읽기 FFFFh. 박자 = 60Hz 수직 귀선 (패치된 처리기를 가리키는 레벨) 또는 타이머 IRQ4.</para>
/// </summary>
public static class HootSeta
{
    public const double DefaultClock = 16000000;
    public const double DefaultSeconds = 180, DefaultFade = 4, BootSeconds = 1, MaxBootSeconds = 8;
    public const int OutputRate = 44100;

    public sealed class Game
    {
        public string Type = "";
        /// <summary>패치 조각 (68000 주소 → 낱말들). E00000h~ = 명령 처리기.</summary>
        public (int At, string Words)[] Patches = Array.Empty<(int, string)>();
        public double Clock = DefaultClock, X1Clock = DefaultClock;
        public int X1Base = 0x100000, RamStart = 0x200000, RamEnd = 0x3FFFFF, PitBase = 0, PitLevel = 4;
        /// <summary>수직 귀선 IRQ 레벨 (0 = 패치된 처리기를 가리키는 벡터에서 찾음, -1 = 없음).</summary>
        public int VblankLevel;
        /// <summary>hoot 표에 명령 처리기 (E00000h)가 있는지.</summary>
        public bool HasHandler => Patches.Any(p => p.At == 0xE00000);
    }

    // hoot.exe 세타 클래스의 게임별 switch (ROM 패치 · 필드 2Ch X1-010 · 40h 타이머 · 48h 수직 귀선 레벨 · 24h 클럭)와 지도 switch에서 옮김
    public static readonly Dictionary<string, Game> Games = new Dictionary<string, Game>(StringComparer.OrdinalIgnoreCase)
    {
        ["atehate"] = new Game
        {
            Type = "atehate", RamStart = 0x900000, RamEnd = 0x9FFFFF, VblankLevel = 2,
            Patches = new[] { (0x43c, "027c 28ff 60fe"), (0x5b2, "4eb9 0006 0006 4cdf 7fff 4e73"),
                (0xE00000, "48e7 fffe 40e7 007c 0700 303c 0000 4eb9 0006 0012 46df 4cdf 7fff 4e73") },
        },
        ["metafox"] = new Game
        {
            Type = "metafox", Clock = 8000000, RamStart = 0xF00000, RamEnd = 0xFFFFFF, VblankLevel = 3,
            Patches = new[] { (0x766, "46fc 2000 60fe"), (0x614, "48e7 fffe 4eb9 0000 847a 4cdf 7fff 4e73"),
                (0xE00000, "48e7 fffe 40e7 007c 0700 303c 0000 b03c 5900 672a b03c 5912 6424 b03c 5905 6d0e 0400 0104 1c00 4eb9 0000 831a 6016 13c0 00f0 34fe 13fc 0001 00f0 34ff 6006 4eb9 0000 8578 46df 4cdf 7fff 4e73") },
        },
        ["drgnunit"] = new Game
        {
            Type = "drgnunit", Clock = 8000000, RamStart = 0xF00000, RamEnd = 0xFFFFFF, VblankLevel = 2,
            Patches = new[] { (0x45a, "303c 00ef 4eb9 0000 d976 46fc 2000 60fe"), (0x428, "48e7 fffe 4eb9 0000 d99c 4cdf 7fff 4e73"),
                (0xE00000, "48e7 fffe 40e7 007c 0700 303c 0000 33c0 00ff ea74 46df 4cdf 7fff 4e73") },
        },
        ["stg"] = new Game
        {
            Type = "stg", RamStart = 0xF00000, RamEnd = 0xFFFFFF,
            Patches = new[] { (0x416, "4eb9 0000 08ba 46fc 2000 60fe"), (0x4a2, "48e7 fffe 4eb9 0000 0802 4cdf 7fff 4e73"),
                (0xE00000, "48e7 fffe 40e7 007c 0700 303c 0000 3f00 4eb9 0000 08ba 4c9f 0001 b03c 590c 6406 4eb9 0000 091e 46df 4cdf 7fff 4e73") },
        },
        ["daioh"] = new Game
        {
            Type = "daioh", X1Base = 0xC00000, RamStart = 0x100000, RamEnd = 0x1FFFFF, VblankLevel = 2,
            Patches = new[] { (0x40a, "33fc 0000 00a0 0600 2e78 0000 2a7c 0010 0000 4eb9 0002 8a52 46fc 2000 60fe"), (0x4fe, "48e7 fffe 303c 000e 4eb9 0002 8afe 4eb9 0002 8c08 4cdf 7fff 4e73"),
                (0xE00000, "48e7 fffe 40e7 007c 0700 303c 0000 b03c 590e 6406 4eb9 0002 921a 46df 4cdf 7fff 4e73") },
        },
        ["wits"] = new Game
        {
            Type = "wits", Clock = 8000000, RamStart = 0xF00000, RamEnd = 0xFFFFFF, VblankLevel = 2,
            Patches = new[] { (0x45e, "303c 00ef 4eb9 0000 373c 46fc 2000 60fe"), (0x428, "48e7 fffe 4eb9 0000 37f8 4cdf 7fff 4e73"),
                (0xE00000, "48e7 fffe 40e7 007c 0700 303c 0000 33c0 00ff eaaa 46df 4cdf 7fff 4e73") },
        },
        ["madshark"] = new Game
        {
            Type = "madshark", X1Base = 0xD00000, PitBase = 0xC00000, VblankLevel = -1,
            Patches = new[] { (0x578, "4eb9 0001 0370 46fc 2000 60fe"),
                (0xE00000, "48e7 fffe 40e7 007c 0700 303c 0000 b03c 5911 6410 3f3c 000f 3f00 4eb9 0001 0648 584f 6006 4eb9 0001 05da 46df 4cdf 7fff 4e73") },
        },
        ["magspeed"] = new Game
        {
            Type = "magspeed", X1Base = 0xD00000, PitBase = 0xC00000, VblankLevel = -1,
            Patches = new[] { (0x10a, "4eb9 0002 fb14 46fc 2000 60fe"),
                (0xE00000, "48e7 fffe 40e7 007c 0700 303c 0000 b03c 5911 6410 3f3c 000f 3f00 4eb9 0002 fdf0 584f 6006 4eb9 0002 fd82 46df 4cdf 7fff 4e73") },
        },
        ["msgundam"] = new Game
        {
            Type = "msgundam", X1Base = 0xC00000, PitBase = 0xD00000, VblankLevel = -1,
            Patches = new[] { (0x578, "4eb9 001f 0000 46fc 2000 60fe"), (0x660, "48e7 fffe 4eb9 001f 002a 4cdf 7fff 4e73"),
                (0xE00000, "48e7 fffe 40e7 007c 0700 303c 0000 b03c 5918 640e 3f00 4eb9 001f 01c2 544f 6006 4eb9 001f 0006 46df 4cdf 7fff 4e73") },
        },
    };

    public static bool Handles(string driver, string type)
    {
        string d = (driver ?? "").Trim().ToLowerInvariant();
        return (d == "allumer" || d == "athena" || d == "banpresto" || d == "namco" || d == "seta") && Games.ContainsKey((type ?? "").Trim());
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
        const string sys = "Seta 68000";
        var w = new VgmWriter { Title = title, Game = e.Name, System = sys + " (hoot)" };
        w.Wait((long)Math.Round((DefaultSeconds + DefaultFade) * VgmSong.Rate));
        var v = VgmFormat.Read(w.ToArray());
        v.FilePath = path;
        v.FadeSeconds = DefaultFade;
        v.SelfRunningName = sys + " (X1-010)";
        Func<string, byte[]> read = name => { string f = HootArchive.FindFile(dir, name); return f != null ? File.ReadAllBytes(f) : null; };
        var pre = System.Threading.Tasks.Task.Run(() => StartMachine(e, read, code));
        int taken = 0;
        v.SelfRunning = () => new Chip(() => System.Threading.Interlocked.Exchange(ref taken, 1) == 0 ? pre.GetAwaiter().GetResult() : StartMachine(e, read, code));
        v.SourceFormat = "hoot " + e.Driver + " " + e.Type + " (68000 게임 프로그램 + hoot 패치 + X1-010, 곡 코드 0x" + code.ToString("X2") + ", 길이 " + DefaultSeconds + "초 고정)";
        return v;
    }

    private static Board StartMachine(HootArchive.Entry e, Func<string, byte[]> read, int code) { var m = Boot(e, read); m.Request(code); return m; }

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
        public string Name { get { return "Seta X1-010 board (hoot)"; } }
        public int NativeRate { get { return OutputRate; } }
        public int ChannelCount { get { return 16; } }
        public string ChannelLabel(int ch) { return "X" + (ch + 1); }
        public void Reset() { }
        public void Write(int port, int reg, int value) { }
        public void Generate(out int left, out int right)
        {
            if (!Ensure()) { left = right = 0; return; }
            m.Generate(out left, out right);
        }
        public void Skip(double seconds) { if (!Ensure()) return; long k = (long)(seconds * OutputRate); for (long i = 0; i < k; i++) m.Generate(out _, out _); }
        public int VoicesUsed { get { return 0; } }
        public void SetMute(int ch, bool mute) { if (Ensure() && ch >= 0 && ch < 16) m.X1.Muted[ch] = mute; }
        public void SetPitch(int ch, double ratio) { }
        public double ChannelFrequency(int ch) { return m != null ? m.X1.SlotFrequency(ch) : 0; }
        public float ChannelLevel(int ch) { return m != null ? m.X1.SlotLevel(ch) / 15f : 0; }
        public bool ChannelActive(int ch) { return m != null && m.X1.SlotActive(ch); }
    }

    private static ushort[] Words(string s) { return s.Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(x => Convert.ToUInt16(x, 16)).ToArray(); }

    public static Board Boot(HootArchive.Entry e, Func<string, byte[]> file)
    {
        var g = Games[e.Type.Trim()];
        var pcm = new List<(long off, byte[] d)>();
        var codes = new List<(long off, byte[] d)>();
        var missing = new List<string>();
        var unsupported = new HashSet<string>();
        foreach (var (type, off, text) in e.Roms)
        {
            var d = file(text);
            if (d == null) { missing.Add(text); continue; }
            if (type == "code") codes.Add((off, d)); else if (type == "pcm") pcm.Add((off, d)); else unsupported.Add(type);
        }
        if (codes.Count == 0) throw new InvalidDataException("hoot 항목에 code ROM이 없습니다: " + string.Join(", ", missing));
        var rom = new byte[0x200000];
        // 짝 (offset n · n+1) = 바이트 엇갈림 (LOAD16_BYTE), 혼자 = 낱말 바이트 바꿈 (LOAD16_WORD_SWAP: msgundam)
        foreach (var (off, d) in codes)
        {
            bool paired = codes.Any(c => c.off == (off ^ 1));
            if (paired) { for (int i = 0; i < d.Length && off + 2L * i < rom.Length; i++) rom[off + 2 * i] = d[i]; }
            else for (int i = 0; i + 1 < d.Length && off + i + 1 < rom.Length; i += 2) { rom[off + i] = d[i + 1]; rom[off + i + 1] = d[i]; }
        }
        long size = pcm.Count == 0 ? 0x100000 : pcm.Max(p => p.off + p.d.Length);
        var pcmRom = new byte[Math.Max(0x100000, size)];
        foreach (var (off, d) in pcm) Array.Copy(d, 0, pcmRom, off, Math.Min(d.Length, pcmRom.Length - off));
        var m = new Board(g, rom, pcmRom, e.Option("pcm_mix", 0x100) / 256.0);
        m.Missing.AddRange(missing);
        foreach (var u in unsupported) m.Unsupported.Add(u);
        double t = 0;
        while (t < MaxBootSeconds && !m.Ready) { m.RunSeconds(0.05); t += 0.05; }
        if (t < BootSeconds) { m.RunSeconds(BootSeconds - t); t = BootSeconds; }
        m.BootTime = t;
        return m;
    }

    public sealed class Board : IM68kBus
    {
        public readonly Game Game;
        public readonly byte[] Rom, Ram, Ext = new byte[0x1000], PcmRom;
        public readonly M68000 Cpu;
        public readonly X1010 X1;
        public double BootTime;
        public readonly List<string> Missing = new List<string>();
        public readonly HashSet<string> Unsupported = new HashSet<string>();
        public readonly Dictionary<int, int> OtherReads = new Dictionary<int, int>(), OtherWrites = new Dictionary<int, int>();
        public Dictionary<int, int> PcCount;
        public long Irqs, PitIrqs, Commands;
        public readonly int VblankLevel;
        private readonly int idlePc;
        private readonly double gain;
        private double cycleFrac, x1Frac;
        private long nextVblank, nextPit = long.MaxValue;
        private readonly long vblankPeriod;
        private int irqPending;   // 비트 = 레벨 (HOLD_LINE: 받으면 지움)
        private bool reachedIdle;
        // uPD71054 (8254) 카운터 0
        private int pitCount, pitLatchMode, pitLowNext;
        private long pitPeriod;

        public Board(Game g, byte[] rom, byte[] pcm, double gain)
        {
            Game = g; Rom = rom; PcmRom = pcm; this.gain = gain;
            Ram = new byte[g.RamEnd - g.RamStart + 1];
            int idle = -1;
            foreach (var (at, words) in g.Patches)
            {
                var ws = Words(words);
                byte[] dst = at >= 0xE00000 ? Ext : Rom;
                int baseAt = at >= 0xE00000 ? at - 0xE00000 : at;
                for (int i = 0; i < ws.Length; i++) { dst[baseAt + 2 * i] = (byte)(ws[i] >> 8); dst[baseAt + 2 * i + 1] = (byte)ws[i]; }
                if (at < 0xE00000 && ws.Length > 0 && ws[^1] == 0x60FE) idle = at + 2 * (ws.Length - 1);
            }
            idlePc = idle;
            int level = g.VblankLevel;
            if (level == 0)
            {
                level = -1;
                var wrap = g.Patches.FirstOrDefault(p => p.At < 0xE00000 && p.Words.StartsWith("48e7"));
                for (int lv = 1; lv <= 6 && wrap.Words != null; lv++)
                {
                    int v = 0x60 + lv * 4;
                    uint target = (uint)(Rom[v] << 24 | Rom[v + 1] << 16 | Rom[v + 2] << 8 | Rom[v + 3]);
                    if (target >= wrap.At - 4 && target <= wrap.At) { level = lv; break; }
                }
            }
            VblankLevel = level;
            vblankPeriod = (long)(g.Clock / 60);
            nextVblank = vblankPeriod;
            X1 = new X1010(g.X1Clock) { ReadByte = a => PcmRom[a % PcmRom.Length] };
            Cpu = new M68000(this);
            Cpu.Reset();
        }

        /// <summary>게임 초기화가 끝나 놀이 고리 (bra *)에 왔는지.</summary>
        public bool Ready => reachedIdle || idlePc < 0;

        /// <summary>hoot 곡 코드 → E0000Dh, E00000h 처리기로 예외 진입 (처리기가 RTE로 돌아옴).</summary>
        public void Request(int code)
        {
            Commands++;
            Ext[0x0C] = 0; Ext[0x0D] = (byte)code;
            if (!Game.HasHandler) return;
            Cpu.TakeException(31, Cpu.PC);   // 벡터는 무엇이든 — 곧 PC를 처리기로
            Cpu.PC = 0xE00000;
        }

        public void RunSeconds(double s) { long n = (long)(s * OutputRate); for (long i = 0; i < n; i++) Generate(out _, out _); }

        public void Generate(out int left, out int right)
        {
            cycleFrac += Game.Clock / OutputRate;
            long c = (long)cycleFrac;
            cycleFrac -= c;
            RunCpu(c);
            x1Frac += X1.SampleRate / OutputRate;
            int k = (int)x1Frac;
            x1Frac -= k;
            long sl = 0, sr = 0;
            for (int i = 0; i < k; i++) { X1.Step(out int l, out int r); sl += l; sr += r; }
            double dl = k > 0 ? (double)sl / k * gain : 0, dr = k > 0 ? (double)sr / k * gain : 0;
            left = (int)Math.Clamp(dl, -32768, 32767);
            right = (int)Math.Clamp(dr, -32768, 32767);
        }

        private void RunCpu(long cycles)
        {
            long end = Cpu.Cycles + cycles;
            while (Cpu.Cycles < end)
            {
                long now = Cpu.Cycles;
                if (now >= nextVblank) { nextVblank += vblankPeriod; if (VblankLevel > 0) { irqPending |= 1 << VblankLevel; Irqs++; } }
                if (now >= nextPit) { nextPit += pitPeriod; irqPending |= 1 << Game.PitLevel; PitIrqs++; }
                int lv = 0;
                for (int l = 7; l > 0; l--) if ((irqPending & (1 << l)) != 0) { lv = l; break; }
                Cpu.IrqLevel = lv;
                int pc = (int)(Cpu.PC & 0xFFFFFF);
                if (pc == idlePc) reachedIdle = true;
                if (PcCount != null) { PcCount.TryGetValue(pc, out int n); PcCount[pc] = n + 1; }
                Cpu.Step();
            }
        }

        public int Acknowledge(int level) { irqPending &= ~(1 << level); return -1; }

        private void PitWrite(int reg, int v)
        {
            if (reg == 3)
            {
                if ((v >> 6) != 0) return;   // 카운터 0만
                pitLatchMode = (v >> 4) & 3;
                pitLowNext = 1;
                if (pitLatchMode == 0) return;
                nextPit = long.MaxValue;
                return;
            }
            if (reg != 0) return;
            switch (pitLatchMode)
            {
                case 1: pitCount = v; break;
                case 2: pitCount = v << 8; break;
                default:
                    if (pitLowNext == 1) { pitCount = (pitCount & 0xFF00) | v; pitLowNext = 0; return; }
                    pitCount = (pitCount & 0xFF) | (v << 8); pitLowNext = 1; break;
            }
            int cnt = pitCount == 0 ? 0x10000 : pitCount;
            pitPeriod = Math.Max(1, (long)(Game.Clock / 1000000.0 * cnt));   // 클럭 16MHz / 2 / 8 = 1MHz
            nextPit = Cpu.Cycles + pitPeriod;
        }

        public ushort Read16(uint addr)
        {
            int a = (int)(addr & 0xFFFFFE);
            if (a >= Game.RamStart && a <= Game.RamEnd) { int o = a - Game.RamStart; return (ushort)(Ram[o] << 8 | Ram[o + 1]); }   // daioh RAM 100000h = ROM 창 안
            if (a < Rom.Length) return (ushort)(Rom[a] << 8 | Rom[a + 1]);
            if (a >= 0xE00000 && a < 0xE01000) { int o = a - 0xE00000; return (ushort)(Ext[o] << 8 | Ext[o + 1]); }
            if (a >= Game.X1Base && a < Game.X1Base + 0x4000) return (ushort)X1.WordRead((a - Game.X1Base) >> 1);
            if (Game.PitBase != 0 && a >= Game.PitBase && a < Game.PitBase + 8) return 0;
            Count(OtherReads, a);
            return 0xFFFF;
        }

        public byte Read8(uint addr) { ushort w = Read16(addr & ~1u); return (addr & 1) != 0 ? (byte)w : (byte)(w >> 8); }

        public void Write16(uint addr, ushort value)
        {
            int a = (int)(addr & 0xFFFFFE);
            if (a >= Game.RamStart && a <= Game.RamEnd) { int o = a - Game.RamStart; Ram[o] = (byte)(value >> 8); Ram[o + 1] = (byte)value; return; }
            if (a >= 0xE00000 && a < 0xE01000) { int o = a - 0xE00000; Ext[o] = (byte)(value >> 8); Ext[o + 1] = (byte)value; return; }
            if (a >= Game.X1Base && a < Game.X1Base + 0x4000) { if (X1Writes != null) Count(X1Writes, 0x10000 | (a - Game.X1Base)); X1.WordWrite((a - Game.X1Base) >> 1, value); return; }
            if (Game.PitBase != 0 && a >= Game.PitBase && a < Game.PitBase + 8) { PitWrite((a - Game.PitBase) >> 1, value & 0xFF); return; }
            Count(OtherWrites, a & 0xFFF000);
        }

        public void Write8(uint addr, byte value)
        {
            int a = (int)(addr & 0xFFFFFF);
            if (a >= Game.RamStart && a <= Game.RamEnd) { Ram[a - Game.RamStart] = value; return; }
            if (a >= 0xE00000 && a < 0xE01000) { Ext[a - 0xE00000] = value; return; }
            if (a >= Game.X1Base && a < Game.X1Base + 0x4000) { if (X1Writes != null) Count(X1Writes, (a - Game.X1Base) & 0xFFFF); if ((a & 1) != 0) X1.Write((a - Game.X1Base) >> 1, value); return; }
            if (Game.PitBase != 0 && a >= Game.PitBase && a < Game.PitBase + 8) { if ((a & 1) != 0) PitWrite((a - Game.PitBase) >> 1, value); return; }
            Count(OtherWrites, a & 0xFFF000);
        }

        public Dictionary<int, int> X1Writes;
        private static void Count(Dictionary<int, int> d, int k) { d.TryGetValue(k, out int c); d[k] = c + 1; }
    }
}
