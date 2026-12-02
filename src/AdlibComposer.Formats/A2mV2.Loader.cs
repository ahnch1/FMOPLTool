using System;
using System.IO;
using System.Text;

namespace AdlibComposer.Formats;

// AdPlug a2m-v2.cpp 옮김 (LGPL 2.1) — 매크로 표 처리 · 타이머 · 초기화 · A2M/A2T 읽기.
public sealed partial class A2mV2Player
{
    private const int IDLE = 0xfff, FINISHED = 0xffff;

    // tREGISTER_TABLE_DEF 안 칸 (fm 11 · freq_slide 2 · panning · duration)
    private static int RegDef(int pos) { return 6 + (pos - 1) * FmregDefSize; }

    private void macro_poll_proc()
    {
        for (int chan = 0; chan < 20; chan++)
        {
            int finished_flag = ch.keyoff_loop[chan] ? IDLE : FINISHED;
            var mt = ch.macro_table[chan];
            var rt = get_fmreg_table(mt.fmreg_ins);
            bool force_macro_keyon = false;

            if (rt != null && rt[0] != 0)
            {
                int rlen = rt[0], loop_begin = rt[1], loop_length = rt[2], keyoff_pos = rt[3];
                if (mt.fmreg_duration > 1) mt.fmreg_duration--;
                else
                {
                    if (mt.fmreg_pos <= rlen)
                    {
                        if (loop_begin != 0 && loop_length != 0)
                        {
                            if (mt.fmreg_pos == loop_begin + loop_length - 1) mt.fmreg_pos = (ushort)loop_begin;
                            else if (mt.fmreg_pos < rlen) mt.fmreg_pos++;
                            else mt.fmreg_pos = (ushort)finished_flag;
                        }
                        else if (mt.fmreg_pos < rlen) mt.fmreg_pos++;
                        else mt.fmreg_pos = (ushort)finished_flag;
                    }
                    else mt.fmreg_pos = (ushort)finished_flag;

                    if ((ch.freq_table[chan] | 0x2000) == ch.freq_table[chan] && keyoff_pos != 0 && mt.fmreg_pos >= keyoff_pos)
                        mt.fmreg_pos = IDLE;
                    else if ((ch.freq_table[chan] | 0x2000) != ch.freq_table[chan] && mt.fmreg_pos != 0 && keyoff_pos != 0 &&
                             (mt.fmreg_pos < keyoff_pos || mt.fmreg_pos == IDLE))
                        mt.fmreg_pos = (ushort)keyoff_pos;

                    if (mt.fmreg_pos != 0 && mt.fmreg_pos != IDLE && mt.fmreg_pos != finished_flag)
                    {
                        int d = RegDef(mt.fmreg_pos);
                        mt.fmreg_duration = rt[d + 14];
                        if (mt.fmreg_duration != 0)
                        {
                            uint disabled = instruments[mt.fmreg_ins - 1].dis_fmreg_cols;
                            force_macro_keyon = false;
                            if (mt.fmreg_pos == 1)
                            {
                                uint adsr_disabled = disabled & ((1u << 0) | (1u << 1) | (1u << 2) | (1u << 3) | (1u << 12) | (1u << 13) | (1u << 14) | (1u << 15));
                                if (is_ins_adsr_data_empty(ch.voice_table[chan]) && adsr_disabled == 0) force_macro_keyon = true;
                            }
                            var f = ch.fmpar_table[chan];
                            for (int bit = 0; bit < 28; bit++)
                            {
                                if ((disabled & (1u << bit)) != 0) continue;
                                switch (bit)
                                {
                                    case 0: SetBits(f, 4, 4, 4, GetBits(rt, d + 4, 4, 4)); break;
                                    case 1: SetBits(f, 4, 0, 4, GetBits(rt, d + 4, 0, 4)); break;
                                    case 2: SetBits(f, 6, 4, 4, GetBits(rt, d + 6, 4, 4)); break;
                                    case 3: SetBits(f, 6, 0, 4, GetBits(rt, d + 6, 0, 4)); break;
                                    case 4: SetBits(f, 8, 0, 3, GetBits(rt, d + 8, 0, 3)); break;
                                    case 5: set_ins_volume(63 - GetBits(rt, d + 2, 0, 6), BYTE_NULL, chan); break;
                                    case 6: SetBits(f, 2, 6, 2, GetBits(rt, d + 2, 6, 2)); break;
                                    case 7: SetBits(f, 0, 0, 4, GetBits(rt, d + 0, 0, 4)); break;
                                    case 8: SetBits(f, 0, 7, 1, GetBits(rt, d + 0, 7, 1)); break;
                                    case 9: SetBits(f, 0, 6, 1, GetBits(rt, d + 0, 6, 1)); break;
                                    case 10: SetBits(f, 0, 4, 1, GetBits(rt, d + 0, 4, 1)); break;
                                    case 11: SetBits(f, 0, 5, 1, GetBits(rt, d + 0, 5, 1)); break;
                                    case 12: SetBits(f, 5, 4, 4, GetBits(rt, d + 5, 4, 4)); break;
                                    case 13: SetBits(f, 5, 0, 4, GetBits(rt, d + 5, 0, 4)); break;
                                    case 14: SetBits(f, 7, 4, 4, GetBits(rt, d + 7, 4, 4)); break;
                                    case 15: SetBits(f, 7, 0, 4, GetBits(rt, d + 7, 0, 4)); break;
                                    case 16: SetBits(f, 9, 0, 3, GetBits(rt, d + 9, 0, 3)); break;
                                    case 17: set_ins_volume(BYTE_NULL, 63 - GetBits(rt, d + 3, 0, 6), chan); break;
                                    case 18: SetBits(f, 3, 6, 2, GetBits(rt, d + 3, 6, 2)); break;
                                    case 19: SetBits(f, 1, 0, 4, GetBits(rt, d + 1, 0, 4)); break;
                                    case 20: SetBits(f, 1, 7, 1, GetBits(rt, d + 1, 7, 1)); break;
                                    case 21: SetBits(f, 1, 6, 1, GetBits(rt, d + 1, 6, 1)); break;
                                    case 22: SetBits(f, 1, 4, 1, GetBits(rt, d + 1, 4, 1)); break;
                                    case 23: SetBits(f, 1, 5, 1, GetBits(rt, d + 1, 5, 1)); break;
                                    case 24: SetBits(f, 10, 0, 1, GetBits(rt, d + 10, 0, 1)); break;
                                    case 25: SetBits(f, 10, 1, 3, GetBits(rt, d + 10, 1, 3)); break;
                                    case 27: if (!ch.pan_lock[chan]) ch.panning_table[chan] = rt[d + 13]; break;
                                }
                            }
                            update_modulator_adsrw(chan);
                            update_carrier_adsrw(chan);
                            update_fmpar(chan);

                            int macro_flags = rt[d + 10];
                            if (force_macro_keyon || (macro_flags & 0x80) != 0)
                            {
                                if (!(is_4op_chan(chan) && is_4op_chan_hi(chan)))
                                {
                                    output_note(ch.event_table[chan].note, ch.event_table[chan].instr_def, chan, false, true);
                                    if (is_4op_chan(chan) && is_4op_chan_lo(chan)) init_macro_table(chan - 1, 0, ch.voice_table[chan - 1], 0);
                                }
                            }
                            else if ((macro_flags & 0x40) != 0)
                            {
                                key_on(chan);
                                change_freq(chan, ch.freq_table[chan]);
                            }
                            else if ((macro_flags & 0x20) != 0)
                            {
                                if (ch.freq_table[chan] != 0)
                                {
                                    ch.zero_fq_table[chan] = ch.freq_table[chan];
                                    ch.freq_table[chan] = (ushort)(ch.freq_table[chan] & ~0x1fff);
                                    change_freq(chan, ch.freq_table[chan]);
                                }
                                else if (ch.zero_fq_table[chan] != 0)
                                {
                                    ch.freq_table[chan] = ch.zero_fq_table[chan];
                                    ch.zero_fq_table[chan] = 0;
                                    change_freq(chan, ch.freq_table[chan]);
                                }
                            }

                            short freq_slide = (short)(rt[d + 11] | rt[d + 12] << 8);
                            if ((disabled & (1u << 26)) == 0)
                            {
                                if (freq_slide > 0) portamento_up(chan, freq_slide, nFreq(12 * 8 + 1));
                                else if (freq_slide < 0) portamento_down(chan, Math.Abs((int)freq_slide), nFreq(0));
                            }
                        }
                    }
                }
            }

            var at = get_arpeggio_table(mt.arpg_table);
            if (at != null && at[0] != 0 && at[1] != 0)
            {
                int alen = at[0], aspeed = at[1], loop_begin = at[2], loop_length = at[3], keyoff_pos = at[4];
                if (mt.arpg_count == aspeed)
                {
                    mt.arpg_count = 1;
                    if (mt.arpg_pos <= alen)
                    {
                        if (loop_begin != 0 && loop_length != 0)
                        {
                            if (mt.arpg_pos == loop_begin + (loop_length - 1)) mt.arpg_pos = (ushort)loop_begin;
                            else if (mt.arpg_pos < alen) mt.arpg_pos++;
                            else mt.arpg_pos = (ushort)finished_flag;
                        }
                        else if (mt.arpg_pos < alen) mt.arpg_pos++;
                        else mt.arpg_pos = (ushort)finished_flag;
                    }
                    else mt.arpg_pos = (ushort)finished_flag;

                    if ((ch.freq_table[chan] | 0x2000) == ch.freq_table[chan] && keyoff_pos != 0 && mt.arpg_pos >= keyoff_pos)
                        mt.arpg_pos = IDLE;
                    else if ((ch.freq_table[chan] | 0x2000) != ch.freq_table[chan] && keyoff_pos != 0 &&
                             (mt.arpg_pos < keyoff_pos || mt.arpg_pos == IDLE))
                        mt.arpg_pos = (ushort)keyoff_pos;

                    if (mt.arpg_pos != 0 && mt.arpg_pos != IDLE && mt.arpg_pos != finished_flag)
                    {
                        sbyte fine_tune = get_instr_fine_tune(ch.event_table[chan].instr_def);
                        int dv = ArpData(at, mt.arpg_pos - 1);
                        if (dv == 0) change_frequency(chan, (ushort)(nFreq(mt.arpg_note - 1) + fine_tune));
                        else if (dv <= 96) change_frequency(chan, (ushort)(nFreq(MaxU(mt.arpg_note + ArpData(at, mt.arpg_pos), 97) - 1) + fine_tune));
                        else if (dv >= 0x80 && dv <= 0x80 + 12 * 8 + 1) change_frequency(chan, (ushort)(nFreq(dv - 0x80 - 1) + fine_tune));
                    }
                }
                else mt.arpg_count++;
            }

            var vt = get_vibrato_table(mt.vib_table);
            if (vt != null && vt[0] != 0 && vt[1] != 0 && !mt.vib_paused)
            {
                int vlen = vt[0], vspeed = vt[1], loop_begin = vt[3], loop_length = vt[4], keyoff_pos = vt[5];
                if (mt.vib_count == vspeed)
                {
                    if (mt.vib_delay != 0) mt.vib_delay--;
                    else
                    {
                        mt.vib_count = 1;
                        if (mt.vib_pos <= vlen)
                        {
                            if (loop_begin != 0 && loop_length != 0)
                            {
                                if (mt.vib_pos == loop_begin + (loop_length - 1)) mt.vib_pos = (ushort)loop_begin;
                                else if (mt.vib_pos < vlen) mt.vib_pos++;
                                else mt.vib_pos = (ushort)finished_flag;
                            }
                            else if (mt.vib_pos < vlen) mt.vib_pos++;
                            else mt.vib_pos = (ushort)finished_flag;
                        }
                        else mt.vib_pos = (ushort)finished_flag;

                        if ((ch.freq_table[chan] | 0x2000) == ch.freq_table[chan] && keyoff_pos != 0 && mt.vib_pos >= keyoff_pos)
                            mt.vib_pos = IDLE;
                        else if ((ch.freq_table[chan] | 0x2000) != ch.freq_table[chan] && mt.vib_pos != 0 && keyoff_pos != 0 &&
                                 (mt.vib_pos < keyoff_pos || mt.vib_pos == IDLE))
                            mt.vib_pos = (ushort)keyoff_pos;

                        if (mt.vib_pos != 0 && mt.vib_pos != IDLE && mt.vib_pos != finished_flag)
                        {
                            int prev = VibData(vt, mt.vib_pos - 1);
                            if (prev > 0) macro_vibrato__porta_up(chan, VibData(vt, mt.vib_pos));
                            else if (prev < 0) macro_vibrato__porta_down(chan, Math.Abs(VibData(vt, mt.vib_pos)));
                            else change_freq(chan, mt.vib_freq);
                        }
                    }
                }
                else mt.vib_count++;
            }
        }
    }

