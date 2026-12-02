using System;

namespace AdlibComposer.Formats;

// AdPlug a2m-v2.cpp 옮김 (LGPL 2.1) — 효과 처리 · 줄 재생 · 곡 위치.
public sealed partial class A2mV2Player
{
    /// <summary>비트필드 쓰기 (FreePascal 구조체의 비트 자리).</summary>
    private static void SetBits(byte[] d, int i, int shift, int width, int v)
    {
        int mask = ((1 << width) - 1) << shift;
        d[i] = (byte)((d[i] & ~mask) | ((v << shift) & mask));
    }
    private static int GetBits(byte[] d, int i, int shift, int width) { return (d[i] >> shift) & ((1 << width) - 1); }

    private void ClearVibr(int slot, int chan) { ch.vibPos[slot, chan] = ch.vibDir[slot, chan] = ch.vibSpeed[slot, chan] = ch.vibDepth[slot, chan] = 0; ch.vibFine[slot, chan] = false; }
    private void ClearTrem(int slot, int chan) { ch.tremPos[slot, chan] = ch.tremDir[slot, chan] = ch.tremSpeed[slot, chan] = ch.tremDepth[slot, chan] = 0; ch.tremFine[slot, chan] = false; }

    private static bool IsExt(Ev e, int slot, int value) { return e.def[slot] == ef_Extended && e.val[slot] == value; }

