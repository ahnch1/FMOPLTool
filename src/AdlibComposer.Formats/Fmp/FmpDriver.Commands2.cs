using System;

namespace AdlibComposer.Formats.Fmp;

// fmdriver_fmp.c 옮김 (2) — 명령 79h~7Fh · E2h · E3h, LFO 계산, 키온.
internal sealed partial class FmpDriver
{
    private bool cmd79_lfo_a_fm(FmpPart part)
    {
        part.lf_a = true;
        part.lf_e = false;
        byte v = cmdload(part);
        part.alfo_delay = v; part.alfo_delay_cnt = v;
        v = cmdload(part);
        part.alfo_speed = v; part.alfo_speed_cnt = v;
        v = cmdload(part);
        part.alfo_rate = v; part.alfo_rate_orig = v;
        v = cmdload(part);
        part.alfo_depth = v; part.alfo_depth_cnt = v;
        pdzf_loop_freq(part, part.alfo_delay, part.alfo_speed, part.alfo_rate, part.alfo_depth);
        return true;
    }

    private bool cmd79_env_ssg(FmpPart part)
    {
        part.envbak.startvol = cmdload(part);
        part.envbak.attack_rate = cmdload(part);
        part.envbak.decay_rate = cmdload(part);
        part.envbak.sustain_lv = cmdload(part);
        part.envbak.sustain_rate = cmdload(part);
        part.envbak.release_rate = cmdload(part);
        envreset_ssg(part);
        ssg_ppz8_pdzf_mode_update(part);
        pdzf_loop_freq(part, part.envbak.decay_rate, part.envbak.sustain_lv, part.envbak.sustain_rate, part.envbak.release_rate);
        return true;
    }

    private bool cmd7a_tie(FmpPart part) { part.st_tie = true; part.st_slur = true; return true; }

    private bool cmd7b_transpose(FmpPart part)
    {
        byte val = cmdload(part);
        if (val != 0) part.note_diff = (byte)(part.note_diff + val);
        else part.note_diff = 0;
        return true;
    }

    private void write_pan(FmpPart part) { fm_reg_write(part, OPNA_LRAMSPMS, part.pan_ams_pms); }

    private void fm_pdzf_mode_update(FmpPart part)
    {
        byte prev_mode = part.pz_mode;
        part.pz_mode = part.slot_mask == 0xff ? pdzf_mode : (byte)0;
        if (prev_mode != 0 && part.pz_mode == 0)
        {
            part.pz_keyon = false;
            ppz8?.ChannelStop(part.pz_ppz8_channel);
        }
    }

