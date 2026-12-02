using System;
using System.Text;

namespace AdlibComposer.Formats.Fmp;

// fmdriver_fmp.c 옮김 (4) — 명령 해석 주 루프 · 리듬 · 타이머 B 처리 · 초기화 · 불러오기 · PVI.
internal sealed partial class FmpDriver
{
    private void part_cmd(FmpPart part)
    {
        if (part.sync > 1) return;
        if (part.sync == 1)
        {
            if (part.keyon_delay_cnt != 0 && --part.keyon_delay_cnt == 0) keyon_pre(part);
            if (!part.st_tie && !part.st_rest && part.tonelen_cnt != 0 && part.tonelen_cnt == part.gate_cmp) keyoff_q(part);
            if (part.st_pitchbend) pit(part);
            if (part.pz_pit_on) pit_pdzf(part);
            if (--part.tonelen_cnt != 0) return;
            if (!part.st_tie)
            {
                keyoff(part);
                part.st_pitchbend = false;
                part.pz_pit_on = false;
            }
            else
            {
                part.st_slur = false;
                part.st_tie = false;
                part.st_tie_cont = true;
            }
        }
        part.sync = 1;
        for (int guard = 0; guard < 100000; guard++)
        {
            byte cmd = cmdload(part);
            byte len;
            if ((cmd & 0x80) == 0)
            {
                if (cmd >= 0x62)
                {
                    if (!cmd_exec(part, cmd)) return;
                    continue;
                }
                len = cmdload(part);
            }
            else
            {
                cmd &= 0x7f;
                if (cmd >= 0x62)
                {
                    if (!cmd_exec2(part, cmd | 0x80)) return;
                    continue;
                }
                len = part.default_len;
            }
            part.tonelen_cnt = len;
            part.tonelen = len;
            if (cmd == 0x61)
            {
                part.st_tie = false;
                part.st_pitchbend = false;
                part.pz_pit_on = false;
                part.st_tie_cont = false;
                part.st_rest = true;
                keyoff(part);
                return;
            }
            cmd = (byte)(cmd + part.note_diff);
            part.st_rest = false;
            part.keyon_delay_cnt = part.keyon_delay;
            if (part.keyon_delay == 0) keyon_pre(part);
            if (!part.st_tie_cont || cmd != part.prev_note)
            {
                part.st_lfo_sync = true;
                part.st_tie_cont = false;
                if (part.st_slur) keyoff(part);
            }
            part.prev_note = cmd;
            part.pz_prev_note = cmd;
            return;
        }
    }

    private void pan_vol_rhythm(int p) { Wr(0x18 + p, rh_pans[p] | rh_volumes[p]); }

