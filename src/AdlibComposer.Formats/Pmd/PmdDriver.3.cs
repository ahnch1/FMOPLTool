using System;

namespace AdlibComposer.Formats.Pmd;

// fmdriver_pmd.c 옮김 (3) — 음 → 주파수, 게이트, 음량 · 주파수 출력 (FM · SSG · ADPCM · PPZ8).
internal sealed partial class PmdDriver
{
    private static byte part_note_transpose(PmdPart part, byte note)
    {
        if (note == 0x0f) return note;
        sbyte transpose = U8s8((byte)(part.transpose + part.transpose_master));
        if (transpose == 0) return note;
        byte octave = (byte)(note >> 4);
        note &= 0x0f;
        int newnote = note + transpose;
        if (transpose < 0) { while (newnote < 0) { octave--; newnote += 0xc; } }
        else { while (newnote >= 0xc) { octave++; newnote -= 0xc; } }
        note = (byte)newnote;
        return (byte)(octave << 4 | note);
    }

    private static readonly ushort[] fm_tonetable = { 0x026a, 0x028f, 0x02b6, 0x02df, 0x030b, 0x0339, 0x036a, 0x039e, 0x03d5, 0x0410, 0x044e, 0x048f, 0, 0, 0, 0 };
    private static readonly ushort[] ssg_tonetable = { 0x0ee8, 0x0e12, 0x0d48, 0x0c89, 0x0bd5, 0x0b2b, 0x0a8a, 0x09f3, 0x0964, 0x08dd, 0x085e, 0x07e6, 0, 0, 0, 0 };
    private static readonly ushort[] adpcm_tonetable = { 0x6264, 0x6840, 0x6e74, 0x7506, 0x7bfc, 0x835e, 0x8b2e, 0x9376, 0x9c3c, 0xa588, 0xaf62, 0xb9d0, 0, 0, 0, 0 };
    private static readonly ushort[] ppz8_tonetable = { 0x8000, 0x87a6, 0x8fb3, 0x9838, 0xa146, 0xaade, 0xb4ff, 0xbfcc, 0xcb34, 0xd747, 0xe418, 0xf1a5, 0, 0, 0, 0 };

    private static bool NoteOff(PmdPart part, byte note)
    {
        if ((note & 0xf) != 0xf) return false;
        part.actual_note = 0xff;
        if (!part.lfof.freq && !part.lfof_b.freq) part.actual_freq = 0;
        return true;
    }

    private static void note_freq_fm(PmdPart part, byte note)
    {
        if (NoteOff(part, note)) return;
        part.actual_note = note;
        ushort freq = fm_tonetable[note & 0x0f];
        freq |= (ushort)((note & 0x70) << 7);
        part.actual_freq = freq;
    }

    private static void note_freq_ssg(PmdPart part, byte note)
    {
        if (NoteOff(part, note)) return;
        part.actual_note = note;
        int octave = note >> 4;
        ushort tonefreq = ssg_tonetable[note & 0x0f];
        if (octave != 0)
        {
            tonefreq = (ushort)(tonefreq >> (octave - 1));
            bool inc = (tonefreq & 1) != 0;
            tonefreq >>= 1;
            if (inc) tonefreq++;
        }
        part.actual_freq = tonefreq;
    }

    private static void note_freq_adpcm(PmdPart part, byte note)
    {
        if (NoteOff(part, note)) return;
        part.actual_note = note;
        int octave = note >> 4;
        ushort tonefreq = adpcm_tonetable[note & 0x0f];
        if (octave <= 5) tonefreq = (ushort)(tonefreq >> (5 - octave));
        else
        {
            octave = 5;
            if ((tonefreq & 0x8000) == 0) { tonefreq = (ushort)(tonefreq << 1); octave++; }
            part.actual_note = (byte)((part.actual_note & 0xf) | (octave << 4));
        }
        part.actual_freq = tonefreq;
    }

    private static void note_freq_ppz8(PmdPart part, byte note)
    {
        if ((note & 0xf) == 0xf)
        {
            part.actual_note = 0xff;
            if (!part.lfof.freq && !part.lfof_b.freq) { part.actual_freq = 0; part.actual_freq_upper = 0; }
            return;
        }
        part.actual_note = note;
        int octave = (note >> 4) - 4;
        uint freq = ppz8_tonetable[note & 0x0f];
        if (octave < 0) freq >>= -octave; else freq <<= octave;
        part.actual_freq = (ushort)freq;
        part.actual_freq_upper = (ushort)(freq >> 16);
    }

