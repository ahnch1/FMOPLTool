using System;
using System.IO;
using System.Text;

namespace AdlibComposer.Formats;

// AdPlug a2m.cpp (Simon Peter) · sixdepack.cpp (Sixpack 풀기, Philip G. Gage → AdPlug) — LGPL 2.1을 옮긴 것 (이 파일도 LGPL 2.1).

/// <summary>
/// A2M 옛 판 (AdLib Tracker 2, "_A2module_" 판 1 · 4 · 5 · 8 — 1 · 5는 Sixpack 압축, 5 · 8은 OPL3 18채널). AdPlug a2m.cpp (CmodPlayer 바탕).
/// 판 9 이상 · A2T는 <c>A2mV2Player</c>.
/// </summary>
public sealed class A2mOldPlayer : AdPlugModPlayer
{
    private const int NumInst = 250, InstDataSize = 13;
    private string title = "", author = "";
    private int version;

    public override string TypeName { get { return "AdLib Tracker 2"; } }
    public override string Title { get { return title; } }
    public override string Author { get { return author; } }
    public override float Refresh { get { return tempo == 18 ? 18.2f : tempo; } }
    public int Version { get { return version; } }

    private static string Pascal(byte[] b, int at, int max)
    {
        int len = Math.Min(b[at], max);
        return KoreanText.ShiftJis.GetString(b, at + 1, len).TrimEnd('\0', ' ');
    }

