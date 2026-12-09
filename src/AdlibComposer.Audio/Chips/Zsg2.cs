// ZOOM ZSG-2 — MAME src/devices/sound/zsg2.cpp를 C#으로 옮김.
// license:BSD-3-Clause, copyright-holders:Olivier Galibert, R. Belmont, hap, superctr
using System;

namespace AdlibComposer.Audio.Chips;

/// <summary>
/// ZSG-2: 48채널 압축 표본 (4바이트 → 16비트 4표본, 2:1) + 강조 필터 · 저역 필터 · 볼륨 램프. 표본율 = 클럭 ÷ 768 (25MHz → 32,552Hz).
/// 출력 4개: 0 리버브 · 1 코러스 (DSP 효과 보냄), 2 왼쪽 · 3 오른쪽 (바로). 타이토 ZN · G-Net 사운드 (ZOOM 보드).
/// </summary>
public sealed class Zsg2
{
    private const ushort STATUS_ACTIVE = 0x8000;
    private const int EMPHASIS_INITIAL_BIAS = 0, EMPHASIS_FILTER_SHIFT = 16 - 10, EMPHASIS_ROUNDING = 0x20, EMPHASIS_OUTPUT_SHIFT = 1;

    private sealed class Chan
    {
        public readonly ushort[] v = new ushort[16];
        public ushort status;
        public uint cur_pos, step_ptr, step, start_pos, end_pos, loop_pos, page;
        public ushort vol, vol_initial, vol_target; public short vol_delta;
        public ushort output_cutoff, output_cutoff_initial, output_cutoff_target; public short output_cutoff_delta;
        public int emphasis_filter_state, output_filter_state;
        public readonly byte[] output_gain = new byte[4];
        public readonly short[] samples = new short[5];
    }

    private readonly Chan[] m_chan = new Chan[48];
    private readonly ushort[] m_gain_tab = new ushort[256];
    private readonly ushort[] m_reg = new ushort[32];
    private uint m_sample_count, m_read_address;
    private readonly uint[] mem;
    private readonly uint[] m_mem_copy;
    private readonly short[] m_full_samples;
    private readonly uint m_mem_blocks;

    public readonly int Clock;
    public double SampleRate => Clock / 768.0;
    /// <summary>채널 끔 (진단 · 채널 끄기).</summary>
    public readonly bool[] Muted = new bool[48];
    public long KeyOns;

    /// <param name="rom">표본 롬 (리틀 엔디언 32비트 블록).</param>
    public Zsg2(byte[] rom, int clock = 25000000)
    {
        Clock = clock;
        m_mem_blocks = (uint)(rom.Length / 4);
        mem = new uint[m_mem_blocks];
        for (int i = 0; i < m_mem_blocks; i++) mem[i] = BitConverter.ToUInt32(rom, i * 4);
        m_mem_copy = new uint[m_mem_blocks];
        m_full_samples = new short[m_mem_blocks * 4 + 4];
        for (int i = 0; i < 48; i++) m_chan[i] = new Chan();
        for (int i = 1; i < 32; i++) m_gain_tab[i] = (ushort)(Math.Pow(10, -(31 - i) / 20.0) * 65535.0);
        m_gain_tab[0] = 0;
        Reset();
    }

    public void Reset()
    {
        m_read_address = 0;
        control_w(4, 0xffff); control_w(5, 0xffff); control_w(6, 0xffff);
        for (int ch = 0; ch < 48; ch++)
            for (int reg = 0; reg < 0x10; reg++)
                chan_w(ch, reg, 0);
        m_sample_count = 0;
    }

    /// <summary>울리는 채널 수.</summary>
    public int Active { get { int n = 0; foreach (var c in m_chan) if ((c.status & STATUS_ACTIVE) != 0) n++; return n; } }

    private uint read_memory(uint offset) => offset >= m_mem_blocks ? 0 : mem[offset];

