using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AdlibComposer.Audio.Chips;
using AdlibComposer.Audio.Cpu;
using AdlibComposer.Formats;

namespace AdlibComposer.Audio;

/// <summary>
/// hoot 코나미 GX400 · Nemesis 사운드 보드 (driver konami, type gx400): Gradius · Galactic Warriors · Twinbee (Bubble System 판 = 사운드 프로그램을 데이터 ROM에서 받음), Konami GT. v2.5.47~
/// <para>기계 (MAME konami/nemesis.cpp nemesis_common_sound · gx400_sound_map · sound_map): Z80 14.31818MHz/8, AY-3-8910 × 2 (같은 클럭), K005289 (파형 PROM 2 × 256바이트),
/// 래치 E001h (메인이 쓰면 IRQ, HOLD), K005289 LD1 A000h~AFFFh · LD2 C000h~CFFFh (주소 = 피치) · TG1 E003h · TG2 E004h,
/// AY2 주소 E005h · 데이터 쓰기 E405h · 읽기 E205h (포트 A · B 쓰기 = K005289 채널 0 · 1 파형 · 볼륨), AY1 주소 E006h · 쓰기 E106h · 읽기 E086h (포트 A 읽기 = 타이머 (사이클 / 512) &amp; 0Fh | D0h).</para>
/// <para>GX400 (bubble_system): ROM 0000h~1FFFh (부트), RAM 4000h~7FFFh = 메인과 나눈 RAM (사운드 프로그램), 수직 귀선 = NMI (60Hz).
/// 부트 ROM의 IRQ · 본 고리는 [4000h] = 1이면 [4002h] · [4004h]로 뛴다 → hoot처럼 데이터 ROM (바이트 엇갈림 둘) bubble_offset에서 4000h바이트를 4000h에 옮기고 [4000h] = 1.
/// VLM5030 (8000h 음성 RAM)은 메인이 채우므로 뺌.</para>
/// <para>Konami GT (nemesis sound_map): ROM 0000h~3FFFh, RAM 4000h~47FFh, NMI 없음.</para>
/// </summary>
public static class HootKonamiGx400
{
    public const int OutputRate = 44100;
    public const double Clock = 14318180 / 8.0;
    public const double DefaultSeconds = 180, DefaultFade = 4, BootSeconds = 1;

