// PMDWin (C60) — pmdmini (pmdxmms, AGAWA Koji · BouKiCHi) 판, GPL 2.0 (_incoming/pmdmini-master/inherits/COPYING). PMD 원작 M.Kajihara.
using System;

namespace AdlibComposer.Formats.Pmd;

// PMD86 (86 PCM = P86) 경로 — 98fmplayer에는 없어 PMDWin (pmdmini, C60) pmdwin.cpp의 pcm86main · keyon8 · otodasi8 · volset8 · fnumset8 ·
// keyoff8 · commands8 · pcmrepeat_set8 · panset8(_ex) · comat8 · pcm_mml_part_mask8을 옮김. 나머지 (LFO · 엔벨로프 · 게이트 · 되풀이 · 명령)는
// 이 드라이버 (fmdriver_pmd.c)의 ADPCM 파트와 같은 것을 씀. 곡의 PCM 파일이 P86이면 ADPCM 파트 (J)가 이 경로로 (PMDWin open_work.use_p86).
internal sealed partial class PmdDriver
{
    private IP86 p86;
    private Action<PmdPart>[] cmd_table_p86;

    /// <summary>J 파트를 86 PCM (P86)으로 (PMDWin use_p86).</summary>
    public bool UseP86;

    public void AttachP86(IP86 drv) { p86 = drv; }

    /// <summary>시험용: 타이머 B 처리마다 "i" (PMDWin 기준 프로그램 기록과 맞춤).</summary>
    public System.Text.StringBuilder TickTrace;

    // PMDWin table.cpp p86_tune_data — 위 바이트: 원래 표본 속도 번호 (<< 21), 아래 21bit = 음정. 96음 (o1c~o8b) + 원본 표 끝의 5개.
    private static readonly uint[] p86_tune_data =
    {
        0xff002ab7u, 0xff002d41u, 0xff002ff2u, 0xff0032cbu, 0xff0035d1u, 0xff003904u, 0xff003c68u, 0xff003fffu,
        0xff0043ceu, 0xff0047d6u, 0xff004c1bu, 0xff0050a2u, 0xff00556eu, 0xff005a82u, 0xff005fe4u, 0xff006597u,
        0xff006ba2u, 0xff007209u, 0xff0078d0u, 0xff007fffu, 0xff00879cu, 0xff008facu, 0xff009837u, 0xff00a145u,
        0xff00aadcu, 0xff00b504u, 0xff00bfc8u, 0xff00cb2fu, 0xff00d744u, 0xff00e412u, 0xff00f1a1u, 0xff010000u,
        0xff20cb6bu, 0xff20d783u, 0xff20e454u, 0xff20f1e7u, 0xff40aadcu, 0xff40b504u, 0xff40bfc8u, 0xff40cb2fu,
        0xff40d744u, 0xff40e412u, 0xff40f1a1u, 0xff410000u, 0xff60cb6bu, 0xff60d783u, 0xff60e454u, 0xff60f1e7u,
        0xff80aadcu, 0xff80b504u, 0xff80bfc8u, 0xff80cb2fu, 0xff80d744u, 0xff80e412u, 0xff80f1a1u, 0xff810000u,
        0xffa0cb6bu, 0xffa0d783u, 0xffa0e454u, 0xffa0f1e7u, 0xffc0aadcu, 0xffc0b504u, 0xffc0bfc8u, 0xffc0cb2fu,
        0xffc0d744u, 0xffc0e412u, 0xffc0f1a1u, 0xffc10000u, 0xffe0cb6bu, 0xffe0d783u, 0xffe0e454u, 0xffe0f1e7u,
        0xffe1004au, 0xffe10f87u, 0xffe11facu, 0xffe130c7u, 0xffe142e7u, 0xffe1561cu, 0xffe16a72u, 0xffe18000u,
        0xffe196d6u, 0xffe1af06u, 0xffe1c8a8u, 0xffe1e3cfu, 0xffe20094u, 0xffe21f0eu, 0xffe23f59u, 0xffe2618fu,
        0xffe285ceu, 0xffe2ac38u, 0xffe2d4e5u, 0xffe30000u, 0xffe32dacu, 0xffe35e0du, 0xffe39150u, 0xffe3c79eu,
        0xff80463eu, 0xff407400u, 0xff11800cu, 0xff387606u, 0xff0d76a2u,
    };

