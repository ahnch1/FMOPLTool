using System;
using System.IO;
using System.Text;

namespace AdlibComposer.Formats;

// AdPlug cff.cpp (Riven the Mage) · fmc.cpp (Riven the Mage) · adtrack.cpp (Simon Peter) — CmodPlayer를 물려받는 형식, LGPL 2.1을 옮긴 것 (이 파일도 LGPL 2.1).

/// <summary>CFF (BoomTracker 4, "&lt;CUD-FM-File&gt;", 묶음은 LZW "YsComp"). AdPlug cff.cpp.</summary>
public sealed class CffPlayer : AdPlugModPlayer
{
    private bool packed;
    private string title = "", author = "";
    public override string TypeName { get { return packed ? "BoomTracker 4, packed" : "BoomTracker 4"; } }
    public override string Title { get { return title; } }
    public override string Author { get { return author; } }

    private static readonly byte[] Sig = { (byte)'<', (byte)'C', (byte)'U', (byte)'D', (byte)'-', (byte)'F', (byte)'M', (byte)'-', (byte)'F', (byte)'i', (byte)'l', (byte)'e', (byte)'>', 0x1A, 0xDE, 0xE0 };

    private protected override void Parse(AdPlugReader f)
    {
        byte[] convInst = { 2, 1, 10, 9, 4, 3, 6, 5, 0, 8, 7 };
        int[] convNote = { 0x16B, 0x181, 0x198, 0x1B0, 0x1CA, 0x1E5, 0x202, 0x220, 0x241, 0x263, 0x287, 0x2AE };
        var id = f.Bytes(16);
        f.Byte();
        int size = (int)f.Int(2);
        packed = f.Byte() != 0;
        f.Ignore(12);
        for (int i = 0; i < 16; i++) if (id[i] != Sig[i]) throw new InvalidDataException("CFF 파일이 아닙니다 (<CUD-FM-File>이 없음).");
        if (size < 16) throw new InvalidDataException("CFF 자료가 너무 짧습니다.");
        var raw = new byte[size + 8];
        for (int i = 0; i < size; i++) raw[i] = (byte)f.Byte();
        byte[] module = raw;
        int moduleSize = size;
        if (packed)
        {
            module = new byte[0x10000];
            moduleSize = CffUnpacker.Unpack(raw, module);
        }
        if (moduleSize < 0x669 + 64 * 9 * 3 || Encoding.ASCII.GetString(module, 0x5E1, 31) != "CUD-FM-File - SEND A POSTCARD -")
            throw new InvalidDataException("CFF 모듈 자료가 이상합니다.");

        ReallocInstruments(47);
        ReallocOrder(64);
        ReallocPatterns(36, 64, 9);
        InitNotetable(convNote);
        InitTrackord();
        for (int i = 0; i < 47; i++)
            for (int j = 0; j < 11; j++) inst[i].data[convInst[j]] = module[i * 32 + j];
        nop = module[0x5E0];
        if (nop < 1 || nop > 36 || 0x669 + nop * 64 * 9 * 3 > moduleSize) throw new InvalidDataException("CFF 패턴 수가 이상합니다.");
        title = Str(module, 0x614, 20);
        author = Str(module, 0x600, 20);
        Array.Copy(module, 0x628, order, 0, 64);

        for (int i = 0, t = 0; i < nop; i++)
        {
            var old2 = new byte[9];
            for (int j = 0; j < 9; j++, t++)
                for (int k = 0; k < 64; k++)
                {
                    int e = 0x669 + ((i * 64 + k) * 9 + j) * 3;
                    byte b0 = module[e], b1 = module[e + 1], b2 = module[e + 2];
                    ref Track tr = ref tracks[t][k];
                    tr.note = b0 == 0x6D ? (byte)127 : b0;
                    if (b2 != 0) old2[j] = b2;
                    int inv = 0x3F - b2;
                    switch ((char)b1)
                    {
                        case 'I':
                            if (b2 < 47) tr.inst = (byte)(b2 + 1);
                            tr.param1 = tr.param2 = 0;
                            break;
                        case 'H':
                            tr.command = 7;
                            if (b2 < 16) { tr.param1 = 0x07; tr.param2 = 0x0D; }
                            break;
                        case 'A': tr.command = 19; tr.param1 = (byte)(b2 >> 4); tr.param2 = (byte)(b2 & 15); break;
                        case 'L': tr.command = 13; tr.param1 = (byte)(b2 >> 4); tr.param2 = (byte)(b2 & 15); break;
                        case 'K': tr.command = 11; tr.param1 = (byte)(b2 >> 4); tr.param2 = (byte)(b2 & 15); break;
                        case 'M': tr.command = 27; tr.param1 = (byte)(b2 >> 4); tr.param2 = (byte)(b2 & 15); break;
                        case 'C': tr.command = 21; tr.param1 = (byte)(inv >> 4); tr.param2 = (byte)(inv & 15); break;
                        case 'G': tr.command = 22; tr.param1 = (byte)(inv >> 4); tr.param2 = (byte)(inv & 15); break;
                        case 'B': tr.command = 25; tr.param1 = b2; tr.param2 = 0x0F; break;
                        case 'E': tr.command = 24; tr.param1 = (byte)(old2[j] >> 4); tr.param2 = (byte)(old2[j] & 15); break;
                        case 'F': tr.command = 23; tr.param1 = (byte)(old2[j] >> 4); tr.param2 = (byte)(old2[j] & 15); break;
                        case 'D':
                            tr.command = 14;
                            if ((old2[j] & 15) != 0) { tr.param1 = 5; tr.param2 = (byte)(old2[j] & 15); }
                            else { tr.param1 = 4; tr.param2 = (byte)(old2[j] >> 4); }
                            break;
                        case 'J': tr.param1 = (byte)(old2[j] >> 4); tr.param2 = (byte)(old2[j] & 15); break;
                    }
                }
        }

        restartpos = 0;
        if (order[0] >= 0x36) throw new InvalidDataException("CFF 순서표가 비었습니다.");
        for (length = 1; length < 64; length++)
        {
            if ((order[length] & 0x80) != 0) break;
            if (order[length] >= 36) throw new InvalidDataException("CFF 순서표가 패턴 밖을 가리킵니다.");
        }
        bpm = 0x7D;
    }

