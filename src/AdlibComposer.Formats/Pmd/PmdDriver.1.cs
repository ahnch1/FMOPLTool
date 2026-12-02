using System;
using AdlibComposer.Formats.Fmp;

namespace AdlibComposer.Formats.Pmd;

// fmdriver_pmd.c 옮김 (1) — 상태 · 초기화 · 템포 · LFO 기본.
internal sealed partial class PmdDriver
{
    public const int PART_FM_1 = 0, PART_FM_2 = 1, PART_FM_3 = 2, PART_FM_4 = 3, PART_FM_5 = 4, PART_FM_6 = 5, PART_SSG_1 = 6, PART_SSG_2 = 7, PART_SSG_3 = 8,
        PART_ADPCM = 9, PART_RHYTHM = 10, PART_FM_3B = 11, PART_FM_3C = 12, PART_FM_3D = 13, PART_PPZ_1 = 14, PART_PPZ_8 = 21, PART_FM_EFF = 22, PART_NUM = 23;
    private const int SSG_ENV_STATE_OLD_AL = 0, SSG_ENV_STATE_OLD_SR = 1, SSG_ENV_STATE_OLD_RR = 2, SSG_ENV_STATE_OLD_OFF = 3, SSG_ENV_STATE_OLD_NEW = 0xff;
    private const int SSG_ENV_STATE_NEW_OFF = 0, SSG_ENV_STATE_NEW_AR = 1, SSG_ENV_STATE_NEW_DR = 2, SSG_ENV_STATE_NEW_SR = 3, SSG_ENV_STATE_NEW_RR = 4;
    private const int SSG_ENV_PARAM_NEW_AR = 0, SSG_ENV_PARAM_NEW_DR = 1, SSG_ENV_PARAM_NEW_SR = 2, SSG_ENV_PARAM_NEW_RR = 3;
    private const int SSG_ENV_PARAM_OLD_AL = 0, SSG_ENV_PARAM_OLD_AD = 1, SSG_ENV_PARAM_OLD_SR = 2, SSG_ENV_PARAM_OLD_RR = 3;
    private const int LFO_WF_TRIANGLE1 = 0, LFO_WF_SAWTOOTH = 1, LFO_WF_SQUARE = 2, LFO_WF_RANDOM = 3, LFO_WF_TRIANGLE2 = 4, LFO_WF_TRIANGLE3 = 5, LFO_WF_ONESHOT = 6;

    // ---- fmdriver_work
    private readonly IOpnaBus opna;
    private readonly IPpz8 ppz8;
    public byte WorkTimerb;
    public byte WorkLoopCnt;         // fmdriver_work.loop_cnt (uint8)
    public uint TimerbCnt, TimerbCntLoop;
    public bool WorkPlaying;

    // ---- driver_pmd
    // 원본 구조체 그대로 옮긴 칸 가운데 일부는 원본에서 바깥 (상주 옵션 /M /V · 멈춤 · 효과음 끄기 · FM 효과음 등)이 정하거나 원본도 읽지 않는다
    // → 여기서는 늘 기본값. 원본과 줄마다 맞추고 나중에 옵션을 열 자리로 남기므로 "쓰지 않음" 경고만 끈다.
#pragma warning disable CS0649, CS0414
    private byte[] buf;              // buf[0] = data[-1] (OPM 깃발), data[i] = buf[i + 1]
    private ushort datalen;
    private int ssgeff_ptr_idx; private PmdSsgEffData[] ssgeff_seq;
    private ushort ssgeff_tonefreq;
    private short ssgeff_tonefreq_add;
    private byte ssgeff_wait, ssgeff_noisefreq;
    private sbyte ssgeff_noisefreq_add;
    private byte ssgeff_noisefreq_cnt_set, ssgeff_noisefreq_cnt, ssgeff_priority, ssgeff_num;
    private bool ssgeff_internal;
    private ushort rand;
    private byte proc_ch;
    private bool no_keyoff, volume_saved, opna_a1;
    private readonly byte[] fm_slotkey = new byte[6];
    private readonly PmdLoopFlags loop = new PmdLoopFlags();
    private bool ppsdrv_enabled;
    private ushort adpcm_start_loop, adpcm_stop_loop, adpcm_release;
    private byte timera_cnt_b;
    private bool fm3ex_force;
    private byte fm3ex_needed, fm3ex_fb_alg;
    private bool tonemask_fb_alg;
    private readonly PmdLfoFlags lfoprocf = new PmdLfoFlags(), lfoprocf_b = new PmdLfoFlags();
    private ushort tone_ptr, r_offset, r_ptr;
    private byte opnarhythm_mask, fm_voldown, ssg_voldown, adpcm_voldown, opnarhythm_voldown;
    private bool tone_included, opm_flag;
    private byte status1, status2, timerb, fadeout_speed, fadeout_vol, timerb_bak, meas_len, tick_cnt, timera_cnt;
    private bool ssgeff_disabled;
    private byte ssg_noise_freq, ssg_noise_freq_wrote;
    private bool fmeff_playing;
    private ushort adpcm_start, adpcm_stop;
    private byte opnarhythm;
    private readonly byte[] opnarhythm_ilpan = new byte[6];
    private byte opnarhythm_tl;
    private ushort ssgrhythm;
    private bool playing, paused, ssgrhythm_opna, adpcm_disabled;
    private readonly short[] fm3ex_det = new short[4];
    private byte timerb_wrote;
    private bool faded_out, pcm86_vol_spb;
    private ushort meas_cnt;
    private byte opna_last22, tempo, tempo_bak;
    private byte fm_voldown_orig, ssg_voldown_orig, adpcm_voldown_orig, opnarhythm_voldown_orig;
    private bool pcm86_vol_spb_orig;
    private readonly byte[] opnarhythm_shot_inc = new byte[6], opnarhythm_dump_inc = new byte[6];
    private byte fm3ex_mode, ppz8_voldown, ppz8_voldown_orig;
    private readonly PmdPart[] parts = new PmdPart[PART_NUM];
    private readonly ushort[,] adpcm_addr = new ushort[256, 2];
    private bool ssgeff_tone_mix, ssgeff_noise_mix, ssgeff_on;
#pragma warning restore CS0649, CS0414
    public string PpzFile = "", PpzFile2 = "", PpsFile = "", PpcFile = "", PcmExt = "", PpsExt = "";

