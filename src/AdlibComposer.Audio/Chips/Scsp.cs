// SCSP (Yamaha YMF292-F) — MAME src/devices/sound/scsp.cpp · scspdsp.cpp를 C#으로 옮김.
// license:BSD-3-Clause, copyright-holders:ElSemi, R. Belmont (thanks-to: kingshriek)
using System;
using System.Linq;

namespace AdlibComposer.Audio.Chips;

/// <summary>
/// Sega/Yamaha SCSP (YMF292-F): 슬롯 32개 (PCM 8 · 16비트, 되풀이 4종, 엔벨로프, LFO, FM = 고리 버퍼 변조), 효과 DSP (128단계), 타이머 A · B · C, MIDI 입출력 FIFO, DMA.
/// 표본율 = 클럭 / 512 (22.5792MHz → 44.1kHz). 바깥 메모리 = <see cref="Ram"/> (빅 엔디언 낱말, 사운드 CPU와 같이 씀).
/// <para>호스트 쪽 레지스터 (바이트 주소 0~FFFh): 000h~3FFh 슬롯 (20h씩), 400h~42Fh 공통, 600h~67Fh 고리 버퍼 (SOUS), 700h~ DSP (COEF · MADRS · MPRO · TEMP · MEMS · MIXS · EFREG).</para>
/// <para>사운드 CPU 인터럽트: <see cref="IrqLines"/> (비트 n = 수준 n이 걸림) — 68000은 가장 높은 수준을 본다.</para>
/// </summary>
public sealed class Scsp
{
    private const int SHIFT = 12, LFO_SHIFT = 8, EG_SHIFT = 16;
    private const int ATTACK = 0, DECAY1 = 1, DECAY2 = 2, RELEASE = 3;

    private static readonly double[] ARTimes = {100000,100000,8100.0,6900.0,6000.0,4800.0,4000.0,3400.0,3000.0,2400.0,2000.0,1700.0,1500.0,
        1200.0,1000.0,860.0,760.0,600.0,500.0,430.0,380.0,300.0,250.0,220.0,190.0,150.0,130.0,110.0,95.0,
        76.0,63.0,55.0,47.0,38.0,31.0,27.0,24.0,19.0,15.0,13.0,12.0,9.4,7.9,6.8,6.0,4.7,3.8,3.4,3.0,2.4,
        2.0,1.8,1.6,1.3,1.1,0.93,0.85,0.65,0.53,0.44,0.40,0.35,0.0,0.0};
    private static readonly double[] DRTimes = {100000,100000,118200.0,101300.0,88600.0,70900.0,59100.0,50700.0,44300.0,35500.0,29600.0,25300.0,22200.0,17700.0,
        14800.0,12700.0,11100.0,8900.0,7400.0,6300.0,5500.0,4400.0,3700.0,3200.0,2800.0,2200.0,1800.0,1600.0,1400.0,1100.0,
        920.0,790.0,690.0,550.0,460.0,390.0,340.0,270.0,230.0,200.0,170.0,140.0,110.0,98.0,85.0,68.0,57.0,49.0,43.0,34.0,
        28.0,25.0,22.0,18.0,14.0,12.0,11.0,8.5,7.1,6.1,5.4,4.3,3.6,3.1};
    private static readonly float[] SDLT = { -1000000.0f, -36.0f, -30.0f, -24.0f, -18.0f, -12.0f, -6.0f, 0.0f };
    private static readonly float[] LFOFreq = {0.17f,0.19f,0.23f,0.27f,0.34f,0.39f,0.45f,0.55f,0.68f,0.78f,0.92f,1.10f,1.39f,1.60f,1.87f,2.27f,
        2.87f,3.31f,3.92f,4.79f,6.15f,7.18f,8.60f,10.8f,14.4f,17.2f,21.5f,28.7f,43.1f,57.4f,86.1f,172.3f};
    private static readonly float[] ASCALE = { 0.0f, 0.4f, 0.8f, 1.5f, 3.0f, 6.0f, 12.0f, 24.0f };
    private static readonly float[] PSCALE = { 0.0f, 7.0f, 13.5f, 27.0f, 55.0f, 112.0f, 230.0f, 494.0f };

    private sealed class Lfo { public uint phase, phase_step; public int[] table, scale; }
    private sealed class Eg { public int volume, state = RELEASE, AR, D1R, D2R, RR, DL, EGHOLD; }
    private sealed class Slot
    {
        public readonly ushort[] data = new ushort[0x10];
        public int active, Backwards, index;
        public uint cur_addr, nxt_addr, step;
        public readonly Eg EG = new Eg();
        public readonly Lfo PLFO = new Lfo(), ALFO = new Lfo();
        public int KEYONEX => data[0] & 0x1000;
        public int KEYONB => data[0] & 0x0800;
        public int SBCTL => (data[0] >> 9) & 3;
        public int SSCTL => (data[0] >> 7) & 3;
        public int LPCTL => (data[0] >> 5) & 3;
        public int PCM8B => data[0] & 0x10;
        public uint SA => (uint)(((data[0] & 0xF) << 16) | data[1]);
        public uint LSA => data[2];
        public uint LEA => data[3];
        public int D2R => (data[4] >> 11) & 0x1F;
        public int D1R => (data[4] >> 6) & 0x1F;
        public int EGHOLD => data[4] & 0x20;
        public int AR => data[4] & 0x1F;
        public int LPSLNK => data[5] & 0x4000;
        public int KRS => (data[5] >> 10) & 0xF;
        public int DL => (data[5] >> 5) & 0x1F;
        public int RR => data[5] & 0x1F;
        public int STWINH => data[6] & 0x200;
        public int SDIR => data[6] & 0x100;
        public int TL => data[6] & 0xFF;
        public int MDL => (data[7] >> 12) & 0xF;
        public int MDXSL => (data[7] >> 6) & 0x3F;
        public int MDYSL => data[7] & 0x3F;
        public int OCT => (data[8] >> 11) & 0xF;
        public int FNS => data[8] & 0x3FF;
        public int LFORE => data[9] & 0x8000;
        public int LFOF => (data[9] >> 10) & 0x1F;
        public int PLFOWS => (data[9] >> 8) & 3;
        public int PLFOS => (data[9] >> 5) & 7;
        public int ALFOWS => (data[9] >> 3) & 3;
        public int ALFOS => data[9] & 7;
        public int ISEL => (data[10] >> 3) & 0xF;
        public int IMXL => data[10] & 7;
        public int DISDL => (data[11] >> 13) & 7;
        public int DIPAN => (data[11] >> 8) & 0x1F;
        public int EFSDL => (data[11] >> 5) & 7;
        public int EFPAN => data[11] & 0x1F;
    }

