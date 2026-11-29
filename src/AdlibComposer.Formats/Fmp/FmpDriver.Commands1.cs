using System;

namespace AdlibComposer.Formats.Fmp;

// fmdriver_fmp.c 옮김 (1) — 상태 · 도우미 · 명령 62h~79h 앞부분.
internal sealed partial class FmpDriver
{
    public const int PART_FM_1 = 0, PART_FM_2 = 1, PART_FM_3 = 2, PART_FM_4 = 3, PART_FM_5 = 4, PART_FM_6 = 5, PART_FM_EX1 = 6, PART_FM_EX2 = 7, PART_FM_EX3 = 8,
        PART_PPZ8_1 = 9, PART_RESERVED = 17, PART_SSG_1 = 18, PART_SSG_2 = 19, PART_SSG_3 = 20, PART_ADPCM = 21, PART_NUM = 22;
    public const int DATA_FM_1 = 0, DATA_SSG_1 = 6, DATA_RHYTHM = 9, DATA_ADPCM = 10, DATA_FM_EX1 = 11, DATA_NUM = 14;
    private const int LFO_P = 0, LFO_Q = 1, LFO_R = 2;
    private const int LFOWF_TRIANGLE = 0, LFOWF_SAWTOOTH = 1, LFOWF_SQUARE = 2, LFOWF_LINEAR = 3, LFOWF_STAIRCASE = 4, LFOWF_TRIANGLE2 = 5, LFOWF_RANDOM = 6;
    private const int OPNA_DTMUL = 0x30, OPNA_TL = 0x40, OPNA_KSAR = 0x50, OPNA_AMDR = 0x60, OPNA_SR = 0x70, OPNA_SLRR = 0x80, OPNA_SSGEG = 0x90,
        OPNA_FNUM1 = 0xa0, OPNA_BLKFNUM2 = 0xa4, OPNA_FBALG = 0xb0, OPNA_LRAMSPMS = 0xb4;

    // ---- fmdriver_work 쪽
    private readonly IOpnaBus opna;
    private readonly IPpz8 ppz8;
    public byte WorkTimerb;
    public byte WorkLoopCnt;   // fmdriver_work.loop_cnt (uint8: 끝 = 0xff)
    public uint TimerbCnt, TimerbCntLoop;
    public bool Playing;

    // ---- driver_fmp
    private byte[] data;
    private ushort datalen;
    private byte timerb;
    private byte sync_data;
    private ushort sync_cnt;
    private bool st_looped, st_stopped;
    private ushort total_clocks;
    private byte clock_divider, fm_vol, loop_cnt, timerb_bak, ssg_mix, timer_ch3, ssg_noise_freq, ssg_mix_se;
    private bool se_proc;
    private byte loop_dec, loop_times, data_version, bar_tickcnt, fm3_slot_keyon, fm3_alg;
    private ushort part_playing_bit, part_loop_bit;
    private readonly short[] ch3_se_freqdiff = new short[4];
    private ushort adpcm_deltat;
    private byte adpcm_c1;
    private readonly ushort[] adpcm_startaddr = new ushort[0x80], adpcm_endaddr = new ushort[0x80];
    public string PpzName = "", PviName = "";
    private readonly FmpPart[] parts = new FmpPart[PART_NUM];
    // rhythm
    private byte rh_mask, rh_len_cnt, rh_default_len, rh_tl_volume;
    private readonly byte[] rh_volumes = new byte[6], rh_pans = new byte[6];
    private byte rh_sync;
    private bool rh_status;
    private readonly FmpPart rh_part = new FmpPart();
    // datainfo
    private readonly ushort[] partptr = new ushort[DATA_NUM], loopptr = new ushort[DATA_NUM];
    private byte di_bar;
    private ushort fmtoneptr, ssgtoneptr, adpcmptr;
    private bool di_q, di_ppz, di_lfo_octave_fix;
    private byte rand71;
    // pdzf
    private byte pdzf_mode;
    private readonly byte[,] pdzf_rh_voice = new byte[2, 2];
    private readonly sbyte[] pdzf_rh_pan = new sbyte[2];
    private readonly byte[] pdzf_rh_note = new byte[2];
    private readonly bool[] pdzf_rh_enabled = new bool[2];
    private byte pdzf_rhythm_current_note;
    public readonly string[] Comment = { "", "", "" };