    /// <summary>arpeggio data[i] (원본 표는 data[255]라 그 밖은 0).</summary>
    private static int ArpData(byte[] at, int i) { int a = 5 + i; return i >= 0 && a < at.Length ? at[a] : 0; }
    private static int VibData(byte[] vt, int i) { int a = 6 + i; return i >= 0 && a < vt.Length ? (sbyte)vt[a] : 0; }

    private void newtimer()
    {
        if (ticklooper == 0 && irq_mode)
        {
            poll_proc();
            if (IRQ_freq != tempo * _macro_speedup()) IRQ_freq = (short)((tempo < 18 ? 18 : tempo) * _macro_speedup());
        }
        if (macro_ticklooper == 0 && irq_mode) macro_poll_proc();
        ticklooper++;
        if (tempo == 0 || ticklooper >= IRQ_freq / tempo) ticklooper = 0;
        macro_ticklooper++;
        if (tempo == 0 || macro_ticklooper >= IRQ_freq / (tempo * _macro_speedup())) macro_ticklooper = 0;
    }

    private static readonly byte[] _4op_main_chan = { 1, 3, 5, 10, 12, 14 };

    private void init_buffers()
    {
        ch = new ChData();
        if (lockvol) for (int i = 0; i < 20; i++) ch.volume_lock[i] = ((songinfo.lock_flags[i] >> 4) & 1) != 0;
        if (panlock) for (int i = 0; i < 20; i++) ch.panning_table[i] = (byte)(songinfo.lock_flags[i] & 3);
        if (lockVP) for (int i = 0; i < 20; i++) ch.peak_lock[i] = ((songinfo.lock_flags[i] >> 5) & 1) != 0;
        for (int i = 0; i < 6; i++)
        {
            int m = _4op_main_chan[i];
            ch.vol4op_lock[m] = (songinfo.lock_flags[m] | 0x40) == songinfo.lock_flags[m];
            ch.vol4op_lock[m - 1] = (songinfo.lock_flags[m - 1] | 0x40) == songinfo.lock_flags[m - 1];
        }
        for (int i = 0; i < 20; i++) ch.volslide_type[i] = (byte)((songinfo.lock_flags[i] >> 2) & 3);
        for (int i = 0; i < 20; i++) { ch.notedel_table[i] = BYTE_NULL; ch.notecut_table[i] = BYTE_NULL; ch.loopbck_table[i] = BYTE_NULL; }
        for (int i = 0; i < 20; i++) for (int j = 0; j < 256; j++) ch.loop_table[i, j] = BYTE_NULL;
    }

