using System;

namespace AdlibComposer.Formats.Pmd;

// fmdriver_pmd.c 옮김 (2) — LFO 바꾸기 · SSG 엔벨로프 (새 방식) · LFO 초기화 · SSG 효과음 · FM 음색.
internal sealed partial class PmdDriver
{
    private static void part_lfo_flip(PmdPart part)
    {
        short t16 = part.lfo_diff_b; part.lfo_diff_b = part.lfo_diff; part.lfo_diff = t16;
        var f = new PmdLfoFlags(); f.CopyFrom(part.lfof_b); part.lfof_b.CopyFrom(part.lfof); part.lfof.CopyFrom(f);
        var e = new PmdFlagExt(); e.CopyFrom(part.flagext_b); part.flagext_b.CopyFrom(part.flagext); part.flagext.CopyFrom(e);
        var l = new PmdLfo(); l.CopyFrom(part.lfo_b); part.lfo_b.CopyFrom(part.lfo); part.lfo.CopyFrom(l);
        l.CopyFrom(part.lfo_set_b); part.lfo_set_b.CopyFrom(part.lfo_set); part.lfo_set.CopyFrom(l);
        byte t;
        t = part.md_depth_b; part.md_depth_b = part.md_depth; part.md_depth = t;
        t = part.md_speed_b; part.md_speed_b = part.md_speed; part.md_speed = t;
        t = part.md_speed_set_b; part.md_speed_set_b = part.md_speed_set; part.md_speed_set = t;
        t = part.lfo_waveform_b; part.lfo_waveform_b = part.lfo_waveform; part.lfo_waveform = t;
        t = part.md_cnt_b; part.md_cnt_b = part.md_cnt; part.md_cnt = t;
        t = part.md_cnt_set_b; part.md_cnt_set_b = part.md_cnt_set; part.md_cnt_set = t;
    }

    private void lfo_tick_if_needed_hlfo(PmdPart part)
    {
        part.hlfo_delay = part.hlfo_delay_set;
        if (part.hlfo_delay != 0) reg_write(0xb3 + proc_ch, part.pan & 0xc0);
        part.slot_delay_cnt = part.slot_delay;
        if (part.lfof.freq || part.lfof.vol)
        {
            if (!part.lfof.sync) lfo_reset(part);
            lfo_tick(part);
        }
        if (part.lfof_b.freq || part.lfof_b.vol)
        {
            if (!part.lfof_b.sync) { part_lfo_flip(part); lfo_reset(part); part_lfo_flip(part); }
            part_lfo_flip(part);
            lfo_tick(part);
            part_lfo_flip(part);
        }
    }

    private void lfo_tick_if_needed(PmdPart part)
    {
        if (part.lfof.freq || part.lfof.vol) lfo_tick(part);
        if (part.lfof_b.freq || part.lfof_b.vol) { part_lfo_flip(part); lfo_tick(part); part_lfo_flip(part); }
    }