    public readonly double Clock;
    /// <summary>바깥 메모리 (사운드 RAM, 바이트 = 68000이 보는 순서).</summary>
    public byte[] Ram;
    public readonly bool[] Muted = new bool[32];
    /// <summary>걸린 인터럽트 수준 (비트 1~7).</summary>
    public int IrqLines;
    /// <summary>MIDI 출력 (메인 CPU 쪽 UART로) — 진단용으로 바이트를 받는다.</summary>
    public Action<int> MidiOut;

    private readonly Slot[] slots = new Slot[32];
    private readonly ushort[] udata = new ushort[0x30 / 2];
    private readonly short[] ringbuf = new short[128];
    private int bufptr;
    private int latchedMslc, latchedMslcData;
    private int IrqTimA, IrqTimBC, IrqMidi, IrqCPU, IrqDMA;
    private readonly byte[] midiStack = new byte[32];
    private int midiW, midiR;
    private bool midiInOverflow;
    private readonly int[] timPris = new int[3], timCnt = { 0xFFFF, 0xFFFF, 0xFFFF };
    private readonly double[] timLeft = { -1, -1, -1 };
    private int mcieb, mcipd;
    private uint dmea; private int drga, dtlg, dgate, ddir;
    private readonly int[] ARTABLE = new int[64], DRTABLE = new int[64];
    private readonly int[] EG_TABLE = new int[0x400];
    private readonly int[] LPANTABLE = new int[0x10000], RPANTABLE = new int[0x10000];
    private readonly int[] PLFO_TRI = new int[256], PLFO_SQR = new int[256], PLFO_SAW = new int[256], PLFO_NOI = new int[256];
    private readonly int[] ALFO_TRI = new int[256], ALFO_SQR = new int[256], ALFO_SAW = new int[256], ALFO_NOI = new int[256];
    private readonly int[][] PSCALES = new int[8][], ASCALES = new int[8][];
    private readonly Random rnd = new Random(1);
    private readonly Dsp dsp = new Dsp();
    /// <summary>진단: 슬롯마다 지금 울리는가 · 소리를 낸 적.</summary>
    public int SlotsUsed;

    public Scsp(double clock, int ramSize = 0x80000)
    {
        Clock = clock;
        Ram = new byte[ramSize];
        for (int i = 0; i < 32; i++) slots[i] = new Slot { index = i };
        dsp.Owner = this;
        Init();
    }

    public double SampleRate => Clock / 512;

    // ------------------------------------------------------------ 메모리

    private int ReadByte(uint a) { a &= 0xFFFFF; return a < Ram.Length ? (sbyte)Ram[a] : 0; }
    private int ReadWord(uint a) { a &= 0xFFFFE; return a + 1 < Ram.Length ? (short)((Ram[a] << 8) | Ram[a + 1]) : 0; }
    private void WriteWord(uint a, int v) { a &= 0xFFFFE; if (a + 1 < Ram.Length) { Ram[a] = (byte)(v >> 8); Ram[a + 1] = (byte)v; } }

    // ------------------------------------------------------------ 만들기

    private void Init()
    {
        dsp.Init();
        for (int i = 0; i < 0x400; ++i)
        {
            float envDB = ((float)(3 * (i - 0x3ff))) / 32.0f;
            float scale = (float)(1 << SHIFT);
            EG_TABLE[i] = (int)(MathF.Pow(10.0f, envDB / 20.0f) * scale);
        }
        for (int i = 0; i < 0x10000; ++i)
        {
            int iTL = i & 0xff, iPAN = (i >> 8) & 0x1f, iSDL = (i >> 13) & 7;
            float SegaDB = 0.0f;
            if ((iTL & 0x01) != 0) SegaDB -= 0.4f;
            if ((iTL & 0x02) != 0) SegaDB -= 0.8f;
            if ((iTL & 0x04) != 0) SegaDB -= 1.5f;
            if ((iTL & 0x08) != 0) SegaDB -= 3.0f;
            if ((iTL & 0x10) != 0) SegaDB -= 6.0f;
            if ((iTL & 0x20) != 0) SegaDB -= 12.0f;
            if ((iTL & 0x40) != 0) SegaDB -= 24.0f;
            if ((iTL & 0x80) != 0) SegaDB -= 48.0f;
            float TL = MathF.Pow(10.0f, SegaDB / 20.0f);
            SegaDB = 0;
            if ((iPAN & 0x1) != 0) SegaDB -= 3.0f;
            if ((iPAN & 0x2) != 0) SegaDB -= 6.0f;
            if ((iPAN & 0x4) != 0) SegaDB -= 12.0f;
            if ((iPAN & 0x8) != 0) SegaDB -= 24.0f;
            float PAN = (iPAN & 0xf) == 0xf ? 0.0f : MathF.Pow(10.0f, SegaDB / 20.0f);
            float LPAN, RPAN;
            if (iPAN < 0x10) { LPAN = PAN; RPAN = 1.0f; } else { RPAN = PAN; LPAN = 1.0f; }
            float fSDL = iSDL != 0 ? MathF.Pow(10.0f, SDLT[iSDL] / 20.0f) : 0.0f;
            LPANTABLE[i] = (int)(uint)((float)(1 << SHIFT) * (4.0f * LPAN * TL * fSDL));
            RPANTABLE[i] = (int)(uint)((float)(1 << SHIFT) * (4.0f * RPAN * TL * fSDL));
        }
        ARTABLE[0] = DRTABLE[0] = ARTABLE[1] = DRTABLE[1] = 0;
        for (int i = 2; i < 64; ++i)
        {
            double t = ARTimes[i];
            ARTABLE[i] = t != 0.0 ? (int)((1023 * 1000.0) / (44100.0 * t) * (1 << EG_SHIFT)) : 1024 << EG_SHIFT;
            t = DRTimes[i];
            DRTABLE[i] = (int)((1023 * 1000.0) / (44100.0 * t) * (1 << EG_SHIFT));
        }
        for (int i = 0; i < 32; ++i) { slots[i].active = 0; slots[i].EG.state = RELEASE; }
        LfoInit();
    }

