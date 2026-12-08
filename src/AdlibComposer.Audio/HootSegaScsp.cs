using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AdlibComposer.Audio.Chips;
using AdlibComposer.Audio.Cpu;
using AdlibComposer.Formats;

namespace AdlibComposer.Audio;

/// <summary>
/// hoot 세가 Model 2A · 2B · 2C (driver sega, type model2a) · Model 3 (type model3): SCSP 사운드 보드 (MAME model2.cpp model2_snd · model3.cpp model3_snd).
/// <para>기계: 68000 11.2896MHz (SCSP 클럭 / 2), 사운드 RAM 000000h~07FFFFh (= SCSP #1 메모리), SCSP #1 레지스터 100000h~100FFFh,
/// (Model 3: RAM #2 200000h~27FFFFh = SCSP #2 메모리, SCSP #2 레지스터 300000h~300FFFh), 제어 400000h (Model 3: bit4 = 표본 뱅크),
/// 프로그램 ROM 600000h~67FFFFh (리셋 때 처음 16바이트를 RAM 0으로), 표본 ROM 800000h~FFFFFFh (Model 3은 8MB 뱅크 둘).
/// 인터럽트 = SCSP #1 (SCILV로 고른 수준, 자동 벡터). ROM 파일은 낱말마다 바이트가 바뀌어 있다 (MAME LOAD16_WORD_SWAP).</para>
/// <para>곡 요청: 메인 CPU → UART (31250bps) → SCSP #1 MIDI 입력. 사운드 프로그램이 MIBUF를 읽어 명령으로 나눈다 (<see cref="Machine.Request"/>).</para>
/// </summary>
public static class HootSegaScsp
{
    public const double CpuClock = 45158400 / 4.0, ChipClock = 45158400 / 2.0;
    public const double DefaultSeconds = 180, DefaultFade = 4, BootSeconds = 4, MaxBootSeconds = 8;
    /// <summary>재생기로 낼 때 곱 (SCSP 출력은 MAME처럼 작다: 게임 첫 곡 최고값이 대개 0.05~0.25).</summary>
    public const int OutputGain = 2;

    public static bool Handles(string driver, string type)
    {
        if (!string.Equals((driver ?? "").Trim(), "sega", StringComparison.OrdinalIgnoreCase)) return false;
        string t = (type ?? "").Trim().ToLowerInvariant();
        return t == "model2a" || t == "model3";
    }

    /// <summary>"항목.hoot::n" → 곡 (길이만 든 VGM + 스스로 도는 SCSP 보드).</summary>
    public static VgmSong Load(string path)
    {
        string file = ChipSongs.FilePart(path);
        NezM3u.SplitTrack(path, out int n);
        var e = HootArchive.Load(file);
        if (e.Titles.Count == 0) throw new InvalidDataException("hoot 항목에 곡 목록(titlelist)이 없습니다.");
        n = Math.Max(0, Math.Min(n, e.Titles.Count - 1));
        var (code, title) = e.Titles[n];
        string dir = Path.GetDirectoryName(Path.GetFullPath(file));
        bool m3 = string.Equals(e.Type, "model3", StringComparison.OrdinalIgnoreCase);
        var w = new VgmWriter { Title = title, Game = e.Name, System = (m3 ? "Sega Model 3" : "Sega Model 2") + " (hoot)" };
        w.Wait((long)Math.Round((DefaultSeconds + DefaultFade) * VgmSong.Rate));
        var v = VgmFormat.Read(w.ToArray());
        v.FilePath = path;
        v.FadeSeconds = DefaultFade;
        v.SelfRunningName = m3 ? "Sega Model 3 (SCSP × 2)" : "Sega Model 2 (SCSP)";
        Func<string, byte[]> read = name => { string f = HootArchive.FindFile(dir, name); return f != null ? File.ReadAllBytes(f) : null; };
        var pre = System.Threading.Tasks.Task.Run(() => StartMachine(e, read, code));
        int taken = 0;
        v.SelfRunning = () => new Chip(() => System.Threading.Interlocked.Exchange(ref taken, 1) == 0 ? pre.GetAwaiter().GetResult() : StartMachine(e, read, code), m3);
        v.SourceFormat = "hoot sega " + e.Type + " (68000 + SCSP" + (m3 ? " × 2" : "") + ", 곡 코드 0x" + code.ToString("X2") + ", 길이 " + DefaultSeconds + "초 고정)";
        return v;
    }

