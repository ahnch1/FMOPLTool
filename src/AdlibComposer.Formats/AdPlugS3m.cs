using System;
using System.IO;
using System.Text;

namespace AdlibComposer.Formats;

// AdPlug s3m.cpp (Simon Peter) · dmo.cpp (Riven the Mage) — LGPL 2.1을 옮긴 것 (이 파일도 LGPL 2.1).

/// <summary>
/// AdPlug Cs3mPlayer — S3M의 AdLib 악기 채널만 OPL2로 (트래커 화면 · Jukebox의 S3M 재생은 <c>TrackerModule</c>이 따로 함).
/// 여기서는 DMO (TwinTeam, S3M을 묶은 것)의 바탕이고, AdPlug testref 대조용으로 S3M도 읽는다.
/// </summary>
public class AdPlugS3mPlayer : OplPlayer
{
    private static readonly sbyte[] ChnResolv =
    {
        -1, -1, -1, -1, -1, -1, -1, -1, -1, -1, -1, -1, -1, -1, -1, -1,
         0,  1,  2,  3,  4,  5,  6,  7,  8, -1, -1, -1, -1, -1, -1, -1
    };
    private static readonly ushort[] NoteTable = { 340, 363, 385, 408, 432, 458, 485, 514, 544, 577, 611, 647 };
    private static readonly byte[] VibratoTab = { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16, 16, 15, 14, 13, 12, 11, 10, 9, 8, 7, 6, 5, 4, 3, 2, 1 };
    private static readonly byte[] OpTable = { 0x00, 0x01, 0x02, 0x08, 0x09, 0x0a, 0x10, 0x11, 0x12 };

    protected sealed class Inst
    {
        public byte type, d00, d01, d02, d03, d04, d05, d06, d07, d08, d09, d0a, d0b, volume, dsk;
        public string name = "";
    }
    protected struct Event { public byte note, oct, instrument, volume, command, info; }
    private sealed class Chan
    {
        public ushort freq, nextfreq;
        public byte oct, vol, inst, fx, info, dualinfo, key, nextoct, trigger, note;
    }

    protected string songName = "";
    protected int ordnum, insnum, patnum, cwtv;
    protected byte initSpeed, initTempo;
    protected readonly byte[] chanset = new byte[32];
    protected readonly Inst[] inst = new Inst[99];
    protected readonly Event[,,] pattern = new Event[99, 64, 32];
    protected readonly byte[] orders = new byte[256];
    private readonly Chan[] channel = new Chan[9];
    private byte crow, ord, speed, tempo, del, songend, loopstart, loopcnt;

    public AdPlugS3mPlayer()
    {
        for (int i = 0; i < 256; i++) orders[i] = 0xff;
        for (int i = 0; i < 99; i++)
        {
            inst[i] = new Inst();
            for (int j = 0; j < 64; j++)
                for (int k = 0; k < 32; k++) pattern[i, j, k] = new Event { note = 0xff, oct = 0xff, volume = 0xff, command = 0xff };
        }
        for (int i = 0; i < 9; i++) channel[i] = new Chan();
    }

    public override string TypeName
    {
        get
        {
            switch (cwtv)
            {
                case 0x1300: return "Scream Tracker 3.00";
                case 0x1301: return "Scream Tracker 3.01";
                case 0x1303: return "Scream Tracker 3.03";
                case 0x1320: return "Scream Tracker 3.20";
            }
            return "Scream Tracker 3.??";
        }
    }
    public override string Title { get { return songName; } }
    public override float Refresh { get { return tempo / 2.5f; } }

    protected static string CStr(byte[] b)
    {
        int n = 0;
        while (n < b.Length && b[n] != 0) n++;
        return KoreanText.ShiftJis.GetString(b, 0, n).Trim();
    }

