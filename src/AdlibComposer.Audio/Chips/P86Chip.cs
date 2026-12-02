// PMDWin (C60) — pmdmini (pmdxmms, AGAWA Koji · BouKiCHi) 판, GPL 2.0 (_incoming/pmdmini-master/inherits/COPYING). PMD 원작 M.Kajihara.
using System;
using AdlibComposer.Formats.Pmd;

namespace AdlibComposer.Audio.Chips;

/// <summary>
/// PC-9801-86 PCM (PMD86의 P86DRV). PMDWin (pmdmini, C60) p86drv.cpp의 SetLoop · Play · Keyoff · Mix (보간 없음 — PMDWin 기본)를 옮김.
/// 음량표는 PMDWin 뒤 판 (modizer libpmdmini)의 직선 표 (표본 × 음량 × 16) — pmdmini 판의 지수 표 (2^((i+15)/2))는 음량 12 이상에서 16bit를 크게 넘는다.
/// 시험 (원본 섞기 대조)에는 <see cref="OldVolumeTable"/>로 pmdmini 판 표를 쓸 수 있다.
/// VGM에 없는 칩 — 이 프로그램 안 명령 DAh ff ll hh (<see cref="P86Recorder"/>).
/// </summary>
public sealed class P86Chip : ISoundChip
{
    /// <summary>원본 (PMDWin: fmgen OPNA + P86 그대로 더함) 크기 비를 이 프로그램 YM2608에 맞추는 배수 (VgmPlayer가 곱함).</summary>
    public const double FmBalance = 0.75;   // 2026-12-01: PMD 곡 4개 OPNA 출력 RMS 비 (이 프로그램 / fmgen) 0.741~0.754
    private static readonly int[] ratetable = { 4135, 5513, 8270, 11025, 16540, 22050, 33080, 44100 };

    private readonly P86Data data;
    private readonly int[,] volTable = new int[16, 256];
    private readonly int rate;
    private int srcrate = ratetable[3];
    private uint ontei;
    private int vol;
    private int startOfs, startOfsX, size, startOfsSet, sizeSet;
    private int addsize1, addsize2;
    private int repeatOfs, repeatSize, releaseOfs, releaseSize;
    private bool repeatFlag, releaseFlag1, releaseFlag2, play;
    private int panFlag, panDat;
    private bool mute;
    private double pitch = 1;
    private int level;
    private int loopStartLatch, loopEndLatch, onteiLoLatch;

    public P86Chip(P86Data data, int rate = 44100, bool oldVolumeTable = false)
    {
        this.data = data ?? new P86Data();
        this.rate = rate > 0 ? rate : 44100;
        OldVolumeTable = oldVolumeTable;
        MakeVolumeTable();
        Reset();
    }

    public bool OldVolumeTable { get; }

    private void MakeVolumeTable()
    {
        const int AVolume = 0x1000;   // SetVolume(0)
        for (int i = 0; i < 16; i++)
        {
            if (OldVolumeTable)
            {
                double temp = Math.Pow(2.0, (i + 15) / 2.0) * AVolume / 0x18000;
                for (int j = 0; j < 256; j++) volTable[i, j] = (int)((sbyte)j * temp);
            }
            else
            {
                int temp = i * AVolume / 256;
                for (int j = 0; j < 256; j++) volTable[i, j] = (sbyte)j * temp;
            }
        }
    }

    public string Name { get { return "86 PCM"; } }
    public int NativeRate { get { return rate; } }
    public int ChannelCount { get { return 1; } }
    public string ChannelLabel(int c) { return "86PCM"; }

    public void Reset()
    {
        srcrate = ratetable[3]; ontei = 0; vol = 0;
        startOfs = startOfsX = size = startOfsSet = sizeSet = 0;
        addsize1 = addsize2 = 0;
        repeatOfs = repeatSize = releaseOfs = releaseSize = 0;
        repeatFlag = releaseFlag1 = releaseFlag2 = play = false;
        panFlag = 0; panDat = 0; level = 0;
        loopStartLatch = loopEndLatch = onteiLoLatch = 0;
    }

    public void SetMute(int c, bool m) { if (c == 0) mute = m; }
    public void SetPitch(int c, double ratio) { if (c == 0) { pitch = ratio > 0 ? ratio : 1; CalcAdd(); } }
    public double ChannelFrequency(int c) { return 0; }
    public float ChannelLevel(int c) { return c == 0 && play ? Math.Min(1f, level / 16384f) : 0f; }
    public bool ChannelActive(int c) { return c == 0 && play && vol != 0; }

    private void CalcAdd()
    {
        uint o = (uint)((ulong)ontei * (ulong)srcrate / (ulong)rate);
        if (pitch != 1) o = (uint)Math.Min(uint.MaxValue, o * pitch);
        addsize2 = (int)((o & 0xffff) >> 4);
        addsize1 = (int)(o >> 16);
    }