    private static Machine StartMachine(HootArchive.Entry e, Func<string, byte[]> read, int code) { var m = Boot(e, read); m.Request(code); return m; }

    /// <summary>스스로 도는 칩: 기계를 출력 표본마다 돌린다. 채널 = SCSP 슬롯 32개 (Model 3은 64개).</summary>
    public sealed class Chip : ISoundChip, ISelfRunningChip
    {
        private readonly Func<Machine> boot;
        private readonly bool two;
        private Machine m;
        private bool failed;
        public Chip(Func<Machine> boot, bool two) { this.boot = boot; this.two = two; }
        public Machine Machine { get { return m; } }
        private bool Ensure()
        {
            if (m != null) return true;
            if (failed) return false;
            try { m = boot(); return true; } catch (Exception) { failed = true; return false; }
        }
        public string Name { get { return two ? "Sega Model 3 (68000 + SCSP × 2)" : "Sega Model 2 (68000 + SCSP)"; } }
        public int NativeRate { get { return 44100; } }
        public int ChannelCount { get { return two ? 64 : 32; } }
        public string ChannelLabel(int ch) { return two ? (ch < 32 ? "A" : "B") + (ch % 32 + 1) : "S" + (ch + 1); }
        public void Reset() { }
        public void Write(int port, int reg, int value) { }
        public void Generate(out int left, out int right)
        {
            if (!Ensure()) { left = right = 0; return; }
            m.Generate(out left, out right);
            left = Math.Clamp(left * OutputGain, -32768, 32767); right = Math.Clamp(right * OutputGain, -32768, 32767);
        }
        public void Skip(double seconds) { if (!Ensure()) return; long n = (long)(seconds * NativeRate); for (long i = 0; i < n; i++) m.Generate(out _, out _); }
        public int VoicesUsed { get { return m == null ? 0 : m.Scsp1.SlotsUsed | (m.Scsp2 != null ? m.Scsp2.SlotsUsed : 0); } }
        private Scsp ChipOf(int ch) { return m == null ? null : ch < 32 ? m.Scsp1 : m.Scsp2; }
        public void SetMute(int ch, bool mute) { if (Ensure() && ch >= 0 && ch < ChannelCount) { var s = ChipOf(ch); if (s != null) s.Muted[ch & 31] = mute; } }
        public void SetPitch(int ch, double ratio) { }
        public double ChannelFrequency(int ch) { var s = ChipOf(ch); return s != null ? s.SlotFrequency(ch & 31) : 0; }
        public float ChannelLevel(int ch) { var s = ChipOf(ch); return s != null ? s.SlotLevel(ch & 31) : 0; }
        public bool ChannelActive(int ch) { var s = ChipOf(ch); return s != null && s.SlotActive(ch & 31); }
    }

    /// <summary>낱말마다 바이트 바꿈 (MAME LOAD16_WORD_SWAP).</summary>
    private static void CopySwapped(byte[] src, byte[] dst, long off)
    {
        for (long i = 0; i + 1 < src.Length && off + i + 1 < dst.Length; i += 2) { dst[off + i] = src[i + 1]; dst[off + i + 1] = src[i]; }
    }

    public static Machine Boot(HootArchive.Entry e, Func<string, byte[]> file)
    {
        bool m3 = string.Equals(e.Type, "model3", StringComparison.OrdinalIgnoreCase);
        var m = new Machine(m3);
        var pcm = new List<(long off, byte[] data)>();
        foreach (var (type, off, text) in e.Roms)
        {
            var d = file(text);
            if (d == null) { m.Missing.Add(text); continue; }
            switch (type)
            {
                case "code": CopySwapped(d, m.Rom, 0); break;
                case "pcm": pcm.Add((off, d)); break;
                default: m.Unsupported.Add(type); break;
            }
        }
        long size = pcm.Count == 0 ? 0 : pcm.Max(p => p.off + p.data.Length);
        size = Math.Max(size, e.Option("pcm_size", 0));
        long pow = 0x800000; while (pow < size) pow += 0x800000;
        m.Samples = new byte[pow];
        foreach (var (off, d) in pcm) CopySwapped(d, m.Samples, off);
        m.Reset();
        // 초기화 끝까지: 드라이버는 SCIEB에 MIDI 인터럽트를 켜고 MIBUF를 비운 뒤에도 전원 지연 고리를 돌고 명령 큐를 다시 비운다
        // (manxtt는 시작에서 약 3.6초) — 그 뒤에 보낸 명령만 산다. 그래서 MIDI 인터럽트가 켜질 때까지 + 적어도 BootSeconds.
        double t = 0;
        while (t < MaxBootSeconds && (m.Scsp1.InterruptEnable & 0x08) == 0) { m.RunSeconds(0.05); t += 0.05; }
        if (t < BootSeconds) { m.RunSeconds(BootSeconds - t); t = BootSeconds; }
        m.BootTime = t;
        return m;
    }