    private protected override void Parse(AdPlugReader f)
    {
        byte[] convfx = { 0, 1, 2, 23, 24, 3, 5, 4, 6, 9, 17, 13, 11, 19, 7, 14 };
        byte[] convinf1 = { 0, 1, 2, 6, 7, 8, 9, 4, 5, 3, 10, 11, 12, 13, 14, 15 };
        byte[] newconvfx =
        {
            0, 1, 2, 3, 4, 5, 6, 23, 24, 21, 10, 11, 17, 13, 7, 19,
            255, 255, 22, 25, 255, 15, 255, 255, 255, 255, 255,
            255, 255, 255, 255, 255, 255, 255, 255, 14, 255
        };
        string id = Encoding.ASCII.GetString(f.Bytes(10));
        f.Int(4);
        version = f.Byte();
        int numpats = f.Byte();
        if (id != "_A2module_" || (version != 1 && version != 5 && version != 4 && version != 8) || numpats < 1 || numpats > 64)
            throw new InvalidDataException("A2M (판 1 · 4 · 5 · 8) 파일이 아닙니다.");
        nop = (ushort)numpats;
        length = 128;
        restartpos = 0;
        var len = new int[9];
        int t;
        if (version < 5) { for (int i = 0; i < 5; i++) len[i] = (int)f.Int(2); t = 9; }
        else { for (int i = 0; i < 9; i++) len[i] = (int)f.Int(2); t = 18; }

        bool packed = version == 1 || version == 5;
        int needed = 43 + 43 + NumInst * 33 + NumInst * InstDataSize + (int)length + 2 + (version >= 5 ? 1 : 0);
        byte[] org;
        int l;
        if (packed)
        {
            org = new byte[needed];
            var sec = new ushort[len[0] / 2];
            for (int i = 0; i < sec.Length; i++) sec[i] = (ushort)f.Int(2);
            l = Sixdepak.Decode(sec, 0, len[0], org, 0, needed);
        }
        else
        {
            org = new byte[Math.Max(len[0], needed)];
            for (l = 0; l < len[0]; l++) org[l] = (byte)f.Byte();
        }
        if (l < needed) throw new InvalidDataException("A2M 첫 덩어리가 짧습니다.");

        int p = 0;
        title = Pascal(org, p, 42); p += 43;
        author = Pascal(org, p, 42); p += 43;
        p += NumInst * 33;
        for (int i = 0; i < NumInst; i++)
        {
            int b = p + i * InstDataSize;
            var d = inst[i].data;
            d[0] = org[b + 10]; d[1] = org[b + 0]; d[2] = org[b + 1]; d[3] = org[b + 4]; d[4] = org[b + 5]; d[5] = org[b + 6];
            d[6] = org[b + 7]; d[7] = org[b + 8]; d[8] = org[b + 9]; d[9] = org[b + 2]; d[10] = org[b + 3];
            if (version < 5) inst[i].misc = org[b + 11];
            else
            {
                int pan = org[b + 11];
                if (pan != 0) d[0] |= (byte)((pan & 3) << 4);
                else d[0] |= 0x30;
            }
            inst[i].slide = (sbyte)org[b + 12];
        }
        p += NumInst * InstDataSize;
        Array.Copy(org, p, order, 0, (int)length);
        p += (int)length;
        for (int i = 0; i < length; i++)
            if ((order[i] & 0x7f) >= numpats) order[i] &= 0x80;
        bpm = org[p++];
        initspeed = org[p++];
        int hflags = version >= 5 ? org[p] : 0;

        int ppb = version < 5 ? 16 : 8;
        int blocks = (numpats + ppb - 1) / ppb;
        long alength = len[1];
        for (int i = 2; i <= blocks; i++) alength += len[i];
        int need2 = numpats * 64 * t * 4;
        int got;
        if (packed)
        {
            org = new byte[need2];
            var sec = new ushort[alength / 2];
            for (int i = 0; i < sec.Length; i++) sec[i] = (ushort)f.Int(2);
            int op = 0, sp = 0;
            for (int i = 1; i <= blocks; i++)
            {
                op += Sixdepak.Decode(sec, sp, len[i], org, op, need2 - op);
                sp += len[i] / 2;
            }
            got = op;
        }
        else
        {
            org = new byte[Math.Max(alength, need2)];
            for (int i = 0; i < alength; i++) org[i] = (byte)f.Byte();
            got = (int)alength;
        }
        if (got < need2) throw new InvalidDataException("A2M 패턴 덩어리가 짧습니다.");

        if (version < 5)
        {
            for (int i = 0; i < numpats; i++)
                for (int j = 0; j < 64; j++)
                    for (int k = 0; k < t; k++)
                    {
                        ref Track tr = ref tracks[i * t + k][j];
                        int o = (i * 64 * t + j * t + k) * 4;
                        tr.note = org[o] == 255 ? (byte)127 : org[o];
                        tr.inst = org[o + 1] <= NumInst ? org[o + 1] : (byte)0;
                        tr.command = org[o + 2] < convfx.Length ? convfx[org[o + 2]] : (byte)255;
                        tr.param2 = (byte)(org[o + 3] & 0x0f);
                        tr.param1 = (byte)(org[o + 3] >> 4);
                        if (tr.command == 14)
                        {
                            tr.param1 = convinf1[tr.param1];
                            switch (tr.param1)
                            {
                                case 2: tr.command = 25; tr.param1 = tr.param2; tr.param2 = 0xf; break;
                                case 8: tr.command = 26; tr.param1 = tr.param2; tr.param2 = 0; break;
                                case 9: tr.command = 26; tr.param1 = 0; break;
                                case 15: if (tr.param2 == 0) { tr.command = 8; tr.param1 = 0; } break;
                            }
                        }
                    }
        }
        else
        {
            ReallocPatterns(numpats, 64, t);
            for (int i = 0; i < numpats; i++)
                for (int j = 0; j < t; j++)
                    for (int k = 0; k < 64; k++)
                    {
                        ref Track tr = ref tracks[i * t + j][k];
                        int o = (i * 64 * t + j * 64 + k) * 4;
                        tr.note = org[o] == 255 ? (byte)127 : org[o];
                        tr.inst = org[o + 1] <= NumInst ? org[o + 1] : (byte)0;
                        tr.command = org[o + 2] < newconvfx.Length ? newconvfx[org[o + 2]] : (byte)255;
                        tr.param1 = (byte)(org[o + 3] >> 4);
                        tr.param2 = (byte)(org[o + 3] & 0x0f);
                        if (org[o + 2] == 36)
                            switch (tr.param1)
                            {
                                case 0: tr.command = 29; tr.param1 = 0; break;
                                case 1: tr.command = 14; tr.param1 = 8; break;
                            }
                    }
        }
        InitTrackord();
        if (version >= 5)
        {
            flags |= Opl3;
            if ((hflags & 8) != 0) flags |= Tremolo;
            if ((hflags & 16) != 0) flags |= Vibrato;
        }
    }
}

/// <summary>Sixpack 풀기 (적응 허프만 + LZ). AdPlug sixdepack.cpp. 입력은 16비트 낱말.</summary>
internal sealed class Sixdepak
{
    private const int CopyRanges = 6, MinCopy = 3, MaxCopy = 255, CodesPerRange = MaxCopy - MinCopy + 1, Root = 1, Terminate = 256,
        FirstCode = 257, MaxChar = FirstCode + CopyRanges * CodesPerRange - 1, SuccMax = MaxChar + 1, TwiceMax = 2 * MaxChar + 1,
        MaxFreq = 2000, MaxBuf = 42 * 1024;
    private static readonly ushort[] CopyMinTable = { 0, 16, 80, 336, 1360, 5456 };

    private ushort ibitcount, ibitbuffer;
    private readonly ushort[] leftc = new ushort[MaxChar + 1], rghtc = new ushort[MaxChar + 1];
    private readonly ushort[] dad = new ushort[TwiceMax + 1], freq = new ushort[TwiceMax + 1];
    private int ibufcount;
    private readonly int inputSize, outputSize, inBase, outBase;
    private readonly ushort[] wdbuf;
    private readonly byte[] obuf;

