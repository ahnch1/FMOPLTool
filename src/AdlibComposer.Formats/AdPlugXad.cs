using System;
using System.IO;
using System.Text;

namespace AdlibComposer.Formats;

// AdPlug xad.cpp · bmf.cpp · flash.cpp · hybrid.cpp · hyp.cpp · psi.cpp · rat.cpp (Riven the Mage) — LGPL 2.1을 옮긴 것 (이 파일도 LGPL 2.1).

/// <summary>
/// XAD ("XAD!" 머리말 80바이트 + 데모 · 크랙트로에서 뜯은 곡). 머리말의 fmt가 재생기를 고른다: 1 HYP · 2 PSI · 3 FLASH · 4 BMF · 5 RAT · 6 HYBRID.
/// BMF는 머리말 없이 "BMF"로 시작하는 파일도 받는다. AdPlug xad.cpp.
/// </summary>
public abstract class XadPlayer : OplPlayer
{
    protected const int HYP = 1, PSI = 2, FLASH = 3, BMF = 4, RAT = 5, HYBRID = 6;
    protected byte[] tune = new byte[0];
    protected int tuneSize;
    protected int fmt;
    protected string xadTitle = "", xadAuthor = "";
    protected byte xadSpeed;
    protected bool playing, looping;
    protected byte speed, speedCounter;
    protected readonly byte[] adlib = new byte[256];

    public override string Title { get { return xadTitle; } }
    public override string Author { get { return xadAuthor; } }

    protected static string CStr(byte[] b, int at, int n)
    {
        int len = 0;
        while (len < n && at + len < b.Length && b[at + len] != 0) len++;
        return KoreanText.ShiftJis.GetString(b, at, len).Trim();
    }

    /// <summary>tune 안 바이트 (밖이면 0 — 원본은 버퍼 밖을 읽던 곳).</summary>
    protected byte T(int i) { return i >= 0 && i < tune.Length ? tune[i] : (byte)0; }
    protected int T16(int i) { return T(i) | T(i + 1) << 8; }

    public override void Load(byte[] data)
    {
        var f = new AdPlugReader(data);
        uint id = (uint)f.Int(4);
        var title = f.Bytes(36);
        var author = f.Bytes(36);
        fmt = (int)f.Int(2);
        xadSpeed = (byte)f.Byte();
        f.Byte();
        bool header = true;
        if (id != 0x21444158)
        {
            if ((id & 0xFFFFFF) == 4607298) { header = false; fmt = BMF; }
            if (header) throw new InvalidDataException("XAD 파일이 아닙니다 (XAD!가 없음).");
        }
        if (!header)
        {
            xadTitle = xadAuthor = "";
            xadSpeed = 0;
            tuneSize = data.Length;
            tune = (byte[])data.Clone();
        }
        else
        {
            if (data.Length <= 80) throw new InvalidDataException("XAD 자료가 없습니다.");
            xadTitle = CStr(title, 0, 36);
            xadAuthor = CStr(author, 0, 36);
            tuneSize = data.Length - 80;
            tune = new byte[tuneSize];
            Array.Copy(data, 80, tune, 0, tuneSize);
        }
        if (!XadLoad()) throw new InvalidDataException("XAD 형식 " + fmt + "은 이 재생기 (" + TypeName + ")가 아닙니다.");
        Rewind(0);
    }

    protected abstract bool XadLoad();
    protected abstract void XadRewind(int subsong);
    protected abstract void XadUpdate();

    public override void Rewind(int subsong)
    {
        Opl.Init();
        speed = xadSpeed;
        speedCounter = 1;
        playing = true;
        looping = false;
        XadRewind(subsong);
    }

    public override bool Update()
    {
        if (--speedCounter == 0)
        {
            speedCounter = speed;
            XadUpdate();
        }
        return playing && !looping;
    }

    protected void OplWrite(int reg, int val)
    {
        adlib[reg & 0xff] = (byte)val;
        Opl.Write(reg, val);
    }
}

/// <summary>XAD BMF (Easy AdLib / BMF Adlib Tracker 0.9b · 1.1 · 1.2). AdPlug bmf.cpp.</summary>
public sealed class XadBmfPlayer : XadPlayer
{
    private const int BMF0_9B = 0, BMF1_1 = 1, BMF1_2 = 2;
    private static readonly byte[] Regs =
    {
        0x20, 0x23, 0x40, 0x43, 0x60, 0x63, 0x80, 0x83, 0xA0, 0xB0, 0xC0, 0xE0, 0xE3,
        0x21, 0x24, 0x41, 0x44, 0x61, 0x64, 0x81, 0x84, 0xA1, 0xB1, 0xC1, 0xE1, 0xE4,
        0x22, 0x25, 0x42, 0x45, 0x62, 0x65, 0x82, 0x85, 0xA2, 0xB2, 0xC2, 0xE2, 0xE5,
        0x28, 0x2B, 0x48, 0x4B, 0x68, 0x6B, 0x88, 0x8B, 0xA3, 0xB3, 0xC3, 0xE8, 0xEB,
        0x29, 0x2C, 0x49, 0x4C, 0x69, 0x6C, 0x89, 0x8C, 0xA4, 0xB4, 0xC4, 0xE9, 0xEC,
        0x2A, 0x2D, 0x4A, 0x4D, 0x6A, 0x6D, 0x8A, 0x8D, 0xA5, 0xB5, 0xC5, 0xEA, 0xED,
        0x30, 0x33, 0x50, 0x53, 0x70, 0x73, 0x90, 0x93, 0xA6, 0xB6, 0xC6, 0xF0, 0xF3,
        0x31, 0x34, 0x51, 0x54, 0x71, 0x74, 0x91, 0x94, 0xA7, 0xB7, 0xC7, 0xF1, 0xF4,
        0x32, 0x35, 0x52, 0x55, 0x72, 0x75, 0x92, 0x95, 0xA8, 0xB8, 0xC8, 0xF2, 0xF5
    };
    private static readonly ushort[] Notes = { 0x157, 0x16B, 0x181, 0x198, 0x1B0, 0x1CA, 0x1E5, 0x202, 0x220, 0x241, 0x263, 0x287 };
    private static readonly ushort[] Notes2 = { 0x159, 0x16D, 0x183, 0x19A, 0x1B2, 0x1CC, 0x1E8, 0x205, 0x223, 0x244, 0x267, 0x28B };
    private static readonly byte[] DefaultInstrument = { 0x01, 0x01, 0x3F, 0x3F, 0x00, 0x00, 0xF0, 0xF0, 0x00, 0x00, 0x00, 0x00, 0x00 };
    private const int StreamLen = 1024;

