using System;

namespace AdlibComposer.Formats.Pmd;

// fmdriver_pmd.c 옮김 (4) — 키온 · FM 주파수 · 파트 출력 · FM3 확장 · 명령 FFh~F3h.
internal sealed partial class PmdDriver
{
    private void part_fm_keyon(PmdPart part)
    {
        if (part.actual_note == 0xff) return;
        int idx = proc_ch - 1 + (opna_a1 ? 3 : 0);
        fm_slotkey[idx] |= part.fm_slotmask;
        if (part.slot_delay_cnt != 0) fm_slotkey[idx] &= part.slot_delay_mask;
        Wr(0x28, fm_slotkey[idx] | (proc_ch - 1) | ((opna_a1 ? 1 : 0) << 2));
    }

    private void part_adpcm_keyon(PmdPart part)
    {
        if (part.actual_note == 0xff) return;
        Wr(0x101, 0x02);
        Wr(0x100, 0x21);
        Wr(0x102, adpcm_start);
        Wr(0x103, adpcm_start >> 8);
        Wr(0x104, adpcm_stop);
        Wr(0x105, adpcm_stop >> 8);
        if (adpcm_start_loop == 0 && adpcm_stop_loop == 0)
        {
            Wr(0x100, 0xa0);
            Wr(0x101, part.pan | 0x02);
        }
        else
        {
            Wr(0x100, 0xb0);
            Wr(0x101, part.pan | 0x02);
            Wr(0x102, adpcm_start_loop);
            Wr(0x103, adpcm_start_loop >> 8);
            Wr(0x104, adpcm_stop_loop);
            Wr(0x105, adpcm_stop_loop >> 8);
        }
    }

    private void part_ppz8_keyon(PmdPart part)
    {
        if (part.actual_note == 0xff) return;
        ppz8?.ChannelPlay(proc_ch, part.tonenum);
    }

    private static uint blkfnum_normalize(ushort blk, ushort fnum)
    {
        for (; ; )
        {
            if ((fnum & 0x8000) != 0 || fnum < 0x26a)
            {
                int iblk = blk - 0x0800;
                if (iblk < 0)
                {
                    blk = 0;
                    if ((fnum & 0x8000) != 0) fnum = 0x0008;
                    if (fnum < 0x0008) fnum = 0x0008;
                    break;
                }
                blk = (ushort)iblk;
                fnum = (ushort)(fnum + 0x26a);
                continue;
            }
            if (fnum < 0x4d4) break;
            blk = (ushort)(blk + 0x0800);
            if (blk != 0x4000) { fnum = (ushort)(fnum - 0x26a); continue; }
            blk = 0x3800;
            if (fnum > 0x07ff) fnum = 0x7ff;
            break;
        }
        return ((uint)blk << 16) | fnum;
    }

    private static readonly byte[,] slot_addr = { { 0xad, 0xae, 0xac, 0xa6 }, { 0xa9, 0xaa, 0xa8, 0xa2 } };

    private void fm_freq_out(PmdPart part)
    {
        ushort fnum = part.actual_freq;
        if (fnum == 0) return;
        if (part.fm_slotmask == 0) return;
        ushort blk = (ushort)(fnum & 0x3800);
        fnum &= 0x7ff;
        fnum = (ushort)(fnum + (ushort)part.portamento_diff);
        fnum = (ushort)(fnum + (ushort)part.detune);
        if (proc_ch != 3 || opna_a1 || fm3ex_mode == 0x3f)
        {
            if (part.lfof.freq) fnum = (ushort)(fnum + (ushort)part.lfo_diff);
            if (part.lfof_b.freq) fnum = (ushort)(fnum + (ushort)part.lfo_diff_b);
            uint blkfnum = blkfnum_normalize(blk, fnum);
            blkfnum |= blkfnum >> 16;
            blkfnum &= 0xffff;
            part.output_freq = blkfnum;
            reg_write(proc_ch + 0xa3, (int)(blkfnum >> 8));
            reg_write(proc_ch + 0x9f, (int)blkfnum);
        }
        else
        {
            byte fm_slotmask = part.fm_slotmask;
            byte lfo_slotmask = part.vol_lfo_slotmask;
            if ((lfo_slotmask & 0x0f) == 0) lfo_slotmask = 0xf0;
            byte lfo_slotmask_b = part.vol_lfo_slotmask_b;
            if ((lfo_slotmask_b & 0x0f) == 0) lfo_slotmask_b = 0xf0;
            for (int s = 3; s >= 0; s--)
            {
                int slot_bit = 1 << (4 + s);
                if ((fm_slotmask & slot_bit) == 0) continue;
                ushort fnums = (ushort)(fnum + (ushort)fm3ex_det[s]);
                if ((lfo_slotmask & slot_bit) != 0 && part.lfof.freq) fnums = (ushort)(fnums + (ushort)part.lfo_diff);
                if ((lfo_slotmask_b & slot_bit) != 0 && part.lfof_b.freq) fnums = (ushort)(fnums + (ushort)part.lfo_diff_b);
                uint blkfnum = blkfnum_normalize(blk, fnums);
                blkfnum |= blkfnum >> 16;
                blkfnum &= 0xffff;
                part.output_freq = blkfnum;
                reg_write(slot_addr[0, s], (int)(blkfnum >> 8));
                reg_write(slot_addr[1, s], (int)blkfnum);
            }
        }
    }

