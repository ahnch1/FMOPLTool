// FM TOWNS EUP의 PCM 장치: eupmini (Tomoaki Hayasaka, GPL 2.0 — modizer libeupmini, Juergen Wothke 판)
// eupplayer_townsEmulator.cpp TownsPcmEmulator (nextTick · note · 컨트롤)를 옮김. 셈은 원본 그대로 (int · uint32 · uint64, 선형 보간).
using System;
using AdlibComposer.Formats.Eup;

namespace AdlibComposer.Audio;

/// <summary>
/// EUP PCM 장치 8개 (VGM 안 명령 DEh op lo hi — <see cref="EupPcm"/>). 44,100Hz로만 (원본이 틱마다 그 틱의 위상 걸음을 정하고 표본을 만든다:
/// <see cref="EupPcm.Tick"/>에서 정하고, 그 뒤 <see cref="Generate"/>가 표본 하나씩). 출력 = 원본 섞기 값 × 256 ≫ 10 (FM과 더하기 전 값).
/// </summary>
public sealed class EupPcmChip : ISoundChip
{
    public const int Devices = 8;
    /// <summary>
    /// 원본 출력 = MAME YM2612 + 이 칩 값. 이 프로그램 YM2612 (OpnChip)는 같은 쓰기에 MAME의 0.735배 크기 (시험 곡 셋, RMS 비 0.7347~0.7351,
    /// 파형 상관 0.97) → 재생기는 이 칩에 같은 비를 곱해 FM : PCM 균형을 원본과 같게 한다.
    /// </summary>
    public const double FmBalance = 0.735;

    /// <summary>원본 frequencyTable (sintbl.cpp, 음 0~119) + 그 뒤 메모리 (keycodeTable 앞부분 — 원본이 120 이상에서 읽는 값).</summary>
    private static readonly int[] FrequencyTable =
    {
        2092, 2217, 2349, 2488, 2637, 2792, 2958, 3134, 3321, 3520, 3730, 3950, 4184, 4434, 4698, 4976, 5274, 5585, 5917, 6269, 6642, 7041, 7461, 7901,
        8368, 8869, 9397, 9953, 10548, 11171, 11835, 12539, 13284, 14083, 14922, 15803, 16737, 17739, 18795, 19906, 21097, 22343, 23670, 25079,
        26568, 28166, 29845, 31606, 33475, 35479, 37591, 39812, 42195, 44687, 47341, 50158, 53137, 56333, 59691, 63212, 66950, 70958, 75183, 79625,
        84391, 89375, 94683, 100316, 106275, 112666, 119383, 126425, 133900, 141916, 150366, 159250, 168783, 178750, 189366, 200633, 212550, 225333,
        238766, 252850, 267800, 283833, 300733, 318500, 337566, 357500, 378733, 401266, 425100, 450666, 477533, 505700, 535600, 567666, 601466, 637000,
        675133, 715000, 757466, 802533, 850200, 901333, 955066, 1011400, 1071200, 1135333, 1202933, 1274000, 1350266, 1430000, 1514933, 1605066,
        1700400, 1802666, 1910133, 2022800,
        -4, -4, -4, -4, -4, -4, -4, -3,
    };

    private sealed class Dev
    {
        public int control7 = 100, expression = 127, velocity, gateTime, offVelocity, note, frequencyOffs = 0x2000, volL = 0x10, volR = 0x10;
        public ulong phase;
        public uint phaseStep, loopLength, numSamples;
        public EupPcmInstrument instrument;
        public EupPcmSound sound;
        public EupPcmEnvelope envelope;
        public bool active;   // 이 틱에 표본을 만든다
        public int pendingGate, pendingOff;
        public double pitch = 1;
        public int level;
    }

    private readonly Dev[] dev = new Dev[Devices];
    private readonly bool[] mute = new bool[Devices];
    private readonly EupPcmBank bank;

    public EupPcmChip(EupPcmBank bank)
    {
        this.bank = bank;
        Reset();
    }

    public string Name { get { return "FM TOWNS PCM (EUP)"; } }
    public int NativeRate { get { return EupDriver.Rate; } }
    public int ChannelCount { get { return Devices; } }
    public string ChannelLabel(int c) { return "PCM" + (c + 1); }
    public void Reset() { for (int i = 0; i < Devices; i++) dev[i] = new Dev(); }
    public void SetMute(int c, bool m) { if (c >= 0 && c < Devices) mute[c] = m; }
    public void SetPitch(int c, double ratio) { if (c >= 0 && c < Devices) dev[c].pitch = ratio > 0 ? ratio : 1; }
    public double ChannelFrequency(int c) { return 0; }
    public float ChannelLevel(int c) { return c >= 0 && c < Devices && dev[c].active ? Math.Min(1f, dev[c].level / 8192f) : 0f; }
    public bool ChannelActive(int c) { return c >= 0 && c < Devices && dev[c].active && dev[c].velocity != 0; }

