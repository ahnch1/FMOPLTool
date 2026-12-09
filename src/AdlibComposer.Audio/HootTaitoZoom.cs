using System;
using System.Collections.Generic;
using System.IO;
using AdlibComposer.Audio.Chips;
using AdlibComposer.Audio.Cpu;
using AdlibComposer.Formats;

namespace AdlibComposer.Audio;

/// <summary>
/// hoot 타이토 ZN · G-Net (driver taito, type zn · gnet): ZOOM 사운드 보드 = MN10200 (MN1020012A) + ZOOM ZSG-2 + TMS57002 (효과 DSP).
/// <para>MAME sony/taito_zm.cpp: ROM 080000h~0FFFFFh, RAM 400000h~41FFFFh, ZSG-2 800000h~8007FFh (16비트), TMS57002 C00000h (바이트), 공유 RAM E00000h~E000FFh (M66220FP 메일 박스).
/// MN10200 12.5MHz (25MHz ÷ 2, 내부 ÷ 2), ZSG-2 25MHz (표본율 ÷ 768 = 32,552Hz). 메인 CPU → 공유 RAM + IRQ0 펄스. 포트 1 = TMS57002 PLOAD · CLOAD.</para>
/// <para>TMS57002 (리버브 · 코러스)는 옮기지 않음: 계수 갱신 큐만 (빈 것 → IRQ1, MAME와 같이 거꾸로), ZSG-2 바로 출력 (2 왼쪽 · 3 오른쪽)을 그대로 냄.</para>
/// </summary>
public static class HootTaitoZoom
{
    public const int OutputRate = 44100;
    public const double CpuCycles = 25000000 / 4.0;   // 시스템 클럭 (MAME execute_clocks_to_cycles ÷ 2)
    public const double DefaultSeconds = 180, DefaultFade = 4;

    public static bool Handles(string driver, string type)
    {
        string t = (type ?? "").Trim().ToLowerInvariant();
        return string.Equals((driver ?? "").Trim(), "taito", StringComparison.OrdinalIgnoreCase) && (t == "zn" || t == "gnet");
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
        var w = new VgmWriter { Title = title, Game = e.Name, System = "Taito ZOOM (hoot)" };
        w.Wait((long)Math.Round((DefaultSeconds + DefaultFade) * VgmSong.Rate));
        var v = VgmFormat.Read(w.ToArray());
        v.FilePath = path;
        v.FadeSeconds = DefaultFade;
        v.SelfRunningName = "Taito ZOOM (MN10200 + ZSG-2)";
        Func<string, byte[]> read = name => { string f = HootArchive.FindFile(dir, name); return f != null ? File.ReadAllBytes(f) : null; };
        var pre = System.Threading.Tasks.Task.Run(() => StartMachine(e, read, code));
        int taken = 0;
        v.SelfRunning = () => new Chip(() => System.Threading.Interlocked.Exchange(ref taken, 1) == 0 ? pre.GetAwaiter().GetResult() : StartMachine(e, read, code), v.SelfRunningName);
        v.SourceFormat = "hoot taito " + e.Type + " (MN10200 + ZSG-2, 곡 코드 0x" + code.ToString("X2") + ", 길이 " + DefaultSeconds + "초 고정)";
        return v;
    }

    private static Board StartMachine(HootArchive.Entry e, Func<string, byte[]> read, int code) { var m = Boot(e, read); m.Request(code); return m; }

    public static double BootSeconds = 1.0;
    public static double Level = 1.0;

    public static Board Boot(HootArchive.Entry e, Func<string, byte[]> file)
    {
        var rom = new byte[0x80000];
        int pcmSize = (int)e.Option("pcm_size", 0x400000);
        var pcm = new byte[pcmSize];
        var missing = new List<string>();
        var un = new HashSet<string>();
        foreach (var (type, off0, text) in e.Roms)
        {
            int off = (int)Math.Max(0, off0);
            var d = file(text);
            if (d == null) { missing.Add(text); continue; }
            switch (type)
            {
                case "code": off -= 0x80000; if (off < 0) off = 0; Array.Copy(d, 0, rom, off, Math.Min(d.Length, rom.Length - off)); break;
                case "pcm": if (off < pcm.Length) Array.Copy(d, 0, pcm, off, Math.Min(d.Length, pcm.Length - off)); break;
                default: un.Add(type); break;
            }
        }
        if (string.Equals(e.Type, "gnet", StringComparison.OrdinalIgnoreCase))
        {
            // G-Net: 롬 = 16비트 플래시 덤프 (MAME intelfsh16), 파일은 워드마다 바이트가 바뀌어 있음 (pgmflash 첫 워드 E0F4 = ZN 롬 F4E0)
            Swap16(rom);
            if (SwapGnetPcm) Swap16(pcm);
        }
        var m = new Board(rom, pcm, e.Option("pcm_mix", 0x100) / 256.0 * Level);
        m.Missing.AddRange(missing);
        foreach (var u in un) m.Unsupported.Add(u);
        m.RunSeconds(BootSeconds);
        return m;
    }