    public PmdDriver(IOpnaBus opna, IPpz8 ppz8)
    {
        this.opna = opna;
        this.ppz8 = ppz8;
        for (int i = 0; i < PART_NUM; i++) parts[i] = new PmdPart();
    }

    private static sbyte U8s8(int v) { return (sbyte)(byte)v; }
    private static short U16s16(int v) { return (short)(ushort)v; }
    private byte D(int i) { int a = i + 1; return a >= 0 && a < buf.Length ? buf[a] : (byte)0; }
    private void DW(int i, int v) { int a = i + 1; if (a >= 0 && a < buf.Length) buf[a] = (byte)v; }
    private int Read16(int i) { return D(i) | D(i + 1) << 8; }
    private void Wr(int addr, int val) { opna.Write(addr, val & 0xff); }
    private int Rd(int addr) { return opna.Read(addr); }

    private void reg_write(int addr, int data) { Wr((addr & 0xff) | (opna_a1 ? 0x100 : 0), data); }
    private void opna_a1_on() { opna_a1 = true; }
    private void opna_a1_off() { opna_a1 = false; }
    private byte opna_read_ssgout() { return (byte)Rd(0x07); }

    private void reset_state()
    {
        fadeout_vol = 0;
        fadeout_speed = 0;
        faded_out = false;
        foreach (var p in parts) { p.actual_note = 0xff; p.curr_note = 0xff; }
        for (int i = PART_PPZ_1; i <= PART_PPZ_8; i++) parts[i].loop.ended = true;
        for (int i = PART_FM_3B; i <= PART_FM_3D; i++) parts[i].loop.ended = true;
        no_keyoff = false;
        status1 = 0; status2 = 0;
        meas_cnt = 0; tick_cnt = 0; timera_cnt = 0; timera_cnt_b = 0;
        for (int i = 0; i < 6; i++) fm_slotkey[i] = 0;
        fm3ex_fb_alg = 0;
        tonemask_fb_alg = false;
        adpcm_start = 0; adpcm_stop = 0; adpcm_release = 0x8000;
        ssgrhythm = 0; opnarhythm = 0; rand = 0;
        fm3ex_force = false;
        for (int s = 0; s < 4; s++) fm3ex_det[s] = 0;
        fm3ex_needed = 0;
        fm3ex_mode = 0x3f;
        opna_a1 = false;
        meas_len = 96;
        fm_voldown = fm_voldown_orig;
        ssg_voldown = ssg_voldown_orig;
        adpcm_voldown = adpcm_voldown_orig;
        ppz8_voldown = ppz8_voldown_orig;
        opnarhythm_voldown = opnarhythm_voldown_orig;
        pcm86_vol_spb = pcm86_vol_spb_orig;
    }