    private void process_effects(Ev ev, int slot, int chan)
    {
        var instr = instr_or_zero(get_instr_data_by_ch(chan));
        int def = ev.def[slot], val = ev.val[slot];
        int other = slot ^ 1;
        ch.effDef[slot, chan] = (byte)def;
        ch.effVal[slot, chan] = (byte)val;

        if (def != ef_Vibrato && def != ef_ExtraFineVibrato && def != ef_VibratoVolSlide && def != ef_VibratoVSlideFine) ClearVibr(slot, chan);
        if (def != ef_RetrigNote && def != ef_MultiRetrigNote) ch.retrig_table[slot, chan] = 0;
        if (def != ef_Tremolo && def != ef_ExtraFineTremolo) ClearTrem(slot, chan);

        if (!((def == ef_Arpeggio && val != 0) || def == ef_ExtraFineArpeggio) && ch.arpNote[slot, chan] != 0 && ch.arpState[slot, chan] != 1)
        {
            ch.arpState[slot, chan] = 1;
            change_frequency(chan, (ushort)(nFreq(ch.arpNote[slot, chan] - 1) + get_instr_fine_tune(ch.event_table[chan].instr_def)));
        }

        if (def == ef_GlobalFSlideUp || def == ef_GlobalFSlideDown)
        {
            if (IsExt(ev, other, ef_ex_ExtendedCmd * 16 + ef_ex_cmd_ForceBpmSld))
            {
                if (def == ef_GlobalFSlideUp) update_playback_speed(val);
                else update_playback_speed(-val);
            }
            else
            {
                int eff;
                if (def == ef_GlobalFSlideUp)
                {
                    eff = ef_FSlideUp;
                    if (IsExt(ev, other, ef_ex_ExtendedCmd2 * 16 + ef_ex_cmd2_FTrm_XFGFS)) eff = ef_GlobalFreqSlideUpXF;
                    if (IsExt(ev, other, ef_ex_ExtendedCmd2 * 16 + ef_ex_cmd2_FVib_FGFS)) eff = ef_FSlideUpFine;
                }
                else
                {
                    eff = ef_FSlideDown;
                    if (IsExt(ev, other, ef_ex_ExtendedCmd2 * 16 + ef_ex_cmd2_FTrm_XFGFS)) eff = ef_GlobalFreqSlideDnXF;
                    if (IsExt(ev, other, ef_ex_ExtendedCmd2 * 16 + ef_ex_cmd2_FVib_FGFS)) eff = ef_FSlideDownFine;
                }
                ch.effDef[slot, chan] = (byte)eff;
                ch.effVal[slot, chan] = (byte)val;
                for (int c = chan; c < songinfo.nm_tracks; c++)
                {
                    ch.fslide_table[slot, c] = (byte)val;
                    ch.glfsldDef[slot, c] = ch.effDef[slot, chan];
                    ch.glfsldVal[slot, c] = ch.effVal[slot, chan];
                }
            }
        }

        if (ch.tremorPos[slot, chan] != 0 && def != ef_Tremor)
        {
            ch.tremorPos[slot, chan] = 0;
            set_ins_volume(ch.tremorVolM[slot, chan], ch.tremorVolC[slot, chan], chan);
        }

        switch (def)
        {
            case ef_Arpeggio:
            case ef_ExtraFineArpeggio:
            case ef_ArpggVSlide:
            case ef_ArpggVSlideFine:
                if (def == ef_Arpeggio && val == 0) break;
                switch (def)
                {
                    case ef_Arpeggio: ch.effDef[slot, chan] = ef_Arpeggio; ch.effVal[slot, chan] = (byte)val; break;
                    case ef_ExtraFineArpeggio: ch.effDef[slot, chan] = ef_ExtraFineArpeggio; ch.effVal[slot, chan] = (byte)val; break;
                    default: update_effect_table(slot, chan, EFGR_ARPVOLSLIDE, def, val); break;
                }
                if (note_in_range(ev.note))
                {
                    ch.arpState[slot, chan] = 0;
                    ch.arpNote[slot, chan] = (byte)(ev.note & 0x7f);
                    if (def == ef_Arpeggio || def == ef_ExtraFineArpeggio) { ch.arpAdd1[slot, chan] = (byte)(val >> 4); ch.arpAdd2[slot, chan] = (byte)(val & 0x0f); }
                }
                else if (ev.note == 0 && note_in_range(ch.event_table[chan].note))
                {
                    ch.arpNote[slot, chan] = (byte)(ch.event_table[chan].note & 0x7f);
                    if (def == ef_Arpeggio || def == ef_ExtraFineArpeggio) { ch.arpAdd1[slot, chan] = (byte)(val / 16); ch.arpAdd2[slot, chan] = (byte)(val % 16); }
                }
                else { ch.effDef[slot, chan] = 0; ch.effVal[slot, chan] = 0; }
                break;

            case ef_FSlideUp:
            case ef_FSlideDown:
            case ef_FSlideUpFine:
            case ef_FSlideDownFine:
                ch.effDef[slot, chan] = (byte)def;
                ch.effVal[slot, chan] = (byte)val;
                ch.fslide_table[slot, chan] = (byte)val;
                break;

            case ef_FSlideUpVSlide: case ef_FSlUpVSlF: case ef_FSlideDownVSlide: case ef_FSlDownVSlF:
            case ef_FSlUpFineVSlide: case ef_FSlUpFineVSlF: case ef_FSlDownFineVSlide: case ef_FSlDownFineVSlF:
                update_effect_table(slot, chan, EFGR_FSLIDEVOLSLIDE, def, val);
                break;

            case ef_TonePortamento:
                update_effect_table(slot, chan, EFGR_TONEPORTAMENTO, def, val);
                if (note_in_range(ev.note))
                {
                    ch.portaSpeed[slot, chan] = (byte)val;
                    ch.portaFreq[slot, chan] = (ushort)(nFreq(ev.note - 1) + get_instr_fine_tune(ch.event_table[chan].instr_def));
                }
                else ch.portaSpeed[slot, chan] = ch.effVal[slot, chan];
                break;

            case ef_TPortamVolSlide:
            case ef_TPortamVSlideFine:
                update_effect_table(slot, chan, EFGR_PORTAVOLSLIDE, def, val);
                break;

            case ef_Vibrato:
            case ef_ExtraFineVibrato:
                update_effect_table(slot, chan, EFGR_VIBRATO, def, val);
                if (IsExt(ev, other, ef_ex_ExtendedCmd2 * 16 + ef_ex_cmd2_FVib_FGFS)) ch.vibFine[slot, chan] = true;
                ch.vibSpeed[slot, chan] = (byte)(val / 16);
                ch.vibDepth[slot, chan] = (byte)(val % 16);
                break;

            case ef_Tremolo:
            case ef_ExtraFineTremolo:
                update_effect_table(slot, chan, EFGR_TREMOLO, def, val);
                if (IsExt(ev, other, ef_ex_ExtendedCmd2 * 16 + ef_ex_cmd2_FTrm_XFGFS)) ch.tremFine[slot, chan] = true;
                ch.tremSpeed[slot, chan] = (byte)(val / 16);
                ch.tremDepth[slot, chan] = (byte)(val % 16);
                break;

            case ef_VibratoVolSlide:
            case ef_VibratoVSlideFine:
                update_effect_table(slot, chan, EFGR_VIBRATOVOLSLIDE, def, val);
                if (IsExt(ev, other, ef_ex_ExtendedCmd2 * 16 + ef_ex_cmd2_FVib_FGFS)) ch.vibFine[slot, chan] = true;
                break;

            case ef_SetCarrierVol: set_ins_volume(BYTE_NULL, 63 - val, chan); break;
            case ef_SetModulatorVol: set_ins_volume(63 - val, BYTE_NULL, chan); break;

            case ef_SetInsVolume:
                if (_4op_vol_valid_chan(chan)) set_ins_volume_4op(63 - val, chan);
                else if (percussion_mode && chan >= 16 && chan <= 19) set_ins_volume(63 - val, BYTE_NULL, chan);
                else if (Fm.Connect(instr) == 0) set_ins_volume(BYTE_NULL, 63 - val, chan);
                else set_ins_volume(63 - val, 63 - val, chan);
                break;

            case ef_ForceInsVolume:
                if (percussion_mode && chan >= 16 && chan <= 19) set_ins_volume(63 - val, BYTE_NULL, chan);
                else if (Fm.Connect(instr) == 0) set_ins_volume(scale_volume(Fm.VolM(instr), 63 - val), 63 - val, chan);
                else set_ins_volume(63 - val, 63 - val, chan);
                break;

            case ef_PositionJump:
                if (no_loop(chan, current_line)) { pattern_break = true; next_line = (byte)(pattern_break_flag + chan); }
                break;

            case ef_PatternBreak:
                if (no_loop(chan, current_line)) { pattern_break = true; next_line = (byte)MaxU(val, songinfo.patt_len - 1); }
                break;

            case ef_SetSpeed: speed = (byte)val; break;
            case ef_SetTempo: update_timer(val); break;

            case ef_SetWaveform:
                if (val / 16 <= 7) { SetBits(ch.fmpar_table[chan], 9, 0, 3, val / 16); update_carrier_adsrw(chan); }
                if (val % 16 <= 7) { SetBits(ch.fmpar_table[chan], 8, 0, 3, val % 16); update_modulator_adsrw(chan); }
                break;

            case ef_VolSlide:
            case ef_VolSlideFine:
                ch.effDef[slot, chan] = (byte)def;
                ch.effVal[slot, chan] = (byte)val;
                break;

            case ef_RetrigNote:
            case ef_MultiRetrigNote:
                if (val != 0)
                {
                    if (get_effect_group(ch.lastDef[slot, chan]) != EFGR_RETRIGNOTE) ch.retrig_table[slot, chan] = 1;
                    ch.effDef[slot, chan] = (byte)def;
                    ch.effVal[slot, chan] = (byte)val;
                }
                break;

            case ef_SetGlobalVolume:
                global_volume = (byte)val;
                set_global_volume();
                break;

            case ef_Tremor:
                if (val != 0)
                {
                    if (ch.lastDef[slot, chan] != ef_Tremor)
                    {
                        ch.tremorPos[slot, chan] = 0;
                        ch.tremorVolM[slot, chan] = (byte)Fm.VolM(ch.fmpar_table[chan]);
                        ch.tremorVolC[slot, chan] = (byte)Fm.VolC(ch.fmpar_table[chan]);
                    }
                    ch.effDef[slot, chan] = (byte)def;
                    ch.effVal[slot, chan] = (byte)val;
                }
                break;

            case ef_Extended: ProcessExtended(ev, slot, chan, val); break;

            case ef_Extended2:
                switch (val / 16)
                {
                    case ef_ex2_PatDelayFrame: pattern_delay = true; tickD = val % 16; break;
                    case ef_ex2_PatDelayRow: pattern_delay = true; tickD = speed * (val % 16); break;
                    case ef_ex2_NoteDelay:
                        ch.effDef[slot, chan] = ef_Extended2; ch.effVal[slot, chan] = (byte)val;
                        ch.notedel_table[chan] = (byte)(val % 16);
                        break;
                    case ef_ex2_NoteCut:
                        ch.effDef[slot, chan] = ef_Extended2; ch.effVal[slot, chan] = (byte)val;
                        ch.notecut_table[chan] = (byte)(val % 16);
                        break;
                    case ef_ex2_FineTuneUp: ch.ftune_table[chan] = (sbyte)(ch.ftune_table[chan] + val % 16); break;
                    case ef_ex2_FineTuneDown: ch.ftune_table[chan] = (sbyte)(ch.ftune_table[chan] - val % 16); break;
                    case ef_ex2_GlVolSlideUp: case ef_ex2_GlVolSlideDn: case ef_ex2_GlVolSlideUpF: case ef_ex2_GlVolSlideDnF:
                    case ef_ex2_GlVolSldUpXF: case ef_ex2_GlVolSldDnXF: case ef_ex2_VolSlideUpXF: case ef_ex2_VolSlideDnXF:
                    case ef_ex2_FreqSlideUpXF: case ef_ex2_FreqSlideDnXF:
                        ch.effDef[slot, chan] = ef_Extended2; ch.effVal[slot, chan] = (byte)val;
                        break;
                }
                break;

            case ef_Extended3:
                {
                    var f = ch.fmpar_table[chan];
                    int v = val % 16;
                    bool upd = true;
                    switch (val / 16)
                    {
                        case ef_ex3_SetConnection: SetBits(f, 10, 0, 1, v); break;
                        case ef_ex3_SetMultipM: SetBits(f, 0, 0, 4, v); break;
                        case ef_ex3_SetKslM: SetBits(f, 2, 6, 2, v); break;
                        case ef_ex3_SetTremoloM: SetBits(f, 0, 7, 1, v); break;
                        case ef_ex3_SetVibratoM: SetBits(f, 0, 6, 1, v); break;
                        case ef_ex3_SetKsrM: SetBits(f, 0, 4, 1, v); break;
                        case ef_ex3_SetSustainM: SetBits(f, 0, 5, 1, v); break;
                        case ef_ex3_SetMultipC: SetBits(f, 1, 0, 4, v); break;
                        case ef_ex3_SetKslC: SetBits(f, 3, 6, 2, v); break;
                        case ef_ex3_SetTremoloC: SetBits(f, 1, 7, 1, v); break;
                        case ef_ex3_SetVibratoC: SetBits(f, 1, 6, 1, v); break;
                        case ef_ex3_SetKsrC: SetBits(f, 1, 4, 1, v); break;
                        case ef_ex3_SetSustainC: SetBits(f, 1, 5, 1, v); break;
                        default: upd = false; break;
                    }
                    if (upd) update_fmpar(chan);
                }
                break;
        }
    }

