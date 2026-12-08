using System;
using System.Collections.Generic;
using System.IO;
using AdlibComposer.Audio.Chips;
using AdlibComposer.Audio.Cpu;
using AdlibComposer.Formats;

namespace AdlibComposer.Audio;

/// <summary>
/// hoot 풍기 FG-3 사운드 보드 (driver fuuki, type fg3): Asura Blade. v2.5.48~
/// <para>기계 (MAME fuuki/fuukifg3.cpp sound_map · sound_io_map): Z80 6MHz (12MHz / 2), ROM 0000h~5FFFh, RAM 6000h~6FFFh, 메인과 나눈 RAM 7FF0h~7FFFh, 8000h~FFFFh = ROM 32KB 뱅크 (포트 00h 쓰기),
/// YMF278B 33.8688MHz 포트 40h~45h, YMF278B IRQ (FM 타이머) → Z80 IRQ (IM 1). 메인 CPU 없이: 부팅 때 사운드가 7FF0h = CDh를 쓰면 AEh로 답하고,
/// 곡 = [7FF1h] = 코드 하위, [7FF0h] = A0h | 코드 상위 4비트 (사운드가 받으면 0으로 지움).</para>
/// </summary>
public static class HootFuuki
{
    public const int OutputRate = 44100;
    public const double CpuClock = 6000000, YmfClock = 33868800;
    public const double DefaultSeconds = 180, DefaultFade = 4, BootSeconds = 1;

    public static bool Handles(string driver, string type)
    {
        return string.Equals((driver ?? "").Trim(), "fuuki", StringComparison.OrdinalIgnoreCase) && string.Equals((type ?? "").Trim(), "fg3", StringComparison.OrdinalIgnoreCase);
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
        var w = new VgmWriter { Title = title, Game = e.Name, System = "Fuuki FG-3 (hoot)" };
        w.Wait((long)Math.Round((DefaultSeconds + DefaultFade) * VgmSong.Rate));
        var v = VgmFormat.Read(w.ToArray());
        v.FilePath = path;
        v.FadeSeconds = DefaultFade;
        v.SelfRunningName = "Fuuki FG-3 (YMF278B)";
        Func<string, byte[]> read = name => { string f = HootArchive.FindFile(dir, name); return f != null ? File.ReadAllBytes(f) : null; };
        var pre = System.Threading.Tasks.Task.Run(() => StartMachine(e, read, code));
        int taken = 0;
        v.SelfRunning = () => new Chip(() => System.Threading.Interlocked.Exchange(ref taken, 1) == 0 ? pre.GetAwaiter().GetResult() : StartMachine(e, read, code));
        v.SourceFormat = "hoot fuuki fg3 (Z80 + YMF278B, 곡 코드 0x" + code.ToString("X2") + ", 길이 " + DefaultSeconds + "초 고정)";
        return v;
    }

    private static Board StartMachine(HootArchive.Entry e, Func<string, byte[]> read, int code) { var m = Boot(e, read); m.Request(code); return m; }

    public static Board Boot(HootArchive.Entry e, Func<string, byte[]> file)
    {
        var rom = new byte[0x80000];
        var pcm = new byte[0x400000];
        var missing = new List<string>();
        var un = new HashSet<string>();
        foreach (var (type, off, text) in e.Roms)
        {
            var d = file(text);
            if (d == null) { missing.Add(text); continue; }
            switch (type)
            {
                case "code": Array.Copy(d, 0, rom, off, Math.Min(d.Length, rom.Length - off)); break;
                case "pcm": Array.Copy(d, 0, pcm, off, Math.Min(d.Length, pcm.Length - off)); break;
                default: un.Add(type); break;
            }
        }
        var m = new Board(rom, pcm);
        m.Missing.AddRange(missing);
        foreach (var u in un) m.Unsupported.Add(u);
        m.RunSeconds(BootSeconds);
        return m;
    }

