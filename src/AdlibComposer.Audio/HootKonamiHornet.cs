using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AdlibComposer.Audio.Chips;
using AdlibComposer.Audio.Cpu;
using AdlibComposer.Formats;

namespace AdlibComposer.Audio;

/// <summary>
/// hoot 코나미 Hornet (driver konami, type hornet) · GTI Club (type gticlub): RF5C400 사운드 보드 (MAME hornet.cpp · gticlub.cpp sound_memmap).
/// <para>기계: 68000 16MHz, 프로그램 ROM 000000h~07FFFFh (낱말마다 바이트가 바뀜, MAME LOAD16_WORD_SWAP),
/// Hornet: 작업 RAM 100000h~10FFFFh · RF5C400 200000h~200FFFh, GTI Club: 작업 RAM 200000h~20FFFFh · RF5C400 400000h~400FFFh,
/// K056800 (호스트 ↔ 사운드 래치) 300000h~30001Fh 홀수 바이트, 타이머 켬 500000h (bit0 = 0이면 켬) · 타이머 받음 600000h.
/// 인터럽트: IRQ1 = 타이머 344.5Hz (44100 / 128), IRQ2 = K056800 (호스트가 레지스터 7에 쓸 때, 사운드 쪽 레지스터 4 bit0으로 켬 · 받음).</para>
/// <para>곡 요청: hoot 코드 32비트를 K056800 레지스터 0~3에 위 바이트부터 넣고 레지스터 7로 인터럽트 (<see cref="Machine.Request"/>).
/// 사운드 프로그램의 IRQ2 처리가 네 바이트를 큐에 넣는다 (첫 바이트 FFh · FCh는 특수 명령).</para>
/// </summary>
public static class HootKonamiHornet
{
    public const double CpuClock = 16000000, ChipClock = 16934400;
    public const double DefaultSeconds = 180, DefaultFade = 4, BootSeconds = 1, MaxBootSeconds = 8;

    public static bool Handles(string driver, string type)
    {
        if (!string.Equals((driver ?? "").Trim(), "konami", StringComparison.OrdinalIgnoreCase)) return false;
        string t = (type ?? "").Trim().ToLowerInvariant();
        return t == "hornet" || t == "gticlub";
    }

    /// <summary>"항목.hoot::n" → 곡 (길이만 든 VGM + 스스로 도는 RF5C400 보드).</summary>
    public static VgmSong Load(string path)
    {
        string file = ChipSongs.FilePart(path);
        NezM3u.SplitTrack(path, out int n);
        var e = HootArchive.Load(file);
        if (e.Titles.Count == 0) throw new InvalidDataException("hoot 항목에 곡 목록(titlelist)이 없습니다.");
        n = Math.Max(0, Math.Min(n, e.Titles.Count - 1));
        var (code, title) = e.Titles[n];
        string dir = Path.GetDirectoryName(Path.GetFullPath(file));
        bool gti = IsGtiClub(e.Type);
        var w = new VgmWriter { Title = title, Game = e.Name, System = (gti ? "Konami GTI Club" : "Konami Hornet") + " (hoot)" };
        w.Wait((long)Math.Round((DefaultSeconds + DefaultFade) * VgmSong.Rate));
        var v = VgmFormat.Read(w.ToArray());
        v.FilePath = path;
        v.FadeSeconds = DefaultFade;
        v.SelfRunningName = (gti ? "Konami GTI Club" : "Konami Hornet") + " (RF5C400)";
        Func<string, byte[]> read = name => { string f = HootArchive.FindFile(dir, name); return f != null ? File.ReadAllBytes(f) : null; };
        var pre = System.Threading.Tasks.Task.Run(() => StartMachine(e, read, code));
        int taken = 0;
        int mix = e.Option("pcm_mix", 0x100);
        v.SelfRunning = () => new Chip(() => System.Threading.Interlocked.Exchange(ref taken, 1) == 0 ? pre.GetAwaiter().GetResult() : StartMachine(e, read, code), gti, mix);
        v.SourceFormat = "hoot konami " + e.Type + " (68000 + RF5C400, 곡 코드 0x" + code.ToString("X8") + ", 길이 " + DefaultSeconds + "초 고정)";
        return v;
    }