    private Sixdepak(ushort[] inp, int inBase, int isize, byte[] outp, int outBase, int osize)
    {
        wdbuf = inp; this.inBase = inBase; inputSize = isize; obuf = outp; this.outBase = outBase; outputSize = osize;
    }

    /// <summary>srcBytes 바이트 (낱말 srcBytes/2개)를 풀어 dest[destAt..]에, 풀린 바이트 수.</summary>
    public static int Decode(ushort[] source, int srcAt, int srcBytes, byte[] dest, int destAt, int dstBytes)
    {
        if (srcBytes < 2 || srcBytes > MaxBuf - 4096 || dstBytes < 1) return 0;
        if (dstBytes > MaxBuf) dstBytes = MaxBuf;
        int words = Math.Min(srcBytes / 2, Math.Max(0, source.Length - srcAt));
        return new Sixdepak(source, srcAt, words, dest, destAt, dstBytes).DoDecode();
    }

    private static int CopyBits(int range) { return 2 * range + 4; }

    private void InitTree()
    {
        for (int i = 2; i <= TwiceMax; i++) { dad[i] = (ushort)(i / 2); freq[i] = 1; }
        for (int i = 1; i <= MaxChar; i++) { leftc[i] = (ushort)(2 * i); rghtc[i] = (ushort)(2 * i + 1); }
    }

    private void UpdateFreq(int a, int b)
    {
        for (; ; )
        {
            freq[dad[a]] = (ushort)(freq[a] + freq[b]);
            a = dad[a];
            if (a == Root) break;
            b = leftc[dad[a]] == a ? rghtc[dad[a]] : leftc[dad[a]];
        }
        if (freq[Root] == MaxFreq)
            for (a = 1; a <= TwiceMax; a++) freq[a] >>= 1;
    }

    private void UpdateModel(int code)
    {
        int a = code + SuccMax, b, c, code1, code2;
        freq[a]++;
        if (dad[a] != Root)
        {
            code1 = dad[a];
            if (leftc[code1] == a) UpdateFreq(a, rghtc[code1]);
            else UpdateFreq(a, leftc[code1]);
            do
            {
                code2 = dad[code1];
                b = leftc[code2] == code1 ? rghtc[code2] : leftc[code2];
                if (freq[a] > freq[b])
                {
                    if (leftc[code2] == code1) rghtc[code2] = (ushort)a;
                    else leftc[code2] = (ushort)a;
                    if (leftc[code1] == a) { leftc[code1] = (ushort)b; c = rghtc[code1]; }
                    else { rghtc[code1] = (ushort)b; c = leftc[code1]; }
                    dad[b] = (ushort)code1;
                    dad[a] = (ushort)code2;
                    UpdateFreq(b, c);
                    a = b;
                }
                a = dad[a];
                code1 = dad[a];
            } while (code1 != Root);
        }
    }

    private bool NextBit(out bool bit)
    {
        if (ibitcount == 0)
        {
            if (ibufcount == inputSize) { bit = false; return false; }
            ibitbuffer = wdbuf[inBase + ibufcount];
            ibufcount++;
            ibitcount = 15;
        }
        else ibitcount--;
        bit = (ibitbuffer & 0x8000) != 0;
        ibitbuffer <<= 1;
        return true;
    }

    private int InputCode(int bits)
    {
        int code = 0;
        for (int i = 1; i <= bits; i++)
        {
            if (!NextBit(out bool bit)) return 0;
            if (bit) code |= 1 << (i - 1);
        }
        return code;
    }

    private int Uncompress()
    {
        int a = 1;
        do
        {
            if (!NextBit(out bool bit)) return Terminate;
            a = bit ? rghtc[a] : leftc[a];
        } while (a <= MaxChar);
        a -= SuccMax;
        UpdateModel(a);
        return a;
    }

    private int DoDecode()
    {
        int obufcount = 0;
        ibufcount = 0; ibitcount = 0; ibitbuffer = 0;
        InitTree();
        for (; ; )
        {
            int c = Uncompress();
            if (c == Terminate) return obufcount;
            if (c < 256)
            {
                if (obufcount == outputSize) return outputSize;
                obuf[outBase + obufcount++] = (byte)c;
            }
            else
            {
                int t = c - FirstCode, index = t / CodesPerRange, len = t + MinCopy - index * CodesPerRange;
                int dist = (ushort)(InputCode(CopyBits(index)) + CopyMinTable[index] + len);
                for (int i = 0; i < len; i++)
                {
                    if (obufcount == outputSize) return outputSize;
                    obuf[outBase + obufcount] = dist > obufcount ? (byte)0 : obuf[outBase + obufcount - dist];
                    obufcount++;
                }
            }
        }
    }
}