    private void LfoInit()
    {
        for (int i = 0; i < 256; ++i)
        {
            int a, p;
            a = 255 - i; p = i < 128 ? i : i - 256;
            ALFO_SAW[i] = a; PLFO_SAW[i] = p;
            if (i < 128) { a = 255; p = 127; } else { a = 0; p = -128; }
            ALFO_SQR[i] = a; PLFO_SQR[i] = p;
            a = i < 128 ? 255 - (i * 2) : (i * 2) - 256;
            if (i < 64) p = i * 2; else if (i < 128) p = 255 - i * 2; else if (i < 192) p = 256 - i * 2; else p = i * 2 - 511;
            ALFO_TRI[i] = a; PLFO_TRI[i] = p;
            a = rnd.Next() & 0xff; p = 128 - a;
            ALFO_NOI[i] = a; PLFO_NOI[i] = p;
        }
        for (int s = 0; s < 8; ++s)
        {
            PSCALES[s] = new int[256]; ASCALES[s] = new int[256];
            float limit = PSCALE[s];
            for (int i = -128; i < 128; ++i) PSCALES[s][i + 128] = (int)(uint)((float)(1 << LFO_SHIFT) * MathF.Pow(2.0f, ((limit * (float)i) / 128.0f) / 1200.0f));
            limit = -ASCALE[s];
            for (int i = 0; i < 256; ++i) ASCALES[s][i] = (int)(uint)((float)(1 << LFO_SHIFT) * MathF.Pow(10.0f, ((limit * (float)i) / 256.0f) / 20.0f));
        }
    }

    // ------------------------------------------------------------ 인터럽트

    private int SCILV(int n) => udata[(0x24 + 2 * n) / 2] & 0xff;
    private int DecodeSCI(int irq)
    {
        int SCI = 0;
        if ((SCILV(0) & (1 << irq)) != 0) SCI |= 1;
        if ((SCILV(1) & (1 << irq)) != 0) SCI |= 2;
        if ((SCILV(2) & (1 << irq)) != 0) SCI |= 4;
        return SCI;
    }

    private void Assert(int level) { if (level > 0) IrqLines |= 1 << level; }
    private void Clear(int level) { if (level > 0) IrqLines &= ~(1 << level); }

    private void CheckPendingIRQ()
    {
        int pend = udata[0x20 / 2], en = udata[0x1e / 2];
        if (midiW != midiR) { udata[0x20 / 2] |= 8; pend |= 8; }
        if (pend == 0) return;
        if ((pend & en & 0x20) != 0) { Assert(IrqCPU); return; }
        if ((pend & 0x40) != 0 && (en & 0x40) != 0) { Assert(IrqTimA); return; }
        if ((pend & 0x80) != 0 && (en & 0x80) != 0) { Assert(IrqTimBC); return; }
        if ((pend & 0x100) != 0 && (en & 0x100) != 0) { Assert(IrqTimBC); return; }
        if ((pend & 8) != 0 && (en & 8) != 0) { Assert(IrqMidi); return; }
        // MAME: irq_cb(0, CLEAR_LINE) — 줄 0은 없음
    }

    private void ResetInterrupts()
    {
        int reset = udata[0x22 / 2];
        if ((reset & 0x40) != 0) Clear(IrqTimA);
        if ((reset & 0x180) != 0) Clear(IrqTimBC);
        if ((reset & 0x20) != 0) { udata[0x20 / 2] &= unchecked((ushort)~0x20); Clear(IrqCPU); }
        if ((reset & 0x8) != 0) Clear(IrqMidi);
        CheckPendingIRQ();
    }

    private void TimerFired(int n)
    {
        timCnt[n] = 0xFFFF;
        udata[(0x18 + 2 * n) / 2] = (ushort)((udata[(0x18 + 2 * n) / 2] & 0xff00) | (timCnt[n] >> 8));
        udata[0x20 / 2] |= (ushort)(0x40 << n);
        CheckPendingIRQ();
        if (n == 0) mcipd |= 0x40;
    }

    private void TimerSet(int n)
    {
        int r = udata[(0x18 + 2 * n) / 2];
        timPris[n] = 1 << ((r >> 8) & 7);
        timCnt[n] = (r & 0xff) << 8;
        if ((r & 0xff) != 255)
        {
            uint time = (uint)((uint)(Clock / timPris[n]) / (255 - (r & 0xff)));
            if (time != 0) timLeft[n] = Clock / 512 * 512.0 / time;   // 표본 단위
        }
    }

    // ------------------------------------------------------------ MIDI

    /// <summary>MIDI 입력 바이트 하나 (메인 CPU의 UART에서). FIFO가 차면 버린다.</summary>
    public void MidiIn(int b)
    {
        if (((midiW + 1) & 31) == midiR) { midiInOverflow = true; return; }
        midiStack[midiW++] = (byte)b; midiW &= 31;
        CheckPendingIRQ();
    }

    /// <summary>SCIEB (사운드 CPU 인터럽트 허가, bit3 = MIDI 입력).</summary>
    public int InterruptEnable => udata[0x1e / 2];
    public bool MidiInEmpty => midiW == midiR;
    public int MidiInCount => (midiW - midiR) & 31;

    // ------------------------------------------------------------ 엔벨로프 · 슬롯

    private int GetAR(int b, int R) { int rate = b + (R << 1); return ARTABLE[Math.Clamp(rate, 0, 63)]; }
    private int GetDR(int b, int R) { int rate = b + (R << 1); return DRTABLE[Math.Clamp(rate, 0, 63)]; }