    private struct Ev { public byte note, delay, volume, instrument, cmd, cmd_data; }

    private int version;
    private float timer;
    private byte bmfSpeed;
    private string title = "", author = "";
    private readonly byte[][] instData = new byte[32][];
    private readonly Ev[] streams = new Ev[9 * StreamLen];   // 원본 streams[9][1024]처럼 이어진 배열 (끝 없는 흐름이 다음 채널로 넘어가는 것까지 같게)
    private int activeStreams;
    private readonly ushort[] chPos = new ushort[9], chLoopPos = new ushort[9];
    private readonly byte[] chDelay = new byte[9], chLoopCnt = new byte[9];

    public XadBmfPlayer() { for (int i = 0; i < 32; i++) instData[i] = new byte[13]; }

    public override string TypeName { get { return "xad: BMF Adlib Tracker"; } }
    public override string Title { get { return title; } }
    public override string Author { get { return author; } }
    public override float Refresh { get { return timer; } }

    private static int StrLen(byte[] b, int at, int max) { int n = 0; while (n < max && b[at + n] != 0) n++; return n; }

    protected override bool XadLoad()
    {
        if (fmt != BMF || tuneSize < 6) return false;
        int ptr = 0;
        string sig = Encoding.ASCII.GetString(tune, 0, 6);
        if (sig == "BMF1.2") { version = BMF1_2; timer = 70.0f; ptr = 6; }
        else if (sig == "BMF1.1") { version = BMF1_1; timer = 68.5f; ptr = 6; }
        else { version = BMF0_9B; timer = 18.2f; }

        if (version > BMF0_9B)
        {
            int len = StrLen(tune, ptr, tuneSize - ptr);
            if (ptr + len == tuneSize) return false;
            title = CStr(tune, ptr, Math.Min(len, 35));
            ptr += len + 1;
            len = StrLen(tune, ptr, tuneSize - ptr);
            if (ptr + len == tuneSize) return false;
            author = CStr(tune, ptr, Math.Min(len, 35));
            ptr += len + 1;
        }
        else { title = xadTitle; author = xadAuthor; }

        if (tuneSize - ptr < 1) return false;
        bmfSpeed = tune[ptr++];
        if (version == BMF0_9B) bmfSpeed = (byte)(bmfSpeed / 3);

        if (version > BMF0_9B)
        {
            if (tuneSize - ptr < 4) return false;
            uint iflags = (uint)(tune[ptr] << 24 | tune[ptr + 1] << 16 | tune[ptr + 2] << 8 | tune[ptr + 3]);
            ptr += 4;
            for (int i = 0; i < 32; i++)
            {
                if ((iflags & (1u << (31 - i))) != 0)
                {
                    if (tuneSize - ptr < 24) return false;
                    Array.Copy(tune, ptr + 11, instData[i], 0, 13);
                    ptr += 24;
                }
                else if (version == BMF1_1) Array.Copy(DefaultInstrument, instData[i], 13);
                else Array.Clear(instData[i], 0, 13);
            }
        }
        else
        {
            ptr = 6;
            if (tuneSize - ptr < 32 * 15) return false;
            foreach (var d in instData) Array.Clear(d, 0, 13);
            for (int i = 0; i < 32; i++)
            {
                int ip = ptr + 15 * i;
                if (tune[ip] < 32) Array.Copy(tune, ip + 2, instData[tune[ip]], 0, 13);
                else break;
            }
            ptr += 32 * 15;
        }

        if (version > BMF0_9B)
        {
            if (tuneSize - ptr < 4) return false;
            uint sflags = (uint)(tune[ptr] << 24 | tune[ptr + 1] << 16 | tune[ptr + 2] << 8 | tune[ptr + 3]);
            ptr += 4;
            for (int i = 0; i < 9; i++)
                if ((sflags & (1u << (31 - i))) != 0)
                {
                    long len = ConvertStream(ptr, i, tuneSize - ptr);
                    if (len < 0) return false;
                    ptr += (int)len;
                }
                else streams[i * StreamLen].cmd = 0xFF;
        }
        else
        {
            if (tune[5] > 9) return false;
            for (int i = 0; i < tune[5]; i++)
            {
                long len = ConvertStream(ptr, i, tuneSize - ptr);
                if (len < 0) return false;
                ptr += (int)len;
            }
            for (int i = tune[5]; i < 9; i++) streams[i * StreamLen].cmd = 0xFF;
        }
        return true;
    }