    public override void Load(byte[] data)
    {
        var f = new AdPlugReader(data);
        var name = f.Bytes(28);
        int id = f.Byte(), type = f.Byte();
        f.Ignore(2);
        ordnum = (int)f.Int(2); insnum = (int)f.Int(2); patnum = (int)f.Int(2);
        f.Int(2);
        cwtv = (int)f.Int(2);
        f.Int(2);
        string scrm = Encoding.ASCII.GetString(f.Bytes(4));
        f.Byte();
        initSpeed = (byte)f.Byte(); initTempo = (byte)f.Byte();
        f.Ignore(3 + 8 + 2);
        for (int i = 0; i < 32; i++) chanset[i] = (byte)f.Byte();
        if (id != 0x1a || type != 16 || scrm != "SCRM" || ordnum > 256 || insnum > 99 || patnum > 99)
            throw new InvalidDataException("S3M 파일이 아닙니다.");
        songName = CStr(name);
        for (int i = 0; i < ordnum; i++) orders[i] = (byte)f.Byte();
        var insptr = new int[insnum]; var pattptr = new int[patnum];
        for (int i = 0; i < insnum; i++) insptr[i] = (int)f.Int(2);
        for (int i = 0; i < patnum; i++) pattptr[i] = (int)f.Int(2);
        int adlibins = 0;
        for (int i = 0; i < insnum; i++)
        {
            f.Seek(insptr[i] * 16);
            if (f.Error) throw new InvalidDataException("S3M 악기 위치가 이상합니다.");
            var n = inst[i];
            n.type = (byte)f.Byte();
            f.Ignore(15);
            n.d00 = (byte)f.Byte(); n.d01 = (byte)f.Byte(); n.d02 = (byte)f.Byte(); n.d03 = (byte)f.Byte();
            n.d04 = (byte)f.Byte(); n.d05 = (byte)f.Byte(); n.d06 = (byte)f.Byte(); n.d07 = (byte)f.Byte();
            n.d08 = (byte)f.Byte(); n.d09 = (byte)f.Byte(); n.d0a = (byte)f.Byte(); n.d0b = (byte)f.Byte();
            n.volume = (byte)f.Byte(); n.dsk = (byte)f.Byte();
            f.Ignore(2 + 4 + 12);
            n.name = CStr(f.Bytes(28));
            string scri = Encoding.ASCII.GetString(f.Bytes(4));
            if (n.type >= 2)
            {
                adlibins++;
                if (scri != "SCRI") throw new InvalidDataException("S3M AdLib 악기 표시 (SCRI)가 없습니다.");
            }
        }
        if (adlibins == 0) throw new InvalidDataException("S3M에 AdLib 악기가 없습니다.");
        for (int i = 0; i < patnum; i++)
        {
            f.Seek(pattptr[i] * 16);
            if (f.Error) throw new InvalidDataException("S3M 패턴 위치가 이상합니다.");
            LoadPattern(i, f, (int)f.Int(2));
        }
        Rewind(0);
    }

    private protected int LoadPattern(int pat, AdPlugReader f, int length)
    {
        int count = 0;
        int Read() { return count++ < length ? f.Byte() & 0xff : 0; }
        for (int row = 0; row < 64 && count < length; row++)
        {
            int token;
            while ((token = Read()) != 0)
            {
                ref Event ev = ref pattern[pat, row, token & 0x1f];
                if ((token & 0x20) != 0)
                {
                    int val = Read();
                    ev.note = (byte)(val & 0x0f);
                    ev.oct = (byte)(val >> 4);
                    ev.instrument = (byte)Read();
                }
                if ((token & 0x40) != 0) ev.volume = (byte)Read();
                if ((token & 0x80) != 0) { ev.command = (byte)Read(); ev.info = (byte)Read(); }
            }
        }
        return count;
    }