    /// <summary>commands8 = ADPCM 명령 표에서 다른 칸만 바꿈.</summary>
    private void BuildCmdTableP86()
    {
        cmd_table_p86 = (Action<PmdPart>[])cmd_table_adpcm.Clone();
        cmd_table_p86[0xff ^ 0xff] = cmdff_tonenum_p86;
        cmd_table_p86[0xec ^ 0xff] = cmdec_pan_p86;
        cmd_table_p86[0xda ^ 0xff] = N(1);          // 포르타멘토 없음 (원본도 한 바이트만 건너뜀)
        cmd_table_p86[0xce ^ 0xff] = cmdce_p86_loop;
        cmd_table_p86[0xc3 ^ 0xff] = cmdc3_pan_ex_p86;
        cmd_table_p86[0xc0 ^ 0xff] = cmdc0_mml_mask_p86;
        cmd_table_p86[0xbf ^ 0xff] = N(4);          // 둘째 LFO 명령은 건너뜀
        cmd_table_p86[0xbe ^ 0xff] = N(1);
        cmd_table_p86[0xbd ^ 0xff] = N(2);
        cmd_table_p86[0xbc ^ 0xff] = N(1);
        cmd_table_p86[0xbb ^ 0xff] = N(1);
        cmd_table_p86[0xba ^ 0xff] = N(1);
        cmd_table_p86[0xb9 ^ 0xff] = N(1);
    }

    private static int Limit(int v, int max, int min) { return v > max ? max : v < min ? min : v; }

    // comat8
    private void cmdff_tonenum_p86(PmdPart part)
    {
        part.tonenum = cmdload(part);
        p86?.SetNeiro(part.tonenum);
    }

    // panset8: p0 역상 · p1 오른쪽 · p2 왼쪽 · p3 가운데
    private void cmdec_pan_p86(PmdPart part)
    {
        int flag, data = 0;
        switch (cmdload(part))
        {
            case 1: flag = 2; data = 1; break;
            case 2: flag = 1; break;
            case 3: flag = 3; break;
            default: flag = 3 | 4; break;
        }
        p86?.SetPan(flag, data);
    }

    // panset8_ex: px −128~127, 둘째 바이트 1이 아니면 역상
    private void cmdc3_pan_ex_p86(PmdPart part)
    {
        int pan = (sbyte)cmdload(part);
        int rev = cmdload(part);
        int flag, data;
        if (pan == 0) { flag = 3; data = 0; }
        else if (pan > 0) { flag = 2; data = 128 - pan; }
        else { flag = 1; data = 128 + pan; }
        if (rev != 1) flag |= 4;
        part.pan = (byte)pan;
        p86?.SetPan(flag, data);
    }

    // pcmrepeat_set8
    private void cmdce_p86_loop(PmdPart part)
    {
        int ls = (short)(cmdload(part) | cmdload(part) << 8);
        int le = (short)(cmdload(part) | cmdload(part) << 8);
        int rs = (short)(cmdload(part) | cmdload(part) << 8);
        p86?.SetLoop(ls, le, rs, pcm86_vol_spb);
    }

    // pcm_mml_part_mask8
    private void cmdc0_mml_mask_p86(PmdPart part)
    {
        byte d = cmdload(part);
        if (d >= 2) { cmdc0_extended(part, d); return; }
        if (d == 1)
        {
            part.mask_mml = false;
            bool masked = part_masked(part);
            part.mask_mml = true;
            if (!masked) p86?.Stop();
            part.proc_masked = true;
        }
        else
        {
            part.mask_mml = false;
            part.proc_masked = part_masked(part);
        }
    }

    // fnumset8
    private void note_freq_p86(PmdPart part, byte note)
    {
        int ah = note & 0x0f;
        if (ah == 0x0f)
        {
            part.actual_note = 0xff;
            if (!part.lfof.freq && !part.lfof_b.freq) part.p86_fnum = 0;
            return;
        }
        if (pcm86_vol_spb && note >= 0x65) note = (byte)((ah < 5 ? 0x60 : 0x50) | ah);   // o7e 넘으면 o6 · o7로
        part.actual_note = note;
        int bl = ((note & 0xf0) >> 4) * 12 + ah;
        part.p86_fnum = bl < p86_tune_data.Length ? p86_tune_data[bl] : 0;   // 원본은 표 밖을 읽음
    }