    public FmpDriver(IOpnaBus opna, IPpz8 ppz8)
    {
        this.opna = opna;
        this.ppz8 = ppz8;
        for (int i = 0; i < PART_NUM; i++) parts[i] = new FmpPart();
    }

    private static sbyte U8s8(int v) { return (sbyte)(byte)v; }
    private static short U16s16(int v) { return (short)(ushort)v; }
    private int Read16(int at) { return at + 1 < data.Length && at >= 0 ? data[at] | data[at + 1] << 8 : 0; }
    private byte D(int at) { return at >= 0 && at < data.Length ? data[at] : (byte)0; }
    private void Wr(int addr, int val) { opna.Write(addr, val & 0xff); }

    private byte fmp_rand71()
    {
        byte val = rand71;
        rand71 = (byte)((val >> 1) | ((((val >> 7) ^ (val >> 5) ^ (val >> 4) ^ (val >> 3) ^ 1) & 1) << 7));
        return rand71;
    }

    private byte cmdload(FmpPart part)
    {
        if (part.current_ptr >= datalen) { part.current_ptr = 0xffff; return 0x74; }
        return data[part.current_ptr++];
    }

    private byte cmdload_rhythm(FmpPart part)
    {
        if (part.current_ptr >= datalen) { part.current_ptr = 0xffff; return 0x93; }
        return data[part.current_ptr++];
    }

    private ushort cmdload16(FmpPart part)
    {
        int v = cmdload(part);
        v |= cmdload(part) << 8;
        return (ushort)v;
    }

    private void fm_reg_write(FmpPart part, int addr, int val)
    {
        int outaddr = part.opna_keyon_out & 0x3;
        if ((part.opna_keyon_out & 0x4) != 0) outaddr += 0x100;
        outaddr += addr;
        Wr(outaddr, val);
    }

    private static readonly ushort[] fmFreqTab = { 0x026a, 0x028f, 0x02b6, 0x02df, 0x030b, 0x0339, 0x036a, 0x039e, 0x03d5, 0x0410, 0x044e, 0x048f };
    private static ushort fmp_fm_freq(int note) { note &= 0xff; return (ushort)(fmFreqTab[note % 0xc] + ((note / 0xc) << (3 + 8))); }
    private static int fmp_ssg_octave(int note) { return (note & 0xff) / 0xc; }
    private static readonly ushort[] ppzFreqTab = { 0x8000, 0x87a6, 0x8fb3, 0x9838, 0xa146, 0xaade, 0xb4ff, 0xbfcc, 0xcb34, 0xd747, 0xe418, 0xf1a5 };
    private static ushort fmp_ppz_freq(int note) { return ppzFreqTab[(note & 0xff) % 0xc]; }
    private static readonly ushort[] ssgFreqTab = { 0x0ee8, 0x0e12, 0x0d48, 0x0c89, 0x0bd5, 0x0b2b, 0x0a8a, 0x09f3, 0x0964, 0x08dd, 0x085e, 0x07e6 };
    private static ushort fmp_part_ssg_freq(FmpPart part, int note)
    {
        ushort freq = part.ef_ppz ? fmp_ppz_freq(note) : ssgFreqTab[(note & 0xff) % 0xc];
        return (ushort)(part.detune + freq);
    }
    private static readonly ushort[,] adpcmFreqTab =
    {
        { 0xdb22, 0xdd53, 0xdfa6, 0xe21c, 0xe4b7, 0xe777, 0xea65, 0xed7f, 0xf0c8, 0xf443, 0xf7f4, 0xfbdc },
        { 0x0000, 0x0463, 0x0909, 0x0df6, 0x132d, 0x1864, 0x1e8a, 0x24bd, 0x2b4e, 0x3244, 0x39a3, 0x4173 },
        { 0x49ba, 0x527e, 0x5bc8, 0x65a0, 0x700d, 0x7b19, 0x86cc, 0x9336, 0xa057, 0xae42, 0xbd01, 0xcca2 },
        { 0xc8b4, 0xc9cc, 0xcaf5, 0xcc30, 0xcd7e, 0xcedf, 0xd056, 0xd1e3, 0xd387, 0xd544, 0xd71c, 0xd911 }
    };
    private static ushort fmp_adpcm_freq(int note)
    {
        note &= 0xff;
        int octave = ((note / 0xc) - 3) & 3;
        return adpcmFreqTab[octave, note % 0xc];
    }