    private void part_calc_gate(PmdPart part)
    {
        if (datalen < part.ptr + 1)
        {
            if (D(part.ptr) == 0xc1) { part.ptr++; part.gate = 0; return; }
        }
        byte gate = part.gate_abs;
        if (part.gate_rel != 0) gate = (byte)(gate + (((ushort)part.len_cnt * part.gate_rel) >> 8));
        if (part.gate_rand_range != 0)
        {
            ushort range = (ushort)(part.gate_rand_range & 0x7f);
            range++;
            ushort r = pmd_rand(range);
            if ((part.gate_rand_range & 0x80) != 0) gate = (byte)(gate - r); else gate = (byte)(gate + r);
        }
        if (part.gate_min != 0)
        {
            int len = part.len_cnt - part.gate_min;
            if (len < 0) { part.gate = 0; return; }
            if (gate >= len) gate = (byte)len;
        }
        part.gate = gate;
    }

    private static void fm_vol_out_sub(int slotmask, byte[] table, int vol)
    {
        vol &= 0xff;
        for (int s = 0; s < 4; s++)
        {
            if ((slotmask & (1 << (7 - s))) == 0) continue;
            if ((vol & 0x80) == 0)
            {
                int nv = table[s] - vol;
                if (nv < 0) nv = 0;
                table[s] = (byte)nv;
            }
            else
            {
                int nv = table[s] + (byte)(-vol);
                if (nv > 0xff) nv = 0xff;
                table[s] = (byte)nv;
            }
        }
    }

    private static readonly byte[] tladdr = { 0x4b, 0x43, 0x47, 0x3f };
    private static readonly byte[] toneind = { 3, 1, 2, 0 };

    private void fm_vol_out(PmdPart part)
    {
        byte slotmask = part.fm_slotmask;
        if (slotmask == 0) return;
        byte vol = part.volume_save;
        if (vol != 0) vol--; else vol = part.vol;
        if (part != parts[PART_FM_EFF])
        {
            if (fm_voldown != 0) { byte voldown = (byte)-fm_voldown; vol = (byte)((vol * voldown) >> 8); }
            if (fadeout_vol != 0) { byte fadeout = (byte)-fadeout_vol; vol = (byte)((vol * fadeout) >> 8); }
        }
        var table = new byte[] { 0x80, 0x80, 0x80, 0x80 };
        vol ^= 0xff;
        byte oslotmask = (byte)(slotmask & part.fm_slotout);
        int update_slots = oslotmask;
        for (int s = 0; s < 4; s++) if ((oslotmask & (1 << (7 - s))) != 0) table[s] = vol;
        if (vol != 0xff)
        {
            if (part.lfof.vol)
            {
                int l = slotmask & part.vol_lfo_slotmask;
                update_slots |= l;
                fm_vol_out_sub(l, table, part.lfo_diff);
            }
            if (part.lfof_b.vol)
            {
                int l = slotmask & part.vol_lfo_slotmask_b;
                update_slots |= l;
                fm_vol_out_sub(l, table, part.lfo_diff_b);
            }
        }
        for (int s = 0; s < 4; s++)
        {
            if ((update_slots & (1 << (7 - s))) == 0) continue;
            int sout = table[s] + part.fm_tone_tl[toneind[s]];
            if (sout > 0xff) sout = 0xff;
            sout -= 0x80;
            if (sout < 0) sout = 0;
            reg_write(tladdr[s] + proc_ch, sout);
        }
    }

