// PMDWin (C60) — pmdmini (pmdxmms, AGAWA Koji · BouKiCHi) 판, GPL 2.0 (_incoming/pmdmini-master/inherits/COPYING). PMD 원작 M.Kajihara.
using System;
using AdlibComposer.Formats.Pmd;

namespace AdlibComposer.Audio.Chips;

/// <summary>
/// PPSDRV (PMD의 SSG 드럼을 4bit PCM으로, 2음 동시). PMDWin (pmdmini, C60) ppsdrv.cpp의 Play · Stop · Mix (보간 없음 — PMDWin 기본)를 옮김.
/// 음량표 EmitTable = SetVolume(0) (0x4000 × 2/3에서 1.5dB씩), 출력은 원본처럼 한쪽으로만 (0 이상) + 끝날 때 남는 값 (keyoff_vol)이 천천히 줄어듦.
/// VGM에 없는 칩 — 이 프로그램 안 명령 DAh의 함수 16~ (<see cref="PpsRecorder"/>).
/// </summary>
public sealed class PpsChip : ISoundChip
{
    /// <summary>원본 (PMDWin fmgen OPNA + PPS) 크기 비를 이 프로그램 YM2608에 맞추는 배수 (P86과 같은 값).</summary>
    public const double FmBalance = P86Chip.FmBalance;

    private readonly PpsData data;
    private readonly int rate;
    private readonly int[] emit = new int[16];
    private bool singleFlag, lowCpu, keyon, mute;
    private int off1 = -1, off2 = -1, size1, size2, xor1, xor2, tick1, tick2, tickXor1, tickXor2, vol1, vol2, keyoffVol;
    private int playArgs, level;

    public PpsChip(PpsData data, int rate = 44100)
    {
        this.data = data ?? new PpsData();
        this.rate = rate > 0 ? rate : 44100;
        double b = 0x4000 * 2 / 3.0 * Math.Pow(10.0, 0 / 40.0);
        for (int i = 15; i >= 1; i--) { emit[i] = (int)b; b /= 1.189207115; }
        emit[0] = 0;
    }

    public string Name { get { return "PPS"; } }
    public int NativeRate { get { return rate; } }
    public int ChannelCount { get { return 1; } }
    public string ChannelLabel(int c) { return "PPS"; }
    public void Reset() { keyon = false; off1 = off2 = -1; size1 = size2 = 0; keyoffVol = 0; level = 0; }
    public void SetMute(int c, bool m) { if (c == 0) mute = m; }
    public void SetPitch(int c, double ratio) { }
    public double ChannelFrequency(int c) { return 0; }
    public float ChannelLevel(int c) { return c == 0 && keyon ? Math.Min(1f, level / 16384f) : 0f; }
    public bool ChannelActive(int c) { return c == 0 && keyon; }

    public void Write(int port, int fn, int value)
    {
        switch (fn)
        {
            case PpsRecorder.FnStop: keyon = false; off1 = off2 = -1; size1 = size2 = 0; break;
            case PpsRecorder.FnPlayArgs: playArgs = value & 0xffff; break;
            case PpsRecorder.FnPlay: Play(playArgs & 0xff, (short)value, playArgs >> 8); break;
        }
    }

    /// <summary>시험용: 원본 SetParam (0 = 한 음만, 1 = 반 속도).</summary>
    public void SetParam(int no, bool v) { if (no == 0) singleFlag = v; else if (no == 1) lowCpu = v; }

    private int Sample(int idx) { return (uint)idx < (uint)data.Data.Length ? data.Data[idx] : 0; }

    public void Play(int num, int shift, int volshift)
    {
        if (num < 0 || num >= PpsData.MaxPps) return;
        if (data.Address[num] == 0) return;
        int al = (225 + data.ToneOfs[num]) % 256;
        if (shift < 0) { if ((al += shift) <= 0) al = 1; }
        else if ((al += shift) > 255) al = 255;
        if (data.VolumeOfs[num] + volshift >= 15) return;
        if (!singleFlag && keyon)
        {
            vol2 = vol1; off2 = off1; size2 = size1; xor2 = xor1; tick2 = tick1; tickXor2 = tickXor1;
        }
        else size2 = 0;
        vol1 = data.VolumeOfs[num] + volshift;
        off1 = (data.Address[num] - PpsData.HeaderSize) * 2;
        size1 = data.Length[num] * 2;
        xor1 = 0;
        tick1 = (((lowCpu ? 8000 : 16000) * al / 225) << 16) / rate;
        tickXor1 = tick1 & 0xffff;
        tick1 >>= 16;
        keyon = true;
    }

    public void Generate(out int left, out int right)
    {
        left = right = 0;
        if (!keyon && keyoffVol == 0) { level = 0; return; }
        int al1, ah1;
        if (size1 > 1) { al1 = Sample(off1) - vol1; if (al1 < 0) al1 = 0; } else al1 = 0;
        if (size2 > 1) { ah1 = Sample(off2) - vol2; if (ah1 < 0) ah1 = 0; } else ah1 = 0;
        int d = emit[al1 & 15] + emit[ah1 & 15];
        keyoffVol = keyoffVol * 255 / 256;
        d += keyoffVol;
        if (!mute) { left = d; right = d; }
        level = d;
        if (size2 > 1)
        {
            for (int k = 0; k < (lowCpu ? 2 : 1); k++)
            {
                xor2 += tickXor2;
                if (xor2 >= 0x10000) { size2--; off2++; xor2 -= 0x10000; }
                size2 -= tick2; off2 += tick2;
            }
        }
        for (int k = 0; k < (lowCpu ? 2 : 1); k++)
        {
            xor1 += tickXor1;
            if (xor1 >= 0x10000) { size1--; off1++; xor1 -= 0x10000; }
            size1 -= tick1; off1 += tick1;
        }
        if (size1 <= 1 && size2 <= 1)
        {
            if (keyon) keyoffVol += emit[Sample(off1 + size1 - 1) & 15];
            keyon = false;
        }
        else if (size1 <= 1 && size2 > 1)
        {
            vol1 = vol2; size1 = size2; off1 = off2; xor1 = xor2; tick1 = tick2; tickXor1 = tickXor2; size2 = 0;
        }
        else if (size1 > 1 && size2 < 1)
        {
            if (off2 != -1) { keyoffVol += emit[Sample(off2 + size2 - 1) & 15]; off2 = -1; }
        }
    }
}