    private void ProcessExtended(Ev ev, int slot, int chan, int val)
    {
        var f = ch.fmpar_table[chan];
        int other = slot ^ 1;
        switch (val / 16)
        {
            case ef_ex_SetTremDepth:
                switch (val % 16)
                {
                    case 0: opl3out(0xbd, misc_register & 0x7f); current_tremolo_depth = 0; break;
                    case 1: opl3out(0xbd, misc_register | 0x80); current_tremolo_depth = 1; break;
                }
                break;
            case ef_ex_SetVibDepth:
                switch (val % 16)
                {
                    case 0: opl3out(0xbd, misc_register & 0xbf); current_vibrato_depth = 0; break;
                    case 1: opl3out(0xbd, misc_register | 0x40); current_vibrato_depth = 1; break;
                }
                break;
            case ef_ex_SetAttckRateM: SetBits(f, 4, 4, 4, val % 16); update_modulator_adsrw(chan); break;
            case ef_ex_SetDecayRateM: SetBits(f, 4, 0, 4, val % 16); update_modulator_adsrw(chan); break;
            case ef_ex_SetSustnLevelM: SetBits(f, 6, 4, 4, val % 16); update_modulator_adsrw(chan); break;
            case ef_ex_SetRelRateM: SetBits(f, 6, 0, 4, val % 16); update_modulator_adsrw(chan); break;
            case ef_ex_SetAttckRateC: SetBits(f, 5, 4, 4, val % 16); update_carrier_adsrw(chan); break;
            case ef_ex_SetDecayRateC: SetBits(f, 5, 0, 4, val % 16); update_carrier_adsrw(chan); break;
            case ef_ex_SetSustnLevelC: SetBits(f, 7, 4, 4, val % 16); update_carrier_adsrw(chan); break;
            case ef_ex_SetRelRateC: SetBits(f, 7, 0, 4, val % 16); update_carrier_adsrw(chan); break;
            case ef_ex_SetFeedback: SetBits(f, 10, 1, 3, val % 16); update_fmpar(chan); break;
            case ef_ex_SetPanningPos: ch.panning_table[chan] = (byte)(val % 16); update_fmpar(chan); break;
            case ef_ex_PatternLoop:
            case ef_ex_PatternLoopRec:
                if (val % 16 == 0) ch.loopbck_table[chan] = current_line;
                else if (ch.loopbck_table[chan] != BYTE_NULL)
                {
                    if (ch.loop_table[chan, current_line] == BYTE_NULL) ch.loop_table[chan, current_line] = (byte)(val % 16);
                    if (ch.loop_table[chan, current_line] != 0) { pattern_break = true; next_line = (byte)(pattern_loop_flag + chan); }
                    else if (val / 16 == ef_ex_PatternLoopRec) ch.loop_table[chan, current_line] = BYTE_NULL;
                }
                break;
            case ef_ex_ExtendedCmd:
                switch (val & 0x0f)
                {
                    case ef_ex_cmd_MKOffLoopDi: ch.keyoff_loop[chan] = false; break;
                    case ef_ex_cmd_MKOffLoopEn: ch.keyoff_loop[chan] = true; break;
                    case ef_ex_cmd_TPortaFKdis: ch.portaFK_table[chan] = false; break;
                    case ef_ex_cmd_TPortaFKenb: ch.portaFK_table[chan] = true; break;
                    case ef_ex_cmd_RestartEnv: key_on(chan); change_freq(chan, ch.freq_table[chan]); break;
                    case ef_ex_cmd_4opVlockOff:
                        if (is_4op_chan(chan)) { ch.vol4op_lock[chan] = false; ch.vol4op_lock[chan + (is_4op_chan_hi(chan) ? 1 : -1)] = false; }
                        break;
                    case ef_ex_cmd_4opVlockOn:
                        if (is_4op_chan(chan)) { ch.vol4op_lock[chan] = true; ch.vol4op_lock[chan + (is_4op_chan_hi(chan) ? 1 : -1)] = true; }
                        break;
                }
                break;
            case ef_ex_ExtendedCmd2:
                switch (val % 16)
                {
                    case ef_ex_cmd2_RSS: release_sustaining_sound(chan); break;
                    case ef_ex_cmd2_ResetVol: reset_ins_volume(chan); break;
                    case ef_ex_cmd2_LockVol: ch.volume_lock[chan] = true; break;
                    case ef_ex_cmd2_UnlockVol: ch.volume_lock[chan] = false; break;
                    case ef_ex_cmd2_LockVP: ch.peak_lock[chan] = true; break;
                    case ef_ex_cmd2_UnlockVP: ch.peak_lock[chan] = false; break;
                    case ef_ex_cmd2_VSlide_def: ch.volslide_type[chan] = 0; break;
                    case ef_ex_cmd2_LockPan: ch.pan_lock[chan] = true; break;
                    case ef_ex_cmd2_UnlockPan: ch.pan_lock[chan] = false; break;
                    case ef_ex_cmd2_VibrOff: change_frequency(chan, ch.freq_table[chan]); break;
                    case ef_ex_cmd2_TremOff:
                        if (is_4op_chan(chan)) set_ins_volume_4op(BYTE_NULL, chan);
                        else set_ins_volume(Fm.VolM(f), Fm.VolC(f), chan);
                        break;
                    case ef_ex_cmd2_VSlide_car:
                        ch.volslide_type[chan] = (byte)(IsExt(ev, other, ef_ex_ExtendedCmd2 * 16 + ef_ex_cmd2_VSlide_mod) ? 3 : 1);
                        break;
                    case ef_ex_cmd2_VSlide_mod:
                        ch.volslide_type[chan] = (byte)(IsExt(ev, other, ef_ex_ExtendedCmd2 * 16 + ef_ex_cmd2_VSlide_car) ? 3 : 2);
                        break;
                }
                break;
        }
    }