    private static bool IsGtiClub(string type) { return string.Equals((type ?? "").Trim(), "gticlub", StringComparison.OrdinalIgnoreCase); }

    private static Machine StartMachine(HootArchive.Entry e, Func<string, byte[]> read, int code) { var m = Boot(e, read); m.Request(code); return m; }

    /// <summary>스스로 도는 칩: 기계를 출력 표본마다 돌린다. 채널 = RF5C400 32개.</summary>
    public sealed class Chip : ISoundChip, ISelfRunningChip
    {
        private readonly Func<Machine> boot;
        private readonly bool gti;
        private readonly int mix;
        private Machine m;
        private bool failed;
        /// <param name="mix">hoot pcm_mix (100h = 1배).</param>
        public Chip(Func<Machine> boot, bool gti, int mix = 0x100) { this.boot = boot; this.gti = gti; this.mix = mix > 0 ? mix : 0x100; }
        public Machine Machine { get { return m; } }
        private bool Ensure()
        {
            if (m != null) return true;
            if (failed) return false;
            try { m = boot(); return true; } catch (Exception) { failed = true; return false; }
        }
        public string Name { get { return (gti ? "Konami GTI Club" : "Konami Hornet") + " (68000 + RF5C400)"; } }
        public int NativeRate { get { return 44100; } }
        public int ChannelCount { get { return 32; } }
        public string ChannelLabel(int ch) { return "PCM" + (ch + 1); }
        public void Reset() { }
        public void Write(int port, int reg, int value) { }
        public void Generate(out int left, out int right)
        {
            if (!Ensure()) { left = right = 0; return; }
            m.Generate(out left, out right);
            left = Math.Clamp(left * mix >> 8, -32768, 32767); right = Math.Clamp(right * mix >> 8, -32768, 32767);
        }
        public void Skip(double seconds) { if (!Ensure()) return; long n = (long)(seconds * NativeRate); for (long i = 0; i < n; i++) m.Generate(out _, out _); }
        public int VoicesUsed { get { return m == null ? 0 : m.Pcm.SlotsUsed; } }
        public void SetMute(int ch, bool mute) { if (Ensure() && ch >= 0 && ch < 32) m.Pcm.Muted[ch] = mute; }
        public void SetPitch(int ch, double ratio) { }
        public double ChannelFrequency(int ch) { return m != null ? m.Pcm.SlotFrequency(ch) : 0; }
        public float ChannelLevel(int ch) { return m != null ? m.Pcm.SlotLevel(ch) : 0; }
        public bool ChannelActive(int ch) { return m != null && m.Pcm.SlotActive(ch); }
    }

    /// <summary>낱말마다 바이트 바꿈 (MAME LOAD16_WORD_SWAP).</summary>
    private static void CopySwapped(byte[] src, byte[] dst, long off)
    {
        for (long i = 0; i + 1 < src.Length && off + i + 1 < dst.Length; i += 2) { dst[off + i] = src[i + 1]; dst[off + i + 1] = src[i]; }
    }

    public static Machine Boot(HootArchive.Entry e, Func<string, byte[]> file)
    {
        var m = new Machine(IsGtiClub(e.Type));
        var pcm = new List<(long off, byte[] data)>();
        foreach (var (type, off, text) in e.Roms)
        {
            var d = file(text);
            if (d == null) { m.Missing.Add(text); continue; }
            switch (type)
            {
                case "code": CopySwapped(d, m.Rom, off); break;
                case "pcm": pcm.Add((off, d)); break;
                default: m.Unsupported.Add(type); break;
            }
        }
        long size = pcm.Count == 0 ? 0 : pcm.Max(p => p.off + p.data.Length);
        size = Math.Max(size, e.Option("pcm_size", 0));
        long pow = 0x200000; while (pow < size) pow <<= 1;
        var samples = new byte[pow];
        foreach (var (off, d) in pcm) Array.Copy(d, 0, samples, off, Math.Min(d.Length, samples.Length - off));
        m.Pcm.Rom = samples;
        m.Reset();
        // 사운드 프로그램이 K056800 인터럽트를 켤 때까지 + 적어도 BootSeconds (켜기 전에 보낸 요청은 MAME처럼 사라진다)
        double t = 0;
        while (t < MaxBootSeconds && !m.HostIrqEnabled) { m.RunSeconds(0.05); t += 0.05; }
        if (t < BootSeconds) { m.RunSeconds(BootSeconds - t); t = BootSeconds; }
        m.BootTime = t;
        return m;
    }