    private void ComputeEG(Slot s)
    {
        int octave = (s.OCT ^ 8) - 8;
        int rate = s.KRS != 0xf ? octave + 2 * s.KRS + ((s.FNS >> 9) & 1) : 0;
        s.EG.volume = 0x17F << EG_SHIFT;
        s.EG.AR = GetAR(rate, s.AR);
        s.EG.D1R = GetDR(rate, s.D1R);
        s.EG.D2R = GetDR(rate, s.D2R);
        s.EG.RR = GetDR(rate, s.RR);
        s.EG.DL = 0x1f - s.DL;
        s.EG.EGHOLD = s.EGHOLD;
    }

    private int EGUpdate(Slot s)
    {
        var e = s.EG;
        switch (e.state)
        {
            case ATTACK:
                e.volume += e.AR;
                if (e.volume >= (0x3ff << EG_SHIFT))
                {
                    if (s.LPSLNK == 0)
                    {
                        e.state = DECAY1;
                        if (e.D1R >= (1024 << EG_SHIFT)) e.state = DECAY2;
                    }
                    e.volume = 0x3ff << EG_SHIFT;
                }
                if (e.EGHOLD != 0) return 0x3ff << (SHIFT - 10);
                break;
            case DECAY1:
                e.volume -= e.D1R;
                if (e.volume <= 0) e.volume = 0;
                if (e.volume >> (EG_SHIFT + 5) <= e.DL) e.state = DECAY2;
                break;
            case DECAY2:
                if (s.D2R == 0) return (e.volume >> EG_SHIFT) << (SHIFT - 10);
                e.volume -= e.D2R;
                if (e.volume <= 0) e.volume = 0;
                break;
            case RELEASE:
                e.volume -= e.RR;
                if (e.volume <= 0) { e.volume = 0; StopSlot(s, false); }
                break;
            default:
                return 1 << SHIFT;
        }
        return (e.volume >> EG_SHIFT) << (SHIFT - 10);
    }

    private static uint Step(Slot s)
    {
        int octave = (s.OCT ^ 8) - 8 + SHIFT - 10;
        uint Fn = (uint)(s.FNS + (1 << 10));
        return octave >= 0 ? Fn << octave : Fn >> -octave;
    }

    private void ComputeLFO(Slot s)
    {
        if (s.PLFOS != 0) LfoComputeStep(s.PLFO, s.LFOF, s.PLFOWS, s.PLFOS, false);
        if (s.ALFOS != 0) LfoComputeStep(s.ALFO, s.LFOF, s.ALFOWS, s.ALFOS, true);
    }

    private void LfoComputeStep(Lfo l, int lfof, int ws, int ls, bool alfo)
    {
        float step = LFOFreq[lfof] * 256.0f / 44100.0f;
        l.phase_step = (uint)((float)(1 << LFO_SHIFT) * step);
        if (alfo)
        {
            l.table = ws switch { 0 => ALFO_SAW, 1 => ALFO_SQR, 2 => ALFO_TRI, _ => ALFO_NOI };
            l.scale = ASCALES[ls];
        }
        else
        {
            l.table = ws switch { 0 => PLFO_SAW, 1 => PLFO_SQR, 2 => PLFO_TRI, _ => PLFO_NOI };
            l.scale = PSCALES[ls];
        }
    }

    private static int PlfoStep(Lfo l) { l.phase += l.phase_step; l.phase &= 0xFFFF; int p = l.table[l.phase >> LFO_SHIFT]; p = l.scale[p + 128]; return p << (SHIFT - LFO_SHIFT); }
    private static int AlfoStep(Lfo l) { l.phase += l.phase_step; l.phase &= 0xFFFF; int p = l.table[l.phase >> LFO_SHIFT]; p = l.scale[p]; return p << (SHIFT - LFO_SHIFT); }

    private void StartSlot(Slot s)
    {
        s.active = 1;
        s.cur_addr = 0;
        s.nxt_addr = 1 << SHIFT;
        s.step = Step(s);
        ComputeEG(s);
        s.EG.state = ATTACK;
        s.EG.volume = 0x17F << EG_SHIFT;
        s.Backwards = 0;
        ComputeLFO(s);
        SlotsUsed |= 1 << s.index;
    }

    private static void StopSlot(Slot s, bool keyoff)
    {
        if (keyoff) s.EG.state = RELEASE; else s.active = 0;
        s.data[0] &= unchecked((ushort)~0x800);
    }

    private void UpdateSlotReg(int sn, int r)
    {
        var s = slots[sn];
        switch (r & 0x3f)
        {
            case 0: case 1:
                if (s.KEYONEX != 0)
                {
                    for (int sl = 0; sl < 32; ++sl)
                    {
                        var s2 = slots[sl];
                        if (s2.KEYONB != 0 && s2.EG.state == RELEASE) StartSlot(s2);
                        if (s2.KEYONB == 0) StopSlot(s2, true);
                    }
                    s.data[0] &= unchecked((ushort)~0x1000);
                }
                break;
            case 0x10: case 0x11: s.step = Step(s); break;
            case 0xA: case 0xB: s.EG.RR = GetDR(0, s.RR); s.EG.DL = 0x1f - s.DL; break;
            case 0x12: case 0x13: ComputeLFO(s); break;
        }
    }

    // ------------------------------------------------------------ 공통 레지스터

    /// <summary>주 음량 MVOL (0~15).</summary>
    public int MasterVolume => udata[0] & 0xF;
    private bool DAC18B => (udata[0] & 0x100) != 0;