    private void part_cmd_rhythm()
    {
        var part = rh_part;
        if (rh_sync > 1) return;
        if (rh_sync == 1 && --rh_len_cnt != 0) return;
        for (int guard = 0; guard < 100000; guard++)
        {
            rh_sync = 1;
            byte cmd = cmdload_rhythm(part);
            if ((cmd & 0x80) != 0)
            {
                if ((cmd & 0x40) != 0) { rh_tl_volume = (byte)(cmd & 0x3f); Wr(0x11, rh_tl_volume); }
                else if ((cmd & 0x20) != 0)
                {
                    rh_pans[cmd & 0x07] = (byte)((cmd & 0x18) << 3);
                    pan_vol_rhythm(cmd & 0x7);
                }
                else if (cmd == 0x90) rh_default_len = cmdload(part);
                else if (cmd == 0x91) cmd64_loop(part);
                else if (cmd == 0x92) cmd65_loopend(part);
                else if (cmd == 0x93) { if (!cmd74_loop(part)) return; }
                else if (cmd == 0x94) { if (rh_tl_volume < 0x3f) { rh_tl_volume++; Wr(0x11, rh_tl_volume); } }
                else if (cmd == 0x95) { if (rh_tl_volume != 0) { rh_tl_volume--; Wr(0x11, rh_tl_volume); } }
                else
                {
                    switch (cmd & 0xf8)
                    {
                        case 0x88:
                            {
                                byte vol = (byte)(rh_volumes[cmd & 0x7] + 1);
                                if ((vol & 0xe0) != 0) vol = 0x1f;
                                rh_volumes[cmd & 0x7] = vol;
                                pan_vol_rhythm(cmd & 0x7);
                                break;
                            }
                        case 0x98:
                            {
                                byte vol = (byte)(rh_volumes[cmd & 0x7] - 1);
                                if ((vol & 0xe0) != 0) vol = 0;
                                rh_volumes[cmd & 0x7] = vol;
                                pan_vol_rhythm(cmd & 0x7);
                                break;
                            }
                        default:
                            rh_volumes[cmd & 0x7] = cmdload(part);
                            pan_vol_rhythm(cmd & 0x7);
                            break;
                    }
                }
            }
            else
            {
                Wr(0x10, cmd & rh_mask);
                if (pdzf_mode == 2)
                {
                    int pdzf_keyon = cmd & 0x3f & rh_mask;
                    int p;
                    bool do_keyon = false;
                    for (p = 0; p < 6; p++)
                        if ((pdzf_keyon & (1 << p)) != 0 && rh_pans[p] == 0 && pdzf_rh_enabled[p & 1]) { do_keyon = true; break; }
                    if (do_keyon && ppz8 != null)
                    {
                        int volume = rh_volumes[p] & 0x0f;
                        int voice = pdzf_rh_voice[p & 1, (rh_volumes[p] & 0x10) >> 4];
                        int pan = (byte)(pdzf_rh_pan[p & 1] + 5);
                        uint freq = ppz8_note_freq(pdzf_rh_note[p & 1]);
                        pdzf_rhythm_current_note = pdzf_rh_note[p & 1];
                        ppz8.ChannelPlay(6, voice);
                        ppz8.ChannelVolume(6, volume);
                        ppz8.ChannelPan(6, pan);
                        ppz8.ChannelFreq(6, freq);
                    }
                }
                rh_len_cnt = (cmd & 0x40) != 0 ? rh_default_len : cmdload(part);
                return;
            }
        }
    }

    private void pdzf_freq_update(FmpPart part)
    {
        uint newfreq = pdzf_extended_freq(part);
        if (newfreq != part.pz_lastfreq)
        {
            part.pz_lastfreq = newfreq;
            ppz8?.ChannelFreq(part.pz_ppz8_channel, newfreq);
        }
    }

    private void timerb_proc()
    {
        set_tempo();
        if (st_stopped) Playing = false;
        if (--clock_divider == 0) { total_clocks++; clock_divider = 10; }
        for (int p = 0; p < 6; p++)
        {
            var part = parts[PART_FM_1 + p];
            if (part.st_off) continue;
            part_cmd(part);
            part_fm(part);
        }
        {
            var part = parts[PART_ADPCM];
            if (!part.st_off) { part_cmd(part); part_adpcm(part); }
        }
        for (int p = 0; p < 3; p++)
        {
            var part = parts[PART_SSG_1 + p];
            if (part.st_off) continue;
            part_cmd(part);
            part_ssg(part);
            if (part.pz_mode == 2) pdzf_freq_update(part);
            if (part.pz_mode != 0 && part.lf_q) pdzf_env(part);
        }
        for (int p = 0; p < 3; p++)
        {
            var part = parts[PART_FM_EX1 + p];
            if (part.st_off) continue;
            part_cmd(part);
            if (part.st_off) continue;
            part_fm(part);
            if (part.pz_mode == 2) pdzf_freq_update(part);
            if (part.pz_mode != 0 && part.lf_q) pdzf_env(part);
        }
        if (!rh_status) part_cmd_rhythm();
    }