    public sealed class Machine : IM68kBus
    {
        public readonly byte[] Rom = new byte[0x80000];
        public byte[] Samples = new byte[0x800000];
        public readonly M68000 Cpu;
        public readonly Scsp Scsp1, Scsp2;
        public readonly bool Model3;
        public int Bank;
        /// <summary>진단: 부팅에 쓴 시간 (초).</summary>
        public double BootTime;
        public readonly List<string> Missing = new List<string>();
        public readonly HashSet<string> Unsupported = new HashSet<string>();
        /// <summary>진단: 그 밖 주소 읽기 · 쓰기 횟수, MIBUF를 읽은 PC, 보낸 MIDI 출력.</summary>
        public readonly Dictionary<int, int> OtherReads = new Dictionary<int, int>(), OtherWrites = new Dictionary<int, int>(), MidiReadPcs = new Dictionary<int, int>(), DspWritePcs = new Dictionary<int, int>();
        public readonly List<int> MidiOutBytes = new List<int>();
        public Dictionary<int, int> PcCount;
        public long KeyOns;

        private readonly Queue<int> midiQueue = new Queue<int>();
        private long nextMidi;
        private const long MidiByteCycles = (long)(CpuClock * 10 / 31250);

        public Machine(bool model3)
        {
            Model3 = model3;
            Cpu = new M68000(this);
            Scsp1 = new Scsp(ChipClock);
            Scsp1.MidiOut = b => { if (MidiOutBytes.Count < 4096) MidiOutBytes.Add(b); };
            if (model3) Scsp2 = new Scsp(ChipClock);
        }

        public void Reset()
        {
            Array.Copy(Rom, 0, Scsp1.Ram, 0, 16);
            Cpu.Reset();
        }

        // ------------------------------------------------------------ 메인 CPU 쪽 (hoot)

        /// <summary>MIDI 바이트들을 UART로 보낸다 (한 바이트 = 10비트 / 31250bps).</summary>
        public void SendMidi(params int[] bytes) { foreach (int b in bytes) midiQueue.Enqueue(b & 0xFF); }

        /// <summary>
        /// hoot 곡 코드 요청: MIDI [A0h][뱅크][곡]. 세가 SCSP 드라이버는 Ax (폴리 압력)를 소리 명령으로 받아 뱅크 표 (10h = BGM, 그 위 = 효과음 · 목소리)에서 곡을 찾는다.
        /// hoot 코드의 위 바이트 = 뱅크 (10h 이상이면 그대로 — pltkids · vf2의 1000h~, 아래면 10h를 더함 — gunblade · harley · lemans24의 1xxh), 아래 바이트 = 곡.
        /// </summary>
        public void Request(int code)
        {
            int hi = (code >> 8) & 0xFF;
            int bank = hi >= 0x10 ? hi : 0x10 + hi;
            SendMidi(0xA0, bank & 0x7F, code & 0x7F);
        }

        // ------------------------------------------------------------ 버스

        private static void Count(Dictionary<int, int> d, int k) { d.TryGetValue(k, out int c); d[k] = c + 1; }

        private int SampleByte(int a)
        {
            long o = (long)(a - 0x800000);
            if (Model3) o += (long)Bank * 0x800000;
            o %= Samples.Length;
            return Samples[o];
        }

        private Scsp RegsOf(int a, out int off)
        {
            if (a >= 0x100000 && a < 0x101000) { off = a - 0x100000; return Scsp1; }
            if (Scsp2 != null && a >= 0x300000 && a < 0x301000) { off = a - 0x300000; return Scsp2; }
            off = 0; return null;
        }