    private static bool no_swap_and_restart(Ev e)
    {
        int nr = ef_ex_ExtendedCmd2 * 16 + ef_ex_cmd2_NoRestart;
        return !((e.def[1] == ef_SwapArpeggio || e.def[1] == ef_SwapVibrato) && e.def[0] == ef_Extended && e.val[0] == nr)
            && !((e.def[0] == ef_SwapArpeggio || e.def[0] == ef_SwapVibrato) && e.def[1] == ef_Extended && e.val[1] == nr);
    }

    private static bool IsPorta(int d) { return d == ef_TonePortamento || d == ef_TPortamVolSlide || d == ef_TPortamVSlideFine; }
    private static bool is_eff_porta(Ev e) { return IsPorta(e.def[0]) || IsPorta(e.def[1]); }
    private static bool is_eff_notedelay(Ev e)
    {
        return (e.def[0] == ef_Extended2 && e.val[0] / 16 == ef_ex2_NoteDelay) || (e.def[1] == ef_Extended2 && e.val[1] / 16 == ef_ex2_NoteDelay);
    }

    private void new_process_note(Ev ev, int chan)
    {
        bool tporta_flag = is_eff_porta(ev);
        bool notedelay_flag = is_eff_notedelay(ev);
        if (ev.note == 0) return;
        if (notedelay_flag) { ch.event_table[chan].note = ev.note; return; }
        if ((ev.note & keyoff_flag) != 0) { key_off(chan); return; }
        if (!tporta_flag) { output_note(ev.note, ch.voice_table[chan], chan, true, no_swap_and_restart(ev)); return; }
        if ((ch.event_table[chan].note & keyoff_flag) != 0 || ch.portaFK_table[chan])
            output_note(ch.event_table[chan].note & ~keyoff_flag, ch.voice_table[chan], chan, false, true);
        else ch.event_table[chan].note = ev.note;
    }

    private readonly Ev lineEvent = new Ev();

    private void play_line()
    {
        var ev = lineEvent;
        for (int chan = 0; chan < songinfo.nm_tracks; chan++)
        {
            for (int slot = 0; slot < 2; slot++)
            {
                if ((ch.effDef[slot, chan] | ch.effVal[slot, chan]) != 0)
                {
                    ch.lastDef[slot, chan] = ch.effDef[slot, chan];
                    ch.lastVal[slot, chan] = ch.effVal[slot, chan];
                }
                if ((ch.glfsldDef[slot, chan] | ch.glfsldVal[slot, chan]) != 0)
                {
                    ch.effDef[slot, chan] = ch.glfsldDef[slot, chan];
                    ch.effVal[slot, chan] = ch.glfsldVal[slot, chan];
                }
                else { ch.effDef[slot, chan] = 0; ch.effVal[slot, chan] = 0; }
            }
            ch.ftune_table[chan] = 0;
            ReadEvent(get_event_p(current_pattern, chan, current_line), ev);
            if (ev.note == 0xff) ev.note = (byte)(ch.event_table[chan].note | keyoff_flag);
            else if (ev.note >= fixed_note_flag + 1) ev.note = (byte)(ev.note - fixed_note_flag);
            for (int slot = 0; slot < 2; slot++)
            {
                ch.event_table[chan].def[slot] = ev.def[slot];
                ch.event_table[chan].val[slot] = ev.val[slot];
            }
            set_ins_data(ev.instr_def, chan);
            process_effects(ev, 0, chan);
            process_effects(ev, 1, chan);
            new_process_note(ev, chan);
            check_swap_arp_vibr(ev, 0, chan);
            check_swap_arp_vibr(ev, 1, chan);
            update_fine_effects(0, chan);
            update_fine_effects(1, chan);
        }
    }

    private static readonly byte[] vibtab_size = { 16, 16, 16, 16, 32, 32, 32, 32, 64, 64, 64, 64, 128, 128, 128, 128 };

