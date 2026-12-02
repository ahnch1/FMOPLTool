using System;

namespace AdlibComposer.Formats.Fmp;

// fmdriver_fmp.c 옮김 (3) — LFO 초기화 · PDZF 엔벨로프 · 파트 처리 (FM · SSG · ADPCM) · 피치 벤드 · 명령 표.
internal sealed partial class FmpDriver
{
    private const int PDZF_ENV_VOL_MIN = -15;

    private void init_lfo_awe(FmpPart part)
    {
        if (part.lf_w) init_wlfo(part);
        if (part.lf_a || part.lf_e || part.current_vol != part.actual_vol)
        {
            part.actual_vol = part.current_vol;
            byte pvol = (byte)(part.actual_vol + fm_vol);
            if ((pvol & 0x80) != 0) pvol = (byte)((fm_vol & 0x80) != 0 ? 0 : 0x7f);
            for (int s = 0; s < 4; s++)
            {
                if ((part.slot_vol_mask & (1 << s)) == 0)
                {
                    byte vol = (byte)(part.tone_tl[s] - part.slot_rel_vol[s]);
                    if ((vol & 0x80) != 0) vol = (byte)((part.slot_rel_vol[s] & 0x80) != 0 ? 0x7f : 0x00);
                    if ((part.slot_mask & (1 << s)) == 0) fm_reg_write(part, OPNA_TL + 4 * s, vol);
                }
                else
                {
                    byte svol = pvol;
                    if (data_version >= 0x06)
                    {
                        svol = (byte)(svol - part.slot_rel_vol[s]);
                        if ((svol & 0x80) != 0) svol = (byte)((part.slot_rel_vol[s] & 0x80) != 0 ? 0x7f : 0x00);
                        svol = (byte)(svol + part.tone_tl[s]);
                        if ((svol & 0x80) != 0) svol = 0x7f;
                    }
                    if ((part.slot_mask & (1 << s)) == 0) fm_reg_write(part, OPNA_TL + 4 * s, svol);
                }
            }
        }
        part.alfo_delay_cnt = part.alfo_delay;
        part.alfo_depth_cnt = part.alfo_depth;
        part.alfo_speed_cnt = part.alfo_speed;
        part.alfo_rate = part.alfo_rate_orig;
        if ((part.hlfo_freq & 0x80) != 0)
        {
            Wr(0x22, 0x00);
            part.hlfo_delay_cnt = part.hlfo_delay;
            if (part.hlfo_delay_cnt == 0)
            {
                Wr(0x22, part.hlfo_freq);
                part.pan_ams_pms &= 0xc0;
                part.pan_ams_pms |= part.hlfo_apms;
                write_pan(part);
            }
        }
    }

    private void pdzf_env_vol_out(FmpPart part) { ppz8?.ChannelVolume(part.pz_ppz8_channel, pdzf_vol_clamp(part.pz_vol, part.pz_env_vol)); }
    private void pdzf_env_off(FmpPart part)
    {
        part.pz_env_vol = PDZF_ENV_VOL_MIN;
        part.pz_env_status = FmpPart.ENV_OFF;
        ppz8?.ChannelStop(part.pz_ppz8_channel);
    }

    private void pdzf_env(FmpPart part)
    {
        switch (part.pz_env_status)
        {
            case FmpPart.ENV_ATT:
                if (part.pz_env_cnt-- == 0)
                {
                    part.pz_env_vol = part.pz_env_dd;
                    part.pz_env_status = FmpPart.ENV_DEC;
                    if (part.pz_env_vol > PDZF_ENV_VOL_MIN) { part.pz_env_cnt = part.pz_env_sr; pdzf_env_vol_out(part); }
                    else pdzf_env_off(part);
                }
                break;
            case FmpPart.ENV_DEC:
                if (part.pz_env_sr == 0) { }
                else if (--part.pz_env_cnt == 0)
                {
                    part.pz_env_vol--;
                    if (part.pz_env_vol > PDZF_ENV_VOL_MIN) { part.pz_env_cnt = part.pz_env_sr; pdzf_env_vol_out(part); }
                }
                if (part.pz_env_vol <= PDZF_ENV_VOL_MIN) pdzf_env_off(part);
                break;
            case FmpPart.ENV_REL:
                if (--part.pz_env_cnt == 0)
                {
                    part.pz_env_vol--;
                    if (part.pz_env_vol > PDZF_ENV_VOL_MIN) { part.pz_env_cnt = part.pz_env_rr; pdzf_env_vol_out(part); }
                    else pdzf_env_off(part);
                }
                break;
        }
    }

