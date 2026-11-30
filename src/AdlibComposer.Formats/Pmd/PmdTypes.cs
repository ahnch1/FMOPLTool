using System;

namespace AdlibComposer.Formats.Pmd;

// 98fmplayer (modizer 안 libfmpmini — fmdriver_pmd.c)를 옮김 (PmdDriver.1~8). PmdDriver.9 · 10 · P86 · Pps는 PMDWin (pmdmini, C60, GPL 2)을 옮김.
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
// 원본 비트필드 구조체는 작은 클래스 / bool 칸으로 옮겼다.

internal sealed class PmdLfo
{
    public byte delay, speed, step, times;
    public void CopyFrom(PmdLfo o) { delay = o.delay; speed = o.speed; step = o.step; times = o.times; }
}

internal sealed class PmdLfoFlags
{
    public bool freq, vol, sync, portamento;
    public void CopyFrom(PmdLfoFlags o) { freq = o.freq; vol = o.vol; sync = o.sync; portamento = o.portamento; }
    public void Clear() { freq = vol = sync = portamento = false; }
    public bool Any { get { return freq || vol || sync || portamento; } }
}

internal sealed class PmdFlagExt
{
    public bool detune, lfo, env;
    public void CopyFrom(PmdFlagExt o) { detune = o.detune; lfo = o.lfo; env = o.env; }
}

internal sealed class PmdLoopFlags
{
    public bool looped, ended, env;
}

internal sealed class PmdPart
{
    public ushort ptr, loop_ptr;
    public byte len_cnt, gate;
    public ushort actual_freq;
    public short detune, lfo_diff, portamento_diff, portamento_add, portamento_rem;
    public byte vol, transpose;
    public readonly PmdLfo lfo = new PmdLfo(), lfo_set = new PmdLfo();
    public readonly PmdLfoFlags lfof = new PmdLfoFlags(), lfof_b = new PmdLfoFlags();
    public byte volume_save, md_depth, md_speed, md_speed_set;
    public byte ssg_env_state_old, ssg_env_state_new;
    public readonly byte[] ssg_env_param_set = new byte[4];
    public byte ssg_env_param_sl, ssg_env_param_al;
    public readonly byte[] ssg_env_param = new byte[4];
    public byte ssg_env_vol;
    public readonly PmdFlagExt flagext = new PmdFlagExt(), flagext_b = new PmdFlagExt();
    public byte pan, ssg_mix, tonenum;
    public readonly PmdLoopFlags loop = new PmdLoopFlags();
    public byte fm_slotout;
    public readonly byte[] fm_tone_tl = new byte[4];
    public byte fm_slotmask, fm_tone_slotmask, lfo_waveform;
    // mask
#pragma warning disable CS0649   // mask_ext · mask_ff: 원본에서 바깥 (파트 가리기 기능)이 정함 — 여기서는 늘 false
    public bool mask_ext, mask_effect, mask_disabled, mask_slot, mask_mml, mask_ff;
#pragma warning restore CS0649
    // keystatus
    public bool ks_off, ks_off_mask;
    public byte vol_lfo_slotmask, gate_abs, gate_rel, hlfo_delay_set, hlfo_delay;
    public short lfo_diff_b;
    public readonly PmdLfo lfo_b = new PmdLfo(), lfo_set_b = new PmdLfo();
    public byte md_depth_b, md_speed_b, md_speed_set_b, lfo_waveform_b, vol_lfo_slotmask_b;
    public byte md_cnt, md_cnt_set, md_cnt_b, md_cnt_set_b;
    public byte actual_note, slot_delay, slot_delay_cnt, slot_delay_mask, fb_alg, note_proc, gate_min;
    public ushort actual_freq_upper;
    public byte curr_note, transpose_master, gate_rand_range;
    public bool proc_masked;
    public byte len;
    public uint output_freq;
    public uint p86_fnum;          // PMD86: PMDWin qq->fnum (p86_tune_data 값)

    public bool MaskAny { get { return mask_ext || mask_effect || mask_disabled || mask_slot || mask_mml || mask_ff; } }
}

internal sealed class PmdSsgEffData
{
    public byte wait;
    public ushort tone_freq;
    public byte noise_freq;
    public bool tone_mix, noise_mix;
    public byte env_level;
    public ushort env_freq;
    public byte env_waveform;
    public sbyte tonefreq_add, noisefreq_add;
    public byte noisefreq_wait;
}
