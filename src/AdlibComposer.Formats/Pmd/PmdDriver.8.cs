using System;
using System.Text;

namespace AdlibComposer.Formats.Pmd;

// fmdriver_pmd.c 옮김 (8) — 파트 처리 (FM · SSG · 리듬 · ADPCM · PPZ8), 타이머 · 인터럽트, pmd_load · fmpmd_init · 메모 · PPC.
internal sealed partial class PmdDriver
{
    // 원본에 없는 안전장치: 음표 없이 명령만 도는 되풀이 (원본 C는 여기서 영원히 멈춤 — 예: mjgensk1_98 MF98N03.M).
    // 원본이 멈추지 않는 곡에서는 걸리지 않으므로 기록은 그대로 같다.
    private const int RUNAWAY = 0x10000;
    private void runaway(PmdPart part)
    {
        part.ptr = 0;
        part.loop_ptr = 0;
        part.loop.looped = true;
        part.loop.ended = true;
        part.len_cnt = 1;
        part_loop_check(part);
    }

    private static void portamento_tick(PmdPart part)
    {
        part.portamento_diff = U16s16((ushort)part.portamento_diff + (ushort)part.portamento_add);
        if (part.portamento_rem > 0)
        {
            part.portamento_rem--;
            part.portamento_diff = U16s16((ushort)part.portamento_diff + 1);
        }
        else if (part.portamento_rem < 0)
        {
            part.portamento_rem++;
            part.portamento_diff = U16s16((ushort)part.portamento_diff - 1);
        }
    }

    private static void ssg_env_tick_old(PmdPart part)
    {
        switch (part.ssg_env_state_old)
        {
            case SSG_ENV_STATE_OLD_AL:
                if (--part.ssg_env_param_set[SSG_ENV_PARAM_OLD_AL] != 0) return;
                part.ssg_env_state_old = SSG_ENV_STATE_OLD_SR;
                part.ssg_env_vol = part.ssg_env_param_set[SSG_ENV_PARAM_OLD_AD];
                return;
            case SSG_ENV_STATE_OLD_SR:
                if (part.ssg_env_param_set[SSG_ENV_PARAM_OLD_SR] == 0) return;
                if (--part.ssg_env_param_set[SSG_ENV_PARAM_OLD_SR] != 0) return;
                part.ssg_env_param_set[SSG_ENV_PARAM_OLD_SR] = part.ssg_env_param[SSG_ENV_PARAM_OLD_SR];
                part.ssg_env_vol--;
                if (-15 <= U8s8(part.ssg_env_vol) && U8s8(part.ssg_env_vol) < 15) return;
                part.ssg_env_vol = unchecked((byte)-15);
                return;
            case SSG_ENV_STATE_OLD_RR:
                if (part.ssg_env_param_set[SSG_ENV_PARAM_OLD_RR] == 0) { part.ssg_env_vol = unchecked((byte)-15); return; }
                if (--part.ssg_env_param_set[SSG_ENV_PARAM_OLD_RR] != 0) return;
                part.ssg_env_param_set[SSG_ENV_PARAM_OLD_RR] = part.ssg_env_param[SSG_ENV_PARAM_OLD_RR];
                part.ssg_env_vol--;
                if (-15 <= U8s8(part.ssg_env_vol) && U8s8(part.ssg_env_vol) < 15) return;
                part.ssg_env_vol = unchecked((byte)-15);
                return;
        }
    }

    private static bool ssg_env_tick_check(PmdPart part)
    {
        if (part.ssg_env_state_old == SSG_ENV_STATE_OLD_NEW) return ssg_env_tick_new_check(part);
        byte old = part.ssg_env_vol;
        ssg_env_tick_old(part);
        return old != part.ssg_env_vol;
    }

    private bool ssg_env_proc(PmdPart part)
    {
        if (part.flagext.env)
        {
            byte lapsed = (byte)(timera_cnt - timera_cnt_b);
            bool upd = false;
            for (int i = 0; i < lapsed; i++) upd |= ssg_env_tick_check(part);
            return upd;
        }
        return ssg_env_tick_check(part);
    }