    private void ssg_vol_out(PmdPart part)
    {
        if (part.ssg_env_state_old == SSG_ENV_STATE_OLD_OFF ||
            (part.ssg_env_state_old == SSG_ENV_STATE_OLD_NEW && part.ssg_env_state_new == SSG_ENV_STATE_NEW_OFF)) return;
        byte vol = part.volume_save;
        if (vol != 0) vol--; else vol = part.vol;
        if (ssg_voldown != 0) { uint voldown = (byte)-ssg_voldown; vol = (byte)(vol * voldown >> 8); }
        if (fadeout_vol != 0) { uint fadeout = (byte)-fadeout_vol; vol = (byte)(vol * fadeout >> 8); }
        if (vol != 0)
        {
            if (part.ssg_env_state_old == SSG_ENV_STATE_OLD_NEW)
            {
                uint envvol = part.ssg_env_vol;
                if (envvol == 0) vol = 0;
                else
                {
                    vol = (byte)(((vol * (envvol + 1)) & 0xff) >> 3);
                    if ((vol & 1) != 0) { vol >>= 1; vol++; }
                    else vol >>= 1;
                }
            }
            else
            {
                vol = (byte)(vol + part.ssg_env_vol);
                if ((vol & 0x80) != 0) vol = 0;
                if (vol > 0xf) vol = 0xf;
            }
            if (vol != 0 && (part.lfof.vol || part.lfof_b.vol))
            {
                int lfovol = 0;
                if (part.lfof.vol) lfovol += part.lfo_diff;
                if (part.lfof_b.vol) lfovol += part.lfo_diff_b;
                lfovol += vol;
                vol = (byte)lfovol;
                if (lfovol < 0) vol = 0;
                else if (lfovol > 0xf) vol = 0xf;
            }
        }
        Wr(0x07 + proc_ch, vol);
    }

    private void adpcm_vol_out(PmdPart part)
    {
        byte vol = part.volume_save;
        if (vol == 0) vol = part.vol;
        if (adpcm_voldown != 0) { byte voldown = (byte)-adpcm_voldown; vol = (byte)(vol * voldown >> 8); }
        if (fadeout_vol != 0)
        {
            byte fadeout = (byte)-fadeout_vol;
            fadeout = (byte)(((ushort)fadeout * fadeout) >> 8);
            vol = (byte)(vol * fadeout >> 8);
        }
        if (vol != 0)
        {
            if (part.ssg_env_state_old == SSG_ENV_STATE_OLD_NEW)
            {
                byte envvol = part.ssg_env_vol;
                if (envvol == 0) vol = 0;
                else
                {
                    int ivol = (vol * (envvol + 1)) >> 3;
                    if ((ivol & 1) != 0) { ivol >>= 1; ivol++; } else ivol >>= 1;
                    vol = (byte)ivol;
                }
            }
            else
            {
                int nv = vol + (U8s8(part.ssg_env_vol) << 4);
                if (nv > 0xff) nv = 0xff;
                if (nv < 0) nv = 0;
                vol = (byte)nv;
            }
            if (vol != 0 && (part.lfof.vol || part.lfof_b.vol))
            {
                // 원본: lfovol이 아니라 vol (uint8)에 더함
                int lfovol = 0;
                if (part.lfof.vol) vol = (byte)(vol + part.lfo_diff);
                if (part.lfof_b.vol) vol = (byte)(vol + part.lfo_diff_b);
                lfovol += vol;
                vol = (byte)lfovol;
                if (lfovol < 0) vol = 0;
                else if (lfovol > 0xff) vol = 0xff;
            }
        }
        Wr(0x10b, vol);
    }

    private void ppz8_vol_out(PmdPart part)
    {
        byte vol = part.volume_save;
        if (vol == 0) vol = part.vol;
        if (ppz8_voldown != 0) { byte voldown = (byte)-ppz8_voldown; vol = (byte)(vol * voldown >> 8); }
        if (fadeout_vol != 0) { byte fadeout = (byte)-fadeout_vol; vol = (byte)(vol * fadeout >> 8); }
        if (vol != 0)
        {
            if (part.ssg_env_state_old == SSG_ENV_STATE_OLD_NEW)
            {
                byte envvol = part.ssg_env_vol;
                if (envvol == 0) vol = 0;
                else
                {
                    int ivol = (vol * (envvol + 1)) >> 3;
                    if ((ivol & 1) != 0) { ivol >>= 1; ivol++; } else ivol >>= 1;
                    vol = (byte)ivol;
                }
            }
            else
            {
                int nv = vol + (U8s8(part.ssg_env_vol) << 4);
                if (nv > 0xff) nv = 0xff;
                if (nv < 0) nv = 0;
                vol = (byte)nv;
            }
            if (part.lfof.vol || part.lfof_b.vol)
            {
                int lfovol = 0;
                if (part.lfof.vol) lfovol += part.lfo_diff;
                if (part.lfof_b.vol) lfovol += part.lfo_diff_b;
                lfovol += vol;
                vol = (byte)lfovol;
                if (lfovol < 0) vol = 0;
                else if (lfovol > 0xff) vol = 0xff;
            }
        }
        if (ppz8 != null)
        {
            if (vol != 0) ppz8.ChannelVolume(proc_ch, vol >> 4);
            else ppz8.ChannelStop(proc_ch);
        }
    }