    public override bool Update()
    {
        for (int realchan = 0; realchan < 9; realchan++)
        {
            var c = channel[realchan];
            byte info = c.info;
            switch (c.fx)
            {
                case 4: VolSlide(realchan, info); break;
                case 5:
                    if (info == 0xf0 || info <= 0xe0) { SlideDown(realchan, info); SetFreq(realchan); }
                    break;
                case 6:
                    if (info == 0xf0 || info <= 0xe0) { SlideUp(realchan, info); SetFreq(realchan); }
                    break;
                case 7: TonePortamento(realchan, c.dualinfo); break;
                case 8: Vibrato(realchan, c.dualinfo); break;
                case 10:
                    c.nextfreq = c.freq;
                    c.nextoct = c.oct;
                    switch (c.trigger)
                    {
                        case 0: c.freq = NoteTable[c.note % 12]; break;
                        case 1: c.freq = NoteTable[(c.note + (info >> 4)) % 12]; c.oct = (byte)(c.oct + (c.note + (info >> 4)) / 12); break;
                        case 2: c.freq = NoteTable[(c.note + (info & 0x0f)) % 12]; c.oct = (byte)(c.oct + (c.note + (info & 0x0f)) / 12); break;
                    }
                    if (++c.trigger > 2) c.trigger = 0;
                    SetFreq(realchan);
                    c.freq = c.nextfreq;
                    c.oct = c.nextoct;
                    break;
                case 11: Vibrato(realchan, c.dualinfo); VolSlide(realchan, info); break;
                case 12: TonePortamento(realchan, c.dualinfo); VolSlide(realchan, info); break;
                case 21: Vibrato(realchan, (byte)(info / 4)); break;
            }
        }

        if (del != 0) { del--; return songend == 0; }

        byte pattnr;
        for (int end = 0; ;)
        {
            pattnr = ord < ordnum ? orders[ord] : (byte)0xff;
            if (pattnr < patnum) break;
            bool toEnd = pattnr == 0xff;
            if (!toEnd)
            {
                if (ord + 1 < ordnum) { ord++; continue; }
            }
            ord = 0;
            songend = 1;
            if (end++ != 0) return songend == 0;
        }

        bool pattbreak = false;
        byte row = crow;
        for (int chan = 0; chan < 32; chan++)
        {
            int realchan = (chanset[chan] & 0x80) != 0 ? -1 : ChnResolv[chanset[chan] & 0x1f];
            if (realchan < 0) continue;
            var c = channel[realchan];
            Event ev = pattern[pattnr, row, chan];
            bool donote = false;

            if (ev.note < 12)
            {
                if (ev.command == 7 || ev.command == 12) { c.nextfreq = NoteTable[ev.note]; c.nextoct = ev.oct; }
                else
                {
                    c.note = ev.note;
                    c.freq = NoteTable[ev.note];
                    c.oct = ev.oct;
                    c.key = 1;
                    donote = true;
                }
            }
            if (ev.note == 14) { c.key = 0; SetFreq(realchan); }
            if ((c.fx != 8 && c.fx != 11) && (ev.command == 8 || ev.command == 11)) { c.nextfreq = c.freq; c.nextoct = c.oct; }
            if (ev.note >= 14 && (c.fx == 8 || c.fx == 11) && (ev.command != 8 && ev.command != 11))
            {
                c.freq = c.nextfreq;
                c.oct = c.nextoct;
                SetFreq(realchan);
            }
            if (ev.instrument > 0 && ev.instrument <= insnum)
            {
                c.inst = (byte)(ev.instrument - 1);
                c.vol = Math.Min(inst[c.inst].volume, (byte)63);
                if (ev.command != 7) donote = true;
            }
            c.fx = ev.command;
            if (ev.info != 0) c.info = ev.info;
            switch (c.fx) { case 1: case 2: case 3: case 20: c.info = ev.info; break; }
            if (donote) PlayNote(realchan);
            if (ev.volume != 0xff)
            {
                c.vol = Math.Min(ev.volume, (byte)63);
                SetVolume(realchan);
            }

            byte info = c.info, infoL = (byte)(info & 0x0f), infoH = (byte)(info >> 4);
            switch (c.fx)
            {
                case 1: speed = info; break;
                case 2:
                    if (info <= ord) songend = 1;
                    ord = info; crow = 0; pattbreak = true;
                    break;
                case 3:
                    if (!pattbreak)
                    {
                        crow = info;
                        if (++ord == 0) songend = 1;
                        pattbreak = true;
                    }
                    break;
                case 4:
                    if (info > 0xf0) c.vol = (byte)Math.Max(c.vol - infoL, 0);
                    if (infoL == 0x0f && infoH != 0) c.vol = (byte)Math.Min(c.vol + infoH, 63);
                    SetVolume(realchan);
                    break;
                case 5:
                    if (info > 0xf0) { SlideDown(realchan, infoL); SetFreq(realchan); }
                    if (info > 0xe0 && info < 0xf0) { SlideDown(realchan, (byte)(infoL / 4)); SetFreq(realchan); }
                    break;
                case 6:
                    if (info > 0xf0) { SlideUp(realchan, infoL); SetFreq(realchan); }
                    if (info > 0xe0 && info < 0xf0) { SlideUp(realchan, (byte)(infoL / 4)); SetFreq(realchan); }
                    break;
                case 7:
                case 8:
                    if (ev.info != 0) c.dualinfo = info;
                    break;
                case 10: c.trigger = 0; break;
                case 19:
                    if (info == 0xb0) loopstart = row;
                    else if (infoH == 0xb)
                    {
                        if (loopcnt == 0) { loopcnt = infoL; crow = loopstart; pattbreak = true; }
                        else if (--loopcnt > 0) { crow = loopstart; pattbreak = true; }
                    }
                    if (infoH == 0xe) del = (byte)(speed * infoL - 1);
                    break;
                case 20: tempo = info; break;
            }
        }

        if (del == 0) del = (byte)(speed - 1);
        if (!pattbreak)
        {
            if (++crow > 63)
            {
                crow = 0;
                if (++ord == 0) songend = 1;
                loopstart = 0;
            }
        }
        return songend == 0;
    }

