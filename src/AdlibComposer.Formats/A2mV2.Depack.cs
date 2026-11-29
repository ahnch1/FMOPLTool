using System;

namespace AdlibComposer.Formats;

// AdPlug depack.c (aPLib 0.26b 풀기, Joergen Ibsen) · unlzw.c · unlzss.c (AdLib Tracker II, Dmitry Smagin · Stanislav Baranec) ·
// unlzh.c (ar002, Haruhiko Okumura, 공개) — A2M/A2T 덩어리 풀기. 옮긴 이 파일은 LGPL 2.1 (AdPlug과 같이).

/// <summary>aPLib 0.26b 풀기 (a2m 판 9~11).</summary>
internal static class APLib
{
    public static int Depack(byte[] src, int srcAt, int srcsize, byte[] dst, int dstAt, int dstsize)
    {
        int sp = srcAt, dp = dstAt;
        uint destlen = 0, tag = 0, bitcount = 0;
        byte Src() { return sp >= 0 && sp < src.Length ? src[sp++] : (byte)(sp++ * 0); }
        uint GetBit()
        {
            if (bitcount-- == 0) { tag = Src(); bitcount = 7; }
            uint bit = (tag >> 7) & 1;
            tag <<= 1;
            return bit;
        }
        uint GetGamma()
        {
            uint result = 1;
            do { result = (result << 1) + GetBit(); } while (GetBit() != 0);
            return result;
        }
        void Copy(uint offs) { dst[dp] = dst[dp - offs]; dp++; }

        uint offs, len, R0 = uint.MaxValue;
        bool done = false;
        if (srcsize == 0 || dstsize == 0) return 0;
        dst[dp++] = Src();
        srcsize--; dstsize--; destlen++;
        while (!done)
        {
            if (GetBit() != 0)
            {
                if (GetBit() != 0)
                {
                    if (GetBit() != 0)
                    {
                        offs = 0;
                        for (int i = 4; i != 0; i--) offs = (offs << 1) + GetBit();
                        if (offs != 0)
                        {
                            if (dstsize == 0) return (int)destlen;
                            if (offs > destlen) return (int)destlen;
                            Copy(offs);
                            dstsize--; destlen++;
                        }
                        else
                        {
                            if (dstsize == 0) return (int)destlen;
                            dst[dp++] = 0;
                            dstsize--; destlen++;
                        }
                    }
                    else
                    {
                        if (srcsize == 0) return (int)destlen;
                        offs = Src();
                        srcsize--;
                        len = 2 + (offs & 1);
                        offs >>= 1;
                        if (offs != 0)
                        {
                            for (; len != 0; len--)
                            {
                                if (dstsize == 0) return (int)destlen;
                                if (offs > destlen) return (int)destlen;
                                Copy(offs);
                                dstsize--; destlen++;
                            }
                        }
                        else done = true;
                        R0 = offs;
                    }
                }
                else
                {
                    offs = GetGamma();
                    if (offs == 2)
                    {
                        offs = R0;
                        len = GetGamma();
                        for (; len != 0; len--)
                        {
                            if (dstsize == 0) return (int)destlen;
                            if (offs > destlen) return (int)destlen;
                            Copy(offs);
                            dstsize--; destlen++;
                        }
                    }
                    else
                    {
                        offs -= 3;
                        offs <<= 8;
                        if (srcsize == 0) return (int)destlen;
                        offs += Src();
                        srcsize--;
                        len = GetGamma();
                        if (offs >= 32000) len++;
                        if (offs >= 1280) len++;
                        if (offs < 128) len += 2;
                        for (; len != 0; len--)
                        {
                            if (dstsize == 0) return (int)destlen;
                            if (offs > destlen) return (int)destlen;
                            Copy(offs);
                            dstsize--; destlen++;
                        }
                        R0 = offs;
                    }
                }
            }
            else
            {
                if (srcsize == 0) return (int)destlen;
                if (dstsize == 0) return (int)destlen;
                dst[dp++] = Src();
                srcsize--; dstsize--; destlen++;
            }
        }
        return (int)destlen;
    }
}