    private void init_player()
    {
        opl2out(0x01, 0);
        for (int i = 0; i < 18; i++) opl2out(0xb0 + regoffs_n(i), 0);
        for (int i = 0x80; i <= 0x8d; i++) opl2out(i, BYTE_NULL);
        for (int i = 0x90; i <= 0x95; i++) opl2out(i, BYTE_NULL);
        misc_register = (byte)((tremolo_depth << 7) + (vibrato_depth << 6) + ((percussion_mode ? 1 : 0) << 5));
        opl2out(0x01, 0x20);
        opl2out(0x08, 0x40);
        opl3exp(0x0105);
        opl3exp(0x04 + (songinfo.flag_4op << 8));
        key_off(16);
        key_off(17);
        opl2out(0xbd, misc_register);
        init_buffers();
        current_tremolo_depth = tremolo_depth;
        current_vibrato_depth = vibrato_depth;
        global_volume = 63;
        vibtrem_speed_factor = def_vibtrem_speed_factor;
        vibtrem_table_size = def_vibtrem_table_size;
        Array.Copy(def_vibtrem_table, vibtrem_table, 256);
        for (int i = 0; i < 20; i++)
        {
            ch.arpState[0, i] = 1;
            ch.arpState[1, i] = 1;
            ch.voice_table[i] = (byte)(i + 1);
        }
    }

