using System;

namespace AdlibComposer.Formats.Pmd;

// fmdriver_pmd.c 옮김 (6) — 명령 D2h~C0h (슬롯 가리개 · ADPCM 되풀이 · 새 엔벨로프 · FM3 확장 · 음량 낮추기 · MML 가리개).
internal sealed partial class PmdDriver
{
    private void cmdd2_fadeout(PmdPart part) { cmdload(part); }

    private void cmdd0_ssgnoisefreqadd(PmdPart part)
    {
        int nf = ssg_noise_freq + U8s8(cmdload(part));
        if (nf < 0) nf = 0;
        if (nf > 0x1f) nf = 0x1f;
        ssg_noise_freq = (byte)nf;
    }

    private void part_fm_keyon_if_not_masked(PmdPart part)
    {
        if (!part_masked(part) && !part.ks_off_mask) part_fm_keyon(part);
    }

    private void cmdcf_slotmask(PmdPart part)
    {
        byte data = cmdload(part);
        if ((data & 0x0f) != 0) part.fm_slotout = (byte)(data << 4);
        else
        {
            byte alg = 0;
            if (proc_ch == 3 && !opna_a1) alg = fm3ex_fb_alg;
            else
            {
                int tp = get_toneptr(part.tonenum);
                if (tp >= 0) alg = D(tp + 0x18);
            }
            alg &= 7;
            part.fm_slotout = alg_output_slot_table[alg];
        }
        data &= 0xf0;
        if (data == part.fm_slotmask) return;
        part.fm_slotmask = data;
        part.mask_slot = data == 0;
        if (fm3ex_mode_update_check(part) && part != parts[PART_FM_3])
        {
            part_fm_keyon_if_not_masked(parts[PART_FM_3]);
            if (part != parts[PART_FM_3B])
            {
                part_fm_keyon_if_not_masked(parts[PART_FM_3B]);
                if (part != parts[PART_FM_3C]) part_fm_keyon_if_not_masked(parts[PART_FM_3C]);
            }
        }
        byte tonemask = 0;
        if ((part.fm_slotmask & 0x80) != 0) tonemask |= 0x11;
        if ((part.fm_slotmask & 0x40) != 0) tonemask |= 0x44;
        if ((part.fm_slotmask & 0x20) != 0) tonemask |= 0x22;
        if ((part.fm_slotmask & 0x10) != 0) tonemask |= 0x88;
        part.fm_tone_slotmask = tonemask;
        part.proc_masked = part_masked(part);
    }

    private void cmdce_adpcm_loop(PmdPart part)
    {
        int diff = cmdload(part);
        diff |= cmdload(part) << 8;
        if ((diff & 0x8000) == 0) diff += adpcm_start; else diff += adpcm_stop;
        adpcm_start_loop = (ushort)diff;
        diff = cmdload(part);
        diff |= cmdload(part) << 8;
        if (diff != 0 && (diff & 0x80) == 0) diff += adpcm_start; else diff += adpcm_stop;
        adpcm_stop_loop = (ushort)diff;
        diff = cmdload(part);
        diff |= cmdload(part) << 8;
        if (diff != 0x8000)
        {
            if ((diff & 0x80) == 0) diff += adpcm_start; else diff += adpcm_stop;
        }
        adpcm_release = (ushort)diff;
    }

    private void cmdce_ppz8_loop(PmdPart part)
    {
        uint startoff = cmdload(part);
        startoff |= (uint)cmdload(part) << 8;
        uint endoff = cmdload(part);
        endoff |= (uint)cmdload(part) << 8;
        if (ppz8 != null)
        {
            uint len = ppz8.VoiceLength(part.tonenum);
            if ((startoff & 0x8000) != 0) startoff = (uint)(len + U16s16((int)startoff));
            if ((endoff & 0x8000) != 0) endoff = (uint)(len + U16s16((int)endoff));
            ppz8.ChannelLoopOffset(proc_ch, startoff, endoff);
        }
        cmdload(part); cmdload(part);
    }

