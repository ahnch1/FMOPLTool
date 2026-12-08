using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AdlibComposer.Audio.Chips;
using AdlibComposer.Audio.Cpu;
using AdlibComposer.Formats;

namespace AdlibComposer.Audio;

/// <summary>
/// hoot 코나미 6809 사운드 보드 + VLM5030 음성 (driver konami): Rock'n Rage (type rocknrage), Double Dribble (type ddribble). v2.5.46~
/// <para>Rock'n Rage (MAME konami/rockrage.cpp sound_map): MC6809E 24MHz/16, VLM 데이터 2000h, VLM 바쁨 3000h, 음성 핀 4000h (bit1 RST · bit0 ST),
/// 래치 5000h (메인이 쓰면 IRQ, 읽으면 내림), YM2151 6000h~6001h (3.58MHz, IRQ 없음), RAM 7000h~77FFh, ROM 8000h~. 섞기: YM2151 0.30, VLM 0.60.</para>
/// <para>Double Dribble (MAME konami/ddribble.cpp audiocpu_map): MC6809E 18.432MHz/12, 0000h~07FFh = 서브 CPU와 나눈 RAM (명령도 여기),
/// YM2203 1000h~1001h (3.58MHz; SSG 포트 A 쓰기 = VLM 제어 bit6 RST · bit5 ST · bit4 VCU · bit3 음성 ROM 뱅크, 포트 B 읽기 = VLM 바쁨 — MAME는 rand로 고침),
/// VLM 데이터 3000h, ROM 8000h~. IRQ 없음 (YM2203 상태를 돌려 봄). 섞기: YM2203 0.25 · VLM 1.0.</para>
/// <para>곡: rom code = 6809 ROM (offset = 주소), pcm = VLM5030 ROM. 부팅 1초 뒤 곡 코드.</para>
/// </summary>
public static class HootKonamiVlm
{
    public const int OutputRate = 44100;
    public const double DefaultSeconds = 180, DefaultFade = 4, BootSeconds = 1;
    public const double FmClock = 3579545, VlmClock = 3579545;

    public sealed class Game
    {
        public string Type, Name;
        public double CpuClock;
        public bool Opm;
        public double FmGain, VlmGain;
        /// <summary>곡 코드 다음에 보내는 명령 (-1 = 없음).</summary>
        public int Post = -1;
        /// <summary>명령을 나눈 RAM에 쓰는 자리 (ddribble $0000 = 코드, $0001 = 1 → 사운드 CPU가 지움; -1 = 래치).</summary>
        public int Slot = -1;
    }

    public static readonly Dictionary<string, Game> Games = new Dictionary<string, Game>(StringComparer.OrdinalIgnoreCase)
    {
        ["rocknrage"] = new Game { Type = "rocknrage", Name = "Konami Rock'n Rage", CpuClock = 24000000 / 16.0, Opm = true, FmGain = 0.90, VlmGain = 1.80, Post = 0x3C },   // 곡 코드만으론 연주 깃발 ($7035)이 서지 않음 — 3Ch (= 1) · 3Bh (= 2)가 세움
        ["ddribble"] = new Game { Type = "ddribble", Name = "Konami Double Dribble", CpuClock = 18432000 / 12.0, Opm = false, FmGain = 0.75, VlmGain = 3.0, Slot = 0 },
    };

    public static bool Handles(string driver, string type)
    {
        return string.Equals((driver ?? "").Trim(), "konami", StringComparison.OrdinalIgnoreCase) && Games.ContainsKey((type ?? "").Trim());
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
        var g = Games[e.Type.Trim()];
        var w = new VgmWriter { Title = title, Game = e.Name, System = g.Name + " (hoot)" };
        w.Wait((long)Math.Round((DefaultSeconds + DefaultFade) * VgmSong.Rate));
        var v = VgmFormat.Read(w.ToArray());
        v.FilePath = path;
        v.FadeSeconds = DefaultFade;
        v.SelfRunningName = g.Name + (g.Opm ? " (YM2151 + VLM5030)" : " (YM2203 + VLM5030)");
        Func<string, byte[]> read = name => { string f = HootArchive.FindFile(dir, name); return f != null ? File.ReadAllBytes(f) : null; };
        var pre = System.Threading.Tasks.Task.Run(() => StartMachine(e, read, code));
        int taken = 0;
        v.SelfRunning = () => new Chip(() => System.Threading.Interlocked.Exchange(ref taken, 1) == 0 ? pre.GetAwaiter().GetResult() : StartMachine(e, read, code), g);
        v.SourceFormat = "hoot konami " + e.Type + " (6809 + " + (g.Opm ? "YM2151" : "YM2203") + " + VLM5030, 곡 코드 0x" + code.ToString("X2") + ", 길이 " + DefaultSeconds + "초 고정)";
        return v;
    }