        public byte Read8(uint addr)
        {
            int a = (int)(addr & 0xFFFFFF);
            if (a < 0x80000) return Scsp1.Ram[a];
            if (Scsp2 != null && a >= 0x200000 && a < 0x280000) return Scsp2.Ram[a - 0x200000];
            if (a >= 0x600000 && a < 0x680000) return Rom[a - 0x600000];
            if (a >= 0x800000) return (byte)SampleByte(a);
            var s = RegsOf(a, out int o);
            if (s != null)
            {
                if (s == Scsp1 && (o & 0xFFE) == 0x404 && (a & 1) != 0) Count(MidiReadPcs, (int)Cpu.PC);
                int w = s.Read(o, (a & 1) == 0 ? 0xFF00 : 0x00FF);
                return (byte)((a & 1) == 0 ? w >> 8 : w);
            }
            Count(OtherReads, a);
            return 0xFF;
        }

        public ushort Read16(uint addr)
        {
            int a = (int)(addr & 0xFFFFFE);
            var s = RegsOf(a, out int o);
            if (s != null)
            {
                if (s == Scsp1 && (o & 0xFFE) == 0x404) Count(MidiReadPcs, (int)Cpu.PC);
                return (ushort)s.Read(o, 0xFFFF);
            }
            return (ushort)((Read8((uint)a) << 8) | Read8((uint)a + 1));
        }

        public void Write8(uint addr, byte value)
        {
            int a = (int)(addr & 0xFFFFFF);
            if (a < 0x80000) { Scsp1.Ram[a] = value; return; }
            if (Scsp2 != null && a >= 0x200000 && a < 0x280000) { Scsp2.Ram[a - 0x200000] = value; return; }
            var s = RegsOf(a, out int o);
            if (s != null) { if (o >= 0x700 && o < 0xC00) Count(DspWritePcs, (int)Cpu.PC); s.Write(o, (a & 1) == 0 ? value << 8 : value, (a & 1) == 0 ? 0xFF00 : 0x00FF); return; }
            if (a >= 0x400000 && a < 0x400002) { if (Model3 && (a & 1) != 0) Bank = (value >> 4) & 1; return; }
            if (a >= 0x600000) return;
            Count(OtherWrites, a);
        }

        public void Write16(uint addr, ushort value)
        {
            int a = (int)(addr & 0xFFFFFE);
            var s = RegsOf(a, out int o);
            if (s != null) { if (o >= 0x700 && o < 0xC00) Count(DspWritePcs, (int)Cpu.PC); s.Write(o, value, 0xFFFF); return; }
            Write8((uint)a, (byte)(value >> 8));
            Write8((uint)a + 1, (byte)value);
        }

        public int Acknowledge(int level) { return -1; }

        // ------------------------------------------------------------ 돌리기

        private static int Highest(int lines) { for (int l = 7; l > 0; l--) if ((lines & (1 << l)) != 0) return l; return 0; }

        /// <summary>CPU를 cycles만큼 (칩 표본도 같이 돌려 타이머가 간다).</summary>
        private void RunCpu(long cycles)
        {
            long end = Cpu.Cycles + cycles;
            while (Cpu.Cycles < end)
            {
                if (midiQueue.Count > 0 && Cpu.Cycles >= nextMidi && Scsp1.MidiInCount < 31)
                {
                    Scsp1.MidiIn(midiQueue.Dequeue());
                    nextMidi = Cpu.Cycles + MidiByteCycles;
                }
                Cpu.IrqLevel = Highest(Scsp1.IrqLines);
                if (PcCount != null) { int k = (int)(Cpu.PC & 0xFFFFFF); PcCount.TryGetValue(k, out int pc); PcCount[k] = pc + 1; }
                Cpu.Step();
            }
        }

        public void RunSeconds(double s) { long n = (long)(s * 44100); for (long i = 0; i < n; i++) Generate(out _, out _); }

        /// <summary>출력 표본 하나 (44.1kHz = SCSP 표본율): CPU 256클럭 + SCSP (둘이면 더함).</summary>
        public void Generate(out int left, out int right)
        {
            RunCpu((long)(CpuClock / 44100));
            Scsp1.Step(out left, out right);
            if (Scsp2 != null) { Scsp2.Step(out int l2, out int r2); left += l2; right += r2; }
        }
    }
}