    private void cmdcd_env_new(PmdPart part)
    {
        part.ssg_env_param_set[SSG_ENV_PARAM_NEW_AR] = (byte)(cmdload(part) & 0x1f);
        part.ssg_env_param_set[SSG_ENV_PARAM_NEW_DR] = (byte)(cmdload(part) & 0x1f);
        part.ssg_env_param_set[SSG_ENV_PARAM_NEW_SR] = (byte)(cmdload(part) & 0x1f);
        byte d = cmdload(part);
        part.ssg_env_param_set[SSG_ENV_PARAM_NEW_RR] = (byte)(d & 0xf);
        part.ssg_env_param_sl = (byte)((d >> 4) ^ 0xf);
        part.ssg_env_param_al = (byte)(cmdload(part) & 0xf);
        if (part.ssg_env_state_old != SSG_ENV_STATE_OLD_NEW)
        {
            part.ssg_env_state_old = SSG_ENV_STATE_OLD_NEW;
            part.ssg_env_state_new = SSG_ENV_STATE_NEW_RR;
            part.ssg_env_vol = 0;
        }
    }

    private void cmdcc_det_ext(PmdPart part) { part.flagext.detune = (cmdload(part) & 1) != 0; }
    private void cmdcb_lfo_waveform(PmdPart part) { part.lfo_waveform = cmdload(part); }
    private void cmdca_lfo_ext(PmdPart part) { part.flagext.lfo = (cmdload(part) & 1) != 0; }
    private void cmdc9_env_ext(PmdPart part) { part.flagext.env = (cmdload(part) & 1) != 0; }

    private void fm3ex_force_update()
    {
        fm3ex_force = false;
        for (int s = 0; s < 4; s++) if (fm3ex_det[s] != 0) fm3ex_force = true;
    }

    private void cmdc8_fm3ex_det(PmdPart part)
    {
        if (proc_ch != 3 || opna_a1) { cmd_null(part, 3); return; }
        byte mask = cmdload(part);
        int v = cmdload(part);
        v |= cmdload(part) << 8;
        short det = U16s16(v);
        for (int s = 0; s < 4; s++) if ((mask & (1 << s)) != 0) fm3ex_det[s] = det;
        fm3ex_force_update();
        fm3ex_mode_update(part);
    }

    private void cmdc7_fm3ex_det_add(PmdPart part)
    {
        if (proc_ch != 3 || opna_a1) { cmd_null(part, 3); return; }
        byte mask = cmdload(part);
        int det = cmdload(part);
        det |= cmdload(part) << 8;
        for (int s = 0; s < 4; s++) if ((mask & (1 << s)) != 0) fm3ex_det[s] = U16s16((ushort)fm3ex_det[s] + det);
        fm3ex_force_update();
        fm3ex_mode_update(part);
    }

    private void fm3ex_init(PmdPart part, ushort ptr)
    {
        part.ptr = ptr;
        part.len = part.len_cnt = 1;
        part.ks_off = true;
        part.ks_off_mask = true;
        part.md_cnt = 0xff; part.md_cnt_set = 0xff; part.md_cnt_b = 0xff; part.md_cnt_set_b = 0xff;
        part.actual_note = 0xff;
        part.curr_note = 0xff;
        part.vol = 0x6c;
        part.pan = parts[PART_FM_3].pan;
        part.mask_slot = true;
        part.loop.ended = false;
    }

    private void cmdc6_fm3ex_init(PmdPart part)
    {
        for (int i = 0; i < 3; i++)
        {
            int ptr = cmdload(part);
            ptr |= cmdload(part) << 8;
            if (ptr == 0) continue;
            fm3ex_init(parts[PART_FM_3B + i], (ushort)ptr);
        }
    }

    private void cmdc5_lfo_slotmask(PmdPart part)
    {
        byte mask = cmdload(part);
        mask &= 0x0f;
        if (mask != 0)
        {
            mask = (byte)(mask << 4);
            mask |= 0x0f;
            part.vol_lfo_slotmask = mask;
        }
        else part.vol_lfo_slotmask = part.fm_slotout;
        fm3ex_mode_update_check(part);
    }

    private void cmdc4_gate_rel(PmdPart part) { part.gate_rel = cmdload(part); }

    private void cmdc3_pan_ex(PmdPart part)
    {
        byte d = cmdload(part);
        cmdload(part);
        byte pan = d == 0 ? (byte)3 : (d & 0x80) != 0 ? (byte)1 : (byte)2;
        part_set_pan(part, pan);
    }

    private void cmdc3_pan_ex_adpcm(PmdPart part)
    {
        byte d = cmdload(part);
        cmdload(part);
        part.pan = d == 0 ? (byte)0xc0 : (d & 0x80) != 0 ? (byte)0x40 : (byte)0x80;
    }