    /// <summary>op = 종류 &lt;&lt; 3 | 장치, value = 16비트.</summary>
    public void Write(int port, int op, int value)
    {
        int kind = op >> 3;
        if (kind == EupPcm.Tick) { for (int i = 0; i < Devices; i++) TickStart(dev[i]); return; }
        int n = op & 7;
        var c = dev[n];
        switch (kind)
        {
            case EupPcm.GateLow: c.pendingGate = value & 0xffff; break;
            case EupPcm.GateHigh: c.pendingGate = (c.pendingGate & 0xffff) | (value & 0xff) << 16; c.pendingOff = (value >> 8) & 0xff; break;
            case EupPcm.Note: Note(c, value & 0xff, (value >> 8) & 0xff, c.pendingOff, c.pendingGate); break;
            case EupPcm.Control: Control(c, value & 0xff, (value >> 8) & 0xff); break;
            case EupPcm.Program: if (bank != null && value != EupPcm.NoProgram) { var ins = bank[value]; if (ins != null) c.instrument = ins; } break;
            case EupPcm.Bend: c.frequencyOffs = value & 0x3fff; break;
        }
    }

    private void Note(Dev c, int n, int onVelo, int offVelo, int gateTime)
    {
        c.note = n;
        c.velocity = onVelo;
        c.offVelocity = offVelo;
        c.gateTime = gateTime;
        c.phase = 0;
        if (c.instrument != null)
        {
            c.sound = c.instrument.FindSound(n);
            c.envelope = new EupPcmEnvelope(c.instrument.FindEnvelope(n));
            c.envelope.Start(EupDriver.Rate);
        }
        else c.sound = null;
    }

    private static void Control(Dev c, int control, int value)
    {
        switch (control)
        {
            case 7: c.control7 = value; break;
            case 10:
                value -= 0x40;
                c.volL = 0x10 - (0x10 * value / 0x40);
                c.volR = 0x10 + (0x10 * value / 0x40);
                break;
            case 11: c.expression = value; break;
        }
    }

    /// <summary>원본 TownsPcmEmulator::nextTick의 앞부분 (틱마다 한 번): 게이트 · 놓기 · 위상 걸음.</summary>
    private static void TickStart(Dev c)
    {
        c.active = false;
        if (c.envelope == null) return;
        if (c.gateTime > 0 && --c.gateTime <= 0)
        {
            c.velocity = c.offVelocity;
            c.envelope.Release();
        }
        if (c.envelope.State == 0) c.velocity = 0;
        if (c.velocity == 0 || c.sound == null) { c.envelope = null; return; }
        long ps = FrequencyTable[Idx(c.note)];
        ps *= 0x10000;
        double bend = ((double)c.frequencyOffs - 0x2000) / 0x2000;
        ps = (long)(Math.Pow(1.0594789723915, 2 * bend) * ps);
        int div = FrequencyTable[Idx(c.sound.KeyNote - c.envelope.RootKeyOffset)];
        if (div == 0) { c.envelope = null; return; }
        ps /= div;
        ps *= c.sound.AdjustedSamplingRate;
        ps /= EupDriver.Rate;
        ps >>= 16;
        if (c.pitch != 1) ps = (long)(ps * c.pitch);   // 재생 조절 (조옮김)
        c.phaseStep = unchecked((uint)ps);
        c.loopLength = unchecked((uint)((long)c.sound.LoopLength << 16));
        c.numSamples = unchecked((uint)(c.sound.NumSamples << 16));
        c.active = true;
    }

    private static int Idx(int n) { return n < 0 ? 0 : n >= FrequencyTable.Length ? FrequencyTable.Length - 1 : n; }

    /// <summary>원본 nextTick 안 표본 하나 (모든 장치를 더함).</summary>
    public void Generate(out int left, out int right)
    {
        int l = 0, r = 0;
        for (int i = 0; i < Devices; i++)
        {
            var c = dev[i];
            if (!c.active) continue;
            if (c.loopLength > 0)
            {
                while (c.phase >= c.numSamples) c.phase -= c.loopLength;
            }
            else if (c.phase >= c.numSamples)
            {
                c.gateTime = 0;
                c.velocity = 0;
                c.envelope = null;
                c.active = false;
                c.level = 0;
                continue;
            }
            var s = c.sound.Samples;
            uint phase0 = unchecked((uint)c.phase);
            uint phase1 = unchecked((uint)c.phase + 0x10000u);
            if (phase1 >= c.numSamples) phase1 = unchecked(phase1 - c.loopLength);
            phase0 >>= 16;
            phase1 >>= 16;
            int weight1 = (int)(c.phase & 0xffff);
            int weight0 = 0x10000 - weight1;
            int output = At(s, phase0) * weight0 + At(s, phase1) * weight1;
            output >>= 16;
            output *= c.velocity;
            output <<= 1;
            output *= c.envelope.NextTick();
            output >>= 7;
            output *= c.control7;
            output >>= 7;
            output *= 185;
            output >>= 8;
            c.level = Math.Abs(output);
            if (!mute[i])
            {
                l += (c.volL * output) >> 4;
                r += (c.volR * output) >> 4;
            }
            c.phase += c.phaseStep;
        }
        // 원본: clip(FM + (섞은 값 × 256 ≫ 10))
        left = (l * 256) >> 10;
        right = (r * 256) >> 10;
    }

    private static int At(sbyte[] s, uint i) { return i < (uint)s.Length ? s[i] : 0; }
}