    public static bool Handles(string driver, string type)
    {
        return string.Equals((driver ?? "").Trim(), "konami", StringComparison.OrdinalIgnoreCase) && string.Equals((type ?? "").Trim(), "gx400", StringComparison.OrdinalIgnoreCase);
    }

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
        var w = new VgmWriter { Title = title, Game = e.Name, System = "Konami GX400 (hoot)" };
        w.Wait((long)Math.Round((DefaultSeconds + DefaultFade) * VgmSong.Rate));
        var v = VgmFormat.Read(w.ToArray());
        v.FilePath = path;
        v.FadeSeconds = DefaultFade;
        v.SelfRunningName = "Konami GX400 (AY-3-8910 × 2 + K005289)";
        Func<string, byte[]> read = name => { string f = HootArchive.FindFile(dir, name); return f != null ? File.ReadAllBytes(f) : null; };
        var pre = System.Threading.Tasks.Task.Run(() => StartMachine(e, read, code));
        int taken = 0;
        v.SelfRunning = () => new Chip(() => System.Threading.Interlocked.Exchange(ref taken, 1) == 0 ? pre.GetAwaiter().GetResult() : StartMachine(e, read, code));
        v.SourceFormat = "hoot konami gx400 (Z80 + AY-3-8910 × 2 + K005289, 곡 코드 0x" + code.ToString("X2") + ", 길이 " + DefaultSeconds + "초 고정)";
        return v;
    }

    private static Board StartMachine(HootArchive.Entry e, Func<string, byte[]> read, int code) { var m = Boot(e, read); m.Request(code); return m; }

    public static Board Boot(HootArchive.Entry e, Func<string, byte[]> file)
    {
        var rom = new byte[0x4000];
        var prom = new byte[0x200];
        var bubble = new List<(long off, byte[] d)>();
        var missing = new List<string>();
        var un = new HashSet<string>();
        foreach (var (type, off, text) in e.Roms)
        {
            var d = file(text);
            if (d == null) { missing.Add(text); continue; }
            switch (type)
            {
                case "code": Array.Copy(d, 0, rom, off, Math.Min(d.Length, rom.Length - off)); break;
                case "wave0": Array.Copy(d, 0, prom, 0, Math.Min(d.Length, 0x100)); break;
                case "wave1": Array.Copy(d, 0, prom, 0x100, Math.Min(d.Length, 0x100)); break;   // hoot offset 0 · 100h 둘 다 있음 → 채널 1 자리로
                case "bubble": bubble.Add((off, d)); break;
                default: un.Add(type); break;
            }
        }
        bool bubbleSystem = e.Option("bubble_system", 0) != 0;
        byte[] data = null;
        if (bubble.Count > 0)
        {
            // 짝 (offset 0 · 1) = 바이트 엇갈림 (MAME ROM_LOAD16_BYTE maindata)
            long size = bubble.Max(b => (b.off & ~1L) + 2L * b.d.Length);
            data = new byte[size];
            foreach (var (off, d) in bubble) for (int i = 0; i < d.Length; i++) data[(off & ~1L) + 2L * i + (off & 1)] = d[i];
        }
        var m = new Board(rom, prom, bubbleSystem);
        m.Missing.AddRange(missing);
        foreach (var u in un) m.Unsupported.Add(u);
        m.RunSeconds(BootSeconds);   // 부트 ROM: 램 검사 (4000h~7FFFh 지움) 뒤 029Ch에서 메인 기다림
        if (bubbleSystem && data != null)
        {
            int at = e.Option("bubble_offset", 0);
            for (int i = 0; i < 0x4000 && at + i < data.Length; i++) m.Shared[i] = data[at + i];
            m.Shared[0] = 1;
            // 메인 ↔ 사운드 손잡기 (7FFCh 3 · 4) 대신: 부트 ROM 0220h (7E00h~7FDFh 지우기 → [4000h] = 1이면 [4004h]로)에 바로 들어감, 스택 = 7FFAh (0190h처럼)
            m.Cpu.SP = 0x7FFA; m.Cpu.PC = 0x0220; m.Cpu.Halted = false; m.Cpu.Iff1 = m.Cpu.Iff2 = false;
            m.RunSeconds(0.25);
        }
        return m;
    }

    /// <summary>스스로 도는 칩: 채널 = AY1 A~C · AY2 A~C · K005289 1 · 2.</summary>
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
        public string Name { get { return "Konami GX400 (Z80 + AY-3-8910 × 2 + K005289)"; } }
        public int NativeRate { get { return OutputRate; } }
        public int ChannelCount { get { return 8; } }
        public string ChannelLabel(int ch) { return ch < 6 ? "PSG" + (ch / 3 + 1) + (char)('A' + ch % 3) : "K5289-" + (ch - 5); }
        public void Reset() { }
        public void Write(int port, int reg, int value) { }
        public void Generate(out int left, out int right)
        {
            if (!Ensure()) { left = right = 0; return; }
            m.Generate(out left, out right);
        }
        public void Skip(double seconds) { if (!Ensure()) return; long n = (long)(seconds * OutputRate); for (long i = 0; i < n; i++) m.Generate(out _, out _); }
        public int VoicesUsed { get { return 0; } }
        public void SetMute(int ch, bool mute)
        {
            if (!Ensure() || ch < 0 || ch >= 8) return;
            if (ch < 6) m.Psg[ch / 3].SetMute(ch % 3, mute); else m.Scc.Muted[ch - 6] = mute;
        }
        public void SetPitch(int ch, double ratio) { }
        public double ChannelFrequency(int ch) { return m == null ? 0 : ch < 6 ? m.Psg[ch / 3].ChannelFrequency(ch % 3) : m.Scc.Frequency(ch - 6); }
        public float ChannelLevel(int ch) { return m == null ? 0 : ch < 6 ? m.Psg[ch / 3].ChannelLevel(ch % 3) : m.Scc.Volume(ch - 6) / 15f; }
        public bool ChannelActive(int ch) { return m != null && (ch < 6 ? m.Psg[ch / 3].ChannelActive(ch % 3) : m.Scc.Volume(ch - 6) > 0); }
    }

    public sealed class Board : IZ80Bus
    {
        public readonly byte[] Rom;
        public readonly byte[] Shared = new byte[0x4000];
        public readonly Z80 Cpu;
        public readonly PsgEmulator[] Psg = { new PsgEmulator(Clock, OutputRate, false), new PsgEmulator(Clock, OutputRate, false) };
        public readonly K005289 Scc;
        public readonly bool BubbleSystem;
        public readonly List<string> Missing = new List<string>();
        public readonly HashSet<string> Unsupported = new HashSet<string>();
        public readonly Dictionary<int, int> OtherReads = new Dictionary<int, int>(), OtherWrites = new Dictionary<int, int>();
        public Dictionary<int, int> PcCount;
        public long Irqs, Nmis, LatchReads, PsgWrites, SccWrites;

        private readonly int[] psgAddr = new int[2];
        private int latch;
        private bool irqPending;
        private double cycleFrac, sccFrac;
        private long nextNmi;
        private readonly long nmiPeriod = (long)(Clock / 60);

        public Board(byte[] rom, byte[] prom, bool bubbleSystem)
        {
            Rom = rom; BubbleSystem = bubbleSystem;
            Scc = new K005289(Clock, prom);
            Cpu = new Z80(this);
            Cpu.PC = 0; Cpu.SP = 0xFFFF; Cpu.Im = 1;
            nextNmi = nmiPeriod;
        }

        public void Request(int code) { latch = code & 0xFF; irqPending = true; }

        public void RunSeconds(double s) { long n = (long)(s * OutputRate); for (long i = 0; i < n; i++) Generate(out _, out _); }

        private void Push(int v)
        {
            Cpu.SP = (Cpu.SP - 2) & 0xFFFF;
            Write(Cpu.SP, (byte)v); Write((Cpu.SP + 1) & 0xFFFF, (byte)(v >> 8));
        }

        private void RunCpu(long cycles)
        {
            long end = Cpu.Cycles + cycles;
            while (Cpu.Cycles < end)
            {
                if (BubbleSystem && Cpu.Cycles >= nextNmi)
                {
                    nextNmi += nmiPeriod;
                    Nmis++;
                    Cpu.Halted = false;
                    Cpu.Iff2 = Cpu.Iff1; Cpu.Iff1 = false;
                    Push(Cpu.PC); Cpu.PC = 0x66; Cpu.Cycles += 11;
                }
                if (irqPending && Cpu.Iff1)
                {
                    irqPending = false;   // HOLD_LINE: 받으면 내림
                    Irqs++;
                    Cpu.Halted = false;
                    Cpu.Iff1 = Cpu.Iff2 = false;
                    Push(Cpu.PC); Cpu.PC = 0x38; Cpu.Cycles += 13;
                }
                if (PcCount != null) { PcCount.TryGetValue(Cpu.PC, out int c); PcCount[Cpu.PC] = c + 1; }
                if (Cpu.Halted) { long next = BubbleSystem ? Math.Min(end, nextNmi) : end; Cpu.Cycles = Math.Max(Cpu.Cycles + 4, next); continue; }
                Cpu.Step();
            }
        }

        public void Generate(out int left, out int right)
        {
            cycleFrac += Clock / OutputRate;
            long c = (long)cycleFrac;
            cycleFrac -= c;
            RunCpu(c);
            // K005289 = 클럭마다 걸음 → 구간 평균
            sccFrac += Clock / OutputRate;
            int steps = (int)sccFrac; sccFrac -= steps;
            long acc = 0;
            for (int i = 0; i < steps; i++) acc += Scc.Step();
            double scc = steps > 0 ? (double)acc / steps : 0;
            // hoot 섞기: psgp_mix 80h · psgs_mix 5Fh · k5289_mix 100h (/ 100h)
            double s = Psg[0].Generate() * (0x80 / 256.0) + Psg[1].Generate() * (0x5F / 256.0) + scc;
            left = right = (int)Math.Clamp(s, -32768, 32767);
        }

        private static void Count(Dictionary<int, int> d, int k) { d.TryGetValue(k, out int c); d[k] = c + 1; }

        public byte Read(int a)
        {
            a &= 0xFFFF;
            if (a < 0x4000) return BubbleSystem && a >= 0x2000 ? (byte)0xFF : Rom[a];
            if (a < 0x8000) return BubbleSystem ? Shared[a - 0x4000] : a < 0x4800 ? Shared[a - 0x4000] : (byte)0xFF;
            switch (a)
            {
                case 0xE001: LatchReads++; return (byte)latch;
                case 0xE086: return PsgRead(0);
                case 0xE205: return PsgRead(1);
            }
            Count(OtherReads, a);
            return 0xFF;
        }

        private byte PsgRead(int n)
        {
            if (n == 0 && psgAddr[0] == 14) return (byte)(((Cpu.Cycles / 512) & 0x0F) | 0xD0);   // 타이머, VLM 바쁨 아님
            return (byte)Psg[n].Read(psgAddr[n]);
        }

        public void Write(int a, byte v)
        {
            a &= 0xFFFF;
            if (a >= 0x4000 && a < 0x8000) { if (BubbleSystem || a < 0x4800) Shared[a - 0x4000] = v; return; }
            if (a >= 0xA000 && a < 0xB000) { SccWrites++; Scc.Ld1(a & 0xFFF); return; }
            if (a >= 0xC000 && a < 0xD000) { SccWrites++; Scc.Ld2(a & 0xFFF); return; }
            switch (a)
            {
                case 0xE003: Scc.Tg1(); return;
                case 0xE004: Scc.Tg2(); return;
                case 0xE005: psgAddr[1] = v & 0x0F; return;
                case 0xE006: psgAddr[0] = v & 0x0F; return;
                case 0xE106: PsgWrite(0, v); return;
                case 0xE405: PsgWrite(1, v); return;
            }
            if ((a & 0xE007) == 0xE007 || (a & 0xE000) == 0xE000 && (a & 0x0007) == 0) return;   // 거르개 · 음성 (뺌)
            Count(OtherWrites, a);
        }

        private void PsgWrite(int n, int v)
        {
            PsgWrites++;
            int r = psgAddr[n];
            if (n == 1 && r == 14) { Scc.ControlA(v); return; }
            if (n == 1 && r == 15) { Scc.ControlB(v); return; }
            Psg[n].Write(r, v);
        }

        public byte In(int port) { return 0xFF; }
        public void Out(int port, byte v) { }
    }
}
