// PMDWin (C60) — pmdmini (pmdxmms, AGAWA Koji · BouKiCHi) 판, GPL 2.0 (_incoming/pmdmini-master/inherits/COPYING). PMD 원작 M.Kajihara.
namespace AdlibComposer.Formats.Pmd;

// PPSDRV (SSG 드럼 → 4bit PCM) 경로 — 98fmplayer에는 TODO뿐이라 PMDWin (pmdmini) pmdwin.cpp의 rhythmon 뒷부분 · effgo · eff_main (PPS 갈래) ·
// effend · psgmain 첫머리 (SSG 3 강제 키 끄기)를 옮김. PPS 파일을 읽었을 때만 켬 (PMDWin은 setppsuse — pmdmini는 끈 채로 둠).
internal sealed partial class PmdDriver
{
    private IPps pps;
    private byte pps_last_shot;   // effwork.last_shot_data

    public void AttachPps(IPps drv) { pps = drv; }

    /// <summary>PPS 쓰기 (PMDWin pmdwork.ppsdrv_flag).</summary>
    public bool UsePps { get { return ppsdrv_enabled; } set { ppsdrv_enabled = value; } }

    /// <summary>rhythmon 뒷부분 (PPS): 켜진 비트마다 effgo. 원본처럼 effgo 뒤 비트를 밀 때 번호를 세지 않아, 둘째 소리부터 번호가 하나씩 덜 셈.</summary>
    private void pps_rhythm(PmdPart part)
    {
        int bx = ssgrhythm, al = 0;
        do
        {
            while ((bx & 1) == 0) { bx >>= 1; al++; }
            pps_effgo(part, al);
            bx >>= 1;
        } while (bx != 0);
    }

    // effgo (PPS 갈래)
    private void pps_effgo(PmdPart part, int al)
    {
        al |= 0x80;
        if (pps_last_shot == (byte)al) pps?.Stop(); else pps_last_shot = (byte)al;
        pps_eff_main(part, al, 3);
    }

    /// <summary>eff_main의 PPS 갈래. hosei bit0 = 음정 (detune 아래 8bit), bit1 = 음량 (파트 음량 0~15 · 페이드).</summary>
    private void pps_eff_main(PmdPart part, int al, int hosei)
    {
        if (ssgeff_disabled) return;
        if (ssgeff_priority >= 2) return;   // 보통 효과음이 울리는 중
        parts[PART_SSG_3].mask_effect = true;
        ssgeff_priority = 1;
        ssgeff_num = (byte)al;
        int bh = 0, bl = 15;
        if ((hosei & 1) != 0) bh = part.detune % 256;
        if ((hosei & 2) != 0)
        {
            if (part.vol < 15) bl = part.vol;
            if (fadeout_vol != 0) bl = (bl * (256 - fadeout_vol)) >> 8;
        }
        if (bl != 0)
        {
            bl ^= 0x0f;
            pps?.Play(al & 0x7f, bh, bl);
        }
    }

    // 리듬 (K) 파트의 음량 더하기 · 빼기 — PMDWin commandsr: 15를 넘거나 0 밑으로 가면 바꾸지 않음 (98fmplayer는 15 · 0에서 멈춤).
    // 리듬 파트 음량은 PPS 음량으로만 쓰이므로 PPS 기준 (PMDWin)을 따름.
    private void cmde3_vol_add_rhythm(PmdPart part)
    {
        int v = cmdload(part);
        if (part.vol + v < 16) part.vol = (byte)(part.vol + v);
    }

    private void cmde2_vol_sub_rhythm(PmdPart part)
    {
        int v = cmdload(part);
        if (part.vol - v >= 0) part.vol = (byte)(part.vol - v);
    }

    /// <summary>psgmain 첫머리: PPS를 쓰고 SSG 3이 리듬 소리 중이면 게이트에서 강제로 끔.</summary>
    private void pps_ssg3_keyoff(PmdPart part)
    {
        if (!ppsdrv_enabled || part != parts[PART_SSG_3] || ssgrhythm == 0) return;
        if ((byte)(part.len_cnt - 1) > part.gate) return;
        part_off_ssg(part);
        Wr(proc_ch + 8 - 1, 0);
        part.ks_off = true;
        part.ks_off_mask = true;
    }
}