    private void part_lfo(FmpPart part)
    {
        if (part.lf_p) lfo_calc(part, 0);
        if (part.lf_q) lfo_calc(part, 1);
        if (part.lf_r) lfo_calc(part, 2);
        if (!part.ty_fm) return;
        if ((part.hlfo_freq & 0x04) != 0 && part.hlfo_delay_cnt != 0)
            if (--part.hlfo_delay_cnt == 0) hlfo(part);
        if (part.lf_w) wlfo(part);
        if (part.lf_a || part.lf_e)
        {
            if (part.alfo_delay == 0) return;
            if (--part.alfo_delay_cnt != 0) return;
            part.alfo_delay_cnt = 1;
            if (--part.alfo_speed_cnt != 0) return;
            part.alfo_speed_cnt = part.alfo_speed;
            byte vol = (byte)(part.actual_vol + part.alfo_rate);
            if ((vol & 0x80) != 0) vol = (byte)((part.alfo_rate & 0x80) != 0 ? 0x00 : 0x7f);
            part.actual_vol = vol;
            if (!part.lf_e)
            {
                part_fm_vol(part);
                if (--part.alfo_depth_cnt != 0) return;
                part.alfo_depth_cnt = part.alfo_depth;
                part.alfo_rate = (byte)-part.alfo_rate;
            }
            else
            {
                keyoff_fm(part);
                part_fm_vol(part);
                keyon_fm(part);
                part.alfo_speed_cnt = part.alfo_depth_cnt;
                if (part.alfo_speed == part.alfo_speed_cnt) part.alfo_depth_cnt = part.alfo_depth;
                else part.alfo_depth_cnt = part.alfo_speed;
            }
        }
    }

    private static readonly byte[] ch3_fnum_addr = { 0xad, 0xac, 0xae, 0xa6 };
    private static readonly byte[] ch3_index = { 0, 2, 1, 3 };

    private void part_fm(FmpPart part)
    {
        if (part.st_lfo_sync)
        {
            init_lfo_pqr(part);
            init_lfo_awe(part);
            part.actual_freq = fmp_fm_freq(part.prev_note);
            part.st_lfo_sync = false;
            part.pz_lfodiff = 0;
        }
        if (part.st_pitchbend || di_lfo_octave_fix)
        {
            int fnum = part.actual_freq & 0x7ff;
            if (fnum > 0x4d3) { part.actual_freq = (ushort)(part.actual_freq + 0x800 - 0x269); }
            else if (fnum < 0x26a)
            {
                part.actual_freq = (ushort)(part.actual_freq - 0x800 + 0x269);
                if ((part.actual_freq & 0x8000) != 0) part.actual_freq = 0x200;
            }
        }
        if (part.actual_freq + part.detune != part.prev_freq)   // C: int 비교 (16비트 넘침이면 매 틱 다시 씀)
        {
            part.prev_freq = (ushort)(part.actual_freq + part.detune);
            if (part.ty_fm_3 && (timer_ch3 & 0x40) != 0)
            {
                for (int i = 0; i < 4; i++)
                {
                    if ((part.slot_mask & (1 << i)) != 0) continue;
                    ushort freq = (ushort)(part.prev_freq + ch3_se_freqdiff[ch3_index[i]]);
                    Wr(ch3_fnum_addr[i], freq >> 8);
                    Wr(ch3_fnum_addr[i] - 4, freq & 0xff);
                }
            }
            else
            {
                fm_reg_write(part, OPNA_BLKFNUM2, part.prev_freq >> 8);
                fm_reg_write(part, OPNA_FNUM1, part.prev_freq & 0xff);
            }
        }
        if (part.st_keyon) keyon(part);
        part_lfo(part);
    }