    private void part_out_common(PmdPart part)
    {
        part.note_proc++;
        no_keyoff = false;
        volume_saved = false;
        part.ks_off = false;
        part.ks_off_mask = false;
        if (datalen > part.ptr + 1 && D(part.ptr) == 0xfb) part.ks_off_mask = true;
        part_loop_check(part);
    }

    private void volume_save_check(PmdPart part)
    {
        if (part.volume_save != 0 && part.actual_note != 0xff)
        {
            if (!volume_saved) part.volume_save = 0;
            volume_saved = false;
        }
    }

    private void part_fm_out(PmdPart part)
    {
        volume_save_check(part);
        fm_vol_out(part);
        fm_freq_out(part);
        part_fm_keyon(part);
        part_out_common(part);
    }

    private void part_ssg_out(PmdPart part)
    {
        volume_save_check(part);
        ssg_vol_out(part);
        ssg_freq_out(part);
        ssg_note_noise_out(part);
        part_out_common(part);
    }

    private void part_adpcm_out(PmdPart part)
    {
        volume_save_check(part);
        adpcm_vol_out(part);
        adpcm_freq_out(part);
        if (part.ks_off) part_adpcm_keyon(part);
        part_out_common(part);
    }

    private void part_ppz8_out(PmdPart part)
    {
        volume_save_check(part);
        ppz8_vol_out(part);
        ppz8_freq_out(part);
        if (part.ks_off) part_ppz8_keyon(part);
        part_out_common(part);
    }

    private static bool part_masked(PmdPart part) { return part.MaskAny; }

    private void fm_freq_out_mask(PmdPart part) { if (!part_masked(part)) fm_freq_out(part); }

    private void fm3ex_mode_update(PmdPart part)
    {
        int partbit;
        if (part == parts[PART_FM_3]) partbit = 1;
        else if (part == parts[PART_FM_3B]) partbit = 2;
        else if (part == parts[PART_FM_3C]) partbit = 4;
        else partbit = 8;
        bool fm3ex;
        if ((part.fm_slotmask & 0xf0) == 0) fm3ex = false;
        else if (part.fm_slotmask != 0xf0) fm3ex = true;
        else if ((part.vol_lfo_slotmask & 0x0f) == 0) fm3ex = false;
        else if (part.lfof.freq) fm3ex = true;
        else if ((part.vol_lfo_slotmask_b & 0x0f) == 0) fm3ex = false;
        else if (part.lfof_b.freq) fm3ex = true;
        else fm3ex = false;
        if (!fm3ex) fm3ex_needed = (byte)(fm3ex_needed & ~partbit);
        else fm3ex_needed |= (byte)partbit;
        byte mode = (fm3ex_needed != 0 || fm3ex_force) ? (byte)0x7f : (byte)0x3f;
        if (mode == fm3ex_mode) return;
        fm3ex_mode = mode;
        Wr(0x27, mode & 0xcf);
        if (mode == 0x3f) return;
        if (part == parts[PART_FM_3]) return;
        fm_freq_out_mask(parts[PART_FM_3]);
        if (part == parts[PART_FM_3B]) return;
        fm_freq_out_mask(parts[PART_FM_3B]);
        if (part == parts[PART_FM_3C]) return;
        fm_freq_out_mask(parts[PART_FM_3C]);
    }

    private bool fm3ex_mode_update_check(PmdPart part)
    {
        if (proc_ch == 3 && !opna_a1) { fm3ex_mode_update(part); return true; }
        return false;
    }

    private void cmdff_tonenum(PmdPart part)
    {
        byte tonenum = cmdload(part);
        part.tonenum = tonenum;
        if (!part_masked(part)) { part_tone_fm(part); return; }
        int tp = get_toneptr(tonenum);
        if (tp < 0) return;
        part.fb_alg = D(tp + 0x18);
        part_tone_tl_update(part, tp);
        if (proc_ch == 3 && part.fm_tone_slotmask != 0 && !opna_a1)
        {
            byte fb_alg = part.fb_alg;
            if ((part.fm_slotmask & 0x10) == 0) { fb_alg &= 0x07; fb_alg |= (byte)(fm3ex_fb_alg & 0x38); }
            fm3ex_fb_alg = fb_alg;
            part.fb_alg = fb_alg;
        }
    }