    public static bool SwapGnetPcm = true;

    private static void Swap16(byte[] d) { for (int i = 0; i + 1 < d.Length; i += 2) (d[i], d[i + 1]) = (d[i + 1], d[i]); }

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
        public int ChannelCount { get { return 48; } }
        public string ChannelLabel(int ch) { return "ZSG " + (ch + 1); }
        public void Reset() { }
        public void Write(int port, int reg, int value) { }
        public void Generate(out int left, out int right)
        {
            if (!Ensure()) { left = right = 0; return; }
            m.Generate(out left, out right);
        }
        public void Skip(double seconds) { if (!Ensure()) return; long k = (long)(seconds * OutputRate); for (long i = 0; i < k; i++) m.Generate(out _, out _); }
        public int VoicesUsed { get { return 0; } }
        public void SetMute(int ch, bool mute) { if (Ensure() && ch < 48) m.Pcm.Muted[ch] = mute; }
        public void SetPitch(int ch, double ratio) { }
        public double ChannelFrequency(int ch) { return 0; }
        public float ChannelLevel(int ch) { return 0; }
        public bool ChannelActive(int ch) { return false; }
    }

    public sealed class Board : IMn10200Bus
    {
        public readonly byte[] Rom, Ram = new byte[0x20000], Shared = new byte[0x100];
        public readonly Mn10200 Cpu;
        public readonly Zsg2 Pcm;
        public readonly List<string> Missing = new List<string>();
        public readonly HashSet<string> Unsupported = new HashSet<string>();
        public readonly Dictionary<int, int> OtherReads = new Dictionary<int, int>(), OtherWrites = new Dictionary<int, int>(), SharedReads = new Dictionary<int, int>(), SharedWrites = new Dictionary<int, int>();
        public Dictionary<int, int> PcCount;
        /// <summary>진단: 켜면 명령마다 PC · 레지스터, 버스 접근을 적음 (TraceLeft개 명령까지).</summary>
        public List<string> Trace; public int TraceLeft;
        public long ZsgWrites, DspWrites, Irq0s, LastSharedRead, RequestAt;
        public byte TmsCtrl;

        private readonly double gain;
        private readonly double cyclesPerSample, pcmStep;
        private double cycleTarget, pcmPhase;
        private readonly int[] zo = new int[4];
        private int pl, pr, cl, cr;

        // TMS57002 계수 갱신 큐 (DSP 없이: ZSG-2 표본마다 하나씩 비움)
        private int dspQueue, dspIdx;
        private bool dspCval;

        public Board(byte[] rom, byte[] pcm, double gain)
        {
            Rom = rom;
            this.gain = gain;
            Pcm = new Zsg2(pcm);
            Cpu = new Mn10200(this);
            cyclesPerSample = CpuCycles / OutputRate;
            pcmStep = Pcm.SampleRate / OutputRate;
        }

        public void RunSeconds(double s) { long n = (long)(s * OutputRate); for (long i = 0; i < n; i++) Generate(out _, out _); }

        private int slot;

        /// <summary>곡 요청 (메인 CPU 흉내): 공유 RAM 80h~의 4바이트 칸 = 명령 01h · 곡 코드 · 0 · 55h (꽉 참 표시, 드라이버가 지우고 다음 칸으로) + IRQ0.
        /// (raystorm 085130h 폴링 루틴: [80h + 3 + n] == 55h이면 [80h + n] ~ [82h + n]을 읽음.)</summary>
        public void Request(int code) { Command(1, code, 0); }

        public void Command(int a, int b, int c)
        {
            int o = 0x80 + slot;
            Shared[o] = (byte)a; Shared[o + 1] = (byte)b; Shared[o + 2] = (byte)c; Shared[o + 3] = 0x55;
            slot = (slot + 4) & 0x7F;
            RequestAt = Cpu.Cycles;
            Irq0();
        }

        /// <summary>메인 CPU의 사운드 IRQ (MAME sound_irq_w: 걸었다 바로 풂).</summary>
        public void Irq0() { Cpu.SetInput(0, true); Cpu.SetInput(0, false); Irq0s++; }

        public void Generate(out int left, out int right)
        {
            cycleTarget += cyclesPerSample;
            if (PcCount == null && (Trace == null || TraceLeft <= 0)) Cpu.RunUntil((long)cycleTarget);
            else
                while (Cpu.Cycles < (long)cycleTarget)
                {
                    int pc = (int)Cpu.PC;
                    if (PcCount != null) { PcCount.TryGetValue(pc, out int k); PcCount[pc] = k + 1; }
                    if (Trace != null && TraceLeft > 0) { TraceLeft--; Trace.Add(pc.ToString("X6") + " d " + Cpu.D(0).ToString("X6") + " " + Cpu.D(1).ToString("X6") + " " + Cpu.D(2).ToString("X6") + " " + Cpu.D(3).ToString("X6") + " a " + Cpu.A(0).ToString("X6") + " " + Cpu.A(1).ToString("X6") + " " + Cpu.A(2).ToString("X6") + " " + Cpu.A(3).ToString("X6") + " psw " + Cpu.Psw.ToString("X4")); }
                    Cpu.RunUntil(Cpu.Cycles + 1);
                }
            pcmPhase += pcmStep;
            while (pcmPhase >= 1)
            {
                pcmPhase -= 1; pl = cl; pr = cr;
                Pcm.Generate(zo); cl = zo[2]; cr = zo[3];
                if (dspQueue > 0 && --dspQueue == 0) Cpu.SetInput(1, false);
            }
            double t = Math.Min(1, pcmPhase / pcmStep);
            left = (int)Math.Clamp((pl + (cl - pl) * t) * gain, -32768, 32767);
            right = (int)Math.Clamp((pr + (cr - pr) * t) * gain, -32768, 32767);
        }

        private static void Count(Dictionary<int, int> d, int k) { d.TryGetValue(k, out int n); d[k] = n + 1; }

        // ----- 버스 -----
        public byte Read8(uint a)
        {
            if (Trace != null && TraceLeft > 0 && (a < 0x080000 || a >= 0x100000)) Trace.Add("   r " + a.ToString("X6"));
            if (a >= 0x080000 && a < 0x100000) return Rom[a - 0x080000];
            if (a >= 0x400000 && a < 0x420000) return Ram[a - 0x400000];
            if (a >= 0xE00000 && a < 0xE00100) { Count(SharedReads, (int)(a & 0xFF)); LastSharedRead = Cpu.Cycles; return Shared[a & 0xFF]; }
            if (a >= 0x800000 && a < 0x800800) { ushort w = Pcm.Read((int)((a - 0x800000) >> 1)); return (byte)((a & 1) != 0 ? w >> 8 : w); }
            if (a == 0xC00000) return 0xFF;
            Count(OtherReads, (int)a);
            return 0xFF;
        }

        public ushort Read16(uint a)
        {
            if (a >= 0x800000 && a < 0x800800) return Pcm.Read((int)((a - 0x800000) >> 1));
            return (ushort)(Read8(a) | Read8(a + 1) << 8);
        }

        public void Write8(uint a, byte v)
        {
            if (Trace != null && TraceLeft > 0) Trace.Add("   w " + a.ToString("X6") + " = " + v.ToString("X2"));
            if (a >= 0x400000 && a < 0x420000) { Ram[a - 0x400000] = v; return; }
            if (a >= 0xE00000 && a < 0xE00100) { Count(SharedWrites, (int)(a & 0xFF)); Shared[a & 0xFF] = v; return; }
            if (a == 0xC00000) { DspWrite(v); return; }
            if (a >= 0x800000 && a < 0x800800) { Count(OtherWrites, (int)a); return; }   // ZSG-2는 16비트만 (MAME도 버림)
            Count(OtherWrites, (int)a);
        }

        public void Write16(uint a, ushort v)
        {
            if (a >= 0x800000 && a < 0x800800) { ZsgWrites++; Pcm.Write((int)((a - 0x800000) >> 1), v); return; }
            Write8(a, (byte)v); Write8(a + 1, (byte)(v >> 8));
        }

        public byte PortIn(int port) => port == 1 ? TmsCtrl : (byte)0xFF;

        public void PortOut(int port, byte value)
        {
            if (port == 1) { TmsCtrl = value; if ((value & 2) == 0) { dspCval = false; dspIdx = 0; } }
        }

        private void DspWrite(byte v)
        {
            DspWrites++;
            bool pload = (TmsCtrl & 1) != 0, cload = (TmsCtrl & 2) != 0;
            if (cload && !pload)
            {
                if (!dspCval) { dspCval = true; dspIdx = 0; return; }
                if (++dspIdx >= 4)
                {
                    dspCval = false; dspIdx = 1;
                    if (dspQueue++ == 0) Cpu.SetInput(1, true);   // 큐 안 빔 → IRQ1 (MAME: empty 거꾸로)
                }
            }
            else if (!cload && !pload) { dspIdx = 0; dspCval = false; }
        }

        public string Info()
        {
            return "PC " + Cpu.PC.ToString("X6") + " illegal " + Cpu.Illegals + " irq " + string.Join(" ", Taken()) + " zsg w " + ZsgWrites + " keyons " + Pcm.KeyOns + " active " + Pcm.Active
                + " dsp w " + DspWrites + " icr " + Cpu.IrqState() + " irq0s " + Irq0s + " shared read at " + LastSharedRead + " request at " + RequestAt + " timers " + string.Join(",", Cpu.TimerFires);
        }

        private IEnumerable<string> Taken() { for (int g = 0; g < Cpu.Taken.Length; g++) if (Cpu.Taken[g] > 0) yield return g + ":" + Cpu.Taken[g]; }
    }
}
