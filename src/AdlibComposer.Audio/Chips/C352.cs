// Namco C352 — MAME src/devices/sound/c352.cpp (v2.0)를 C#으로 옮김.
// license:BSD-3-Clause, copyright-holders:R. Belmont, superctr
using System;

namespace AdlibComposer.Audio.Chips;

/// <summary>
/// 남코 C352: PCM 32목소리 (8비트 선형 · μ-law, 잡음), 4출력 (앞 왼 · 앞 오 · 뒤 왼 · 뒤 오), 표본율 = 클럭 / 288. 남코 System 11 · 12 · 22 · NB-1 · ND-1.
/// <para>레지스터 (16비트 낱말 번호): 목소리 × 8 (000h~0FFh): +0 앞 음량 (위 바이트 왼 · 아래 오), +1 뒤 음량, +2 주파수, +3 깃발, +4 뱅크, +5 시작, +6 끝, +7 반복.
/// 200h 제어, 202h에 쓰면 키온 · 키오프 실행. 표본 주소 = 뱅크 &lt;&lt; 16 | 자리 (24비트).</para>
/// </summary>
public sealed class C352
{
    public const int Voices = 32;
    private const int FlgBusy = 0x8000, FlgKeyOn = 0x4000, FlgKeyOff = 0x2000, FlgLoopHist = 0x0800,
        FlgPhaseRL = 0x0200, FlgPhaseFL = 0x0100, FlgPhaseFR = 0x0080, FlgLDir = 0x0040, FlgLink = 0x0020, FlgNoise = 0x0010,
        FlgMulaw = 0x0008, FlgFilter = 0x0004, FlgLoop = 0x0002, FlgReverse = 0x0001;

    private sealed class Voice
    {
        public uint Pos, Counter;
        public short Sample, LastSample;
        public ushort VolF, VolR, Freq, Flags, WaveBank, WaveStart, WaveEnd, WaveLoop;
        public readonly short[] CurrVol = new short[4];
    }

    private readonly Voice[] v = new Voice[Voices];
    private readonly short[] mulaw = new short[256];
    private ushort random = 0x1234, control;
    public byte[] Rom = Array.Empty<byte>();
    public readonly double Clock;
    public readonly int Divider;
    public double SampleRate => Clock / Divider;
    public readonly bool[] Muted = new bool[Voices];
    public long KeyOns;

    public C352(double clock, int divider = 288)
    {
        Clock = clock; Divider = divider;
        for (int i = 0; i < Voices; i++) v[i] = new Voice();
        int j = 0;
        for (int i = 0; i < 128; i++)
        {
            mulaw[i] = (short)(j << 5);
            if (i < 16) j += 1; else if (i < 24) j += 2; else if (i < 48) j += 4; else if (i < 100) j += 8; else j += 16;
        }
        for (int i = 0; i < 128; i++) mulaw[i + 128] = (short)((~mulaw[i]) & 0xffe0);
    }

    private byte ReadByte(uint a) { a &= 0xffffff; return a < Rom.Length ? Rom[a] : (byte)0; }

    private void Fetch(Voice x)
    {
        x.LastSample = x.Sample;
        if ((x.Flags & FlgNoise) != 0)
        {
            random = (ushort)((random >> 1) ^ ((-(random & 1)) & 0xfff6));
            x.Sample = (short)random;
            return;
        }
        byte s = ReadByte(x.Pos);
        x.Sample = (x.Flags & FlgMulaw) != 0 ? mulaw[s] : (short)((sbyte)s << 8);
        ushort pos = (ushort)(x.Pos & 0xffff);
        if ((x.Flags & FlgLoop) != 0 && (x.Flags & FlgReverse) != 0)
        {
            if ((x.Flags & FlgLDir) != 0 && pos == x.WaveLoop) x.Flags &= unchecked((ushort)~FlgLDir);
            else if ((x.Flags & FlgLDir) == 0 && pos == x.WaveEnd) x.Flags |= FlgLDir;
            x.Pos = (uint)(x.Pos + ((x.Flags & FlgLDir) != 0 ? -1 : 1));
        }
        else if (pos == x.WaveEnd)
        {
            if ((x.Flags & FlgLink) != 0 && (x.Flags & FlgLoop) != 0) { x.Pos = (uint)(x.WaveStart << 16) | x.WaveLoop; x.Flags |= FlgLoopHist; }
            else if ((x.Flags & FlgLoop) != 0) { x.Pos = (x.Pos & 0xff0000) | x.WaveLoop; x.Flags |= FlgLoopHist; }
            else { x.Flags |= FlgKeyOff; x.Flags &= unchecked((ushort)~FlgBusy); x.Sample = 0; }
        }
        else x.Pos = (uint)(x.Pos + ((x.Flags & FlgReverse) != 0 ? -1 : 1));
    }