    private static void ssg_env_adsr(FmpPart part)
    {
        if (!part.ef_decay)
        {
            uint newvol = (uint)(part.actual_vol + part.env.attack_rate);
            if ((newvol & 0x100) == 0 && part.ssg_vol > newvol) { part.actual_vol = (byte)newvol; return; }
            part.actual_vol = part.ssg_vol;
            part.ef_decay = true;
        }
        if (!part.ef_sustain)
        {
            uint newvol = (uint)(part.actual_vol - part.env.decay_rate);
            if ((newvol & 0x100) == 0 && part.env.sustain_lv < newvol) { part.actual_vol = (byte)newvol; return; }
            part.actual_vol = part.env.sustain_lv;
            part.ef_sustain = true;
        }
        if (part.ef_release) return;
        uint nv = (uint)(part.actual_vol - part.env.sustain_rate);
        if ((nv & 0x100) == 0) { part.actual_vol = (byte)nv; return; }
        part.actual_vol = 0;
        part.ef_release = true;
        part.ef_attack = false;
    }

    private void ssg_env(FmpPart part)
    {
        if (part.ef_attack) ssg_env_adsr(part);
        else
        {
            if (!part.ef_portamento) return;
            if (!part.ef_release)
            {
                uint newvol = (uint)(part.actual_vol - part.env.release_rate);
                if ((newvol & 0x100) == 0) part.actual_vol = (byte)newvol;
                else { part.actual_vol = 0; part.ef_release = true; part.ef_portamento = false; }
            }
        }
        byte outvol = (byte)((part.actual_vol * part.current_vol) >> 8);
        if (outvol == part.ssg_curr_vol) return;
        Wr(0x8 + part.opna_keyon_out, outvol);
    }

    private void part_ssg(FmpPart part)
    {
        if (part.st_lfo_sync)
        {
            init_lfo_pqr(part);
            part.ssg_octave = (byte)fmp_ssg_octave(part.prev_note);
            part.actual_freq = fmp_part_ssg_freq(part, part.prev_note);
            part.st_lfo_sync = false;
            part.pz_lfodiff = 0;
        }
        if (part.st_keyon) keyon(part);
        if (part.ef_ppz) return;
        ssg_env(part);
        ushort freq = (ushort)(part.actual_freq >> part.ssg_octave);
        if (freq == part.prev_freq)
        {
            if (part.st_keyon) keyon(part);
        }
        else
        {
            part.prev_freq = freq;
            if (part.eff_chan == 0)
            {
                int reg = part.opna_keyon_out * 2;
                Wr(reg, freq & 0xff);
                Wr(reg | 1, freq >> 8);
            }
        }
        part_lfo(part);
    }

    private static void ssg_env_reset(FmpPart part)
    {
        part.ef_decay = false;
        part.ef_sustain = false;
        part.ef_release = false;
        byte vol = part.env.startvol;
        if (vol >= part.ssg_vol) { part.ef_decay = true; vol = part.ssg_vol; }
        part.actual_vol = vol;
        if (part.env.sustain_lv >= part.ssg_vol) part.ef_sustain = true;
    }

    private void adpcm_addr_set(FmpPart part)
    {
        if (part.lf_mask) return;
        Wr(0x100, 0x00);
        Wr(0x100, 0x01);
        Wr(0x101, part.pan_ams_pms | adpcm_c1);
        Wr(0x102, part.ad_startaddr & 0xff);
        Wr(0x103, part.ad_startaddr >> 8);
        Wr(0x104, part.ad_endaddr & 0xff);
        Wr(0x105, part.ad_endaddr >> 8);
    }

    private void part_adpcm(FmpPart part)
    {
        if (!part.st_keyon) return;
        part.ext_keyon = 0xffff;
        part.st_keyon = false;
        if (part.st_tie_cont) return;
        adpcm_addr_set(part);
        part.actual_freq = fmp_adpcm_freq(part.prev_note);
        ushort freq = part.actual_freq;
        freq = (ushort)(freq + ((part.detune >> 8) | ((part.detune << 8) & 0xff00)));
        freq = (ushort)(freq + part.ad_deltat);
        Wr(0x109, freq & 0xff);
        Wr(0x10a, freq >> 8);
        Wr(0x100, 0xa0);
    }

