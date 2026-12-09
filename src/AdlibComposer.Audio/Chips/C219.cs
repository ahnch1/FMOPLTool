// Namco C219 — MAME src/devices/sound/c140.cpp (c219_device)를 C#으로 옮김.
// license:BSD-3-Clause, copyright-holders:R. Belmont
using System;

namespace AdlibComposer.Audio.Chips;

/// <summary>
/// 남코 C219 (NA-1 · NA-2): C140 닮은 PCM 16목소리, 8비트 선형 · μ-law · 잡음, 부호 뒤집기, 왼쪽 위상 뒤집기. 표본율 = 클럭 (NA-1은 44100).
/// <para>레지스터 (바이트, 목소리 × 16): +0 오른 음량, +1 왼 음량, +2 · +3 주파수, +4 뱅크, +5 모드 (bit7 키온, bit6 부호 뒤집기, bit4 반복, bit3 왼 뒤집기, bit2 잡음, bit0 μ-law),
/// +6 · +7 시작, +8 · +9 끝, +A · +B 반복 (낱말 단위). 1F7h · 1F1h · 1F3h · 1F5h = 목소리 0~3 · 4~7 · 8~11 · 12~15의 128KB 뱅크.
/// 표본 바이트 a = <see cref="Read"/>(a) (16비트 리틀 엔디언 공간).</para>
/// </summary>
public sealed class C219
{
    public const int Voices = 16;
    private const int MaxVoice = 24;
    private static readonly int[] BankRegs = { 0x1f7, 0x1f1, 0x1f3, 0x1f5 };

    private sealed class Voice
    {
        public bool Key;
        public int Mode, Bank, Start, End, Loop;
        public int PtOffset, Pos, LastDt, PrevDt, DltDt;
    }

    private readonly byte[] reg = new byte[0x200];
    private readonly Voice[] v = new Voice[Voices];
    private readonly short[] pcmTbl = new short[256];
    private ushort lfsr = 0x1234;
    public Func<int, byte> Read = a => 0;
    public readonly int Rate;
    public readonly bool[] Muted = new bool[Voices];
    public long KeyOns;

    public C219(int rate = 44100)
    {
        Rate = rate;
        for (int i = 0; i < Voices; i++) v[i] = new Voice();
        int j = 0;
        for (int i = 0; i < 128; i++)
        {
            pcmTbl[i] = (short)(j << 5);
            if (i < 16) j += 1; else if (i < 24) j += 2; else if (i < 48) j += 4; else if (i < 100) j += 8; else j += 16;
        }
        for (int i = 0; i < 128; i++) pcmTbl[i + 128] = (short)((~pcmTbl[i]) & 0xffe0);
    }

    /// <summary>바이트 레지스터 읽기 (C219 순서, LE 접속이면 부르는 쪽에서 ^1).</summary>
    public byte ReadReg(int offset)
    {
        offset &= 0x1ff;
        byte d = reg[offset];
        if ((offset & 0xf) == 5 && offset < 0x100) d = (byte)((v[offset >> 4].Key ? 0x40 : 0) | (reg[offset] & 0x3f));
        return d;
    }

    public void WriteReg(int offset, byte data)
    {
        offset &= 0x1ff;
        if (offset >= 0x1f8 && (offset & 1) != 0) offset -= 8;
        reg[offset] = data;
        if (offset >= 0x100 || (offset & 0xf) != 5) return;
        var x = v[offset >> 4];
        if ((data & 0x80) != 0)
        {
            int b = offset & 0x1f0;
            x.Key = true; x.PtOffset = 0; x.Pos = 0; x.LastDt = x.PrevDt = x.DltDt = 0;
            x.Bank = reg[b + 4]; x.Mode = data;
            x.Loop = (reg[b + 10] << 8 | reg[b + 11]) << 1;
            x.Start = (reg[b + 6] << 8 | reg[b + 7]) << 1;
            x.End = (reg[b + 8] << 8 | reg[b + 9]) << 1;
            KeyOns++;
        }
        else x.Key = false;
    }

    /// <summary>표본 하나 (왼 · 오, 16비트로 늘림).</summary>
    public void Generate(out int left, out int right)
    {
        int l = 0, r = 0;
        for (int i = 0; i < Voices; i++)
        {
            var x = v[i];
            if (!x.Key) continue;
            int b = i * 16;
            int freq = reg[b + 2] << 8 | reg[b + 3];
            if (freq == 0) continue;
            int delta = freq * 2;
            int lvol = reg[b + 1] * 32 / MaxVoice, rvol = reg[b] * 32 / MaxVoice;
            int st = x.Start, sz = x.End - st;
            int sampleData = (reg[BankRegs[i / 4]] & 3) * 0x20000 + (x.Bank << 16) + st;
            bool noise = (x.Mode & 4) != 0;
            x.PtOffset += delta;
            int cnt = (x.PtOffset >> 16) & 0x7fff;
            x.PtOffset &= 0xffff;
            x.Pos += cnt;
            if (x.Pos >= sz)
            {
                if ((x.Mode & 0x10) != 0 || noise) x.Pos = x.Loop - st;
                else { x.Key = false; continue; }
            }
            int shift = noise ? 8 : 3;
            if (cnt != 0)
            {
                x.PrevDt = x.LastDt;
                if (noise) { lfsr = (ushort)((lfsr >> 1) ^ ((-(lfsr & 1)) & 0xfff6)); x.LastDt = (short)lfsr; }
                else
                {
                    int s = (sbyte)Read(sampleData + x.Pos);
                    x.LastDt = (x.Mode & 1) != 0 ? pcmTbl[s & 0xff] >> 5 : s << 3;
                }
                if ((x.Mode & 0x40) != 0) x.LastDt = -x.LastDt;
                x.DltDt = x.LastDt - x.PrevDt;
            }
            if (Muted[i]) continue;
            int dt = ((x.DltDt * x.PtOffset) >> 16) + x.PrevDt;
            l += ((x.Mode & 8) != 0 ? -(dt * lvol) : dt * lvol) >> (5 + shift);
            r += (dt * rvol) >> (5 + shift);
        }
        left = Math.Clamp(l, -4096, 4095) * 8;
        right = Math.Clamp(r, -4096, 4095) * 8;
    }

    public bool Active(int i) { return v[i].Key; }
    public float Level(int i) { return !v[i].Key ? 0 : Math.Max(reg[i * 16], reg[i * 16 + 1]) / 255f; }
}
