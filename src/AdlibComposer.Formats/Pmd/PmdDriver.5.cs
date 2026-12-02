using System;

namespace AdlibComposer.Formats.Pmd;

// fmdriver_pmd.c 옮김 (5) — 명령 F3h~D3h (LFO · 엔벨로프 · 팬 · 리듬 · 음량 · 메아리 · 포르타멘토 · 효과음).
internal sealed partial class PmdDriver
{
    private void cmdf3_voldec_adpcm(PmdPart part)
    {
        int v = part.vol - 0x10;
        if (v < 0) v = 0;
        part.vol = (byte)v;
    }

    private void cmdf2_lfo(PmdPart part)
    {
        part.lfo_set.delay = cmdload(part);
        part.lfo_set.speed = cmdload(part);
        part.lfo_set.step = cmdload(part);
        part.lfo_set.times = cmdload(part);
        part.lfo.CopyFrom(part.lfo_set);
        lfo_reset(part);
    }

    private void cmdf1_lfo_switch(PmdPart part)
    {
        byte val = cmdload(part);
        if ((val & 0xf8) != 0) val = 1;
        part.lfof.freq = (val & 1) != 0;
        part.lfof.vol = (val & 2) != 0;
        part.lfof.sync = (val & 4) != 0;
        lfo_reset(part);
    }

    private void cmdf1_lfo_switch_fm(PmdPart part) { cmdf1_lfo_switch(part); fm3ex_mode_update_check(part); }
    private void cmdf1_ppsdrv(PmdPart part) { cmdload(part); }

    private void cmdf0_env_old(PmdPart part)
    {
        byte val = cmdload(part);
        part.ssg_env_param_set[SSG_ENV_PARAM_OLD_AL] = val;
        part.ssg_env_param[SSG_ENV_PARAM_OLD_AL] = val;
        val = cmdload(part);
        part.ssg_env_param_set[SSG_ENV_PARAM_OLD_AD] = val;
        val = cmdload(part);
        part.ssg_env_param_set[SSG_ENV_PARAM_OLD_SR] = val;
        part.ssg_env_param[SSG_ENV_PARAM_OLD_SR] = val;
        val = cmdload(part);
        part.ssg_env_param_set[SSG_ENV_PARAM_OLD_RR] = val;
        part.ssg_env_param[SSG_ENV_PARAM_OLD_RR] = val;
        if (part.ssg_env_state_old == SSG_ENV_STATE_OLD_NEW)
        {
            part.ssg_env_state_old = SSG_ENV_STATE_OLD_RR;
            part.ssg_env_vol = unchecked((byte)-15);
        }
    }

    private void cmdef_poke(PmdPart part)
    {
        byte reg = cmdload(part), d = cmdload(part);
        reg_write(reg, d);
    }

    private void cmdee_noise_freq(PmdPart part) { ssg_noise_freq = cmdload(part); }
    private void cmded_ssgmix(PmdPart part) { part.ssg_mix = cmdload(part); }

    private static byte hlfo_delay_check(PmdPart part, byte pan_ams_pms)
    {
        if (part.hlfo_delay != 0) pan_ams_pms &= 0xc0;
        return pan_ams_pms;
    }

    private void SetFm3Pan(byte v)
    {
        if (proc_ch == 3 && !opna_a1)
        {
            parts[PART_FM_3].pan = v; parts[PART_FM_3B].pan = v; parts[PART_FM_3C].pan = v; parts[PART_FM_3D].pan = v;
        }
    }

    private void part_set_pan(PmdPart part, byte pan)
    {
        byte pan_ams_pms = (byte)((pan & 3) << 6);
        pan_ams_pms |= (byte)(part.pan & 0x3f);
        part.pan = pan_ams_pms;
        SetFm3Pan(pan_ams_pms);
        if (part_masked(part)) return;
        pan_ams_pms = hlfo_delay_check(part, pan_ams_pms);
        reg_write(0xb3 + proc_ch, pan_ams_pms);
    }

    private void cmdec_pan(PmdPart part) { part_set_pan(part, cmdload(part)); }
    private void cmdec_pan_adpcm(PmdPart part) { part.pan = (byte)(cmdload(part) << 6); }

    private static readonly byte[] ppzPanTable = { 0, 9, 1, 5 };
    private void cmdec_pan_ppz8(PmdPart part)
    {
        byte pan = cmdload(part);
        part.pan = 0;
        if (pan < 4) part.pan = ppzPanTable[pan];
        ppz8?.ChannelPan(proc_ch, part.pan);
    }

    private static void opnarhythm_inc(byte[] inc, int val) { for (int i = 0; i < 6; i++) if ((val & (1 << i)) != 0) inc[i]++; }

    private void cmdeb_opnarhythm(PmdPart part)
    {
        byte val = cmdload(part);
        val &= opnarhythm_mask;
        if (val == 0) return;
        if (fadeout_vol != 0) opnarhythm_tl_write(opnarhythm_tl);
        if ((val & 0x80) == 0)
            for (int i = 0; i < 6; i++) if ((val & (1 << i)) != 0) Wr(0x18 + i, opnarhythm_ilpan[i]);
        Wr(0x10, val);
        if ((val & 0x80) != 0) { opnarhythm_inc(opnarhythm_dump_inc, val); opnarhythm &= (byte)(val ^ 0xff); }
        else { opnarhythm_inc(opnarhythm_shot_inc, val); opnarhythm |= val; }
    }

