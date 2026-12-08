// YMF278B (OPL4) PCM 부분 — ymfm src/ymfm_pcm.cpp · ymfm_fm.ipp (attenuation_to_volume · attenuation_increment)
// (license BSD-3-Clause, copyright-holders: Aaron Giles). C#으로 옮김.
using System;

namespace AdlibComposer.Audio.Chips;

/// <summary>
/// 야마하 YMF278B (OPL4) 웨이브테이블 PCM: 24채널, 표본율 = 클럭 / 768 (33.8688MHz → 44.1kHz).
/// 레지스터 02h (메모리 방식 · 헤더 뱅크), 03h~06h (메모리 주소 · 데이터), F8h · F9h (섞기), 채널 08h~F7h (파형 번호 · F-수 · 옥타브 · 총 레벨 · 키 · 팬 · LFO · ADSR · AM).
/// 파형 머리 = 12바이트 (형식 2비트 · 시작 22비트, 되풀이, −끝, LFO/VIB, AR/DR, SL/SR, RC/RR, AM). 형식 0 = 8비트, 1 = 12비트, 2 = 16비트.
/// </summary>
public sealed class Ymf278bPcm
{
    public const int Channels = 24;
    private const int EgAttack = 1, EgDecay = 2, EgSustain = 3, EgRelease = 4, EgReverb = 5;
    private const int KeyOn = 1, KeyPendingOn = 2, KeyPending = 4;
    private const int EgQuiet = 0x200;