    private static void ssg_env_tick_new(PmdPart part)
    {
        switch (part.ssg_env_state_new)
        {
            case SSG_ENV_STATE_NEW_AR:
                {
                    byte ar = part.ssg_env_param[SSG_ENV_PARAM_NEW_AR];
                    if ((((uint)(ar - 1)) & 0x80) != 0)
                    {
                        if (part.ssg_env_param_set[SSG_ENV_PARAM_NEW_AR] != 0) part.ssg_env_param[SSG_ENV_PARAM_NEW_AR]++;
                    }
                    else
                    {
                        part.ssg_env_vol = (byte)(part.ssg_env_vol + ar);
                        if (part.ssg_env_vol < 0xf) part.ssg_env_param[SSG_ENV_PARAM_NEW_AR] = (byte)(part.ssg_env_param_set[SSG_ENV_PARAM_NEW_AR] - 0x10);
                        else
                        {
                            part.ssg_env_vol = 0xf;
                            part.ssg_env_state_new = SSG_ENV_STATE_NEW_DR;
                            if (part.ssg_env_param_sl == 0xf) part.ssg_env_state_new = SSG_ENV_STATE_NEW_SR;
                        }
                    }
                }
                break;
            case SSG_ENV_STATE_NEW_DR:
                {
                    byte dr = part.ssg_env_param[SSG_ENV_PARAM_NEW_DR];
                    if ((((uint)(dr - 1)) & 0x80) != 0)
                    {
                        if (part.ssg_env_param_set[SSG_ENV_PARAM_NEW_DR] != 0) part.ssg_env_param[SSG_ENV_PARAM_NEW_DR]++;
                    }
                    else
                    {
                        uint next = (uint)(part.ssg_env_vol - dr);
                        bool carry = (next & 0x100) != 0;
                        part.ssg_env_vol = (byte)next;
                        byte sl = part.ssg_env_param_sl;
                        if (!carry && part.ssg_env_vol >= sl)
                        {
                            byte newdr = (byte)(part.ssg_env_param_set[SSG_ENV_PARAM_NEW_DR] - 0x10);
                            if ((newdr & 0x80) != 0) newdr = (byte)(newdr + newdr);
                            part.ssg_env_param[SSG_ENV_PARAM_NEW_DR] = newdr;
                        }
                        else
                        {
                            part.ssg_env_vol = sl;
                            part.ssg_env_state_new = SSG_ENV_STATE_NEW_SR;
                        }
                    }
                }
                break;
            case SSG_ENV_STATE_NEW_SR:
                {
                    byte sr = part.ssg_env_param[SSG_ENV_PARAM_NEW_SR];
                    if ((((uint)(sr - 1)) & 0x80) != 0)
                    {
                        if (part.ssg_env_param_set[SSG_ENV_PARAM_NEW_SR] != 0) part.ssg_env_param[SSG_ENV_PARAM_NEW_SR]++;
                    }
                    else
                    {
                        uint next = (uint)(part.ssg_env_vol - sr);
                        bool carry = (next & 0x100) != 0;
                        part.ssg_env_vol = (byte)next;
                        if (carry) part.ssg_env_vol = 0;
                        byte newsr = (byte)(part.ssg_env_param_set[SSG_ENV_PARAM_NEW_SR] - 0x10);
                        if ((newsr & 0x80) != 0) newsr = (byte)(newsr + newsr);
                        part.ssg_env_param[SSG_ENV_PARAM_NEW_SR] = newsr;
                    }
                }
                break;
            default:
                {
                    byte rr = part.ssg_env_param[SSG_ENV_PARAM_NEW_RR];
                    if ((((uint)(rr - 1)) & 0x80) != 0)
                    {
                        if (part.ssg_env_param_set[SSG_ENV_PARAM_NEW_RR] != 0) part.ssg_env_param[SSG_ENV_PARAM_NEW_RR]++;
                    }
                    else
                    {
                        uint next = (uint)(part.ssg_env_vol - rr);
                        bool carry = (next & 0x100) != 0;
                        part.ssg_env_vol = (byte)next;
                        if (carry) part.ssg_env_vol = 0;
                        byte newrr = part.ssg_env_param_set[SSG_ENV_PARAM_NEW_RR];
                        newrr = (byte)(newrr + newrr);
                        newrr = (byte)(newrr - 0x10);
                        part.ssg_env_param[SSG_ENV_PARAM_NEW_RR] = newrr;
                    }
                }
                break;
        }
    }

    private static bool ssg_env_tick_new_check(PmdPart part)
    {
        if (part.ssg_env_state_new == SSG_ENV_STATE_NEW_OFF) return false;
        byte prev = part.ssg_env_vol;
        ssg_env_tick_new(part);
        return part.ssg_env_vol != prev;
    }

    private byte part_lfo_init_fm(PmdPart part, byte note)
    {
        int n = note & 0xf;
        if (n == 0xc) { note = part.curr_note; n = note & 0xf; }
        part.curr_note = note;
        if (n == 0xf) { lfo_tick_if_needed(part); return note; }
        part.portamento_diff = 0;
        if (no_keyoff) lfo_tick_if_needed(part);
        else lfo_tick_if_needed_hlfo(part);
        return note;
    }