    private void cmdea_opnarhythm_il(PmdPart part)
    {
        byte val = cmdload(part);
        byte i = (byte)((val >> 5) - 1);
        if (i >= 6) return;
        byte ilpan = opnarhythm_ilpan[i];
        ilpan = (byte)(ilpan & ~0x1f);
        ilpan |= (byte)(val & 0x1f);
        opnarhythm_ilpan[i] = ilpan;
        Wr(0x18 + i, ilpan);
    }

    private void cmde9_opnarhythm_pan(PmdPart part)
    {
        byte val = cmdload(part);
        byte i = (byte)((val >> 5) - 1);
        if (i >= 6) return;
        byte ilpan = opnarhythm_ilpan[i];
        ilpan = (byte)(ilpan & ~0xc0);
        ilpan |= (byte)((val & 0x3) << 6);
        opnarhythm_ilpan[i] = ilpan;
        Wr(0x18 + i, ilpan);
    }

    private void cmde8_opnarhythm_tl(PmdPart part)
    {
        byte tl = cmdload(part);
        if (opnarhythm_voldown != 0) tl = (byte)(((ushort)tl * (0x100 - opnarhythm_voldown)) >> 8);
        opnarhythm_tl = tl;
        if (fadeout_vol != 0) tl = (byte)(((ushort)tl * (0x100 - fadeout_vol)) >> 8);
        Wr(0x11, tl);
    }

    private void cmde7_transpose_rel(PmdPart part) { part.transpose = (byte)(part.transpose + cmdload(part)); }

    private void cmde6_opnarhythm_tl_rel(PmdPart part)
    {
        int tl = opnarhythm_tl + U8s8(cmdload(part));
        if (tl > 0x3f) tl = 0x3f;
        if (tl < 0) tl = 0;
        opnarhythm_tl = (byte)tl;
        if (fadeout_vol != 0) tl = ((ushort)tl * (0x100 - fadeout_vol)) >> 8;
        Wr(0x11, tl);
    }

    private void cmde5_opnarhythm_il_rel(PmdPart part)
    {
        byte i = (byte)(cmdload(part) - 1);
        if (i >= 6) { part.ptr++; return; }
        int il = opnarhythm_ilpan[i] & 0x1f;
        il += U8s8(cmdload(part));
        if (il > 0x1f) il = 0x1f;
        if (il < 0) il = 0;
        opnarhythm_ilpan[i] = (byte)(opnarhythm_ilpan[i] & ~0x1f);
        opnarhythm_ilpan[i] |= (byte)il;
        Wr(0x18 + i, opnarhythm_ilpan[i]);
    }

    private void cmde4_hlfo_delay(PmdPart part) { part.hlfo_delay_set = cmdload(part); }

    private void cmde3_vol_add_fm(PmdPart part)
    {
        byte vol = (byte)(part.vol + cmdload(part));
        if (vol > 0x7f) vol = 0x7f;
        part.vol = vol;
    }

    private void cmde3_vol_add_ssg(PmdPart part)
    {
        byte vol = (byte)(part.vol + cmdload(part));
        if (vol > 0xf) vol = 0xf;
        part.vol = vol;
    }

    private void cmde3_vol_add_adpcm(PmdPart part)
    {
        int vol = part.vol + cmdload(part);
        if (vol > 0xff) vol = 0xff;
        part.vol = (byte)vol;
    }

    private void cmde2_vol_sub(PmdPart part)
    {
        int vol = part.vol - cmdload(part);
        if (vol < 0) vol = 0;
        part.vol = (byte)vol;
    }

    private void cmde1_ams_pms(PmdPart part)
    {
        byte pan_ams_pms = cmdload(part);
        pan_ams_pms |= (byte)(part.pan & 0xc0);
        part.pan = pan_ams_pms;
        SetFm3Pan(pan_ams_pms);
        if (part_masked(part)) return;
        pan_ams_pms = hlfo_delay_check(part, pan_ams_pms);
        reg_write(0xb3 + proc_ch, pan_ams_pms);
    }

    private void cmde0_hlfo(PmdPart part)
    {
        byte hlfo = cmdload(part);
        opna_last22 = hlfo;
        Wr(0x22, hlfo);
    }

    private void cmddf_meas_len(PmdPart part) { meas_len = cmdload(part); }

    private void cmdde_echo_init_add_fm(PmdPart part)
    {
        byte vol = (byte)(part.vol + cmdload(part));
        if (vol > 0x7f) vol = 0x7f;
        part.volume_save = (byte)(vol + 1);
        volume_saved = true;
    }

    private void cmdde_echo_init_add_ssg(PmdPart part)
    {
        byte vol = (byte)(part.vol + cmdload(part));
        if (vol > 0xf) vol = 0xf;
        part.volume_save = (byte)(vol + 1);
        volume_saved = true;
    }