    private void init_parts()
    {
        byte deflen = (byte)(di_bar >> 2);
        for (int i = 0; i < 3; i++)
        {
            var fpart = parts[PART_FM_1 + i];
            var spart = parts[PART_SSG_1 + i];
            spart.default_len = deflen; fpart.default_len = deflen;
            spart.gate_cmp = 1; fpart.gate_cmp = 1;
            spart.gate_cnt = 8; fpart.gate_cnt = 8;
            spart.env.startvol = 0xff; spart.env.attack_rate = 0xff; spart.env.decay_rate = 0xff; spart.env.sustain_lv = 0xff; spart.env.release_rate = 0x0a;
            spart.envbak.startvol = 0xff; spart.envbak.attack_rate = 0xff; spart.envbak.decay_rate = 0xff; spart.envbak.sustain_lv = 0xff; spart.envbak.release_rate = 0x0a;
            fpart.current_vol = 0x1a; fpart.actual_vol = 0x1a;
            spart.current_vol = 0x0e;
        }
        for (int i = 0; i < 4; i++)
        {
            var part = parts[PART_FM_4 + i];
            part.default_len = deflen; part.gate_cmp = 1; part.gate_cnt = 8; part.current_vol = 0x1a; part.actual_vol = 0x1a;
        }
        {
            var part = parts[PART_ADPCM];
            part.default_len = deflen; part.gate_cmp = 1; part.gate_cnt = 8; part.current_vol = 0x1a; part.actual_vol = 0x1a;
        }
        for (int i = 0; i < 3; i++)
        {
            var part = parts[PART_FM_EX1 + i];
            part.default_len = deflen; part.gate_cmp = 1; part.gate_cnt = 8; part.current_vol = 0x1a; part.actual_vol = 0x1a;
            part.slot_mask = 0xff;
            part.pan_ams_pms = 0xc0;
        }
        rh_status = false;
        rh_len_cnt = 1;
        rh_default_len = deflen;
        rh_mask = 0x3f;
        rh_tl_volume = 0x3c;
        for (int i = 0; i < 6; i++) { rh_volumes[i] = 0x1c; rh_pans[i] = 0xc0; }
        Wr(0x11, rh_tl_volume);
        for (int i = 0; i < 6; i++) pan_vol_rhythm(i);
        {
            var part = parts[PART_ADPCM];
            part.current_vol = 0x80; part.actual_vol = 0x80; part.gate_cmp = 0;
            Wr(0x10b, 0x80);
            adpcm_pan(part, 0xc0);
        }
        timerb = 0xca;
        WorkTimerb = timerb;
        timerb_bak = 0xca;
        for (int i = 0; i < 6; i++) { parts[PART_FM_1 + i].current_ptr = partptr[DATA_FM_1 + i]; parts[PART_FM_1 + i].loop_ptr = loopptr[DATA_FM_1 + i]; }
        for (int i = 0; i < 3; i++) { parts[PART_SSG_1 + i].current_ptr = partptr[DATA_SSG_1 + i]; parts[PART_SSG_1 + i].loop_ptr = loopptr[DATA_SSG_1 + i]; }
        rh_part.current_ptr = partptr[DATA_RHYTHM];
        rh_part.loop_ptr = loopptr[DATA_RHYTHM];
        parts[PART_ADPCM].current_ptr = partptr[DATA_ADPCM];
        parts[PART_ADPCM].loop_ptr = loopptr[DATA_ADPCM];
        for (int i = 0; i < 3; i++) { parts[PART_FM_EX1 + i].current_ptr = partptr[DATA_FM_EX1 + i]; parts[PART_FM_EX1 + i].loop_ptr = loopptr[DATA_FM_EX1 + i]; }
        part_playing_bit = 0x07ff;
        part_loop_bit = 0x07ff;
        st_looped = false;
        st_stopped = false;
        total_clocks = 0;
        clock_divider = 10;
        fm_pdzf_mode_update(parts[PART_FM_EX1]);
        fm_pdzf_mode_update(parts[PART_FM_EX2]);
        fm_pdzf_mode_update(parts[PART_FM_EX3]);
        ssg_ppz8_pdzf_mode_update(parts[PART_SSG_1]);
        ssg_ppz8_pdzf_mode_update(parts[PART_SSG_2]);
        ssg_ppz8_pdzf_mode_update(parts[PART_SSG_3]);
    }