    public override void Rewind(int subsong)
    {
        base.Rewind(subsong);
        for (int i = 0; i < 9; i++)
        {
            channel[i].inst = (byte)i;
            channel[i].vol1 = (byte)(63 - (inst[i].data[10] & 63));
            channel[i].vol2 = (byte)(63 - (inst[i].data[9] & 63));
        }
    }

    /// <summary>"Lempel-Ziv-Tyr" (LZW + RLE). 실패면 0.</summary>
    private static class CffUnpacker
    {
        private static readonly byte[] Hdr = { (byte)'Y', (byte)'s', (byte)'C', (byte)'o', (byte)'m', (byte)'p', 7, (byte)'C', (byte)'U', (byte)'D', (byte)'1', (byte)'9', (byte)'9', (byte)'7', 0x1A, 0x04 };

        public static int Unpack(byte[] ibuf, byte[] obuf)
        {
            for (int i = 0; i < 16; i++) if (i >= ibuf.Length || ibuf[i] != Hdr[i]) return 0;
            var st = new State(ibuf, obuf);
            try { return st.Run() ? st.Olen : 0; }
            catch (IndexOutOfRangeException) { return 0; }
        }

        private sealed class State
        {
            private readonly byte[] input, output;
            private int ipos = 16;
            public int Olen;
            private int codeLength, bitsLeft, heapLength, dictLength;
            private ulong bitsBuffer;
            private readonly byte[] heap = new byte[0x10000];
            private readonly int[] dict = new int[0x8000];
            private readonly byte[] theString = new byte[256];

            public State(byte[] i, byte[] o) { input = i; output = o; }

            private long GetCode(int bitlength)
            {
                ulong bits = bitsBuffer;
                while (bitsLeft < bitlength)
                {
                    bits |= (ulong)(ipos < input.Length ? input[ipos] : 0) << bitsLeft;
                    ipos++;
                    bitsLeft += 8;
                }
                long code = (long)(bits & ((1UL << bitlength) - 1));
                bitsBuffer = (uint)(bits >> bitlength);
                bitsLeft -= bitlength;
                return code;
            }
            private long GetCode() { return GetCode(codeLength); }