    private void cmdff_tonenum_adpcm(PmdPart part)
    {
        byte tonenum = cmdload(part);
        part.tonenum = tonenum;
        adpcm_start = adpcm_addr[tonenum, 0];
        adpcm_stop = adpcm_addr[tonenum, 1];
        adpcm_start_loop = 0;
        adpcm_stop_loop = 0;
        adpcm_release = 0x8000;
    }

    private void cmdff_tonenum_ppz8(PmdPart part)
    {
        part.tonenum = cmdload(part);
        ppz8?.ChannelLoopVoice(proc_ch, part.tonenum);
    }

    private void cmdfe_gate_abs(PmdPart part) { part.gate_abs = cmdload(part); part.gate_rand_range = 0; }
    private void cmdfd_vol(PmdPart part) { part.vol = cmdload(part); }

    private void cmdfc_tempo(PmdPart part)
    {
        byte val = cmdload(part);
        if (val < 0xfb)
        {
            timerb = val; timerb_bak = val;
            calc_tempo();
        }
        else if (val == 0xff)
        {
            byte t = cmdload(part);
            if (t < 0x12) t = 0x12;
            tempo = t; tempo_bak = t;
            calc_tempo_rev();
        }
        else if (val == 0xfe)
        {
            int diff = U8s8(cmdload(part));
            int tb = timerb_bak + diff;
            if (tb > 0xfa) tb = 0xfa;
            if (tb < 0) tb = 0;
            timerb = (byte)tb; timerb_bak = (byte)tb;
            calc_tempo();
        }
        else
        {
            int diff = U8s8(cmdload(part));
            int t = tempo_bak + diff;
            if (t > 0xff) t = 0xff;
            if (t < 0x12) t = 0x12;
            tempo = (byte)t; tempo_bak = (byte)t;
            calc_tempo_rev();
        }
        WorkTimerb = timerb;
    }

    private void cmdfb_tie(PmdPart part) { no_keyoff = true; }

    private void cmdfa_det(PmdPart part)
    {
        int val = cmdload(part);
        val |= cmdload(part) << 8;
        part.detune = U16s16(val);
    }

    private void cmdd5_detrel(PmdPart part)
    {
        int val = cmdload(part);
        val |= cmdload(part) << 8;
        part.detune = (short)(part.detune + U16s16(val));
    }

    private void cmdf9_repeat_reset(PmdPart part)
    {
        int ptr = cmdload(part);
        ptr |= cmdload(part) << 8;
        ptr = (ushort)(ptr + 1);
        if (datalen < ptr + 1) part.ptr = 0;
        else DW(ptr, 0);
    }

    private void cmdf8_repeat(PmdPart part)
    {
        byte repeat = cmdload(part);
        if (repeat != 0)
        {
            if (datalen < part.ptr + 1) { part.ptr = 0; return; }
            DW(part.ptr, D(part.ptr) + 1);
            byte repeatcnt = cmdload(part);
            if (repeat == repeatcnt) { part.ptr = (ushort)(part.ptr + 2); return; }
        }
        else
        {
            part.ptr++;
            part.loop.looped = true;
            part.loop.ended = false;
        }
        int p = cmdload(part);
        p |= cmdload(part) << 8;
        part.ptr = (ushort)(p + 2);
    }

    private void cmdf7_repeat_exit(PmdPart part)
    {
        int ptr = cmdload(part);
        ptr |= cmdload(part) << 8;
        if (datalen < ptr + 2) { part.ptr = 0; return; }
        byte repeat = D(ptr), repeatcnt = D(ptr + 1);
        if (repeatcnt == (byte)(repeat - 1) && repeatcnt == repeat - 1) part.ptr = (ushort)(ptr + 4);
    }

    private void cmdf6_set_loop(PmdPart part) { part.loop_ptr = part.ptr; }
    private void cmdf5_transpose(PmdPart part) { part.transpose = cmdload(part); }

    private void cmdf4_volinc_fm(PmdPart part)
    {
        part.vol = (byte)(part.vol + 4);
        if (part.vol > 0x7f) part.vol = 0x7f;
    }

    private void cmdf4_volinc_ssg(PmdPart part) { if (part.vol < 0xf) part.vol++; }

    private void cmdf4_volinc_adpcm(PmdPart part)
    {
        int nv = part.vol + 0x10;
        if (nv > 0xff) nv = 0xff;
        part.vol = (byte)nv;
    }

    private void cmdf3_voldec_fm(PmdPart part)
    {
        int v = part.vol - 4;
        if (v < 0) v = 0;
        part.vol = (byte)v;
    }

    private void cmdf3_voldec_ssg(PmdPart part) { if (part.vol != 0) part.vol--; }
}