    private void generate_custom_vibrato(int value)
    {
        if (value == 0)
        {
            vibtrem_table_size = def_vibtrem_table_size;
            Array.Copy(def_vibtrem_table, vibtrem_table, 256);
        }
        else if (value <= 239)
        {
            vibtrem_table_size = def_vibtrem_table_size;
            double mul_r = value / 16.0;
            for (int idx2 = 0; idx2 <= 7; idx2++)
            {
                vibtrem_table[idx2 * 32] = 0;
                for (int idx = 1; idx <= 16; idx++) vibtrem_table[idx2 * 32 + idx] = (byte)Math.Round(idx * mul_r, MidpointRounding.AwayFromZero);
                for (int idx = 17; idx <= 31; idx++) vibtrem_table[idx2 * 32 + idx] = (byte)Math.Round((32 - idx) * mul_r, MidpointRounding.AwayFromZero);
            }
        }
        else
        {
            int sz = vibtab_size[value - 240];
            vibtrem_speed_factor = (byte)((value - 240) % 4 + 1);
            vibtrem_table_size = (byte)(2 * sz);
            int mul_b = 256 / sz;
            for (int idx2 = 0; idx2 <= 128 / sz - 1; idx2++)
            {
                vibtrem_table[2 * sz * idx2] = 0;
                for (int idx = 1; idx <= sz; idx++) vibtrem_table[2 * sz * idx2 + idx] = (byte)Math.Max(idx * mul_b - 1, 0);
                for (int idx = sz + 1; idx <= 2 * sz - 1; idx++) vibtrem_table[2 * sz * idx2 + idx] = (byte)Math.Max((2 * sz - idx) * mul_b - 1, 0);
            }
        }
    }

    private void check_swap_arp_vibr(Ev ev, int slot, int chan)
    {
        bool is_norestart = IsExt(ev, slot ^ 1, ef_ex_ExtendedCmd2 * 16 + ef_ex_cmd2_NoRestart);
        var mt = ch.macro_table[chan];
        switch (ev.def[slot])
        {
            case ef_SwapArpeggio:
                if (is_norestart)
                {
                    var arp = get_arpeggio_table(ev.val[slot]);
                    int length = arp != null ? arp[0] : 0;
                    if (mt.arpg_pos > length) mt.arpg_pos = (ushort)length;
                    mt.arpg_table = ev.val[slot];
                }
                else
                {
                    mt.arpg_count = 1;
                    mt.arpg_pos = 0;
                    mt.arpg_table = ev.val[slot];
                    mt.arpg_note = ch.event_table[chan].note;
                }
                break;
            case ef_SwapVibrato:
                if (is_norestart)
                {
                    var vib = get_vibrato_table(ev.val[slot]);
                    int length = vib != null ? vib[0] : 0;
                    if (mt.vib_pos > length) mt.vib_pos = (ushort)length;
                    mt.vib_table = ev.val[slot];
                }
                else
                {
                    var vib = get_vibrato_table(mt.vib_table);
                    byte vib_delay = vib != null ? vib[2] : (byte)0;
                    mt.vib_count = 1;
                    mt.vib_pos = 0;
                    mt.vib_table = ev.val[slot];
                    mt.vib_delay = vib_delay;
                }
                break;
            case ef_SetCustomSpeedTab:
                generate_custom_vibrato(ev.val[slot]);
                break;
        }
    }

    private void portamento_up(int chan, int slide, int limit)
    {
        if ((ch.freq_table[chan] & 0x1fff) == 0) return;
        ushort freq = calc_freq_shift_up((ushort)(ch.freq_table[chan] & 0x1fff), (ushort)slide);
        change_frequency(chan, freq <= (ushort)limit ? freq : (ushort)limit);
    }

    private void portamento_down(int chan, int slide, int limit)
    {
        if ((ch.freq_table[chan] & 0x1fff) == 0) return;
        ushort freq = calc_freq_shift_down((ushort)(ch.freq_table[chan] & 0x1fff), (ushort)slide);
        change_frequency(chan, freq >= (ushort)limit ? freq : (ushort)limit);
    }

    private void macro_vibrato__porta_up(int chan, int depth)
    {
        ushort freq = calc_freq_shift_up((ushort)(ch.macro_table[chan].vib_freq & 0x1fff), (ushort)(depth & 0xff));
        ushort lim = nFreq(12 * 8 + 1);
        change_freq(chan, freq <= lim ? freq : lim);
    }

    private void macro_vibrato__porta_down(int chan, int depth)
    {
        ushort freq = calc_freq_shift_down((ushort)(ch.macro_table[chan].vib_freq & 0x1fff), (ushort)(depth & 0xff));
        ushort lim = nFreq(0);
        change_freq(chan, freq >= lim ? freq : lim);
    }

    private void tone_portamento(int slot, int chan)
    {
        int freq = ch.freq_table[chan] & 0x1fff;
        if (freq > ch.portaFreq[slot, chan]) portamento_down(chan, ch.portaSpeed[slot, chan], ch.portaFreq[slot, chan]);
        else if (freq < ch.portaFreq[slot, chan]) portamento_up(chan, ch.portaSpeed[slot, chan], ch.portaFreq[slot, chan]);
    }

    private void slide_carrier_volume_up(int chan, int slide, int limit)
    {
        int volC = Fm.VolC(ch.fmpar_table[chan]);
        set_ins_volume(BYTE_NULL, (byte)(volC - slide >= limit ? volC - slide : limit), chan);
    }

    private void slide_modulator_volume_up(int chan, int slide, int limit)
    {
        int volM = Fm.VolM(ch.fmpar_table[chan]);
        set_ins_volume((byte)(volM - slide >= limit ? volM - slide : limit), BYTE_NULL, chan);
    }

    private void slide_volume_up(int chan, int slide)
    {
        slide &= 0xff;
        int limit1 = 0, limit2 = 0;
        var d = get_4op_data(chan);
        if (!_4op_vol_valid_chan(chan))
        {
            var ins = instr_or_zero(get_instr_data(ch.event_table[chan].instr_def));
            limit1 = ch.peak_lock[chan] ? Fm.VolC(ins) : 0;
            limit2 = ch.peak_lock[chan] ? Fm.VolM(ins) : 0;
        }
        switch (ch.volslide_type[chan])
        {
            case 0:
                if (!_4op_vol_valid_chan(chan))
                {
                    var i = instr_or_zero(get_instr_data_by_ch(chan));
                    slide_carrier_volume_up(chan, slide, limit1);
                    if (Fm.Connect(i) != 0 || (percussion_mode && chan >= 16)) slide_modulator_volume_up(chan, slide, limit2);
                }
                else
                {
                    var ins1 = instr_or_zero(get_instr_data(d.ins1));
                    var ins2 = instr_or_zero(get_instr_data(d.ins2));
                    int l1C = ch.peak_lock[d.ch1] ? Fm.VolC(ins1) : 0, l1M = ch.peak_lock[d.ch1] ? Fm.VolM(ins1) : 0;
                    int l2C = ch.peak_lock[d.ch2] ? Fm.VolC(ins2) : 0, l2M = ch.peak_lock[d.ch2] ? Fm.VolM(ins2) : 0;
                    switch (d.conn)
                    {
                        case 0: slide_carrier_volume_up(d.ch1, slide, l1C); break;
                        case 1: slide_carrier_volume_up(d.ch1, slide, l1C); slide_modulator_volume_up(d.ch2, slide, l2M); break;
                        case 2: slide_carrier_volume_up(d.ch1, slide, l1C); slide_carrier_volume_up(d.ch2, slide, l2C); break;
                        case 3: slide_carrier_volume_up(d.ch1, slide, l1C); slide_modulator_volume_up(d.ch1, slide, l1M); slide_modulator_volume_up(d.ch2, slide, l2M); break;
                    }
                }
                break;
            case 1: slide_carrier_volume_up(chan, slide, limit1); break;
            case 2: slide_modulator_volume_up(chan, slide, limit2); break;
            case 3: slide_carrier_volume_up(chan, slide, limit1); slide_modulator_volume_up(chan, slide, limit2); break;
        }
    }