    public sealed class Machine : IM68kBus
    {
        public readonly byte[] Rom = new byte[0x80000];
        public readonly byte[] Ram = new byte[0x10000];
        public readonly M68000 Cpu;
        public readonly Rf5c400 Pcm;
        public readonly bool GtiClub;
        private readonly int ramBase, pcmBase;
        /// <summary>진단: 부팅에 쓴 시간 (초).</summary>
        public double BootTime;
        public readonly List<string> Missing = new List<string>();
        public readonly HashSet<string> Unsupported = new HashSet<string>();
        /// <summary>진단: 그 밖 주소 읽기 · 쓰기 횟수, 래치를 읽은 PC.</summary>
        public readonly Dictionary<int, int> OtherReads = new Dictionary<int, int>(), OtherWrites = new Dictionary<int, int>(), LatchReadPcs = new Dictionary<int, int>();
        public Dictionary<int, int> PcCount;
        public long KeyOns, HostIrqs, TimerIrqs;

        // K056800
        private readonly byte[] hostToSound = new byte[4], soundToHost = new byte[2];
        private bool intEnabled, intPending;
        public bool HostIrqEnabled { get { return intEnabled; } }
        public int SoundToHost(int r) { return soundToHost[r & 1]; }

        // 타이머
        private bool timerEnabled, timerLine;
        private int timerCount;
        private double cycleFrac;

        public Machine(bool gtiClub)
        {
            GtiClub = gtiClub;
            ramBase = gtiClub ? 0x200000 : 0x100000;
            pcmBase = gtiClub ? 0x400000 : 0x200000;
            Cpu = new M68000(this);
            Pcm = new Rf5c400(ChipClock);
        }

        public void Reset() { Cpu.Reset(); }

        // ------------------------------------------------------------ 메인 CPU 쪽 (hoot)

        /// <summary>K056800 호스트 쪽 쓰기 (레지스터 0~3 = 래치, 7 = 사운드 인터럽트).</summary>
        public void HostWrite(int r, int value)
        {
            r &= 7;
            if (r < 4) hostToSound[r] = (byte)value;
            else if (r == 7 && intEnabled) { intPending = true; HostIrqs++; }
        }

        /// <summary>hoot 곡 코드 요청: 32비트를 레지스터 0~3에 위 바이트부터, 그리고 인터럽트.</summary>
        public void Request(int code)
        {
            HostWrite(0, (code >> 24) & 0xFF);
            HostWrite(1, (code >> 16) & 0xFF);
            HostWrite(2, (code >> 8) & 0xFF);
            HostWrite(3, code & 0xFF);
            HostWrite(7, 0);
        }

        // ------------------------------------------------------------ 버스

        private static void Count(Dictionary<int, int> d, int k) { d.TryGetValue(k, out int c); d[k] = c + 1; }

        private byte LatchRead(int a)
        {
            if ((a & 1) == 0) return 0;
            int r = ((a - 0x300000) >> 1) & 7;
            Count(LatchReadPcs, (int)Cpu.PC);
            return r < 4 ? hostToSound[r] : (byte)0;
        }

        private void LatchWrite(int a, int value)
        {
            if ((a & 1) == 0) return;
            int r = ((a - 0x300000) >> 1) & 7;
            if (r < 2) soundToHost[r] = (byte)value;
            else if (r == 4)
            {
                intEnabled = (value & 1) != 0;
                if (!intEnabled) intPending = false;
            }
        }