/// <summary>LZSS 풀기 (AdLib Tracker II, a2m 판 3 · 7).</summary>
internal static class A2Lzss
{
    public static int Decompress(byte[] src, int srcAt, int srcsize, byte[] dst, int dstAt, int dstsize)
    {
        const int N = 1 << 12, F = (1 << 4) + 2, THRESHOLD = 2;
        var work = new byte[65536];
        int input_idx = 0, output_size = 0;
        uint ebx, edi = N - F;
        ushort dx = 0;
        byte In(int i) { int a = srcAt + i; return a < src.Length ? src[a] : (byte)0; }
        for (; ; )
        {
            dx = (ushort)(dx >> 1);
            if ((dx >> 8) == 0)
            {
                if (input_idx >= srcsize) break;
                dx = (ushort)(0xff00 | In(input_idx++));
            }
            if ((dx & 1) != 0)
            {
                if (input_idx >= srcsize) break;
                byte code = In(input_idx++);
                work[edi] = code;
                edi = (edi + 1) & (N - 1);
                if (output_size >= dstsize) return output_size;
                dst[dstAt + output_size++] = code;
                continue;
            }
            if (input_idx >= srcsize) break;
            byte prevcode = In(input_idx++);
            if (input_idx >= srcsize) break;
            byte c2 = In(input_idx++);
            ebx = (uint)(((c2 << 4) & 0xff00) | prevcode);
            int length = (c2 & 0x0f) + THRESHOLD + 1;
            do
            {
                if (output_size >= dstsize) return output_size;
                dst[dstAt + output_size++] = work[edi] = work[ebx];
                ebx = (ebx + 1) & (N - 1);
                edi = (edi + 1) & (N - 1);
            } while (--length > 0);
        }
        return output_size;
    }
}

/// <summary>LZW 풀기 (AdLib Tracker II, a2m 판 2 · 6).</summary>
internal static class A2Lzw
{
    // 원본 bitmask[5]는 bitshift 14에서 표 밖을 읽는다 — 그 자리는 14비트 가리개로 둔다.
    private static readonly ushort[] bitmask = { 0x1ff, 0x3ff, 0x7ff, 0xfff, 0x1fff, 0x3fff };

    public static int Decompress(byte[] src, int srcAt, int srcsize, byte[] dst, int dstAt, int dstsize)
    {
        var stack = new byte[65636];
        var work = new byte[65636];
        ushort bitshift = 9;
        uint prevbitstring = 0;
        byte In(long i) { long a = srcAt + i; return a < src.Length ? src[a] : (byte)0; }
        int NextCode()
        {
            long idx = prevbitstring >> 3;
            uint bitstring = (uint)(In(idx) + (In(idx + 1) << 8) + (In(idx + 2) << 16));
            bitstring >>= (int)(prevbitstring & 7);
            prevbitstring += bitshift;
            return (int)(bitstring & bitmask[bitshift - 9]);
        }
        byte le76 = 0, le77 = 0;
        ushort le6a = 0, le6c = 0, le6e = 0, le70 = 0x102, stringlength = 0, le74 = 0x200;
        int code, output_idx = 0, sp = 65536 - 1;
        for (; ; )
        {
            code = NextCode();
            if (code == 0x101) break;
            if (code == 0x100)
            {
                bitshift = 9; le74 = 0x200; le70 = 0x102;
                code = NextCode();
                le6a = (ushort)code; le6c = (ushort)code; le77 = (byte)code; le76 = (byte)code;
                if (output_idx >= dstsize) return output_idx;
                dst[dstAt + output_idx++] = (byte)code;
                continue;
            }
            le6a = (ushort)code;
            le6e = (ushort)code;
            if (code >= le70)
            {
                code = le6c;
                le6a = (ushort)code;
                code = (code & 0xff00) + le76;
                sp--;
                stack[sp] = (byte)code;
                stringlength++;
            }
            while (le6a > 0xff)
            {
                code = (code & 0xff00) + work[le6a * 3 + 2];
                sp--;
                stack[sp] = (byte)code;
                stringlength++;
                code = work[le6a * 3] + (work[le6a * 3 + 1] << 8);
                le6a = (ushort)code;
            }
            code = le6a;
            le76 = (byte)code;
            le77 = (byte)code;
            sp--;
            stack[sp] = (byte)code;
            stringlength++;
            while (stringlength-- != 0)
            {
                if (output_idx >= dstsize) return output_idx;
                dst[dstAt + output_idx++] = stack[sp++];
            }
            stringlength = 0;
            work[le70 * 3 + 0] = (byte)le6c;
            work[le70 * 3 + 1] = (byte)(le6c >> 8);
            work[le70 * 3 + 2] = le77;
            le70++;
            code = le6e;
            le6c = (ushort)code;
            if (le70 >= le74 && bitshift < 14) { bitshift++; le74 <<= 1; }
        }
        return output_idx;
    }
}

