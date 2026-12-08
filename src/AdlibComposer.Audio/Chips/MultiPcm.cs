// MultiPCM (Yamaha YMW-258-F 'GEW8', Sega 315-5560) — MAME src/devices/sound/multipcm.cpp · gew.cpp를 C#으로 옮김.
// license:BSD-3-Clause, copyright-holders:Miguel Angel Horna (ElSemi)
using System;

namespace AdlibComposer.Audio.Chips;

/// <summary>
/// Sega MultiPCM (YMW-258-F): PCM 28슬롯 (8비트 · 12비트 선형, 앞 · 뒤 표본 선형 보간), 엔벨로프 (어택 · 디케이 1 · 2 · 릴리스, 키 비율),
/// LFO (비브라토 · 트레몰로), 총 레벨 보간, 팬 16단계. 표본율 = 클럭 / 224 (10MHz → 44.64kHz).
/// 표본 메모리는 <see cref="ReadByte"/> (보드가 뱅크를 정함, 22비트 주소). 처음 12바이트 × 512 = 악기 머리 (시작 · 되풀이 · 끝 · LFO · 엔벨로프).
/// <para>레지스터 (바이트 오프셋): 0 = 데이터, 1 = 슬롯 (0~31 → 28슬롯, 7 · 15 · 23 · 31은 없음), 2 = 슬롯 안 레지스터 번호 (0~10).</para>
/// </summary>
public sealed class MultiPcm
{
    private const int TL_SHIFT = 12, EG_SHIFT = 16, LFO_SHIFT = 8, Voices = 28;
    private const int ATTACK = 0, DECAY1 = 1, DECAY2 = 2, RELEASE = 3;

    private static readonly int[] ValueToChannel =
    {
        0, 1, 2, 3, 4, 5, 6, -1,
        7, 8, 9, 10, 11, 12, 13, -1,
        14, 15, 16, 17, 18, 19, 20, -1,
        21, 22, 23, 24, 25, 26, 27, -1,
    };

    private static readonly double[] BaseTimes =
    {
        0, 0, 0, 0, 6222.95, 4978.37, 4148.66, 3556.01, 3111.47, 2489.21, 2074.33, 1778.00, 1555.74, 1244.63, 1037.19, 889.02,
        777.87, 622.31, 518.59, 444.54, 388.93, 311.16, 259.32, 222.27, 194.47, 155.60, 129.66, 111.16, 97.23, 77.82, 64.85, 55.60,
        48.62, 38.91, 32.43, 27.80, 24.31, 19.46, 16.24, 13.92, 12.15, 9.75, 8.12, 6.98, 6.08, 4.90, 4.08, 3.49,
        3.04, 2.49, 2.13, 1.90, 1.72, 1.41, 1.18, 1.04, 0.91, 0.73, 0.59, 0.50, 0.45, 0.45, 0.45, 0.45
    };
    private static readonly float[] LfoFreq = { 0.168f, 2.019f, 3.196f, 4.206f, 5.215f, 5.888f, 6.224f, 7.066f };
    private static readonly float[] PhaseScaleLimit = { 0.0f, 3.378f, 5.065f, 6.750f, 10.114f, 20.170f, 40.180f, 79.307f };
    private static readonly float[] AmplitudeScaleLimit = { 0.0f, 0.4f, 0.8f, 1.5f, 3.0f, 6.0f, 12.0f, 24.0f };

    private sealed class Sample
    {
        public uint Start, Loop, End;
        public int AttackReg, Decay1Reg, Decay2Reg, DecayLevel, ReleaseReg, KeyRateScale, LfoVibratoReg, LfoAmplitudeReg, Format;
    }

    private sealed class Lfo
    {
        public ushort Phase;
        public uint PhaseStep;
        public int[] Table, Scale;
    }

    private sealed class Slot
    {
        public readonly byte[] Regs = new byte[11];
        public bool Playing;
        public readonly Sample Sample = new Sample();
        public uint Offset;
        public int Octave, Pitch;
        public uint Step;
        public uint Pan;
        public int DspSend;
        public uint TotalLevel, DestTotalLevel;
        public int TotalLevelStep;
        public int PrevSample;
        public int LfoFrequency, Vibrato, Tremolo;
        public readonly Lfo PitchLfo = new Lfo(), AmplitudeLfo = new Lfo();
        // 엔벨로프
        public int EgVolume, EgState;
        public int AttackRate, Decay1Rate, Decay2Rate, ReleaseRate, DecayLevel;
    }

