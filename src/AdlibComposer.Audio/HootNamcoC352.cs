using System;
using System.Collections.Generic;
using System.IO;
using AdlibComposer.Audio.Chips;
using AdlibComposer.Audio.Cpu;
using AdlibComposer.Formats;

namespace AdlibComposer.Audio;

/// <summary>
/// hoot 남코 System 11 · System 22 · NB-1 (driver namco, type system11 · system22 · nb1): 사운드 MCU M37702 (C76 · C74 · C75) + C352. hoot.exe NamcoS22Driver.
/// <para>기계 (MAME namco/namcos22.cpp mcu_s22_program · namcos11.cpp c76_map · namconb1.cpp namcoc75_am): 내부 레지스터 · RAM 0000h~027Fh, C352 2000h~2FFFh (낱말),
/// 공유 RAM 4000h~BFFFh, BIOS C000h~FFFFh = bios 롬 (pr1data.8k, "S22-BIOS ver1.41") C000h~, 사운드 프로그램 · 자료 (code 롬) 200000h~27FFFFh (System 11은 080000h · 280000h에도 거울).
/// 포트 4 읽기 = 10h (C74 사운드 MCU 역할). IRQ0 · IRQ2 = 60Hz (반 프레임 어긋남). C352 표본 = pcm 롬 (24비트 주소).</para>
/// </summary>
public static class HootNamcoC352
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
        public bool S11Mirror;
        public string System;
    }

    public static readonly Dictionary<string, Layout> Layouts = new Dictionary<string, Layout>(StringComparer.OrdinalIgnoreCase)
    {
        ["system11"] = new Layout { CpuClock = 16934400, C352Clock = 25401600, S11Mirror = true, System = "Namco System 11" },
        ["system22"] = new Layout { CpuClock = 49152000 / 3.0, C352Clock = 49152000 / 2.0, System = "Namco System 22" },
        ["nb1"] = new Layout { CpuClock = 48384000 / 3.0, C352Clock = 48384000 / 2.0, System = "Namco NB-1" },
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
        v.SelfRunningName = lay.System + " (M37702 + C352)";
        Func<string, byte[]> read = name => { string f = HootArchive.FindFile(dir, name); return f != null ? File.ReadAllBytes(f) : null; };
        var pre = System.Threading.Tasks.Task.Run(() => StartMachine(e, read, code));
        int taken = 0;
        v.SelfRunning = () => new Chip(() => System.Threading.Interlocked.Exchange(ref taken, 1) == 0 ? pre.GetAwaiter().GetResult() : StartMachine(e, read, code), v.SelfRunningName);
        v.SourceFormat = "hoot namco " + e.Type.Trim() + " (M37702 + C352, 곡 코드 0x" + code.ToString("X2") + ", 길이 " + DefaultSeconds + "초 고정)";
        return v;
    }

    private static Board StartMachine(HootArchive.Entry e, Func<string, byte[]> read, int code) { var m = Boot(e, read); m.Request(code); return m; }

    public static Board Boot(HootArchive.Entry e, Func<string, byte[]> file)
    {
        var lay = Layouts[e.Type.Trim()];
        var bios = new byte[0x10000];
        var code = new byte[0x80000];
        var pcm = new byte[(int)Math.Max(0x10000, Math.Min(0x1000000, e.Option("pcm_size", 0x400000)))];
        var missing = new List<string>();
        var un = new HashSet<string>();
        foreach (var (type, off, text) in e.Roms)
        {
            var d = file(text);
            if (d == null) { missing.Add(text); continue; }
            switch (type)
            {
                case "bios": if (d.Length >= 0x10000) Array.Copy(d, 0xC000, bios, 0xC000, 0x4000); else Array.Copy(d, 0, bios, 0xC000, Math.Min(d.Length, 0x4000)); break;
                case "code": Array.Copy(d, 0, code, off, Math.Min(d.Length, code.Length - off)); break;
                case "pcm":
                    if (off + d.Length > pcm.Length) Array.Resize(ref pcm, (int)off + d.Length);
                    Array.Copy(d, 0, pcm, off, d.Length);
                    break;
                default: un.Add(type); break;
            }
        }
        var m = new Board(bios, code, pcm, lay, e.Option("pcm_mix", 0x100) / 128.0);   // pcm_mix 100h = 2배 (C352 4출력 합이 작음)
        m.Missing.AddRange(missing);
        foreach (var u in un) m.Unsupported.Add(u);
        m.RunSeconds(BootSeconds);
        return m;
    }

    public static double BootSeconds = 1.0;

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

    public sealed class Board : IM37710Bus
    {
        public readonly byte[] Bios, Code;
        public readonly Layout L;
        public readonly byte[] Shared = new byte[0x8000];
        public readonly M37710 Cpu;
        public readonly C352 Pcm;
        public readonly List<string> Missing = new List<string>();
        public readonly HashSet<string> Unsupported = new HashSet<string>();
        public readonly Dictionary<int, int> OtherReads = new Dictionary<int, int>(), OtherWrites = new Dictionary<int, int>();
        public Dictionary<int, int> PcCount, SharedReads, SharedWrites;
        public long PcmWrites;

        private readonly double gain, cyclesPerSample, pcmStep;
        private readonly long framePeriod;
        private long nextIrq0, nextIrq2;
        private double cycleFrac, pcmPhase = 1;
        private int pl, pr, cl, cr;

        public Board(byte[] bios, byte[] code, byte[] pcm, Layout layout, double gain)
        {
            Bios = bios; Code = code; L = layout; this.gain = gain;
            Pcm = new C352(L.C352Clock) { Rom = pcm };
            cyclesPerSample = L.CpuClock / 2 / OutputRate;
            pcmStep = Pcm.SampleRate / OutputRate;
            framePeriod = (long)(L.CpuClock / 2 / 60);
            nextIrq0 = framePeriod; nextIrq2 = framePeriod / 2;
            Cpu = new M37710(this);
        }

        public void RunSeconds(double s) { long n = (long)(s * OutputRate); for (long i = 0; i < n; i++) Generate(out _, out _); }

        public void Request(int code)
        {
            // S22 BIOS 곡 요청 (D6F0h 순회 · D788h 처리): 공유 4000h + 2 × 칸 낱말에 4000h | 곡 번호 (11비트) → BIOS가 8000h | 번호로 바꾸고
            // 210000h + 3 × 번호의 24비트 포인터로 곡을 시작한다. 칸 0 (배경 음악).
            int w = 0x4000 | (code & 0x7FF);
            Shared[0] = (byte)w; Shared[1] = (byte)(w >> 8);
        }

        public void Generate(out int left, out int right)
        {
            cycleFrac += cyclesPerSample;
            long c = (long)cycleFrac;
            cycleFrac -= c;
            long end = Cpu.Cycles + c;
            while (Cpu.Cycles < end)
            {
                long stop = Math.Min(end, Math.Min(nextIrq0, nextIrq2));
                if (PcCount != null) { while (Cpu.Cycles < stop) { int pc = (int)(Cpu.PG | Cpu.PC); PcCount.TryGetValue(pc, out int k); PcCount[pc] = k + 1; Cpu.RunUntil(Cpu.Cycles + 1); } }
                else Cpu.RunUntil(stop);
                if (Cpu.Cycles >= nextIrq0) { nextIrq0 += framePeriod; Cpu.SetIrqLine(M37710.LineIrq0, true); }
                if (Cpu.Cycles >= nextIrq2) { nextIrq2 += framePeriod; Cpu.SetIrqLine(M37710.LineIrq2, true); }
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

        /// <summary>참이면 사운드 롬 200000h의 패치 표시 (5500h)를 숨긴다: System 22 (C74 내장 BIOS용) 패치는 BE00h~BF78h에 코드를 베껴
        /// S22 BIOS ver1.41의 공유 RAM 점프표 (BEE2h~BFBBh)를 덮어 버린다.</summary>
        public bool HidePatch = true;

        private byte CodeByte(int a)
        {
            if (HidePatch && a >= 0x200000 && a < 0x200002 && Code[0] == 0x00 && Code[1] == 0x55) return 0xFF;
            if (a >= 0x200000 && a < 0x280000) return Code[a - 0x200000];
            if (L.S11Mirror && (a >= 0x080000 && a < 0x100000 || a >= 0x280000 && a < 0x300000)) return Code[a & 0x7FFFF];
            return 0xFF;
        }

        public byte Read8(int a)
        {
            if (a >= 0xC000 && a < 0x10000) return Bios[a];
            if (a >= 0x4000 && a < 0xC000) { if (SharedReads != null) Count(SharedReads, a); return Shared[a - 0x4000]; }
            if (a >= 0x2000 && a < 0x3000) { ushort w = Pcm.Read((a - 0x2000) >> 1); return (byte)((a & 1) == 0 ? w : w >> 8); }
            if (a >= 0x080000) { byte b = CodeByte(a); if (b != 0xFF || a >= 0x200000 && a < 0x280000) return b; }
            if (a >= 0x1000 && a < 0x1008) return 0xFF;   // System 11 입력
            Count(OtherReads, a);
            return 0xFF;
        }

        public ushort Read16(int a) { return (ushort)(Read8(a) | Read8(a + 1) << 8); }

        public void Write8(int a, byte v)
        {
            if (a >= 0x4000 && a < 0xC000) { if (SharedWrites != null) Count(SharedWrites, a); Shared[a - 0x4000] = v; return; }
            if (a >= 0x2000 && a < 0x3000) { PcmWrites++; int off = (a - 0x2000) >> 1; if ((a & 1) == 0) Pcm.Write(off, v, 0x00ff); else Pcm.Write(off, (ushort)(v << 8), 0xff00); return; }
            if (a >= 0x300000 && a < 0x302000) return;   // 감시 · LED
            Count(OtherWrites, a & 0xFFFFF0);
        }

        public void Write16(int a, ushort v)
        {
            if (a >= 0x2000 && a < 0x3000) { PcmWrites++; Pcm.Write((a - 0x2000) >> 1, v, 0xffff); return; }
            Write8(a, (byte)v); Write8(a + 1, (byte)(v >> 8));
        }

        public byte PortIn(int p) { return p == 4 ? (byte)0x10 : (byte)0; }
    }
}