    protected override void XadRewind(int subsong)
    {
        Array.Clear(chPos, 0, 9); Array.Clear(chLoopPos, 0, 9); Array.Clear(chDelay, 0, 9); Array.Clear(chLoopCnt, 0, 9);
        speed = bmfSpeed;
        activeStreams = 9;
        if (version > BMF0_9B)
        {
            OplWrite(0x01, 0x20);
            if (version == BMF1_1)
            {
                for (int i = 0; i < 9; i++)
                    for (int j = 0; j < 13; j++) OplWrite(Regs[13 * i + j], DefaultInstrument[j]);
            }
            else if (version == BMF1_2)
                for (int i = 0x20; i < 0x100; i++) OplWrite(i, 0xFF);
        }
        OplWrite(0x08, 0x00);
        OplWrite(0xBD, 0xC0);
    }

    private Ev Stream(int i, int pos) { int a = i * StreamLen + pos; return a < streams.Length ? streams[a] : new Ev { cmd = 0xFF }; }

    protected override void XadUpdate()
    {
        for (int i = 0; i < 9; i++)
        {
            if (chPos[i] == 0xFFFF) continue;
            if (chDelay[i] != 0) { chDelay[i]--; continue; }

            Ev ev;
            bool ended = false;
            for (int guard = 0; ; guard++)
            {
                ev = Stream(i, chPos[i]);
                if (ev.cmd == 0xFF || guard > 100000) { chPos[i] = 0xFFFF; activeStreams--; ended = true; break; }
                if (ev.cmd == 0xFE) { chLoopPos[i] = ++chPos[i]; chLoopCnt[i] = ev.cmd_data; continue; }
                if (ev.cmd == 0xFD)
                {
                    if (chLoopCnt[i] != 0) { chPos[i] = chLoopPos[i]; chLoopCnt[i]--; }
                    else chPos[i]++;
                    continue;
                }
                break;
            }
            if (ended) continue;

            if (ev.cmd == 0x01)
            {
                int reg = Regs[13 * i + 2];
                OplWrite(reg, (adlib[reg] | 0x3F) - ev.cmd_data);
            }
            else if (ev.cmd == 0x10)
            {
                speed = ev.cmd_data;
                speedCounter = speed;
            }

            chDelay[i] = ev.delay;

            if (ev.instrument != 0)
            {
                int ins = (byte)(ev.instrument - 1);
                if (version != BMF1_1) OplWrite(0xB0 + i, adlib[0xB0 + i] & 0xDF);
                var d = ins < 32 ? instData[ins] : new byte[13];
                for (int j = 0; j < 13; j++) OplWrite(Regs[13 * i + j], d[j]);
            }

            if (ev.volume != 0)
            {
                byte vol = (byte)(ev.volume - 1);
                int reg = Regs[13 * i + 3];
                OplWrite(reg, (adlib[reg] | 0x3F) - vol);
            }

            if (ev.note != 0)
            {
                int note = ev.note - 1;
                int freq = 0;
                OplWrite(0xB0 + i, adlib[0xB0 + i] & 0xDF);
                if (version == BMF1_1) { if (note < 0x60) freq = Notes2[note % 12]; }
                else if (note != 0x7E) freq = Notes[note % 12];
                if (freq != 0)
                {
                    OplWrite(0xB0 + i, (freq >> 8) | ((note / 12) << 2) | 0x20);
                    OplWrite(0xA0 + i, freq & 0xFF);
                }
            }
            chPos[i]++;
        }

        if (activeStreams == 0)
        {
            for (int j = 0; j < 9; j++) chPos[j] = 0;
            activeStreams = 9;
            looping = true;
        }
    }

    private long ConvertStream(int start, int channel, int size)
    {
        int s = start, end = start + size;
        const int lastPos = StreamLen - 1;
        for (int pos = 0; pos <= lastPos; )
        {
            ref Ev ev = ref streams[channel * StreamLen + pos];
            ev = default;
            if (end - s < 1) return -1;
            switch (tune[s])
            {
                case 0xFE:
                    ev.cmd = 0xFF;
                    s++;
                    pos = lastPos + 1;
                    break;
                case 0xFC:
                    ev.cmd = 0xFE;
                    if (end - s < 2) return -1;
                    ev.cmd_data = (byte)((tune[s + 1] & (version == BMF0_9B ? 0x7F : 0x3F)) - 1);
                    s += 2;
                    break;
                case 0x7D:
                    ev.cmd = 0xFD;
                    s++;
                    break;
                default:
                    ev.note = (byte)(tune[s] & 0x7F);
                    if ((tune[s++] & 0x80) == 0) break;
                    if (end - s < 1) return -1;
                    if ((tune[s] & 0x80) != 0)
                    {
                        ev.delay = (byte)(tune[s] & 0x3F);
                        if ((tune[s++] & 0x40) == 0) break;
                    }
                    if (end - s < 1) return -1;
                    if (0x40 <= tune[s]) { ev.volume = (byte)(tune[s] - 0x40 + 1); s++; }
                    else if (0x20 <= tune[s] && tune[s] <= 0x3F) { ev.instrument = (byte)(tune[s] - 0x20 + 1); s++; }
                    else
                    {
                        if (version == BMF0_9B) s++;
                        else if (version == BMF1_2)
                        {
                            if (0x01 <= tune[s] && tune[s] <= 0x06)
                            {
                                if (end - s < 2) return -1;
                                switch (tune[s])
                                {
                                    case 0x01: ev.cmd = 0x01; ev.cmd_data = tune[s + 1]; break;
                                    case 0x04: ev.cmd = 0x10; ev.cmd_data = tune[s + 1]; break;
                                    case 0x05:
                                    case 0x06: ev.volume = (byte)(tune[s + 1] + 1); break;
                                }
                                s += 2;
                            }
                        }
                    }
                    break;
            }
            if (pos < lastPos) pos++;
            else if (pos == lastPos) { /* 넘치는 흐름: 마지막 칸에 덮어쓰며 끝 표시까지 읽음 */ }
        }
        return s - start;
    }
}