            private void TranslateCode(long code, byte[] s)
            {
                if (code >= 0x104 + dictLength) { s[0] = s[1] = 0; }
                else if (code >= 0x104) { int d = dict[code - 0x104]; Array.Copy(heap, d, s, 0, heap[d] + 1); }
                else { s[0] = 1; s[1] = (byte)((code - 4) & 0xFF); }
            }

            private bool PutString(byte[] src, int at, int length)
            {
                if (Olen + length > 0x10000) return false;
                Array.Copy(src, at, output, Olen, length);
                Olen += length;
                return true;
            }
            private bool PutString() { return PutString(theString, 1, theString[0]); }

            private bool StartBlock()
            {
                codeLength = 9; bitsBuffer = 0; bitsLeft = 0; heapLength = 0; dictLength = 0;
                return StartString();
            }
            private bool StartString() { TranslateCode(GetCode(), theString); return PutString(); }

            private void ExpandDictionary(byte[] s)
            {
                if (s[0] >= 0xF0 || heapLength + s[0] + 1 > 0x10000) return;
                Array.Copy(s, 0, heap, heapLength, s[0] + 1);
                dict[dictLength++] = heapLength;
                heapLength += s[0] + 1;
            }

            private bool Fail() { Olen = 0; return false; }

            public bool Run()
            {
                if (!StartBlock()) return Fail();
                var temp = new byte[256];
                for (; ; )
                {
                    long newCode = GetCode();
                    switch (newCode)
                    {
                        case 0x00: return true;
                        case 0x01: if (!StartBlock()) return Fail(); break;
                        case 0x02:
                            codeLength++;
                            if (codeLength > 16) return Fail();
                            break;
                        case 0x03:
                            {
                                int repeatLength = (int)GetCode(2) + 1;
                                int length = 4 << (int)GetCode(2);
                                long repeatCounter = GetCode(length);
                                long end = Olen + repeatCounter * repeatLength;
                                if (repeatLength > Olen || repeatCounter > 0x10000 || end > 0x10000) return Fail();
                                while (Olen < end)
                                    if (!PutString(output, Olen - repeatLength, repeatLength)) return Fail();
                                if (!StartString()) return Fail();
                            }
                            break;
                        default:
                            if (newCode >= 0x104 + dictLength) theString[++theString[0]] = theString[1];
                            else
                            {
                                TranslateCode(newCode, temp);
                                theString[++theString[0]] = temp[1];
                            }
                            ExpandDictionary(theString);
                            TranslateCode(newCode, theString);
                            if (!PutString()) return Fail();
                            break;
                    }
                }
            }
        }
    }
}

/// <summary>SNG (Faust Music Creator, "FMC!"). AdPlug fmc.cpp.</summary>
public sealed class FmcPlayer : AdPlugModPlayer
{
    private string title = "";
    public override string TypeName { get { return "Faust Music Creator"; } }
    public override string Title { get { return title; } }
    public override float Refresh { get { return 50.0f; } }