    private static readonly ushort[] PowerTable = BuildPower();
    private static ushort[] BuildPower()
    {
        int[] m =
        {
            0x3fa,0x3f5,0x3ef,0x3ea,0x3e4,0x3df,0x3da,0x3d4,0x3cf,0x3c9,0x3c4,0x3bf,0x3b9,0x3b4,0x3ae,0x3a9,
            0x3a4,0x39f,0x399,0x394,0x38f,0x38a,0x384,0x37f,0x37a,0x375,0x370,0x36a,0x365,0x360,0x35b,0x356,
            0x351,0x34c,0x347,0x342,0x33d,0x338,0x333,0x32e,0x329,0x324,0x31f,0x31a,0x315,0x310,0x30b,0x306,
            0x302,0x2fd,0x2f8,0x2f3,0x2ee,0x2e9,0x2e5,0x2e0,0x2db,0x2d6,0x2d2,0x2cd,0x2c8,0x2c4,0x2bf,0x2ba,
            0x2b5,0x2b1,0x2ac,0x2a8,0x2a3,0x29e,0x29a,0x295,0x291,0x28c,0x288,0x283,0x27f,0x27a,0x276,0x271,
            0x26d,0x268,0x264,0x25f,0x25b,0x257,0x252,0x24e,0x249,0x245,0x241,0x23c,0x238,0x234,0x230,0x22b,
            0x227,0x223,0x21e,0x21a,0x216,0x212,0x20e,0x209,0x205,0x201,0x1fd,0x1f9,0x1f5,0x1f0,0x1ec,0x1e8,
            0x1e4,0x1e0,0x1dc,0x1d8,0x1d4,0x1d0,0x1cc,0x1c8,0x1c4,0x1c0,0x1bc,0x1b8,0x1b4,0x1b0,0x1ac,0x1a8,
            0x1a4,0x1a0,0x19c,0x199,0x195,0x191,0x18d,0x189,0x185,0x181,0x17e,0x17a,0x176,0x172,0x16f,0x16b,
            0x167,0x163,0x160,0x15c,0x158,0x154,0x151,0x14d,0x149,0x146,0x142,0x13e,0x13b,0x137,0x134,0x130,
            0x12c,0x129,0x125,0x122,0x11e,0x11b,0x117,0x114,0x110,0x10c,0x109,0x106,0x102,0x0ff,0x0fb,0x0f8,
            0x0f4,0x0f1,0x0ed,0x0ea,0x0e7,0x0e3,0x0e0,0x0dc,0x0d9,0x0d6,0x0d2,0x0cf,0x0cc,0x0c8,0x0c5,0x0c2,
            0x0be,0x0bb,0x0b8,0x0b5,0x0b1,0x0ae,0x0ab,0x0a8,0x0a4,0x0a1,0x09e,0x09b,0x098,0x094,0x091,0x08e,
            0x08b,0x088,0x085,0x082,0x07e,0x07b,0x078,0x075,0x072,0x06f,0x06c,0x069,0x066,0x063,0x060,0x05d,
            0x05a,0x057,0x054,0x051,0x04e,0x04b,0x048,0x045,0x042,0x03f,0x03c,0x039,0x036,0x033,0x030,0x02d,
            0x02a,0x028,0x025,0x022,0x01f,0x01c,0x019,0x016,0x014,0x011,0x00e,0x00b,0x008,0x006,0x003,0x000,
        };
        var t = new ushort[256];
        for (int i = 0; i < 256; i++) t[i] = (ushort)((m[i] | 0x400) << 2);
        return t;
    }
    private static readonly uint[] IncrementTable =
    {
        0x00000000, 0x00000000, 0x10101010, 0x10101010, 0x10101010, 0x10101010, 0x11101110, 0x11101110,
        0x10101010, 0x10111010, 0x11101110, 0x11111110, 0x10101010, 0x10111010, 0x11101110, 0x11111110,
        0x10101010, 0x10111010, 0x11101110, 0x11111110, 0x10101010, 0x10111010, 0x11101110, 0x11111110,
        0x10101010, 0x10111010, 0x11101110, 0x11111110, 0x10101010, 0x10111010, 0x11101110, 0x11111110,
        0x10101010, 0x10111010, 0x11101110, 0x11111110, 0x10101010, 0x10111010, 0x11101110, 0x11111110,
        0x10101010, 0x10111010, 0x11101110, 0x11111110, 0x10101010, 0x10111010, 0x11101110, 0x11111110,
        0x11111111, 0x21112111, 0x21212121, 0x22212221, 0x22222222, 0x42224222, 0x42424242, 0x44424442,
        0x44444444, 0x84448444, 0x84848484, 0x88848884, 0x88888888, 0x88888888, 0x88888888, 0x88888888,
    };
    private static readonly byte[] LfoSteps = { 1, 12, 19, 25, 31, 35, 37, 42 };
    private static readonly byte[] AmDepths = { 0, 0x14, 0x20, 0x28, 0x30, 0x40, 0x50, 0x80 };
    private static readonly byte[] PmDepths = { 0, 2, 3, 4, 6, 12, 24, 48 };

    private static int AttenuationToVolume(int input) { return PowerTable[input & 0xFF] >> (input >> 8); }
    private static int AttenuationIncrement(int rate, int index) { return (int)((IncrementTable[rate] >> (4 * index)) & 0xF); }

    public readonly double Clock;
    public double SampleRate { get { return Clock / 768.0; } }
    /// <summary>외부 메모리 읽기 (22비트 주소).</summary>
    public Func<int, byte> ReadByte = a => 0;
    public Action<int, byte> WriteByte = (a, v) => { };
    public readonly bool[] Muted = new bool[Channels];
    public int KeyOns { get; private set; }

    private readonly byte[] reg = new byte[0x100];
    private readonly Ch[] ch = new Ch[Channels];
    private uint envCounter;
    private bool modified = true;
    private int prepareCount;

    private sealed class Ch
    {
        public int BaseAddr, Format, KeyState, EgState = EgRelease, EnvAtt = 0x3FF, TotalLevel = 0x7F << 10;
        public uint EndPos, LoopPos, CurPos, NextPos, LfoCounter;
        // 캐시
        public uint Step; public int CTotalLevel, PanLeft, PanRight, EgSustainLevel, LfoStep, AmDepth, PmDepth;
        public readonly int[] EgRate = new int[6];
    }