    private void slide_carrier_volume_down(int chan, int slide)
    {
        int volC = Fm.VolC(ch.fmpar_table[chan]);
        set_ins_volume(BYTE_NULL, (byte)(volC + slide <= 63 ? volC + slide : 63), chan);
    }

    private void slide_modulator_volume_down(int chan, int slide)
    {
        int volM = Fm.VolM(ch.fmpar_table[chan]);
        set_ins_volume((byte)(volM + slide <= 63 ? volM + slide : 63), BYTE_NULL, chan);
    }

    private void slide_volume_down(int chan, int slide)
    {
        slide &= 0xff;
        var d = get_4op_data(chan);
        switch (ch.volslide_type[chan])
        {
            case 0:
                if (!_4op_vol_valid_chan(chan))
                {
                    var i = instr_or_zero(get_instr_data_by_ch(chan));
                    slide_carrier_volume_down(chan, slide);
                    if (Fm.Connect(i) != 0 || (percussion_mode && chan >= 16)) slide_modulator_volume_down(chan, slide);
                }
                else
                {
                    switch (d.conn)
                    {
                        case 0: slide_carrier_volume_down(d.ch1, slide); break;
                        case 1: slide_carrier_volume_down(d.ch1, slide); slide_modulator_volume_down(d.ch2, slide); break;
                        case 2: slide_carrier_volume_down(d.ch1, slide); slide_carrier_volume_down(d.ch2, slide); break;
                        case 3: slide_carrier_volume_down(d.ch1, slide); slide_modulator_volume_down(d.ch1, slide); slide_modulator_volume_down(d.ch2, slide); break;
                    }
                }
                break;
            case 1: slide_carrier_volume_down(chan, slide); break;
            case 2: slide_modulator_volume_down(chan, slide); break;
            case 3: slide_carrier_volume_down(chan, slide); slide_modulator_volume_down(chan, slide); break;
        }
    }

    private void volume_slide(int chan, int up_speed, int down_speed)
    {
        if (up_speed != 0) slide_volume_up(chan, up_speed);
        else if (down_speed != 0) slide_volume_down(chan, down_speed);
    }

    private void global_volume_slide(int up_speed, int down_speed)
    {
        if (up_speed != BYTE_NULL) global_volume = (byte)MaxU(global_volume + up_speed, 63);
        if (down_speed != BYTE_NULL)
        {
            if (global_volume >= down_speed) global_volume = (byte)(global_volume - down_speed);
            else global_volume = 0;
        }
        set_global_volume();
    }

    private static readonly byte[] arpgg_state = { 1, 2, 0 };

    private void arpeggio(int slot, int chan)
    {
        ushort freq;
        int note = ch.arpNote[slot, chan];
        switch (ch.arpState[slot, chan])
        {
            case 0: freq = nFreq(note - 1); break;
            case 1: freq = nFreq(note - 1 + ch.arpAdd1[slot, chan]); break;
            case 2: freq = nFreq(note - 1 + ch.arpAdd2[slot, chan]); break;
            default: freq = 0; break;
        }
        int st = ch.arpState[slot, chan];
        ch.arpState[slot, chan] = st < 3 ? arpgg_state[st] : (byte)0;
        change_frequency(chan, (ushort)(freq + get_instr_fine_tune(ch.event_table[chan].instr_def)));
    }

    private void vibrato(int slot, int chan)
    {
        ushort freq = ch.freq_table[chan];
        ch.vibPos[slot, chan] = (byte)(ch.vibPos[slot, chan] + ch.vibSpeed[slot, chan]);
        ushort slide = calc_vibrato_shift(ch.vibDepth[slot, chan], ch.vibPos[slot, chan]);
        int direction = ch.vibPos[slot, chan] & 0x20;
        if (direction == 0) portamento_down(chan, slide, nFreq(0));
        else portamento_up(chan, slide, nFreq(12 * 8 + 1));
        ch.freq_table[chan] = freq;
    }

    private void tremolo(int slot, int chan)
    {
        int volM = Fm.VolM(ch.fmpar_table[chan]), volC = Fm.VolC(ch.fmpar_table[chan]);
        ch.tremPos[slot, chan] = (byte)(ch.tremPos[slot, chan] + ch.tremSpeed[slot, chan]);
        ushort slide = calc_vibrato_shift(ch.tremDepth[slot, chan], ch.tremPos[slot, chan]);
        int direction = ch.tremPos[slot, chan] & 0x20;
        if (direction == 0) slide_volume_down(chan, slide);
        else slide_volume_up(chan, slide);
        Fm.SetVolM(ch.fmpar_table[chan], volM);
        Fm.SetVolC(ch.fmpar_table[chan], volC);
    }

    private int chanvol(int chan)
    {
        var instr = instr_or_zero(get_instr_data_by_ch(chan));
        var f = ch.fmpar_table[chan];
        if (Fm.Connect(instr) == 0) return 63 - Fm.VolC(f);
        return 63 - (Fm.VolM(f) + Fm.VolC(f)) / 2;
    }

