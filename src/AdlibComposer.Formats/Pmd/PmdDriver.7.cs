using System;

namespace AdlibComposer.Formats.Pmd;

// fmdriver_pmd.c 옮김 (7) — 명령 C0h(PPZ8 · 리듬 가리개) ~ B1h, 명령 표, 파트별 명령 처리.
internal sealed partial class PmdDriver
{
    private void cmdc0_mml_mask_ppz8(PmdPart part)
    {
        byte d = cmdload(part);
        if (d >= 2) { cmdc0_extended(part, d); return; }
        if (d == 1)
        {
            part.mask_mml = false;
            bool masked = part_masked(part);
            part.mask_mml = true;
            if (!masked) ppz8?.ChannelStop(proc_ch);
            part.proc_masked = true;
        }
        else
        {
            part.mask_mml = false;
            part.proc_masked = part_masked(part);
        }
    }

    private void cmdc0_mml_mask_rhythm(PmdPart part)
    {
        byte d = cmdload(part);
        if (d >= 2) { cmdc0_extended(part, d); return; }
        part.mask_mml = d == 1;
    }

    private void cmdbf_lfo2(PmdPart part) { part_lfo_flip(part); cmdf2_lfo(part); part_lfo_flip(part); }

    private void cmdbe_lfo2_switch(PmdPart part)
    {
        byte val = cmdload(part);
        part.lfof_b.freq = (val & 1) != 0;
        part.lfof_b.vol = (val & 2) != 0;
        part.lfof_b.sync = (val & 4) != 0;
        part_lfo_flip(part);
        lfo_reset(part);
        part_lfo_flip(part);
    }

    private void cmdbe_lfo2_switch_fm(PmdPart part) { cmdbe_lfo2_switch(part); fm3ex_mode_update_check(part); }
    private void cmdbd_lfo2_md(PmdPart part) { part_lfo_flip(part); cmdd6_md(part); part_lfo_flip(part); }
    private void cmdbc_lfo2_waveform(PmdPart part) { part_lfo_flip(part); cmdcb_lfo_waveform(part); part_lfo_flip(part); }
    private void cmdbb_lfo2_ext(PmdPart part) { part_lfo_flip(part); cmdca_lfo_ext(part); part_lfo_flip(part); }

    private void cmdba_lfo2_slotmask(PmdPart part)
    {
        byte mask = (byte)(cmdload(part) & 0x0f);
        if (mask != 0) part.vol_lfo_slotmask_b = (byte)((mask << 4) | 0x0f);
        else part.vol_lfo_slotmask_b = part.fm_slotout;
        fm3ex_mode_update_check(part);
    }

    private void cmdb9_lfo2_delay(PmdPart part) { part_lfo_flip(part); cmdc2_lfo_delay(part); part_lfo_flip(part); }

    private static readonly byte[] slottl_table = { 0, 2, 1, 3 };

    private void cmdb8_slottl(PmdPart part)
    {
        byte data = cmdload(part);
        byte slotmask = (byte)((data & 0xf) & (part.fm_slotmask >> 4));
        byte val = cmdload(part);
        bool masked = part_masked(part);
        bool relative = (data & 0x80) != 0;
        for (int s = 0; s < 4; s++)
        {
            if ((slotmask & (1 << s)) == 0) continue;
            int si = slottl_table[s];
            if (!relative) part.fm_tone_tl[si] = (byte)(val & 0x7f);
            else
            {
                byte vol = (byte)(part.fm_tone_tl[si] + val);
                if ((vol & 0x80) != 0) vol = (val & 0x80) != 0 ? (byte)0 : (byte)0x7f;
                part.fm_tone_tl[si] = vol;
            }
            if (!masked) reg_write(0x3f + proc_ch + 4 * si, part.fm_tone_tl[si]);
        }
    }

    private void cmdb7_lfo_md_cnt(PmdPart part)
    {
        byte data = cmdload(part);
        bool b = (data & 0x80) != 0;
        data &= 0x7f;
        if (data == 0) data = 0xff;
        if (!b) part.md_cnt = part.md_cnt_set = data;
        else part.md_cnt_b = part.md_cnt_set_b = data;
    }

    private void part_write_fb(PmdPart part, int data)
    {
        byte newfb = (byte)((data & 7) << 3);
        byte fbalg;
        if (proc_ch == 3 && !opna_a1)
        {
            fm3ex_fb_alg &= 7;
            fm3ex_fb_alg |= newfb;
            fbalg = fm3ex_fb_alg;
        }
        else
        {
            part.fb_alg &= 7;
            part.fb_alg |= newfb;
            fbalg = part.fb_alg;
        }
        if (proc_ch == 3 && !opna_a1 && (part.fm_slotmask & 0x10) == 0) return;
        reg_write(0xaf + proc_ch, fbalg);
        part.fb_alg = fbalg;
    }