    private protected override void Parse(AdPlugReader f)
    {
        byte[] convFx = { 0, 1, 2, 3, 4, 8, 255, 255, 255, 255, 26, 11, 12, 13, 14, 15 };
        string id = Encoding.ASCII.GetString(f.Bytes(4));
        var t20 = f.Bytes(21);
        int numchan = f.Byte();
        if (id != "FMC!" || numchan < 1 || numchan > 32) throw new InvalidDataException("FMC 파일이 아닙니다 (FMC!가 없음).");
        title = Str(t20, 0, 20);
        ReallocInstruments(32);
        ReallocOrder(256);
        ReallocPatterns(64, 64, numchan);
        InitTrackord();
        for (int i = 0; i < 256; i++) order[i] = (byte)f.Byte();
        f.Ignore(2);
        var ins = new byte[32][];
        for (int i = 0; i < 32; i++) { ins[i] = f.Bytes(27); f.Ignore(21); }
        int t = 0;
        for (int i = 0; i < 64; i++)
        {
            if (f.AtEof) break;
            for (int j = 0; j < numchan; j++)
            {
                for (int k = 0; k < 64; k++)
                {
                    int b0 = f.Byte(), b1 = f.Byte(), b2 = f.Byte();
                    ref Track tr = ref tracks[t][k];
                    tr.note = (byte)(b0 & 0x7F);
                    tr.inst = (byte)(((b0 & 0x80) >> 3) + (b1 >> 4) + 1);
                    tr.command = convFx[b1 & 0x0F];
                    tr.param1 = (byte)(b2 >> 4);
                    tr.param2 = (byte)(b2 & 0x0F);
                    if (tr.command == 0x0E) tr.param1 = 3;
                    if (tr.command == 0x1A)
                    {
                        if (tr.param1 > tr.param2) { tr.param1 -= tr.param2; tr.param2 = 0; }
                        else { tr.param2 -= tr.param1; tr.param1 = 0; }
                    }
                }
                t++;
            }
        }
        for (int i = 0; i < 31; i++) BuildInst(i, ins[i]);
        activechan = (long)(((0xffffffffUL >> (32 - numchan)) << (32 - numchan)) & 0xffffffffUL);
        nop = (ushort)(t / numchan);
        if (nop == 0) throw new InvalidDataException("FMC 패턴 자료가 없습니다.");
        restartpos = 0;
        for (length = 0; length < 256; length++)
        {
            if (order[length] >= 0xFE) break;
            if (order[length] >= nop) throw new InvalidDataException("FMC 순서표가 패턴 밖을 가리킵니다.");
        }
        flags = Faust;
    }

    // s: synthesis, feedback, 모듈레이터 12 (attack decay sustain release volume ksl multi wave sus ksr vib trem), 캐리어 12, pitch_shift
    private void BuildInst(int i, byte[] s)
    {
        var d = inst[i].data;
        const int m = 2, c = 14;
        d[0] = (byte)(((s[0] & 1) ^ 1) | ((s[1] & 7) << 1));
        d[3] = (byte)(((s[m] & 15) << 4) | (s[m + 1] & 15));
        d[5] = (byte)(((15 - (s[m + 2] & 15)) << 4) | (s[m + 3] & 15));
        d[9] = (byte)((63 - (s[m + 4] & 63)) | ((s[m + 5] & 3) << 6));
        d[1] = (byte)((s[m + 6] & 15) | ((s[m + 8] & 1) << 5) | ((s[m + 9] & 1) << 4) | ((s[m + 10] & 1) << 6) | ((s[m + 11] & 1) << 7));
        d[7] = (byte)(s[m + 7] & 3);
        d[4] = (byte)(((s[c] & 15) << 4) | (s[c + 1] & 15));
        d[6] = (byte)(((15 - (s[c + 2] & 15)) << 4) | (s[c + 3] & 15));
        d[10] = (byte)((63 - (s[c + 4] & 63)) | ((s[c + 5] & 3) << 6));
        d[2] = (byte)((s[c + 6] & 15) | ((s[c + 8] & 1) << 5) | ((s[c + 9] & 1) << 4) | ((s[c + 10] & 1) << 6) | ((s[c + 11] & 1) << 7));
        d[8] = (byte)(s[c + 7] & 3);
        inst[i].slide = (sbyte)s[26];
    }
}

/// <summary>SNG (Adlib Tracker 1.0, 36000바이트 + 같은 이름 .ins 468바이트). AdPlug adtrack.cpp.</summary>
public sealed class AdtrackPlayer : AdPlugModPlayer
{
    /// <summary>같은 이름의 .ins 파일 내용 (없으면 Load가 실패).</summary>
    public byte[] Ins;
    public override string TypeName { get { return "Adlib Tracker 1.0"; } }
    public override float Refresh { get { return 18.2f; } }

    public static byte[] FindIns(string sngPath)
    {
        string dir = Path.GetDirectoryName(Path.GetFullPath(sngPath)) ?? "";
        string want = Path.GetFileNameWithoutExtension(sngPath) + ".ins";
        if (!Directory.Exists(dir)) return null;
        foreach (var x in Directory.GetFiles(dir))
            if (string.Equals(Path.GetFileName(x), want, StringComparison.OrdinalIgnoreCase)) return File.ReadAllBytes(x);
        return null;
    }