/// <summary>LZH 풀기 (ar002, a2m 판 12~14용 설정 DICBIT 14 · CBIT 16 · PBIT 14 · TBIT 15). 원본의 정적 표는 이 객체에 남는다.</summary>
internal sealed class A2Lzh
{
    private const int DICBIT = 14, DIC_SIZE = 1 << DICBIT, BITBUFSIZ = 16, MAXMATCH = 256, THRESHOLD = 2, UCHAR_MAX = 255;
    private const int NC = UCHAR_MAX + MAXMATCH + 2 - THRESHOLD, CBIT = 16, CODE_BIT = 16, NP = DICBIT + 1, NT = CODE_BIT + 3, PBIT = 14, TBIT = 15, NPT = 1 << TBIT;

    private readonly ushort[] left = new ushort[2 * NC - 1], right = new ushort[2 * NC - 1];
    private readonly byte[] c_len = new byte[NC], pt_len = new byte[NPT];
    private uint blocksize;
    private readonly ushort[] pt_table = new ushort[256], c_table = new ushort[4096];
    private ushort bitbuf;
    private uint subbitbuf;
    private int bitcount;
    private byte[] inBuf;
    private int inAt, inIdx, inSize;
    private int j;
    private uint decI;   // decode()의 static i

    private byte TryByte() { if (inIdx < inSize) { int a = inAt + inIdx++; return a < inBuf.Length ? inBuf[a] : (byte)0; } return 0; }

    private void FillBuf(int n)
    {
        bitbuf = (ushort)(bitbuf << n);
        while (n > bitcount)
        {
            n -= bitcount;
            bitbuf = (ushort)(bitbuf | (subbitbuf << n));
            subbitbuf = TryByte();
            bitcount = 8;
        }
        bitcount -= n;
        bitbuf = (ushort)(bitbuf | (subbitbuf >> bitcount));
    }

    private uint GetBits(int n) { uint x = (uint)(bitbuf >> (BITBUFSIZ - n)); FillBuf(n); return x; }
    private void InitGetBits() { bitbuf = 0; subbitbuf = 0; bitcount = 0; FillBuf(BITBUFSIZ); }