    private void cmdb6_fb(PmdPart part)
    {
        byte data = cmdload(part);
        if ((data & 0x80) == 0) { part_write_fb(part, data); return; }
        if ((data & 0x40) == 0) data &= 7;
        byte fbalg = (proc_ch == 3 && !opna_a1) ? fm3ex_fb_alg : part.fb_alg;
        fbalg >>= 3;
        fbalg &= 7;
        fbalg = (byte)(fbalg + data);
        if ((fbalg & 0x80) != 0) part_write_fb(part, 0);
        else if (fbalg > 7) part_write_fb(part, 7);
        else part_write_fb(part, fbalg);
    }

    private void cmdb5_slot_delay(PmdPart part)
    {
        byte data = cmdload(part);
        data = (byte)((~data) & 0xf);
        data <<= 4;
        part.slot_delay_mask = data;
        part.slot_delay = cmdload(part);
        part.slot_delay_cnt = part.slot_delay;
    }

    private void cmdb4_ppz8_init(PmdPart part)
    {
        for (int i = 0; i < 8; i++)
        {
            int ptr = cmdload(part);
            ptr |= cmdload(part) << 8;
            if (ptr == 0) continue;
            var pp = parts[PART_PPZ_1 + i];
            pp.ptr = (ushort)ptr;
            pp.len = pp.len_cnt = 1;
            pp.ks_off = true;
            pp.ks_off_mask = true;
            pp.md_cnt = 0xff; pp.md_cnt_set = 0xff; pp.md_cnt_b = 0xff; pp.md_cnt_set_b = 0xff;
            pp.actual_note = 0xff;
            pp.vol = 0x80;
            pp.pan = 5;
            pp.loop.ended = false;
        }
    }

    private void cmdb3_gate_min(PmdPart part) { part.gate_min = cmdload(part); }
    private void cmdb2_transpose_master(PmdPart part) { part.transpose_master = cmdload(part); }
    private void cmdb1_gate_rand_range(PmdPart part) { part.gate_rand_range = cmdload(part); }

    // ---- 명령 표 (index = cmd ^ 0xff, FFh..B1h)
    private const int CMD_CNT = 0x100 - 0xb1;
    private Action<PmdPart>[] cmd_table_fm, cmd_table_ssg, cmd_table_rhythm, cmd_table_adpcm, cmd_table_ppz8;

    private Action<PmdPart> N(int n) { return p => cmd_null(p, n); }