    public Ymf278bPcm(double clock)
    {
        Clock = clock;
        for (int i = 0; i < Channels; i++) ch[i] = new Ch();
        reg[0xF8] = 0x1B;
    }

    private int Bit(int r, int start, int len = 1) { return (reg[r] >> start) & ((1 << len) - 1); }
    private int Octave(int c) { return (sbyte)(Bit(0x38 + c, 4, 4) << 4) >> 4; }
    private int Fnum(int c) { return Bit(0x20 + c, 1, 7) | (Bit(0x38 + c, 0, 3) << 7); }
    private int MemAddr { get { return (Bit(0x03, 0, 6) << 16) | (reg[0x04] << 8) | reg[0x05]; } }
    private int MemAddrInc()
    {
        int r = MemAddr, n = r + 1;
        reg[0x05] = (byte)n; reg[0x04] = (byte)(n >> 8); reg[0x03] = (byte)((n >> 16) & 0x3F);
        return r;
    }

    /// <summary>섞기 레지스터: FM 왼 · 오 (F8h), PCM 왼 · 오 (F9h) 감쇠 0~7 (7 = 끔, 1단 = −3dB).</summary>
    public int MixFmL { get { return Bit(0xF8, 0, 3); } }
    public int MixFmR { get { return Bit(0xF8, 3, 3); } }
    public int MixPcmL { get { return Bit(0xF9, 0, 3); } }
    public int MixPcmR { get { return Bit(0xF9, 3, 3); } }

    public byte Read(int r)
    {
        r &= 0xFF;
        if (r == 0x06 && Bit(0x02, 0) != 0) return ReadByte(MemAddrInc());
        return reg[r];
    }

    public void Write(int r, int data)
    {
        r &= 0xFF; data &= 0xFF;
        if (r == 0x06 && Bit(0x02, 0) != 0) { WriteByte(MemAddrInc(), (byte)data); return; }
        modified = true;
        reg[r] = (byte)data;
        if (r >= 0x68 && r <= 0x7F) KeyOnOff(r - 0x68, (data & 0x80) != 0);
        else if (r >= 0x08 && r <= 0x1F) LoadWavetable(r - 0x08);
    }

    private void Cache(int c)
    {
        var h = ch[c];
        int oct = Octave(c), fnum = Fnum(c);
        int sh = oct + 7;   // 옥타브 −8이면 −1 (ymfm은 정의되지 않은 시프트) → 오른쪽 1
        h.Step = (uint)((sh >= 0 ? (0x400 | fnum) << sh : (0x400 | fnum) >> 1) >> 2);
        h.CTotalLevel = Bit(0x50 + c, 1, 7) << 10;
        int pan = (sbyte)(Bit(0x68 + c, 0, 4) << 4) >> 4;
        if (pan >= 0) { h.PanLeft = pan == 7 ? 0x3FF : 0x20 * pan; h.PanRight = 0; }
        else if (pan >= -7) { h.PanLeft = 0; h.PanRight = pan == -7 ? 0x3FF : -0x20 * pan; }
        else h.PanLeft = h.PanRight = 0x3FF;
        h.LfoStep = LfoSteps[Bit(0x80 + c, 3, 3)];
        h.AmDepth = AmDepths[Bit(0xE0 + c, 0, 3)];
        h.PmDepth = PmDepths[Bit(0x80 + c, 0, 3)];
        int sl = Bit(0xB0 + c, 4, 4);
        sl |= (sl + 1) & 0x10;
        h.EgSustainLevel = sl << 5;
        int corr = Bit(0xC8 + c, 4, 4);
        corr = corr == 15 ? 0 : (oct + corr) * 2 + ((fnum >> 9) & 1);
        h.EgRate[EgAttack] = Rate(Bit(0x98 + c, 4, 4), corr);
        h.EgRate[EgDecay] = Rate(Bit(0x98 + c, 0, 4), corr);
        h.EgRate[EgSustain] = Rate(Bit(0xB0 + c, 0, 4), corr);
        h.EgRate[EgRelease] = Rate(Bit(0xC8 + c, 0, 4), corr);
        h.EgRate[EgReverb] = 5;
        if (Bit(0x68 + c, 6) != 0) { h.EgRate[EgDecay] = 48; h.EgRate[EgSustain] = 63; h.EgRate[EgRelease] = 63; h.EgSustainLevel = 0x80; }
    }