    private void VolSlide(int realchan, byte info)
    {
        var c = channel[realchan];
        if (info <= 0x0f) c.vol = (byte)Math.Max(c.vol - info, 0);
        if ((info & 0x0f) == 0) c.vol = (byte)Math.Min((c.vol + info) >> 4, 63);
        SetVolume(realchan);
    }

    public override void Rewind(int subsong)
    {
        songend = 0; ord = 0; crow = 0;
        tempo = initTempo; speed = initSpeed;
        del = 0; loopstart = 0; loopcnt = 0;
        for (int i = 0; i < 9; i++) channel[i] = new Chan();
        Opl.Init();
        Opl.Write(1, 32);
    }

    private void SetVolume(int chan)
    {
        var instr = inst[channel[chan].inst];
        int op = OpTable[chan], vol = channel[chan].vol;
        Opl.Write(0x43 + op, (63 * 63 - (~instr.d03 & 63) * vol) / 63 + (instr.d03 & 192));
        if ((instr.d0a & 1) != 0) Opl.Write(0x40 + op, (63 * 63 - (~instr.d02 & 63) * vol) / 63 + (instr.d02 & 192));
    }

    private void SetFreq(int chan)
    {
        var c = channel[chan];
        Opl.Write(0xa0 + chan, c.freq & 0xff);
        Opl.Write(0xb0 + chan, ((c.freq >> 8) & 0x03) + ((c.oct << 2) & 0x1c) + (c.key != 0 ? 0x20 : 0));
    }

    private void PlayNote(int chan)
    {
        var instr = inst[channel[chan].inst];
        int op = OpTable[chan];
        Opl.Write(0xb0 + chan, 0);
        Opl.Write(0x20 + op, instr.d00); Opl.Write(0x23 + op, instr.d01);
        Opl.Write(0x40 + op, instr.d02); Opl.Write(0x43 + op, instr.d03);
        Opl.Write(0x60 + op, instr.d04); Opl.Write(0x63 + op, instr.d05);
        Opl.Write(0x80 + op, instr.d06); Opl.Write(0x83 + op, instr.d07);
        Opl.Write(0xe0 + op, instr.d08); Opl.Write(0xe3 + op, instr.d09);
        Opl.Write(0xc0 + chan, instr.d0a);
        channel[chan].key = 1;
        SetFreq(chan);
    }

    private void SlideDown(int chan, byte amount)
    {
        var c = channel[chan];
        if (c.freq > 340 + amount) c.freq = (ushort)(c.freq - amount);
        else if (c.oct > 0) { c.oct--; c.freq = 684; }
        else c.freq = 340;
    }

    private void SlideUp(int chan, byte amount)
    {
        var c = channel[chan];
        if (c.freq + amount < 686) c.freq = (ushort)(c.freq + amount);
        else if (c.oct < 7) { c.oct++; c.freq = 341; }
        else c.freq = 686;
    }

