// RF5C400 (Ricoh) — MAME src/devices/sound/rf5c400.cpp를 C#으로 옮김.
// license:BSD-3-Clause, copyright-holders:Ville Linde (improvements by the hoot development team)
using System;

namespace AdlibComposer.Audio.Chips;

/// <summary>
/// Ricoh RF5C400: PCM 32채널 (16비트 · 8비트 아래 · 위 바이트), 표본율 = 클럭 / 384 (16.9344MHz → 44.1kHz),
/// 엔벨로프 (어택 · 디케이 · 릴리스, MAME의 실험 값), 좌우 팬 (sqrt 곡선), 볼륨 (4.5dB / 16단계).
/// 표본 메모리 = <see cref="Rom"/> (리틀 엔디언 낱말, 주소는 낱말 단위 24비트).
/// <para>레지스터 (낱말 오프셋): 000h~3FFh 공통 (00h 상태, 01h 채널 제어 = 키 온 · 오프, 08h 위치 읽기 채널, 09h 위치, 11h~14h 바깥 메모리), 400h~ 채널 (채널마다 20h).</para>
/// </summary>
public sealed class Rf5c400
{
    private const int TYPE_MASK = 0xC0, TYPE_16 = 0x00, TYPE_8LOW = 0x40, TYPE_8HIGH = 0x80;
    private const int PHASE_NONE = 0, PHASE_ATTACK = 1, PHASE_DECAY = 2, PHASE_RELEASE = 3;

    private static readonly int[] VolumeTable = new int[256];
    private static readonly double[] PanTable = new double[256];

    static Rf5c400()
    {
        double max = 255.0;
        for (int i = 0; i < 256; i++)
        {
            VolumeTable[i] = (ushort)max;
            max /= Math.Pow(10.0, (4.5 / (256.0 / 16.0)) / 20);
        }
        for (int i = 0; i < 0x48; i++) PanTable[i] = Math.Sqrt(0x47 - i) / Math.Sqrt(0x47);
    }

    private sealed class Channel
    {
        public ushort StartH, StartL, Freq, EndL, EndHLoopH, LoopL, Pan, Effect, Volume, Attack, Decay, Release, Cutoff;
        public ulong Pos, Step;
        public int EnvPhase;
        public double EnvLevel, EnvStep, EnvScale = 1.0;
    }

    private readonly Channel[] ch = new Channel[32];
    private readonly double[] ar = new double[0x9F], dr = new double[0x9F], rr = new double[0x9F];
    private ushort status, extData, reqChannel;
    private uint extAddress;

    /// <summary>표본 메모리 (리틀 엔디언 16비트 낱말).</summary>
    public byte[] Rom = new byte[0x200000];
    public readonly bool[] Muted = new bool[32];
    public readonly double Clock;
    public int SampleRate { get { return (int)(Clock / 384); } }

    public Rf5c400(double clock)
    {
        Clock = clock;
        for (int i = 0; i < 32; i++) ch[i] = new Channel();
        InitEnvelope((uint)clock);
    }

    private void InitEnvelope(uint clock)
    {
        const double ENV_AR_SPEED = 0.1, ENV_DR_SPEED = 2.0, ENV_RR_SPEED = 0.7;
        const int ENV_MIN_AR = 0x02, ENV_MAX_AR = 0x80, ENV_MIN_DR = 0x20, ENV_MAX_DR = 0x73, ENV_MIN_RR = 0x20, ENV_MAX_RR = 0x54;
        uint div = clock / 384;
        double r = 1.0 / (ENV_AR_SPEED * div);
        for (int i = 0; i < ENV_MIN_AR; i++) ar[i] = 1.0;
        for (int i = ENV_MIN_AR; i < ENV_MAX_AR; i++) ar[i] = r * (ENV_MAX_AR - i) / (ENV_MAX_AR - ENV_MIN_AR);
        r = -5.0 / (ENV_DR_SPEED * div);
        for (int i = 0; i < ENV_MIN_DR; i++) dr[i] = r;
        for (int i = ENV_MIN_DR; i < ENV_MAX_DR; i++) dr[i] = r * (ENV_MAX_DR - i) / (ENV_MAX_DR - ENV_MIN_DR);
        r = -5.0 / (ENV_RR_SPEED * div);
        for (int i = 0; i < ENV_MIN_RR; i++) rr[i] = r;
        for (int i = ENV_MIN_RR; i < ENV_MAX_RR; i++) rr[i] = r * (ENV_MAX_RR - i) / (ENV_MAX_RR - ENV_MIN_RR);
    }