    private bool cmd7c_lfo_pan_fm(FmpPart part)
    {
        byte val1 = cmdload(part);
        if ((val1 & 0x01) != 0)
        {
            byte val2 = cmdload(part);
            byte val3 = cmdload(part);
            if ((val3 & 0x80) != 0)
            {
                if ((val3 & 0x20) != 0) part.hlfo_delay = val2;
                else
                {
                    val3 &= 0x7f;
                    val3 >>= 3;
                    part.hlfo_freq &= 0xf7;
                    part.hlfo_freq |= val3;
                    Wr(0x22, part.hlfo_freq);
                    if (val3 == 0) { part.pan_ams_pms &= 0xc0; write_pan(part); }
                }
            }
            else
            {
                part.hlfo_delay = val2;
                part.hlfo_freq = (byte)(val3 | 0x08);
                part.hlfo_apms = cmdload(part);
            }
        }
        else if ((val1 & 0x02) != 0)
        {
            part.lf_w = true;
            byte val = cmdload(part);
            part.wlfo_delay = val; part.wlfo_delay_cnt = val;
            val = cmdload(part);
            part.wlfo_speed = val; part.wlfo_speed_cnt = val;
            val = cmdload(part);
            part.wlfo_rate = val; part.wlfo_rate_orig = val; part.wlfo_rate_curr = 0;
            val = cmdload(part);
            part.wlfo_depth = val; part.wlfo_depth_cnt = val;
            part.wlfo_sync = cmdload(part);
            int pdzf_i = Array.IndexOf(parts, part) - PART_FM_EX1;
            if (pdzf_i == 1 || pdzf_i == 2)
            {
                int r = pdzf_i - 1;
                pdzf_rh_voice[r, 0] = part.wlfo_delay;
                pdzf_rh_voice[r, 1] = part.wlfo_speed;
                int panpot = U8s8(part.wlfo_rate);
                if (panpot < -4) panpot = -4;
                if (panpot > 4) panpot = 4;
                pdzf_rh_pan[r] = (sbyte)panpot;
                pdzf_rh_note[r] = part.wlfo_depth;
                pdzf_rh_enabled[r] = true;
            }
        }
        else if ((val1 & 0x04) != 0)
        {
            byte val = cmdload(part);
            timer_ch3 |= 0x40;
            if (val == 0xff) { keyoff(part); timer_ch3 &= 0x3f; }
            part.slot_mask = val;
            fm_pdzf_mode_update(part);
        }
        else
        {
            part.pan_ams_pms &= 0x3f;
            part.pan_ams_pms |= val1;
            if (part.ty_fm_3)
            {
                foreach (int pi in new[] { PART_FM_3, PART_FM_EX1, PART_FM_EX2, PART_FM_EX3 })
                {
                    parts[pi].pan_ams_pms &= 0x3f;
                    parts[pi].pan_ams_pms |= val1;
                }
            }
            write_pan(part);
        }
        return true;
    }

    private bool cmd7c_tone_ssg(FmpPart part)
    {
        part.tone = cmdload(part);
        int toneptr = (ushort)(ssgtoneptr + part.tone * 6);
        if (ssgtoneptr != 0xffff && datalen >= toneptr + 6)
        {
            part.envbak.startvol = data[toneptr + 0];
            part.envbak.attack_rate = data[toneptr + 1];
            part.envbak.decay_rate = data[toneptr + 2];
            part.envbak.sustain_lv = data[toneptr + 3];
            part.envbak.sustain_rate = data[toneptr + 4];
            part.envbak.release_rate = data[toneptr + 5];
        }
        ssg_ppz8_pdzf_mode_update(part);
        pdzf_loop_freq(part, part.envbak.decay_rate, part.envbak.sustain_lv, part.envbak.sustain_rate, part.envbak.release_rate);
        envreset_ssg(part);
        return true;
    }

    private void adpcm_pan(FmpPart part, int val)
    {
        val &= 0xc0;
        part.pan_ams_pms = (byte)val;
        Wr(0x101, val | adpcm_c1);
    }

    private bool cmd7c_pan_adpcm(FmpPart part) { adpcm_pan(part, cmdload(part)); return true; }

    private bool cmd7d_sync(FmpPart part) { sync_data = cmdload(part); sync_cnt++; return true; }

    private bool cmd7e_loop_det(FmpPart part)
    {
        byte val1 = cmdload(part);
        if (val1 != 0) { loop_dec = val1; loop_times = val1; }
        else
        {
            short det = U8s8(cmdload(part));
            part.detune = (ushort)(part.detune + det);
        }
        return true;
    }

    private bool cmd7f_lfo_delay(FmpPart part)
    {
        byte val1 = cmdload(part);
        byte delay = cmdload(part);
        if (val1 < 3) part.lfo[val1].delay = delay;
        else if (val1 == 3) part.alfo_delay = delay;
        return true;
    }