    private bool data_init()
    {
        if (buf[0] > 1) return false;
        opm_flag = buf[0] != 0;
        if (datalen < 0x18) return false;
        if (D(0) != 0x18)
        {
            if (datalen < 0x18 + 2) return false;
            tone_ptr = (ushort)Read16(0x18);
            tone_included = true;
        }
        else tone_included = false;
        for (int pi = 0; pi <= PART_RHYTHM; pi++)
        {
            var p = parts[pi];
            p.ptr = (ushort)Read16(pi * 2);
            if (datalen < p.ptr + 1) return false;
            p.len_cnt = 1;
            p.ks_off = true;
            p.ks_off_mask = true;
            p.md_cnt = 0xff; p.md_cnt_set = 0xff; p.md_cnt_b = 0xff; p.md_cnt_set_b = 0xff;
            p.actual_note = 0xff;
            p.curr_note = 0xff;
            if (pi <= PART_FM_6) { p.vol = 108; p.pan = 0xc0; p.fm_slotmask = 0xf0; p.fm_tone_slotmask = 0xff; }
            else if (pi <= PART_SSG_3) { p.vol = 8; p.ssg_mix = 0x07; p.ssg_env_state_old = SSG_ENV_STATE_OLD_OFF; }
            else if (pi == PART_ADPCM) { p.vol = 128; p.pan = 0xc0; }
            else if (pi == PART_RHYTHM) p.vol = 15;
        }
        r_offset = (ushort)Read16(0x16);
        r_ptr = 0;
        return true;
    }

    private void reset_opna()
    {
        Wr(0x29, 0x83);
        ssg_noise_freq = 0;
        if (ssgeff_priority == 0) { Wr(0x06, 0x00); ssg_noise_freq_wrote = 0; }
        for (int a = 0; a < 2; a++)
        {
            if (a != 0) opna_a1_on(); else opna_a1_off();
            for (int c = 0; c < 3; c++) reg_write(0xb4 + c, 0xc0);
        }
        opna_a1_off();
        opna_last22 = 0x00;
        Wr(0x22, 0x00);
        for (int i = 0; i < 6; i++) opnarhythm_ilpan[i] = 0xcf;
        Wr(0x10, 0xff);
        if (opnarhythm_voldown != 0) opnarhythm_tl = (byte)((0xc0 * (0x100 - opnarhythm_voldown)) >> 10);
        else opnarhythm_tl = 0x30;
        Wr(0x11, opnarhythm_tl);
        if (!adpcm_disabled) { Wr(0x10c, 0xff); Wr(0x10d, 0xff); }
        if (ppz8 != null) for (int c = 0; c < 8; c++) ppz8.ChannelPan(c, 5);
    }

    private void calc_tempo()
    {
        byte tb = (byte)(0x100 - timerb);
        int t = 0xff;
        if (tb != 0)
        {
            t = 0x112c / tb;
            if (((0x112c % tb) & 0x80) != 0) t++;
            if (t > 0xff) t = 0xff;
        }
        tempo = (byte)t;
        tempo_bak = (byte)t;
    }

    private void calc_tempo_rev()
    {
        byte t = tempo;
        int tb = 0;
        if (t != 0)
        {
            tb = 0x112c / t;
            tb = 0x100 - tb;
            if (((0x112c % t) & 0x80) != 0) tb--;
            if (tb < 0) tb = 0;
        }
        timerb = (byte)tb;
        timerb_bak = (byte)tb;
    }

    private void timerb_write()
    {
        timerb_wrote = timerb;
        Wr(0x26, timerb);
    }

    private void reset_timer()
    {
        timerb = 200;
        WorkTimerb = timerb;
        timerb_bak = timerb;
        calc_tempo();
        timerb_write();
        Wr(0x25, 0x00);
        Wr(0x24, 0x00);
        Wr(0x27, 0x3f);
        tick_cnt = 0;
        meas_cnt = 0;
        meas_len = 96;
    }

    private static void part_off_ssg(PmdPart part)
    {
        if (part.actual_note == 0xff) return;
        if (part.ssg_env_state_old == SSG_ENV_STATE_OLD_NEW) part.ssg_env_state_new = SSG_ENV_STATE_NEW_RR;
        else part.ssg_env_state_old = SSG_ENV_STATE_OLD_RR;
    }

    private static void lfo_reset(PmdPart part)
    {
        part.lfo_diff = 0;
        part.lfo.CopyFrom(part.lfo_set);
        part.md_cnt = part.md_cnt_set;
        if (part.lfo_waveform == LFO_WF_SQUARE || part.lfo_waveform == LFO_WF_RANDOM) part.lfo.speed = 1;
        else part.lfo.speed++;
    }