    private void keyon_pre(FmpPart part)
    {
        if (di_q)
        {
            byte tonelen = part.tonelen_cnt;
            int shift = 0;
            if (tonelen < 0x10) shift = 3;
            tonelen = (byte)(tonelen << shift);
            tonelen >>= 3;
            tonelen = (byte)(tonelen * part.gate_cnt);
            tonelen = (byte)(tonelen >> shift);
            part.gate_cmp = (byte)(part.tonelen_cnt - tonelen);
        }
        part.st_keyon = true;
        if (part.ty_ssg && !part.st_tie_cont && !part.ef_ppz)
        {
            part.ef_portamento = false;
            if (!part.lf_mask) ssg_env_reset(part);
        }
    }

    private static void pit_end_ssg(FmpPart part)
    {
        part.ssg_octave = (byte)fmp_ssg_octave(part.pit_target_note);
        part.actual_freq = fmp_part_ssg_freq(part, part.pit_target_note);
        part.pit_rate = 0;
        part.st_pitchbend = false;
        part.prev_note = part.pit_target_note;
    }

    private static void pit_end_fm(FmpPart part)
    {
        byte p = part.lfo[0].delay_cnt, q = part.lfo[1].delay_cnt, r = part.lfo[2].delay_cnt;
        init_lfo_pqr(part);
        part.lfo[0].delay_cnt = p; part.lfo[1].delay_cnt = q; part.lfo[2].delay_cnt = r;
        part.actual_freq = part.pit_target_freq;
        part.pit_rate = 0;
        part.st_pitchbend = false;
        part.prev_note = part.pit_target_note;
    }

    private static void pit_pdzf(FmpPart part)
    {
        if (part.pz_mode != 2) return;
        if (--part.pz_pit_delay != 0) return;
        part.pz_pit_delay = 1;
        if (--part.pz_pit_speed_cnt != 0) return;
        part.pz_pit_speed_cnt = part.pz_pit_speed;
        sbyte rate = U8s8(part.pz_pit_rate);
        if (rate == 0) return;
        part.pz_pit_pitchdiff += rate;
        uint freq = pdzf_extended_freqdiff(part, part.pz_pit_pitchdiff);
        if ((rate > 0 && freq > part.pz_pit_target_freq) || (rate < 0 && freq < part.pz_pit_target_freq))
        {
            part.pz_pit_on = false;
            part.pz_prev_note = part.pz_pit_target_note;
            part.pz_pit_pitchdiff = 0;
        }
    }

    private static void pit(FmpPart part)
    {
        if (part.ty_adpcm) return;
        if (--part.pit_delay != 0) return;
        part.pit_delay = 1;
        if (--part.pit_speed_cnt != 0) return;
        part.pit_speed_cnt = part.pit_speed;
        ushort rate = part.pit_rate;
        if ((rate & 0x80) != 0) rate |= 0xff00;
        if (rate == 0) return;
        ushort freq = (ushort)(part.actual_freq + rate);
        if ((rate & 0x8000) == 0)
        {
            if (!part.ty_fm)
            {
                if ((freq >> part.ssg_octave) <= part.pit_target_freq) part.actual_freq = freq;
                else pit_end_ssg(part);
            }
            else if (freq < part.pit_target_freq) part.actual_freq = freq;
            else pit_end_fm(part);
        }
        else
        {
            if (!part.ty_fm)
            {
                if ((freq >> part.ssg_octave) >= part.pit_target_freq) part.actual_freq = freq;
                else pit_end_ssg(part);
            }
            else if (freq > part.pit_target_freq) part.actual_freq = freq;
            else pit_end_fm(part);
        }
    }