    // 원본 *p (table · left · right 안 칸) 대신 (배열, 위치)
    private void MakeTable(int nchar, byte[] bitlen, int tablebits, ushort[] table)
    {
        var count = new ushort[17]; var weight = new ushort[17]; var start = new ushort[18];
        uint i, k, len, chv, jutbits, avail, nextcode, mask;
        for (i = 1; i <= 16; i++) count[i] = 0;
        for (i = 0; i < (uint)nchar; i++) if (bitlen[i] <= 16) count[bitlen[i]]++;
        start[1] = 0;
        for (i = 1; i <= 16; i++) start[i + 1] = (ushort)(start[i] + (count[i] << (int)(16 - i)));
        jutbits = (uint)(16 - tablebits);
        for (i = 1; i <= (uint)tablebits; i++)
        {
            start[i] = (ushort)(start[i] >> (int)jutbits);
            weight[i] = (ushort)(1u << (int)(tablebits - i));
        }
        while (i <= 16) { weight[i] = (ushort)(1u << (int)(16 - i)); i++; }
        i = (uint)(start[tablebits + 1] >> (int)jutbits);
        if (i != 0)
        {
            k = 1u << tablebits;
            while (i != k && i < table.Length) table[i++] = 0;
        }
        avail = (uint)nchar;
        mask = 1u << (15 - tablebits);
        for (chv = 0; chv < (uint)nchar; chv++)
        {
            if ((len = bitlen[chv]) == 0) continue;
            if (len > 16) continue;
            nextcode = (uint)(start[len] + weight[len]);
            if (len <= (uint)tablebits)
            {
                for (i = start[len]; i < nextcode && i < table.Length; i++) table[i] = (ushort)chv;
            }
            else
            {
                k = start[len];
                ushort[] pa = table; int pi = (int)(k >> (int)jutbits);
                i = len - (uint)tablebits;
                while (i != 0)
                {
                    if (pi >= pa.Length) break;
                    if (pa[pi] == 0)
                    {
                        if (avail < right.Length) { right[avail] = left[avail] = 0; }
                        pa[pi] = (ushort)avail++;
                    }
                    int node = pa[pi];
                    if ((k & mask) != 0) { pa = right; pi = node; } else { pa = left; pi = node; }
                    k <<= 1; i--;
                }
                if (pi < pa.Length) pa[pi] = (ushort)chv;
            }
            start[len] = (ushort)nextcode;
        }
    }

    private void ReadPtLen(int nn, int nbit, int i_special)
    {
        int i, c, n;
        n = (int)GetBits(nbit);
        if (n == 0)
        {
            c = (int)GetBits(nbit);
            for (i = 0; i < nn; i++) pt_len[i] = 0;
            for (i = 0; i < 256; i++) pt_table[i] = (ushort)c;
        }
        else
        {
            i = 0;
            while (i < n && i < NPT)
            {
                c = bitbuf >> (BITBUFSIZ - 3);
                if (c == 7)
                {
                    uint mask = 1u << (BITBUFSIZ - 1 - 3);
                    while ((mask & bitbuf) != 0) { mask >>= 1; c++; }
                }
                FillBuf(c < 7 ? 3 : c - 3);
                pt_len[i++] = (byte)c;
                if (i == i_special)
                {
                    c = (int)GetBits(2);
                    while (--c >= 0 && i < NPT) pt_len[i++] = 0;
                }
            }
            while (i < nn) pt_len[i++] = 0;
            MakeTable(nn, pt_len, 8, pt_table);
        }
    }

    private void ReadCLen()
    {
        int i, c, n;
        n = (int)GetBits(CBIT);
        if (n == 0)
        {
            c = (int)GetBits(CBIT);
            for (i = 0; i < NC; i++) c_len[i] = 0;
            for (i = 0; i < 4096; i++) c_table[i] = (ushort)c;
        }
        else
        {
            i = 0;
            while (i < n && i < NC)
            {
                c = pt_table[bitbuf >> (BITBUFSIZ - 8)];
                if (c >= NT)
                {
                    uint mask = 1u << (BITBUFSIZ - 1 - 8);
                    do
                    {
                        c = (bitbuf & mask) != 0 ? right[c] : left[c];
                        mask >>= 1;
                    } while (c >= NT && mask != 0);
                }
                FillBuf(pt_len[c]);
                if (c <= 2)
                {
                    if (c == 0) c = 1;
                    else if (c == 1) c = (int)GetBits(4) + 3;
                    else c = (int)GetBits(CBIT) + 20;
                    while (--c >= 0 && i < NC) c_len[i++] = 0;
                }
                else c_len[i++] = (byte)(c - 2);
            }
            while (i < NC) c_len[i++] = 0;
            MakeTable(NC, c_len, 12, c_table);
        }
    }

