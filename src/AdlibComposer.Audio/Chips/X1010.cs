// X1-010 (세타 커스텀 음원) — MAME src/devices/sound/x1_010.cpp를 C#으로 옮김.
// license:BSD-3-Clause, copyright-holders:Luca Elia
using System;

namespace AdlibComposer.Audio.Chips;

/// <summary>
/// Seta X1-010: 16채널, 채널마다 PCM (표본 ROM, 8비트 부호) 또는 파형 (칩 RAM 128바이트 파형 + 엔벨로프 표). 표본율 = 클럭 / 512.
/// 레지스터 8바이트 × 16 (0 = 상태: bit0 키 온 · bit1 파형 · bit2 엔벨로프 한 번 · bit7 주파수 ÷2, 1 = 볼륨 (왼 · 오른 4비트) / 파형 번호,
/// 2 = PCM 주파수 (4.4) / 피치 아래, 3 = 피치 위, 4 = 시작 / 0x1000 · 엔벨로프 시간, 5 = 0x100 - 끝 / 0x1000 · 엔벨로프 번호).
/// 0x0080~0x0FFF = 엔벨로프, 0x1000~0x1FFF = 파형. 16비트 CPU는 낱말의 아래 바이트 (위 바이트는 따로 기억).
/// 표본 ROM은 <see cref="ReadByte"/> (보드가 뱅크를 정함, 20비트 주소).
/// </summary>
public sealed class X1010
{
    private const int Channels = 16;
    private const int VolBase = 2 * 32 * 256 / 30;

    private readonly byte[] reg = new byte[0x2000];
    private readonly byte[] hiWord = new byte[0x2000];
    private readonly uint[] smpOffset = new uint[Channels], envOffset = new uint[Channels];
    public Func<int, int> ReadByte = _ => 0;
    public readonly double Clock;
    public double SampleRate => Clock / 512.0;
    public readonly bool[] Muted = new bool[Channels];
    public int KeyOns { get; private set; }

    public X1010(double clock) { Clock = clock; }

    public int Read(int offset) { return reg[offset & 0x1fff]; }

    public void Write(int offset, int data)
    {
        offset &= 0x1fff;
        int ch = offset / 8, r = offset % 8;
        if (ch < Channels && r == 0 && (reg[offset] & 1) == 0 && (data & 1) != 0)
        {
            smpOffset[ch] = 0; envOffset[ch] = 0; KeyOns++;
        }
        reg[offset] = (byte)data;
    }

    public int WordRead(int offset) { offset &= 0x1fff; return (hiWord[offset] << 8) | reg[offset]; }
    public void WordWrite(int offset, int data) { offset &= 0x1fff; hiWord[offset] = (byte)(data >> 8); Write(offset, data & 0xff); }

    /// <summary>표본 하나 (<see cref="SampleRate"/>), 16비트 크기 (MAME 스트림 크기 × 32768).</summary>
    public void Step(out int left, out int right)
    {
        long l = 0, r = 0;
        for (int ch = 0; ch < Channels; ch++)
        {
            int b = ch * 8;
            int status = reg[b];
            if ((status & 1) == 0) continue;
            int div = (status & 0x80) != 0 ? 1 : 0;
            if ((status & 2) == 0)
            {
                uint start = (uint)reg[b + 4] << 12;
                uint end = (uint)(0x100 - reg[b + 5]) << 12;
                int volL = ((reg[b + 1] >> 4) & 0xf) * VolBase, volR = (reg[b + 1] & 0xf) * VolBase;
                int freq = reg[b + 2] >> div;
                if (freq == 0) freq = 4;
                uint delta = smpOffset[ch] >> 4;
                if (start + delta >= end) { reg[b] &= 0xfe; continue; }
                int data = (sbyte)ReadByte((int)(start + delta));
                if (!Muted[ch]) { l += data * volL; r += data * volR; }
                smpOffset[ch] += (uint)freq;
            }
            else
            {
                int start = (reg[b + 1] << 7) + 0x1000;
                int freq = ((reg[b + 3] << 8) + reg[b + 2]) >> div;
                int env = reg[b + 5] << 7;
                uint delta = envOffset[ch] >> 10;
                if ((status & 4) != 0 && delta >= 0x80) { reg[b] &= 0xfe; continue; }
                int vol = reg[(env + (int)(delta & 0x7f)) & 0x1fff];
                int volL = ((vol >> 4) & 0xf) * VolBase, volR = (vol & 0xf) * VolBase;
                int data = (sbyte)reg[(start + (int)((smpOffset[ch] >> 10) & 0x7f)) & 0x1fff];
                if (!Muted[ch]) { l += data * volL; r += data * volR; }
                smpOffset[ch] += (uint)freq;
                envOffset[ch] += reg[b + 4];
            }
        }
        // MAME: add_int(x, 32768 * 256) → ±1.0; 여기선 16비트 크기
        left = (int)(l / 256);
        right = (int)(r / 256);
    }

    // ---- 진단 ----
    public bool SlotActive(int n) { return (reg[n * 8] & 1) != 0; }
    public int SlotsUsed { get { int m = 0; for (int i = 0; i < Channels; i++) if (SlotActive(i)) m |= 1 << i; return m; } }
    public bool SlotIsWave(int n) { return (reg[n * 8] & 2) != 0; }
    public double SlotFrequency(int n)
    {
        if (!SlotActive(n)) return 0;
        int b = n * 8, div = (reg[b] & 0x80) != 0 ? 1 : 0;
        if ((reg[b] & 2) == 0) return SampleRate * (Math.Max(4, reg[b + 2] >> div) / 16.0);
        return SampleRate * ((((reg[b + 3] << 8) + reg[b + 2]) >> div) / 1024.0) / 128.0;
    }
    public int SlotLevel(int n) { int v = reg[n * 8 + 1]; return SlotActive(n) ? ((reg[n * 8] & 2) != 0 ? 15 : Math.Max(v >> 4, v & 15)) : 0; }
}