    private void struct_init()
    {
        ssg_mix = 0x38;
        Wr(0x07, ssg_mix);
        Wr(0x29, 0x83);
        Wr(0x10, 0xbf);
        Wr(0x100, 0x21);
        Wr(0x101, 0x02);
        adpcm_c1 = 0x02;
        fm_vol = unchecked((byte)-8);
        for (int i = 0; i < 3; i++) { parts[PART_SSG_1 + i].ty_ssg = true; parts[PART_SSG_1 + i].opna_keyon_out = (byte)i; parts[PART_SSG_1 + i].part_bit = (ushort)(0x40 << i); }
        byte[] outs = { 0, 1, 2, 4, 5, 6 };
        for (int i = 0; i < 6; i++) { parts[PART_FM_1 + i].ty_fm = true; parts[PART_FM_1 + i].opna_keyon_out = outs[i]; parts[PART_FM_1 + i].part_bit = (ushort)(1 << i); }
        parts[PART_FM_3].ty_fm_3 = true;
        parts[PART_ADPCM].ty_adpcm = true;
        parts[PART_ADPCM].part_bit = 0x400;
        for (int i = 0; i < 3; i++)
        {
            var p = parts[PART_FM_EX1 + i];
            p.ty_fm = true; p.ty_fm_3 = true; p.opna_keyon_out = 0x02; p.part_bit = (ushort)(0x0800 << i);
        }
        rh_part.ty_rhythm = true;
        rh_part.part_bit = 0x0200;
        Wr(0x27, 0x30);
        int[] pz = { PART_SSG_1, PART_SSG_2, PART_SSG_3, PART_FM_EX1, PART_FM_EX2, PART_FM_EX3 };
        for (int i = 0; i < 6; i++) { parts[pz[i]].pz_ppz8_channel = (byte)i; parts[pz[i]].pz_loopstart32 = uint.MaxValue; parts[pz[i]].pz_loopend32 = uint.MaxValue; }
        for (int i = 0; i < 8; i++) parts[PART_PPZ8_1 + i].st_off = true;
    }

    /// <summary>OPNA 인터럽트 (타이머 B가 넘쳤을 때 상태 bit1).</summary>
    public void Interrupt()
    {
        if ((opna.Status(false) & 0x02) != 0)
        {
            timerb_proc();
            if (Playing) { TimerbCnt++; TimerbCntLoop++; }
        }
    }

    public bool Looped { get { return st_looped; } }

    private void title(int offset)
    {
        int l = 0;
        var lines = new System.Collections.Generic.List<byte>[3] { new(), new(), new() };
        for (int si = 0; ; si++)
        {
            if (offset + si >= datalen) break;
            if (l < 3 && lines[l].Count >= 256) break;
            byte c = data[offset + si];
            if (l >= 3) { if (c != 0) pdzf_mode = 1; break; }
            if (c == '\r') continue;
            if (c == '\n') { l++; continue; }
            if (c == 0) break;
            lines[l].Add(c);
        }
        for (int i = 0; i < 3; i++) Comment[i] = KoreanText.ShiftJis.GetString(lines[i].ToArray());
    }

    private void check_pdzf()
    {
        for (int l = 0; l < 3; l++) if (Comment[l].Contains("using PDZF")) pdzf_mode = 2;
    }

