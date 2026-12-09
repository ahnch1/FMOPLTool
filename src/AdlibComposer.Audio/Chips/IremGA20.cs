// Irem GA20 — MAME src/devices/sound/iremga20.cpp (license:BSD-3-Clause, copyright-holders:Acho A. Tang, R. Belmont, Valley Bell)를 C#으로 옮김.
namespace AdlibComposer.Audio.Chips;

/// <summary>아이렘 GA20: 4채널 8비트 PCM (부호 없음, 00h = 끝), 롬 20비트 주소. 표본율 = 클럭 / 4.</summary>
public sealed class IremGA20
{
    public const int Voices = 4;
    public byte[] Rom = new byte[0x100000];
    public readonly double SampleRate;
    public readonly bool[] Muted = new bool[Voices];
    public long KeyOns;

    private readonly byte[] regs = new byte[0x20];
    private readonly int[] rate = new int[Voices], pos = new int[Voices], counter = new int[Voices], volume = new int[Voices];
    private readonly bool[] play = new bool[Voices];
    private readonly float[] level = new float[Voices];

    public IremGA20(double clock) { SampleRate = clock / 4; }

    public bool Active(int ch) { return play[ch]; }
    public float Level(int ch) { return level[ch]; }

    private byte RomAt(int a) { var r = Rom; return r.Length == 0 ? (byte)0 : r[(a & 0xFFFFF) % r.Length]; }

    /// <summary>한 표본 (MAME 단위: 넘겨줄 때 ÷ 4 하면 16비트).</summary>
    public int Generate()
    {
        int sum = 0;
        for (int ch = 0; ch < Voices; ch++)
        {
            if (!play[ch]) { level[ch] *= 0.999f; continue; }
            int sample = RomAt(pos[ch]);
            if (sample == 0) { play[ch] = false; continue; }
            int v = (sample - 0x80) * volume[ch];
            if (!Muted[ch]) sum += v;
            float a = System.Math.Abs(v) / 32768f;
            level[ch] = a > level[ch] ? a : level[ch] * 0.999f;
            counter[ch]--;
            if (counter[ch] <= rate[ch]) { pos[ch]++; counter[ch] = 0x100; }
        }
        return sum;
    }

    public void Write(int offset, byte data)
    {
        offset &= 0x1F;
        regs[offset] = data;
        int ch = offset >> 3;
        switch (offset & 7)
        {
            case 4: rate[ch] = data; break;
            case 5: volume[ch] = data * 256 / (data + 10); break;
            case 6:
                if ((data & 2) != 0)
                {
                    play[ch] = true; KeyOns++;
                    pos[ch] = (regs[ch << 3] | regs[ch << 3 | 1] << 8) << 4;
                    counter[ch] = 0x100;
                }
                else play[ch] = false;
                break;
        }
    }

    public byte Read(int offset)
    {
        offset &= 0x1F;
        return (offset & 7) == 7 ? (byte)(play[offset >> 3] ? 1 : 0) : (byte)0;
    }
}