    private int prepare_samples(uint offset)
    {
        uint block = read_memory(offset);
        if (block == 0) return (int)m_mem_blocks * 4;
        if (block == m_mem_copy[offset]) return (int)offset * 4;
        m_mem_copy[offset] = block;
        int o = (int)offset * 4;
        int[] s =
        {
            (int)(block >> 8 & 0x7f),
            (int)(block >> 16 & 0x7f),
            (int)(block >> 24 & 0x7f),
            (int)((block >> (8 + 1) & 0x40) | (block >> (16 + 2) & 0x20) | (block >> (24 + 3) & 0x10) | (block & 0xf)),
        };
        int shift = (int)(block >> 4 & 0xf);
        for (int i = 0; i < 4; i++)
        {
            short v = (short)(s[i] << 9);
            m_full_samples[o + i] = (short)(v >> shift);
        }
        return o;
    }

    private void filter_samples(Chan ch)
    {
        int raw = prepare_samples(ch.page | ch.cur_pos);
        ch.samples[0] = ch.samples[4];
        for (int i = 0; i < 4; i++)
        {
            ch.emphasis_filter_state += m_full_samples[raw + i] - ((ch.emphasis_filter_state + EMPHASIS_ROUNDING) >> EMPHASIS_FILTER_SHIFT);
            int sample = ch.emphasis_filter_state >> EMPHASIS_OUTPUT_SHIFT;
            ch.samples[i + 1] = (short)Math.Clamp(sample, -32768, 32767);
        }
    }

    /// <summary>한 표본: out[0] 리버브 · [1] 코러스 · [2] 왼쪽 · [3] 오른쪽 (−32768~32767로 자름).</summary>
    public void Generate(int[] outp)
    {
        int m0 = 0, m1 = 0, m2 = 0, m3 = 0;
        for (int c = 0; c < 48; c++)
        {
            var elem = m_chan[c];
            if ((elem.status & STATUS_ACTIVE) == 0) continue;
            elem.step_ptr += elem.step;
            if ((elem.step_ptr & 0xffff0000) != 0)
            {
                if (++elem.cur_pos >= elem.end_pos)
                {
                    elem.cur_pos = elem.loop_pos;
                    if ((elem.cur_pos + 1) >= elem.end_pos)
                    {
                        elem.vol = 0;
                        elem.status = (ushort)(elem.status & ~STATUS_ACTIVE);
                        continue;
                    }
                }
                if (elem.cur_pos == elem.start_pos) elem.emphasis_filter_state = EMPHASIS_INITIAL_BIAS;
                elem.step_ptr &= 0xffff;
                filter_samples(elem);
            }
            int sample_pos = (int)(elem.step_ptr >> 14 & 3);
            int sample = elem.samples[sample_pos];
            sample += ((int)(ushort)(elem.step_ptr << 2 & 0xffff) * (short)(elem.samples[sample_pos + 1] - sample)) >> 16;
            elem.output_filter_state += (sample - (elem.output_filter_state >> 16)) * elem.output_cutoff;
            sample = elem.output_filter_state >> 16;
            if (elem.output_cutoff == 0) elem.output_filter_state >>= 1;
            sample = (sample * elem.vol) >> 16;
            if (!Muted[c])
            {
                m0 += Out(sample, elem.output_gain[0]);
                m1 += Out(sample, elem.output_gain[1]);
                m2 += Out(sample, elem.output_gain[2]);
                m3 += Out(sample, elem.output_gain[3]);
            }
            if ((m_sample_count & 1) != 0)
            {
                elem.vol = ramp(elem.vol, elem.vol_target, elem.vol_delta);
                elem.output_cutoff = ramp(elem.output_cutoff, elem.output_cutoff_target, elem.output_cutoff_delta);
            }
        }
        outp[0] = Math.Clamp(m0, -32768, 32767); outp[1] = Math.Clamp(m1, -32768, 32767);
        outp[2] = Math.Clamp(m2, -32768, 32767); outp[3] = Math.Clamp(m3, -32768, 32767);
        m_sample_count++;
    }

    private int Out(int sample, byte gain)
    {
        int s = (gain & 0x80) != 0 ? -sample : sample;
        return (s * m_gain_tab[gain & 0x1f]) >> 16;
    }