    private readonly Slot[] slots = new Slot[Voices];
    private readonly float rate;
    private readonly uint[] attackStep = new uint[0x40], decayReleaseStep = new uint[0x40], freqStepTable = new uint[0x400];
    private readonly int[] leftPan = new int[0x800], rightPan = new int[0x800], linearToExp = new int[0x400], totalLevelSteps = new int[2];
    private readonly int[] pitchTable = new int[256], amplitudeTable = new int[256];
    private readonly int[][] pitchScale = new int[8][], amplitudeScale = new int[8][];
    private int curSlot, address;

    /// <summary>표본 메모리 읽기 (22비트 주소 → 바이트). 보드가 뱅크를 여기서 정한다.</summary>
    public Func<int, int> ReadByte = a => 0;
    public readonly bool[] Muted = new bool[Voices];
    public double SampleRate { get { return rate; } }

    public MultiPcm(double clock)
    {
        rate = (float)clock / 224;
        for (int i = 0; i < Voices; i++) slots[i] = new Slot();
        for (int level = 0; level < 0x80; level++)
        {
            float volDb = level * (-24.0f) / 64.0f;
            float totalLevel = MathF.Pow(10.0f, volDb / 20.0f) / 4.0f;
            for (int pan = 0; pan < 0x10; pan++)
            {
                float panLeft, panRight;
                if (pan == 0x8) { panLeft = 0; panRight = 0; }
                else if (pan == 0) { panLeft = 1; panRight = 1; }
                else if ((pan & 8) != 0)
                {
                    panLeft = 1;
                    int inv = 0x10 - pan;
                    panRight = (float)Math.Pow(10.0f, (inv * (-12.0f) / 4.0f) / 20.0f);
                    if ((inv & 7) == 7) panRight = 0;
                }
                else
                {
                    panRight = 1;
                    panLeft = (float)Math.Pow(10.0f, (pan * (-12.0f) / 4.0f) / 20.0f);
                    if ((pan & 7) == 7) panLeft = 0;
                }
                leftPan[(pan << 7) | level] = (int)Fixed(TL_SHIFT, panLeft * totalLevel);
                rightPan[(pan << 7) | level] = (int)Fixed(TL_SHIFT, panRight * totalLevel);
            }
        }
        for (int i = 0; i < 0x400; i++) freqStepTable[i] = Fixed(TL_SHIFT, rate * (1024.0f + i) / 1024.0f);
        for (int i = 4; i < 0x40; i++)
        {
            attackStep[i] = (uint)((float)(0x400 << EG_SHIFT) / (float)(BaseTimes[i] * 44100.0 / 1000.0));
            decayReleaseStep[i] = (uint)((float)(0x400 << EG_SHIFT) / (float)(BaseTimes[i] * 14.32833 * 44100.0 / 1000.0));
        }
        attackStep[0x3F] = 0x400 << EG_SHIFT;
        totalLevelSteps[0] = (int)(-(float)(0x80 << TL_SHIFT) / (78.2f * 44100.0f / 1000.0f));
        totalLevelSteps[1] = (int)((float)(0x80 << TL_SHIFT) / (78.2f * 2 * 44100.0f / 1000.0f));
        for (int i = 0; i < 0x400; i++)
        {
            float db = -(96.0f - (96.0f * i / 0x400));
            linearToExp[i] = (int)Fixed(TL_SHIFT, MathF.Pow(10.0f, db / 20.0f));
        }
        for (int i = 0; i < 256; i++)
        {
            pitchTable[i] = i < 64 ? i * 2 + 128 : i < 128 ? 383 - i * 2 : i < 192 ? 384 - i * 2 : i * 2 - 383;
            amplitudeTable[i] = i < 128 ? 255 - i * 2 : i * 2 - 256;
        }
        for (int t = 0; t < 8; t++)
        {
            pitchScale[t] = new int[256];
            for (int i = -128; i < 128; i++)
            {
                float value = PhaseScaleLimit[t] * i / 128.0f;
                pitchScale[t][i + 128] = (int)Fixed(LFO_SHIFT, MathF.Pow(2.0f, value / 1200.0f));
            }
            amplitudeScale[t] = new int[256];
            float limit = -AmplitudeScaleLimit[t];
            for (int i = 0; i < 256; i++)
            {
                float value = limit * i / 256.0f;
                amplitudeScale[t][i] = (int)Fixed(LFO_SHIFT, MathF.Pow(10.0f, value / 20.0f));
            }
        }
    }