    private static int Decode80(int val) { val &= 0xFF; return (val & 0x80) != 0 ? (val & 0x7F) + 0x1F : val; }
    private double Ar(Channel c) { return ar[Decode80(c.Attack >> 8)]; }
    private double Dr(Channel c) { return dr[Decode80(c.Decay >> 8)]; }
    private double Rr(Channel c) { return rr[Decode80(c.Release >> 8)]; }

    private int ReadWord(ulong wordAddr)
    {
        long b = (long)((wordAddr << 1) & 0x1FFFFFE);
        if (Rom.Length == 0) return 0;
        b %= Rom.Length;
        return Rom[b] | (Rom[(b + 1) % Rom.Length] << 8);
    }

    private static ulong Start(Channel c) { return ((uint)(c.StartH & 0xFF00) << 8) | c.StartL; }

    public void Reset()
    {
        for (int i = 0; i < 32; i++) ch[i] = new Channel();
        status = extData = reqChannel = 0; extAddress = 0;
    }

    // ------------------------------------------------------------ 레지스터 (낱말 오프셋)

    public int Read(int offset)
    {
        offset &= 0x7FF;
        if (offset >= 0x400) return 0;
        switch (offset)
        {
            case 0x00: return status;
            case 0x09:
            {
                var c = ch[reqChannel];
                if (c.EnvPhase == PHASE_NONE) return 0;
                ulong o = (c.Pos >> 16) - Start(c);
                return (int)(o >> 6) & 0xFFFF;
            }
            case 0x13: return ReadWord(extAddress);
            default: return 0;
        }
    }

    public void Write(int offset, int data)
    {
        offset &= 0x7FF;
        data &= 0xFFFF;
        if (offset < 0x400)
        {
            switch (offset)
            {
                case 0x00: status = (ushort)data; break;
                case 0x01:
                {
                    var c = ch[data & 0x1F];
                    switch (data & 0x60)
                    {
                        case 0x60:
                            c.Pos = Start(c) << 16;
                            c.EnvPhase = PHASE_ATTACK; c.EnvLevel = 0.0; c.EnvStep = Ar(c);
                            break;
                        case 0x40:
                            if (c.EnvPhase != PHASE_NONE)
                            {
                                c.EnvPhase = PHASE_RELEASE;
                                c.EnvStep = (c.Release & 0x0080) != 0 ? 0.0 : Rr(c);
                            }
                            break;
                        default:
                            c.EnvPhase = PHASE_NONE; c.EnvLevel = 0.0; c.EnvStep = 0.0;
                            break;
                    }
                    break;
                }
                case 0x08: reqChannel = (ushort)(data & 0x1F); break;
                case 0x09: // MAME: 0x09는 아래로 떨어져 0x11과 같다
                case 0x11: extAddress = (extAddress & ~0xFFFFu) | (uint)data; break;
                case 0x12: extAddress = (extAddress & 0xFFFF) | ((uint)data << 16); break;
                case 0x13: extData = (ushort)data; break;
                case 0x14:
                    if ((data & 3) == 3 && Rom.Length > 0)
                    {
                        long b = (long)((extAddress << 1) & 0x1FFFFFE) % Rom.Length;
                        Rom[b] = (byte)extData; Rom[(b + 1) % Rom.Length] = (byte)(extData >> 8);
                    }
                    break;
            }
            return;
        }
        var ch2 = ch[(offset >> 5) & 0x1F];
        switch (offset & 0x1F)
        {
            case 0x00: ch2.StartH = (ushort)data; break;
            case 0x01: ch2.StartL = (ushort)data; break;
            case 0x02: ch2.Step = (ulong)(((data & 0x1FFF) << (data >> 13)) * 4); ch2.Freq = (ushort)data; break;
            case 0x03: ch2.EndL = (ushort)data; break;
            case 0x04: ch2.EndHLoopH = (ushort)data; break;
            case 0x05: ch2.LoopL = (ushort)data; break;
            case 0x06: ch2.Pan = (ushort)data; break;
            case 0x07: ch2.Effect = (ushort)data; break;
            case 0x08: ch2.Volume = (ushort)data; break;
            case 0x09: ch2.Attack = (ushort)data; break;
            case 0x0C: ch2.Decay = (ushort)data; break;
            case 0x0E: ch2.Release = (ushort)data; break;
            case 0x10: ch2.Cutoff = (ushort)data; break;
        }
    }

