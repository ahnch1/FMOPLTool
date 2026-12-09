using System;
using System.Collections.Generic;
using System.IO;
using AdlibComposer.Audio.Chips;
using AdlibComposer.Audio.Cpu;
using AdlibComposer.Formats;

namespace AdlibComposer.Audio;

/// <summary>
/// hoot 남코 System 12 · ND-1 (driver namco, type system12 · nd1): 사운드 · 입출력 MCU H8/3002 + C352.
/// <para>System 12 (MAME namco/namcos12.cpp sub_program_map): ROM 000000h~07FFFFh (16비트 바이트 뒤바꿈), 공유 RAM 080000h~08FFFFh, C352 280000h~287FFFh,
/// 입력 300000h~, H8 16.9344MHz, IRQ1 = 수직 귀선 (귀선 동안 올림), C352 25.4016MHz ÷ 288.
/// ND-1 (namcond1.cpp h8rwmap): ROM 000000h~, 공유 RAM 200000h~20FFFFh, C352 A00000h~A07FFFh, 입력 C00000h~, H8 16.384MHz, IRQ5 = 수직 귀선 펄스, C352 24.576MHz ÷ 288.</para>
/// </summary>
public static class HootNamcoH8
{
    public const int OutputRate = 44100;
    public const double DefaultSeconds = 180, DefaultFade = 4;

    public static bool Handles(string driver, string type)
    {
        return string.Equals((driver ?? "").Trim(), "namco", StringComparison.OrdinalIgnoreCase) && Layouts.ContainsKey((type ?? "").Trim());
    }

    public sealed class Layout
    {
        public double CpuClock, C352Clock;
        public bool Swap, Nd1;
        public int Shared, C352Base;
        public string System;
    }

    public static readonly Dictionary<string, Layout> Layouts = new Dictionary<string, Layout>(StringComparer.OrdinalIgnoreCase)
    {
        ["system12"] = new Layout { CpuClock = 16934400, C352Clock = 25401600, Swap = true, Shared = 0x080000, C352Base = 0x280000, System = "Namco System 12" },
        ["nd1"] = new Layout { CpuClock = 49152000 / 3.0, C352Clock = 49152000 / 2.0, Nd1 = true, Shared = 0x200000, C352Base = 0xA00000, System = "Namco ND-1" },
    };

    public static VgmSong Load(string path)
    {
        string file = ChipSongs.FilePart(path);
        NezM3u.SplitTrack(path, out int n);
        var e = HootArchive.Load(file);
        if (e.Titles.Count == 0) throw new InvalidDataException("hoot 항목에 곡 목록(titlelist)이 없습니다.");
        n = Math.Max(0, Math.Min(n, e.Titles.Count - 1));
        var (code, title) = e.Titles[n];
        string dir = Path.GetDirectoryName(Path.GetFullPath(file));
        var lay = Layouts[e.Type.Trim()];
        var w = new VgmWriter { Title = title, Game = e.Name, System = lay.System + " (hoot)" };
        w.Wait((long)Math.Round((DefaultSeconds + DefaultFade) * VgmSong.Rate));
        var v = VgmFormat.Read(w.ToArray());
        v.FilePath = path;
        v.FadeSeconds = DefaultFade;
        v.SelfRunningName = lay.System + " (H8/3002 + C352)";
        Func<string, byte[]> read = name => { string f = HootArchive.FindFile(dir, name); return f != null ? File.ReadAllBytes(f) : null; };
        var pre = System.Threading.Tasks.Task.Run(() => StartMachine(e, read, code));
        int taken = 0;
        v.SelfRunning = () => new Chip(() => System.Threading.Interlocked.Exchange(ref taken, 1) == 0 ? pre.GetAwaiter().GetResult() : StartMachine(e, read, code), v.SelfRunningName);
        v.SourceFormat = "hoot namco " + e.Type.Trim() + " (H8/3002 + C352, 곡 코드 0x" + code.ToString("X2") + ", 길이 " + DefaultSeconds + "초 고정)";
        return v;
    }

    private static Board StartMachine(HootArchive.Entry e, Func<string, byte[]> read, int code) { var m = Boot(e, read); m.Request(code); return m; }

    public static double BootSeconds = 1.0;