    public void Write(int port, int fn, int value)
    {
        int v = value & 0xffff;
        switch (fn)
        {
            case P86Recorder.FnStop: play = false; break;
            case P86Recorder.FnPlay:
                startOfs = startOfsSet; startOfsX = 0; size = sizeSet;
                play = true; releaseFlag2 = false;
                break;
            case P86Recorder.FnKeyoff:
                if (releaseFlag1) { startOfs = releaseOfs; size = releaseSize; releaseFlag2 = true; }
                else play = false;
                break;
            case P86Recorder.FnVol: vol = v & 15; break;
            case P86Recorder.FnOnteiLo: onteiLoLatch = v; break;
            case P86Recorder.FnOnteiHi:
                ontei = (uint)(onteiLoLatch | (v & 0x1f) << 16);
                srcrate = ratetable[(v >> 8) & 7];
                CalcAdd();
                break;
            case P86Recorder.FnPan: panFlag = v & 7; panDat = v >> 8; break;
            case P86Recorder.FnNeiro:
                {
                    int n = v & 0xff;
                    startOfsSet = data.Start[n];
                    sizeSet = data.Size[n];
                    repeatFlag = false; releaseFlag1 = false;
                    break;
                }
            case P86Recorder.FnLoopStart: loopStartLatch = (short)v; break;
            case P86Recorder.FnLoopEnd: loopEndLatch = (short)v; break;
            case P86Recorder.FnRelease:
            case P86Recorder.FnReleaseAdpcm:
                SetLoop(loopStartLatch, loopEndLatch, (short)v, fn == P86Recorder.FnReleaseAdpcm);
                break;
        }
    }

    // p86drv.cpp SetLoop (포인터 → Pcm 안 위치)
    private void SetLoop(int loopStart, int loopEnd, int releaseStart, bool adpcm)
    {
        int ax, dx, _dx;
        repeatFlag = true;
        releaseFlag1 = false;
        dx = _dx = sizeSet;
        ax = loopStart;
        if (ax >= 0)
        {
            if (adpcm) ax *= 32;
            if (ax >= sizeSet - 1) ax = sizeSet - 2;
            if (ax < 0) ax = 0;
            repeatSize = sizeSet - ax;
            repeatOfs = startOfsSet + ax;
        }
        else
        {
            ax = -ax;
            if (adpcm) ax *= 32;
            dx -= ax;
            if (dx < 0) { ax = _dx; dx = 0; }
            repeatSize = ax;
            repeatOfs = startOfsSet + dx;
        }
        ax = loopEnd;
        if (ax > 0)
        {
            if (adpcm) ax *= 32;
            if (ax >= sizeSet - 1) ax = sizeSet - 2;
            if (ax < 0) ax = 0;
            sizeSet = ax;
            dx -= ax;
            repeatSize -= dx;
        }
        else if (ax < 0)
        {
            ax = -ax;
            if (adpcm) ax *= 32;
            if (ax > repeatSize) ax = repeatSize;
            repeatSize -= ax;
            sizeSet -= ax;
        }
        ax = releaseStart;
        if ((ushort)ax != 0x8000)
        {
            releaseOfs = startOfsSet;
            releaseSize = _dx;
            releaseFlag1 = true;
            if (ax > 0)
            {
                if (adpcm) ax *= 32;
                if (ax >= sizeSet - 1) ax = sizeSet - 2;
                if (ax < 0) ax = 0;
                releaseSize -= ax;
                releaseOfs += ax;
            }
            else
            {
                ax = -ax;
                if (adpcm) ax *= 32;
                if (ax > sizeSet) ax = sizeSet;
                releaseSize = ax;
                _dx -= ax;
                releaseOfs += _dx;
            }
        }
    }

    private bool AddAddress()
    {
        startOfsX += addsize2;
        if (startOfsX >= 0x1000) { startOfsX -= 0x1000; startOfs++; size--; }
        startOfs += addsize1;
        size -= addsize1;
        if (size > 1) return false;
        if (!repeatFlag || releaseFlag2) return true;
        size = repeatSize;
        startOfs = repeatOfs;
        return false;
    }

    public void Generate(out int left, out int right)
    {
        left = right = 0;
        if (!play) { level = 0; return; }
        if (size <= 1) { play = false; level = 0; return; }
        int ofs = startOfs;
        byte s = (uint)ofs < (uint)data.Pcm.Length ? data.Pcm[ofs] : (byte)0;   // 원본은 범위 밖도 읽음
        int d = volTable[vol, s];
        switch (panFlag)
        {
            case 1: left = d; right = d * panDat / 128; break;
            case 2: left = d * panDat / 128; right = d; break;
            case 4: case 7: left = d; right = -d; break;
            case 5: left = d; right = -(d * panDat / 128); break;
            case 6: left = d * panDat / 128; right = -d; break;
            default: left = d; right = d; break;   // 0 · 3
        }
        level = Math.Abs(d);
        if (AddAddress()) play = false;
        if (mute) { left = right = 0; }
    }
}