    // ------------------------------------------------------------ 소리

    /// <summary>출력 표본 하나 (클럭 / 384). MAME 출력 0 · 1 (왼쪽 · 오른쪽)만 — 2 · 3 (효과 보냄)은 보드가 스피커로 잇지 않는다.</summary>
    public void Step(out int left, out int right)
    {
        double l = 0, r = 0;
        for (int n = 0; n < 32; n++)
        {
            var c = ch[n];
            if (c.EnvPhase == PHASE_NONE) continue;
            ulong start = Start(c);
            ulong end = ((uint)(c.EndHLoopH & 0xFF) << 16) | c.EndL;
            ulong loop = ((uint)(c.EndHLoopH & 0xFF00) << 8) | c.LoopL;
            if (start == end) continue;
            int vol = c.Volume & 0xFF, lvol = c.Pan & 0xFF, rvol = c.Pan >> 8, type = (c.Volume >> 8) & TYPE_MASK;

            short tmp = (short)ReadWord(c.Pos >> 16);
            int sample;
            switch (type)
            {
                case TYPE_16: sample = tmp; break;
                case TYPE_8LOW: sample = (short)(tmp << 8); break;
                case TYPE_8HIGH: sample = (short)(tmp & 0xFF00); break;
                default: sample = 0; break;
            }
            if ((sample & 0x8000) != 0) sample ^= 0x7FFF;

            double rstep = c.EnvStep * c.EnvScale;
            c.EnvLevel += rstep;
            switch (c.EnvPhase)
            {
                case PHASE_ATTACK:
                    if (c.EnvLevel >= 1.0)
                    {
                        c.EnvPhase = PHASE_DECAY; c.EnvLevel = 1.0;
                        c.EnvStep = (c.Decay & 0x0080) != 0 || c.Decay == 0x100 ? 0.0 : Dr(c);
                    }
                    break;
                case PHASE_DECAY:
                case PHASE_RELEASE:
                    if (c.EnvLevel <= 0.0) { c.EnvPhase = PHASE_NONE; c.EnvLevel = 0.0; c.EnvStep = 0.0; }
                    break;
            }

            sample *= VolumeTable[vol];
            sample = (int)((sample >> 9) * c.EnvLevel);
            if (!Muted[n])
            {
                l += (int)(sample * PanTable[lvol]);
                r += (int)(sample * PanTable[rvol]);
            }

            ulong pos = c.Pos + c.Step;
            if ((pos >> 16) > end)
            {
                pos -= loop << 16;
                pos &= 0xFFFFFF0000UL;
                if (pos < (start << 16)) pos = start << 16;
            }
            c.Pos = pos;
        }
        left = (int)Math.Clamp(l, -32768, 32767);
        right = (int)Math.Clamp(r, -32768, 32767);
    }

    // ------------------------------------------------------------ 진단 · 채널 보기

    public bool SlotActive(int n) { return ch[n & 31].EnvPhase != PHASE_NONE; }
    public int SlotsUsed { get { int m = 0; for (int i = 0; i < 32; i++) if (ch[i].EnvPhase != PHASE_NONE) m |= 1 << i; return m; } }
    /// <summary>재생 빠르기를 440Hz 기준으로 (표본 하나 = 낱말 하나 앞으로 → 440).</summary>
    public double SlotFrequency(int n) { var c = ch[n & 31]; return c.EnvPhase == PHASE_NONE ? 0 : 440.0 * c.Step / 65536.0; }
    public float SlotLevel(int n) { var c = ch[n & 31]; return c.EnvPhase == PHASE_NONE ? 0 : (float)(c.EnvLevel * VolumeTable[c.Volume & 0xFF] / 255.0); }
}