    private static byte pdzf_vol_clamp(int v, int ev)
    {
        int ret = (byte)v + U8s8(ev);
        if (ret < 0) ret = 0;
        if (ret > 0xf) ret = 0xf;
        return (byte)ret;
    }

    private void pdzf_vol_update(FmpPart part)
    {
        part.pz_vol = (byte)(part.ty_fm ? (0x7f - part.current_vol) & 0xf : part.current_vol - 1);
        if (part.pz_mode != 0)
        {
            int envvol = part.lf_q ? part.pz_env_vol : 0;
            ppz8?.ChannelVolume(part.pz_ppz8_channel, pdzf_vol_clamp(part.pz_vol, envvol));
        }
    }

    private void part_fm_vol(FmpPart part)
    {
        pdzf_vol_update(part);
        byte pvol = (byte)(part.actual_vol + fm_vol);
        if ((pvol & 0x80) != 0) pvol = (byte)((fm_vol & 0x80) != 0 ? 0 : 0x7f);
        for (int s = 0; s < 4; s++)
        {
            if ((part.slot_vol_mask & (1 << s)) == 0) continue;
            byte svol = (byte)(pvol - part.slot_rel_vol[s]);
            if ((svol & 0x80) != 0) svol = (byte)((part.slot_rel_vol[s] & 0x80) != 0 ? 0x7f : 0);
            if (data_version >= 6)
            {
                svol = (byte)(svol + part.tone_tl[s]);
                if ((svol & 0x80) != 0) svol = 0x7f;
            }
            if ((part.slot_mask & (1 << s)) == 0) fm_reg_write(part, OPNA_TL + 4 * s, svol);
        }
    }

    private void set_timer_ch3() { Wr(0x27, timer_ch3 | 0x2a); }
    private void set_tempo() { Wr(0x26, timerb); set_timer_ch3(); }

    private void keyoff_fm(FmpPart part)
    {
        int o = part.opna_keyon_out;
        if (part.ty_fm_3)
        {
            fm3_slot_keyon &= (byte)(part.slot_mask | 0x0f);
            o |= fm3_slot_keyon;
        }
        Wr(0x28, o);
    }

    private void keyoff(FmpPart part)
    {
        part.ext_keyon = 0;
        part.st_tie_cont = false;
        if (part.ty_adpcm) return;
        if (!part.ty_ssg) keyoff_fm(part);
        else
        {
            part.ssg_curr_vol = 0xff;
            if (part.env.release_rate == 0) part.actual_vol = 0;
            part.ef_portamento = true;
            part.ef_attack = false;
        }
        if (part.pz_mode != 0)
        {
            part.pz_keyon = false;
            if (part.lf_q && part.pz_env_rr != 0) { part.pz_env_status = FmpPart.ENV_REL; part.pz_env_cnt = part.pz_env_rr; }
            else { part.pz_env_status = FmpPart.ENV_OFF; ppz8?.ChannelStop(part.pz_ppz8_channel); }
        }
    }

    private bool cmd62_tempo(FmpPart part)
    {
        byte tempo = cmdload(part);
        timerb_bak = tempo;
        timerb = tempo;
        WorkTimerb = timerb;
        set_tempo();
        return true;
    }

    private bool cmd63_vol_d_fm(FmpPart part)
    {
        byte vol = cmdload(part);
        part.current_vol = vol;
        part.actual_vol = vol;
        part_fm_vol(part);
        return true;
    }

    private void ssg_ppz8_pdzf_mode_update(FmpPart part)
    {
        byte prev_mode = part.pz_mode;
        int mask = (9 << part.opna_keyon_out) & 0xff;
        if ((ssg_mix & mask) == mask) { part.ef_ppz = true; part.pz_mode = 0; }
        else
        {
            part.ef_ppz = false;
            if (pdzf_mode == 2) part.pz_mode = (byte)((part.envbak.startvol != 0 || part.envbak.attack_rate != 0) ? 0 : 2);
        }
        if (prev_mode != 0 && part.pz_mode == 0)
        {
            part.pz_keyon = false;
            ppz8?.ChannelStop(part.pz_ppz8_channel);
        }
    }

    private bool cmd63_mix_ssg(FmpPart part)
    {
        byte val = cmdload(part);
        if ((val & 0x80) != 0)
        {
            ssg_mix &= val;
            val = cmdload(part);
            ssg_mix |= val;
            ssg_ppz8_pdzf_mode_update(part);
            Wr(0x07, ssg_mix);
        }
        else
        {
            cmdload(part);
            cmdload16(part);
        }
        return true;
    }