    private void update_slot_rel_vol(FmpPart part)
    {
        byte pvol = (byte)(part.actual_vol + fm_vol);
        if ((pvol & 0x80) != 0) pvol = (byte)((fm_vol & 0x80) != 0 ? 0 : 0x7f);
        for (int s = 0; s < 4; s++)
        {
            byte svol;
            if ((part.slot_vol_mask & (1 << s)) == 0)
            {
                svol = (byte)(part.tone_tl[s] - part.slot_rel_vol[s]);
                if ((svol & 0x80) != 0) svol = (byte)((part.slot_rel_vol[s] & 0x80) != 0 ? 0x7f : 0);
            }
            else
            {
                svol = (byte)(pvol - part.slot_rel_vol[s]);
                if ((svol & 0x80) != 0) svol = (byte)((part.slot_rel_vol[s] & 0x80) != 0 ? 0x7f : 0);
                svol = (byte)(svol + part.tone_tl[s]);
                if ((svol & 0x80) != 0) svol = 0x7f;
            }
            if ((part.slot_mask & (1 << s)) == 0) fm_reg_write(part, OPNA_TL + 4 * s, svol);
        }
    }

    private bool cmde2_slotrelvol_set_fm(FmpPart part)
    {
        byte val = cmdload(part), mask = cmdload(part);
        for (int i = 0; i < 4; i++) if ((mask & (1 << i)) != 0) part.slot_rel_vol[i] = val;
        update_slot_rel_vol(part);
        return true;
    }

    private bool cmde3_slotrelvol_add_fm(FmpPart part)
    {
        byte val = cmdload(part), mask = cmdload(part);
        for (int i = 0; i < 4; i++)
        {
            if ((mask & (1 << i)) == 0) continue;
            int svol = part.slot_rel_vol[i] + val;
            if (svol > 0x7f) svol = (val & 0x80) != 0 ? 0 : 0x7f;
            part.slot_rel_vol[i] = (byte)svol;
        }
        update_slot_rel_vol(part);
        return true;
    }

    private void lfo_calc(FmpPart part, int num)
    {
        var lfo = part.lfo[num];
        int waveform = lfo.waveform;
        if (waveform > 6) waveform = 0;
        switch (waveform)
        {
            case LFOWF_TRIANGLE:
            case LFOWF_TRIANGLE2:
                if (lfo.delay == 0) return;
                if (--lfo.delay_cnt != 0) return;
                lfo.delay_cnt = 1;
                if (--lfo.speed_cnt != 0) return;
                lfo.speed_cnt = lfo.speed;
                part.actual_freq = (ushort)(part.actual_freq + lfo.rate2);
                if (num == 0) part.pz_lfodiff += U16s16(lfo.rate2);
                if (--lfo.depth_cnt != 0) return;
                lfo.depth_cnt = lfo.depth;
                lfo.rate2 = (ushort)-lfo.rate2;
                return;
            case LFOWF_SAWTOOTH:
                if (lfo.delay == 0) return;
                if (--lfo.delay_cnt != 0) return;
                lfo.delay_cnt = 1;
                if (--lfo.speed_cnt != 0) return;
                lfo.speed_cnt = lfo.speed;
                part.actual_freq = (ushort)(part.actual_freq + lfo.rate);
                if (num == 0) part.pz_lfodiff += U16s16(lfo.rate);
                if (--lfo.depth_cnt != 0) return;
                lfo.depth_cnt = lfo.depth;
                part.actual_freq = (ushort)(part.actual_freq - lfo.rate2);
                if (num == 0) part.pz_lfodiff -= U16s16(lfo.rate2);
                return;
            case LFOWF_SQUARE:
                {
                    if (lfo.delay == 0) return;
                    if (--lfo.delay_cnt != 0) return;
                    lfo.delay_cnt = 1;
                    if (--lfo.speed_cnt != 0) return;
                    lfo.speed_cnt = lfo.speed;
                    int d = U16s16(lfo.rate2) >> (lfo.depth_cnt != 0 ? 1 : 0);
                    part.actual_freq = (ushort)(part.actual_freq + d);
                    if (num == 0) part.pz_lfodiff += d;
                    if (lfo.depth_cnt != 0) lfo.depth_cnt = 0;
                    lfo.rate2 = (ushort)-lfo.rate2;
                    return;
                }
            case LFOWF_LINEAR:
                if (lfo.delay == 0) return;
                if (lfo.depth_cnt == 0) return;
                if (--lfo.delay_cnt != 0) return;
                lfo.delay_cnt = 1;
                if (--lfo.speed_cnt != 0) return;
                lfo.speed_cnt = lfo.speed;
                part.actual_freq = (ushort)(part.actual_freq + lfo.rate);
                if (num == 0) part.pz_lfodiff += U16s16(lfo.rate);
                lfo.depth_cnt--;
                return;
            case LFOWF_STAIRCASE:
                if (lfo.delay == 0) return;
                if (--lfo.delay_cnt != 0) return;
                lfo.delay_cnt = 1;
                if (--lfo.speed_cnt != 0) return;
                lfo.speed_cnt = lfo.speed;
                part.actual_freq = (ushort)(part.actual_freq + lfo.rate2);
                if (num == 0) part.pz_lfodiff += U16s16(lfo.rate2);
                if (--lfo.depth_cnt != 0) return;
                lfo.depth_cnt = 2;
                lfo.rate2 = (ushort)-lfo.rate2;
                return;
            case LFOWF_RANDOM:
                {
                    if (lfo.delay == 0) return;
                    if (--lfo.delay_cnt != 0) return;
                    lfo.delay_cnt = 1;
                    if (--lfo.speed_cnt != 0) return;
                    lfo.speed_cnt = lfo.speed;
                    byte rand = fmp_rand71();
                    ushort a = lfo.rate == 0 ? (ushort)(lfo.rate >> 1) : (ushort)((lfo.rate >> 1) - (rand * lfo.depth_cnt) % lfo.rate);
                    lfo.depth_cnt = rand;
                    part.actual_freq = (ushort)(part.actual_freq - lfo.rate2);
                    part.actual_freq = (ushort)(part.actual_freq + a);
                    if (num == 0) { part.pz_lfodiff -= U16s16(lfo.rate2); part.pz_lfodiff += U16s16(a); }
                    lfo.rate2 = a;
                    return;
                }
        }
    }