    private void UpdateReg(int reg)
    {
        switch (reg & 0x3f)
        {
            case 0x2: case 0x3:
                dsp.RBL = (8 * 1024) << ((udata[1] >> 7) & 3);
                dsp.RBP = (uint)(udata[1] & 0x3f);
                break;
            case 0x6: case 0x7:
                MidiOut?.Invoke(udata[0x6 / 2] & 0xff);
                break;
            case 8: case 9:
                latchedMslc = (udata[0x8 / 2] & 0xf800) >> 11;
                break;
            case 0x12: case 0x13: dmea = (uint)(udata[0x12 / 2] & 0xfffe) | (dmea & 0xf0000); break;
            case 0x14: case 0x15:
                dmea = ((uint)(udata[0x14 / 2] & 0xf000) << 4) | (dmea & 0xfffe);
                drga = udata[0x14 / 2] & 0x0ffe;
                break;
            case 0x16: case 0x17:
                dtlg = udata[0x16 / 2] & 0x0ffe;
                ddir = (udata[0x16 / 2] & 0x2000) >> 13;
                dgate = (udata[0x16 / 2] & 0x4000) >> 14;
                if ((udata[0x16 / 2] & 0x1000) != 0) ExecDma();
                break;
            case 0x18: case 0x19: TimerSet(0); break;
            case 0x1a: case 0x1b: TimerSet(1); break;
            case 0x1c: case 0x1d: TimerSet(2); break;
            case 0x1e: case 0x1f: CheckPendingIRQ(); break;
            case 0x20: case 0x21:
                if ((udata[0x1e / 2] & udata[0x20 / 2] & 0x20) != 0) CheckPendingIRQ();
                break;
            case 0x22: case 0x23:
                udata[0x20 / 2] &= (ushort)~udata[0x22 / 2];
                ResetInterrupts();
                if (timCnt[0] == 0xffff) udata[0x20 / 2] |= 0x40;
                if (timCnt[1] == 0xffff) udata[0x20 / 2] |= 0x80;
                if (timCnt[2] == 0xffff) udata[0x20 / 2] |= 0x100;
                break;
            case 0x24: case 0x25: case 0x26: case 0x27: case 0x28: case 0x29:
                IrqTimA = DecodeSCI(6); IrqTimBC = DecodeSCI(7); IrqMidi = DecodeSCI(3); IrqCPU = DecodeSCI(5); IrqDMA = DecodeSCI(4);
                break;
            case 0x2a: case 0x2b: mcieb = udata[0x2a / 2]; break;
            case 0x2c: case 0x2d: if ((udata[0x2c / 2] & 0x20) != 0) mcipd |= 0x20; break;
            case 0x2e: case 0x2f: mcipd &= ~udata[0x2e / 2]; break;
        }
    }

    private void UpdateRegR(int reg, int readMask, bool sideEffects)
    {
        switch (reg & 0x3f)
        {
            case 4: case 5:
                {
                    int v = midiStack[midiR];
                    v |= 0x0800;   // MIDI 출력은 바로 보냄 = 늘 빔
                    if (midiInOverflow) v |= 0x0400;
                    if (((midiW + 1) & 31) == midiR) v |= 0x0200;
                    if (midiR == midiW) v |= 0x0100;
                    udata[0x4 / 2] = (ushort)v;
                    if ((readMask & 0x00ff) != 0 && sideEffects)
                    {
                        midiInOverflow = false;
                        if (midiR != midiW) { ++midiR; midiR &= 31; }
                        if (midiR == midiW) { Clear(IrqMidi); udata[0x20 / 2] &= unchecked((ushort)~8); }
                    }
                }
                break;
            case 8: case 9: udata[0x8 / 2] = (ushort)latchedMslcData; break;
            case 0x2a: case 0x2b: udata[0x2a / 2] = (ushort)mcieb; break;
            case 0x2c: case 0x2d: udata[0x2c / 2] = (ushort)mcipd; break;
        }
    }

    private void W16(int addr, int val)
    {
        addr &= 0xffff;
        if (addr < 0x400)
        {
            int sn = addr / 0x20; addr &= 0x1f;
            slots[sn].data[addr >> 1] = (ushort)val;
            UpdateSlotReg(sn, addr & 0x1f);
        }
        else if (addr < 0x600)
        {
            if (addr < 0x430)
            {
                if (addr == 0x420 || addr == 0x42e) udata[(addr & 0x3f) >> 1] |= (ushort)(val & 0x20);
                else udata[(addr & 0x3f) >> 1] = (ushort)val;
                UpdateReg(addr & 0x3f);
            }
        }
        else if (addr < 0x700) ringbuf[((addr - 0x600) / 2) & 127] = (short)val;
        else
        {
            if (addr < 0x780) dsp.COEF[(addr - 0x700) / 2] = (short)val;
            else if (addr < 0x7c0) dsp.MADRS[(addr - 0x780) / 2] = (ushort)val;
            else if (addr < 0x800) { }
            else if (addr < 0xC00)
            {
                dsp.MPRO[(addr - 0x800) / 2] = (ushort)val;
                if (addr == 0xBF0) dsp.Start();
            }
        }
    }

    private int R16(int addr, int readMask, bool sideEffects)
    {
        int v = 0;
        addr &= 0xffff;
        if (addr < 0x400) v = slots[addr / 0x20].data[(addr & 0x1f) >> 1];
        else if (addr < 0x600) { if (addr < 0x430) { UpdateRegR(addr & 0x3f, readMask, sideEffects); v = udata[(addr & 0x3f) >> 1]; } }
        else if (addr < 0x700) v = (ushort)ringbuf[((addr - 0x600) / 2) & 127];
        else if (addr < 0x780) v = (ushort)dsp.COEF[(addr - 0x700) / 2];
        else if (addr < 0x7c0) v = dsp.MADRS[(addr - 0x780) / 2];
        else if (addr < 0x800) v = dsp.MADRS[(addr - 0x7c0) / 2];
        else if (addr < 0xC00) v = dsp.MPRO[(addr - 0x800) / 2];
        else if (addr < 0xE00) v = (addr & 2) != 0 ? dsp.TEMP[(addr >> 2) & 0x7f] & 0xffff : (dsp.TEMP[(addr >> 2) & 0x7f] >> 16) & 0xffff;
        else if (addr < 0xE80) v = (addr & 2) != 0 ? dsp.MEMS[(addr >> 2) & 0x1f] & 0xffff : (dsp.MEMS[(addr >> 2) & 0x1f] >> 16) & 0xffff;
        else if (addr < 0xEC0) v = (addr & 2) != 0 ? dsp.MIXS[(addr >> 2) & 0xf] & 0xffff : (dsp.MIXS[(addr >> 2) & 0xf] >> 16) & 0xffff;
        else if (addr < 0xEE0) v = (ushort)dsp.EFREG[((addr - 0xec0) / 2) & 15];
        return v & 0xffff;
    }

    /// <summary>호스트 읽기 (바이트 주소 짝수, mask = 읽는 바이트: FF00h 위 · 00FFh 아래 · FFFFh 낱말).</summary>
    public int Read(int addr, int mask = 0xffff) { return R16(addr & 0xffe, mask, true); }

