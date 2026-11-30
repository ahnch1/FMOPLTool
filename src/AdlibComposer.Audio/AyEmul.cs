// AY (ZXAYEMUL: ZX 스펙트럼 · 암스트라드 CPC의 Z80 재생기를 그대로 담은 곡): zxtune formats/chiptune/aym/ay.cpp (읽기 · 메모리) +
// core/plugins/players/ay/ay_supp.cpp (컴퓨터 · 포트 · 프레임)를 옮김. Z80 = z80ex와 같은 걸음 · 시간 (<see cref="Cpu.ZxZ80"/>).
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using AdlibComposer.Audio.Chips;
using AdlibComposer.Audio.Cpu;
using AdlibComposer.Formats;

namespace AdlibComposer.Audio;

/// <summary>
/// AY 곡: 메모리 64KB (0~FFh = C9h, 100h~3FFFh = FFh, 4000h~ = 0, 38h = EI) + 0번지 작은 재생기 (DI · CALL 초기화 · IM1/IM2 · EI · HALT · CALL 재생) + 곡 블록.
/// 3.5MHz Z80, 프레임 = 20ms = 70,000틱: 프레임 처음 24틱 동안 인터럽트를 받을 수 있고 나머지는 그대로 돈다 (zxtune Z80Chip::Interrupt · Execute).
/// 포트: ZX (FFFDh 레지스터 고르기 · BFFDh 값, 짝수 포트 비트 4 = 비퍼), CPC (F4xx 자료 + F6xx 제어)는 처음 CPC 쓰기가 맞으면 그쪽으로 고정.
/// AY 1.75MHz, 길이 = 곡에 적힌 프레임 (없으면 3분), 페이드 = 적힌 값.
/// </summary>
public static class AyEmul
{
    public static readonly string[] Extensions = { ".ay" };
    public const int CpuClock = 3500000, FrameTicks = 70000, IntTicks = 24, Rate = 44100;
    public const double AyClock = 1750000;
    public const int DefaultFrames = 3 * 60 * 50;

    public sealed class Song
    {
        public string Title = "", Author = "", Comment = "";
        public int Frames, Fade;
        public int Registers, Sp;
        public byte[] Memory;
    }

    private static int Be16(byte[] d, int o) { return o >= 0 && o + 1 < d.Length ? d[o] << 8 | d[o + 1] : throw new IndexOutOfRangeException(); }
    private static int Ptr(byte[] d, int field) { return field + (short)Be16(d, field); }

    private static string CStr(byte[] d, int at)
    {
        if (at < 0 || at >= d.Length) return "";
        int e = at; while (e < d.Length && d[e] != 0) e++;
        return Encoding.Latin1.GetString(d, at, e - at);
    }

    public static int Count(byte[] d)
    {
        if (d.Length < 20 || Encoding.ASCII.GetString(d, 0, 4) != "ZXAY" || Encoding.ASCII.GetString(d, 4, 4) != "EMUL") return 0;
        return d[17] <= d[16] ? d[16] + 1 : 0;
    }

