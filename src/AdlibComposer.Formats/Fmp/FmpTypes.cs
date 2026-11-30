using System;

namespace AdlibComposer.Formats.Fmp;

// 98fmplayer (modizer 안 libfmpmini — fmdriver_fmp.c · ppz8.c)를 옮김 (Fmp/* · Chips/Ppz8Chip).
// 98fmplayer — Copyright (c) 2016, Takamichi Horikawa. All rights reserved. BSD 2-Clause License (_incoming/98fmplayer-master/LICENSE):
// Redistribution and use in source and binary forms, with or without modification, are permitted provided that the following conditions are met:
// * Redistributions of source code must retain the above copyright notice, this list of conditions and the following disclaimer.
// * Redistributions in binary form must reproduce the above copyright notice, this list of conditions and the following disclaimer in the
//   documentation and/or other materials provided with the distribution.
// THIS SOFTWARE IS PROVIDED BY THE COPYRIGHT HOLDERS AND CONTRIBUTORS "AS IS" AND ANY EXPRESS OR IMPLIED WARRANTIES, INCLUDING, BUT NOT LIMITED TO,
// THE IMPLIED WARRANTIES OF MERCHANTABILITY AND FITNESS FOR A PARTICULAR PURPOSE ARE DISCLAIMED. IN NO EVENT SHALL THE COPYRIGHT HOLDER OR CONTRIBUTORS
// BE LIABLE FOR ANY DIRECT, INDIRECT, INCIDENTAL, SPECIAL, EXEMPLARY, OR CONSEQUENTIAL DAMAGES (INCLUDING, BUT NOT LIMITED TO, PROCUREMENT OF SUBSTITUTE
// GOODS OR SERVICES; LOSS OF USE, DATA, OR PROFITS; OR BUSINESS INTERRUPTION) HOWEVER CAUSED AND ON ANY THEORY OF LIABILITY, WHETHER IN CONTRACT,
// STRICT LIABILITY, OR TORT (INCLUDING NEGLIGENCE OR OTHERWISE) ARISING IN ANY WAY OUT OF THE USE OF THIS SOFTWARE, EVEN IF ADVISED OF THE POSSIBILITY
// OF SUCH DAMAGE.
// 원본 C 구조체의 union (fm / ssg / adpcm)은 겹치지 않는 별도 칸으로, 비트필드는 bool 칸으로 옮겼다.

/// <summary>드라이버가 쓰는 OPNA (레지스터 0x000~0x1FF · 상태 · 타이머).</summary>
public interface IOpnaBus
{
    void Write(int addr, int data);
    int Read(int addr);
    int Status(bool a1);
}

/// <summary>PPZ8 (소프트웨어 PCM 8채널) 호출 자리 — 없으면 null (원본 ppz8_functbl과 같음).</summary>
public interface IPpz8
{
    void ChannelPlay(int ch, int bufnum);
    void ChannelStop(int ch);
    void ChannelVolume(int ch, int vol);
    void ChannelFreq(int ch, uint freq);
    void ChannelLoopVoice(int ch, int voice);
    void ChannelLoopOffset(int ch, uint start, uint end);
    void ChannelPan(int ch, int pan);
    void TotalVolume(int vol);
    uint VoiceLength(int voice);
}

internal sealed class FmpLfo
{
    public byte delay, speed, delay_cnt, speed_cnt, depth, depth_cnt;
    public ushort rate, rate2;
    public byte waveform;
}

internal sealed class FmpSsgEnv
{
    public byte startvol, attack_rate, decay_rate, sustain_lv, sustain_rate, release_rate;
    public void CopyFrom(FmpSsgEnv e) { startvol = e.startvol; attack_rate = e.attack_rate; decay_rate = e.decay_rate; sustain_lv = e.sustain_lv; sustain_rate = e.sustain_rate; release_rate = e.release_rate; }
}

internal sealed class FmpPart
{
    // lfo_f
#pragma warning disable CS0649   // lf_mask · eff_chan: 원본에서 바깥 (파트 가리기 · 효과음)이 정함 — 여기서는 늘 기본값
    public bool lf_mask, lf_lfo, lf_e, lf_w, lf_a, lf_r, lf_q, lf_p;
    public byte default_len, current_vol, gate_cmp, tonelen_cnt, gate_cnt, actual_vol, keyon_delay, keyon_delay_cnt, prev_note;
    // status
    public bool st_keyon, st_slur, st_tie_cont, st_off, st_lfo_sync, st_pitchbend, st_rest, st_tie;
    public byte sync;
    public ushort detune;
    // pit
    public byte pit_rate, pit_delay, pit_speed, pit_speed_cnt;
    public ushort pit_target_freq;
    public byte pit_target_note;
    public readonly FmpLfo[] lfo = { new FmpLfo(), new FmpLfo(), new FmpLfo() };
    public ushort actual_freq, prev_freq;
    public byte note_diff, tone;
    public ushort ext_keyon;
    public byte pan_ams_pms, slot_vol_mask;
    public ushort current_ptr, loop_ptr;
    // type
    public bool ty_fm, ty_fm_3, ty_ssg, ty_rhythm, ty_adpcm;
    public ushort part_bit;
    public byte opna_keyon_out, eff_chan;
#pragma warning restore CS0649
    // u.fm
    public readonly byte[] tone_tl = new byte[4];
    public byte alfo_delay, alfo_speed, alfo_delay_cnt, alfo_speed_cnt, alfo_depth, alfo_depth_cnt, alfo_rate, alfo_rate_orig;
    public byte wlfo_delay, wlfo_speed, wlfo_delay_cnt, wlfo_speed_cnt, wlfo_depth, wlfo_depth_cnt, wlfo_rate, wlfo_rate_orig, wlfo_rate_curr, wlfo_sync;
    public byte hlfo_delay, hlfo_delay_cnt, hlfo_freq, hlfo_apms, slot_mask;
    public readonly byte[] slot_rel_vol = new byte[4];
    // u.ssg
    public byte ssg_curr_vol;
    public bool ef_ppz, ef_noise, ef_portamento, ef_release, ef_sustain, ef_decay, ef_attack;
    public byte ssg_octave, ssg_vol;
    public readonly FmpSsgEnv env = new FmpSsgEnv(), envbak = new FmpSsgEnv();
    // u.adpcm
    public ushort ad_startaddr, ad_endaddr, ad_deltat;
    public byte tonelen;
    // pdzf
    public uint pz_loopstart32, pz_loopend32;
    public byte pz_mode, pz_ppz8_channel, pz_voice, pz_vol, pz_prev_note;
    public sbyte pz_pan;
    public byte pz_env_al, pz_env_sr, pz_env_rr;
    public sbyte pz_env_dd;
    public int pz_env_status;       // 0 ATT · 1 DEC · 2 REL · 3 OFF
    public byte pz_env_cnt;
    public sbyte pz_env_vol;
    public bool pz_keyon;
    public bool pz_pit_on;
    public byte pz_pit_rate, pz_pit_delay, pz_pit_speed, pz_pit_speed_cnt;
    public uint pz_pit_target_freq;
    public byte pz_pit_target_note;
    public int pz_pit_pitchdiff;
    public int pz_lfodiff;
    public uint pz_lastfreq;

    public const int ENV_ATT = 0, ENV_DEC = 1, ENV_REL = 2, ENV_OFF = 3;
}