    private void ssg_freq_out(PmdPart part)
    {
        ushort freq = part.actual_freq;
        if (freq == 0) return;
        freq = (ushort)(freq + (ushort)part.portamento_diff);
        if (!part.flagext.detune)
        {
            freq = (ushort)(freq + (ushort)(-part.detune));
            if (part.lfof.freq) freq = (ushort)(freq + (ushort)(-part.lfo_diff));
            if (part.lfof_b.freq) freq = (ushort)(freq + (ushort)(-part.lfo_diff_b));
        }
        else
        {
            if (part.detune != 0)
            {
                int det = (freq * (int)part.detune) >> 12;
                if (det >= 0) det++; else det--;
                freq = (ushort)(freq + (ushort)(-det));
            }
            if (part.lfof.freq || part.lfof_b.freq)
            {
                int lfo = 0;
                if (part.lfof.freq) lfo += part.lfo_diff;
                if (part.lfof_b.freq) lfo += part.lfo_diff_b;
                if (lfo != 0)
                {
                    lfo = (freq * lfo) >> 12;
                    if (lfo >= 0) lfo++; else lfo--;
                    freq = (ushort)(freq + (ushort)(-lfo));
                }
            }
        }
        if (freq >= 0x8000) freq = 0;
        if (freq >= 0x1000) freq = 0x0fff;
        part.output_freq = freq;
        Wr((proc_ch - 1) * 2, freq);
        Wr((proc_ch - 1) * 2 + 1, freq >> 8);
    }

    private void adpcm_freq_out(PmdPart part)
    {
        ushort freq = part.actual_freq;
        if (freq == 0) return;
        freq = (ushort)(freq + (ushort)part.portamento_diff);
        uint det = 0;
        if (part.lfof.freq || part.lfof_b.freq)
        {
            if (part.lfof.freq) det = (uint)(det + part.lfo_diff);
            if (part.lfof_b.freq) det = (uint)(det + part.lfo_diff_b);
            det <<= 2;
        }
        det = (uint)(det + part.detune);
        int newfreq = freq + U16s16((int)(det & 0xffff));
        if (newfreq > 0xffff) newfreq = 0xffff;
        if (newfreq < 0) newfreq = 0;
        freq = (ushort)newfreq;
        part.output_freq = freq;
        Wr(0x109, freq);
        Wr(0x10a, freq >> 8);
    }

    private void ppz8_freq_out(PmdPart part)
    {
        uint freq = part.actual_freq | ((uint)part.actual_freq_upper << 16);
        if (freq == 0) return;
        if (part.portamento_diff != 0) freq = (uint)(freq + (part.portamento_diff << 4));
        int det = 0;
        if (part.lfof.freq || part.lfof_b.freq)
        {
            if (part.lfof.freq) det += part.lfo_diff;
            if (part.lfof_b.freq) det += part.lfo_diff_b;
        }
        det += part.detune;
        det = (int)((uint)det * (freq >> 8));     // C: int32 × uint32 → uint32
        long outfreq = (uint)(freq + (uint)det);  // C: uint32 + int32 → uint32
        if (outfreq < 0) outfreq = 0;
        if (outfreq > int.MaxValue) outfreq = int.MaxValue;
        part.output_freq = (uint)outfreq;
        ppz8?.ChannelFreq(proc_ch, (uint)outfreq);
    }

    private ushort part_ssg_readout()
    {
        ushort ret = (ushort)(0x0900 << (proc_ch - 1));
        ret |= opna_read_ssgout();
        return ret;
    }

    private void ssg_note_noise_out(PmdPart part)
    {
        if (part.actual_note == 0xff) return;
        ushort noteout = part_ssg_readout();
        byte ssgout = (byte)(noteout | (noteout >> 8));
        byte pmdout = (byte)((noteout >> 8) & part.ssg_mix);
        ssgout = (byte)(ssgout & ~pmdout);
        Wr(0x07, ssgout);
        if (ssg_noise_freq != ssg_noise_freq_wrote && (ssgeff_num & 0x80) != 0)
        {
            Wr(0x06, ssg_noise_freq);
            ssg_noise_freq_wrote = ssg_noise_freq;
        }
    }

    private void part_loop_check(PmdPart part)
    {
        loop.looped &= part.loop.looped;
        loop.ended &= part.loop.ended;
        loop.env &= part.loop.env;
    }
}