    private void update_effects_slot(int slot, int chan)
    {
        int def = ch.effDef[slot, chan], val = ch.effVal[slot, chan];
        switch (def)
        {
            case ef_Arpeggio: if (val != 0) arpeggio(slot, chan); break;
            case ef_ArpggVSlide: volume_slide(chan, val / 16, val % 16); arpeggio(slot, chan); break;
            case ef_ArpggVSlideFine: arpeggio(slot, chan); break;
            case ef_FSlideUp: portamento_up(chan, val, nFreq(12 * 8 + 1)); break;
            case ef_FSlideDown: portamento_down(chan, val, nFreq(0)); break;
            case ef_FSlideUpVSlide: portamento_up(chan, ch.fslide_table[slot, chan], nFreq(12 * 8 + 1)); volume_slide(chan, val / 16, val % 16); break;
            case ef_FSlUpVSlF: portamento_up(chan, ch.fslide_table[slot, chan], nFreq(12 * 8 + 1)); break;
            case ef_FSlideDownVSlide: portamento_down(chan, ch.fslide_table[slot, chan], nFreq(0)); volume_slide(chan, val / 16, val % 16); break;
            case ef_FSlDownVSlF: portamento_down(chan, ch.fslide_table[slot, chan], nFreq(0)); break;
            case ef_FSlUpFineVSlide: volume_slide(chan, val / 16, val % 16); break;
            case ef_FSlDownFineVSlide: volume_slide(chan, val / 16, val % 16); break;
            case ef_TonePortamento: tone_portamento(slot, chan); break;
            case ef_TPortamVolSlide: volume_slide(chan, val / 16, val % 16); tone_portamento(slot, chan); break;
            case ef_TPortamVSlideFine: tone_portamento(slot, chan); break;
            case ef_Vibrato: if (!ch.vibFine[slot, chan]) vibrato(slot, chan); break;
            case ef_Tremolo: if (!ch.tremFine[slot, chan]) tremolo(slot, chan); break;
            case ef_VibratoVolSlide: volume_slide(chan, val / 16, val % 16); if (!ch.vibFine[slot, chan]) vibrato(slot, chan); break;
            case ef_VibratoVSlideFine: if (!ch.vibFine[slot, chan]) vibrato(slot, chan); break;
            case ef_VolSlide: volume_slide(chan, val / 16, val % 16); break;
            case ef_RetrigNote:
                if (ch.retrig_table[slot, chan] >= val)
                {
                    ch.retrig_table[slot, chan] = 0;
                    output_note(ch.event_table[chan].note, ch.event_table[chan].instr_def, chan, true, true);
                }
                else ch.retrig_table[slot, chan]++;
                break;
            case ef_MultiRetrigNote:
                if (ch.retrig_table[slot, chan] >= val / 16)
                {
                    switch (val % 16)
                    {
                        case 1: slide_volume_down(chan, 1); break;
                        case 2: slide_volume_down(chan, 2); break;
                        case 3: slide_volume_down(chan, 4); break;
                        case 4: slide_volume_down(chan, 8); break;
                        case 5: slide_volume_down(chan, 16); break;
                        case 9: slide_volume_up(chan, 1); break;
                        case 10: slide_volume_up(chan, 2); break;
                        case 11: slide_volume_up(chan, 4); break;
                        case 12: slide_volume_up(chan, 8); break;
                        case 13: slide_volume_up(chan, 16); break;
                        case 6: slide_volume_down(chan, chanvol(chan) - chanvol(chan) * 2 / 3); break;
                        case 7: slide_volume_down(chan, chanvol(chan) - chanvol(chan) * 1 / 2); break;
                        case 14: slide_volume_up(chan, MaxU(chanvol(chan) * 3 / 2 - chanvol(chan), 63)); break;
                        case 15: slide_volume_up(chan, MaxU(chanvol(chan) * 2 - chanvol(chan), 63)); break;
                    }
                    ch.retrig_table[slot, chan] = 0;
                    output_note(ch.event_table[chan].note, ch.event_table[chan].instr_def, chan, true, true);
                }
                else ch.retrig_table[slot, chan]++;
                break;
            case ef_Tremor:
                if (ch.tremorPos[slot, chan] >= 0)
                {
                    if (ch.tremorPos[slot, chan] + 1 <= val / 16) ch.tremorPos[slot, chan]++;
                    else { slide_volume_down(chan, 63); ch.tremorPos[slot, chan] = -1; }
                }
                else
                {
                    if (ch.tremorPos[slot, chan] - 1 >= -(val % 16)) ch.tremorPos[slot, chan]--;
                    else { set_ins_volume(ch.tremorVolM[slot, chan], ch.tremorVolC[slot, chan], chan); ch.tremorPos[slot, chan] = 1; }
                }
                break;
            case ef_Extended2:
                switch (val / 16)
                {
                    case ef_ex2_NoteDelay:
                        if (ch.notedel_table[chan] == 0)
                        {
                            ch.notedel_table[chan] = BYTE_NULL;
                            output_note(ch.event_table[chan].note, ch.event_table[chan].instr_def, chan, true, true);
                        }
                        else if (ch.notedel_table[chan] != BYTE_NULL) ch.notedel_table[chan]--;
                        break;
                    case ef_ex2_NoteCut:
                        if (ch.notecut_table[chan] == 0) { ch.notecut_table[chan] = BYTE_NULL; key_off(chan); }
                        else if (ch.notecut_table[chan] != BYTE_NULL) ch.notecut_table[chan]--;
                        break;
                    case ef_ex2_GlVolSlideUp: global_volume_slide(val & 0xf, BYTE_NULL); break;
                    case ef_ex2_GlVolSlideDn: global_volume_slide(BYTE_NULL, val & 0xf); break;
                }
                break;
        }
    }

    private void update_effects()
    {
        for (int chan = 0; chan < songinfo.nm_tracks; chan++) { update_effects_slot(0, chan); update_effects_slot(1, chan); }
    }