    private bool cmd63_vol_d_adpcm(FmpPart part)
    {
        byte vol = cmdload(part);
        part.current_vol = vol;
        part.actual_vol = vol;
        Wr(0x10b, vol);
        return true;
    }

    private bool cmd64_loop(FmpPart part)
    {
        byte loop = cmdload(part);
        if (--loop != 0)
        {
            data[part.current_ptr - 1] = loop;
            ushort ptr_diff = cmdload16(part);
            part.current_ptr = (ushort)(part.current_ptr - ptr_diff);
        }
        else
        {
            part.current_ptr = (ushort)(part.current_ptr + 3);
            if (part.current_ptr < datalen) data[part.current_ptr - 4] = data[part.current_ptr - 1];
        }
        return true;
    }

    private bool cmd65_loopend(FmpPart part)
    {
        ushort ptr_diff = cmdload16(part);
        int at = part.current_ptr + ptr_diff - 4;
        if (at >= datalen) part.current_ptr = 0xffff;
        else if (data[at] == 1)
        {
            part.current_ptr = (ushort)(part.current_ptr + ptr_diff);
            data[part.current_ptr - 4] = data[part.current_ptr - 1];
        }
        return true;
    }

    private bool cmd66_tie(FmpPart part) { part.st_tie = true; part.st_slur = false; return true; }

    private bool cmd67_q(FmpPart part)
    {
        if (di_q) part.gate_cnt = cmdload(part);
        else part.gate_cmp = cmdload(part);
        return true;
    }

    private static uint ppz8_note_freq(int note)
    {
        uint freq = fmp_ppz_freq(note);
        int octave = (note & 0xff) / 0xc;
        if (octave > 4) freq <<= octave - 4; else freq >>= 4 - octave;
        return freq;
    }

    private bool cmd68_pitchbend(FmpPart part)
    {
        byte note = cmdload(part);
        note = (byte)(note + part.note_diff);
        if (note > 0x60) note = 0;
        part.pit_target_note = note;
        ushort freq;
        if (!part.ty_ssg) freq = fmp_fm_freq(note);
        else freq = (ushort)(fmp_part_ssg_freq(part, note) >> fmp_ssg_octave(note));
        part.pit_target_freq = freq;
        part.pit_delay = cmdload(part);
        part.pit_speed = cmdload(part);
        part.pit_speed_cnt = part.pit_speed;
        part.pz_pit_target_note = note;
        part.pz_pit_target_freq = ppz8_note_freq(note);
        part.pz_pit_delay = part.pit_delay;
        part.pz_pit_speed = part.pit_speed;
        part.pz_pit_speed_cnt = part.pit_speed_cnt;
        byte rate = cmdload(part);
        part.pz_pit_rate = rate;
        if (!part.ty_fm) rate = (byte)-rate;
        part.pit_rate = rate;
        part.st_pitchbend = true;
        part.pz_pit_on = true;
        part.pz_pit_pitchdiff = 0;
        return true;
    }

    private bool cmd68_adpcm(FmpPart part) { cmdload(part); return true; }

    private static readonly byte[] fmVolTbl = { 64, 59, 56, 52, 48, 42, 40, 37, 34, 32, 29, 26, 24, 21, 18, 16 };

    private bool cmd69_vol_fm(FmpPart part)
    {
        byte index = cmdload(part);
        byte vol = index < 16 ? fmVolTbl[index] : (byte)0x7f;
        part.current_vol = vol;
        part.actual_vol = vol;
        part_fm_vol(part);
        return true;
    }

    private void ppz8_vol(FmpPart part)
    {
        byte vol = (byte)(part.current_vol - 1);
        if (vol > 0xf) vol = 0xf;
        ppz8?.ChannelVolume(part.opna_keyon_out, vol);
    }

    private void ssg_vol(FmpPart part)
    {
        pdzf_vol_update(part);
        if (!part.ef_ppz)
        {
            byte vol = part.current_vol;
            part.ssg_vol = (byte)((((uint)(vol - 1)) << 8) / vol);
        }
        else ppz8_vol(part);
    }

    private bool cmd69_vol_ssg(FmpPart part)
    {
        part.current_vol = (byte)(cmdload(part) + 1);
        if (part.current_vol == 0) part.current_vol = 1;
        ssg_vol(part);
        return true;
    }