    private void keyon_fm(FmpPart part)
    {
        if (part.lf_mask) return;
        int o = part.opna_keyon_out;
        if (part.ty_fm_3)
        {
            fm3_slot_keyon |= (byte)(~part.slot_mask & 0xf0);
            o |= fm3_slot_keyon;
        }
        else o |= 0xf0;
        Wr(0x28, o);
    }

    private void wlfo(FmpPart part)
    {
        if (part.wlfo_delay == 0) return;
        if (--part.wlfo_delay_cnt != 0) return;
        part.wlfo_delay_cnt = 1;
        if (--part.wlfo_speed_cnt != 0) return;
        part.wlfo_speed_cnt = part.wlfo_speed;
        part.wlfo_rate_curr = (byte)(part.wlfo_rate_curr + part.wlfo_rate);
        for (int i = 0; i < 4; i++)
        {
            if ((part.wlfo_sync & (1 << i)) == 0) continue;
            byte tl = (byte)(part.tone_tl[i] + part.wlfo_rate_curr);
            if ((tl & 0x80) != 0) tl = (byte)((part.wlfo_rate_curr & 0x80) != 0 ? 0 : 0x7f);
            fm_reg_write(part, OPNA_TL + 4 * i, tl);
        }
        if (--part.wlfo_depth_cnt == 0)
        {
            part.wlfo_depth_cnt = part.wlfo_depth;
            part.wlfo_rate = (byte)-part.wlfo_rate;
        }
    }

    private void freq_ppz8(FmpPart part)
    {
        uint freq = part.actual_freq;
        int octave = part.ssg_octave;
        if (octave == 0) return;
        if (octave != 4)
        {
            if (octave > 4) freq <<= octave - 4; else freq >>= 4 - octave;
        }
        int det = U16s16(part.detune);
        freq = (uint)(freq + (det << 6));
        ppz8?.ChannelFreq(part.opna_keyon_out, freq);
    }