    private void BuildCmdTables()
    {
        cmd_table_fm = new Action<PmdPart>[]
        {
            cmdff_tonenum, cmdfe_gate_abs, cmdfd_vol, cmdfc_tempo, cmdfb_tie, cmdfa_det, cmdf9_repeat_reset, cmdf8_repeat,
            cmdf7_repeat_exit, cmdf6_set_loop, cmdf5_transpose, cmdf4_volinc_fm, cmdf3_voldec_fm, cmdf2_lfo, cmdf1_lfo_switch_fm, N(4),
            cmdef_poke, N(1), N(1), cmdec_pan, cmdeb_opnarhythm, cmdea_opnarhythm_il, cmde9_opnarhythm_pan, cmde8_opnarhythm_tl,
            cmde7_transpose_rel, cmde6_opnarhythm_tl_rel, cmde5_opnarhythm_il_rel, cmde4_hlfo_delay, cmde3_vol_add_fm, cmde2_vol_sub, cmde1_ams_pms, cmde0_hlfo,
            cmddf_meas_len, cmdde_echo_init_add_fm, cmddd_echo_init_sub, cmddc_status1, cmddb_status1_add, cmdda_portamento_fm, N(1), N(1),
            N(1), cmdd6_md, cmdd5_detrel, cmdd4_ssgeff, cmdd3_fmeff, cmdd2_fadeout, N(1), N(1),
            cmdcf_slotmask, N(6), N(5), N(1), cmdcb_lfo_waveform, cmdca_lfo_ext, N(1), cmdc8_fm3ex_det,
            cmdc7_fm3ex_det_add, cmdc6_fm3ex_init, cmdc5_lfo_slotmask, cmdc4_gate_rel, cmdc3_pan_ex, cmdc2_lfo_delay, N(0), cmdc0_mml_mask_fm,
            cmdbf_lfo2, cmdbe_lfo2_switch_fm, cmdbd_lfo2_md, cmdbc_lfo2_waveform, cmdbb_lfo2_ext, cmdba_lfo2_slotmask, cmdb9_lfo2_delay, cmdb8_slottl,
            cmdb7_lfo_md_cnt, cmdb6_fb, cmdb5_slot_delay, N(16), cmdb3_gate_min, cmdb2_transpose_master, cmdb1_gate_rand_range,
        };
        cmd_table_ssg = new Action<PmdPart>[]
        {
            N(1), cmdfe_gate_abs, cmdfd_vol, cmdfc_tempo, cmdfb_tie, cmdfa_det, cmdf9_repeat_reset, cmdf8_repeat,
            cmdf7_repeat_exit, cmdf6_set_loop, cmdf5_transpose, cmdf4_volinc_ssg, cmdf3_voldec_ssg, cmdf2_lfo, cmdf1_lfo_switch, cmdf0_env_old,
            cmdef_poke, cmdee_noise_freq, cmded_ssgmix, N(1), cmdeb_opnarhythm, cmdea_opnarhythm_il, cmde9_opnarhythm_pan, cmde8_opnarhythm_tl,
            cmde7_transpose_rel, cmde6_opnarhythm_tl_rel, cmde5_opnarhythm_il_rel, N(1), cmde3_vol_add_ssg, cmde2_vol_sub, N(1), N(1),
            cmddf_meas_len, cmdde_echo_init_add_ssg, cmddd_echo_init_sub, cmddc_status1, cmddb_status1_add, cmdda_portamento_ssg, N(1), N(1),
            N(1), cmdd6_md, cmdd5_detrel, cmdd4_ssgeff, cmdd3_fmeff, cmdd2_fadeout, N(1), cmdd0_ssgnoisefreqadd,
            N(1), N(6), cmdcd_env_new, cmdcc_det_ext, cmdcb_lfo_waveform, cmdca_lfo_ext, cmdc9_env_ext, N(3),
            N(3), N(6), N(1), cmdc4_gate_rel, N(2), cmdc2_lfo_delay, N(0), cmdc0_mml_mask_ssg,
            cmdbf_lfo2, cmdbe_lfo2_switch, cmdbd_lfo2_md, cmdbc_lfo2_waveform, cmdbb_lfo2_ext, N(1), cmdb9_lfo2_delay, N(2),
            cmdb7_lfo_md_cnt, N(1), N(2), N(16), cmdb3_gate_min, cmdb2_transpose_master, cmdb1_gate_rand_range,
        };
        cmd_table_rhythm = new Action<PmdPart>[]
        {
            N(1), N(1), cmdfd_vol, cmdfc_tempo, cmdfb_tie, cmdfa_det, cmdf9_repeat_reset, cmdf8_repeat,
            cmdf7_repeat_exit, cmdf6_set_loop, N(1), cmdf4_volinc_ssg, cmdf3_voldec_ssg, N(4), cmdf1_ppsdrv, N(4),
            cmdef_poke, N(1), N(1), N(1), cmdeb_opnarhythm, cmdea_opnarhythm_il, cmde9_opnarhythm_pan, cmde8_opnarhythm_tl,
            N(1), cmde6_opnarhythm_tl_rel, cmde5_opnarhythm_il_rel, N(1), cmde3_vol_add_rhythm, cmde2_vol_sub_rhythm, N(1), N(1),
            cmddf_meas_len, cmdde_echo_init_add_ssg, cmddd_echo_init_sub, cmddc_status1, cmddb_status1_add, N(1), N(1), N(1),
            N(1), N(2), cmdd5_detrel, cmdd4_ssgeff, cmdd3_fmeff, cmdd2_fadeout, N(1), N(1),
            N(1), N(6), N(5), N(1), N(1), N(1), N(1), N(3),
            N(3), N(6), N(1), N(1), N(2), N(1), N(0), cmdc0_mml_mask_rhythm,
            N(4), N(1), N(2), N(1), N(1), N(1), N(1), N(2),
            N(1), N(1), N(2), N(16), N(1), N(1), N(1),
        };
        cmd_table_adpcm = new Action<PmdPart>[]
        {
            cmdff_tonenum_adpcm, cmdfe_gate_abs, cmdfd_vol, cmdfc_tempo, cmdfb_tie, cmdfa_det, cmdf9_repeat_reset, cmdf8_repeat,
            cmdf7_repeat_exit, cmdf6_set_loop, cmdf5_transpose, cmdf4_volinc_adpcm, cmdf3_voldec_adpcm, cmdf2_lfo, cmdf1_lfo_switch, cmdf0_env_old,
            cmdef_poke, N(1), N(1), cmdec_pan_adpcm, cmdeb_opnarhythm, cmdea_opnarhythm_il, cmde9_opnarhythm_pan, cmde8_opnarhythm_tl,
            cmde7_transpose_rel, cmde6_opnarhythm_tl_rel, cmde5_opnarhythm_il_rel, N(1), cmde3_vol_add_adpcm, cmde2_vol_sub, N(1), N(1),
            cmddf_meas_len, cmdde_echo_init_add_adpcm, cmddd_echo_init_sub, cmddc_status1, cmddb_status1_add, cmdda_portamento_adpcm, N(1), N(1),
            N(1), cmdd6_md, cmdd5_detrel, cmdd4_ssgeff, cmdd3_fmeff, cmdd2_fadeout, N(1), N(1),
            N(1), cmdce_adpcm_loop, cmdcd_env_new, N(1), cmdcb_lfo_waveform, cmdca_lfo_ext, cmdc9_env_ext, N(3),
            N(3), N(6), N(1), cmdc4_gate_rel, cmdc3_pan_ex_adpcm, cmdc2_lfo_delay, N(0), cmdc0_mml_mask_adpcm,
            cmdbf_lfo2, cmdbe_lfo2_switch, cmdbd_lfo2_md, cmdbc_lfo2_waveform, cmdbb_lfo2_ext, cmdba_lfo2_slotmask, cmdb9_lfo2_delay, N(2),
            cmdb7_lfo_md_cnt, N(1), N(2), cmdb4_ppz8_init, cmdb3_gate_min, cmdb2_transpose_master, cmdb1_gate_rand_range,
        };
        cmd_table_ppz8 = new Action<PmdPart>[]
        {
            cmdff_tonenum_ppz8, cmdfe_gate_abs, cmdfd_vol, cmdfc_tempo, cmdfb_tie, cmdfa_det, cmdf9_repeat_reset, cmdf8_repeat,
            cmdf7_repeat_exit, cmdf6_set_loop, cmdf5_transpose, cmdf4_volinc_adpcm, cmdf3_voldec_adpcm, cmdf2_lfo, cmdf1_lfo_switch, cmdf0_env_old,
            cmdef_poke, N(1), N(1), cmdec_pan_ppz8, cmdeb_opnarhythm, cmdea_opnarhythm_il, cmde9_opnarhythm_pan, cmde8_opnarhythm_tl,
            cmde7_transpose_rel, cmde6_opnarhythm_tl_rel, cmde5_opnarhythm_il_rel, N(1), cmde3_vol_add_adpcm, cmde2_vol_sub, N(1), N(1),
            cmddf_meas_len, cmdde_echo_init_add_adpcm, cmddd_echo_init_sub, cmddc_status1, cmddb_status1_add, cmdda_portamento_ppz8, N(1), N(1),
            N(1), cmdd6_md, cmdd5_detrel, cmdd4_ssgeff, cmdd3_fmeff, cmdd2_fadeout, N(1), N(1),
            N(1), cmdce_ppz8_loop, cmdcd_env_new, N(1), cmdcb_lfo_waveform, cmdca_lfo_ext, cmdc9_env_ext, N(3),
            N(3), N(6), N(1), cmdc4_gate_rel, cmdc3_pan_ex_ppz8, cmdc2_lfo_delay, N(0), cmdc0_mml_mask_ppz8,
            cmdbf_lfo2, cmdbe_lfo2_switch, cmdbd_lfo2_md, cmdbc_lfo2_waveform, cmdbb_lfo2_ext, cmdba_lfo2_slotmask, cmdb9_lfo2_delay, N(2),
            cmdb7_lfo_md_cnt, N(1), N(2), N(16), cmdb3_gate_min, cmdb2_transpose_master, cmdb1_gate_rand_range,
        };
        BuildCmdTableP86();
        foreach (var t in new[] { cmd_table_fm, cmd_table_ssg, cmd_table_rhythm, cmd_table_adpcm, cmd_table_ppz8 })
            if (t.Length != CMD_CNT) throw new InvalidOperationException("PMD 명령 표 길이 " + t.Length);
    }

    private static void part_cmd(Action<PmdPart>[] table, PmdPart part, byte cmd)
    {
        if (cmd < 0xb1) { part.ptr = 0; return; }
        table[cmd ^ 0xff](part);
    }

    private void part_cmd_ssg(PmdPart part, byte cmd) { part_cmd(cmd_table_ssg, part, cmd); }
    private void part_cmd_fm(PmdPart part, byte cmd) { part_cmd(cmd_table_fm, part, cmd); }
    private void part_cmd_rhythm(PmdPart part, byte cmd) { part_cmd(cmd_table_rhythm, part, cmd); }
    private void part_cmd_adpcm(PmdPart part, byte cmd) { part_cmd(cmd_table_adpcm, part, cmd); }
    private void part_cmd_ppz8(PmdPart part, byte cmd) { part_cmd(cmd_table_ppz8, part, cmd); }
}