    private void cmdc3_pan_ex_ppz8(PmdPart part)
    {
        byte d = cmdload(part);
        cmdload(part);
        if ((d & 0x80) == 0) { if (d > 4) d = 4; }
        else if (d < 0xfc) d = 0xfc;
        d = (byte)(d + 5);
        part.pan = d;
        ppz8?.ChannelPan(proc_ch, part.pan);
    }

    private void cmdc2_lfo_delay(PmdPart part)
    {
        byte d = cmdload(part);
        part.lfo.delay = d;
        part.lfo_set.delay = d;
        lfo_reset(part);
    }

    private byte VoldownRel(byte cur, byte orig, byte vol)
    {
        if (vol == 0) return orig;
        int nv = cur + U8s8(vol);
        if (nv > 0xff) nv = 0xff;
        if (nv < 0) nv = 0;
        return (byte)nv;
    }

    private void cmdc0_extended(PmdPart part, byte data)
    {
        if (data < 0xf7) { part.ptr = 0; return; }
        switch (data ^ 0xff)
        {
            case 0: fm_voldown = cmdload(part); break;
            case 1: fm_voldown = VoldownRel(fm_voldown, fm_voldown_orig, cmdload(part)); break;
            case 2: ssg_voldown = cmdload(part); break;
            case 3: ssg_voldown = VoldownRel(ssg_voldown, ssg_voldown_orig, cmdload(part)); break;
            case 4: adpcm_voldown = cmdload(part); break;
            case 5: adpcm_voldown = VoldownRel(adpcm_voldown, adpcm_voldown_orig, cmdload(part)); break;
            case 6: opnarhythm_voldown = cmdload(part); break;
            case 7: opnarhythm_voldown = VoldownRel(opnarhythm_voldown, opnarhythm_voldown_orig, cmdload(part)); break;
            case 8: pcm86_vol_spb = (cmdload(part) & 1) != 0; break;
        }
    }

    private static readonly byte[] unmask_regoff = { 3, 1, 2, 0 };

    private void part_fm_unmask(PmdPart part)
    {
        if (part.fm_tone_slotmask == 0) return;
        var tl = (byte[])part.fm_tone_tl.Clone();
        tonemask_fb_alg = true;
        part_tone_fm(part);
        tonemask_fb_alg = false;
        Array.Copy(tl, part.fm_tone_tl, 4);
        byte slotmask = (byte)((part.fm_slotout ^ 0xff) & part.fm_slotmask);
        if (slotmask != 0)
            for (int s = 0; s < 4; s++)
            {
                if ((slotmask & (1 << (7 - s))) == 0) continue;
                reg_write(0x3f + unmask_regoff[s] * 4 + proc_ch, tl[unmask_regoff[s]]);
            }
        reg_write(0xb3 + proc_ch, hlfo_delay_check(part, part.pan));
    }

    private void cmdc0_mml_mask_fm(PmdPart part)
    {
        byte d = cmdload(part);
        if (d >= 2) { cmdc0_extended(part, d); return; }
        if (d == 1)
        {
            part.mask_mml = false;
            bool masked = part_masked(part);
            part.mask_mml = true;
            if (!masked) part_tone_slotmask_stop(part);
            part.proc_masked = true;
        }
        else
        {
            part.mask_mml = false;
            if (part_masked(part)) part.proc_masked = true;
            else { part_fm_unmask(part); part.proc_masked = false; }
        }
    }

    private void cmdc0_mml_mask_ssg(PmdPart part)
    {
        byte d = cmdload(part);
        if (d >= 2) { cmdc0_extended(part, d); return; }
        if (d == 1)
        {
            part.mask_mml = false;
            bool masked = part_masked(part);
            part.mask_mml = true;
            if (!masked)
            {
                ushort ssgout = part_ssg_readout();
                ssgout |= (ushort)(ssgout >> 8);
                Wr(0x07, ssgout);
            }
            part.proc_masked = true;
        }
        else
        {
            part.mask_mml = false;
            part.proc_masked = part_masked(part);
        }
    }

    private void cmdc0_mml_mask_adpcm(PmdPart part)
    {
        byte d = cmdload(part);
        if (d >= 2) { cmdc0_extended(part, d); return; }
        if (d == 1)
        {
            part.mask_mml = false;
            bool masked = part_masked(part);
            part.mask_mml = true;
            if (!masked) { Wr(0x101, 0x02); Wr(0x100, 0x01); }
            part.proc_masked = true;
        }
        else
        {
            part.mask_mml = false;
            part.proc_masked = part_masked(part);
        }
    }
}