    private static Board StartMachine(HootArchive.Entry e, Func<string, byte[]> read, int code) { var m = Boot(e, read); m.Request(code); return m; }

    public static Board Boot(HootArchive.Entry e, Func<string, byte[]> file)
    {
        var g = Games[(e.Type ?? "").Trim()];
        var rom = new byte[0x10000];
        var vlm = new List<(long off, byte[] d)>();
        var m0 = new List<string>();
        var un = new HashSet<string>();
        foreach (var (type, off, text) in e.Roms)
        {
            var d = file(text);
            if (d == null) { m0.Add(text); continue; }
            if (type == "code") Array.Copy(d, 0, rom, off, Math.Min(d.Length, rom.Length - off));
            else if (type == "pcm") vlm.Add((off, d));
            else un.Add(type);
        }
        long size = vlm.Count == 0 ? 0x10000 : Math.Max(0x10000, vlm.Max(x => x.off + x.d.Length));
        var vrom = new byte[size];
        foreach (var (off, d) in vlm) Array.Copy(d, 0, vrom, off, d.Length);
        var m = new Board(g, rom, vrom);
        m.Missing.AddRange(m0);
        foreach (var u in un) m.Unsupported.Add(u);
        if (Environment.GetEnvironmentVariable("HOOT_TRACE") != null) m.Trace = new int[64];   // 진단: 부팅부터
        m.RunSeconds(BootSeconds);
        return m;
    }

    /// <summary>스스로 도는 칩: 보드를 출력 표본마다 돌린다. 채널 = FM (YM2151 8 · YM2203 3 + SSG 3) + 음성 1.</summary>
    public sealed class Chip : ISoundChip, ISelfRunningChip
    {
        private readonly Func<Board> boot;
        private readonly Game g;
        private Board m;
        private bool failed;
        public Chip(Func<Board> boot, Game g) { this.boot = boot; this.g = g; }
        public Board Board { get { return m; } }
        private bool Ensure()
        {
            if (m != null) return true;
            if (failed) return false;
            try { m = boot(); return true; } catch (Exception) { failed = true; return false; }
        }
        private ISoundChip Fm { get { return m == null ? null : g.Opm ? m.Opm : m.Opn; } }
        private int FmChannels { get { return g.Opm ? 8 : 6; } }
        public string Name { get { return g.Name + (g.Opm ? " (6809 + YM2151 + VLM5030)" : " (6809 + YM2203 + VLM5030)"); } }
        public int NativeRate { get { return OutputRate; } }
        public int ChannelCount { get { return FmChannels + 1; } }
        public string ChannelLabel(int ch) { return ch < FmChannels ? (g.Opm ? "M" + (ch + 1) : ch < 3 ? "FM" + (ch + 1) : "SSG" + (ch - 2)) : "Voice"; }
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
            if (!Ensure() || ch < 0 || ch >= ChannelCount) return;
            if (ch < FmChannels) Fm.SetMute(ch, mute); else m.VoiceMuted = mute;
        }
        public void SetPitch(int ch, double ratio) { }
        public double ChannelFrequency(int ch) { return m != null && ch < FmChannels ? Fm.ChannelFrequency(ch) : 0; }
        public float ChannelLevel(int ch) { return m == null ? 0 : ch < FmChannels ? Fm.ChannelLevel(ch) : m.Vlm.Busy ? 0.5f : 0; }
        public bool ChannelActive(int ch) { return m != null && (ch < FmChannels ? Fm.ChannelActive(ch) : m.Vlm.Busy); }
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

    public sealed class Board : ICpu6809Bus
    {
        public readonly Game G;
        public readonly byte[] Rom, VlmRom;
        public readonly byte[] Ram = new byte[0x800];
        public readonly Cpu6809 Cpu;
        public readonly Ym2151 Opm;
        public readonly OpnChip Opn;
        public readonly Vlm5030 Vlm;
        public readonly List<string> Missing = new List<string>();
        public readonly HashSet<string> Unsupported = new HashSet<string>();
        public readonly Dictionary<int, int> OtherReads = new Dictionary<int, int>(), OtherWrites = new Dictionary<int, int>();
        /// <summary>진단: 나눈 RAM 읽기 (ddribble 명령 자리 찾기).</summary>
        public Dictionary<int, int> RamReads;
        public Dictionary<int, int> PcCount;
        /// <summary>진단: 마지막 PC들 (고리, 0 = 끔).</summary>
        public int[] Trace;
        public int TraceAt;
        public long Irqs, LatchReads, FmWrites;
        public bool VoiceMuted;