    public static Board Boot(HootArchive.Entry e, Func<string, byte[]> file)
    {
        var lay = Layouts[e.Type.Trim()];
        var code = new byte[0x80000];
        var pcm = new byte[(int)Math.Max(0x10000, Math.Min(0x1000000, (long)e.Option("pcm_size", 0x1000000)))];
        var missing = new List<string>();
        var un = new HashSet<string>();
        foreach (var (type, off0, text) in e.Roms)
        {
            int off = (int)Math.Max(0, off0);   // offset 없음 = -1
            var d = file(text);
            if (d == null) { missing.Add(text); continue; }
            switch (type)
            {
                case "code": Array.Copy(d, 0, code, off, Math.Min(d.Length, code.Length - off)); break;
                case "pcm":
                    if (off + d.Length > pcm.Length) Array.Resize(ref pcm, (int)off + d.Length);
                    Array.Copy(d, 0, pcm, off, d.Length);
                    break;
                default: un.Add(type); break;
            }
        }
        if (lay.Swap) for (int i = 0; i + 1 < code.Length; i += 2) (code[i], code[i + 1]) = (code[i + 1], code[i]);
        var m = new Board(code, pcm, lay, e.Option("pcm_mix", 0x100) / 128.0);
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
        public int ChannelCount { get { return C352.Voices; } }
        public string ChannelLabel(int ch) { return "C352 " + (ch + 1); }
        public void Reset() { }
        public void Write(int port, int reg, int value) { }
        public void Generate(out int left, out int right)
        {
            if (!Ensure()) { left = right = 0; return; }
            m.Generate(out left, out right);
        }
        public void Skip(double seconds) { if (!Ensure()) return; long k = (long)(seconds * OutputRate); for (long i = 0; i < k; i++) m.Generate(out _, out _); }
        public int VoicesUsed { get { return 0; } }
        public void SetMute(int ch, bool mute) { if (Ensure() && ch >= 0 && ch < C352.Voices) m.Pcm.Muted[ch] = mute; }
        public void SetPitch(int ch, double ratio) { }
        public double ChannelFrequency(int ch) { return 0; }
        public float ChannelLevel(int ch) { return m != null ? m.Pcm.Level(ch) : 0; }
        public bool ChannelActive(int ch) { return m != null && m.Pcm.Active(ch); }
    }

    public sealed class Board : IH8Bus
    {
        public readonly byte[] Code;
        public readonly Layout L;
        public readonly byte[] Shared = new byte[0x10000];
        public readonly H8300H Cpu;
        public readonly C352 Pcm;
        public readonly List<string> Missing = new List<string>();
        public readonly HashSet<string> Unsupported = new HashSet<string>();
        public readonly Dictionary<int, int> OtherReads = new Dictionary<int, int>(), OtherWrites = new Dictionary<int, int>();
        public Dictionary<int, int> PcCount, SharedReads, SharedWrites;
        public long PcmWrites;
        /// <summary>ND-1: 메인 68000이 IRQ5를 켰다고 본다.</summary>
        public bool Irq5Enabled = true;

        private readonly double gain, cyclesPerSample, pcmStep;
        private readonly long framePeriod, vblankLength;
        private long nextFrame, vblankEnd = -1;
        private double cycleFrac, pcmPhase = 1;
        private int pl, pr, cl, cr;
        private bool inVblank;

        public Board(byte[] code, byte[] pcm, Layout layout, double gain)
        {
            Code = code; L = layout; this.gain = gain;
            Pcm = new C352(L.C352Clock) { Rom = pcm };
            cyclesPerSample = L.CpuClock / OutputRate;
            pcmStep = Pcm.SampleRate / OutputRate;
            framePeriod = (long)(L.CpuClock / 60);
            vblankLength = framePeriod * 22 / 262;
            nextFrame = framePeriod;
            Cpu = new H8300H(this);
        }

        public void RunSeconds(double s) { long n = (long)(s * OutputRate); for (long i = 0; i < n; i++) Generate(out _, out _); }

        public void Request(int code)
        {
            // 트랙 낱말 (공유 0100h + 2n, 빅 엔디언): 4000h | 곡 번호 (11비트) = 시작. 드라이버가 8000h | 곡으로 바꿈.
            int w = 0x4000 | (code & 0x7FF);
            Shared[0x100] = (byte)(w >> 8);
            Shared[0x101] = (byte)w;
        }