    /// <summary>호스트 쓰기 (mask 바이트만 바꿈) — MAME처럼 지금 값을 부작용 없이 읽어 섞은 뒤 쓴다.</summary>
    public void Write(int addr, int value, int mask = 0xffff)
    {
        addr &= 0xffe;
        int tmp = R16(addr, 0xffff, false);
        tmp = (tmp & ~mask) | (value & mask);
        W16(addr, tmp);
    }

    private void ExecDma()
    {
        var tmp = new ushort[3];
        if (ddir == 0) for (int i = 0; i < 3; i++) tmp[i] = udata[(0x12 + i * 2) / 2];
        if (ddir != 0)
        {
            if (dgate != 0) for (int i = 0; i < dtlg; i += 2) { WriteWord(dmea, 0); dmea += 2; }
            else for (int i = 0; i < dtlg; i += 2) { WriteWord(dmea, R16(drga, 0xffff, false)); dmea += 2; drga += 2; }
        }
        else
        {
            if (dgate != 0) for (int i = 0; i < dtlg; i += 2) { W16(drga, 0); drga += 2; }
            else for (int i = 0; i < dtlg; i += 2) { W16(drga, ReadWord(dmea) & 0xffff); dmea += 2; drga += 2; }
        }
        if (ddir == 0) for (int i = 0; i < 3; i++) udata[(0x12 + i * 2) / 2] = tmp[i];
        udata[0x16 / 2] &= unchecked((ushort)~0x1000);
        if ((udata[0x1e / 2] & 0x10) != 0) Assert(IrqDMA);
    }

    // ------------------------------------------------------------ 표본

    private int UpdateSlot(Slot s, ref int rbufDst)
    {
        if (s.SSCTL == 3) return 0;
        int sample = 0;
        int step = (int)s.step;
        if (s.PLFOS != 0) { step = step * PlfoStep(s.PLFO); step >>= SHIFT; }
        uint addr1, addr2;
        if (s.PCM8B != 0) { addr1 = s.cur_addr >> SHIFT; addr2 = s.nxt_addr >> SHIFT; }
        else { addr1 = (s.cur_addr >> (SHIFT - 1)) & ~1u; addr2 = (s.nxt_addr >> (SHIFT - 1)) & ~1u; }
        if (s.MDL != 0 || s.MDXSL != 0 || s.MDYSL != 0)
        {
            int smp = (ringbuf[(bufptr + s.MDXSL) & 63] + ringbuf[(bufptr + s.MDYSL) & 63]) / 2;
            smp <<= 0xA;
            smp >>= 0x1A - s.MDL;
            if (s.PCM8B == 0) smp <<= 1;
            addr1 = (uint)(addr1 + smp); addr2 = (uint)(addr2 + smp);
        }
        if (s.SSCTL == 0)
        {
            int fpart = (int)(s.cur_addr & ((1 << SHIFT) - 1));
            if (s.PCM8B != 0)
            {
                int p1 = ReadByte(s.SA + addr1), p2 = ReadByte(s.SA + addr2);
                int v = (p1 << 8) * ((1 << SHIFT) - fpart) + (p2 << 8) * fpart;
                sample = v >> SHIFT;
            }
            else
            {
                int p1 = ReadWord(s.SA + addr1), p2 = ReadWord(s.SA + addr2);
                int v = p1 * ((1 << SHIFT) - fpart) + p2 * fpart;
                sample = v >> SHIFT;
            }
        }
        else if (s.SSCTL == 1) sample = (short)(rnd.Next() & 0xffff);
        else sample = 0;
        if ((s.SBCTL & 1) != 0) sample ^= 0x7FFF;
        if ((s.SBCTL & 2) != 0) sample = (short)(sample ^ 0x8000);

        if (s.Backwards != 0) s.cur_addr = (uint)(s.cur_addr - step); else s.cur_addr = (uint)(s.cur_addr + step);
        s.nxt_addr = s.cur_addr + (1 << SHIFT);
        addr1 = s.cur_addr >> SHIFT; addr2 = s.nxt_addr >> SHIFT;
        uint LSA = s.LSA, LEA = s.LEA;
        if (addr1 >= LSA && s.Backwards == 0 && s.LPSLNK != 0 && s.EG.state == ATTACK) s.EG.state = DECAY1;

        for (int sel = 0; sel < 2; sel++)
        {
            uint a = sel == 0 ? addr1 : addr2;
            ref uint sa = ref (sel == 0 ? ref s.cur_addr : ref s.nxt_addr);
            int rem;
            switch (s.LPCTL)
            {
                case 0:
                    if (a >= LSA && a >= LEA) StopSlot(s, false);
                    break;
                case 1:
                    if (a >= LEA) { rem = (int)(sa - (LEA << SHIFT)); sa = (uint)((LSA << SHIFT) + rem); }
                    break;
                case 2:
                    if (a >= LSA && s.Backwards == 0) { rem = (int)(sa - (LSA << SHIFT)); sa = (uint)((LEA << SHIFT) - rem); s.Backwards = 1; }
                    else if ((a < LSA || (sa & 0x80000000) != 0) && s.Backwards != 0) { rem = (int)((LSA << SHIFT) - sa); sa = (uint)((LEA << SHIFT) - rem); }
                    break;
                case 3:
                    if (a >= LEA) { rem = (int)(sa - (LEA << SHIFT)); sa = (uint)((LEA << SHIFT) - rem); s.Backwards = 1; }
                    else if ((a < LSA || (sa & 0x80000000) != 0) && s.Backwards != 0) { rem = (int)((LSA << SHIFT) - sa); sa = (uint)((LSA << SHIFT) + rem); s.Backwards = 0; }
                    break;
            }
        }

        if (s.SDIR == 0)
        {
            if (s.ALFOS != 0) { sample = sample * AlfoStep(s.ALFO); sample >>= SHIFT; }
            if (s.EG.state == ATTACK) sample = (sample * EGUpdate(s)) >> SHIFT;
            else sample = (sample * EG_TABLE[EGUpdate(s) >> (SHIFT - 10)]) >> SHIFT;
        }
        if (s.STWINH == 0)
        {
            int enc = (s.SDIR == 0 ? s.TL : 0) | (0x7 << 0xd);
            rbufDst = (short)((sample * LPANTABLE[enc]) >> (SHIFT + 1));
        }
        return sample;
    }