        private readonly Resampler rsFm, rsVlm;
        private double cycleFrac;
        private int latch, vlmBank, fmAddr;
        private bool pending;
        private uint rnd = 1;
        // YM2203 · YM2151 타이머 (상태 돌려 보기 — 두 보드 모두 FM IRQ 선이 없음)
        private int timerA, timerB, timerCtl, timerFlags;
        private long nextTimerA = long.MaxValue, nextTimerB = long.MaxValue;

        public Board(Game g, byte[] rom, byte[] vlmRom)
        {
            G = g; Rom = rom; VlmRom = vlmRom;
            if (g.Opm) { Opm = new Ym2151(FmClock); rsFm = new Resampler(Opm.NativeRate); }
            else { Opn = new OpnChip(OpnChip.Variant.Ym2203, FmClock); rsFm = new Resampler(Opn.NativeRate); }
            Vlm = new Vlm5030(VlmClock) { ReadByte = a => VlmRom[(vlmBank * 0x10000 + a) % VlmRom.Length] };
            rsVlm = new Resampler(Vlm.SampleRate);
            Cpu = new Cpu6809(this);
            Cpu.Reset();
        }

        private readonly Queue<int> queue = new Queue<int>();
        private long nextSend;

        /// <summary>곡 요청: Rock'n Rage = 래치 + IRQ (곡 코드, 그리고 Post 명령 — 1/60초 간격).</summary>
        public void Request(int code)
        {
            queue.Enqueue(code & 0xFF);
            int post = int.TryParse(Environment.GetEnvironmentVariable("HOOT_POST"), System.Globalization.NumberStyles.HexNumber, null, out int hp) ? hp : G.Post;
            if (post >= 0) queue.Enqueue(post);
        }

        private void Feed()
        {
            if (pending || queue.Count == 0 || Cpu.Cycles < nextSend) return;
            if (G.Slot >= 0)
            {
                if (Ram[G.Slot + 1] != 0) return;   // 앞 명령을 아직 안 가져감
                Ram[G.Slot] = (byte)queue.Dequeue(); Ram[G.Slot + 1] = 1;
                nextSend = Cpu.Cycles + (long)(G.CpuClock / 60);
                return;
            }
            latch = queue.Dequeue();
            pending = true;
            nextSend = Cpu.Cycles + (long)(G.CpuClock / 60);
        }

        public void RunSeconds(double s) { long n = (long)(s * OutputRate); for (long i = 0; i < n; i++) Generate(out _, out _); }

        // YM2203: A = 72 × (1024 − TA), B = 1152 × (256 − TB) 클럭. YM2151: A = 64 × (1024 − TA), B = 1024 × (256 − TB).
        private long TimerAPeriod { get { return Math.Max(1, (long)((G.Opm ? 64.0 : 72.0) * (1024 - timerA) / FmClock * G.CpuClock)); } }
        private long TimerBPeriod { get { return Math.Max(1, (long)((G.Opm ? 1024.0 : 1152.0) * (256 - timerB) / FmClock * G.CpuClock)); } }

        /// <summary>타이머 제어 (YM2203 27h · YM2151 14h 같은 비트: 0 · 1 = 돌림, 2 · 3 = 깃발 켬, 4 · 5 = 깃발 지움).</summary>
        private void TimerControl(int v)
        {
            int old = timerCtl;
            timerCtl = v;
            if ((v & 0x10) != 0) timerFlags &= ~1;
            if ((v & 0x20) != 0) timerFlags &= ~2;
            if ((v & 1) != 0 && (old & 1) == 0) nextTimerA = Cpu.Cycles + TimerAPeriod; else if ((v & 1) == 0) nextTimerA = long.MaxValue;
            if ((v & 2) != 0 && (old & 2) == 0) nextTimerB = Cpu.Cycles + TimerBPeriod; else if ((v & 2) == 0) nextTimerB = long.MaxValue;
        }

        private void OpmWrite(int reg, int v)
        {
            switch (reg)
            {
                case 0x10: timerA = (timerA & 3) | (v << 2); return;
                case 0x11: timerA = (timerA & 0x3FC) | (v & 3); return;
                case 0x12: timerB = v; return;
                case 0x14: TimerControl(v); Opm.Write(0, 0x14, v & 0x80); return;   // bit7 = CSM
            }
            Opm.Write(0, reg, v);
        }