    private bool cmd69_adpcm(FmpPart part) { cmdload(part); return true; }

    private void fm_relvol(FmpPart part, int vol)
    {
        vol &= 0xff;
        byte newvol = (byte)(part.current_vol - vol);
        if ((newvol & 0x80) != 0) newvol = (byte)((vol & 0x80) != 0 ? 0x7f : 0);
        part.current_vol = newvol;
        part.actual_vol = newvol;
        part_fm_vol(part);
    }

    private bool cmd6a_voldec_fm(FmpPart part) { fm_relvol(part, -3); return true; }
    private bool cmd6b_volinc_fm(FmpPart part) { fm_relvol(part, 3); return true; }

    private bool cmd6a_voldec_ssg(FmpPart part)
    {
        if (part.current_vol > 1) part.current_vol--;
        if (part.current_vol == 0) part.current_vol = 1;
        ssg_vol(part);
        return true;
    }

    private bool cmd6b_volinc_ssg(FmpPart part)
    {
        if (part.current_vol < 0x10) part.current_vol++;
        ssg_vol(part);
        return true;
    }

    private void adpcm_relvol(FmpPart part, int vol)
    {
        vol &= 0xff;
        ushort relvol = (ushort)vol;
        if ((vol & 0x80) != 0) relvol |= 0xff00;
        ushort newvol = (ushort)(part.current_vol + relvol);
        if ((newvol & 0x100) != 0) newvol = (ushort)((vol & 0x80) != 0 ? 0 : 0xff);
        part.current_vol = (byte)newvol;
        part.actual_vol = (byte)newvol;
        Wr(0x10b, newvol);
    }

    private bool cmd6a_voldec_adpcm(FmpPart part) { adpcm_relvol(part, -3); return true; }
    private bool cmd6b_volinc_adpcm(FmpPart part) { adpcm_relvol(part, 3); return true; }
    private bool cmd6c_kondelay(FmpPart part) { part.keyon_delay = cmdload(part); return true; }

    private bool cmd6d_detune(FmpPart part)
    {
        ushort detune = cmdload(part);
        if ((detune & 0x80) != 0) detune |= 0xff00;
        part.detune = detune;
        return true;
    }

    private bool cmd6e_poke(FmpPart part)
    {
        int port = cmdload(part);
        byte val = cmdload(part);
        if ((part.opna_keyon_out & 0x04) != 0) port |= 0x100;
        Wr(port, val);
        return true;
    }

    private static void part_sync(FmpPart part) { if (part.sync != 1) part.sync = 0; }

    private bool cmd6f_sync(FmpPart part)
    {
        byte val = cmdload(part);
        if ((val & 0x80) == 0)
        {
            for (int i = 0; i < 3; i++) if ((val & (1 << i)) != 0) part_sync(parts[PART_FM_1 + i]);
            for (int i = 0; i < 3; i++) if ((val & (1 << (i + 3))) != 0) part_sync(parts[PART_SSG_1 + i]);
        }
        else
        {
            for (int i = 0; i < 3; i++) if ((val & (1 << i)) != 0) part_sync(parts[PART_FM_4 + i]);
            if ((val & (1 << 3)) != 0) part_sync(parts[PART_ADPCM]);
            if ((val & (1 << 4)) != 0) { if (rh_sync != 1) rh_sync = 0; }
        }
        return true;
    }

    private bool cmd70_wait(FmpPart part) { part.sync = 2; return false; }

    private static readonly byte[] alg_vol_tbl = { 0x8, 0x8, 0x8, 0x8, 0xc, 0xe, 0xe, 0xf };

    private bool cmd71_tone_fm(FmpPart part)
    {
        byte tone = cmdload(part);
        part.tone = tone;
        for (int i = 0; i < 4; i++)
        {
            if ((part.slot_mask & (1 << i)) != 0) continue;
            fm_reg_write(part, OPNA_SLRR + 4 * i, 0x0f);
        }
        for (int i = 0; i < 4; i++) part.slot_rel_vol[i] = 0;
        int tp = (ushort)(fmtoneptr + tone * 25);
        for (int i = 0; i < 4; i++) part.tone_tl[i] = D(tp + 4 + i);
        for (int p = 0; p < 6; p++)
            for (int s = 0; s < 4; s++)
            {
                if ((part.slot_mask & (1 << s)) != 0) continue;
                fm_reg_write(part, OPNA_DTMUL + p * 0x10 + 4 * s, D(tp + p * 4 + s));
            }
        byte fbalg = D(tp + 0x18);
        if (part.ty_fm_3 && (part.slot_mask & 1) != 0) fbalg = (byte)((fbalg & 0x38) | (fm3_alg & 0x07));
        fm_reg_write(part, OPNA_FBALG, fbalg);
        if (part.ty_fm_3) fm3_alg = (byte)(fbalg & 0x07);
        part.slot_vol_mask = alg_vol_tbl[fbalg & 0x7];
        part_fm_vol(part);
        return true;
    }