/// <summary>XAD FLASH (Lunatic Asylum BBStro, Flash / Logic Design). AdPlug flash.cpp.</summary>
public sealed class XadFlashPlayer : XadPlayer
{
    private static readonly byte[,] Regs =
    {
        { 0x23, 0x20, 0x43, 0x40, 0x63, 0x60, 0x83, 0x80, 0xC0, 0xE3, 0xE0 },
        { 0x24, 0x21, 0x44, 0x41, 0x64, 0x61, 0x84, 0x81, 0xC1, 0xE4, 0xE1 },
        { 0x25, 0x22, 0x45, 0x42, 0x65, 0x62, 0x85, 0x82, 0xC2, 0xE5, 0xE2 },
        { 0x2B, 0x28, 0x4B, 0x48, 0x6B, 0x68, 0x8B, 0x88, 0xC3, 0xEB, 0xE8 },
        { 0x2C, 0x29, 0x4C, 0x49, 0x6C, 0x69, 0x8C, 0x89, 0xC4, 0xEC, 0xE9 },
        { 0x2D, 0x2A, 0x4D, 0x4A, 0x6D, 0x6A, 0x8D, 0x8A, 0xC5, 0xED, 0xEA },
        { 0x33, 0x30, 0x53, 0x50, 0x73, 0x70, 0x93, 0x90, 0xC6, 0xF3, 0xF0 },
        { 0x34, 0x31, 0x54, 0x51, 0x74, 0x71, 0x94, 0x91, 0xC7, 0xF4, 0xF1 },
        { 0x35, 0x32, 0x55, 0x52, 0x75, 0x72, 0x95, 0x92, 0xC8, 0xF5, 0xF2 }
    };
    private static readonly ushort[] Notes = { 0x157, 0x16B, 0x181, 0x198, 0x1B0, 0x1CA, 0x1E5, 0x202, 0x220, 0x241, 0x263, 0x287 };
    private byte orderPos, patternPos;

    public override string TypeName { get { return "xad: flash player"; } }
    public override float Refresh { get { return 17.5f; } }

    protected override bool XadLoad() { return fmt == FLASH && tuneSize >= 0x633 + 18; }

    protected override void XadRewind(int subsong)
    {
        speed = xadSpeed;
        orderPos = 0; patternPos = 0;
        OplWrite(0x08, 0x00);
        OplWrite(0xBD, 0x00);
        for (int i = 0; i < 9; i++) { OplWrite(0xA0 + i, 0x00); OplWrite(0xB0 + i, 0x00); }
        for (int i = 0; i < 9; i++)
            for (int j = 0; j < 11; j++) OplWrite(Regs[i, j], T(i * 12 + j));
    }

    protected override void XadUpdate()
    {
        const int order = 0x600;
        ushort eventPos = (ushort)(0x633 + T(order + orderPos) * 1152 + patternPos * 18);
        for (int i = 0; i < 9; i++)
        {
            if (eventPos > tuneSize - 2) { patternPos = 0x3F; break; }
            byte b0 = T(eventPos++), b1 = T(eventPos++);
            if (b0 == 0x80)
            {
                if (b1 < 0x80)
                    for (int j = 0; j < 11; j++) OplWrite(Regs[i, j], T(b1 * 12 + j));
                continue;
            }
            sbyte slide = 0;
            int fx = b1 >> 4, fxp = b1 & 0x0F;
            switch (fx)
            {
                case 0x0: if (b1 == 0x01) patternPos = 0x3F; break;
                case 0x1: slide = (sbyte)(fxp << 1); break;
                case 0x2: slide = (sbyte)-(fxp << 1); break;
                case 0xA: OplWrite(Regs[i, 2], fxp << 2); break;
                case 0xB: OplWrite(Regs[i, 3], fxp << 2); break;
                case 0xC: OplWrite(Regs[i, 2], fxp << 2); OplWrite(Regs[i, 3], fxp << 2); break;
                case 0xF: speed = (byte)(fxp + 1); break;
            }
            if (b0 != 0)
            {
                OplWrite(0xA0 + i, adlib[0xA0 + i]);
                OplWrite(0xB0 + i, adlib[0xB0 + i] & 0xDF);
                if (b0 != 0x7F)
                {
                    int note = (byte)(b0 - 1) % 12, octave = (byte)(b0 - 1) / 12;
                    ushort freq = (ushort)(Notes[note] | (octave << 10) | 0x2000);
                    OplWrite(0xA0 + i, freq & 0xFF);
                    OplWrite(0xB0 + i, freq >> 8);
                }
            }
            if (slide != 0)
            {
                ushort freq = (ushort)((adlib[0xB0 + i] << 8) + adlib[0xA0 + i]);
                freq = (ushort)(freq + slide);
                OplWrite(0xA0 + i, freq & 0xFF);
                OplWrite(0xB0 + i, freq >> 8);
            }
        }
        patternPos++;
        if (patternPos >= 0x40)
        {
            patternPos = 0;
            orderPos++;
            if (orderPos > 0x33 || T(order + orderPos) == 0xFF) { orderPos = 0; looping = true; }
        }
    }
}