        private void RunCpu(long cycles)
        {
            long end = Cpu.Cycles + cycles;
            while (Cpu.Cycles < end)
            {
                long now = Cpu.Cycles;
                if (now >= nextTimerA) { nextTimerA += TimerAPeriod; if ((timerCtl & 4) != 0) timerFlags |= 1; }
                if (now >= nextTimerB) { nextTimerB += TimerBPeriod; if ((timerCtl & 8) != 0) timerFlags |= 2; }
                Feed();
                if (pending && G.Opm && Cpu.Irq()) Irqs++;
                if (PcCount != null) { PcCount.TryGetValue(Cpu.PC, out int c); PcCount[Cpu.PC] = c + 1; }
                if (Trace != null && Trace[(TraceAt + Trace.Length - 1) % Trace.Length] != Cpu.PC) { Trace[TraceAt] = Cpu.PC; TraceAt = (TraceAt + 1) % Trace.Length; }
                if (Cpu.Waiting) { Cpu.Cycles = end; break; }
                Cpu.Step();
            }
        }

        public void Generate(out int left, out int right)
        {
            cycleFrac += G.CpuClock / OutputRate;
            long c = (long)cycleFrac;
            cycleFrac -= c;
            RunCpu(c);
            double fl, fr;
            if (G.Opm) rsFm.Next(() => { Opm.Generate(out int l, out int r); return (l, r); }, out fl, out fr);
            else rsFm.Next(() => { Opn.Generate(out int l, out int r); return (l, r); }, out fl, out fr);
            rsVlm.Next(() => { int s = Vlm.Step(); return (s, s); }, out double vl, out _);
            if (VoiceMuted) vl = 0;
            double l = fl * G.FmGain + vl * G.VlmGain, r = fr * G.FmGain + vl * G.VlmGain;
            if (!G.Opm) l = r = (l + r) / 2;   // ddribble 모노
            left = (int)Math.Clamp(l, -32768, 32767);
            right = (int)Math.Clamp(r, -32768, 32767);
        }

        private static void Count(Dictionary<int, int> d, int k) { d.TryGetValue(k, out int c); d[k] = c + 1; }

        public byte Read(int a)
        {
            a &= 0xFFFF;
            if (a >= 0x8000) return Rom[a];
            if (G.Opm)
            {
                if (a >= 0x7000 && a < 0x7800) return Ram[a - 0x7000];
                if (a == 0x3000) return (byte)(Vlm.Busy ? 1 : 0);
                if (a == 0x5000) { LatchReads++; pending = false; return (byte)latch; }
                if (a == 0x6000 || a == 0x6001) return (byte)timerFlags;   // YM2151 상태: 바쁘지 않음 + 타이머 깃발 (Rock'n Rage는 타이머 B를 돌려 봄)
            }
            else
            {
                if (a < 0x800) { if (RamReads != null) Count(RamReads, a); return Ram[a]; }
                if (a == 0x1000) return (byte)timerFlags;
                if (a == 0x1001) { if (fmAddr == 0x0F) { rnd = rnd * 1103515245 + 12345; return (byte)(rnd >> 16); } return 0; }   // 포트 B = MAME rand
            }
            Count(OtherReads, a);
            return 0;
        }

        public void Write(int a, byte v)
        {
            a &= 0xFFFF;
            if (G.Opm)
            {
                if (a >= 0x7000 && a < 0x7800) { Ram[a - 0x7000] = v; return; }
                if (a == 0x2000) { Vlm.Data(v); return; }
                if (a == 0x4000) { Vlm.Rst((v & 2) != 0); Vlm.St((v & 1) != 0); return; }
                if (a == 0x6000) { fmAddr = v; return; }
                if (a == 0x6001) { FmWrites++; OpmWrite(fmAddr, v); return; }
            }
            else
            {
                if (a < 0x800) { Ram[a] = v; if (a == 2 && v == 1) Ram[2] = 0; return; }   // 부팅 손잡기: $0002 = 1 → 서브 CPU가 지움 (RAM 시험의 FFh는 그대로)
                if (a == 0x3000) { Vlm.Data(v); return; }
                if (a == 0x1000) { fmAddr = v; return; }
                if (a == 0x1001) { FmWrites++; OpnWrite(fmAddr, v); return; }
            }
            Count(OtherWrites, a);
        }

        private void OpnWrite(int reg, int v)
        {
            switch (reg)
            {
                case 0x0E:   // SSG 포트 A = VLM 제어
                    Vlm.Rst((v & 0x40) != 0); Vlm.St((v & 0x20) != 0); Vlm.Vcu((v & 0x10) != 0);
                    vlmBank = (v >> 3) & 1;
                    return;
                case 0x24: timerA = (timerA & 3) | (v << 2); return;
                case 0x25: timerA = (timerA & 0x3FC) | (v & 3); return;
                case 0x26: timerB = v; return;
                case 0x27: TimerControl(v); Opn.Write(0, 0x27, v & 0xC0); return;
            }
            Opn.Write(0, reg, v);
        }
    }
}