        public byte Read8(uint addr)
        {
            int a = (int)(addr & 0xFFFFFF);
            if (a < 0x80000) return Rom[a];
            if (a >= ramBase && a < ramBase + 0x10000) return Ram[a - ramBase];
            if (a >= pcmBase && a < pcmBase + 0x1000) { int w = Pcm.Read((a - pcmBase) >> 1); return (byte)((a & 1) == 0 ? w >> 8 : w); }
            if (a >= 0x300000 && a < 0x300020) return LatchRead(a);
            if (a >= 0x500000 && a < 0x600002) return 0;
            Count(OtherReads, a);
            return 0xFF;
        }

        public ushort Read16(uint addr)
        {
            int a = (int)(addr & 0xFFFFFE);
            if (a >= pcmBase && a < pcmBase + 0x1000) return (ushort)Pcm.Read((a - pcmBase) >> 1);
            return (ushort)((Read8((uint)a) << 8) | Read8((uint)a + 1));
        }

        public void Write8(uint addr, byte value)
        {
            int a = (int)(addr & 0xFFFFFF);
            if (a >= ramBase && a < ramBase + 0x10000) { Ram[a - ramBase] = value; return; }
            // RF5C400은 mem_mask를 보지 않는다: 바이트 쓰기 = 그 바이트 자리에 놓인 낱말 (다른 반은 0)
            if (a >= pcmBase && a < pcmBase + 0x1000) { Pcm.Write((a - pcmBase) >> 1, (a & 1) == 0 ? value << 8 : value); return; }
            if (a >= 0x300000 && a < 0x300020) { LatchWrite(a, value); return; }
            if (a == 0x500000 || a == 0x500001) { if ((a & 1) != 0) timerEnabled = (value & 1) == 0; return; }
            if (a == 0x600000 || a == 0x600001) { timerLine = false; return; }
            if (!GtiClub && ((a & 0xFFFFF0) == 0x480000 || (a & 0xFFFFF0) == 0x4C0000)) return;   // MAME nopw (480000h · 4C0000h, gradius4는 480003h~480007h에도 바이트로 쓴다)
            if (a < 0x80000) return;
            Count(OtherWrites, a);
        }

        public void Write16(uint addr, ushort value)
        {
            int a = (int)(addr & 0xFFFFFE);
            if (a >= pcmBase && a < pcmBase + 0x1000)
            {
                int o = (a - pcmBase) >> 1;
                if (o == 1 && (value & 0x60) == 0x60) KeyOns++;
                Pcm.Write(o, value);
                return;
            }
            if (a == 0x500000) { timerEnabled = (value & 1) == 0; return; }
            if (a == 0x600000) { timerLine = false; return; }
            Write8((uint)a, (byte)(value >> 8));
            Write8((uint)a + 1, (byte)value);
        }

        public int Acknowledge(int level) { return -1; }

        // ------------------------------------------------------------ 돌리기

        private void RunCpu(long cycles)
        {
            long end = Cpu.Cycles + cycles;
            while (Cpu.Cycles < end)
            {
                Cpu.IrqLevel = intPending && intEnabled ? 2 : timerLine ? 1 : 0;
                if (PcCount != null) { int k = (int)(Cpu.PC & 0xFFFFFF); PcCount.TryGetValue(k, out int pc); PcCount[k] = pc + 1; }
                Cpu.Step();
            }
        }

        public void RunSeconds(double s) { long n = (long)(s * 44100); for (long i = 0; i < n; i++) Generate(out _, out _); }

        /// <summary>출력 표본 하나 (44.1kHz = RF5C400 표본율): CPU 362.8클럭, 128표본마다 타이머 IRQ1.</summary>
        public void Generate(out int left, out int right)
        {
            if (++timerCount >= 128)
            {
                timerCount = 0;
                if (timerEnabled) { timerLine = true; TimerIrqs++; }
            }
            cycleFrac += CpuClock / 44100;
            long c = (long)cycleFrac;
            cycleFrac -= c;
            RunCpu(c);
            Pcm.Step(out left, out right);
        }
    }
}