    private byte part_lfo_init_ssg(PmdPart part, byte note)
    {
        int n = note & 0xf;
        if (n == 0xc) { note = part.curr_note; n = note & 0xf; }
        part.curr_note = note;
        if (n == 0xf) { lfo_tick_if_needed(part); return note; }
        part.portamento_diff = 0;
        if (no_keyoff) { lfo_tick_if_needed(part); return note; }
        if (part.ssg_env_state_old != SSG_ENV_STATE_OLD_NEW)
        {
            part.ssg_env_state_old = SSG_ENV_STATE_OLD_AL;
            part.ssg_env_vol = 0;
            byte al = part.ssg_env_param_set[SSG_ENV_PARAM_OLD_AL] = part.ssg_env_param[SSG_ENV_PARAM_OLD_AL];
            if (al == 0)
            {
                part.ssg_env_state_old = SSG_ENV_STATE_OLD_SR;
                part.ssg_env_vol = part.ssg_env_param_set[SSG_ENV_PARAM_OLD_AD];
            }
            part.ssg_env_param_set[SSG_ENV_PARAM_OLD_SR] = part.ssg_env_param[SSG_ENV_PARAM_OLD_SR];
            part.ssg_env_param_set[SSG_ENV_PARAM_OLD_RR] = part.ssg_env_param[SSG_ENV_PARAM_OLD_RR];
            lfo_tick_if_needed_hlfo(part);
        }
        else
        {
            part.ssg_env_param[SSG_ENV_PARAM_NEW_AR] = (byte)(part.ssg_env_param_set[SSG_ENV_PARAM_NEW_AR] - 0x10);
            int dr = U8s8(part.ssg_env_param_set[SSG_ENV_PARAM_NEW_DR] - 0x10);
            if (dr < 0) dr += dr;
            part.ssg_env_param[SSG_ENV_PARAM_NEW_DR] = (byte)dr;
            int sr = U8s8(part.ssg_env_param_set[SSG_ENV_PARAM_NEW_SR] - 0x10);
            if (sr < 0) sr += sr;
            part.ssg_env_param[SSG_ENV_PARAM_NEW_SR] = (byte)sr;
            byte rr = part.ssg_env_param_set[SSG_ENV_PARAM_NEW_RR];
            rr = (byte)(rr + rr);
            rr = (byte)(rr - 0x10);
            part.ssg_env_param[SSG_ENV_PARAM_NEW_RR] = rr;
            part.ssg_env_vol = part.ssg_env_param_al;
            part.ssg_env_state_new = SSG_ENV_STATE_NEW_AR;
            ssg_env_tick_new_check(part);
            lfo_tick_if_needed_hlfo(part);
        }
        return note;
    }

    private void ssgeff_stop()
    {
        if (ppsdrv_enabled) pps?.Stop();   // PMDWin effend
        Wr(0x0a, 0x00);
        byte ssgout = opna_read_ssgout();
        ssgout |= (1 << 2) | (1 << 5);
        Wr(0x07, ssgout);
        ssgeff_priority = 0;
        ssgeff_num = 0xff;
        ssgeff_on = false;
    }

    private void ssgeff_advance()
    {
        var e = ssgeff_seq[ssgeff_ptr_idx];
        if (e.wait == 0xff) { ssgeff_stop(); return; }
        ssgeff_wait = e.wait;
        ssgeff_tonefreq = e.tone_freq;
        Wr(0x04, ssgeff_tonefreq);
        Wr(0x05, ssgeff_tonefreq >> 8);
        ssgeff_noisefreq = e.noise_freq;
        Wr(0x06, ssgeff_noisefreq);
        ssg_noise_freq_wrote = ssgeff_noisefreq;
        byte ssgout = opna_read_ssgout();
        ssgout = (byte)(ssgout & ~((1 << 2) | (1 << 5)));
        ssgout |= (byte)(((e.tone_mix ? 0 : 1) << 2) | ((e.noise_mix ? 0 : 1) << 5));
        ssgeff_tone_mix = e.tone_mix;
        ssgeff_noise_mix = e.noise_mix;
        Wr(0x07, ssgout);
        Wr(0x0a, e.env_level);
        Wr(0x0b, e.env_freq);
        Wr(0x0c, e.env_freq >> 8);
        Wr(0x0d, e.env_waveform);
        ssgeff_tonefreq_add = e.tonefreq_add;
        ssgeff_noisefreq_add = e.noisefreq_add;
        ssgeff_noisefreq_cnt_set = e.noisefreq_wait;
        ssgeff_noisefreq_cnt = ssgeff_noisefreq_cnt_set;
        ssgeff_ptr_idx++;
    }

    private void ssgeff_tick_idle()
    {
        ssgeff_tonefreq = (ushort)(ssgeff_tonefreq + ssgeff_tonefreq_add);
        Wr(0x04, ssgeff_tonefreq);
        Wr(0x05, ssgeff_tonefreq >> 8);
        if (ssgeff_noisefreq_add == 0 && ssgeff_noisefreq_cnt_set == 0) return;
        if (--ssgeff_noisefreq_cnt != 0) return;
        ssgeff_noisefreq_cnt = ssgeff_noisefreq_cnt_set;
        ssgeff_noisefreq = (byte)(ssgeff_noisefreq + ssgeff_noisefreq_add);
        Wr(0x06, ssgeff_noisefreq);
        ssg_noise_freq_wrote = ssgeff_noisefreq;
    }

    private void ssgeff_tick()
    {
        if (--ssgeff_wait != 0) ssgeff_tick_idle();
        else ssgeff_advance();
    }

    /// <summary>음색 자료 위치 (data 안, -1 = 없음).</summary>
    private int get_toneptr(byte tonenum)
    {
        if (tone_included)
        {
            for (int toneptr = tone_ptr; ; toneptr = (ushort)(toneptr + 0x1a))
            {
                if (datalen < toneptr + 0x1a) return -1;
                if (D(toneptr) == tonenum) return toneptr + 1;
            }
        }
        return -1;
    }