/// <summary>XAD HYBRID (Domark — MiG-29M Super Fulcrum). AdPlug hybrid.cpp.</summary>
public sealed class XadHybridPlayer : XadPlayer
{
    private static readonly byte[] Regs =
    {
        0xE0, 0x60, 0x80, 0x20, 0x40, 0xE3, 0x63, 0x83, 0x23, 0x43, 0xC0,
        0xE1, 0x61, 0x81, 0x21, 0x41, 0xE4, 0x64, 0x84, 0x24, 0x44, 0xC1,
        0xE2, 0x62, 0x82, 0x22, 0x42, 0xE5, 0x65, 0x85, 0x25, 0x45, 0xC2,
        0xE8, 0x68, 0x88, 0x28, 0x48, 0xEB, 0x6B, 0x8B, 0x2B, 0x4B, 0xC3,
        0xE9, 0x69, 0x89, 0x29, 0x49, 0xEC, 0x6C, 0x8C, 0x2C, 0x4C, 0xC4,
        0xEA, 0x6A, 0x8A, 0x2A, 0x4A, 0xED, 0x6D, 0x8D, 0x2D, 0x4D, 0xC5,
        0xF0, 0x70, 0x90, 0x30, 0x50, 0xF3, 0x73, 0x93, 0x33, 0x53, 0xC6,
        0xF1, 0x71, 0x91, 0x31, 0x51, 0xF4, 0x74, 0x94, 0x34, 0x54, 0xC7,
        0xF2, 0x72, 0x92, 0x32, 0x52, 0xF5, 0x75, 0x95, 0x35, 0x55, 0xC8
    };
    private static readonly ushort[] Notes =
    {
        0x0000, 0x0000,
        0x016B, 0x0181, 0x0198, 0x01B0, 0x01CA, 0x01E5, 0x0202, 0x0220, 0x0241, 0x0263, 0x0287, 0x02AE,
        0x056B, 0x0581, 0x0598, 0x05B0, 0x05CA, 0x05E5, 0x0602, 0x0620, 0x0641, 0x0663, 0x0687, 0x06AE,
        0x096B, 0x0981, 0x0998, 0x09B0, 0x09CA, 0x09E5, 0x0A02, 0x0A20, 0x0A41, 0x0A63, 0x0A87, 0x0AAE,
        0x0D6B, 0x0D81, 0x0D98, 0x0DB0, 0x0DCA, 0x0DE5, 0x0E02, 0x0E20, 0x0E41, 0x0E63, 0x0E87, 0x0EAE,
        0x116B, 0x1181, 0x1198, 0x11B0, 0x11CA, 0x11E5, 0x1202, 0x1220, 0x1241, 0x1263, 0x1287, 0x12AE,
        0x156B, 0x1581, 0x1598, 0x15B0, 0x15CA, 0x15E5, 0x1602, 0x1620, 0x1641, 0x1663, 0x1687, 0x16AE,
        0x196B, 0x1981, 0x1998, 0x19B0, 0x19CA, 0x19E5, 0x1A02, 0x1A20, 0x1A41, 0x1A63, 0x1A87, 0x1AAE,
        0x1D6B, 0x1D81, 0x1D98, 0x1DB0, 0x1DCA, 0x1DE5, 0x1E02, 0x1E20, 0x1E41, 0x1E63, 0x1E87, 0x1EAE
    };
    private const int OrderAt = 0x1D4;
    private byte orderPos, patternPos, hybSpeed, hybSpeedCounter;
    private readonly ushort[] freq = new ushort[9], freqSlide = new ushort[9];

    public override string TypeName { get { return "xad: Domark Player"; } }
    public override float Refresh
    {
        get
        {
            switch (hybSpeed)
            {
                case 2: return 34.0f;
                case 5: return 42.0f;
                case 6: return 43.0f;
                case 7: return 44.0f;
                default: return 50.0f;
            }
        }
    }

    protected override bool XadLoad() { return fmt == HYBRID; }

    protected override void XadRewind(int subsong)
    {
        orderPos = 0; patternPos = 0;
        hybSpeed = 6; hybSpeedCounter = 1;
        speed = 1;
        for (int i = 0; i < 9; i++) { freq[i] = 0x2000; freqSlide[i] = 0; }
        OplWrite(0x01, 0x20);
        OplWrite(0xBD, 0x40);
        OplWrite(0x08, 0x00);
        for (int i = 0; i < 9; i++)
        {
            for (int j = 0; j < 11; j++) OplWrite(Regs[i * 11 + j], 0x00);
            OplWrite(0xA0 + i, 0x00);
            OplWrite(0xB0 + i, 0x20);
        }
    }