    private static uint pdzf_extended_freqdiff(FmpPart part, int diff)
    {
        uint freq = ppz8_note_freq(part.pz_prev_note);
        freq = (uint)(freq + (diff << 6));
        int coeff = part.pz_prev_note / 0xc - 5;
        if (coeff > 0) freq = (uint)(freq + (diff << coeff));
        else freq = (uint)(freq + (diff >> -coeff));
        return freq;
    }

    private static uint pdzf_extended_freq(FmpPart part)
    {
        return pdzf_extended_freqdiff(part, U16s16(part.detune) + part.pz_pit_pitchdiff + part.pz_lfodiff);
    }

    private void keyon_pdzf(FmpPart part)
    {
        byte voice = part.pz_voice;
        byte pan = (byte)(part.pz_pan + 5);
        part.pz_pit_pitchdiff = 0;
        part.pz_lfodiff = 0;
        uint freq;
        if (part.pz_mode == 2) freq = pdzf_extended_freq(part);
        else
        {
            freq = ppz8_note_freq(part.prev_note);
            freq = (uint)(freq + (U16s16(part.detune) << 3));
        }
        if (!part.pz_keyon)
        {
            ppz8?.ChannelPlay(part.pz_ppz8_channel, voice);
            part.pz_env_status = FmpPart.ENV_ATT;
            part.pz_env_vol = 0;
            part.pz_env_cnt = part.pz_env_al;
            part.pz_keyon = true;
        }
        if (ppz8 != null)
        {
            ppz8.ChannelPan(part.pz_ppz8_channel, pan);
            ppz8.ChannelFreq(part.pz_ppz8_channel, freq);
            ppz8.ChannelVolume(part.pz_ppz8_channel, pdzf_vol_clamp(part.pz_vol, part.pz_env_vol));
        }
        part.pz_lastfreq = freq;
    }

    private void keyon(FmpPart part)
    {
        part.ext_keyon = 0xffff;
        part.st_keyon = false;
        if (part.pz_mode != 0) keyon_pdzf(part);
        if (!part.ty_ssg)
        {
            if (part.lf_lfo)
            {
                part.actual_freq = fmp_fm_freq(part.prev_note);
                part.prev_freq = 0;
                part.lf_lfo = false;
            }
            keyon_fm(part);
        }
        else
        {
            if (part.lf_lfo)
            {
                byte note = part.prev_note;
                part.ssg_octave = (byte)fmp_ssg_octave(note);
                part.actual_freq = fmp_part_ssg_freq(part, note);
                part.prev_freq = 0;
                part.lf_lfo = false;
            }
            if (part.lf_mask) { part.ef_attack = false; part.ef_portamento = true; return; }
            if (part.ef_ppz)
            {
                ppz8?.ChannelPlay(part.opna_keyon_out, part.tone);
                ppz8_vol(part);
                freq_ppz8(part);
                return;
            }
            part.ef_attack = true;
        }
    }

    private void init_wlfo(FmpPart part)
    {
        if ((part.wlfo_sync & 0x80) == 0) return;
        for (int s = 0; s < 4; s++)
        {
            if ((part.wlfo_sync & (1 << s)) == 0) continue;
            fm_reg_write(part, OPNA_TL + 4 * s, part.tone_tl[s]);
        }
        part.wlfo_delay_cnt = part.wlfo_delay;
        part.wlfo_depth_cnt = part.wlfo_depth;
        part.wlfo_rate_curr = 0;
        part.wlfo_rate = part.wlfo_rate_orig;
    }

    private void hlfo(FmpPart part)
    {
        Wr(0x22, part.hlfo_freq);
        part.pan_ams_pms &= 0xc0;
        part.pan_ams_pms |= part.hlfo_apms;
        write_pan(part);
    }
}