    private void a2t_stop()
    {
        irq_mode = false;
        global_volume = 63;
        current_tremolo_depth = tremolo_depth;
        current_vibrato_depth = vibrato_depth;
        pattern_break = false;
        current_order = 0;
        current_pattern = 0;
        current_line = 0;
        playback_speed_shift = 0;
        for (int i = 0; i < 20; i++) release_sustaining_sound(i);
        opl2out(0xbd, 0);
        opl3exp(0x0004);
        opl3exp(0x0005);
        lockvol = false;
        panlock = false;
        lockVP = false;
        init_buffers();
        speed = 4;
        update_timer(50);
    }

    private void init_songdata()
    {
        songinfo = new SongInfo();
        for (int i = 0; i < 0x80; i++) songinfo.pattern_order[i] = 0x80;
        IRQ_freq_shift = 0;
        playback_speed_shift = 0;
        songinfo.patt_len = 64;
        songinfo.nm_tracks = 18;
        songinfo.tempo = tempo;
        songinfo.speed = speed;
        songinfo.macro_speedup = 1;
        speed_update = false;
        lockvol = false;
        panlock = false;
        lockVP = false;
        tremolo_depth = 0;
        vibrato_depth = 0;
        volume_scaling = false;
        percussion_mode = false;
    }

    // ------------------------------------------------------------ 읽기

    private byte[] tune = new byte[0];
    private A2Lzh lzh;

    private static uint U16(byte[] b, int a) { return a >= 0 && a + 1 < b.Length ? (uint)(b[a] | b[a + 1] << 8) : 0; }
    private static uint U32(byte[] b, int a) { return a >= 0 && a + 3 < b.Length ? (uint)(b[a] | b[a + 1] << 8 | b[a + 2] << 16 | b[a + 3] << 24) : 0; }
    private static string CStr(byte[] b, int at, int n)
    {
        int len = 0;
        while (len < n && at + len < b.Length && b[at + len] != 0) len++;
        return KoreanText.ShiftJis.GetString(b, at, len).Trim();
    }

    public override void Load(byte[] data)
    {
        tune = data;
        bool ok = false;
        if (data.Length > 10 && Encoding.ASCII.GetString(data, 0, 10) == "_A2module_") ok = a2m_import(data.Length);
        else if (data.Length > 15 && Encoding.ASCII.GetString(data, 0, 15) == "_A2tiny_module_") ok = a2t_import(data.Length);
        else throw new InvalidDataException("A2M · A2T (AdLib Tracker II) 파일이 아닙니다.");
        if (!ok) throw new InvalidDataException("A2M · A2T 자료를 읽지 못했습니다 (판 " + ffver + ").");
        Rewind(0);
    }

    private void a2t_depack(int srcAt, int srcsize, byte[] dst, int dstsize)
    {
        if (srcsize < 0) return;
        switch (ffver)
        {
            case 1:
            case 5:
                {
                    int words = Math.Max(0, Math.Min(srcsize / 2, (tune.Length - srcAt) / 2));
                    var w = new ushort[words];
                    for (int i = 0; i < words; i++) w[i] = (ushort)(tune[srcAt + 2 * i] | tune[srcAt + 2 * i + 1] << 8);
                    Sixdepak.Decode(w, 0, srcsize, dst, 0, dstsize);
                    break;
                }
            case 2: case 6: A2Lzw.Decompress(tune, srcAt, srcsize, dst, 0, dstsize); break;
            case 3: case 7: A2Lzss.Decompress(tune, srcAt, srcsize, dst, 0, dstsize); break;
            case 4:
            case 8:
                if (dstsize <= srcsize) Array.Copy(tune, srcAt, dst, 0, Math.Min(Math.Min(srcsize, dst.Length), tune.Length - srcAt));
                break;
            case 9: case 10: case 11: APLib.Depack(tune, srcAt, srcsize, dst, 0, dstsize); break;
            case 12: case 13: case 14: (lzh ??= new A2Lzh()).Decompress(tune, srcAt, srcsize, dst, 0, dstsize); break;
        }
    }

    private const int Fail = int.MaxValue;

    private int a2t_read_varheader(int p, long size)
    {
        switch (ffver)
        {
            case 1: case 2: case 3: case 4:
                if (12 > size) return Fail;
                for (int i = 0; i < 6; i++) len[i] = U16(tune, p + 2 * i);
                return 12;
            case 5: case 6: case 7: case 8:
                if (21 > size) return Fail;
                songinfo.common_flag = tune[p];
                for (int i = 0; i < 10; i++) len[i] = U16(tune, p + 1 + 2 * i);
                return 21;
            case 9:
                if (86 > size) return Fail;
                songinfo.common_flag = tune[p];
                songinfo.patt_len = (ushort)U16(tune, p + 1);
                songinfo.nm_tracks = tune[p + 3];
                songinfo.macro_speedup = (ushort)U16(tune, p + 4);
                for (int i = 0; i < 20; i++) len[i] = U32(tune, p + 6 + 4 * i);
                return 86;
            case 10:
                if (107 > size) return Fail;
                songinfo.common_flag = tune[p];
                songinfo.patt_len = (ushort)U16(tune, p + 1);
                songinfo.nm_tracks = tune[p + 3];
                songinfo.macro_speedup = (ushort)U16(tune, p + 4);
                songinfo.flag_4op = tune[p + 6];
                for (int i = 0; i < 20; i++) songinfo.lock_flags[i] = tune[p + 7 + i];
                for (int i = 0; i < 20; i++) len[i] = U32(tune, p + 27 + 4 * i);
                return 107;
            case 11: case 12: case 13: case 14:
                if (111 > size) return Fail;
                songinfo.common_flag = tune[p];
                songinfo.patt_len = (ushort)U16(tune, p + 1);
                songinfo.nm_tracks = tune[p + 3];
                songinfo.macro_speedup = (ushort)U16(tune, p + 4);
                songinfo.flag_4op = tune[p + 6];
                for (int i = 0; i < 20; i++) songinfo.lock_flags[i] = tune[p + 7 + i];
                for (int i = 0; i < 21; i++) len[i] = U32(tune, p + 27 + 4 * i);
                return 111;
        }
        return Fail;
    }