    private void update_fine_effects(int slot, int chan)
    {
        int def = ch.effDef[slot, chan], val = ch.effVal[slot, chan];
        switch (def)
        {
            case ef_ArpggVSlideFine: volume_slide(chan, val / 16, val % 16); break;
            case ef_FSlideUpFine: portamento_up(chan, val, nFreq(12 * 8 + 1)); break;
            case ef_FSlideDownFine: portamento_down(chan, val, nFreq(0)); break;
            case ef_FSlUpVSlF: volume_slide(chan, val / 16, val % 16); break;
            case ef_FSlDownVSlF: volume_slide(chan, val / 16, val % 16); break;
            case ef_FSlUpFineVSlide: portamento_up(chan, ch.fslide_table[slot, chan], nFreq(12 * 8 + 1)); break;
            case ef_FSlDownFineVSlide: portamento_down(chan, ch.fslide_table[slot, chan], nFreq(0)); break;
            case ef_FSlUpFineVSlF: portamento_up(chan, ch.fslide_table[slot, chan], nFreq(12 * 8 + 1)); volume_slide(chan, val / 16, val % 16); break;
            case ef_FSlDownFineVSlF: portamento_down(chan, ch.fslide_table[slot, chan], nFreq(0)); volume_slide(chan, val / 16, val % 16); break;
            case ef_TPortamVSlideFine: volume_slide(chan, val / 16, val % 16); break;
            case ef_Vibrato: if (ch.vibFine[slot, chan]) vibrato(slot, chan); break;
            case ef_Tremolo: if (ch.tremFine[slot, chan]) tremolo(slot, chan); break;
            case ef_VibratoVolSlide: if (ch.vibFine[slot, chan]) vibrato(slot, chan); break;
            case ef_VibratoVSlideFine: volume_slide(chan, val / 16, val % 16); if (ch.vibFine[slot, chan]) vibrato(slot, chan); break;
            case ef_VolSlideFine: volume_slide(chan, val / 16, val % 16); break;
            case ef_Extended2:
                switch (val / 16)
                {
                    case ef_ex2_GlVolSlideUpF: global_volume_slide(val & 0xf, BYTE_NULL); break;
                    case ef_ex2_GlVolSlideDnF: global_volume_slide(BYTE_NULL, val & 0xf); break;
                }
                break;
        }
    }

    private void update_extra_fine_effects_slot(int slot, int chan)
    {
        int def = ch.effDef[slot, chan], val = ch.effVal[slot, chan];
        switch (def)
        {
            case ef_Extended2:
                switch (val / 16)
                {
                    case ef_ex2_GlVolSldUpXF: global_volume_slide(val & 0xf, BYTE_NULL); break;
                    case ef_ex2_GlVolSldDnXF: global_volume_slide(BYTE_NULL, val & 0xf); break;
                    case ef_ex2_VolSlideUpXF: volume_slide(chan, val & 0xf, 0); break;
                    case ef_ex2_VolSlideDnXF: volume_slide(chan, 0, val & 0xf); break;
                    case ef_ex2_FreqSlideUpXF: portamento_up(chan, val & 0xf, nFreq(12 * 8 + 1)); break;
                    case ef_ex2_FreqSlideDnXF: portamento_down(chan, val & 0xf, nFreq(0)); break;
                }
                break;
            case ef_GlobalFreqSlideUpXF: portamento_up(chan, val, nFreq(12 * 8 + 1)); break;
            case ef_GlobalFreqSlideDnXF: portamento_down(chan, val, nFreq(0)); break;
            case ef_ExtraFineArpeggio: arpeggio(slot, chan); break;
            case ef_ExtraFineVibrato: if (!ch.vibFine[slot, chan]) vibrato(slot, chan); break;
            case ef_ExtraFineTremolo: if (!ch.tremFine[slot, chan]) tremolo(slot, chan); break;
        }
    }

    private void update_extra_fine_effects()
    {
        for (int chan = 0; chan < songinfo.nm_tracks; chan++) { update_extra_fine_effects_slot(0, chan); update_extra_fine_effects_slot(1, chan); }
    }

    private void set_current_order(int new_order)
    {
        new_order &= 0xff;
        current_order = (byte)(new_order < 0x80 ? new_order : 0);
        if (songinfo.pattern_order[current_order] < 0x80) return;
        int i = 0;
        do
        {
            if (songinfo.pattern_order[current_order] > 0x7f)
            {
                byte old_order = current_order;
                current_order = (byte)(songinfo.pattern_order[current_order] - 0x80);
                if (current_order <= old_order) songend = true;
            }
            i++;
        } while (i < 128 && songinfo.pattern_order[current_order & 0x7f] > 0x7f);
        if (i >= 128) { songend = true; a2t_stop(); }
    }

    private int calc_following_order(int order)
    {
        int result = -1;
        byte index = (byte)order, jump_count = 0;
        do
        {
            if (songinfo.pattern_order[index & 0x7f] < 0x80) result = index;
            else { index = (byte)(songinfo.pattern_order[index & 0x7f] - 0x80); jump_count++; }
        } while (!(jump_count > 0x7f || result != -1));
        return result;
    }

    private void update_song_position()
    {
        if (current_line < songinfo.patt_len - 1 && !pattern_break) current_line++;
        else
        {
            bool do_pattern_loop = pattern_break && (next_line & 0xf0) == pattern_loop_flag;
            bool do_position_jump = pattern_break && (next_line & 0xf0) == pattern_break_flag;
            if (do_pattern_loop)
            {
                int c = next_line - pattern_loop_flag;
                next_line = ch.loopbck_table[c];
                if (ch.loop_table[c, current_line] != 0) ch.loop_table[c, current_line]--;
            }
            else
            {
                for (int i = 0; i < 20; i++) ch.loopbck_table[i] = BYTE_NULL;
                for (int i = 0; i < 20; i++) for (int j = 0; j < 256; j++) ch.loop_table[i, j] = BYTE_NULL;
                if (do_position_jump)
                {
                    byte old_order = current_order;
                    int c = next_line - pattern_break_flag;
                    int slot = ch.event_table[c].def[0] == ef_PositionJump ? 0 : 1;
                    set_current_order(ch.event_table[c].val[slot]);
                    if (current_order <= old_order) songend = true;
                    pattern_break = false;
                }
                else set_current_order(current_order < 0x7f ? current_order + 1 : 0);
            }
            if (songinfo.pattern_order[current_order] > 0x7f) return;
            current_pattern = songinfo.pattern_order[current_order];
            if (!pattern_break) current_line = 0;
            else { pattern_break = false; current_line = next_line; }
        }
        for (int c = 0; c < songinfo.nm_tracks; c++)
        {
            ch.glfsldDef[0, c] = ch.glfsldVal[0, c] = 0;
            ch.glfsldDef[1, c] = ch.glfsldVal[1, c] = 0;
        }
        if (speed_update && current_line == 0 && current_order == calc_following_order(0))
        {
            tempo = songinfo.tempo;
            speed = songinfo.speed;
            update_timer(tempo);
        }
    }

    private void poll_proc()
    {
        if (pattern_delay)
        {
            update_effects();
            if (tickD > 1) tickD--;
            else pattern_delay = false;
        }
        else
        {
            if (ticks == 0)
            {
                play_line();
                ticks = speed;
                update_song_position();
            }
            update_effects();
            ticks--;
        }
        tickXF++;
        if (tickXF % 4 == 0) { update_extra_fine_effects(); tickXF -= 4; }
    }
}