    private protected override void Parse(AdPlugReader f)
    {
        if (f.Length != 36000) throw new InvalidDataException("Adlib Tracker SNG가 아닙니다 (36000바이트가 아님).");
        if (Ins == null || Ins.Length != 468) throw new FileNotFoundException("Adlib Tracker SNG는 같은 이름의 .ins (468바이트)가 필요합니다.");
        ReallocPatterns(1, 1000, 9); ReallocInstruments(9); ReallocOrder(1);
        InitTrackord(); flags = NoKeyOn;
        order[0] = 0; length = 1; restartpos = 0; bpm = 120; initspeed = 3;
        var fi = new AdPlugReader(Ins);
        for (int i = 0; i < 9; i++)
        {
            var op = new int[2, 13];
            for (int j = 0; j < 2; j++) for (int k = 0; k < 13; k++) op[j, k] = (int)fi.Int(2);
            ConvertInstrument(i, op);
        }
        for (int rwp = 0; rwp < 1000; rwp++)
            for (int chp = 0; chp < 9; chp++)
            {
                int n0 = f.Byte(), n1 = f.Byte(), octave = f.Byte();
                f.Byte();
                int pnote;
                switch (n0)
                {
                    case 'C': pnote = n1 == '#' ? 2 : 1; break;
                    case 'D': pnote = n1 == '#' ? 4 : 3; break;
                    case 'E': pnote = 5; break;
                    case 'F': pnote = n1 == '#' ? 7 : 6; break;
                    case 'G': pnote = n1 == '#' ? 9 : 8; break;
                    case 'A': pnote = n1 == '#' ? 11 : 10; break;
                    case 'B': pnote = 12; break;
                    case 0:
                        if (n1 != 0) throw new InvalidDataException("Adlib Tracker SNG 음표가 이상합니다.");
                        tracks[chp][rwp].note = 127;
                        continue;
                    default: throw new InvalidDataException("Adlib Tracker SNG 음표가 이상합니다.");
                }
                tracks[chp][rwp].note = (byte)(pnote + octave * 12);
                tracks[chp][rwp].inst = (byte)(chp + 1);
            }
    }

    // op[j, k]: j = 0 모듈레이터 · 1 캐리어, k = appampmod, appvib, maintsuslvl, keybscale, octave, freqrisevollvldn, softness, attack, decay, release, sustain, feedback, waveform
    private void ConvertInstrument(int n, int[,] op)
    {
        const int Car = 1, Mod = 0;
        var d = inst[n].data;
        d[2] = (byte)((op[Car, 0] != 0 ? 0x80 : 0) + (op[Car, 1] != 0 ? 0x40 : 0) + (op[Car, 2] != 0 ? 0x20 : 0) + (op[Car, 3] != 0 ? 0x10 : 0) + ((op[Car, 4] + 1) & 0xffff));
        d[1] = (byte)((op[Mod, 0] != 0 ? 0x80 : 0) + (op[Mod, 1] != 0 ? 0x40 : 0) + (op[Mod, 2] != 0 ? 0x20 : 0) + (op[Mod, 3] != 0 ? 0x10 : 0) + ((op[Mod, 4] + 1) & 0xffff));
        d[10] = (byte)(((op[Car, 5] & 3) << 6) + (op[Car, 6] & 63));
        d[9] = (byte)(((op[Mod, 5] & 3) << 6) + (op[Mod, 6] & 63));
        d[4] = (byte)(((op[Car, 7] & 0x0f) << 4) + (op[Car, 8] & 0x0f));
        d[3] = (byte)(((op[Mod, 7] & 0x0f) << 4) + (op[Mod, 8] & 0x0f));
        d[6] = (byte)(((op[Car, 9] & 0x0f) << 4) + (op[Car, 10] & 0x0f));
        d[5] = (byte)(((op[Mod, 9] & 0x0f) << 4) + (op[Mod, 10] & 0x0f));
        d[0] = (byte)((op[Car, 11] & 7) << 1);
        d[8] = (byte)(op[Car, 12] & 3);
        d[7] = (byte)(op[Mod, 12] & 3);
    }
}