    private static int Rate(int raw, int corr) { return raw == 0 ? 0 : raw == 15 ? 63 : Math.Clamp(raw * 4 + corr, 0, 63); }

    private bool Prepare(int c)
    {
        Cache(c);
        var h = ch[c];
        if ((h.KeyState & KeyPending) != 0)
        {
            int old = h.KeyState;
            h.KeyState = (h.KeyState >> 1) & KeyOn;
            if (((old ^ h.KeyState) & KeyOn) != 0) { if ((h.KeyState & KeyOn) != 0) StartAttack(c); else if (h.EgState < EgRelease) h.EgState = EgRelease; }
        }
        if (Bit(0x50 + c, 0) != 0) h.TotalLevel = h.CTotalLevel;
        return h.EgState < EgRelease || h.EnvAtt < EgQuiet;
    }

    private void StartAttack(int c)
    {
        var h = ch[c];
        if (h.EgState == EgAttack) return;
        h.EgState = EgAttack;
        KeyOns++;
        if (Bit(0x68 + c, 5) != 0) h.LfoCounter = 0;
        if (h.EgRate[EgAttack] == 63) h.EnvAtt = 0;
        h.CurPos = h.NextPos = 0;
    }

    private void KeyOnOff(int c, bool on) { ch[c].KeyState |= KeyPending | (on ? KeyPendingOn : 0); }

    private void LoadWavetable(int c)
    {
        var h = ch[c];
        int num = reg[0x08 + c] | (Bit(0x20 + c, 0) << 8);
        int hdr = 12 * num;
        if (num >= 384) { int bank = Bit(0x02, 2, 3); if (bank != 0) hdr = 512 * 1024 * bank + (num - 384) * 12; }
        int b = ReadByte(hdr);
        h.Format = (b >> 6) & 3;
        h.BaseAddr = ((b & 0x3F) << 16) | (ReadByte(hdr + 1) << 8) | ReadByte(hdr + 2);
        h.LoopPos = (uint)((ReadByte(hdr + 3) << 8) | ReadByte(hdr + 4)) << 16;
        h.EndPos = (uint)(-((ReadByte(hdr + 5) << 8) | ReadByte(hdr + 6))) << 16;
        Write(0x80 + c, ReadByte(hdr + 7));
        Write(0x98 + c, ReadByte(hdr + 8));
        Write(0xB0 + c, ReadByte(hdr + 9));
        Write(0xC8 + c, ReadByte(hdr + 10));
        Write(0xE0 + c, ReadByte(hdr + 11));
        h.EnvAtt = 0x3FF;
    }

    private void ClockEnvelope(Ch h, int c, uint envCounterIn)
    {
        if (h.EgState == EgAttack && h.EnvAtt == 0) h.EgState = EgDecay;
        if (h.EgState == EgDecay && h.EnvAtt >= h.EgSustainLevel) h.EgState = EgSustain;
        int rate = h.EgRate[h.EgState];
        int shift = rate >> 2;
        uint ec = envCounterIn << shift;
        if ((ec & 0x7FF) != 0) return;
        int bits = (int)((ec >> (shift <= 11 ? 11 : shift)) & 7);
        int inc = AttenuationIncrement(rate, bits);
        if (h.EgState == EgAttack) h.EnvAtt += (~h.EnvAtt * inc) >> 4;
        else
        {
            h.EnvAtt += inc;
            if (h.EnvAtt >= 0x400) h.EnvAtt = 0x3FF;
            if (h.EnvAtt >= 0xC0 && h.EgState < EgReverb && Bit(0x38 + c, 3) != 0) h.EgState = EgReverb;
        }
    }