    private void instruments_allocate(int number)
    {
        instruments = new InstrExt[number];
        for (int i = 0; i < number; i++) instruments[i] = new InstrExt();
    }

    private void instrument_import(int ins, byte[] src, int at, bool v18)
    {
        var d = get_instr(ins).data;
        if (v18) { Array.Copy(src, at, d, 0, 13); d[13] = 0; }
        else Array.Copy(src, at, d, 0, 14);
        if (d[11] >= 3) d[11] = 0;
    }

    private void fmreg_table_allocate(int n, byte[] rt, int at)
    {
        for (int i = 0; i < n; i++)
        {
            int a = at + i * FmregSize;
            if (rt[a] != 0)
            {
                var instrument = get_instr(i + 1);
                if (instrument == null) continue;
                instrument.fmreg = new byte[FmregSize];
                Array.Copy(rt, a, instrument.fmreg, 0, FmregSize);
            }
        }
    }

    private void disabled_fmregs_import(int n, byte[] dis, int at)
    {
        for (int i = 0; i < n; i++)
        {
            uint result = 0;
            for (int bit = 0; bit < 28; bit++) result |= (uint)(dis[at + i * 28 + bit] & 1) << bit;
            var instrument = get_instr(i + 1);
            if (instrument == null) continue;
            instrument.dis_fmreg_cols = result;
        }
    }

    private void arpvib_tables_allocate(int n, byte[] mt, int at)
    {
        vibrato_table = new byte[n][];
        arpeggio_table = new byte[n][];
        for (int i = 0; i < n; i++)
        {
            int a = at + i * 521;
            if (mt[a + ArpSize] != 0) { vibrato_table[i] = new byte[VibSize]; Array.Copy(mt, a + ArpSize, vibrato_table[i], 0, VibSize); }
            if (mt[a] != 0) { arpeggio_table[i] = new byte[ArpSize]; Array.Copy(mt, a, arpeggio_table[i], 0, ArpSize); }
        }
    }

    private int a2t_read_instruments(int p, long size)
    {
        if (len[0] > size) return Fail;
        int instnum = ffver < 9 ? 250 : 255;
        int instsize = ffver < 9 ? 13 : 14;
        int dstsize = instnum * instsize + (ffver > 11 ? 3 + 129 + 1024 : 0);
        var dst = new byte[dstsize];
        a2t_depack(p, (int)len[0], dst, dstsize);
        int o = 0;
        if (ffver == 14) o += 3;
        if (ffver >= 12 && ffver <= 14) o += 129 + 1024;
        int count = instnum;
        while (count != 0 && is_data_empty(dst, o + (count - 1) * instsize, instsize)) count--;
        instruments_allocate(count);
        for (int i = 0; i < count; i++) instrument_import(i + 1, dst, o + i * instsize, ffver < 9);
        return (int)len[0];
    }

    private int a2t_read_fmregtable(int p, long size)
    {
        if (ffver < 9) return 0;
        if (len[1] > size) return Fail;
        var data = new byte[255 * FmregSize];
        a2t_depack(p, (int)len[1], data, data.Length);
        int count = instruments.Length;
        fmreg_table_allocate(count, data, 0);
        for (int i = 0; i < count; i++)
        {
            var dst = get_instr(i + 1);
            dst.arpeggio = data[i * FmregSize + 4];
            dst.vibrato = data[i * FmregSize + 5];
        }
        return (int)len[1];
    }

    private int a2t_read_arpvibtable(int p, long size)
    {
        if (ffver < 9) return 0;
        if (len[2] > size) return Fail;
        var data = new byte[255 * 521];
        a2t_depack(p, (int)len[2], data, data.Length);
        arpvib_tables_allocate(255, data, 0);
        return (int)len[2];
    }

    private int a2t_read_disabled_fmregs(int p, long size)
    {
        if (ffver < 11) return 0;
        if (len[3] > size) return Fail;
        var data = new byte[255 * 28];
        a2t_depack(p, (int)len[3], data, data.Length);
        disabled_fmregs_import(instruments.Length, data, 0);
        return (int)len[3];
    }

    private int a2t_read_order(int p, long size)
    {
        int[] blocknum = { 1, 1, 1, 1, 1, 1, 1, 1, 3, 3, 4, 4, 4, 4 };
        int i = blocknum[ffver - 1];
        if (len[i] > size) return Fail;
        a2t_depack(p, (int)len[i], songinfo.pattern_order, 0x80);
        return (int)len[i];
    }