    private void cmdde_echo_init_add_adpcm(PmdPart part)
    {
        int vol = part.vol + cmdload(part);
        if (vol > 0xfe) vol = 0xfe;
        part.volume_save = (byte)(vol + 1);
        volume_saved = true;
    }

    private void cmddd_echo_init_sub(PmdPart part)
    {
        int vol = part.vol - cmdload(part);
        if (vol < 0) vol = 0;
        part.volume_save = (byte)(vol + 1);
        volume_saved = true;
    }

    private void cmddc_status1(PmdPart part) { status1 = cmdload(part); }
    private void cmddb_status1_add(PmdPart part) { status1 = (byte)(status1 + cmdload(part)); }

    private void SetPortamento(PmdPart part, int freqdiff, byte clocks)
    {
        part.len = part.len_cnt = clocks;
        part_calc_gate(part);
        short p_add = 0, p_rem = 0;
        if (clocks != 0) { p_add = (short)(freqdiff / clocks); p_rem = (short)(freqdiff % clocks); }
        part.portamento_add = p_add;
        part.portamento_rem = p_rem;
        part.lfof.portamento = true;
    }

    private void cmdda_portamento_fm(PmdPart part)
    {
        byte note = cmdload(part);
        if (part_masked(part)) return;
        note = part_lfo_init_fm(part, note);
        note = part_note_transpose(part, note);
        note_freq_fm(part, note);
        ushort f1 = part.actual_freq;
        byte n1 = part.actual_note;
        note = cmdload(part);
        note = part_note_transpose(part, note);
        note_freq_fm(part, note);
        ushort f2 = part.actual_freq;
        part.actual_freq = f1;
        part.actual_note = n1;
        byte f2blk = (byte)(f2 >> 11), f1blk = (byte)(f1 >> 11);
        f1 &= 0x7ff;
        f2 &= 0x7ff;
        int blkdiff = (f2blk - f1blk) * 0x26a;
        int freqdiff = f2 - f1 + blkdiff;
        byte clocks = cmdload(part);
        SetPortamento(part, freqdiff, clocks);
        part_fm_out(part);
    }

    private void cmdda_portamento_ssg(PmdPart part)
    {
        byte note = cmdload(part);
        if (part_masked(part)) return;
        note = part_lfo_init_ssg(part, note);
        note = part_note_transpose(part, note);
        note_freq_ssg(part, note);
        ushort f1 = part.actual_freq;
        byte n1 = part.actual_note;
        note = cmdload(part);
        note = part_note_transpose(part, note);
        note_freq_ssg(part, note);
        ushort f2 = part.actual_freq;
        part.actual_freq = f1;
        part.actual_note = n1;
        byte clocks = cmdload(part);
        SetPortamento(part, f2 - f1, clocks);
        part_ssg_out(part);
    }

    private void cmdda_portamento_adpcm(PmdPart part)
    {
        byte note = cmdload(part);
        if (part_masked(part)) return;
        part_lfo_init_ssg(part, note);
        note = part_note_transpose(part, note);
        note_freq_adpcm(part, note);
        ushort f1 = part.actual_freq;
        byte n1 = part.actual_note;
        note = cmdload(part);
        note = part_note_transpose(part, note);
        note_freq_adpcm(part, note);
        ushort f2 = part.actual_freq;
        part.actual_freq = f1;
        part.actual_note = n1;
        byte clocks = cmdload(part);
        SetPortamento(part, f2 - f1, clocks);
        part_adpcm_out(part);
    }

    private void cmdda_portamento_ppz8(PmdPart part)
    {
        byte note = cmdload(part);
        if (part_masked(part)) return;
        part_lfo_init_ssg(part, note);
        note = part_note_transpose(part, note);
        note_freq_ppz8(part, note);
        uint f1 = ((uint)part.actual_freq_upper << 16) | part.actual_freq;
        byte n1 = part.actual_note;
        note = cmdload(part);
        note = part_note_transpose(part, note);
        note_freq_ppz8(part, note);
        uint f2 = ((uint)part.actual_freq_upper << 16) | part.actual_freq;
        part.actual_freq = (ushort)f1;
        part.actual_freq_upper = (ushort)(f1 >> 16);
        part.actual_note = n1;
        short freqdiff = U16s16((int)(((f2 - f1) >> 4) & 0xffff));
        byte clocks = cmdload(part);
        SetPortamento(part, freqdiff, clocks);
        part_ppz8_out(part);
    }

    private void cmdd6_md(PmdPart part)
    {
        part.md_speed = cmdload(part);
        part.md_speed_set = part.md_speed;
        part.md_depth = cmdload(part);
    }

    private void cmdd4_ssgeff(PmdPart part)
    {
        byte cmd = cmdload(part);
        if (part_masked(part)) return;
        if (cmd == 0) ssgeff_stop();
        else if (ppsdrv_enabled && (cmd & 0x80) != 0) pps_eff_main(part, cmd, 1);   // PMDWin eff_on2 → PPS
        else ssg_effect(cmd);
    }

    private void cmdd3_fmeff(PmdPart part)
    {
        cmdload(part);
    }
}