    /// <summary>proc_*_lfoenv 공통 앞부분 (LFO 두 벌 · 포르타멘토). 주파수 출력이 필요하면 freqOut 호출.</summary>
    private void part_lfo_proc(PmdPart part, Action<PmdPart> freqOut, bool fmBug)
    {
        lfoprocf.Clear();
        lfoprocf_b.Clear();
        lfoprocf.portamento = part.lfof.portamento;
        if (part.lfof.Any || part.lfof_b.Any)
        {
            if (part.lfof.freq || part.lfof.vol)
            {
                if (lfo_tick(part)) { lfoprocf.freq = part.lfof.freq; lfoprocf.vol = part.lfof.vol; }
            }
            if (part.lfof_b.freq || part.lfof_b.vol)
            {
                part_lfo_flip(part);
                // FM 쪽 원본은 flip 뒤 part->lfof를 읽음 (= 원래 lfof_b). SSG 쪽은 part->lfof_b (= 원래 lfof). 그대로 옮김.
                if (lfo_tick(part))
                {
                    if (fmBug) { lfoprocf_b.freq = part.lfof.freq; lfoprocf_b.vol = part.lfof.vol; }
                    else { lfoprocf_b.freq = part.lfof_b.freq; lfoprocf_b.vol = part.lfof_b.vol; }
                }
                part_lfo_flip(part);
            }
            if (lfoprocf.freq || lfoprocf.portamento || lfoprocf_b.freq)
            {
                if (lfoprocf.portamento) portamento_tick(part);
                freqOut(part);
            }
        }
    }

    private void part_proc_ssg_lfoenv(PmdPart part)
    {
        part_lfo_proc(part, ssg_freq_out, false);
        if (ssg_env_proc(part) || lfoprocf.vol || lfoprocf_b.vol || fadeout_speed != 0) ssg_vol_out(part);
        part_loop_check(part);
    }

    private void part_proc_adpcm_lfoenv(PmdPart part)
    {
        part_lfo_proc(part, adpcm_freq_out, false);
        if (ssg_env_proc(part) || lfoprocf.vol || lfoprocf_b.vol || fadeout_speed != 0) adpcm_vol_out(part);
        part_loop_check(part);
    }

    private void part_proc_ppz8_lfoenv(PmdPart part)
    {
        part_lfo_proc(part, ppz8_freq_out, false);
        if (ssg_env_proc(part) || lfoprocf.vol || lfoprocf_b.vol || fadeout_speed != 0) ppz8_vol_out(part);
        part_loop_check(part);
    }

    private bool part_ssg_next_masked(PmdPart part, byte note)
    {
        if (part.mask_ext) return true;
        if (!part.mask_effect) return true;
        if (ssgeff_priority >= 2) return true;
        if ((note & 0xf) == 0xf) return true;
        if (ssgeff_priority == 1) ssgeff_stop();
        part.mask_effect = false;
        return part_masked(part);
    }

    private void part_loop_check_masked(PmdPart part)
    {
        no_keyoff = false;
        volume_saved = false;
        part_loop_check(part);
    }

    private void part_proc_note_masked(PmdPart part)
    {
        part.actual_freq = 0;
        part.actual_note = 0xff;
        part.curr_note = 0xff;
        part.len = part.len_cnt = cmdload(part);
        part.note_proc++;
        if (!volume_saved) part.volume_save = 0;
        no_keyoff = false;
        volume_saved = false;
        part_loop_check(part);
    }

    private void part_off_fm(PmdPart part)
    {
        if (part.ks_off && part.ks_off_mask) return;
        part_do_keyoff_fm(part);
    }

    private void part_proc_fm_lfo(PmdPart part)
    {
        if (part.hlfo_delay != 0)
        {
            if (--part.hlfo_delay == 0) reg_write(0xb3 + proc_ch, part.pan);
        }
        if (part.slot_delay_cnt != 0)
        {
            if (--part.slot_delay_cnt == 0)
            {
                if (!part.ks_off) part_fm_keyon(part);
            }
        }
        part_lfo_proc(part, fm_freq_out, true);
        if (lfoprocf.vol || lfoprocf_b.vol || fadeout_speed != 0) fm_vol_out(part);
        part_loop_check(part);
    }