    private static uint Fixed(int bits, float value) { return (uint)((float)(1 << bits) * value); }

    public void Reset() { foreach (var s in slots) s.Playing = false; curSlot = 0; address = 0; }

    // ------------------------------------------------------------ 레지스터

    public void Write(int offset, int data)
    {
        data &= 0xFF;
        switch (offset)
        {
            case 0: if (address < 11 && curSlot >= 0) WriteSlot(slots[curSlot], address, data); break;
            case 1: curSlot = ValueToChannel[data & 0x1F]; break;
            case 2: address = data; break;
        }
    }

    private int Rb(uint a) { return ReadByte((int)(a & 0x3FFFFF)) & 0xFF; }

    private void InitSample(Sample s, int index)
    {
        uint a = (uint)index * 12;
        s.Start = (uint)((Rb(a) << 16) | (Rb(a + 1) << 8) | Rb(a + 2));
        s.Format = (int)(s.Start >> 20) & 0xFE;
        s.Start &= 0x3FFFFF;
        s.Loop = (uint)((Rb(a + 3) << 8) | Rb(a + 4));
        s.End = (uint)(0x10000 - ((Rb(a + 5) << 8) | Rb(a + 6)));
        s.AttackReg = (Rb(a + 8) >> 4) & 0xF;
        s.Decay1Reg = Rb(a + 8) & 0xF;
        s.Decay2Reg = Rb(a + 9) & 0xF;
        s.DecayLevel = (Rb(a + 9) >> 4) & 0xF;
        s.ReleaseReg = Rb(a + 10) & 0xF;
        s.KeyRateScale = (Rb(a + 10) >> 4) & 0xF;
        s.LfoVibratoReg = Rb(a + 7);
        s.LfoAmplitudeReg = Rb(a + 11) & 0xF;
    }

    private void WriteSlot(Slot slot, int reg, int data)
    {
        slot.Regs[reg] = (byte)data;
        switch (reg)
        {
            case 0: slot.Pan = (uint)(data >> 4) & 0xF; slot.DspSend = data & 0xF; break;
            case 1:
                InitSample(slot.Sample, slot.Regs[1] | ((slot.Regs[2] & 1) << 8));
                slot.Regs[7] = (byte)((slot.Sample.AttackReg << 4) | slot.Sample.Decay1Reg);
                slot.Regs[8] = (byte)((slot.Sample.DecayLevel << 4) | slot.Sample.Decay2Reg);
                slot.Regs[9] = (byte)((slot.Sample.KeyRateScale << 4) | slot.Sample.ReleaseReg);
                WriteSlot(slot, 6, slot.Sample.LfoVibratoReg);
                WriteSlot(slot, 10, slot.Sample.LfoAmplitudeReg);
                if (slot.Playing) Retrigger(slot);
                break;
            case 2:
            case 3:
                slot.Octave = slot.Regs[3] >> 4;
                slot.Pitch = ((slot.Regs[3] & 0xF) << 6) | (slot.Regs[2] >> 2);
                UpdateStep(slot);
                break;
            case 4:
                if ((data & 0x80) != 0) { slot.Playing = true; Retrigger(slot); KeyOns++; }
                else if (slot.Playing)
                {
                    if (slot.Sample.ReleaseReg != 0xF) slot.EgState = RELEASE;
                    else slot.Playing = false;
                }
                break;
            case 5:
                slot.DestTotalLevel = (uint)(data >> 1) & 0x7F;
                if ((data & 1) == 0) slot.TotalLevelStep = (slot.TotalLevel >> TL_SHIFT) > slot.DestTotalLevel ? totalLevelSteps[0] : totalLevelSteps[1];
                else slot.TotalLevel = slot.DestTotalLevel << TL_SHIFT;
                break;
            case 6:
            case 10:
                slot.LfoFrequency = (slot.Regs[6] >> 3) & 7;
                slot.Vibrato = slot.Regs[6] & 7;
                slot.Tremolo = slot.Regs[10] & 7;
                if (data != 0)
                {
                    LfoComputeStep(slot.PitchLfo, slot.LfoFrequency, slot.Vibrato, false);
                    LfoComputeStep(slot.AmplitudeLfo, slot.LfoFrequency, slot.Tremolo, true);
                }
                break;
            case 7:
            case 8:
            case 9:
                slot.Sample.AttackReg = slot.Regs[7] >> 4;
                slot.Sample.Decay1Reg = slot.Regs[7] & 0xF;
                slot.Sample.DecayLevel = slot.Regs[8] >> 4;
                slot.Sample.Decay2Reg = slot.Regs[8] & 0xF;
                slot.Sample.KeyRateScale = slot.Regs[9] >> 4;
                slot.Sample.ReleaseReg = slot.Regs[9] & 0xF;
                EnvelopeCalc(slot);
                break;
        }
    }