    // 옛 판 (1~4) 효과 번호
    private const int fx_Arpeggio = 0x00, fx_FSlideUp = 0x01, fx_FSlideDown = 0x02, fx_FSlideUpFine = 0x03, fx_FSlideDownFine = 0x04,
        fx_TonePortamento = 0x05, fx_TPortamVolSlide = 0x06, fx_Vibrato = 0x07, fx_VibratoVolSlide = 0x08, fx_SetOpIntensity = 0x09,
        fx_SetInsVolume = 0x0a, fx_PatternBreak = 0x0b, fx_PatternJump = 0x0c, fx_SetTempo = 0x0d, fx_SetTimer = 0x0e, fx_Extended = 0x0f,
        fx_ex_DefAMdepth = 0x00, fx_ex_DefVibDepth = 0x01, fx_ex_DefWaveform = 0x02, fx_ex_ManSlideUp = 0x03, fx_ex_ManSlideDown = 0x04,
        fx_ex_VSlideUp = 0x05, fx_ex_VSlideDown = 0x06, fx_ex_VSlideUpFine = 0x07, fx_ex_VSlideDownFine = 0x08, fx_ex_RetrigNote = 0x09,
        fx_ex_SetAttckRate = 0x0a, fx_ex_SetDecayRate = 0x0b, fx_ex_SetSustnLevel = 0x0c, fx_ex_SetReleaseRate = 0x0d,
        fx_ex_SetFeedback = 0x0e, fx_ex_ExtendedCmd = 0x0f;

    /// <summary>판 1~4 사건 (4바이트) 효과를 새 번호로 — 원본처럼 그 자리에서 고친다.</summary>
    private void convert_v1234_event(byte[] b, int a, int chan)
    {
        int def = b[a + 2], eff = b[a + 3];
        switch (def)
        {
            case fx_Arpeggio: def = ef_Arpeggio; break;
            case fx_FSlideUp: def = ef_FSlideUp; break;
            case fx_FSlideDown: def = ef_FSlideDown; break;
            case fx_FSlideUpFine: def = ef_FSlideUpFine; break;
            case fx_FSlideDownFine: def = ef_FSlideDownFine; break;
            case fx_TonePortamento: def = ef_TonePortamento; break;
            case fx_TPortamVolSlide: def = ef_TPortamVolSlide; break;
            case fx_Vibrato: def = ef_Vibrato; break;
            case fx_VibratoVolSlide: def = ef_VibratoVolSlide; break;
            case fx_SetInsVolume: def = ef_SetInsVolume; break;
            case fx_PatternJump: def = ef_PositionJump; break;
            case fx_PatternBreak: def = ef_PatternBreak; break;
            case fx_SetTempo: def = ef_SetSpeed; break;
            case fx_SetTimer: def = ef_SetTempo; break;
            case fx_SetOpIntensity:
                if ((eff & 0xf0) != 0) { def = ef_SetCarrierVol; eff = (eff >> 4) * 4 + 3; }
                else if ((eff & 0x0f) != 0) { def = ef_SetModulatorVol; eff = (eff & 0x0f) * 4 + 3; }
                else def = 0;
                break;
            case fx_Extended:
                switch (eff >> 4)
                {
                    case fx_ex_DefAMdepth: def = ef_Extended; eff = ef_ex_SetTremDepth << 4 | (eff & 0x0f); break;
                    case fx_ex_DefVibDepth: def = ef_Extended; eff = ef_ex_SetVibDepth << 4 | (eff & 0x0f); break;
                    case fx_ex_DefWaveform:
                        def = ef_SetWaveform;
                        eff = (eff & 0x0f) < 4 ? ((eff & 0x0f) << 4) | 0x0f : ((eff & 0x0f) - 4) | 0xf0;
                        break;
                    case fx_ex_VSlideUp: def = ef_VolSlide; eff = (eff & 0x0f) << 4; break;
                    case fx_ex_VSlideDown: def = ef_VolSlide; eff = eff & 0x0f; break;
                    case fx_ex_VSlideUpFine: def = ef_VolSlideFine; eff = (eff & 0x0f) << 4; break;
                    case fx_ex_VSlideDownFine: def = ef_VolSlideFine; eff = eff & 0x0f; break;
                    case fx_ex_ManSlideUp: def = ef_Extended2; eff = (ef_ex2_FineTuneUp << 4) | (eff & 0x0f); break;
                    case fx_ex_ManSlideDown: def = ef_Extended2; eff = (ef_ex2_FineTuneDown << 4) | (eff & 0x0f); break;
                    case fx_ex_RetrigNote: def = ef_RetrigNote; eff = (eff & 0x0f) + 1; break;
                    case fx_ex_SetAttckRate: def = ef_Extended; eff = (eff & 0x0f) | ((!adsr_carrier[chan] ? ef_ex_SetAttckRateM : ef_ex_SetAttckRateC) << 4); break;
                    case fx_ex_SetDecayRate: def = ef_Extended; eff = (eff & 0x0f) | ((!adsr_carrier[chan] ? ef_ex_SetDecayRateM : ef_ex_SetDecayRateC) << 4); break;
                    case fx_ex_SetSustnLevel: def = ef_Extended; eff = (eff & 0x0f) | ((!adsr_carrier[chan] ? ef_ex_SetSustnLevelM : ef_ex_SetSustnLevelC) << 4); break;
                    case fx_ex_SetReleaseRate: def = ef_Extended; eff = (eff & 0x0f) | ((!adsr_carrier[chan] ? ef_ex_SetRelRateM : ef_ex_SetRelRateC) << 4); break;
                    case fx_ex_SetFeedback: def = ef_Extended; eff = (ef_ex_SetFeedback << 4) | (eff & 0x0f); break;
                    case fx_ex_ExtendedCmd:
                        def = ef_Extended;
                        eff = ef_ex_ExtendedCmd2 << 4;
                        // 원본은 eff를 먼저 덮어써서 아래 낮은 4비트는 늘 0 (RSS) — 그대로
                        if ((eff & 0x0f) < 10)
                        {
                            switch (eff & 0x0f)
                            {
                                case 0: eff |= ef_ex_cmd2_RSS; break;
                                case 1: eff |= ef_ex_cmd2_LockVol; break;
                                case 2: eff |= ef_ex_cmd2_UnlockVol; break;
                                case 3: eff |= ef_ex_cmd2_LockVP; break;
                                case 4: eff |= ef_ex_cmd2_UnlockVP; break;
                                case 5: def = 0; eff = 0; adsr_carrier[chan] = true; break;
                                case 6: def = 0; eff = 0; adsr_carrier[chan] = false; break;
                                case 7: eff |= ef_ex_cmd2_VSlide_car; break;
                                case 8: eff |= ef_ex_cmd2_VSlide_mod; break;
                                case 9: eff |= ef_ex_cmd2_VSlide_def; break;
                            }
                        }
                        else { def = 0; eff = 0; }
                        break;
                }
                break;
            default: def = 0; eff = 0; break;
        }
        b[a + 2] = (byte)def;
        b[a + 3] = (byte)eff;
    }