    private void chan_w(int ch, int reg, ushort data)
    {
        var c = m_chan[ch];
        switch (reg)
        {
            case 0x0: c.start_pos = (c.start_pos & 0xff00) | (uint)(data >> 8 & 0xff); break;
            case 0x1: c.start_pos = (c.start_pos & 0x00ff) | (uint)(data << 8 & 0xff00); c.page = (uint)(data << 8 & 0xff0000); break;
            case 0x3: c.status = (ushort)((c.status & 0x8000) | (data & 0x7fff)); break;
            case 0x4: c.step = (uint)data + 1; break;
            case 0x5: c.loop_pos = (c.loop_pos & 0xff00) | (uint)(data & 0xff); c.output_gain[3] = (byte)(data >> 8); break;
            case 0x6: c.end_pos = data; break;
            case 0x7: c.loop_pos = (c.loop_pos & 0x00ff) | (uint)(data << 8 & 0xff00); c.output_gain[2] = (byte)(data >> 8); break;
            case 0x8: c.output_cutoff_initial = data; break;
            case 0x9: c.output_cutoff = data; break;
            case 0xa: c.vol_initial = data; break;
            case 0xb: c.vol = data; break;
            case 0xc: c.output_cutoff_target = data; break;
            case 0xd: c.output_gain[1] = (byte)(data >> 8); c.output_cutoff_delta = get_ramp((byte)data); break;
            case 0xe: c.vol_target = data; break;
            case 0xf: c.output_gain[0] = (byte)(data >> 8); c.vol_delta = get_ramp((byte)data); break;
        }
        c.v[reg] = data;
    }

    private ushort chan_r(int ch, int reg)
    {
        var c = m_chan[ch];
        return reg switch
        {
            0x3 => c.status,
            0x9 => c.output_cutoff,
            0xb => (ushort)(c.vol >> 3),
            _ => c.v[reg],
        };
    }

    private static short get_ramp(byte val)
    {
        short frac = (short)(val << 12);
        frac = (short)(((frac >> 12) ^ 8) << (val >> 4));
        return (short)(frac >> 4);
    }

    private static ushort ramp(ushort current, ushort target, short delta)
    {
        int rampval = current + delta;
        if (delta < 0 && rampval < target) rampval = target;
        else if (delta >= 0 && rampval > target) rampval = target;
        return (ushort)rampval;
    }

    private void control_w(int reg, ushort data)
    {
        switch (reg)
        {
            case 0x00: case 0x01: case 0x02:
            {
                int b = (reg & 3) << 4;
                for (int i = 0; i < 16; i++)
                {
                    if ((data & (1 << i)) == 0) continue;
                    var c = m_chan[b | i];
                    c.status |= STATUS_ACTIVE;
                    c.cur_pos = c.start_pos - 1;
                    c.step_ptr = 0x10000;
                    c.vol = 0;
                    c.vol_delta = 0x0400;
                    c.output_cutoff = c.output_cutoff_initial;
                    c.output_filter_state = 0;
                    KeyOns++;
                }
                break;
            }
            case 0x04: case 0x05: case 0x06:
            {
                int b = (reg & 3) << 4;
                for (int i = 0; i < 16; i++)
                {
                    if ((data & (1 << i)) == 0) continue;
                    var c = m_chan[b | i];
                    c.vol = 0;
                    c.status = (ushort)(c.status & ~STATUS_ACTIVE);
                }
                break;
            }
            case 0x1c: m_read_address = (m_read_address & 0x3fffc000) | ((uint)data >> 2 & 0x00003fff); break;
            case 0x1d: m_read_address = (m_read_address & 0x00003fff) | ((uint)data << 14 & 0x3fffc000); break;
            default: if (reg < 0x20) m_reg[reg] = data; break;
        }
    }

    private ushort control_r(int reg)
    {
        switch (reg)
        {
            case 0x14: return 0;
            case 0x1e: return (ushort)(read_memory(m_read_address) & 0xffff);
            case 0x1f: return (ushort)(read_memory(m_read_address) >> 16);
            default: return reg < 0x20 ? m_reg[reg] : (ushort)0;
        }
    }

    /// <summary>16비트 쓰기 (offset = 워드 번호, 0~3FFh).</summary>
    public void Write(int offset, ushort data)
    {
        if (offset < 0x300) chan_w(offset >> 4, offset & 0xf, data);
        else control_w(offset - 0x300, data);
    }

    public ushort Read(int offset) => offset < 0x300 ? chan_r(offset >> 4, offset & 0xf) : control_r(offset - 0x300);
}