    // otodasi8
    private void p86_freq_out(PmdPart part)
    {
        uint fnum = part.p86_fnum;
        if (fnum == 0) return;
        int bl = (int)((fnum & 0x0e00000) >> 21);
        int cx = (int)(fnum & 0x01fffff);
        if (!pcm86_vol_spb && part.detune != 0) cx = Limit((cx >> 5) + part.detune, 65535, 1) << 5;
        p86?.SetOntei(bl, (uint)cx);
    }

    // volset8
    private void p86_vol_out(PmdPart part)
    {
        int al = part.volume_save != 0 ? part.volume_save : part.vol;
        al = ((256 - adpcm_voldown) * al) >> 8;
        if (fadeout_vol != 0) al = ((256 - fadeout_vol) * al) >> 8;
        if (al == 0) { Wr(0x10b, 0); return; }   // 원본도 OPNA ADPCM 음량을 씀 (86 음량은 그대로)
        if (part.ssg_env_state_old == SSG_ENV_STATE_OLD_NEW)
        {
            if (part.ssg_env_vol == 0) { Wr(0x10b, 0); return; }
            al = (((al * (part.ssg_env_vol + 1)) >> 3) + 1) >> 1;
        }
        else
        {
            int env = U8s8(part.ssg_env_vol);
            if (env < 0)
            {
                int ah = -env * 16;
                if (al < ah) { Wr(0x10b, 0); return; }
                al -= ah;
            }
            else
            {
                int ah = env * 16;
                al = al + ah > 255 ? 255 : al + ah;
            }
        }
        int dx = (part.lfof.vol ? part.lfo_diff : 0) + (part.lfof_b.vol ? part.lfo_diff_b : 0);
        al += dx;
        if (al > 255) al = 255; else if (al < 0) al = 0;
        al = pcm86_vol_spb ? (int)Math.Sqrt(al) : al >> 4;
        p86?.SetVol(al);
    }

    // keyon8
    private void part_p86_keyon(PmdPart part)
    {
        if (part.actual_note == 0xff) return;
        p86?.Play();
    }

    // keyoff8
    private void part_off_p86(PmdPart part)
    {
        p86?.Keyoff();
        if (part.ssg_env_state_old != SSG_ENV_STATE_OLD_NEW) { if (part.ssg_env_state_old != SSG_ENV_STATE_OLD_RR) part_off_ssg(part); }
        else if (part.ssg_env_state_new != SSG_ENV_STATE_NEW_RR) part_off_ssg(part);
    }

    private void part_p86_out(PmdPart part)
    {
        volume_save_check(part);
        p86_vol_out(part);
        p86_freq_out(part);
        if (part.ks_off) part_p86_keyon(part);
        part_out_common(part);
    }

    /// <summary>pcm86main 뒷부분: 음량 LFO (두 벌)와 엔벨로프만 — 음정 LFO · 포르타멘토 없음.</summary>
    private void part_proc_p86_lfoenv(PmdPart part)
    {
        bool volout;
        if (part.lfof.vol || part.lfof_b.vol)
        {
            bool sw = false;
            if (part.lfof.vol) { lfo_tick(part); sw = true; }   // 원본: 첫째 LFO는 값이 안 바뀌어도 음량을 다시 씀
            if (part.lfof_b.vol)
            {
                part_lfo_flip(part);
                if (lfo_tick(part)) sw = true;
                part_lfo_flip(part);
            }
            volout = ssg_env_proc(part) | sw | fadeout_speed != 0;
        }
        else volout = ssg_env_proc(part) | fadeout_speed != 0;
        if (volout) p86_vol_out(part);
        part_loop_check(part);
    }

    private void part_proc_p86(PmdPart part)
    {
        if (part.ptr == 0) return;
        if (!part_proc_head(part, part_off_p86, false, part_proc_p86_lfoenv)) return;
        for (int guard = 0; ; guard++)
        {
            if (guard > RUNAWAY) { runaway(part); return; }
            byte cmd = cmdload(part);
            if ((cmd & 0x80) != 0)
            {
                if (cmd != 0x80) part_cmd(cmd_table_p86, part, cmd);
                else if (part_end(part, part_proc_p86_lfoenv)) return;
            }
            else
            {
                if (part.proc_masked) part_proc_note_masked(part);
                else
                {
                    cmd = part_lfo_init_ssg(part, cmd);
                    cmd = part_note_transpose(part, cmd);
                    note_freq_p86(part, cmd);
                    part.len = part.len_cnt = cmdload(part);
                    part_calc_gate(part);
                    part_p86_out(part);
                }
                return;
            }
        }
    }
}