    /// <summary>원본 AY::Parse (곡 idx) + MemoryDumpBuilder. 맞지 않으면 null.</summary>
    public static Song Parse(byte[] d, int idx)
    {
        if (idx >= Count(d)) return null;
        try
        {
            var s = new Song { Author = CStr(d, Ptr(d, 12)), Comment = CStr(d, Ptr(d, 14)) };
            int desc = Ptr(d, 18) + idx * 4;
            s.Title = CStr(d, Ptr(d, desc));
            int md = Ptr(d, desc + 2);
            int total = Be16(d, md + 4), fade = Be16(d, md + 6);
            s.Frames = total != 0 ? total : DefaultFrames;
            s.Fade = total != 0 ? fade : 0;
            s.Registers = Be16(d, md + 8);
            int ptrs = Ptr(d, md + 10);
            s.Sp = Be16(d, ptrs);
            int initAddr = Be16(d, ptrs + 2), playAddr = Be16(d, ptrs + 4);
            int blocks = Ptr(d, md + 12);
            int first = Be16(d, blocks);
            int init = initAddr != 0 ? initAddr : first;
            var m = new byte[65536];
            for (int i = 0; i < 0x100; i++) m[i] = 0xc9;
            for (int i = 0x100; i < 0x4000; i++) m[i] = 0xff;
            m[0x38] = 0xfb;
            byte[] player = playAddr != 0
                ? new byte[] { 0xf3, 0xcd, (byte)init, (byte)(init >> 8), 0xed, 0x56, 0xfb, 0x76, 0xcd, (byte)playAddr, (byte)(playAddr >> 8), 0x18, 0xf7 }
                : new byte[] { 0xf3, 0xcd, (byte)init, (byte)(init >> 8), 0xed, 0x5e, 0xfb, 0x76, 0x18, 0xfa };
            Array.Copy(player, m, player.Length);
            for (int b = 0; ; b++)
            {
                int e = blocks + 6 * b;
                if (e + 1 >= d.Length) throw new IndexOutOfRangeException();
                if ((d[e] | d[e + 1]) == 0) break;
                int addr = Be16(d, e), size = Be16(d, e + 2);
                int off = e + 4 + (short)Be16(d, e + 4);
                if (off < 0 || off >= d.Length) continue;   // 원본: 파일 밖이면 건너뜀
                int n = Math.Min(Math.Min(size, d.Length - off), 65536 - addr);
                Array.Copy(d, off, m, addr, n);
            }
            s.Memory = m;
            return s;
        }
        catch (IndexOutOfRangeException) { return null; }
    }

    // ------------------------------------------------------------ 컴퓨터

    /// <summary>원본 Computer + PortsPlexer + DataChannel: 쓰기는 콜백으로 (틱, 레지스터 · 값 또는 비퍼).</summary>
    public sealed class Machine : IZ80Bus
    {
        public readonly ZxZ80 Cpu;
        private readonly byte[] mem = new byte[65536];
        public long Tick;
        /// <summary>원본 Oscillator: 시각 (2³⁰/초 단위 × 65536 고정소수), 틱마다 + 20105355 (= 2³⁰/3.5M × 65536을 자른 값).</summary>
        public ulong TimeRaw;
        private long endTick, intEnd;
        private bool inInt, needFrame = true;
        public int Frame;
        // 포트 (ZX · CPC)
        private bool cpc;
        private int cpcData, cpcSel, register;
        private readonly byte[] state = new byte[14];
        public bool Beeper;
        /// <summary>(틱, 포트, 값) — 모든 포트 쓰기 (대조용).</summary>
        public Action<long, int, int> PortLog;
        /// <summary>AY 레지스터 쓰기 (틱, 레지스터, 값).</summary>
        public Action<long, int, int> AyWrite;
        /// <summary>비퍼 바뀜 (틱, 켜짐).</summary>
        public Action<long, bool> BeeperWrite;

        public Machine(Song s)
        {
            Array.Copy(s.Memory, mem, 65536);
            Cpu = new ZxZ80(this);
            int v = s.Registers & 0xffff;
            Cpu.AF = v; Cpu.BC = v; Cpu.DE = v; Cpu.HL = v; Cpu.IX = v; Cpu.IY = v;
            Cpu.A2 = v >> 8; Cpu.F2 = v & 0xff; Cpu.B2 = v >> 8; Cpu.C2 = v & 0xff; Cpu.D2 = v >> 8; Cpu.E2 = v & 0xff; Cpu.H2 = v >> 8; Cpu.L2 = v & 0xff;
            Cpu.I = 0; Cpu.R = v & 0xff;
            Cpu.SP = s.Sp & 0xffff; Cpu.PC = 0;
        }

        public byte Read(int a) { return mem[a & 0xffff]; }
        public void Write(int a, byte v) { mem[a & 0xffff] = v; }

        public byte In(int port)
        {
            if (cpc) return 0xff;
            if ((port & 0xc002) == 0xc000) return register < 14 ? state[register] : (byte)0xff;
            return 0xff;
        }

        public void Out(int port, byte v)
        {
            PortLog?.Invoke(Tick, port & 0xffff, v);
            if (cpc) { CpcWrite(port, v); return; }
            if (CpcWrite(port, v)) { cpc = true; return; }
            if ((port & 0xc002) == 0xc000) register = v;
            else if ((port & 0xc002) == 0x8000) SetValue(v);
            else if ((port & 1) == 0)
            {
                bool b = (v & 16) != 0;
                if (b != Beeper) { Beeper = b; BeeperWrite?.Invoke(Tick, b); }
            }
        }