    private void Vibrato(int chan, byte info)
    {
        var c = channel[chan];
        int spd = info >> 4, depth = 16 - (info & 0x0f) / 2;
        for (int i = 0; i < spd; i++)
        {
            c.trigger = (byte)((c.trigger + 1) % 64);
            if (c.trigger >= 16 && c.trigger < 48) SlideDown(chan, (byte)(VibratoTab[c.trigger - 16] / depth));
            else if (c.trigger < 16) SlideUp(chan, (byte)(VibratoTab[c.trigger + 16] / depth));
            else SlideUp(chan, (byte)(VibratoTab[c.trigger - 48] / depth));
        }
        SetFreq(chan);
    }

    private void TonePortamento(int chan, byte info)
    {
        var c = channel[chan];
        if (c.freq + (c.oct << 10) < c.nextfreq + (c.nextoct << 10)) SlideUp(chan, info);
        if (c.freq + (c.oct << 10) > c.nextfreq + (c.nextoct << 10)) SlideDown(chan, info);
        SetFreq(chan);
    }
}

/// <summary>DMO (TwinTeam — 암호 · LZ77로 묶은 S3M, Benjamin Gerardin 곡). AdPlug dmo.cpp.</summary>
public sealed class DmoPlayer : AdPlugS3mPlayer
{
    private const int HeaderSize = 12;
    public override string TypeName { get { return "TwinTeam (packed S3M)"; } }
    public override string Author { get { return "Benjamin GERARDIN"; } }

    private static int Word(byte[] a, int i) { return i + 1 < a.Length ? a[i] | a[i + 1] << 8 : 0; }
    private static uint Dword(byte[] a, int i) { return (uint)(Word(a, i) | Word(a, i + 2) << 16); }

    private sealed class Unpacker
    {
        private uint bseed;
        private ushort Brand(ushort range)
        {
            bseed *= 0x08088405U;
            bseed++;
            return (ushort)((ulong)bseed * range >> 32);
        }

        public bool Decrypt(byte[] buf, int len)
        {
            if (len < HeaderSize) return false;
            bseed = Dword(buf, 0);
            uint seed = 0;
            for (int i = 0; i <= Word(buf, 4); i++) seed += Brand(0xffff);
            bseed = seed ^ Dword(buf, 6);
            if (Word(buf, 10) != Brand(0xffff)) return false;
            for (int i = HeaderSize; i < len; i++) buf[i] ^= (byte)Brand(0x100);
            buf[len - 2] = buf[len - 1] = 0;
            return true;
        }

        private static long UnpackBlock(byte[] ib, int ipos0, int ilen, byte[] ob, int obase, int olen)
        {
            int ipos = 0, opos = 0;
            while (ipos < ilen)
            {
                int cpy = 0, ofs = 0, lit = 0;
                int code = ib[ipos0 + ipos++];
                int par1 = ipos < ilen ? ib[ipos0 + ipos] : 0;
                int par2 = ipos + 1 < ilen ? ib[ipos0 + ipos + 1] : 0;
                switch (code >> 6)
                {
                    case 0: lit = (code & 0x3F) + 1; break;
                    case 1:
                        ipos++;
                        ofs = ((code & 0x3F) << 3) + ((par1 & 0xE0) >> 5) + 1;
                        cpy = (par1 & 0x1F) + 3;
                        break;
                    case 2:
                        ipos++;
                        ofs = ((code & 0x3F) << 1) + (par1 >> 7) + 1;
                        cpy = ((par1 & 0x70) >> 4) + 3;
                        lit = par1 & 0x0F;
                        break;
                    case 3:
                        ipos += 2;
                        ofs = ((code & 0x3F) << 7) + (par1 >> 1);
                        cpy = ((par1 & 0x01) << 4) + (par2 >> 4) + 4;
                        lit = par2 & 0x0F;
                        break;
                }
                if (ipos + lit > ilen || opos + cpy + lit > olen || ofs > opos) return -1;
                for (int i = 0; i < cpy; i++) ob[obase + opos + i] = ob[obase + opos - ofs + i];
                opos += cpy;
                while (lit-- > 0) ob[obase + opos++] = ib[ipos0 + ipos++];
            }
            return opos;
        }