        public void Generate(out int left, out int right)
        {
            cycleFrac += cyclesPerSample;
            long c = (long)cycleFrac;
            cycleFrac -= c;
            long end = Cpu.Cycles + c;
            while (Cpu.Cycles < end)
            {
                long stop = Math.Min(end, nextFrame);
                if (vblankEnd >= 0) stop = Math.Min(stop, vblankEnd);
                if (PcCount != null) { while (Cpu.Cycles < stop) { int pc = (int)Cpu.PC; PcCount.TryGetValue(pc, out int k); PcCount[pc] = k + 1; Cpu.RunUntil(Cpu.Cycles + 1); } }
                else Cpu.RunUntil(stop);
                if (vblankEnd >= 0 && Cpu.Cycles >= vblankEnd)
                {
                    vblankEnd = -1; inVblank = false;
                    if (!L.Nd1) Cpu.SetIrq(1, false);
                }
                if (Cpu.Cycles >= nextFrame)
                {
                    nextFrame += framePeriod;
                    inVblank = true; vblankEnd = Cpu.Cycles + vblankLength;
                    if (L.Nd1) { if (Irq5Enabled) { Cpu.SetIrq(5, true); Cpu.SetIrq(5, false); } }
                    else Cpu.SetIrq(1, true);
                }
            }
            pcmPhase += pcmStep;
            while (pcmPhase >= 1)
            {
                pcmPhase -= 1; pl = cl; pr = cr;
                Pcm.Generate(out int fl, out int fr, out int rl, out int rr);
                cl = fl + rl; cr = fr + rr;
            }
            double t = pcmPhase / pcmStep;
            if (t > 1) t = 1;
            double l = pl + (cl - pl) * t, r = pr + (cr - pr) * t;
            left = (int)Math.Clamp(l * gain, -32768, 32767);
            right = (int)Math.Clamp(r * gain, -32768, 32767);
        }

        private static void Count(Dictionary<int, int> d, int k) { d.TryGetValue(k, out int c); d[k] = c + 1; }

        public byte Read8(int a)
        {
            if (a < 0x80000) return Code[a];
            if (a >= L.Shared && a < L.Shared + 0x10000) { if (SharedReads != null) Count(SharedReads, a - L.Shared); return Shared[a - L.Shared]; }
            if (a >= L.C352Base && a < L.C352Base + 0x8000) { ushort w = Pcm.Read((a - L.C352Base) >> 1); return (byte)((a & 1) == 0 ? w >> 8 : w); }
            if (!L.Nd1 && a >= 0x300000 && a < 0x300004) return 0xFF;
            if (L.Nd1 && a >= 0xC00000 && a < 0xC00004) return 0xFF;
            Count(OtherReads, a);
            return 0xFF;
        }

        public ushort Read16(int a) { return (ushort)(Read8(a) << 8 | Read8(a + 1)); }

        public void Write8(int a, byte v)
        {
            if (a >= L.Shared && a < L.Shared + 0x10000) { if (SharedWrites != null) Count(SharedWrites, a - L.Shared); Shared[a - L.Shared] = v; return; }
            if (a >= L.C352Base && a < L.C352Base + 0x8000) { PcmWrites++; int off = (a - L.C352Base) >> 1; if ((a & 1) == 0) Pcm.Write(off, (ushort)(v << 8), 0xff00); else Pcm.Write(off, v, 0x00ff); return; }
            if (a >= 0x300000 && a < 0x300040 || a >= 0xC00000 && a < 0xC00050 || a >= 0xFFFF00) return;
            Count(OtherWrites, a & 0xFFFFF0);
        }

        public void Write16(int a, ushort v)
        {
            if (a >= L.C352Base && a < L.C352Base + 0x8000) { PcmWrites++; Pcm.Write((a - L.C352Base) >> 1, v, 0xffff); return; }
            Write8(a, (byte)(v >> 8)); Write8(a + 1, (byte)v);
        }

        public byte PortIn(int p)
        {
            switch (p)
            {
                case 6: return 0xFF;
                case 7: return 0xFF;
                case 8: return 0xEF;
                case 10: return 0xFF;
                case 11: return (byte)((inVblank ? 0x80 : 0) | 0x7F);
            }
            return 0xFF;
        }

        public void PortOut(int p, byte v) { }
    }
}