    private static void Ramp(Voice x, int ch, int val)
    {
        int d = x.CurrVol[ch] - val;
        if (d != 0) x.CurrVol[ch] += (short)(d > 0 ? -1 : 1);
    }

    /// <summary>표본 하나: 앞 왼 · 앞 오 · 뒤 왼 · 뒤 오.</summary>
    public void Generate(out int fl, out int fr, out int rl, out int rr)
    {
        int o0 = 0, o1 = 0, o2 = 0, o3 = 0;
        for (int j = 0; j < Voices; j++)
        {
            var x = v[j];
            int s = 0;
            if ((x.Flags & FlgBusy) != 0)
            {
                int next = (int)x.Counter + x.Freq;
                if ((next & 0x10000) != 0) Fetch(x);
                if (((next ^ (int)x.Counter) & 0x18000) != 0)
                {
                    Ramp(x, 0, x.VolF >> 8); Ramp(x, 1, x.VolF & 0xff);
                    Ramp(x, 2, x.VolR >> 8); Ramp(x, 3, x.VolR & 0xff);
                }
                x.Counter = (uint)(next & 0xffff);
                s = x.Sample;
                if ((x.Flags & FlgFilter) == 0) s = (short)(x.LastSample + ((int)x.Counter * (x.Sample - x.LastSample) >> 16));
            }
            if (Muted[j]) continue;
            o0 += (((x.Flags & FlgPhaseFL) != 0 ? -s : s) * x.CurrVol[0]) >> 8;
            o2 += (((x.Flags & FlgPhaseRL) != 0 ? -s : s) * x.CurrVol[2]) >> 8;
            o1 += (((x.Flags & FlgPhaseFR) != 0 ? -s : s) * x.CurrVol[1]) >> 8;
            o3 += (((x.Flags & FlgPhaseFR) != 0 ? -s : s) * x.CurrVol[3]) >> 8;
        }
        fl = (short)(o0 >> 3); fr = (short)(o1 >> 3); rl = (short)(o2 >> 3); rr = (short)(o3 >> 3);
    }

    private ref ushort Reg(int offset)
    {
        var x = v[offset / 8];
        switch (offset % 8)
        {
            case 0: return ref x.VolF;
            case 1: return ref x.VolR;
            case 2: return ref x.Freq;
            case 3: return ref x.Flags;
            case 4: return ref x.WaveBank;
            case 5: return ref x.WaveStart;
            case 6: return ref x.WaveEnd;
            default: return ref x.WaveLoop;
        }
    }

    /// <summary>낱말 offset 읽기.</summary>
    public ushort Read(int offset)
    {
        if (offset < 0x100) return Reg(offset);
        if (offset == 0x200) return control;
        return 0;
    }

    /// <summary>낱말 offset 쓰기 (mask = 바이트 고름, FFFFh = 낱말).</summary>
    public void Write(int offset, ushort data, ushort mask = 0xffff)
    {
        if (offset < 0x100)
        {
            ref ushort r = ref Reg(offset);
            r = (ushort)((r & ~mask) | (data & mask));
        }
        else if (offset == 0x200) control = (ushort)((control & ~mask) | (data & mask));
        else if (offset == 0x202)
        {
            if (mask != 0xffff) return;
            for (int i = 0; i < Voices; i++)
            {
                var x = v[i];
                if ((x.Flags & FlgKeyOn) != 0)
                {
                    x.Pos = (uint)(x.WaveBank << 16) | x.WaveStart;
                    x.Sample = 0; x.LastSample = 0; x.Counter = 0xffff;
                    x.Flags |= FlgBusy;
                    x.Flags &= unchecked((ushort)~(FlgKeyOn | FlgLoopHist));
                    x.CurrVol[0] = x.CurrVol[1] = x.CurrVol[2] = x.CurrVol[3] = 0;
                    KeyOns++;
                }
                if ((x.Flags & FlgKeyOff) != 0)
                {
                    x.Flags &= unchecked((ushort)~(FlgBusy | FlgKeyOff));
                    x.Counter = 0xffff;
                }
            }
        }
    }

    public bool Active(int i) { return (v[i].Flags & FlgBusy) != 0; }
    public float Level(int i) { var x = v[i]; return (x.Flags & FlgBusy) == 0 ? 0 : Math.Min(1f, (Math.Abs((int)x.Sample) / 32768f) * (x.CurrVol[0] + x.CurrVol[1]) / 255f * 2); }
    /// <summary>재생 속도 비 (표본 하나에 몇 칸, 1 = 원래).</summary>
    public double Step(int i) { return v[i].Freq / 65536.0; }
}