    private void part_do_keyoff_fm(PmdPart part)
    {
        int o = proc_ch - 1;
        int ch_ind = proc_ch - 1;
        if (opna_a1) { ch_ind += 3; o |= 4; }
        fm_slotkey[ch_ind] = (byte)(fm_slotkey[ch_ind] & ~part.fm_slotmask);
        o |= fm_slotkey[ch_ind];
        Wr(0x28, o);
    }

    private bool part_tone_slotmask_stop(PmdPart part)
    {
        byte mask = part.fm_tone_slotmask;
        if (mask == 0) return false;
        int addr = 0x3f + proc_ch;
        for (int s = 0; s < 4; s++, addr += 4)
        {
            if ((mask & (1 << (7 - s))) == 0) continue;
            reg_write(addr, 0x7f);
            reg_write(addr + 0x40, 0x7f);
        }
        part_do_keyoff_fm(part);
        return true;
    }

    private static readonly byte[] alg_output_slot_table = { 0x80, 0x80, 0x80, 0x80, 0xa0, 0xe0, 0xe0, 0xf0 };
    private static readonly byte[] alg_tone_slot_table = { 0xee, 0xee, 0xee, 0xee, 0xcc, 0x88, 0x88, 0x00 };

    private void part_tone_tl_update(PmdPart part, int tp)
    {
        for (int s = 0; s < 4; s++) part.fm_tone_tl[s] = D(tp + 0x04 + s);
    }

    private void part_tone_fm(PmdPart part)
    {
        int tp = get_toneptr(part.tonenum);
        if (tp < 0) return;
        if (part_tone_slotmask_stop(part))
        {
            byte fb_alg = D(tp + 0x18);
            if (tonemask_fb_alg) fb_alg = part.fb_alg;
            if (!opna_a1 && proc_ch == 3)
            {
                if (tonemask_fb_alg) fb_alg = fm3ex_fb_alg;
                else
                {
                    if ((part.fm_slotmask & 0x10) == 0)
                    {
                        fb_alg &= 0x7;
                        fb_alg |= (byte)(fm3ex_fb_alg & 0x38);
                    }
                    fm3ex_fb_alg = fb_alg;
                }
            }
            reg_write(0xaf + proc_ch, fb_alg);
            part.fb_alg = fb_alg;
            byte outslot = alg_output_slot_table[fb_alg & 7];
            if ((part.vol_lfo_slotmask & 0xf) == 0) part.vol_lfo_slotmask = outslot;
            if ((part.vol_lfo_slotmask_b & 0xf) == 0) part.vol_lfo_slotmask_b = outslot;
            part.fm_slotout = outslot;
            byte tone_slotmask = part.fm_tone_slotmask;
            byte tl_slotmask = (byte)(alg_tone_slot_table[fb_alg & 7] & tone_slotmask);
            for (int s = 0; s < 4; s++) if ((tone_slotmask & (1 << (7 - s))) != 0) reg_write(0x2f + proc_ch + s * 4, D(tp + s));
            for (int s = 0; s < 4; s++) if ((tl_slotmask & (1 << (7 - s))) != 0) reg_write(0x3f + proc_ch + s * 4, D(tp + 0x04 + s));
            for (int s = 0; s < 4; s++)
            {
                if ((tone_slotmask & (1 << (3 - s))) != 0)
                {
                    reg_write(0x4f + proc_ch + s * 4, D(tp + 0x08 + s));
                    reg_write(0x6f + proc_ch + s * 4, D(tp + 0x10 + s));
                }
                if ((tone_slotmask & (1 << (7 - s))) != 0)
                {
                    reg_write(0x5f + proc_ch + s * 4, D(tp + 0x0c + s));
                    reg_write(0x7f + proc_ch + s * 4, D(tp + 0x14 + s));
                }
            }
        }
        part_tone_tl_update(part, tp);
    }

    private void ssg_effect(int effnum)
    {
        if (effnum >= PmdSsgEff.Count) return;   // 원본은 == Count에서 표 밖을 읽음
        ssgeff_internal = true;
        if (ssgeff_disabled) return;
        ssgeff_num = (byte)effnum;
        if (ssgeff_priority > PmdSsgEff.Priority[effnum]) return;
        if (ppsdrv_enabled) pps?.Stop();   // PMDWin eff_main: 보통 효과음이 PPS를 끊음
        ssgeff_seq = PmdSsgEff.Data[effnum];
        ssgeff_ptr_idx = 0;
        parts[PART_SSG_3].mask_effect = true;
        ssgeff_advance();
        ssgeff_priority = PmdSsgEff.Priority[effnum];
        ssgeff_on = true;
    }

    private void cmd_null(PmdPart part, int n) { for (int i = 0; i < n; i++) cmdload(part); }
}