    protected override void XadUpdate()
    {
        if (--hybSpeedCounter == 0)
        {
            hybSpeedCounter = hybSpeed;
            byte patpos = patternPos, ordpos = orderPos;
            for (int i = 0; i < 9; i++)
            {
                int pos = 0xADE + T(OrderAt + orderPos * 9 + i) * 64 * 2 + patpos * 2;
                ushort ev = (ushort)((T(pos + 1) << 8) + T(pos));
                int note = ev >> 9, ins = (ev & 0x01F0) >> 4, slide = ev & 0x000F;
                switch (note)
                {
                    case 0x7D: hybSpeed = (byte)(ev & 0xFF); break;
                    case 0x7E:
                        orderPos = (byte)(ev & 0xFF);
                        patternPos = 0x3F;
                        if (orderPos <= ordpos) looping = true;
                        break;
                    case 0x7F: patternPos = 0x3F; break;
                    default:
                        if (ins != 0)
                            for (int j = 0; j < 11; j++) OplWrite(Regs[i * 11 + j], T((ins - 1) * 18 + 7 + j));
                        if (note != 0) { freq[i] = note < Notes.Length ? Notes[note] : (ushort)0; freqSlide[i] = 0; }
                        if (slide != 0) freqSlide[i] = (ushort)(-(slide >> 3) * (slide & 7) * 2);
                        if ((freq[i] & 0x2000) == 0)
                        {
                            OplWrite(0xA0 + i, freq[i] & 0xFF);
                            OplWrite(0xB0 + i, freq[i] >> 8);
                            freq[i] |= 0x2000;
                            OplWrite(0xA0 + i, freq[i] & 0xFF);
                            OplWrite(0xB0 + i, freq[i] >> 8);
                        }
                        break;
                }
            }
            patternPos++;
            if (patternPos >= 0x40) { patternPos = 0; orderPos++; }
        }

        for (int i = 0; i < 9; i++)
            if (freqSlide[i] != 0)
            {
                freq[i] = (ushort)((((freq[i] & 0x1FFF) + freqSlide[i]) & 0x1FFF) | 0x2000);
                OplWrite(0xA0 + i, freq[i] & 0xFF);
                OplWrite(0xB0 + i, freq[i] >> 8);
            }
    }
}

/// <summary>XAD HYP (Hypnosis — Eiserne Front BBStro). AdPlug hyp.cpp.</summary>
public sealed class XadHypPlayer : XadPlayer
{
    private static readonly byte[] Regs =
    {
        0x20, 0x23, 0x40, 0x43, 0x60, 0x63, 0x80, 0x83, 0xA0, 0xB0, 0xC0,
        0x21, 0x24, 0x41, 0x44, 0x61, 0x64, 0x81, 0x84, 0xA1, 0xB1, 0xC1,
        0x22, 0x25, 0x42, 0x45, 0x62, 0x65, 0x82, 0x85, 0xA2, 0xB2, 0xC2,
        0x28, 0x2B, 0x48, 0x4B, 0x68, 0x6B, 0x88, 0x8B, 0xA3, 0xB3, 0xC3,
        0x29, 0x2C, 0x49, 0x4C, 0x69, 0x6C, 0x89, 0x8C, 0xA4, 0xB4, 0xC4,
        0x2A, 0x2D, 0x4A, 0x4D, 0x6A, 0x6D, 0x8A, 0x8D, 0xA5, 0xB5, 0xC5,
        0x30, 0x33, 0x50, 0x53, 0x70, 0x73, 0x90, 0x93, 0xA6, 0xB6, 0xC6,
        0x31, 0x34, 0x51, 0x54, 0x71, 0x74, 0x91, 0x94, 0xA7, 0xB7, 0xC7,
        0x32, 0x35, 0x52, 0x55, 0x72, 0x75, 0x92, 0x95, 0xA8, 0xB8, 0xC8
    };
    private static readonly ushort[] Notes =
    {
        0x0000,
        0x0956, 0x096B, 0x0980, 0x0998, 0x09B1, 0x09C9, 0x09E5, 0x0A03, 0x0A21,
        0x0A41, 0x0A63, 0x0A86, 0x0D56, 0x0D6B, 0x0D80, 0x0D98, 0x0DB1, 0x0DC9,
        0x0DE5, 0x0E03, 0x0E21, 0x0E41, 0x0E63, 0x0E86, 0x1156, 0x116B, 0x1180,
        0x1198, 0x11B1, 0x11C9, 0x11E5, 0x1203, 0x1221, 0x1241, 0x1263, 0x1286,
        0x1556, 0x156B, 0x1580, 0x1598, 0x15B1, 0x15C9, 0x15E5, 0x1603, 0x1621,
        0x1641, 0x1663, 0x1686, 0x1956, 0x196B, 0x1980, 0x1998, 0x19B1, 0x19C9,
        0x19E5, 0x1A03, 0x1A21, 0x1A41, 0x1A63, 0x1A86, 0x1D56, 0x1D6B, 0x1D80,
        0x1D98, 0x1DB1, 0x1DC9, 0x1DE5, 0x1E03, 0x1E21, 0x1E41, 0x1E63, 0x1E86
    };
    private ushort pointer;

    public override string TypeName { get { return "xad: hypnosis player"; } }
    public override float Refresh { get { return 60.0f; } }

    protected override bool XadLoad() { return fmt == HYP && tuneSize >= 0x69 + 9; }

    protected override void XadRewind(int subsong)
    {
        speed = T(5);
        OplWrite(0xBD, 0xC0);
        for (int i = 0; i < 9; i++) adlib[0xB0 + i] = 0;
        for (int i = 0; i < 99; i++) OplWrite(Regs[i], T(6 + i));
        pointer = 0x69;
    }

    protected override void XadUpdate()
    {
        for (int i = 0; i < 9; i++)
        {
            byte ev = T(pointer++);
            if (ev != 0)
            {
                ushort freq = Notes[ev & 0x3F];
                OplWrite(0xB0 + i, adlib[0xB0 + i]);
                if ((ev & 0x40) == 0)
                {
                    OplWrite(0xA0 + i, freq & 0xFF);
                    OplWrite(0xB0 + i, (freq >> 8) | 0x20);
                }
                adlib[0xB0 + i] &= 0xDF;
            }
        }
        pointer += 3;
        if (pointer > tuneSize - 9) { pointer = 0x69; looping = true; }
    }
}