        private bool SetValue(int v)
        {
            if (register >= 14) return false;
            state[register] = (byte)v;
            AyWrite?.Invoke(Tick, register, v);
            return true;
        }

        private bool CpcWrite(int port, int data)
        {
            if ((port & 0xff00) == 0xf400) { cpcData = data; return false; }
            if ((port & 0xff00) != 0xf600) return false;
            data &= 0xc0;
            bool res = false;
            if (cpcSel == 0) cpcSel = data;
            else if (data == 0)
            {
                switch (cpcSel & 0xc0)
                {
                    case 0xc0: register = cpcData; res = register < 14; break;
                    case 0x80: res = SetValue(cpcData); break;
                }
                cpcSel = 0;
            }
            return res;
        }

        /// <summary>시각 (2³⁰/초 단위).</summary>
        public ulong Stamp { get { return TimeRaw / 65536; } }

        private void Advance(int t) { Tick += t; TimeRaw += TimeSlicesPerTick * (ulong)t; }

        /// <summary>원본 Renderer · Computer · Z80Chip: 프레임 k (1부터) 끝 시각 = k × 21,474,836 (20ms를 2³⁰/초로), 처음 = 인터럽트 창 24틱,
        /// 끝 틱 = 지금 틱 + (213 × (끝 시각 × 65536 − 지금 시각) ÷ 65536) ÷ 65536 (원본 고정소수 셈 그대로).</summary>
        private void StartFrame()
        {
            Frame++;
            intEnd = Tick + IntTicks;
            inInt = true;
            needFrame = false;
            endTick = -1;
        }

        private void ComputeEnd()
        {
            ulong till = (ulong)Frame * FrameStamp * 65536;
            ulong rel = unchecked(till - TimeRaw);
            ulong relTick = TicksPerTimeSlice * rel / 65536 / 65536;
            endTick = Tick + (long)relTick;
        }

        /// <summary>한 걸음 (프레임 경계 · 인터럽트 창 포함). 프레임이 끝났으면 false.</summary>
        private bool StepOnce()
        {
            if (needFrame) StartFrame();
            if (inInt)
            {
                if (Tick < intEnd)
                {
                    int t = Cpu.Interrupt();
                    if (t == 0) t = Cpu.Step();
                    Advance(t);
                    return true;
                }
                inInt = false;
                ComputeEnd();
                Debug?.Invoke("i " + Tick);
            }
            if (Tick < endTick) { Advance(Cpu.Step()); return true; }
            needFrame = true;
            return false;
        }

        /// <summary>프레임 하나 (대조용: 원본 NextFrame).</summary>
        public void RunFrame() { while (StepOnce()) { } Debug?.Invoke("e " + Tick); }
        /// <summary>찾기용: 인터럽트 창 뒤 ("i 틱") · 프레임 끝 ("e 틱").</summary>
        public Action<string> Debug;

        /// <summary>시각 (2³⁰/초)이 target에 닿을 때까지.</summary>
        public void RunUntilStamp(ulong target)
        {
            while (TimeRaw / 65536 < target) StepOnce();
        }

        private const ulong TimeSlicesPerTick = 20105355, TicksPerTimeSlice = 213, FrameStamp = 21474836;
    }

    // ------------------------------------------------------------ 불러오기

    public static List<string> Tracks(string path)
    {
        var d = File.ReadAllBytes(path);
        var l = new List<string>();
        int n = Count(d);
        for (int i = 0; i < Math.Max(1, n); i++)
        {
            var s = n > 0 ? Parse(d, i) : null;
            string t = s != null && s.Title.Trim().Length > 0 ? s.Title.Trim() : Path.GetFileNameWithoutExtension(path) + (n > 1 ? " #" + (i + 1) : "");
            l.Add(t);
        }
        return l;
    }

    public static bool HasSubsongs(string path) { try { return Count(File.ReadAllBytes(path)) > 1; } catch (IOException) { return false; } }

    public static VgmSong Load(string path)
    {
        path = NezM3u.SplitTrack(path, out int song);
        var d = File.ReadAllBytes(path);
        var s = Parse(d, song) ?? throw new InvalidDataException("AY (ZXAYEMUL) 곡이 아닙니다.");
        var v = Render(s, Count(d), song);
        v.FilePath = path;
        return v;
    }