    /// <summary>len_cnt 줄이고 게이트로 키 끄기 — FM · SSG · ADPCM · PPZ8 공통 앞부분. 계속 처리(명령 읽기)가 필요하면 true.</summary>
    private bool part_proc_head(PmdPart part, Action<PmdPart> off, bool offFirst, Action<PmdPart> lfoenv)
    {
        part.proc_masked = part_masked(part);
        part.len_cnt--;
        if (part.proc_masked) { part.ks_off = true; part.ks_off_mask = true; }
        else if (!part.ks_off && !part.ks_off_mask)
        {
            if (part.len_cnt <= part.gate)
            {
                if (offFirst) off(part);
                part.ks_off = true;
                part.ks_off_mask = true;
                if (!offFirst) off(part);
            }
        }
        if (part.len_cnt != 0)
        {
            if (part.proc_masked) part_loop_check(part);
            else lfoenv(part);
            return false;
        }
        return true;
    }

    /// <summary>0x80 (파트 끝) 처리. 되풀이 자리가 없으면 true (돌아가기).</summary>
    private bool part_end(PmdPart part, Action<PmdPart> lfoenv)
    {
        part.ptr = 0;
        part.loop.looped = true;
        part.loop.ended = true;
        part.actual_note = 0xff;
        if (part.loop_ptr == 0)
        {
            if (part.proc_masked) part_loop_check_masked(part);
            else lfoenv(part);
            return true;
        }
        part.ptr = part.loop_ptr;
        part.loop.ended = false;
        return false;
    }

    private void part_proc_fm(PmdPart part)
    {
        if (part.ptr == 0) return;
        if (!part_proc_head(part, part_off_fm, true, part_proc_fm_lfo)) return;
        if (part.proc_masked)
        {
            if (part.mask_effect && !fmeff_playing)
            {
                part.mask_effect = false;
                part.proc_masked = part_masked(part);
            }
        }
        if (!part.proc_masked) part.lfof.portamento = false;
        for (int guard = 0; ; guard++)
        {
            if (guard > RUNAWAY) { runaway(part); return; }
            byte cmd = cmdload(part);
            if ((cmd & 0x80) != 0)
            {
                if (cmd != 0x80)
                {
                    part_cmd_fm(part, cmd);
                    if (cmd == 0xda && !part_masked(part)) return;
                }
                else if (part_end(part, part_proc_fm_lfo)) return;
            }
            else
            {
                if (part.proc_masked) { part_proc_note_masked(part); return; }
                cmd = part_lfo_init_fm(part, cmd);
                cmd = part_note_transpose(part, cmd);
                note_freq_fm(part, cmd);
                part.len = part.len_cnt = cmdload(part);
                part_calc_gate(part);
                part_fm_out(part);
                return;
            }
        }
    }

    private void part_proc_ssg(PmdPart part)
    {
        pps_ssg3_keyoff(part);
        if (!part_proc_head(part, part_off_ssg, true, part_proc_ssg_lfoenv)) return;
        part.lfof.portamento = false;
        for (int guard = 0; ; guard++)
        {
            if (guard > RUNAWAY) { runaway(part); return; }
            byte cmd = cmdload(part);
            if ((cmd & 0x80) != 0)
            {
                if (cmd != 0x80)
                {
                    if (part.proc_masked && cmd == 0xda) part.proc_masked = part_ssg_next_masked(part, cmd);
                    part_cmd_ssg(part, cmd);
                    if (cmd == 0xda && !part_masked(part)) return;
                }
                else if (part_end(part, part_proc_ssg_lfoenv)) return;
            }
            else
            {
                if (part.proc_masked && part_ssg_next_masked(part, cmd)) { part_proc_note_masked(part); return; }
                cmd = part_lfo_init_ssg(part, cmd);
                cmd = part_note_transpose(part, cmd);
                note_freq_ssg(part, cmd);
                part.len = part.len_cnt = cmdload(part);
                part_calc_gate(part);
                if (part.volume_save != 0 && part.actual_note != 0xff)
                {
                    if (!volume_saved) part.volume_save = 0;
                    volume_saved = false;
                }
                ssg_vol_out(part);
                ssg_freq_out(part);
                ssg_note_noise_out(part);
                part.note_proc++;
                no_keyoff = false;
                volume_saved = false;
                part.ks_off = false;
                part.ks_off_mask = false;
                if (datalen > part.ptr + 1)
                {
                    if (D(part.ptr) == 0xfb) part.ks_off_mask = true;
                }
                part_loop_check(part);
                return;
            }
        }
    }