    private void opnarhythm_tl_write(int vol)
    {
        byte outvol = fadeout_vol;
        if (outvol != 0) outvol = (byte)(((ushort)(vol & 0xff) * (0x100 - outvol)) >> 8);
        Wr(0x11, outvol);
    }

    private byte cmdload(PmdPart part)
    {
        if (part.ptr == 0 || datalen < part.ptr + 1) { part.ptr = 0; return 0x80; }
        return D(part.ptr++);
    }

    private static void part_md_tick(PmdPart part)
    {
        if (--part.md_speed != 0) return;
        part.md_speed = part.md_speed_set;
        if (part.md_cnt == 0) return;
        if ((part.md_cnt & 0x80) == 0) part.md_cnt--;
        byte step = part.lfo.step;
        if ((step & 0x80) != 0)
        {
            step = (byte)-step;
            step = (byte)(step + part.md_depth);
            if ((step & 0x80) != 0)
            {
                step = 0;
                if ((part.md_depth & 0x80) != 0) step = 0x81;
            }
            else step = (byte)-step;
        }
        else
        {
            step = (byte)(step + part.md_depth);
            if ((step & 0x80) != 0)
            {
                step = 0;
                if ((part.md_depth & 0x80) != 0) step = 0x7f;
            }
        }
        part.lfo.step = step;
    }

    private ushort pmd_rand(int range)
    {
        ushort r = (ushort)(rand * 0x103u);
        r = (ushort)(r + 3);
        r &= 0x7fff;
        rand = r;
        uint mul = (uint)r * (ushort)range;
        return (ushort)(mul / 0x7fffu);
    }

    private void lfo_tick_waveform(PmdPart part)
    {
        if (part.lfo.speed != 1)
        {
            if (part.lfo.speed != 0xff) part.lfo.speed--;
            return;
        }
        part.lfo.speed = part.lfo_set.speed;
        switch (part.lfo_waveform)
        {
            case LFO_WF_TRIANGLE1:
            case LFO_WF_TRIANGLE2:
            case LFO_WF_TRIANGLE3:
                {
                    short deptha = U8s8(part.lfo.step);
                    if (part.lfo_waveform == LFO_WF_TRIANGLE3) deptha = (short)(deptha * (deptha > 0 ? deptha : -deptha));
                    part.lfo_diff = U16s16((ushort)part.lfo_diff + (ushort)deptha);
                    if (part.lfo_diff == 0) part_md_tick(part);
                    if (part.lfo.times != 0xff && --part.lfo.times == 0)
                    {
                        byte times = part.lfo_set.times;
                        if (part.lfo_waveform != LFO_WF_TRIANGLE2) times = (byte)(times * 2);
                        part.lfo.times = times;
                        part.lfo.step = (byte)-part.lfo.step;
                    }
                }
                break;
            case LFO_WF_SAWTOOTH:
                {
                    short deptha = U8s8(part.lfo.step);
                    part.lfo_diff = U16s16((ushort)part.lfo_diff + (ushort)deptha);
                    if (part.lfo.times != 0xff && --part.lfo.times == 0)
                    {
                        part.lfo_diff = (short)-part.lfo_diff;
                        part_md_tick(part);
                        part.lfo.times = (byte)(part.lfo_set.times * 2);
                    }
                }
                break;
            case LFO_WF_SQUARE:
                part.lfo_diff = (short)(U8s8(part.lfo.step) * U8s8(part.lfo.times));
                part_md_tick(part);
                part.lfo.step = (byte)-part.lfo.step;
                break;
            case LFO_WF_RANDOM:
                {
                    int deptha = U8s8(part.lfo.step);
                    if (deptha < 0) deptha = -deptha;
                    ushort range = (ushort)((uint)deptha * part.lfo.times);
                    ushort r = pmd_rand((ushort)(range * 2));
                    r = (ushort)(r - range);
                    part.lfo_diff = (short)r;
                    part_md_tick(part);
                }
                break;
            case LFO_WF_ONESHOT:
                if (part.lfo.times != 0)
                {
                    if (part.lfo.times != 0xff) part.lfo.times--;
                    part.lfo_diff = U16s16((ushort)part.lfo_diff + (ushort)U8s8(part.lfo.step));
                }
                break;
        }
    }

    private bool lfo_tick(PmdPart part)
    {
        if (part.lfo.delay != 0) { part.lfo.delay--; return false; }
        short prev = part.lfo_diff;
        if (part.flagext.lfo)
        {
            byte cnt = (byte)(timera_cnt - timera_cnt_b);
            for (int i = 0; i < cnt; i++) lfo_tick_waveform(part);
        }
        else lfo_tick_waveform(part);
        return part.lfo_diff != prev;
    }
}