    /// <summary>패턴 자료에 사건 쓰기 (패턴 밖이면 원본처럼 공용 빈 사건에 써 버린다).</summary>
    private void WriteEvent(int pattern, int c, int r, byte note, byte ins, byte d0, byte v0, byte d1, byte v1, bool six)
    {
        int at = get_event_p(pattern, c, r);
        byte[] t = events;
        if (at < 0 || at + 6 > events.Length) { t = nullEventData; at = 0; }
        t[at] = note; t[at + 1] = ins; t[at + 2] = d0; t[at + 3] = v0;
        if (six) { t[at + 4] = d1; t[at + 5] = v1; }
    }

    private int a2_read_patterns(int p, int s, long size)
    {
        int retval = 0;
        switch (ffver)
        {
            case 1: case 2: case 3: case 4:
                {
                    var old = new byte[16 * 2304];
                    Array.Clear(adsr_carrier, 0, adsr_carrier.Length);
                    for (int i = 0; i < 4; i++)
                    {
                        if (len[i + s] == 0) continue;
                        if (len[i + s] > size) return Fail;
                        a2t_depack(p, (int)len[i + s], old, old.Length);
                        for (int pp = 0; pp < 16; pp++)
                        {
                            if (i * 8 + pp >= evPatterns) break;
                            for (int r = 0; r < 64; r++)
                                for (int c = 0; c < 9; c++)
                                {
                                    int a = pp * 2304 + (r * 9 + c) * 4;
                                    convert_v1234_event(old, a, c);
                                    WriteEvent(i * 16 + pp, c, r, old[a], old[a + 1], old[a + 2], old[a + 3], 0, 0, false);
                                }
                        }
                        p += (int)len[i + s];
                        size -= len[i + s];
                        retval += (int)len[i + s];
                    }
                    break;
                }
            case 5: case 6: case 7: case 8:
                {
                    var old = new byte[8 * 4608];
                    for (int i = 0; i < 8; i++)
                    {
                        if (len[i + s] == 0) continue;
                        if (len[i + s] > size) return Fail;
                        a2t_depack(p, (int)len[i + s], old, old.Length);
                        for (int pp = 0; pp < 8; pp++)
                        {
                            if (i * 8 + pp >= evPatterns) break;
                            for (int c = 0; c < 18; c++)
                                for (int r = 0; r < 64; r++)
                                {
                                    int a = pp * 4608 + (c * 64 + r) * 4;
                                    WriteEvent(i * 8 + pp, c, r, old[a], old[a + 1], old[a + 2], old[a + 3], 0, 0, false);
                                }
                        }
                        p += (int)len[i + s];
                        size -= len[i + s];
                        retval += (int)len[i + s];
                    }
                    break;
                }
            case 9: case 10: case 11: case 12: case 13: case 14:
                {
                    const int PatSize = 20 * 256 * 6;
                    var old = new byte[8 * PatSize];
                    for (int i = 0; i < 16; i++)
                    {
                        if (len[i + s] == 0) continue;
                        if (len[i + s] > size) return Fail;
                        Array.Clear(old, 0, old.Length);
                        a2t_depack(p, (int)len[i + s], old, old.Length);
                        p += (int)len[i + s];
                        size -= len[i + s];
                        retval += (int)len[i + s];
                        for (int pp = 0; pp < 8; pp++)
                        {
                            if (i * 8 + pp >= evPatterns) break;
                            for (int c = 0; c < evChannels && c < 20; c++)
                                for (int r = 0; r < evRows && r < 256; r++)
                                {
                                    int a = pp * PatSize + (c * 256 + r) * 6;
                                    WriteEvent(i * 8 + pp, c, r, old[a], old[a + 1], old[a + 2], old[a + 3], old[a + 4], old[a + 5], true);
                                }
                        }
                    }
                    break;
                }
        }
        return retval;
    }