    private static readonly byte[,] ssgrhythm_opna_table =
    {
        { 0x18, 0xdf, 0x01 }, { 0x19, 0xdf, 0x02 }, { 0x1c, 0x5f, 0x10 }, { 0x1c, 0xdf, 0x10 }, { 0x1c, 0x9f, 0x10 }, { 0x1d, 0xd3, 0x20 },
        { 0x19, 0xdf, 0x02 }, { 0x1b, 0x9c, 0x88 }, { 0x1a, 0x9d, 0x04 }, { 0x1a, 0xdf, 0x04 }, { 0x1a, 0x5e, 0x04 },
    };

    private void ssgrhythm_opna_out(int i)
    {
        Wr(ssgrhythm_opna_table[i, 0], ssgrhythm_opna_table[i, 1]);
        byte kon = (byte)(ssgrhythm_opna_table[i, 2] & opnarhythm_mask);
        if (kon == 0) return;
        if ((kon & 0x80) != 0)
        {
            Wr(0x10, 0x84);
            kon = (byte)(0x08 & opnarhythm_mask);
            if (kon == 0) return;
        }
        Wr(0x10, kon);
    }

    private void part_proc_opnarhythm(PmdPart part)
    {
        if (part.ptr == 0) return;
        if (--part.len_cnt != 0) { part_loop_check(part); return; }
        for (int guard = 0; ; guard++)
        {
            if (guard > RUNAWAY) { runaway(part); return; }
            while (r_ptr != 0 && datalen >= r_ptr + 1 && D(r_ptr) != 0xff)
            {
                byte rcmd = D(r_ptr++);
                if ((rcmd & 0x80) != 0)
                {
                    if ((rcmd & 0x40) != 0)
                    {
                        ushort tmp = part.ptr; part.ptr = r_ptr; r_ptr = tmp;
                        part_cmd_rhythm(part, rcmd);
                        tmp = part.ptr; part.ptr = r_ptr; r_ptr = tmp;
                        continue;
                    }
                    if (part_masked(part))
                    {
                        ssgrhythm = 0;
                        r_ptr++;
                        part.len = part.len_cnt = D(r_ptr++);
                        part_loop_check_masked(part);
                        part.note_proc++;
                        return;
                    }
                    ssgrhythm = (ushort)(((rcmd << 8) | D(r_ptr++)) & 0x3fff);
                    if (ssgrhythm != 0)
                    {
                        if (ssgrhythm_opna)
                            for (int i = 0; i < 11; i++) if ((ssgrhythm & (1 << i)) != 0) ssgrhythm_opna_out(i);
                        if (fadeout_vol != 0 && ssgrhythm_opna) opnarhythm_tl_write(opnarhythm_tl);
                        if (ppsdrv_enabled) pps_rhythm(part);   // PPSDRV (PMDWin을 옮김, PmdDriver.10.cs)
                        else
                        {
                            int eff = 0;
                            while ((ssgrhythm & (1 << eff)) == 0) eff++;
                            ssg_effect(eff);
                        }
                    }
                }
                else ssgrhythm = 0;
                part.len = part.len_cnt = D(r_ptr++);
                part_loop_check_masked(part);
                part.note_proc++;
                return;
            }
            for (int guard2 = 0; ; guard2++)
            {
                if (guard2 > RUNAWAY) { runaway(part); return; }
                byte cmd = cmdload(part);
                if ((cmd & 0x80) != 0)
                {
                    if (cmd != 0x80) part_cmd_rhythm(part, cmd);
                    else
                    {
                        part.ptr = 0;
                        part.loop.looped = true;
                        part.loop.ended = true;
                        if (part.loop_ptr == 0)
                        {
                            part.ptr = 0;
                            part_loop_check_masked(part);
                            return;
                        }
                        part.ptr = part.loop_ptr;
                        part.loop.ended = false;
                    }
                }
                else
                {
                    ushort ptr = (ushort)(r_offset + cmd * 2);
                    if (datalen < ptr + 2) { part.ptr = 0; return; }
                    r_ptr = (ushort)(D(ptr) | D(ptr + 1) << 8);
                    break;
                }
            }
        }
    }