    /// <summary>출력 표본 하나 (SampleRate Hz): 타이머 · 슬롯 32개 · DSP. 결과는 16비트 범위 (DAC18B면 18비트를 16비트로).</summary>
    public void Step(out int left, out int right)
    {
        for (int n = 0; n < 3; n++)
            if (timLeft[n] >= 0) { timLeft[n] -= 1; if (timLeft[n] < 0) TimerFired(n); }

        int smpl = 0, smpr = 0;
        for (int sl = 0; sl < 32; ++sl)
        {
            var s = slots[sl];
            if (s.active != 0)
            {
                int rb = ringbuf[bufptr];
                int sample = UpdateSlot(s, ref rb);
                ringbuf[bufptr] = (short)rb;
                int effTl = s.SDIR != 0 ? 0 : s.TL;
                int enc = effTl | (s.IMXL << 0xd);
                dsp.SetSample((sample * LPANTABLE[enc]) >> (SHIFT - 2), s.ISEL);
                if (!Muted[sl])
                {
                    enc = effTl | (s.DIPAN << 0x8) | (s.DISDL << 0xd);
                    smpl += (sample * LPANTABLE[enc]) >> SHIFT;
                    smpr += (sample * RPANTABLE[enc]) >> SHIFT;
                }
            }
            ++bufptr; bufptr &= 63;
        }
        dsp.Step();
        for (int i = 0; i < 16; ++i)
        {
            var s = slots[i];
            if (s.EFSDL != 0)
            {
                int enc = (s.EFPAN << 0x8) | (s.EFSDL << 0xd);
                smpl += (dsp.EFREG[i] * LPANTABLE[enc]) >> SHIFT;
                smpr += (dsp.EFREG[i] * RPANTABLE[enc]) >> SHIFT;
            }
        }
        if (DAC18B) { left = Math.Clamp(smpl, -131072, 131071) >> 2; right = Math.Clamp(smpr, -131072, 131071) >> 2; }
        else { left = Math.Clamp(smpl >> 2, -32768, 32767); right = Math.Clamp(smpr >> 2, -32768, 32767); }
        int mv = MasterVolume;
        left = left * mv / 15; right = right * mv / 15;

        var m = slots[latchedMslc];
        int SGC = m.EG.state & 3, CA = (int)((m.cur_addr >> (SHIFT + 12)) & 0xf), EG = (0x1f - (m.EG.volume >> (EG_SHIFT + 5))) & 0x1f;
        latchedMslcData = (CA << 7) | (SGC << 5) | EG;
    }

    // ------------------------------------------------------------ 채널 보기

    public bool SlotActive(int i) { return slots[i & 31].active != 0; }
    public double SlotFrequency(int i)
    {
        var s = slots[i & 31];
        return s.active != 0 ? (double)s.step / (1 << SHIFT) * 44100.0 : 0;
    }
    public float SlotLevel(int i)
    {
        var s = slots[i & 31];
        if (s.active == 0) return 0;
        return (s.EG.volume >> EG_SHIFT) / 1023f * (1 - s.TL / 255f);
    }

    /// <summary>진단: DSP 상태 · 효과 출력 · 울리는 슬롯의 레벨 설정.</summary>
    public string Describe()
    {
        var sb = new System.Text.StringBuilder();
        sb.Append("scieb " + udata[0x1e / 2].ToString("X3") + " scipd " + udata[0x20 / 2].ToString("X3") + " lv " + SCILV(0).ToString("X2") + "/" + SCILV(1).ToString("X2") + "/" + SCILV(2).ToString("X2") + " tim " + string.Join("/", timLeft.Select(t => t.ToString("0"))) + " midi " + MidiInCount + " | ");
        sb.Append("dsp " + (dsp.Stopped ? "off" : "steps " + dsp.LastStep) + " rbl " + dsp.RBL + " rbp " + dsp.RBP + " efsdl");
        for (int i = 0; i < 18; i++) if (slots[i].EFSDL != 0) sb.Append(" " + i + ":" + slots[i].EFSDL + "/" + slots[i].EFPAN.ToString("X"));
        sb.Append(" | slots");
        for (int i = 0; i < 32; i++)
        {
            var s = slots[i];
            if (s.active == 0) continue;
            sb.Append(" " + i + "[tl" + s.TL.ToString("X2") + " di" + s.DISDL + " im" + s.IMXL + " is" + s.ISEL + (s.PCM8B != 0 ? " 8b" : "") + (s.SDIR != 0 ? " sdir" : "") + " eg" + (s.EG.volume >> (EG_SHIFT + 5)) + "]");
        }
        return sb.ToString();
    }

    // ------------------------------------------------------------ DSP

    private sealed class Dsp
    {
        public Scsp Owner;
        public uint RBP;
        public int RBL;
        public readonly short[] COEF = new short[64];
        public readonly ushort[] MADRS = new ushort[32];
        public readonly ushort[] MPRO = new ushort[128 * 4];
        public readonly int[] TEMP = new int[128], MEMS = new int[32];
        public uint DEC;
        public readonly int[] MIXS = new int[16];
        public readonly short[] EXTS = new short[2];
        public readonly short[] EFREG = new short[16];
        public bool Stopped;
        public int LastStep;

        public void Init()
        {
            Array.Clear(COEF); Array.Clear(MADRS); Array.Clear(MPRO); Array.Clear(TEMP); Array.Clear(MEMS); Array.Clear(MIXS); Array.Clear(EFREG);
            DEC = 0; RBP = 0; RBL = 8 * 1024; Stopped = true; LastStep = 0;
        }

        private static int Sext(int v, int bits) { int sh = 32 - bits; return (v << sh) >> sh; }