    private bool cmd_exec(FmpPart part, int cmd)
    {
        if (part.ty_adpcm)
        {
            switch (cmd)
            {
                case 0x62: return cmd62_tempo(part);
                case 0x63: return cmd63_vol_d_adpcm(part);
                case 0x68: return cmd68_adpcm(part);
                case 0x69: return cmd69_adpcm(part);
                case 0x6a: return cmd6a_voldec_adpcm(part);
                case 0x6b: return cmd6b_volinc_adpcm(part);
                case 0x71: return cmd71_tone_adpcm(part);
                case 0x73: return cmd73_relvol_adpcm(part);
                case 0x79: return cmd79_lfo_a_fm(part);
                case 0x7c: return cmd7c_pan_adpcm(part);
            }
        }
        else if (part.ty_ssg)
        {
            switch (cmd)
            {
                case 0x63: return cmd63_mix_ssg(part);
                case 0x69: return cmd69_vol_ssg(part);
                case 0x6a: return cmd6a_voldec_ssg(part);
                case 0x6b: return cmd6b_volinc_ssg(part);
                case 0x71: return cmd71_envreset_ssg(part);
                case 0x73: return cmd73_noise_ssg(part);
                case 0x79: return cmd79_env_ssg(part);
                case 0x7c: return cmd7c_tone_ssg(part);
            }
        }
        else
        {
            switch (cmd)
            {
                case 0x63: return cmd63_vol_d_fm(part);
                case 0x69: return cmd69_vol_fm(part);
                case 0x6a: return cmd6a_voldec_fm(part);
                case 0x6b: return cmd6b_volinc_fm(part);
                case 0x71: return cmd71_tone_fm(part);
                case 0x73: return cmd73_relvol_fm(part);
                case 0x79: return cmd79_lfo_a_fm(part);
                case 0x7c: return cmd7c_lfo_pan_fm(part);
            }
        }
        switch (cmd)
        {
            case 0x62: return cmd62_tempo(part);
            case 0x64: return cmd64_loop(part);
            case 0x65: return cmd65_loopend(part);
            case 0x66: return cmd66_tie(part);
            case 0x67: return cmd67_q(part);
            case 0x68: return cmd68_pitchbend(part);
            case 0x6c: return cmd6c_kondelay(part);
            case 0x6d: return cmd6d_detune(part);
            case 0x6e: return cmd6e_poke(part);
            case 0x6f: return cmd6f_sync(part);
            case 0x70: return cmd70_wait(part);
            case 0x72: return cmd72_deflen(part);
            case 0x74: return cmd74_loop(part);
            case 0x75: return cmd75_lfo(part);
            case 0x76: return cmd76_lfo_p(part);
            case 0x77: return cmd77_lfo_q(part);
            case 0x78: return cmd78_lfo_r(part);
            case 0x7a: return cmd7a_tie(part);
            case 0x7b: return cmd7b_transpose(part);
            case 0x7d: return cmd7d_sync(part);
            case 0x7e: return cmd7e_loop_det(part);
            case 0x7f: return cmd7f_lfo_delay(part);
        }
        return true;
    }

    private bool cmd_exec2(FmpPart part, int cmd)
    {
        if (!part.ty_fm || cmd > 0xe3) { part.current_ptr = 0xffff; return false; }
        return cmd == 0xe2 ? cmde2_slotrelvol_set_fm(part) : cmde3_slotrelvol_add_fm(part);
    }

    private void keyoff_q(FmpPart part)
    {
        if (part.ty_adpcm)
        {
            part.ext_keyon = 0;
            part.st_tie_cont = false;
            Wr(0x100, 0x00);
            Wr(0x100, 0x01);
            return;
        }
        if (part.ty_fm || !part.ef_ppz)
        {
            part.ext_keyon = 0;
            part.st_tie_cont = false;
            if (!part.ty_ssg)
            {
                int k = part.opna_keyon_out;
                if (part.ty_fm_3)
                {
                    fm3_slot_keyon &= (byte)(part.slot_mask | 0x0f);
                    k |= fm3_slot_keyon;
                }
                Wr(0x28, k);
            }
            else
            {
                part.ssg_curr_vol = 0xff;
                if (part.env.release_rate == 0) part.actual_vol = 0;
                part.ef_portamento = true;
                part.ef_attack = false;
            }
        }
        else ppz8?.ChannelVolume(part.opna_keyon_out, 0);
        if (part.pz_mode != 0)
        {
            part.pz_keyon = false;
            if (part.lf_q && part.pz_env_rr != 0) { part.pz_env_status = FmpPart.ENV_REL; part.pz_env_cnt = part.pz_env_rr; }
            else { part.pz_env_status = FmpPart.ENV_OFF; ppz8?.ChannelStop(part.pz_ppz8_channel); }
        }
    }
}