    private void part_off_adpcm(PmdPart part)
    {
        if (part.ssg_env_state_old == SSG_ENV_STATE_OLD_NEW) { if (part.ssg_env_state_new == SSG_ENV_STATE_NEW_RR) return; }
        else if (part.ssg_env_state_old == SSG_ENV_STATE_OLD_RR) return;
        if (adpcm_release != 0x8000)
        {
            Wr(0x100, 0x21);
            Wr(0x102, adpcm_release);
            Wr(0x103, adpcm_release >> 8);
            Wr(0x104, adpcm_stop);
            Wr(0x105, adpcm_stop >> 8);
            Wr(0x100, 0xa0);
        }
        part_off_ssg(part);
    }

    private static void part_off_ppz8(PmdPart part)
    {
        if (part.ssg_env_state_old != SSG_ENV_STATE_OLD_NEW) { if (part.ssg_env_state_old != SSG_ENV_STATE_OLD_RR) part_off_ssg(part); }
        else if (part.ssg_env_state_new != SSG_ENV_STATE_NEW_RR) part_off_ssg(part);
    }

    private void part_proc_adpcm(PmdPart part)
    {
        if (part.ptr == 0) return;
        if (!part_proc_head(part, part_off_adpcm, false, part_proc_adpcm_lfoenv)) return;
        part.lfof.portamento = false;
        for (int guard = 0; ; guard++)
        {
            if (guard > RUNAWAY) { runaway(part); return; }
            byte cmd = cmdload(part);
            if ((cmd & 0x80) != 0)
            {
                if (cmd != 0x80)
                {
                    part_cmd_adpcm(part, cmd);
                    if (cmd == 0xda && !part_masked(part)) return;
                }
                else if (part_end(part, part_proc_adpcm_lfoenv)) return;
            }
            else
            {
                if (part.proc_masked) part_proc_note_masked(part);
                else
                {
                    cmd = part_lfo_init_ssg(part, cmd);
                    cmd = part_note_transpose(part, cmd);
                    note_freq_adpcm(part, cmd);
                    part.len = part.len_cnt = cmdload(part);
                    part_calc_gate(part);
                    part_adpcm_out(part);
                }
                return;
            }
        }
    }

    private void part_proc_ppz8(PmdPart part)
    {
        if (!part_proc_head(part, part_off_ppz8, false, part_proc_ppz8_lfoenv)) return;
        part.lfof.portamento = false;
        for (int guard = 0; ; guard++)
        {
            if (guard > RUNAWAY) { runaway(part); return; }
            byte cmd = cmdload(part);
            if ((cmd & 0x80) != 0)
            {
                if (cmd != 0x80)
                {
                    part_cmd_ppz8(part, cmd);
                    if (cmd == 0xda && !part_masked(part)) return;
                }
                else if (part_end(part, part_proc_ppz8_lfoenv)) return;
            }
            else
            {
                if (part.proc_masked) { part.actual_freq_upper = 0; part_proc_note_masked(part); }
                else
                {
                    cmd = part_lfo_init_ssg(part, cmd);
                    cmd = part_note_transpose(part, cmd);
                    note_freq_ppz8(part, cmd);
                    part.len = part.len_cnt = cmdload(part);
                    part_calc_gate(part);
                    part_ppz8_out(part);
                }
                return;
            }
        }
    }

    private void proc_parts()
    {
        loop.looped = true;
        loop.ended = true;
        loop.env = false;
        if (!opm_flag)
            for (int c = 0; c < 3; c++) { proc_ch = (byte)(c + 1); part_proc_ssg(parts[PART_SSG_1 + c]); }
        opna_a1_on();
        for (int c = 0; c < 3; c++) { proc_ch = (byte)(c + 1); part_proc_fm(parts[PART_FM_4 + c]); }
        opna_a1_off();
        for (int c = 0; c < 3; c++) { proc_ch = (byte)(c + 1); part_proc_fm(parts[PART_FM_1 + c]); }
        for (int c = 0; c < 3; c++) part_proc_fm(parts[PART_FM_3B + c]);
        if (!opm_flag)
        {
            part_proc_opnarhythm(parts[PART_RHYTHM]);
            if (UseP86) part_proc_p86(parts[PART_ADPCM]); else part_proc_adpcm(parts[PART_ADPCM]);
            for (int c = 0; c < 8; c++) { proc_ch = (byte)c; part_proc_ppz8(parts[PART_PPZ_1 + c]); }
        }
        if (!loop.looped && !loop.ended && !loop.env) return;
        for (int i = 0; i < 12; i++)
        {
            var part = parts[PART_FM_1 + i];
            if (!part.loop.looped || !part.loop.ended || part.loop.env)
            {
                part.loop.looped = false;
                part.loop.ended = false;
                part.loop.env = false;
            }
        }
        if (!loop.looped || !loop.ended || loop.env)
        {
            TimerbCntLoop = 0;
            if (++status2 == 0xff) status2 = 1;
        }
        else
        {
            status2 = 0xff;
            WorkPlaying = false;
        }
        WorkLoopCnt = status2;
    }