    private static void envreset_ssg(FmpPart part) { part.env.CopyFrom(part.envbak); }

    private bool cmd71_envreset_ssg(FmpPart part) { cmdload(part); envreset_ssg(part); return true; }

    private bool cmd71_tone_adpcm(FmpPart part)
    {
        byte tone = cmdload(part);
        part.tone = tone;
        if ((tone & 0x80) == 0)
        {
            int ap = (ushort)(adpcmptr + 6 * tone);
            if (ap + 6 <= datalen)
            {
                part.ad_startaddr = (ushort)Read16(ap);
                part.ad_endaddr = (ushort)Read16(ap + 2);
                part.ad_deltat = (ushort)Read16(ap + 4);
            }
        }
        else
        {
            tone &= 0x7f;
            part.ad_startaddr = adpcm_startaddr[tone];
            part.ad_endaddr = adpcm_endaddr[tone];
            part.ad_deltat = adpcm_deltat;
        }
        return true;
    }

    private bool cmd72_deflen(FmpPart part) { part.default_len = cmdload(part); return true; }
    private bool cmd73_relvol_fm(FmpPart part) { fm_relvol(part, cmdload(part)); return true; }

    private bool cmd73_noise_ssg(FmpPart part)
    {
        byte val = cmdload(part);
        part.ef_noise = true;
        if ((val & 0x80) != 0) part.ef_noise = false;
        else { ssg_noise_freq = val; Wr(0x06, val); }
        return true;
    }

    private bool cmd73_relvol_adpcm(FmpPart part) { adpcm_relvol(part, cmdload(part)); return true; }

    private bool cmd74_loop(FmpPart part)
    {
        part_loop_bit = (ushort)(part_loop_bit & ~part.part_bit);
        if (part_loop_bit == 0)
        {
            if (--loop_dec == 0) st_looped = true;
            loop_cnt++;
            WorkLoopCnt = loop_cnt;
            TimerbCntLoop = 0;
            part_loop_bit = part_playing_bit;
        }
        ushort ptr = part.loop_ptr;
        if (ptr != 0xffff) { part.current_ptr = ptr; return true; }
        part_loop_bit = (ushort)(part_loop_bit & ~part.part_bit);
        part_playing_bit = (ushort)(part_playing_bit & ~part.part_bit);
        if (part_playing_bit == 0)
        {
            st_stopped = true;
            st_looped = true;
            WorkLoopCnt = 0xff;
        }
        if (!part.ty_rhythm)
        {
            part.prev_note = 0x61;
            part.pz_prev_note = 0x61;
            part.st_off = true;
            if (part.ty_ssg) part.actual_vol = 0;
            keyoff(part);
        }
        else rh_status = true;
        return false;
    }

    private bool cmd75_lfo(FmpPart part)
    {
        byte val = cmdload(part);
        if ((val & 0x80) != 0)
        {
            bool set = (val & 0x40) != 0;
            if ((val & 1) != 0) part.lf_e = set;
            if ((val & 2) != 0) part.lf_w = set;
            if ((val & 4) != 0) part.lf_a = set;
            if ((val & 8) != 0) part.lf_r = set;
            if ((val & 16) != 0) part.lf_q = set;
            if ((val & 32) != 0) part.lf_p = set;
            if (!set)
            {
                part.pz_lfodiff = 0;
                if (!part.ty_fm) { part.actual_freq = fmp_part_ssg_freq(part, part.prev_note); part.prev_freq = 0; }
                else { part.actual_freq = fmp_fm_freq(part.prev_note); part.prev_freq = 0; }
            }
            else if (part.lf_e) part.lf_a = false;
        }
        else
        {
            if ((val & 0x40) != 0)
            {
                timer_ch3 |= 0x40;
                if ((val & 0x20) != 0)
                    for (int i = 0; i < 4; i++) ch3_se_freqdiff[i] = U8s8(cmdload(part));
            }
            else timer_ch3 &= 0x3f;
            set_timer_ch3();
        }
        return true;
    }