        public static int Unpack(byte[] ib, int inputsize, byte[] ob, int outputsize)
        {
            if (inputsize < HeaderSize + 2) return 0;
            int blockCount = Word(ib, HeaderSize);
            int blockStart = HeaderSize + 2 + 2 * blockCount;
            if (inputsize < blockStart) return 0;
            int lenAt = HeaderSize + 2, at = blockStart;
            inputsize -= blockStart;
            int olen = 0;
            for (int i = 0; i < blockCount; i++)
            {
                int blen = Word(ib, lenAt + 2 * i);
                if (blen < 2 || blen > inputsize) return 0;
                int bul = Word(ib, at);
                if (UnpackBlock(ib, at + 2, blen - 2, ob, olen, outputsize - olen) != bul) return 0;
                olen += bul;
                at += blen;
                inputsize -= blen;
            }
            return olen;
        }
    }

    public override void Load(byte[] data)
    {
        var u = new Unpacker();
        var chk = new byte[16];
        Array.Copy(data, chk, Math.Min(16, data.Length));
        if (data.Length < 16 || !u.Decrypt(chk, 16)) throw new InvalidDataException("DMO (TwinTeam) 파일이 아닙니다.");
        var packed = (byte[])data.Clone();
        u = new Unpacker();
        u.Decrypt(packed, packed.Length);
        int unpackedLength = 0x2000 * Word(packed, 12);
        var module = new byte[unpackedLength];
        if (Unpacker.Unpack(packed, packed.Length, module, unpackedLength) == 0) throw new InvalidDataException("DMO 풀기에 실패했습니다.");
        if (unpackedLength < 22 || Encoding.ASCII.GetString(module, 0, 22) != "TwinTeam Module File\r\n") throw new InvalidDataException("DMO 풀린 자료에 TwinTeam 표시가 없습니다.");

        var f = new AdPlugReader(module);
        f.Ignore(22);
        var name = f.Bytes(28); name[27] = 0;
        songName = CStr(name);
        f.Ignore(2);
        ordnum = (int)f.Int(2); insnum = (int)f.Int(2); patnum = (int)f.Int(2);
        f.Ignore(2);
        initSpeed = (byte)f.Int(2); initTempo = (byte)f.Int(2);
        cwtv = 0;
        if (ordnum >= 256 || insnum > 99 || patnum > 99) throw new InvalidDataException("DMO 머리말 값이 이상합니다.");
        for (int i = 0; i < 32; i++) chanset[i] = 0xFF;
        for (int i = 0; i < 9; i++) chanset[i] = (byte)(0x10 + i);
        f.Ignore(32);
        for (int i = 0; i < 256; i++) orders[i] = (byte)f.Byte();
        orders[ordnum] = 0xFF;
        var patlen = new int[100];
        for (int i = 0; i < 100; i++) patlen[i] = (int)f.Int(2);
        for (int i = 0; i < insnum; i++)
        {
            var n = inst[i] = new Inst();
            var nm = f.Bytes(28); nm[27] = 0; n.name = CStr(nm);
            n.volume = (byte)f.Byte(); n.dsk = (byte)f.Byte();
            f.Ignore(4);
            n.type = (byte)f.Byte();
            n.d00 = (byte)f.Byte(); n.d01 = (byte)f.Byte(); n.d02 = (byte)f.Byte(); n.d03 = (byte)f.Byte();
            n.d04 = (byte)f.Byte(); n.d05 = (byte)f.Byte(); n.d06 = (byte)f.Byte(); n.d07 = (byte)f.Byte();
            n.d08 = (byte)f.Byte(); n.d09 = (byte)f.Byte(); n.d0a = (byte)f.Byte(); n.d0b = (byte)f.Byte();
        }
        for (int i = 0; i < patnum; i++)
        {
            int cur = f.Pos;
            LoadPattern(i, f, patlen[i]);
            f.Seek(cur + patlen[i]);
        }
        Rewind(0);
    }
}