    private void update_note_meas()
    {
        byte tick = ++tick_cnt;
        if (tick == meas_len)
        {
            tick_cnt = 0;
            meas_cnt++;
        }
    }

    private void timerb_proc()
    {
        if (!playing) return;
        proc_parts();
        timerb_write();
        update_note_meas();
        timera_cnt_b = timera_cnt;
    }

    private void fadeout_tick()
    {
        if (paused) return;
        if (fadeout_speed == 0) return;
        int newvol = fadeout_vol + U8s8(fadeout_speed);
        // 원본도 newvol을 fadeout_vol에 넣지 않음 (그대로 옮김)
        if (newvol < 0)
        {
            fadeout_vol = 0;
            fadeout_speed = 0;
            opnarhythm_tl_write(opnarhythm_tl);
        }
        else if (newvol > 0xff) fadeout_speed = 0;
    }

    private void timera_proc()
    {
        if ((++timera_cnt & 7) == 0) fadeout_tick();
        if (ssgeff_priority != 0)
        {
            if (!ppsdrv_enabled || (ssgeff_num & 0x80) == 0) ssgeff_tick();
        }
    }

    private void timer()
    {
        int status = opna.Status(false);
        Wr(0x27, fm3ex_mode);
        if ((status & 1) != 0) timera_proc();
        if ((status & 2) != 0)
        {
            TickTrace?.Append("i\n");
            timerb_proc();
            if (WorkPlaying) { TimerbCnt++; TimerbCntLoop++; }
        }
    }

    /// <summary>pmd_opna_interrupt — 타이머 상태가 빌 때까지.</summary>
    public void Interrupt()
    {
        for (int guard = 0; guard < 16; guard++)
        {
            if ((opna.Status(false) & 3) != 0) timer();
            else break;
        }
    }

    public bool Playing { get { return WorkPlaying; } }

    /// <summary>pmd_load: 파일 전체 (첫 바이트 = OPM 깃발). 자료는 재생 중 고쳐 쓸 수 있으니 복사본.</summary>
    public bool Load(byte[] src)
    {
        if (src.Length == 0 || src.Length > 0xffff) return false;
        buf = (byte[])src.Clone();
        datalen = (ushort)(src.Length - 1);
        reset_state();
        ssgeff_num = 0xff;
        if (!data_init()) return false;
        fadeout_vol = 0;
        if (adpcm_disabled) parts[PART_ADPCM].mask_disabled = true;
        opnarhythm_mask = 0xff;
        ssgrhythm_opna = true;
        return true;
    }

    private int check_str(int ptr)
    {
        int c = ptr;
        while (datalen >= c + 1) if (D(c++) == 0) return ptr;
        return -1;
    }

    /// <summary>pmd_get_memo — 자료 안 문자열 위치 (없으면 -1).</summary>
    private int get_memo(int index)
    {
        if (index < -2) return -1;
        if (datalen < 2) return -1;
        if (Read16(0) == 0x18) return -1;
        if (datalen < 0x18 + 2) return -1;
        ushort toneptr = (ushort)Read16(0x18);
        if (toneptr < 4) return -1;
        if (datalen < toneptr) return -1;
        byte flaglow = D(toneptr - 2), flaghigh = D(toneptr - 1);
        if (flaglow != 0x40)
        {
            if (flaghigh != 0xfe) return -1;
            if (flaglow < 0x41) return -1;
        }
        if (flaglow >= 0x42) index++;
        if (flaglow >= 0x48) index++;
        if (index < 0) return -1;
        ushort memoptr = (ushort)Read16(toneptr - 4);
        while (datalen >= memoptr + 2 && Read16(memoptr) != 0)
        {
            if (index == 0) return check_str(Read16(memoptr));
            memoptr += 2;
            index--;
        }
        return -1;
    }