    private void Retrigger(Slot slot)
    {
        slot.Offset = 0;
        slot.PrevSample = 0;
        slot.TotalLevel = slot.DestTotalLevel << TL_SHIFT;
        EnvelopeCalc(slot);
        slot.EgState = ATTACK;
        slot.EgVolume = (0x3FF - 0x2A0) << EG_SHIFT;
    }

    private void UpdateStep(Slot slot)
    {
        int oct = (slot.Octave - 1) & 0xF;
        uint pitch = freqStepTable[slot.Pitch];
        if ((oct & 8) != 0) pitch >>= 16 - oct; else pitch <<= oct;
        slot.Step = (uint)(pitch / rate);
    }

    private static uint GetRate(uint[] steps, int rate, int val)
    {
        if (val == 0) return steps[0];
        if (val == 0xF) return steps[0x3F];
        return steps[Math.Clamp(4 * val + rate, 0, 0x3F)];
    }

    private void EnvelopeCalc(Slot slot)
    {
        int octave = slot.Octave;
        if ((octave & 8) != 0) octave -= 16;
        int r = slot.Sample.KeyRateScale != 0xF ? (octave + slot.Sample.KeyRateScale) * 2 + ((slot.Pitch >> 9) & 1) : 0;
        slot.AttackRate = (int)GetRate(attackStep, r, slot.Sample.AttackReg);
        slot.Decay1Rate = (int)GetRate(decayReleaseStep, r, slot.Sample.Decay1Reg);
        slot.Decay2Rate = (int)GetRate(decayReleaseStep, r, slot.Sample.Decay2Reg);
        slot.ReleaseRate = (int)GetRate(decayReleaseStep, r, slot.Sample.ReleaseReg);
        slot.DecayLevel = 0xF - slot.Sample.DecayLevel;
    }

    private int EnvelopeUpdate(Slot slot)
    {
        switch (slot.EgState)
        {
            case ATTACK:
                slot.EgVolume += (int)(((long)((0x817 << (EG_SHIFT - 1)) - slot.EgVolume) * slot.AttackRate) >> 24);
                if (slot.EgVolume >= (0x3FF << EG_SHIFT))
                {
                    slot.EgState = DECAY1;
                    if (slot.Decay1Rate >= (0x400 << EG_SHIFT)) slot.EgState = DECAY2;
                    slot.EgVolume = 0x3FF << EG_SHIFT;
                }
                break;
            case DECAY1:
                slot.EgVolume -= slot.Decay1Rate;
                if (slot.EgVolume <= 0) slot.EgVolume = 0;
                if (slot.EgVolume >> (EG_SHIFT + 6) <= slot.DecayLevel) slot.EgState = DECAY2;
                break;
            case DECAY2:
                slot.EgVolume -= slot.Decay2Rate;
                if (slot.EgVolume <= 0) slot.EgVolume = 0;
                break;
            case RELEASE:
                slot.EgVolume -= slot.ReleaseRate;
                if (slot.EgVolume <= 0) { slot.EgVolume = 0; slot.Playing = false; }
                break;
            default: return 1 << TL_SHIFT;
        }
        return linearToExp[(slot.EgVolume >> EG_SHIFT) & 0x3FF];
    }

    private void LfoComputeStep(Lfo lfo, int freq, int scale, bool amplitude)
    {
        float step = LfoFreq[freq] * 256.0f / rate;
        lfo.PhaseStep = (uint)((float)(1 << LFO_SHIFT) * step);
        lfo.Table = amplitude ? amplitudeTable : pitchTable;
        lfo.Scale = amplitude ? amplitudeScale[scale] : pitchScale[scale];
    }

    private static int LfoStep(Lfo lfo)
    {
        if (lfo.Table == null) return 1 << TL_SHIFT;
        lfo.Phase = (ushort)(lfo.Phase + lfo.PhaseStep);
        int p = lfo.Table[(lfo.Phase >> LFO_SHIFT) & 0xFF];
        p = lfo.Scale[p];
        return p << (TL_SHIFT - LFO_SHIFT);
    }