    public static VgmSong Render(Song s, int count, int song)
    {
        double fade = s.Fade > 0 ? s.Fade / 50.0 : 0;
        var w = new VgmWriter { Title = s.Title.Trim(), Author = s.Author.Trim(), System = "ZX Spectrum (AY)", Notes = s.Comment.Trim() };
        w.Wait((long)((s.Frames + s.Fade) * (Rate / 50)));
        var v = VgmFormat.Read(w.ToArray());
        v.TitleEn = s.Title.Trim();
        v.AuthorEn = s.Author.Trim();
        v.FadeSeconds = fade;
        v.SelfRunningName = "Z80 + AY";
        v.SelfRunning = () => new Chip(s);
        v.SourceFormat = "AY (ZXAYEMUL, Z80 3.5MHz + AY 1.75MHz + 비퍼) · 곡 " + (song + 1) + "/" + Math.Max(1, count) + " · " + s.Frames + " 프레임";
        return v;
    }

    /// <summary>시험용: 기준 프로그램 (tests/refharness/zxay_emul_harness.cpp)과 같은 기록 — 프레임마다 "f 번호", 포트 쓰기 "틱 포트 값" (16진 4 · 2자리).</summary>
    public static string Trace(Song s, int frames)
    {
        var sb = new StringBuilder();
        var m = new Machine(s) { PortLog = (t, p, v) => sb.Append(t).Append(' ').Append(p.ToString("x4")).Append(' ').Append(v.ToString("x2")).Append('\n') };
        if (Environment.GetEnvironmentVariable("ZXAY_DEBUG") != null) m.Debug = x => sb.Append(x).Append('\n');
        for (int f = 0; f < frames; f++)
        {
            sb.Append("f ").Append(f).Append('\n');
            m.RunFrame();
        }
        return sb.ToString();
    }

    /// <summary>스스로 도는 칩: Z80을 출력 표본마다 그 시각까지 돌리고 AY (1.75MHz) + 비퍼를 섞는다. 채널 = A · B · C · 비퍼.</summary>
    public sealed class Chip : ISoundChip, ISelfRunningChip
    {
        private readonly Song song;
        private Machine m;
        private PsgEmulator psg;
        private long sample;
        private int used;
        private bool beeperMuted;
        private float beeperLevel;
        public Chip(Song s) { song = s; Reset(); }
        public string Name { get { return "ZX Spectrum (Z80 + AY + 비퍼)"; } }
        public int NativeRate { get { return Rate; } }
        public int ChannelCount { get { return 4; } }
        public string ChannelLabel(int c) { return c < 3 ? ((char)('A' + c)).ToString() : "Beeper"; }
        public void Reset()
        {
            psg = new PsgEmulator(AyClock, Rate, false);
            m = new Machine(song);
            m.AyWrite = (t, r, v) => psg.Write(r, v);
            m.BeeperWrite = (t, b) => { if (b) used |= 8; };
            sample = 0;
        }
        public void Write(int port, int reg, int value) { }
        public void Generate(out int left, out int right)
        {
            sample++;
            m.RunUntilStamp((ulong)(sample * (1L << 30) / Rate));
            int v = psg.Generate();
            int beep = m.Beeper && !beeperMuted ? 6000 : 0;
            beeperLevel = m.Beeper ? 1 : 0;
            left = right = v + beep;
            for (int c = 0; c < 3; c++) if (psg.ChannelActive(c)) used |= 1 << c;
        }
        public void Skip(double seconds) { long n = (long)(seconds * Rate); for (long i = 0; i < n; i++) Generate(out _, out _); }
        public int VoicesUsed { get { return used; } }
        public void SetMute(int c, bool mute) { if (c < 3) psg.SetMute(c, mute); else beeperMuted = mute; }
        public void SetPitch(int c, double ratio) { if (c < 3) psg.SetPitch(c, ratio); }
        public double ChannelFrequency(int c) { return c < 3 ? psg.ChannelFrequency(c) : 0; }
        public float ChannelLevel(int c) { return c < 3 ? psg.ChannelLevel(c) : beeperLevel; }
        public bool ChannelActive(int c) { return c < 3 ? psg.ChannelActive(c) : m.Beeper; }
    }
}