/// <summary>XAD PSI (Psi / Future Crew — Power Grid · Forbidden Dreams · Mystical Runes BBStro). AdPlug psi.cpp.</summary>
public sealed class XadPsiPlayer : XadPlayer
{
    private const int NChannels = 8;
    private static readonly byte[,] Regs =
    {
        { 0x20, 0x23, 0x40, 0x43, 0x60, 0x63, 0x80, 0x83, 0xE0, 0xE3, 0xC0 },
        { 0x21, 0x24, 0x41, 0x44, 0x61, 0x64, 0x81, 0x84, 0xE1, 0xE4, 0xC1 },
        { 0x22, 0x25, 0x42, 0x45, 0x62, 0x65, 0x82, 0x85, 0xE2, 0xE5, 0xC2 },
        { 0x28, 0x2B, 0x48, 0x4B, 0x68, 0x6B, 0x88, 0x8B, 0xE8, 0xEB, 0xC3 },
        { 0x29, 0x2C, 0x49, 0x4C, 0x69, 0x6C, 0x89, 0x8C, 0xE9, 0xEC, 0xC4 },
        { 0x2A, 0x2D, 0x4A, 0x4D, 0x6A, 0x6D, 0x8A, 0x8D, 0xEA, 0xED, 0xC5 },
        { 0x30, 0x33, 0x50, 0x53, 0x70, 0x73, 0x90, 0x93, 0xF0, 0xF3, 0xC6 },
        { 0x31, 0x34, 0x51, 0x54, 0x71, 0x74, 0x91, 0x94, 0xF1, 0xF4, 0xC7 },
        { 0x32, 0x35, 0x52, 0x55, 0x72, 0x75, 0x92, 0x95, 0xF2, 0xF5, 0xC8 },
    };
    private static readonly byte[] NoteHi = { 0x21, 0x21, 0x21, 0x21, 0x21, 0x21, 0x22, 0x22, 0x22, 0x22, 0x22, 0x23, 0, 0, 0, 0 };
    private static readonly byte[] NoteLo = { 0x6B, 0x81, 0x98, 0xB0, 0xCA, 0xE5, 0x02, 0x20, 0x41, 0x63, 0x87, 0x64, 0, 0, 0, 0 };
    private int instrPtr, seqPtr;
    private readonly byte[] noteDelay = new byte[NChannels], noteCurDelay = new byte[NChannels];
    private readonly ushort[] ptr = new ushort[NChannels];
    private int loopFlags;

    public override string TypeName { get { return "xad: psi player"; } }
    public override float Refresh { get { return 70.0f; } }

    protected override bool XadLoad()
    {
        if (fmt != PSI || tuneSize < 4) return false;
        instrPtr = T16(0); seqPtr = T16(2);
        if (instrPtr + NChannels * 2 >= tuneSize || seqPtr + NChannels * 4 >= tuneSize) return false;
        for (int i = 0; i < NChannels * 2; i += 2) if (T16(instrPtr + i) + 11 >= tuneSize) return false;
        for (int i = 0; i < NChannels * 4; i += 2) if (T16(seqPtr + i) >= tuneSize) return false;
        return true;
    }

    protected override void XadRewind(int subsong)
    {
        OplWrite(0x01, 0x20);
        OplWrite(0x08, 0x00);
        OplWrite(0xBD, 0x00);
        for (int i = 0; i < NChannels; i++)
        {
            int inspos = T16(instrPtr + i * 2);
            for (int j = 0; j < 11; j++) OplWrite(Regs[i, j], T(inspos + j));
            OplWrite(0xA0 + i, 0x00);
            OplWrite(0xB0 + i, 0x00);
            ptr[i] = (ushort)T16(seqPtr + i * 4);
            noteDelay[i] = 1;
            noteCurDelay[i] = 1;
        }
        loopFlags = 0;
    }

    protected override void XadUpdate()
    {
        for (int i = 0; i < NChannels; i++)
        {
            if (--noteCurDelay[i] != 0) continue;
            OplWrite(0xA0 + i, 0x00);
            OplWrite(0xB0 + i, 0x00);
            byte ev = ptr[i] < tuneSize ? tune[ptr[i]++] : (byte)0;
            if (ev == 0)
            {
                ptr[i] = (ushort)T16(seqPtr + i * 4 + 2);
                ev = T(ptr[i]++);
                loopFlags |= 1 << i;
                looping = loopFlags == (1 << NChannels) - 1;
            }
            if ((ev & 0x80) != 0)
            {
                noteDelay[i] = (byte)(ev & 0x7F);
                ev = ptr[i] < tuneSize ? tune[ptr[i]++] : (byte)0;
            }
            noteCurDelay[i] = noteDelay[i];
            OplWrite(0xA0 + i, NoteLo[ev & 0x0F]);
            OplWrite(0xB0 + i, NoteHi[ev & 0x0F] + ((ev & 0xF0) >> 2));
        }
    }
}

/// <summary>XAD RAT (Ratt / GRIF — Experimental Connection BBStro). AdPlug rat.cpp.</summary>
public sealed class XadRatPlayer : XadPlayer
{
    private static readonly byte[] Bases = { 0x00, 0x01, 0x02, 0x08, 0x09, 0x0A, 0x10, 0x11, 0x12, 0x03, 0x04, 0x05, 0x0B, 0x0C, 0x0D, 0x13, 0x14, 0x15 };
    private static readonly ushort[] Notes = { 0x157, 0x16B, 0x181, 0x198, 0x1B0, 0x1CA, 0x1E5, 0x202, 0x220, 0x241, 0x263, 0x287, 0, 0, 0, 0 };
    private int numchan, orderEnd, numinst, numpat, orderStart, orderLoop, patAt;
    private byte hdrVolume, hdrSpeed, volume, orderPos, patternPos;
    private string ratTitle = "";
    private readonly byte[] chInst = new byte[9], chVol = new byte[9], chFx = new byte[9], chFxp = new byte[9];