    private int Fetch(Ch h)
    {
        int addr = h.BaseAddr;
        int pos = (int)(h.CurPos >> 16);
        if (h.Format == 0) return (short)(ReadByte((addr + pos) & 0x3FFFFF) << 8);
        if (h.Format == 2) { addr += pos * 2; return (short)((ReadByte(addr & 0x3FFFFF) << 8) | ReadByte((addr + 1) & 0x3FFFFF)); }
        addr += (pos / 2) * 3;
        if ((pos & 1) == 0) return (short)((ReadByte(addr & 0x3FFFFF) << 8) | ((ReadByte((addr + 1) & 0x3FFFFF) << 4) & 0xF0));
        return (short)((ReadByte((addr + 2) & 0x3FFFFF) << 8) | (ReadByte((addr + 1) & 0x3FFFFF) & 0xF0));
    }

    /// <summary>표본 하나 (44.1kHz 자리): 출력 0 · 1 = 메인 왼 · 오, 2 · 3 = 보조 (출력 채널 비트).</summary>
    public void Step(out int left, out int right, out int left2, out int right2)
    {
        if (modified || prepareCount++ >= 4096)
        {
            for (int c = 0; c < Channels; c++) Prepare(c);
            modified = false; prepareCount = 0;
        }
        envCounter++;
        left = right = left2 = right2 = 0;
        for (int c = 0; c < Channels; c++)
        {
            var h = ch[c];
            // clock
            h.LfoCounter += (uint)h.LfoStep;
            ClockEnvelope(h, c, envCounter >> 1);
            uint step = h.Step;
            if (h.PmDepth != 0)
            {
                uint sh = h.LfoCounter + (1u << 16);
                int lv = (int)((sh >> 10) & 0x7F);
                if (((sh >> 17) & 1) != 0) lv ^= 0x7F;
                lv -= 0x40;
                step = (uint)(step + ((lv * h.PmDepth) >> 7));
            }
            h.CurPos = h.NextPos;
            h.NextPos = h.CurPos + step;
            if (h.NextPos >= h.EndPos) h.NextPos += h.LoopPos - h.EndPos;
            if (h.TotalLevel != h.CTotalLevel)
                h.TotalLevel = h.TotalLevel < h.CTotalLevel ? Math.Min(h.TotalLevel + 19, h.CTotalLevel) : Math.Max(h.TotalLevel - 38, h.CTotalLevel);
            // output
            int env = h.EnvAtt;
            if (env > EgQuiet || Muted[c]) continue;
            if (h.AmDepth != 0)
            {
                int lv = (int)((h.LfoCounter >> 10) & 0x7F);
                if (((h.LfoCounter >> 17) & 1) != 0) lv ^= 0x7F;
                env += (lv * h.AmDepth) >> 7;
            }
            env += h.TotalLevel >> 8;
            int lenv = Math.Min(env + h.PanLeft, 0x3FF), renv = Math.Min(env + h.PanRight, 0x3FF);
            int lvol = AttenuationToVolume(lenv << 2), rvol = AttenuationToVolume(renv << 2);
            int s = Fetch(h);
            if (Bit(0x68 + c, 4) == 0) { left += (lvol * s) >> 15; right += (rvol * s) >> 15; }
            else { left2 += (lvol * s) >> 15; right2 += (rvol * s) >> 15; }
        }
    }

    public bool SlotActive(int c) { return ch[c].EnvAtt <= EgQuiet && ch[c].EgState < EgRelease; }
    public double SlotFrequency(int c) { return SlotActive(c) ? ch[c].Step / 65536.0 * SampleRate / 32 : 0; }
    public float SlotLevel(int c) { return SlotActive(c) ? 1f - ch[c].EnvAtt / 1023f : 0; }
}