    // ------------------------------------------------------------ 소리

    /// <summary>출력 표본 하나 (클럭 / 224). MAME처럼 ±32768로 자름.</summary>
    public void Step(out int left, out int right)
    {
        int smpl = 0, smpr = 0;
        for (int sl = 0; sl < Voices; sl++)
        {
            var slot = slots[sl];
            if (!slot.Playing) continue;
            int vol = (int)(((slot.TotalLevel >> TL_SHIFT) | (slot.Pan << 7)) & 0x7FF);
            uint spos = slot.Offset >> TL_SHIFT;
            uint step = slot.Step;
            int csample;
            int fpart = (int)(slot.Offset & ((1 << TL_SHIFT) - 1));
            if ((slot.Sample.Format & 4) != 0)
            {
                uint adr = slot.Sample.Start + (spos >> 1) * 3;
                csample = (spos & 1) == 0 ? (short)((Rb(adr) << 8) | ((Rb(adr + 1) & 0xF) << 4)) : (short)((Rb(adr + 2) << 8) | (Rb(adr + 1) & 0xF0));
            }
            else csample = (short)(Rb(slot.Sample.Start + spos) << 8);
            int sample = (csample * fpart + slot.PrevSample * ((1 << TL_SHIFT) - fpart)) >> TL_SHIFT;
            if (slot.Vibrato != 0) step = (uint)(step * (uint)LfoStep(slot.PitchLfo)) >> TL_SHIFT;
            slot.Offset += step;
            if ((spos ^ (slot.Offset >> TL_SHIFT)) != 0) slot.PrevSample = csample;
            if (slot.Offset >= (slot.Sample.End << TL_SHIFT)) slot.Offset -= (slot.Sample.End - slot.Sample.Loop) << TL_SHIFT;
            if ((slot.TotalLevel >> TL_SHIFT) != slot.DestTotalLevel) slot.TotalLevel = (uint)(slot.TotalLevel + slot.TotalLevelStep);
            if (slot.Tremolo != 0) sample = (sample * LfoStep(slot.AmplitudeLfo)) >> TL_SHIFT;
            sample = (sample * EnvelopeUpdate(slot)) >> 10;
            if (Muted[sl]) continue;
            smpl += (leftPan[vol] * sample) >> TL_SHIFT;
            smpr += (rightPan[vol] * sample) >> TL_SHIFT;
        }
        left = Math.Clamp(smpl, -32768, 32767);
        right = Math.Clamp(smpr, -32768, 32767);
    }

    // ------------------------------------------------------------ 진단 · 채널 보기

    public long KeyOns;
    /// <summary>진단: 울리는 슬롯마다 레지스터 · 표본 머리 · 엔벨로프.</summary>
    public string Describe()
    {
        var sb = new System.Text.StringBuilder();
        for (int i = 0; i < Voices; i++)
        {
            var s = slots[i];
            if (!s.Playing) continue;
            sb.Append(" [" + i + " regs " + BitConverter.ToString(s.Regs) + " start " + s.Sample.Start.ToString("X6") + " fmt " + s.Sample.Format.ToString("X2") + " loop " + s.Sample.Loop.ToString("X4") + " end " + s.Sample.End.ToString("X4")
                + " step " + s.Step + " eg " + s.EgState + ":" + (s.EgVolume >> EG_SHIFT) + " tl " + (s.TotalLevel >> TL_SHIFT) + " pan " + s.Pan + " byte " + Rb(s.Sample.Start + (s.Offset >> TL_SHIFT)).ToString("X2") + "]");
        }
        return sb.ToString();
    }
    public int Count { get { return Voices; } }
    public bool SlotActive(int n) { return slots[n].Playing; }
    public int SlotsUsed { get { int m = 0; for (int i = 0; i < Voices; i++) if (slots[i].Playing) m |= 1 << i; return m; } }
    /// <summary>재생 빠르기 (표본 하나 = 한 칸 → 440Hz로 셈).</summary>
    public double SlotFrequency(int n) { var s = slots[n]; return s.Playing ? 440.0 * s.Step / 4096.0 : 0; }
    public float SlotLevel(int n) { var s = slots[n]; return s.Playing ? (float)((s.EgVolume >> EG_SHIFT) / 1023.0 * Math.Pow(10, -(s.TotalLevel >> TL_SHIFT) * 24.0 / 64 / 20)) : 0; }
}