    private uint DecodeC()
    {
        uint jj, mask;
        if (blocksize == 0)
        {
            blocksize = GetBits(16);
            if (blocksize == 0) return NC;
            ReadPtLen(NT, TBIT, 3);
            ReadCLen();
            ReadPtLen(NP, PBIT, -1);
        }
        blocksize--;
        jj = c_table[bitbuf >> (BITBUFSIZ - 12)];
        if (jj >= NC)
        {
            mask = 1u << (BITBUFSIZ - 1 - 12);
            do
            {
                jj = (bitbuf & mask) != 0 ? right[jj] : left[jj];
                mask >>= 1;
            } while (jj >= NC && mask != 0);
        }
        FillBuf(c_len[jj < NC ? jj : 0]);
        return jj;
    }

    private uint DecodeP()
    {
        uint jj, mask;
        jj = pt_table[bitbuf >> (BITBUFSIZ - 8)];
        if (jj >= NP)
        {
            mask = 1u << (BITBUFSIZ - 1 - 8);
            do
            {
                jj = (bitbuf & mask) != 0 ? right[jj] : left[jj];
                mask >>= 1;
            } while (jj >= NP && mask != 0);
        }
        FillBuf(pt_len[jj]);
        if (jj != 0) jj = (1u << (int)(jj - 1)) + GetBits((int)(jj - 1));
        return jj;
    }

    private uint Decode(uint count, byte[] buffer)
    {
        uint r = 0, c;
        while (--j >= 0)
        {
            buffer[r] = buffer[decI];
            decI = (decI + 1) & (DIC_SIZE - 1);
            if (++r == count) return r;
        }
        for (; ; )
        {
            c = DecodeC();
            if (c == NC) return r;
            if (c <= UCHAR_MAX)
            {
                buffer[r] = (byte)c;
                if (++r == count) return r;
            }
            else
            {
                j = (int)(c - (UCHAR_MAX + 1 - THRESHOLD));
                decI = (r - DecodeP() - 1) & (DIC_SIZE - 1);
                while (--j >= 0)
                {
                    buffer[r] = buffer[decI];
                    decI = (decI + 1) & (DIC_SIZE - 1);
                    if (++r == count) return r;
                }
            }
        }
    }

    public int Decompress(byte[] src, int srcAt, int srcsize, byte[] dst, int dstAt, int dstsize)
    {
        inBuf = src; inAt = srcAt; inIdx = 0; inSize = srcsize;
        TryByte();   // ultra 깃발 (창 크기는 고정이라 쓰지 않음)
        uint size_unpacked = (uint)(TryByteRaw(1) | TryByteRaw(2) << 8 | TryByteRaw(3) << 16 | TryByteRaw(4) << 24);
        inIdx = 5;
        int outIdx = 0;
        var ptr = new byte[DIC_SIZE];
        InitGetBits(); blocksize = 0; j = 0;
        int size = (int)size_unpacked;
        while (size > 0 && dstsize != 0)
        {
            int size_temp = size > DIC_SIZE ? DIC_SIZE : size;
            Decode((uint)size_temp, ptr);
            int w = dstsize >= size_temp ? size_temp : dstsize;
            Array.Copy(ptr, 0, dst, dstAt + outIdx, Math.Min(w, dst.Length - dstAt - outIdx));
            outIdx += w;
            dstsize -= w;
            size -= size_temp;
        }
        return (int)size_unpacked;
    }

    private int TryByteRaw(int i) { int a = inAt + i; return a < inBuf.Length ? inBuf[a] : 0; }
}