        private static ushort Pack(int val)
        {
            int sign = (val >> 23) & 1;
            uint temp = (uint)((val ^ (val << 1)) & 0xFFFFFF);
            int exponent = 0;
            for (int k = 0; k < 12; k++) { if ((temp & 0x800000) != 0) break; temp <<= 1; exponent += 1; }
            if (exponent < 12) val = (val << exponent) & 0x3FFFFF; else val <<= 11;
            val >>= 11;
            val &= 0x7FF;
            val |= sign << 15;
            val |= exponent << 11;
            return (ushort)val;
        }

        private static int Unpack(ushort val)
        {
            int sign = (val >> 15) & 1;
            int exponent = (val >> 11) & 0xF;
            int mantissa = val & 0x7FF;
            int uval = mantissa << 11;
            if (exponent > 11) { exponent = 11; uval |= sign << 22; }
            else uval |= (sign ^ 1) << 22;
            uval |= sign << 23;
            uval <<= 8; uval >>= 8;
            uval >>= exponent;
            return uval;
        }

        public void SetSample(int sample, int sel) { MIXS[sel] += sample; }

        public void Start()
        {
            Stopped = false;
            int i;
            for (i = 127; i >= 0; --i) if (MPRO[i * 4] != 0 || MPRO[i * 4 + 1] != 0 || MPRO[i * 4 + 2] != 0 || MPRO[i * 4 + 3] != 0) break;
            LastStep = i + 1;
        }

        public void Step()
        {
            if (Stopped) return;
            Array.Clear(EFREG);
            int ACC = 0, MEMVAL = 0, FRC_REG = 0, Y_REG = 0;
            uint ADRS_REG = 0;
            for (int step = 0; step < LastStep; ++step)
            {
                int ip = step * 4;
                int i0 = MPRO[ip], i1 = MPRO[ip + 1], i2 = MPRO[ip + 2], i3 = MPRO[ip + 3];
                int TRA = (i0 >> 8) & 0x7f, TWT = (i0 >> 7) & 1, TWA = i0 & 0x7f;
                int XSEL = (i1 >> 15) & 1, YSEL = (i1 >> 13) & 3, IRA = (i1 >> 6) & 0x3f, IWT = (i1 >> 5) & 1, IWA = i1 & 0x1f;
                int TABLE = (i2 >> 15) & 1, MWT = (i2 >> 14) & 1, MRD = (i2 >> 13) & 1, EWT = (i2 >> 12) & 1, EWA = (i2 >> 8) & 0xf;
                int ADRL = (i2 >> 7) & 1, FRCL = (i2 >> 6) & 1, SHIFTv = (i2 >> 4) & 3, YRL = (i2 >> 3) & 1, NEGB = (i2 >> 2) & 1, ZERO = (i2 >> 1) & 1, BSEL = i2 & 1;
                int NOFL = (i3 >> 15) & 1, COEFi = (i3 >> 9) & 0x3f, MASA = (i3 >> 2) & 0x1f, ADREB = (i3 >> 1) & 1, NXADR = i3 & 1;

                int INPUTS;
                if (IRA <= 0x1f) INPUTS = MEMS[IRA];
                else if (IRA <= 0x2F) INPUTS = MIXS[IRA - 0x20] << 4;
                else if (IRA <= 0x31) INPUTS = EXTS[IRA - 0x30] << 8;
                else return;
                INPUTS = Sext(INPUTS, 24);
                if (IWT != 0) { MEMS[IWA] = MEMVAL; if (IRA == IWA) INPUTS = MEMVAL; }

                int B;
                if (ZERO == 0)
                {
                    B = BSEL != 0 ? ACC : Sext(TEMP[(TRA + DEC) & 0x7f], 24);
                    if (NEGB != 0) B = 0 - B;
                }
                else B = 0;
                int X = XSEL != 0 ? INPUTS : Sext(TEMP[(TRA + DEC) & 0x7f], 24);
                int Y = 0;
                if (YSEL == 0) Y = FRC_REG;
                else if (YSEL == 1) Y = COEF[COEFi] >> 3;
                else if (YSEL == 2) Y = (Y_REG >> 11) & 0x1fff;
                else if (YSEL == 3) Y = (Y_REG >> 4) & 0x0fff;
                if (YRL != 0) Y_REG = INPUTS;

                int SHIFTED = 0;
                if (SHIFTv == 0) SHIFTED = Math.Clamp(ACC, -0x00800000, 0x007fffff);
                else if (SHIFTv == 1) SHIFTED = Math.Clamp(ACC * 2, -0x00800000, 0x007fffff);
                else if (SHIFTv == 2) SHIFTED = Sext(ACC * 2, 24);
                else SHIFTED = Sext(ACC, 24);

                Y = Sext(Y, 13);
                long v = ((long)X * Y) >> 12;
                ACC = (int)(v + B);
                if (TWT != 0) TEMP[(TWA + DEC) & 0x7f] = SHIFTED;
                if (FRCL != 0) FRC_REG = SHIFTv == 3 ? SHIFTED & 0x0fff : (SHIFTED >> 11) & 0x1fff;

                if (MRD != 0 || MWT != 0)
                {
                    uint ADDR = MADRS[MASA];
                    if (TABLE == 0) ADDR += DEC;
                    if (ADREB != 0) ADDR += ADRS_REG & 0x0FFF;
                    if (NXADR != 0) ADDR++;
                    if (TABLE == 0) ADDR &= (uint)(RBL - 1); else ADDR &= 0xffff;
                    ADDR += RBP << 12;
                    ADDR <<= 1;
                    if (MRD != 0 && (step & 1) != 0)
                    {
                        int w = Owner.ReadWord(ADDR) & 0xffff;
                        MEMVAL = NOFL != 0 ? (short)w << 8 : Unpack((ushort)w);
                    }
                    if (MWT != 0 && (step & 1) != 0)
                    {
                        if (NOFL != 0) Owner.WriteWord(ADDR, SHIFTED >> 8);
                        else Owner.WriteWord(ADDR, Pack(SHIFTED));
                    }
                }
                if (ADRL != 0) ADRS_REG = SHIFTv == 3 ? (uint)((SHIFTED >> 12) & 0xfff) : (uint)(INPUTS >> 16);
                if (EWT != 0) EFREG[EWA] += (short)(SHIFTED >> 8);
            }
            --DEC;
            Array.Clear(MIXS);
        }
    }
}