    private static void init_lfo(FmpLfo lfo)
    {
        lfo.delay_cnt = lfo.delay;
        lfo.speed_cnt = 1;
        lfo.depth_cnt = (byte)(lfo.depth >> 1);
        short rate2 = U16s16(lfo.rate);
        if (lfo.waveform != LFOWF_TRIANGLE)
        {
            rate2 = (short)(rate2 * lfo.depth);
            if (lfo.waveform == LFOWF_STAIRCASE) { rate2 >>= 1; lfo.depth_cnt = 1; }
        }
        if (lfo.waveform == LFOWF_RANDOM) rate2 = 0;
        lfo.rate2 = (ushort)rate2;
    }

    private static void init_lfo_pqr(FmpPart part)
    {
        if (part.lf_p) init_lfo(part.lfo[LFO_P]);
        if (part.lf_q) init_lfo(part.lfo[LFO_Q]);
        if (part.lf_r) init_lfo(part.lfo[LFO_R]);
    }

    private void cmd_lfo(FmpPart part, FmpLfo lfo)
    {
        lfo.delay = cmdload(part);
        lfo.speed = cmdload(part);
        ushort rate = cmdload(part);
        if ((rate & 0x80) != 0) rate |= 0xff00;
        lfo.rate = rate;
        lfo.rate2 = rate;
        lfo.depth = cmdload(part);
        lfo.waveform = cmdload(part);
        if (lfo.waveform == 6) lfo.rate = (ushort)((lfo.rate & 0xff) * lfo.depth);
        part.lf_lfo = true;
        init_lfo_pqr(part);
    }

    private bool cmd76_lfo_p(FmpPart part) { part.lf_p = true; cmd_lfo(part, part.lfo[LFO_P]); return true; }

    private bool cmd77_lfo_q(FmpPart part)
    {
        part.lf_q = true;
        var lfo = part.lfo[LFO_Q];
        cmd_lfo(part, lfo);
        part.pz_env_rr = (byte)(lfo.delay - 2);
        part.pz_env_sr = lfo.speed;
        part.pz_env_dd = (sbyte)U16s16(lfo.rate);
        part.pz_env_al = lfo.depth;
        return true;
    }

    private bool cmd78_lfo_r(FmpPart part)
    {
        part.lf_r = true;
        var lfo = part.lfo[LFO_R];
        cmd_lfo(part, lfo);
        if (part.pz_mode != 2 || lfo.depth == 0)
        {
            part.pz_voice = lfo.speed;
            if (part.pz_mode == 2 && lfo.delay != 2)
            {
                byte upan = (byte)(lfo.delay - 2);
                if (upan < 10) part.pz_pan = (sbyte)(upan - 5);
            }
            else
            {
                sbyte pan = U8s8(lfo.rate);
                if (pan < -4) pan = -4;
                if (pan > 4) pan = 4;
                part.pz_pan = pan;
            }
        }
        return true;
    }

    private void pdzf_loop_freq(FmpPart part, int d0, int d1, int d2, int d3)
    {
        if (part.pz_mode == 0) return;
        if (part.pz_mode != 2 || part.lfo[2].depth == 0)
        {
            uint start = (uint)((d0 << 8) | d1), end = (uint)((d2 << 8) | d3);
            if (start == 0xffff) start = uint.MaxValue;
            if (end == 0xffff) end = uint.MaxValue;
            if (start != uint.MaxValue && end != uint.MaxValue && start >= end) { start = uint.MaxValue; end = uint.MaxValue; }
            ppz8?.ChannelLoopOffset(part.pz_ppz8_channel, start, end);
        }
        if (part.pz_mode == 2 && (part.lfo[2].depth == 1 || part.lfo[2].depth == 2))
        {
            uint addr = (uint)(d0 << 24 | d1 << 16 | d2 << 8 | d3);
            if (part.lfo[2].depth == 1) part.pz_loopstart32 = addr; else part.pz_loopend32 = addr;
            ppz8?.ChannelLoopOffset(part.pz_ppz8_channel, part.pz_loopstart32, part.pz_loopend32);
        }
    }
}