    public override string TypeName { get { return "xad: rat player"; } }
    public override string Title { get { return ratTitle; } }
    public override float Refresh { get { return 60.0f; } }

    protected override bool XadLoad()
    {
        if (fmt != RAT || tuneSize < 0x140) return false;
        if (tune[0] != 'R' || tune[1] != 'A' || tune[2] != 'T' || tune[3] != 0x10) return false;
        numchan = tune[0x24];
        if (numchan < 1 || numchan > 9) return false;
        ratTitle = CStr(tune, 4, 32);
        orderEnd = tune[0x26]; numinst = tune[0x28]; numpat = tune[0x2A]; orderStart = tune[0x2C]; orderLoop = tune[0x2E];
        hdrVolume = tune[0x30]; hdrSpeed = tune[0x31];
        if (0x140 + numinst * 20 > tuneSize) return false;
        int patseg = (tune[0x3F] << 8) + tune[0x3E];
        if (patseg * 16 + 5 * numpat * 64 * numchan > tuneSize) return false;
        patAt = patseg * 16;
        return true;
    }

    protected override void XadRewind(int subsong)
    {
        orderPos = (byte)orderStart;
        patternPos = 0;
        volume = hdrVolume;
        speed = hdrSpeed;
        Array.Clear(chInst, 0, 9); Array.Clear(chVol, 0, 9); Array.Clear(chFx, 0, 9); Array.Clear(chFxp, 0, 9);
        OplWrite(0x01, 0x20);
        OplWrite(0x08, 0x00);
        OplWrite(0xBD, 0x00);
        for (int i = 0; i < 9; i++)
        {
            OplWrite(0xA0 + i, 0x00);
            OplWrite(0xA3 + i, 0x00);
            OplWrite(0xB0 + i, 0x00);
            OplWrite(0xB3 + i, 0x00);
        }
        for (int i = 0; i < 0x1F; i++) OplWrite(0x40 + i, 0x3F);
    }

    private static byte CalcVolume(byte ivol, byte cvol, byte gvol)
    {
        ushort vol = ivol;
        vol &= 0x3F; vol ^= 0x3F;
        vol = (ushort)(vol * cvol); vol >>= 6;
        vol = (ushort)(vol * gvol); vol >>= 6;
        vol ^= 0x3F;
        vol |= (ushort)(ivol & 0xC0);
        return (byte)vol;
    }

    private int Ins(int n, int field) { return T(0x140 + n * 20 + field); }

    protected override void XadUpdate()
    {
        byte pattern = T(0x40 + orderPos);
        if (pattern < numpat)
        {
            for (int i = 0; i < numchan; i++)
            {
                int e = patAt + ((pattern * 64 + patternPos) * numchan + i) * 5;
                byte note = T(e), instrument = T(e + 1), evol = T(e + 2), fx = T(e + 3), fxp = T(e + 4);
                if (instrument != 0xFF)
                {
                    chInst[i] = (byte)(instrument - 1);
                    chVol[i] = (byte)Ins((byte)(instrument - 1), 16);
                }
                if (evol != 0xFF) chVol[i] = evol;
                if (note != 0xFF)
                {
                    OplWrite(0xB0 + i, 0x00);
                    OplWrite(0xA0 + i, 0x00);
                    if (note != 0xFE)
                    {
                        int ins = chInst[i];
                        OplWrite(0xC0 + i, Ins(ins, 14));
                        OplWrite(0x20 + Bases[i], Ins(ins, 4));
                        OplWrite(0x20 + Bases[i + 9], Ins(ins, 5));
                        OplWrite(0x40 + Bases[i], CalcVolume((byte)Ins(ins, 6), chVol[i], volume));
                        OplWrite(0x40 + Bases[i + 9], CalcVolume((byte)Ins(ins, 7), chVol[i], volume));
                        OplWrite(0x60 + Bases[i], Ins(ins, 8));
                        OplWrite(0x60 + Bases[i + 9], Ins(ins, 9));
                        OplWrite(0x80 + Bases[i], Ins(ins, 10));
                        OplWrite(0x80 + Bases[i + 9], Ins(ins, 11));
                        OplWrite(0xE0 + Bases[i], Ins(ins, 12));
                        OplWrite(0xE0 + Bases[i + 9], Ins(ins, 13));
                        ushort insfreq = (ushort)((Ins(ins, 1) << 8) + Ins(ins, 0));
                        ushort freq = (ushort)(insfreq * Notes[note & 0x0F] / 0x20AB);
                        OplWrite(0xA0 + i, freq & 0xFF);
                        OplWrite(0xB0 + i, (freq >> 8) | ((note & 0xF0) >> 2) | 0x20);
                    }
                }
                if (fx != 0xFF) { chFx[i] = fx; chFxp[i] = fxp; }
            }

            patternPos++;

            for (int i = 0; i < numchan; i++)
            {
                switch (chFx[i])
                {
                    case 0x01: speed = chFxp[i]; break;
                    case 0x02:
                        if (chFxp[i] < orderEnd)
                        {
                            if (chFxp[i] <= orderPos) looping = true;
                            orderPos = chFxp[i];
                        }
                        else { looping = true; orderPos = 0; }
                        patternPos = 0;
                        break;
                    case 0x03: patternPos = 0x40; break;
                }
                chFx[i] = 0;
            }
            if (patternPos < 0x40) return;
        }

        patternPos = 0;
        orderPos++;
        if (orderPos == orderEnd) { orderPos = (byte)orderLoop; looping = true; }
    }
}