    /// <summary>스스로 도는 칩: 채널 = PCM 24 + FM 18 (표시는 PCM만).</summary>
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
        public string Name { get { return "Fuuki FG-3 (Z80 + YMF278B)"; } }
        public int NativeRate { get { return OutputRate; } }
        public int ChannelCount { get { return Ymf278bPcm.Channels; } }
        public string ChannelLabel(int ch) { return "PCM" + (ch + 1); }
        public void Reset() { }
        public void Write(int port, int reg, int value) { }
        public void Generate(out int left, out int right)
        {
            if (!Ensure()) { left = right = 0; return; }
            m.Generate(out left, out right);
        }
        public void Skip(double seconds) { if (!Ensure()) return; long n = (long)(seconds * OutputRate); for (long i = 0; i < n; i++) m.Generate(out _, out _); }
        public int VoicesUsed { get { return 0; } }
        public void SetMute(int ch, bool mute) { if (Ensure() && ch >= 0 && ch < Ymf278bPcm.Channels) m.Ymf.Pcm.Muted[ch] = mute; }
        public void SetPitch(int ch, double ratio) { }
        public double ChannelFrequency(int ch) { return m == null ? 0 : m.Ymf.Pcm.SlotFrequency(ch); }
        public float ChannelLevel(int ch) { return m == null ? 0 : m.Ymf.Pcm.SlotLevel(ch); }
        public bool ChannelActive(int ch) { return m != null && m.Ymf.Pcm.SlotActive(ch); }
    }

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

    public sealed class Board : IZ80Bus
    {
        public readonly byte[] Rom, PcmRom;
        public readonly byte[] Ram = new byte[0x1000];
        public readonly byte[] Shared = new byte[0x10];
        public readonly Z80 Cpu;
        public readonly Ymf278b Ymf = new Ymf278b(YmfClock);
        public readonly List<string> Missing = new List<string>();
        public readonly HashSet<string> Unsupported = new HashSet<string>();
        public readonly Dictionary<int, int> OtherReads = new Dictionary<int, int>(), OtherWrites = new Dictionary<int, int>();
        public Dictionary<int, int> PcCount;
        public long Irqs, Commands, Handshakes;
        public int Bank, LastFm, LastPcm;

        private readonly Resampler fm;
        private readonly Queue<int> pending = new Queue<int>();
        private double cycleFrac;

        public Board(byte[] rom, byte[] pcm)
        {
            Rom = rom; PcmRom = pcm;
            Ymf.Pcm.ReadByte = a => PcmRom[a & (PcmRom.Length - 1)];
            fm = new Resampler(Ymf.FmRate);
            Cpu = new Z80(this);
            Cpu.PC = 0; Cpu.SP = 0xFFFF; Cpu.Im = 1;
        }

        public void Request(int code) { pending.Enqueue(code & 0xFFF); Feed(); }

        private void Feed()
        {
            if (pending.Count == 0 || Shared[0] != 0) return;
            int code = pending.Dequeue();
            Shared[1] = (byte)code;
            Shared[0] = (byte)(0xA0 | (code >> 8));
            Commands++;
        }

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
                if (Ymf.Irq && Cpu.Iff1)
                {
                    Irqs++;
                    Cpu.Halted = false;
                    Cpu.Iff1 = Cpu.Iff2 = false;
                    Push(Cpu.PC); Cpu.PC = 0x38; Cpu.Cycles += 13;
                }
                if (PcCount != null) { PcCount.TryGetValue(Cpu.PC, out int c); PcCount[Cpu.PC] = c + 1; }
                if (Cpu.Halted) { Cpu.Cycles = end; break; }
                Cpu.Step();
            }
        }

        public void Generate(out int left, out int right)
        {
            cycleFrac += CpuClock / OutputRate;
            long c = (long)cycleFrac;
            cycleFrac -= c;
            RunCpu(c);
            Feed();
            fm.Next(() => { Ymf.StepFm(out int l, out int r); return (l, r); }, out double fl, out double fr);
            Ymf.Mix(fl, fr, out double l2, out double r2);
            LastFm = (int)fl; LastPcm = (int)(l2 - fl);
            left = (int)Math.Clamp(l2 * 0.5, -32768, 32767);
            right = (int)Math.Clamp(r2 * 0.5, -32768, 32767);
        }

        private static void Count(Dictionary<int, int> d, int k) { d.TryGetValue(k, out int c); d[k] = c + 1; }

        public byte Read(int a)
        {
            a &= 0xFFFF;
            if (a < 0x6000) return Rom[a];
            if (a < 0x7000) return Ram[a - 0x6000];
            if (a >= 0x8000) return Rom[(Bank * 0x8000 + (a - 0x8000)) & (Rom.Length - 1)];
            if (a >= 0x7FF0) return Shared[a - 0x7FF0];
            Count(OtherReads, a);
            return 0xFF;
        }

        public void Write(int a, byte v)
        {
            a &= 0xFFFF;
            if (a >= 0x6000 && a < 0x7000) { Ram[a - 0x6000] = v; return; }
            if (a >= 0x7FF0 && a <= 0x7FFF)
            {
                if (a == 0x7FF0 && v == 0xCD) { Handshakes++; v = 0xAE; }   // 부팅 손잡기: 메인이 바로 AEh로 답함
                Shared[a - 0x7FF0] = v;
                return;
            }
            Count(OtherWrites, a);
        }

        public byte In(int port)
        {
            port &= 0xFF;
            if (port >= 0x40 && port <= 0x45) return Ymf.Read(port - 0x40);
            Count(OtherReads, 0x10000 | port);
            return 0xFF;
        }

        public void Out(int port, byte v)
        {
            port &= 0xFF;
            if (port == 0x00) { Bank = v & 0x0F; return; }
            if (port >= 0x40 && port <= 0x45) { Ymf.Write(port - 0x40, v); return; }
            if (port == 0x30) return;
            Count(OtherWrites, 0x10000 | port);
        }
    }
}