    private bool a2t_import(long size)
    {
        if (23 > size) return false;
        init_songdata();
        Array.Clear(len, 0, len.Length);
        ffver = tune[19];   // id 15 · crc 4
        type = 1;
        if (ffver == 0 || ffver > 14) return false;
        int npatt = tune[20];
        songinfo.tempo = tune[21];
        songinfo.speed = tune[22];
        songinfo.patt_len = 64;
        songinfo.nm_tracks = 18;
        songinfo.macro_speedup = 1;
        int p = 23, result;
        result = a2t_read_varheader(p, size - p); if (result == Fail) return false; p += result;
        SetCommonFlags();
        result = a2t_read_instruments(p, size - p); if (result == Fail) return false; p += result;
        result = a2t_read_fmregtable(p, size - p); if (result == Fail) return false; p += result;
        result = a2t_read_arpvibtable(p, size - p); if (result == Fail) return false; p += result;
        result = a2t_read_disabled_fmregs(p, size - p); if (result == Fail) return false; p += result;
        result = a2t_read_order(p, size - p); if (result == Fail) return false; p += result;
        patterns_allocate(npatt, songinfo.nm_tracks, songinfo.patt_len);
        int[] blockstart = { 2, 2, 2, 2, 2, 2, 2, 2, 4, 4, 5, 5, 5, 5 };
        result = a2_read_patterns(p, blockstart[ffver - 1], size - p);
        return result != Fail;
    }

    private void SetCommonFlags()
    {
        int f = songinfo.common_flag;
        speed_update = (f & 1) != 0;
        lockvol = ((f >> 1) & 1) != 0;
        lockVP = ((f >> 2) & 1) != 0;
        tremolo_depth = (byte)((f >> 3) & 1);
        vibrato_depth = (byte)((f >> 4) & 1);
        panlock = ((f >> 5) & 1) != 0;
        percussion_mode = ((f >> 6) & 1) != 0;
        volume_scaling = ((f >> 7) & 1) != 0;
    }

    private int a2m_read_varheader(int p, int npatt, long size)
    {
        int lensize, maxblock = (ffver < 5 ? npatt / 16 : npatt / 8) + 1;
        if (ffver < 5) lensize = 5;
        else if (ffver < 9) lensize = 9;
        else lensize = 17;
        if (ffver >= 1 && ffver <= 8)
        {
            if (lensize * 2 > size) return Fail;
            for (int i = 0; i < lensize && i <= maxblock; i++) len[i] = U16(tune, p + 2 * i);
            return lensize * 2;
        }
        if (ffver >= 9 && ffver <= 14)
        {
            if (lensize * 4 > size) return Fail;
            for (int i = 0; i < lensize; i++) len[i] = U32(tune, p + 4 * i);
            return lensize * 4;
        }
        return Fail;
    }

    private int a2m_read_songdata(int p, long size)
    {
        if (len[0] > size) return Fail;
        if (ffver < 9)
        {
            var data = new byte[11717];
            a2t_depack(p, (int)len[0], data, data.Length);
            songinfo.songname = CStr(data, 1, 42);
            songinfo.composer = CStr(data, 44, 42);
            const int instAt = 86 + 250 * 33;
            int count = 250;
            while (count != 0 && is_data_empty(data, instAt + (count - 1) * 13, 13)) count--;
            instruments_allocate(count);
            for (int i = 0; i < count; i++) instrument_import(i + 1, data, instAt + i * 13, true);
            Array.Copy(data, instAt + 250 * 13, songinfo.pattern_order, 0, 128);
            songinfo.tempo = data[11714];
            songinfo.speed = data[11715];
            if (ffver > 4) songinfo.common_flag = data[11716];
        }
        else
        {
            var data = new byte[1138338];
            a2t_depack(p, (int)len[0], data, data.Length);
            songinfo.songname = CStr(data, 1, 42);
            songinfo.composer = CStr(data, 44, 42);
            const int instAt = 86 + 255 * 43, fmregAt = instAt + 255 * 14, arpvibAt = fmregAt + 255 * FmregSize, orderAt = arpvibAt + 255 * 521;
            int count = 255;
            while (count != 0 && is_data_empty(data, instAt + (count - 1) * 14, 14)) count--;
            instruments_allocate(count);
            for (int i = 0; i < count; i++)
            {
                instrument_import(i + 1, data, instAt + i * 14, false);
                var dst = get_instr(i + 1);
                dst.arpeggio = data[fmregAt + i * FmregSize + 4];
                dst.vibrato = data[fmregAt + i * FmregSize + 5];
            }
            fmreg_table_allocate(count, data, fmregAt);
            arpvib_tables_allocate(255, data, arpvibAt);
            Array.Copy(data, orderAt, songinfo.pattern_order, 0, 128);
            int o = orderAt + 128;
            songinfo.tempo = data[o];
            songinfo.speed = data[o + 1];
            songinfo.common_flag = data[o + 2];
            songinfo.patt_len = (ushort)U16(data, o + 3);
            songinfo.nm_tracks = data[o + 5];
            songinfo.macro_speedup = (ushort)U16(data, o + 6);
            songinfo.flag_4op = data[o + 8];
            Array.Copy(data, o + 9, songinfo.lock_flags, 0, 20);
            int disAt = o + 9 + 20 + 128 * 43;
            disabled_fmregs_import(count, data, disAt);
        }
        SetCommonFlags();
        return (int)len[0];
    }

    private bool a2m_import(long size)
    {
        if (16 > size) return false;
        songinfo = new SongInfo();
        Array.Clear(len, 0, len.Length);
        ffver = tune[14];
        type = 0;
        if (ffver == 0 || ffver > 14) return false;
        int npatt = tune[15];
        songinfo.patt_len = 64;
        songinfo.nm_tracks = 18;
        songinfo.macro_speedup = 1;
        int p = 16, result;
        result = a2m_read_varheader(p, npatt, size - p); if (result == Fail) return false; p += result;
        result = a2m_read_songdata(p, size - p); if (result == Fail) return false; p += result;
        patterns_allocate(npatt, songinfo.nm_tracks, songinfo.patt_len);
        result = a2_read_patterns(p, 1, size - p);
        return result != Fail;
    }
}