    private const int FILENAMELEN = 8 + 1 + 3;

    private string MemoBytes(int at)
    {
        int n = 0;
        while (D(at + n) != 0) n++;
        var b = new byte[n];
        for (int i = 0; i < n; i++) b[i] = D(at + i);
        return KoreanText.ShiftJis.GetString(b);
    }

    /// <summary>pmd_filenamecopy: '.' 또는 ','까지. 너무 길면 빈 문자열.</summary>
    private string filenamecopy(int at)
    {
        var sb = new StringBuilder();
        for (int i = 0; i < FILENAMELEN + 1; i++)
        {
            byte c = D(at + i);
            if (c == '.' || c == ',' || c == 0) return sb.ToString();
            sb.Append((char)c);
        }
        return "";
    }

    /// <summary>메모 파일 이름의 확장자 ('.' 뒤, ',' 또는 끝까지 · 대문자). 없으면 "".</summary>
    private string MemoExt(int at)
    {
        string s = MemoBytes(at);
        int c = s.IndexOf(',');
        if (c >= 0) s = s.Substring(0, c);
        int d = s.LastIndexOf('.');
        return d >= 0 ? s.Substring(d + 1).Trim().ToUpperInvariant() : "";
    }

    /// <summary>곡 메모 줄 (pmd_get_comment). 없으면 null.</summary>
    public string Comment(int line)
    {
        if (line < 0) return null;
        int at = get_memo(line + 1);
        if (at < 0 || D(at) == 0) return null;
        return MemoBytes(at);
    }

    /// <summary>fmpmd_init.</summary>
    public void Init()
    {
        BuildCmdTables();
        reset_opna();
        reset_timer();
        playing = true;
        int pcm = get_memo(-2);
        if (pcm >= 0)
        {
            PpzFile = filenamecopy(pcm);
            int c = pcm;
            while (D(c) != 0 && D(c) != ',') c++;
            if (D(c) == ',') PpzFile2 = filenamecopy(c + 1);
        }
        pcm = get_memo(-1);
        if (pcm >= 0) { PpsFile = filenamecopy(pcm); PpsExt = MemoExt(pcm); }
        pcm = get_memo(0);
        if (pcm >= 0) { PpcFile = filenamecopy(pcm); PcmExt = MemoExt(pcm); }
        pps_last_shot = 0;
        pps?.Stop();   // PMDWin silence (곡 시작)
        p86?.Stop();
        WorkPlaying = true;
    }

    private const int PPC_HEADER_SIZE = 30 + 2 + 4 * 256;

    /// <summary>pmd_ppc_load — PPC (PMD ADPCM 음색 묶음)를 OPNA ADPCM RAM에.</summary>
    public bool PpcLoad(byte[] data)
    {
        if (data.Length < PPC_HEADER_SIZE) return false;
        const string header = "ADPCM DATA for  PMD ver.4.4-  ";
        for (int i = 0; i < 30; i++) if (data[i] != (byte)header[i]) return false;
        for (int i = 0; i < 256; i++)
        {
            adpcm_addr[i, 0] = (ushort)(data[32 + 4 * i] | data[33 + 4 * i] << 8);
            adpcm_addr[i, 1] = (ushort)(data[34 + 4 * i] | data[35 + 4 * i] << 8);
        }
        Wr(0x100, 0x01);
        Wr(0x110, 0x13);
        Wr(0x110, 0x80);
        Wr(0x100, 0x60);
        Wr(0x101, 0x02);
        Wr(0x102, 0x00);
        Wr(0x103, 0x00);
        Wr(0x104, 0xff);
        Wr(0x105, 0xff);
        Wr(0x10c, 0xff);
        Wr(0x10d, 0xff);
        for (int i = 0; i < 0x4c0; i++) Wr(0x108, 0);
        for (int i = PPC_HEADER_SIZE; i < data.Length; i++) Wr(0x108, data[i]);
        Wr(0x110, 0x0c);
        Wr(0x100, 0x01);
        return true;
    }
}