    /// <summary>fmp_load: 머리말 판별 · 파트 위치. 자료는 재생 중 고쳐 쓰므로 복사본을 쓴다.</summary>
    public bool Load(byte[] src)
    {
        if (src.Length < 4 || src.Length > 0xffff) return false;
        data = (byte[])src.Clone();
        datalen = (ushort)data.Length;
        int offset = Read16(0);
        if (offset + 4 > datalen) return false;
        byte dataflags;
        bool pviname_valid;
        void Ptrs(int[] partAt, int[] loopAt)
        {
            for (int i = 0; i < DATA_NUM; i++)
            {
                partptr[i] = partAt[i] < 0 ? (ushort)0xffff : (ushort)Read16(partAt[i]);
                loopptr[i] = loopAt[i] < 0 ? (ushort)0xffff : (ushort)Read16(loopAt[i]);
            }
        }
        if (data[offset] == 'F' && data[offset + 1] == 'M' && data[offset + 2] == 'C')
        {
            byte dataver = data[offset + 3];
            data_version = (byte)(dataver & 0x0f);
            if (dataver <= 0x29)
            {
                if (datalen < 0x1a + 2) return false;
                Ptrs(new[] { 0x02, 0x04, 0x06, -1, -1, -1, 0x08, 0x0a, 0x0c, -1, -1, -1, -1, -1 },
                     new[] { 0x0e, 0x10, 0x12, -1, -1, -1, 0x14, 0x16, 0x18, -1, -1, -1, -1, -1 });
                di_bar = data[0x1a]; dataflags = data[0x1b];
                adpcmptr = 0xffff; fmtoneptr = 0x1c; pviname_valid = false;
            }
            else if (dataver <= 0x49)
            {
                if (datalen < 0x2e + 4) return false;
                Ptrs(new[] { 0x02, 0x04, 0x06, 0x08, 0x0a, 0x0c, 0x0e, 0x10, 0x12, 0x14, 0x16, -1, -1, -1 },
                     new[] { 0x18, 0x1a, 0x1c, 0x1e, 0x20, 0x22, 0x24, 0x26, 0x28, 0x2a, 0x2c, -1, -1, -1 });
                di_bar = data[0x2e]; dataflags = data[0x2f];
                adpcmptr = (ushort)Read16(0x30); fmtoneptr = 0x32; pviname_valid = true;
            }
            else if (dataver <= 0x69)
            {
                if (datalen < 0x5e + 4) return false;
                Ptrs(new[] { 0x02, 0x04, 0x06, 0x08, 0x0a, 0x0c, 0x0e, 0x10, 0x12, 0x14, 0x16, 0x18, 0x1a, 0x1c },
                     new[] { 0x30, 0x32, 0x34, 0x36, 0x38, 0x3a, 0x3c, 0x3e, 0x40, 0x42, 0x44, 0x46, 0x48, 0x4a });
                di_bar = data[0x5e]; dataflags = data[0x5f];
                adpcmptr = (ushort)Read16(0x60); fmtoneptr = 0x66; pviname_valid = true;
            }
            else return false;
        }
        else if (data[offset] == 'E' && data[offset + 1] == 'L' && data[offset + 2] == 'F')
        {
            if (datalen < 0x2a + 2) return false;
            data_version = 0x07;
            Ptrs(new[] { 0x02, 0x04, 0x06, 0x08, 0x0a, 0x0c, 0x0e, 0x10, 0x12, 0x14, -1, -1, -1, -1 },
                 new[] { 0x16, 0x18, 0x1a, 0x1c, 0x1e, 0x20, 0x22, 0x24, 0x26, 0x28, -1, -1, -1, -1 });
            di_bar = data[0x2a]; dataflags = data[0x2b];
            adpcmptr = 0xffff; fmtoneptr = 0x2e; pviname_valid = false;
        }
        else return false;
        di_q = (dataflags & 0x01) != 0;
        di_ppz = (dataflags & 0x02) != 0;
        di_lfo_octave_fix = (dataflags & 0x04) != 0;
        {
            int ptr = (ushort)(Read16(0) - 2);
            ssgtoneptr = ptr + 2 > datalen ? (ushort)0xffff : (ushort)Read16(ptr);
        }
        int pcmptr = (ushort)(Read16(0) - 0x12);
        if (pcmptr <= datalen && pcmptr + 16 < datalen)
        {
            if (pviname_valid) PviName = CName(pcmptr + 8);
            if (pviname_valid && di_ppz) PpzName = CName(pcmptr);
        }
        bar_tickcnt = di_bar;
        return true;
    }

    private string CName(int at)
    {
        int n = 0;
        while (n < 8 && data[at + n] != 0) n++;
        return Encoding.ASCII.GetString(data, at, n).Trim();
    }

    /// <summary>fmp_init.</summary>
    public void Init()
    {
        title(Read16(0) + 4);
        check_pdzf();
        struct_init();
        init_parts();
        set_tempo();
        Playing = true;
    }

    /// <summary>PVI (FMP ADPCM 음색 묶음)를 OPNA ADPCM RAM에.</summary>
    public bool AdpcmLoad(byte[] pvi)
    {
        if (pvi.Length < 0x210 || pvi.Length > 0x210 + (1 << 18)) return false;
        adpcm_deltat = (ushort)(pvi[8] | pvi[9] << 8);
        for (int i = 0; i < 0x80; i++)
        {
            adpcm_startaddr[i] = (ushort)(pvi[0x10 + i * 4] | pvi[0x11 + i * 4] << 8);
            adpcm_endaddr[i] = (ushort)(pvi[0x12 + i * 4] | pvi[0x13 + i * 4] << 8);
        }
        Wr(0x100, 0x01);
        Wr(0x110, 0x13);
        Wr(0x110, 0x80);
        Wr(0x100, 0x60);
        Wr(0x101, adpcm_c1);
        Wr(0x102, 0x00);
        Wr(0x103, 0x00);
        Wr(0x104, 0xff);
        Wr(0x105, 0xff);
        Wr(0x10c, 0xff);
        Wr(0x10d, 0xff);
        for (int i = 0x210; i < pvi.Length; i++) Wr(0x108, pvi[i]);
        Wr(0x110, 0x0c);
        Wr(0x100, 0x01);
        return true;
    }
}
