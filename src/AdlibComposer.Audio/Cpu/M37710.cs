// Mitsubishi M37702 / M37710 (MELPS 7700) — MAME src/devices/cpu/m37710 (m37710.cpp · m37710op.h · m37710il.h)을 C#으로 옮김.
// license:BSD-3-Clause, copyright-holders:R. Belmont, Karl Stenerud
using System;

namespace AdlibComposer.Audio.Cpu;

/// <summary>M37710이 보는 바깥 버스 (24비트 주소, 리틀 엔디언). 0000h~027Fh (내부 레지스터 · RAM)는 CPU가 직접 다루고 여기로 오지 않는다.
/// 16비트 접근은 짝수 주소로만 온다 (홀수면 CPU가 바이트 둘로 나눔).</summary>
public interface IM37710Bus
{
    byte Read8(int addr);
    void Write8(int addr, byte value);
    ushort Read16(int addr);
    void Write16(int addr, ushort value);
    /// <summary>포트 입력 (p = 0~10, 방향 레지스터가 입력인 비트만 쓰임).</summary>
    byte PortIn(int p);
}

/// <summary>
/// Mitsubishi M37702 · M37710 (MELPS 7700, 65816과 닮은 16비트 MCU): MAME 코어를 그대로 옮김 (명령 · M / X 깃발 · B 누산기 · 곱셈 나눗셈 · 블록 옮김).
/// 내부: 포트 레지스터 (02h~15h), 타이머 A0~A4 · B0~B2 (타이머 모드만, 주기 = 분주 (2 · 16 · 64 · 512) × (값 + 1) 입력 클럭), 인터럽트 제어 (70h~7Fh, 우선도 3비트), 내부 RAM 80h~27Fh.
/// 사이클 = 입력 클럭 ÷ 2 (MAME execute_clocks_to_cycles). 남코 System 11 · 22 · NB-1 · NA-1 사운드 MCU (C74 · C75 · C76 · C69 · C70).
/// <para>인터럽트 줄 번호는 MAME와 같다 (<see cref="LineIrq0"/> = 19, <see cref="LineIrq2"/> = 17, <see cref="LineAdc"/> = 4 …). <see cref="SetIrqLine"/> = HOLD_LINE (받으면 저절로 내려감).</para>
/// </summary>
public sealed class M37710
{
    public const int LineAdc = 4, LineTimerB2 = 9, LineTimerB1 = 10, LineTimerB0 = 11, LineTimerA4 = 12, LineTimerA0 = 16, LineIrq2 = 17, LineIrq1 = 18, LineIrq0 = 19;
    private const int InterruptMax = 25, Maskable = 20;
    private static readonly int[] Vectors =
    {
        0xffce, 0xffd0, 0xffd2, 0xffd4, 0xffd6, 0xffd8, 0xffda, 0xffdc, 0xffde, 0xffe0, 0xffe2, 0xffe4, 0xffe6, 0xffe8, 0xffea, 0xffec, 0xffee, 0xfff0, 0xfff2, 0xfff4,
        0xfff6, 0xfff8, 0xfffa, 0xfffc, 0xfffe,
    };

    private readonly IM37710Bus bus;

    // 레지스터 (MAME와 같은 꼴: M = 1이면 A는 아래 8비트, 위 바이트는 b에 둠)
    public uint A, B, BA, BB, X, XH, Y, YH, S, PC, PPC, PG, DT, DPR;
    private uint flagM, flagX, flagN, flagV, flagD, flagI, flagZ, flagC;
    private uint ipl;
    private int lineIrq;
    /// <summary>1 = WAI (인터럽트 기다림), 2 = STP.</summary>
    public int Stopped;
    public long Cycles;
    public long Unimplemented;
    private int clk;

    // 내부 주변 장치
    public readonly byte[] InternalRam = new byte[0x200];
    private readonly byte[] portReg = new byte[11], portDir = new byte[11];
    private readonly byte[] intControl = new byte[Maskable];
    private readonly ushort[] timerReg = new ushort[8];
    private readonly byte[] timerMode = new byte[8];
    private byte countStart, oneShot, upDown, procMode, watchdogFreq, adControl, adSweep = 3;
    private readonly byte[] uartMode = new byte[2], uartCtrl0 = { 8, 8 }, uartCtrl1 = { 2, 2 }, uartBaud = new byte[2];
    private readonly double[] timerPeriod = new double[8];   // 사이클 (0 = 멈춤)
    private long adNext = -1;                                 // A-D 변환 끝 (사이클, −1 = 없음)
    /// <summary>A-D 입력 (줄 0~7, 0~3FFh). 없으면 0.</summary>
    public Func<int, int> Analog;
    /// <summary>포트 출력 래치에 쓸 때 (p, 값) — 보드가 출력 핀을 보려면 (NA-1 포트 4 · 5).</summary>
    public Action<int, byte> PortOut;
    private readonly ushort[] adResult = new ushort[8];
    private readonly double[] timerNext = new double[8];
    /// <summary>타이머가 울린 수 (진단).</summary>
    public readonly long[] TimerFires = new long[8];
    /// <summary>받은 인터럽트 수 (줄마다, 진단).</summary>
    public readonly long[] Taken = new long[InterruptMax];

    public M37710(IM37710Bus bus) { this.bus = bus; Reset(); }

    public bool FlagM => flagM != 0;
    public bool FlagX => flagX != 0;
    public uint Ps => GetPs();
    public uint Ipl => ipl;

    // ===================== 메모리 =====================

    private uint Read8(uint a)
    {
        a &= 0xffffff;
        if (a < 0x280) return ReadInternal((int)a);
        return bus.Read8((int)a);
    }

    private void Write8(uint a, uint v)
    {
        a &= 0xffffff;
        if (a < 0x280) { WriteInternal((int)a, (byte)v); return; }
        bus.Write8((int)a, (byte)v);
    }

    private uint Read16(uint a)
    {
        a &= 0xffffff;
        if ((a & 1) != 0 || a < 0x280) return Read8(a) | Read8(a + 1) << 8;
        return bus.Read16((int)a);
    }

    private void Write16(uint a, uint v)
    {
        a &= 0xffffff;
        if ((a & 1) != 0 || a < 0x280) { Write8(a, v & 0xff); Write8(a + 1, (v >> 8) & 0xff); return; }
        bus.Write16((int)a, (ushort)v);
    }

    private uint Read24(uint a)
    {
        if ((a & 1) != 0) return Read8(a) | Read16(a + 1) << 8;
        return Read16(a) | Read8(a + 2) << 16;
    }

    /// <summary>진단용 바깥 읽기 (내부 레지스터 포함).</summary>
    public byte Peek(int addr) { return (byte)Read8((uint)addr); }

    private uint ReadInternal(int a)
    {
        if (a >= 0x80) return InternalRam[a - 0x80];
        if (a >= 0x02 && a <= 0x15)
        {
            int off = a - 2, p = (off & ~3) / 2 + (off & 1);   // 02h P0 · 03h P1 · 04h P0방향 · 05h P1방향 · 06h P2 …
            bool dir = (off & 2) != 0;
            if (p > 10) return 0;
            if (dir) return portDir[p];
            byte d = portDir[p];
            return d != 0xff ? (uint)((bus.PortIn(p) & ~d) | (portReg[p] & d)) & 0xff : portReg[p];
        }
        switch (a)
        {
            case 0x1E: return adControl;
            case 0x1F: return adSweep;
            case 0x30: return uartMode[0];
            case 0x34: return uartCtrl0[0];
            case 0x35: return uartCtrl1[0];
            case 0x38: return uartMode[1];
            case 0x3C: return uartCtrl0[1];
            case 0x3D: return uartCtrl1[1];
            case 0x40: return countStart;
            case 0x44: return (uint)(upDown & 0x1f);
            case 0x5E: return (uint)(procMode & 0xf7);
            case 0x61: return watchdogFreq;
        }
        if (a >= 0x20 && a <= 0x2F) { int l = (a - 0x20) >> 1; return (a & 1) == 0 ? (uint)(adResult[l] & 0xff) : (uint)(adResult[l] >> 8); }
        if (a >= 0x46 && a <= 0x55) { int t = (a - 0x46) >> 1; return (a & 1) == 0 ? (uint)(timerReg[t] & 0xff) : (uint)(timerReg[t] >> 8); }
        if (a >= 0x56 && a <= 0x5D) return timerMode[a - 0x56];
        if (a >= 0x70 && a <= 0x7F) { int lv = IntLevel(a); return lv >= 0 ? intControl[lv] : 0u; }
        return 0;
    }

    private static int IntLevel(int a)
    {
        // 70h A-D, 71h UART0 송신, 72h UART0 수신, 73h UART1 송신, 74h UART1 수신, 75h~79h 타이머 A0~A4, 7Ah~7Ch 타이머 B0~B2, 7Dh~7Fh INT0~INT2
        switch (a)
        {
            case 0x70: return LineAdc;
            case 0x71: return 7;
            case 0x72: return 8;
            case 0x73: return 5;
            case 0x74: return 6;
            case 0x7D: return LineIrq0;
            case 0x7E: return LineIrq1;
            case 0x7F: return LineIrq2;
        }
        if (a >= 0x75 && a <= 0x79) return LineTimerA0 - (a - 0x75);
        if (a >= 0x7A && a <= 0x7C) return LineTimerB0 - (a - 0x7A);
        return -1;
    }

    private void WriteInternal(int a, byte v)
    {
        if (a >= 0x80) { InternalRam[a - 0x80] = v; return; }
        if (a >= 0x02 && a <= 0x15)
        {
            int off = a - 2, p = (off & ~3) / 2 + (off & 1);
            if (p > 10) return;
            if ((off & 2) != 0) portDir[p] = v; else { portReg[p] = v; PortOut?.Invoke(p, v); }
            return;
        }
        switch (a)
        {
            case 0x1E:
                if ((v & 0x40) != 0 && (adControl & 0x40) == 0) { adNext = Cycles + 57 * ((v & 0x80) != 0 ? 2 : 4); if ((v & 0x10) != 0) v &= 0xf8; }
                else if ((v & 0x40) == 0) adNext = -1;
                adControl = v; return;
            case 0x1F: adSweep = v; return;
            case 0x30: uartMode[0] = v; return;
            case 0x31: uartBaud[0] = v; return;
            case 0x34: uartCtrl0[0] = (byte)((v & ~8) | (uartCtrl0[0] & 8)); return;
            case 0x35: uartCtrl1[0] = (byte)((uartCtrl1[0] & ((v & 4) != 0 ? 0xfa : 0x0a)) | (v & 5)); return;
            case 0x38: uartMode[1] = v; return;
            case 0x39: uartBaud[1] = v; return;
            case 0x3C: uartCtrl0[1] = (byte)((v & ~8) | (uartCtrl0[1] & 8)); return;
            case 0x3D: uartCtrl1[1] = (byte)((uartCtrl1[1] & ((v & 4) != 0 ? 0xfa : 0x0a)) | (v & 5)); return;
            case 0x40:
                {
                    byte prev = countStart;
                    countStart = v;
                    for (int i = 0; i < 8; i++) if ((v >> i & 1) != 0 && (prev >> i & 1) == 0) RecalcTimer(i);
                    return;
                }
            case 0x42: oneShot = v; return;
            case 0x44: upDown = v; return;
            case 0x5E: procMode = v; return;
            case 0x61: watchdogFreq = v; return;
        }
        if (a >= 0x46 && a <= 0x55)
        {
            int t = (a - 0x46) >> 1;
            timerReg[t] = (a & 1) == 0 ? (ushort)((timerReg[t] & 0xff00) | v) : (ushort)((timerReg[t] & 0x00ff) | v << 8);
            return;
        }
        if (a >= 0x56 && a <= 0x5D) { timerMode[a - 0x56] = v; return; }
        if (a >= 0x70 && a <= 0x7F)
        {
            int lv = IntLevel(a);
            if (lv < 0) return;
            intControl[lv] = v;
            UpdateIrqs();
        }
    }

    // ===================== 타이머 · 인터럽트 =====================

    private static readonly int[] TScales = { 2, 16, 64, 512 };

    private void RecalcTimer(int t)
    {
        if ((countStart >> t & 1) == 0) return;
        int tval = timerReg[t];
        if (tval == 0 && (timerMode[t] & 0xc0) == 0) return;   // MAME: 8MHz 타이머는 무시
        if ((timerMode[t] & 3) != 0) return;                     // 타이머 모드만
        double period = TScales[timerMode[t] >> 6] * (double)(tval + 1) / 2.0;   // 입력 클럭 → 사이클
        timerPeriod[t] = period;
        timerNext[t] = Cycles + period;
    }

    private void AdDone()
    {
        int line = adControl & 7;
        adResult[line] = (ushort)(Analog != null ? Analog(line) : 0);
        if ((adControl & 0x10) != 0) adControl = (byte)((adControl & 0xf8) | ((line + 1) & 7));
        if ((adControl & 0x08) != 0 || ((adControl & 0x10) != 0 && line != (adSweep & 3) * 2 + 1))
            adNext = Cycles + 57 * ((adControl & 0x80) != 0 ? 2 : 4);
        else { SetIrqLine(LineAdc, true); adControl &= 0xbf; adNext = -1; }
    }

    /// <summary>바깥 인터럽트 줄 올림 (HOLD_LINE: 받으면 내려감).</summary>
    public void SetIrqLine(int line, bool state)
    {
        if (line < 0 || line >= Maskable) return;
        if (state) { lineIrq |= 1 << line; intControl[line] |= 8; }
        else { lineIrq &= ~(1 << line); intControl[line] &= unchecked((byte)~8); }
    }

    private void UpdateIrqs()
    {
        int pending = lineIrq, wanted = -1;
        uint curpri = 0;
        for (int cur = InterruptMax - 1; cur >= 0; cur--)
        {
            if ((pending & (1 << cur)) == 0) continue;
            if (cur < Maskable)
            {
                uint thispri = (uint)(intControl[cur] & 7);
                if (flagI == 0 && thispri > curpri && thispri > ipl) { wanted = cur; curpri = thispri; }
            }
            else { wanted = cur; curpri = 7; break; }
        }
        if (wanted == -1) return;
        Taken[wanted]++;
        Stopped &= ~1;
        SetIrqLine(wanted, false);
        clk += 13;
        Push8(PG >> 16);
        Push16(PC);
        Push8(ipl);
        Push8(GetPs());
        flagI = 4;
        ipl = curpri;
        PG = 0;
        PC = Read16((uint)Vectors[wanted]);
    }

    private void InterruptSoftware(uint vector)
    {
        clk += 13;
        Push8(PG >> 16);
        Push16(PC);
        Push8(ipl);
        Push8(GetPs());
        flagI = 4;
        PG = 0;
        PC = Read16(vector);
    }

    public void Reset()
    {
        Array.Clear(timerPeriod, 0, 8);
        Stopped = 0;
        Array.Clear(portDir, 0, portDir.Length);
        adControl &= 7;
        adSweep = (byte)((adSweep & ~0xdc) | 3);
        for (int i = 0; i < 2; i++) { uartMode[i] = 0; uartCtrl0[i] = (byte)((uartCtrl0[i] & 0xe0) | 8); uartCtrl1[i] = 2; }
        countStart = 0; oneShot &= unchecked((byte)~0x1f); upDown = 0;
        Array.Clear(timerMode, 0, 8);
        procMode = 0; watchdogFreq &= unchecked((byte)~1);
        for (int i = 0; i <= LineTimerA0; i++) intControl[i] &= unchecked((byte)~0xf);
        for (int i = LineIrq2; i <= LineIrq0; i++) intControl[i] &= unchecked((byte)~0x3f);
        ipl = 0; flagM = 0; flagX = 0; flagD = 0; flagI = 4;
        lineIrq = 0;
        DPR = 0; PG = 0; DT = 0;
        S = (S & 0xff) | 0x100;
        XH = X & 0xff00; X &= 0xff;
        YH = Y & 0xff00; Y &= 0xff;
        B = A & 0xff00; A &= 0xff;
        BB = BA & 0xff00; BA &= 0xff;
        // MAME는 M0X0 표로 시작하면서 깃발은 0 — 다음 깃발 바꿈에서 맞춰진다. 표와 같게 M · X = 0 그대로 (A · X 위 바이트를 되돌림).
        A |= B; B = 0; BA |= BB; BB = 0; X |= XH; XH = 0; Y |= YH; YH = 0;
        PC = Read16(0xfffe);
    }

    /// <summary>사이클 end까지 돌린다 (타이머 · 인터럽트 포함).</summary>
    public void RunUntil(long end)
    {
        while (Cycles < end)
        {
            // 타이머
            long nextEvent = end;
            for (int t = 0; t < 8; t++)
            {
                if (timerPeriod[t] <= 0) continue;
                while (timerNext[t] <= Cycles) { timerNext[t] += timerPeriod[t]; TimerFires[t]++; SetIrqLine(LineTimerA0 - t, true); }
                long n = (long)Math.Ceiling(timerNext[t]);
                if (n < nextEvent) nextEvent = n;
            }
            if (adNext >= 0)
            {
                if (adNext <= Cycles) AdDone();
                if (adNext >= 0 && adNext < nextEvent) nextEvent = adNext;
            }
            if (lineIrq != 0) UpdateIrqs();
            if (Stopped != 0) { Cycles = Math.Max(Cycles + 1, nextEvent); continue; }
            while (Cycles < nextEvent && Stopped == 0) Step();
        }
    }

    /// <summary>명령 하나 (사이클을 돌려줌).</summary>
    public int Step()
    {
        clk = 0;
        if (Stopped != 0) { Cycles++; return 1; }
        PPC = PC;
        PC = (PC + 1) & 0xffff;
        int op = (int)Read8(PG | PPC);
        Exec(op);
        if (clk <= 0) clk = 1;
        Cycles += clk;
        return clk;
    }

    // ===================== 깃발 =====================

    private uint GetPs()
    {
        return (flagN & 0x80) | ((flagV >> 1) & 0x40) | flagM | flagX | flagD | flagI | ((flagZ == 0 ? 1u : 0u) << 1) | ((flagC >> 8) & 1);
    }

    private void SetFlagMX(uint value)
    {
        if (flagM != 0)
        {
            if ((value & 0x20) == 0) { A |= B; B = 0; BA |= BB; BB = 0; flagM = 0; }
        }
        else if ((value & 0x20) != 0) { B = A & 0xff00; A &= 0xff; BB = BA & 0xff00; BA &= 0xff; flagM = 0x20; }
        if (flagX != 0)
        {
            if ((value & 0x10) == 0) { X |= XH; XH = 0; Y |= YH; YH = 0; flagX = 0; }
        }
        else if ((value & 0x10) != 0) { XH = X & 0xff00; X &= 0xff; YH = Y & 0xff00; Y &= 0xff; flagX = 0x10; }
    }

    private void SetPs(uint value)
    {
        flagN = value;
        flagV = value << 1;
        flagD = value & 8;
        flagZ = (value & 2) == 0 ? 1u : 0u;
        flagC = value << 8;
        SetFlagMX(value);
        flagI = value & 4;
    }

    private uint C1 => (flagC >> 8) & 1;
    private bool CondCC() { return (flagC & 0x100) == 0; }
    private bool CondCS() { return (flagC & 0x100) != 0; }
    private bool CondEQ() { return flagZ == 0; }
    private bool CondNE() { return flagZ != 0; }
    private bool CondMI() { return (flagN & 0x80) != 0; }
    private bool CondPL() { return (flagN & 0x80) == 0; }
    private bool CondVC() { return (flagV & 0x80) == 0; }
    private bool CondVS() { return (flagV & 0x80) != 0; }

    // ===================== 스택 =====================

    private void Push8(uint v) { Write8(S, v & 0xff); S = (S - 1) & 0xffff; }
    private uint Pull8() { S = (S + 1) & 0xffff; return Read8(S); }
    private void Push16(uint v) { Push8(v >> 8); Push8(v); }
    private uint Pull16() { uint r = Pull8(); return r | Pull8() << 8; }
    private uint Pull24() { uint r = Pull8(); r |= Pull8() << 8; return r | Pull8() << 16; }

    private void Jump16(uint a) { PC = a & 0xffff; }
    private void Jump24(uint a) { PG = a & 0xff0000; PC = a & 0xffff; }
    private void Branch8(uint off) { PC = (uint)(PC + (sbyte)(byte)off) & 0xffff; }
    private void Branch16(uint off) { PC = (PC + off) & 0xffff; }

    // ===================== 주소 방식 =====================

    private enum Md { IMM, D, A, AL, DX, DY, AX, ALX, AY, DI, DLI, AI, DXI, DIY, DLIY, AXI, S, SIY }
    private enum Ix { X, Y }

    //                                     IMM D  A  AL DX DY AX ALX AY DI DLI AI DXI DIY DLIY AXI S SIY
    private static readonly int[] ClkR = { 0, 1, 2, 3, 2, 2, 2, 3, 2, 3, 4, 4, 4, 3, 4, 4, 2, 5 };
    private static readonly int[] ClkW = { 0, 1, 2, 3, 2, 2, 3, 3, 3, 3, 4, 4, 4, 3, 4, 4, 2, 5 };

    private uint Imm8() { uint a = PG | PC; PC = (PC + 1) & 0xffff; return Read8(a); }
    private uint Imm16() { uint a = PG | PC; PC = (PC + 2) & 0xffff; return Read16(a); }
    private uint Imm24() { uint a = PG | PC; PC = (PC + 3) & 0xffff; return Read24(a); }

    private uint EaD() { if ((DPR & 0xff) != 0) clk++; return (DPR + Imm8()) & 0xffff; }
    private uint EaA() { return DT | Imm16(); }

    private uint Ea(Md m)
    {
        switch (m)
        {
            case Md.D: return EaD();
            case Md.A: return EaA();
            case Md.AL: return Imm24();
            case Md.DX: return (DPR + Imm8() + X) & 0xffff;
            case Md.DY: return (DPR + Imm8() + Y) & 0xffff;
            case Md.AX: { uint t = EaA(); if (((t ^ (t + X)) & 0xff00) != 0) clk++; return t + X; }
            case Md.ALX: return Imm24() + X;
            case Md.AY: { uint t = EaA(); if (((t ^ (t + X)) & 0xff00) != 0) clk++; return t + Y; }
            case Md.DI: return DT | Read16(EaD());
            case Md.DLI: return Read24(EaD());
            case Md.AI: return Read16(Imm16());
            case Md.DXI: return DT | Read16((DPR + Imm8() + X) & 0xffff);
            case Md.DIY: { uint t = DT | Read16(EaD()); if (((t ^ (t + X)) & 0xff00) != 0) clk++; return t + Y; }
            case Md.DLIY: return Read24(EaD()) + Y;
            case Md.AXI: return Read16((Imm16() + X) & 0xffff);
            case Md.S: return (S + Imm8()) & 0xffff;
            case Md.SIY: return ((Read16(S + Imm8()) + Y) & 0xffff) | DT;
        }
        return 0;
    }

    private uint Oper8(Md m) { return m == Md.IMM ? Imm8() : Read8(Ea(m)); }
    private uint Oper16(Md m) { return m == Md.IMM ? Imm16() : Read16(Ea(m)); }

    // ===================== 명령 =====================

    private ref uint Acc(bool b) { if (b) return ref BA; return ref A; }

    private void Adc(Md m, bool b)
    {
        ref uint acc = ref Acc(b);
        if (flagM != 0)
        {
            clk += 2 + ClkR[(int)m];
            uint src = Oper8(m);
            flagC = acc + src + C1;
            if (flagD != 0) { if ((flagC & 0xf) > 9) flagC += 6; if ((flagC & 0xf0) > 0x90) flagC += 0x60; }
            flagV = (src ^ flagC) & (acc ^ flagC);
            flagN = flagZ = acc = flagC & 0xff;
        }
        else
        {
            clk += 3 + ClkR[(int)m];
            uint src = Oper16(m);
            if (flagD == 0)
            {
                flagC = acc + src + C1;
                flagV = ((src ^ flagC) & (acc ^ flagC)) >> 8;
                flagZ = acc = flagC & 0xffff;
                flagN = acc >> 8;
                flagC >>= 8;
                return;
            }
            flagC = (acc & 0xff) + (src & 0xff) + C1;
            if ((flagC & 0xf) > 9) flagC += 6;
            if ((flagC & 0xf0) > 0x90) flagC += 0x60;
            flagZ = flagC & 0xff;
            flagC = ((acc >> 8) & 0xff) + ((src >> 8) & 0xff) + C1;
            if ((flagC & 0xf) > 9) flagC += 6;
            if ((flagC & 0xf0) > 0x90) flagC += 0x60;
            flagZ |= (flagC & 0xff) << 8;
            flagN = flagZ >> 8;
            flagV = ((src ^ flagC) & (acc ^ flagC)) >> 8;
            acc = flagZ;
        }
    }
    private void ADC(Md m) { Adc(m, false); }
    private void ADCB(Md m) { Adc(m, true); }

    private void Sbc(Md m, bool b)
    {
        ref uint acc = ref Acc(b);
        if (flagM != 0)
        {
            clk += 2 + ClkR[(int)m];
            uint src = Oper8(m);
            flagC = ~flagC;
            if (flagD == 0)
            {
                flagC = acc - src - C1;
                flagV = (src ^ acc) & (flagC ^ acc);
                flagN = flagZ = acc = flagC & 0xff;
                flagC = ~flagC;
                return;
            }
            uint dst = C1;
            flagC = acc - src - dst;
            flagV = (src ^ acc) & (flagC ^ acc);
            if ((flagC & 0xf) > 9) flagC -= 6;
            if ((flagC & 0xf0) > 0x90) flagC -= 0x60;
            flagN = flagZ = acc = flagC & 0xff;
            flagC = ~flagC;
        }
        else
        {
            clk += 3 + ClkR[(int)m];
            uint src = Oper16(m);
            flagC = ~flagC;
            if (flagD == 0)
            {
                flagC = acc - src - C1;
                flagV = ((src ^ acc) & (flagC ^ acc)) >> 8;
                flagZ = acc = flagC & 0xffff;
                flagN = acc >> 8;
                flagC = ~(flagC >> 8);
                return;
            }
            uint dst = C1;
            flagC = (acc & 0xff) - (src & 0xff) - dst;
            if ((flagC & 0xf) > 9) flagC -= 6;
            if ((flagC & 0xf0) > 0x90) flagC -= 0x60;
            flagZ = flagC & 0xff;
            dst = C1;
            flagC = (((b ? A : acc) >> 8) & 0xff) - ((src >> 8) & 0xff) - dst;   // MAME SBCB는 위 바이트를 A에서 읽음
            if ((flagC & 0xf) > 9) flagC -= 6;
            if ((flagC & 0xf0) > 0x90) flagC -= 0x60;
            flagZ |= (flagC & 0xff) << 8;
            flagN = flagZ >> 8;
            flagV = ((src ^ acc) & (flagZ ^ acc)) >> 8;
            acc = flagZ;
            flagC = ~flagC;
        }
    }
    private void SBC(Md m) { Sbc(m, false); }
    private void SBCB(Md m) { Sbc(m, true); }

    private void Logic(Md m, bool b, int kind)
    {
        ref uint acc = ref Acc(b);
        if (flagM != 0)
        {
            clk += 2 + ClkR[(int)m];
            uint v = Oper8(m);
            acc = kind == 0 ? acc & v : kind == 1 ? acc | v : kind == 2 ? acc ^ v : v;
            flagN = flagZ = acc;
        }
        else
        {
            clk += 3 + ClkR[(int)m];
            uint v = Oper16(m);
            acc = kind == 0 ? acc & v : kind == 1 ? acc | v : kind == 2 ? acc ^ v : v;
            flagZ = acc;
            flagN = acc >> 8;
        }
    }
    private void AND(Md m) { Logic(m, false, 0); }
    private void ANDB(Md m) { Logic(m, true, 0); }
    private void ORA(Md m) { Logic(m, false, 1); }
    private void ORB(Md m) { Logic(m, true, 1); }
    private void EOR(Md m) { Logic(m, false, 2); }
    private void EORB(Md m) { Logic(m, true, 2); }
    private void LDA(Md m) { Logic(m, false, 3); }
    private void LDB(Md m) { Logic(m, true, 3); }

    private void Cmp(Md m, uint reg, bool wide)
    {
        if (!wide)
        {
            clk += 2 + ClkR[(int)m];
            flagC = reg - Oper8(m);
            flagN = flagZ = flagC & 0xff;
            flagC ^= 0x100;
        }
        else
        {
            clk += 3 + ClkR[(int)m];
            flagC = reg - Oper16(m);
            flagZ = flagC & 0xffff;
            flagN = flagC >> 8;
            flagC = ~(flagC >> 8);
        }
    }
    private void CMP(Md m) { Cmp(m, A, flagM == 0); }
    private void CMPB(Md m) { Cmp(m, BA, flagM == 0); }
    private void CMPX(Ix r, Md m) { Cmp(m, r == Ix.X ? X : Y, flagX == 0); }

    // 누산기 시프트
    private void ShiftAcc(bool b, int kind)
    {
        ref uint acc = ref Acc(b);
        clk += 2;
        bool m8 = flagM != 0;
        switch (kind)
        {
            case 0: // ASL
                flagC = acc << 1;
                if (m8) flagN = flagZ = acc = flagC & 0xff;
                else { flagZ = acc = flagC & 0xffff; flagN = flagC >> 8; flagC >>= 8; }
                break;
            case 1: // ROL
                flagC = (acc << 1) | C1;
                if (m8) flagN = flagZ = acc = flagC & 0xff;
                else { flagZ = acc = flagC & 0xffff; flagN = flagC >> 8; flagC >>= 8; }
                break;
            case 2: // LSR
                flagN = 0;
                flagC = acc << 8;
                flagZ = acc >>= 1;
                break;
            case 3: // ROR
                if (m8) { acc |= flagC & 0x100; flagC = acc << 8; flagN = flagZ = acc >>= 1; }
                else { acc |= (flagC << 8) & 0x10000; flagC = acc << 8; flagZ = acc >>= 1; flagN = acc >> 8; }
                break;
        }
    }
    private void ASL() { ShiftAcc(false, 0); }
    private void BSL() { ShiftAcc(true, 0); }
    private void ROL() { ShiftAcc(false, 1); }
    private void ROLB() { ShiftAcc(true, 1); }
    private void LSR() { ShiftAcc(false, 2); }
    private void LSRB() { ShiftAcc(true, 2); }
    private void ROR() { ShiftAcc(false, 3); }
    private void RORB() { ShiftAcc(true, 3); }

    // 메모리 읽고 쓰기
    private void Rmw(Md m, int kind)
    {
        bool m8 = flagM != 0;
        clk += (m8 ? 4 : 6) + ClkW[(int)m];
        uint dst = Ea(m);
        if (m8)
        {
            uint v = Read8(dst);
            switch (kind)
            {
                case 0: flagC = v << 1; flagN = flagZ = flagC & 0xff; break;                       // ASL
                case 1: flagC = (v << 1) | C1; flagN = flagZ = flagC & 0xff; break;                // ROL
                case 2: flagN = 0; flagZ = v; flagC = flagZ << 8; flagZ >>= 1; break;               // LSR
                case 3: flagZ = v | (flagC & 0x100); flagC = flagZ << 8; flagN = flagZ >>= 1; break; // ROR
                case 4: flagN = flagZ = (v - 1) & 0xff; break;                                      // DEC
                case 5: flagN = flagZ = (v + 1) & 0xff; break;                                      // INC
            }
            Write8(dst, flagZ);
        }
        else
        {
            uint v = Read16(dst);
            switch (kind)
            {
                case 0: flagC = v << 1; flagZ = flagC & 0xffff; flagN = flagC >> 8; flagC >>= 8; break;
                case 1: flagC = (v << 1) | C1; flagZ = flagC & 0xffff; flagN = flagC >> 8; flagC >>= 8; break;
                case 2: flagN = 0; flagZ = v; flagC = flagZ << 8; flagZ >>= 1; break;
                case 3: flagZ = v | ((flagC << 8) & 0x10000); flagC = flagZ << 8; flagZ >>= 1; flagN = flagZ >> 8; break;
                case 4: flagZ = (v - 1) & 0xffff; flagN = flagZ >> 8; break;
                case 5: flagZ = (v + 1) & 0xffff; flagN = flagZ >> 8; break;
            }
            Write16(dst, flagZ);
        }
    }
    private void ASLM(Md m) { Rmw(m, 0); }
    private void ROLM(Md m) { Rmw(m, 1); }
    private void LSRM(Md m) { Rmw(m, 2); }
    private void RORM(Md m) { Rmw(m, 3); }
    private void DECM(Md m) { Rmw(m, 4); }
    private void INCM(Md m) { Rmw(m, 5); }

    private void ClbSeb(Md m, bool set)
    {
        bool m8 = flagM != 0;
        clk += (m8 ? 4 : 6) + ClkW[(int)m];
        uint dst = Ea(m);
        if (m8) { uint v = Read8(dst); uint mask = Imm8(); Write8(dst, set ? v | mask : v & ~mask); }
        else { uint v = Read16(dst); uint mask = Imm16(); Write16(dst, set ? v | mask : v & ~mask); }
    }
    private void CLB(Md m) { ClbSeb(m, false); }
    private void SEB(Md m) { ClbSeb(m, true); }

    private void LDM(Md m)
    {
        if (flagM != 0) { clk += 2 + ClkR[(int)m]; uint ea = Ea(m); uint v = Imm8(); Write8(ea, v); }
        else { clk += 3 + ClkR[(int)m]; uint ea = Ea(m); uint v = Imm16(); Write16(ea, v); }
    }

    private void Bbx(Md m, bool set)
    {
        uint val, mask;
        if (flagM != 0) { clk += 2 + ClkR[(int)m]; val = Read8(Ea(m)); mask = Imm8(); }
        else { clk += 3 + ClkR[(int)m]; val = Read16(Ea(m)); mask = Imm16(); }
        uint dst = Imm8();
        if (set ? (val & mask) == mask : (val & mask) == 0) { clk += 3; Branch8(dst); }
    }
    private void BBS(Md m) { Bbx(m, true); }
    private void BBC(Md m) { Bbx(m, false); }

    private void BCC(bool cond)
    {
        uint d = Imm8();
        if (cond) { clk += 3; Branch8(d); return; }
        clk += 2;
    }
    private void BRA() { clk += 3; Branch8(Imm8()); }
    private void BRL() { clk += 4; Branch16(Imm16()); }
    private void BRK() { PC = (PC + 1) & 0xffff; clk += 2; InterruptSoftware(0xfffa); }

    private void CLC() { clk += 2; flagC = 0; }
    private void SEC() { clk += 2; flagC = 0x100; }
    private void CLI() { clk += 2; flagI = 0; UpdateIrqs(); }
    private void SEI() { clk += 2; flagI = 4; }
    private void CLV() { clk += 2; flagV = 0; }
    private void NOP() { clk += 2; }

    private void IncDec(bool b, int d)
    {
        ref uint acc = ref Acc(b);
        clk += 2;
        if (flagM != 0) flagN = flagZ = acc = (uint)(acc + d) & 0xff;
        else { flagZ = acc = (uint)(acc + d) & 0xffff; flagN = acc >> 8; }
    }
    private void DEC() { IncDec(false, -1); }
    private void DECB() { IncDec(true, -1); }
    private void INC() { IncDec(false, 1); }
    private void INCB() { IncDec(true, 1); }

    private ref uint IxRef(Ix r) { if (r == Ix.X) return ref X; return ref Y; }

    private void IncDecX(Ix r, int d)
    {
        ref uint reg = ref IxRef(r);
        clk += 2;
        if (flagX != 0) flagN = flagZ = reg = (uint)(reg + d) & 0xff;
        else { flagZ = reg = (uint)(reg + d) & 0xffff; flagN = reg >> 8; }
    }
    private void DECX(Ix r) { IncDecX(r, -1); }
    private void INCX(Ix r) { IncDecX(r, 1); }

    private void LDX(Ix r, Md m)
    {
        ref uint reg = ref IxRef(r);
        if (flagX != 0) { clk += 2 + ClkR[(int)m]; flagN = flagZ = reg = Oper8(m); }
        else { clk += 3 + ClkR[(int)m]; flagZ = reg = Oper16(m); flagN = reg >> 8; }
    }

    private void STA(Md m)
    {
        if (flagM != 0) { clk += 2 + ClkW[(int)m]; Write8(Ea(m), A); }
        else { clk += 3 + ClkW[(int)m]; Write16(Ea(m), A); }
    }
    private void STB(Md m)
    {
        if (flagM != 0) { clk += 2 + ClkW[(int)m]; Write8(Ea(m), BA); }
        else { clk += 3 + ClkW[(int)m]; Write16(Ea(m), BA); }
    }
    private void STX(Ix r, Md m)
    {
        uint reg = r == Ix.X ? X : Y;
        if (flagX != 0) { clk += 2 + ClkW[(int)m]; Write8(Ea(m), reg); }
        else { clk += 3 + ClkW[(int)m]; Write16(Ea(m), reg); }
    }

    private void JMP(Md m) { clk += 1 + ClkR[(int)m]; Jump16(Ea(m)); }
    private void JMPAXI() { clk += 5; Jump16(Read16(PG | ((Imm16() + X) & 0xffff))); }
    private void JMPAL() { clk += 4; Jump24(Imm24()); }
    private void JMLAI() { clk += 6; Jump24(Read24(Imm16())); }
    private void JSL(Md m) { clk += 4 + ClkR[(int)m] + 1; uint d = Ea(m); Push8(PG >> 16); Push16(PC); Jump24(d); }
    private void JSR(Md m) { clk += 3 + ClkR[(int)m]; uint d = Ea(m); Push16(PC); Jump16(d); }
    private void JSRAXI() { clk += 7; uint d = Read16(PG | ((Imm16() + X) & 0xffff)); Push16(PC); Jump16(d); }

    private void RTI() { clk += 8; SetPs(Pull8()); ipl = Pull8() & 7; Jump16(Pull16()); PG = Pull8() << 16; UpdateIrqs(); }
    private void RTL() { clk += 6; Jump24(Pull24()); }
    private void RTS() { clk += 6; Jump16(Pull16()); }

    private void PEA() { clk += 5; Push16(Imm16()); }
    private void PEI() { clk += 6; Push16(DT | Read16(EaD())); }
    private void PER() { clk += 6; uint s = Imm16(); Push16(PC + s); }
    private void PHA() { if (flagM != 0) { clk += 3; Push8(A); } else { clk += 4; Push16(A); } }
    private void PHAB() { if (flagM != 0) { clk += 3; Push8(BA); } else { clk += 4; Push16(BA); } }
    private void PHX(Ix r) { uint v = r == Ix.X ? X : Y; if (flagX != 0) { clk += 3; Push8(v); } else { clk += 4; Push16(v); } }
    private void PHT() { clk += 3; Push8(DT >> 16); }
    private void PHD() { clk += 4; Push16(DPR); }
    private void PHK() { clk += 3; Push8(PG >> 16); }
    private void PHP() { clk += 3; Push8(ipl); Push8(GetPs()); }
    private void PLA() { if (flagM != 0) { clk += 4; flagN = flagZ = A = Pull8(); } else { clk += 5; flagZ = A = Pull16(); flagN = flagZ >> 8; } }
    private void PLAB() { if (flagM != 0) { clk += 4; flagN = flagZ = BA = Pull8(); } else { clk += 5; flagZ = BA = Pull16(); flagN = flagZ >> 8; } }
    private void PLX(Ix r)
    {
        ref uint reg = ref IxRef(r);
        if (flagX != 0) { clk += 4; flagN = flagZ = reg = Pull8(); } else { clk += 5; flagZ = reg = Pull16(); flagN = flagZ >> 8; }
    }
    private void PLT() { clk += 4; flagN = flagZ = Pull8(); DT = flagZ << 16; }
    private void PLD() { clk += 5; DPR = Pull16(); }
    private void PLP() { clk += 4; SetPs(Pull8()); ipl = Pull8() & 7; UpdateIrqs(); }

    private void PSH(Md m)
    {
        uint src = Oper8(m);
        clk += 12;
        bool m8 = flagM != 0, x8 = flagX != 0;
        if ((src & 0x01) != 0) { if (m8) Push8(A); else Push16(A); clk += 2; }
        if ((src & 0x02) != 0) { if (m8) Push8(BA); else Push16(BA); clk += 2; }
        if ((src & 0x04) != 0) { if (x8) Push8(X); else Push16(X); clk += 2; }
        if ((src & 0x08) != 0) { if (x8) Push8(Y); else Push16(Y); clk += 2; }
        if ((src & 0x10) != 0) { Push16(DPR); clk += 2; }
        if ((src & 0x20) != 0) { Push8(DT >> 16); clk += 1; }
        if ((src & 0x40) != 0) { Push8(PG >> 16); clk += 1; }
        if ((src & 0x80) != 0) { Push8(ipl); Push8(GetPs()); clk += 2; }
    }

    private void PUL(Md m)
    {
        uint src = Oper8(m);
        clk += 14;
        if ((src & 0x80) != 0) { SetPs(Pull8()); ipl = Pull8() & 7; clk += 3; }
        if ((src & 0x20) != 0) { DT = Pull8() << 16; clk += 3; }
        if ((src & 0x10) != 0) { DPR = Pull16(); clk += 4; }
        if ((GetPs() & 0x10) != 0)
        {
            if ((src & 0x08) != 0) { Y = Pull8(); clk += 3; }
            if ((src & 0x04) != 0) { X = Pull8(); clk += 3; }
        }
        else
        {
            if ((src & 0x08) != 0) { Y = Pull16(); clk += 3; }
            if ((src & 0x04) != 0) { X = Pull16(); clk += 3; }
        }
        if ((GetPs() & 0x20) != 0)
        {
            if ((src & 0x02) != 0) { BA = Pull8(); clk += 3; }
            if ((src & 0x01) != 0) { A = Pull8(); clk += 3; }
        }
        else
        {
            if ((src & 0x02) != 0) { BA = Pull16(); clk += 3; }
            if ((src & 0x01) != 0) { A = Pull16(); clk += 3; }
        }
        UpdateIrqs();
    }

    private void REP() { clk += 3; SetPs(GetPs() & ~Imm8()); UpdateIrqs(); }
    private void SEP() { clk += 3; SetPs(GetPs() | Imm8()); }
    private void CLM() { clk += 3; SetPs(GetPs() & ~0x20u); }
    private void SEM() { clk += 3; SetPs(GetPs() | 0x20u); }

    private void STP() { Stopped |= 2; clk += 2; }
    private void WAI() { Stopped |= 1; clk += 2; }

    private void LDT(Md m) { clk += 2 + ClkR[(int)m]; DT = Oper8(m) << 16; }

    private void TAX(Ix r)
    {
        ref uint reg = ref IxRef(r);
        clk += 2;
        if (flagM != 0)
        {
            if (flagX != 0) { flagZ = reg = A; flagN = flagZ; }
            else { flagZ = reg = B | A; flagN = flagZ >> 8; }
        }
        else
        {
            if (flagX != 0) { flagZ = reg = A & 0xff; flagN = flagZ; }
            else { flagZ = reg = A; flagN = flagZ >> 8; }
        }
    }

    private void TBX(Ix r)
    {
        ref uint reg = ref IxRef(r);
        clk += 2;
        if (flagM != 0)
        {
            if (flagX != 0) { flagZ = reg = BA; flagN = flagZ; }
            else { flagZ = reg = BB | BA; flagN = flagZ >> 8; }
        }
        else
        {
            if (flagX != 0) { flagZ = reg = BA & 0xff; flagN = flagZ; }
            else { flagZ = reg = BA; flagN = flagZ >> 8; }
        }
    }

    private void TXA(Ix r)
    {
        uint v = r == Ix.X ? X : Y;
        clk += 2;
        if (flagM != 0) { flagZ = A = v & 0xff; flagN = flagZ; }
        else { flagZ = A = v; flagN = flagZ >> 8; }
    }

    private void TXB(Ix r)
    {
        uint v = r == Ix.X ? X : Y;
        clk += 2;
        if (flagM != 0) { flagZ = BA = v & 0xff; flagN = flagZ; }
        else { flagZ = BA = v; flagN = flagZ >> 8; }
    }

    private void TAD() { clk += 2; DPR = flagM != 0 ? A | B : A; }
    private void TBD() { clk += 2; DPR = flagM != 0 ? BA | BB : BA; }
    private void TDA() { clk += 2; if (flagM != 0) { flagZ = DPR; flagN = flagZ >> 8; A = DPR & 0xff; B = DPR & 0xff00; } else { flagZ = A = DPR; flagN = flagZ >> 8; } }
    private void TDB() { clk += 2; if (flagM != 0) { flagZ = DPR; flagN = flagZ >> 8; BA = DPR & 0xff; BB = DPR & 0xff00; } else { flagZ = BA = DPR; flagN = flagZ >> 8; } }
    private void TAS() { clk += 2; S = flagM != 0 ? A | B : A; }
    private void TBS() { clk += 2; S = flagM != 0 ? BA | BB : BA; }
    private void TSA() { clk += 2; if (flagM != 0) { flagZ = S; flagN = flagZ >> 8; A = S & 0xff; B = S & 0xff00; } else { flagZ = A = S; flagN = flagZ >> 8; } }
    private void TSB() { clk += 2; if (flagM != 0) { flagZ = S; flagN = flagZ >> 8; BA = S & 0xff; BB = S & 0xff00; } else { flagZ = BA = S; flagN = flagZ >> 8; } }
    private void TSX() { clk += 2; if (flagX != 0) { flagZ = X = S & 0xff; flagN = flagZ; } else { flagZ = X = S; flagN = flagZ >> 8; } }
    private void TXS() { clk += 2; S = flagX != 0 ? X & 0xff : X; }
    private void TXY() { clk += 2; flagZ = Y = X; flagN = flagX != 0 ? flagZ : flagZ >> 8; }
    private void TYX() { clk += 2; flagZ = X = Y; flagN = flagX != 0 ? flagZ : flagZ >> 8; }

    private void XAB()
    {
        clk += 6;
        uint d = A;
        if (flagM != 0) { flagN = flagZ = A = BA; BA = d; }
        else { flagZ = A = BA; flagN = A >> 8; BA = d; }
    }

    private void MPY(Md m)
    {
        if (flagM != 0)
        {
            clk += 2 + ClkR[(int)m] + 14;
            uint src = Oper8(m);
            uint t = (src * (A & 0xff)) & 0xffff;
            A = t & 0xff; BA = (t >> 8) & 0xff; flagZ = t; flagN = (t & 0x8000) != 0 ? 1u : 0u; flagC = 0;
        }
        else
        {
            clk += 3 + ClkR[(int)m] + 22;
            uint src = Oper16(m);
            uint t = src * A;
            A = t & 0xffff; BA = (t >> 16) & 0xffff; flagZ = t; flagN = (t & 0x80000000) != 0 ? 1u : 0u; flagC = 0;
        }
    }

    private void DIV(Md m)
    {
        if (flagM != 0)
        {
            clk += 2 + ClkR[(int)m] + 17;
            uint src = (BA & 0xff) << 8 | (A & 0xff);
            uint dst = Oper8(m);
            if (dst != 0)
            {
                uint ta = (src / dst) & 0xffff, tb = (src % dst) & 0xffff;
                flagV = ((ta | tb) & 0xff00) != 0 ? 0x80u : 0;
                flagC = flagV != 0 ? 0x100u : 0;
                if (flagV == 0) flagN = (ta & 0x80) != 0 ? 1u : 0u;
                flagZ = A = ta & 0xff; BA = tb & 0xff;
                clk += 8;
            }
            else InterruptSoftware(0xfffc);
        }
        else
        {
            clk += 3 + ClkR[(int)m] + 17;
            uint src = (BA << 16) | A;
            uint dst = Oper16(m);
            if (dst != 0)
            {
                uint ta = src / dst, tb = src % dst;
                flagV = ((ta | tb) & 0xffff0000) != 0 ? 0x80u : 0;
                flagC = flagV != 0 ? 0x100u : 0;
                if (flagV == 0) flagN = (ta & 0x8000) != 0 ? 1u : 0u;
                flagZ = A = ta & 0xffff; BA = tb & 0xffff;
                clk += 23;
            }
            else InterruptSoftware(0xfffc);
        }
    }

    private void RLA(Md m)
    {
        if (flagM != 0) { int cnt = (int)Oper8(m); while (cnt > 0) { clk += 6; A = ((A << 1) | (A >> 7 & 1)) & 0xff; cnt--; } }
        else { int cnt = (int)Oper16(m); while (cnt > 0) { clk += 6; A = ((A << 1) | (A >> 15 & 1)) & 0xffff; cnt--; } }
    }

    private void Mv(bool neg)
    {
        uint dst = Imm8() << 16, src = Imm8() << 16;
        DT = dst;
        A |= B;
        clk += 7;
        if (A > 0)
        {
            Write8(dst | Y, Read8(src | X));
            uint mask = flagX != 0 ? 0xffu : 0xffffu;
            X = (uint)(X + (neg ? 1 : -1)) & mask;
            Y = (uint)(Y + (neg ? 1 : -1)) & mask;
            A--;
            if ((A & 0xffff) != 0) PC = (PC - 3) & 0xffff;
            else if (flagM != 0) { A = 0xff; B = 0xff00; }
            else A = 0xffff;
        }
    }
    private void MVN() { Mv(true); }
    private void MVP() { Mv(false); }

    private void PrefixB() { clk += 2; int op = (int)Read8(PG | PC); PC = (PC + 1) & 0xffff; ExecB(op); }
    private void Prefix89() { int op = (int)Read8(PG | PC); PC = (PC + 1) & 0xffff; Exec89(op); }

    // ===================== 분기표 (MAME m37710op.h OP 표에서 만듦) =====================

    private void Exec(int op)
    {
        switch (op)
        {
            case 0x00: BRK(); break;
            case 0x01: ORA(Md.DXI); break;
            case 0x02: NOP(); break;
            case 0x03: ORA(Md.S); break;
            case 0x04: SEB(Md.D); break;
            case 0x05: ORA(Md.D); break;
            case 0x06: ASLM(Md.D); break;
            case 0x07: ORA(Md.DLI); break;
            case 0x08: PHP(); break;
            case 0x09: ORA(Md.IMM); break;
            case 0x0A: ASL(); break;
            case 0x0B: PHD(); break;
            case 0x0C: SEB(Md.A); break;
            case 0x0D: ORA(Md.A); break;
            case 0x0E: ASLM(Md.A); break;
            case 0x0F: ORA(Md.AL); break;
            case 0x10: BCC(CondPL()); break;
            case 0x11: ORA(Md.DIY); break;
            case 0x12: ORA(Md.DI); break;
            case 0x13: ORA(Md.SIY); break;
            case 0x14: CLB(Md.D); break;
            case 0x15: ORA(Md.DX); break;
            case 0x16: ASLM(Md.DX); break;
            case 0x17: ORA(Md.DLIY); break;
            case 0x18: CLC(); break;
            case 0x19: ORA(Md.AY); break;
            case 0x1A: DEC(); break;
            case 0x1B: TAS(); break;
            case 0x1C: CLB(Md.A); break;
            case 0x1D: ORA(Md.AX); break;
            case 0x1E: ASLM(Md.AX); break;
            case 0x1F: ORA(Md.ALX); break;
            case 0x20: JSR(Md.A); break;
            case 0x21: AND(Md.DXI); break;
            case 0x22: JSL(Md.AL); break;
            case 0x23: AND(Md.S); break;
            case 0x24: BBS(Md.D); break;
            case 0x25: AND(Md.D); break;
            case 0x26: ROLM(Md.D); break;
            case 0x27: AND(Md.DLI); break;
            case 0x28: PLP(); break;
            case 0x29: AND(Md.IMM); break;
            case 0x2A: ROL(); break;
            case 0x2B: PLD(); break;
            case 0x2C: BBS(Md.A); break;
            case 0x2D: AND(Md.A); break;
            case 0x2E: ROLM(Md.A); break;
            case 0x2F: AND(Md.AL); break;
            case 0x30: BCC(CondMI()); break;
            case 0x31: AND(Md.DIY); break;
            case 0x32: AND(Md.DI); break;
            case 0x33: AND(Md.SIY); break;
            case 0x34: BBC(Md.D); break;
            case 0x35: AND(Md.DX); break;
            case 0x36: ROLM(Md.DX); break;
            case 0x37: AND(Md.DLIY); break;
            case 0x38: SEC(); break;
            case 0x39: AND(Md.AY); break;
            case 0x3A: INC(); break;
            case 0x3B: TSA(); break;
            case 0x3C: BBC(Md.A); break;
            case 0x3D: AND(Md.AX); break;
            case 0x3E: ROLM(Md.AX); break;
            case 0x3F: AND(Md.ALX); break;
            case 0x40: RTI(); break;
            case 0x41: EOR(Md.DXI); break;
            case 0x42: PrefixB(); break;
            case 0x43: EOR(Md.S); break;
            case 0x44: MVP(); break;
            case 0x45: EOR(Md.D); break;
            case 0x46: LSRM(Md.D); break;
            case 0x47: EOR(Md.DLI); break;
            case 0x48: PHA(); break;
            case 0x49: EOR(Md.IMM); break;
            case 0x4A: LSR(); break;
            case 0x4B: PHK(); break;
            case 0x4C: JMP(Md.A); break;
            case 0x4D: EOR(Md.A); break;
            case 0x4E: LSRM(Md.A); break;
            case 0x4F: EOR(Md.AL); break;
            case 0x50: BCC(CondVC()); break;
            case 0x51: EOR(Md.DIY); break;
            case 0x52: EOR(Md.DI); break;
            case 0x53: EOR(Md.SIY); break;
            case 0x54: MVN(); break;
            case 0x55: EOR(Md.DX); break;
            case 0x56: LSRM(Md.DX); break;
            case 0x57: EOR(Md.DLIY); break;
            case 0x58: CLI(); break;
            case 0x59: EOR(Md.AY); break;
            case 0x5A: PHX(Ix.Y); break;
            case 0x5B: TAD(); break;
            case 0x5C: JMPAL(); break;
            case 0x5D: EOR(Md.AX); break;
            case 0x5E: LSRM(Md.AX); break;
            case 0x5F: EOR(Md.ALX); break;
            case 0x60: RTS(); break;
            case 0x61: ADC(Md.DXI); break;
            case 0x62: PER(); break;
            case 0x63: ADC(Md.S); break;
            case 0x64: LDM(Md.D); break;
            case 0x65: ADC(Md.D); break;
            case 0x66: RORM(Md.D); break;
            case 0x67: ADC(Md.DLI); break;
            case 0x68: PLA(); break;
            case 0x69: ADC(Md.IMM); break;
            case 0x6A: ROR(); break;
            case 0x6B: RTL(); break;
            case 0x6C: JMP(Md.AI); break;
            case 0x6D: ADC(Md.A); break;
            case 0x6E: RORM(Md.A); break;
            case 0x6F: ADC(Md.AL); break;
            case 0x70: BCC(CondVS()); break;
            case 0x71: ADC(Md.DIY); break;
            case 0x72: ADC(Md.DI); break;
            case 0x73: ADC(Md.SIY); break;
            case 0x74: LDM(Md.DX); break;
            case 0x75: ADC(Md.DX); break;
            case 0x76: RORM(Md.DX); break;
            case 0x77: ADC(Md.DLIY); break;
            case 0x78: SEI(); break;
            case 0x79: ADC(Md.AY); break;
            case 0x7A: PLX(Ix.Y); break;
            case 0x7B: TDA(); break;
            case 0x7C: JMPAXI(); break;
            case 0x7D: ADC(Md.AX); break;
            case 0x7E: RORM(Md.AX); break;
            case 0x7F: ADC(Md.ALX); break;
            case 0x80: BRA(); break;
            case 0x81: STA(Md.DXI); break;
            case 0x82: BRL(); break;
            case 0x83: STA(Md.S); break;
            case 0x84: STX(Ix.Y, Md.D); break;
            case 0x85: STA(Md.D); break;
            case 0x86: STX(Ix.X, Md.D); break;
            case 0x87: STA(Md.DLI); break;
            case 0x88: DECX(Ix.Y); break;
            case 0x89: Prefix89(); break;
            case 0x8A: TXA(Ix.X); break;
            case 0x8B: PHT(); break;
            case 0x8C: STX(Ix.Y, Md.A); break;
            case 0x8D: STA(Md.A); break;
            case 0x8E: STX(Ix.X, Md.A); break;
            case 0x8F: STA(Md.AL); break;
            case 0x90: BCC(CondCC()); break;
            case 0x91: STA(Md.DIY); break;
            case 0x92: STA(Md.DI); break;
            case 0x93: STA(Md.SIY); break;
            case 0x94: STX(Ix.Y, Md.DX); break;
            case 0x95: STA(Md.DX); break;
            case 0x96: STX(Ix.X, Md.DY); break;
            case 0x97: STA(Md.DLIY); break;
            case 0x98: TXA(Ix.Y); break;
            case 0x99: STA(Md.AY); break;
            case 0x9A: TXS(); break;
            case 0x9B: TXY(); break;
            case 0x9C: LDM(Md.A); break;
            case 0x9D: STA(Md.AX); break;
            case 0x9E: LDM(Md.AX); break;
            case 0x9F: STA(Md.ALX); break;
            case 0xA0: LDX(Ix.Y, Md.IMM); break;
            case 0xA1: LDA(Md.DXI); break;
            case 0xA2: LDX(Ix.X, Md.IMM); break;
            case 0xA3: LDA(Md.S); break;
            case 0xA4: LDX(Ix.Y, Md.D); break;
            case 0xA5: LDA(Md.D); break;
            case 0xA6: LDX(Ix.X, Md.D); break;
            case 0xA7: LDA(Md.DLI); break;
            case 0xA8: TAX(Ix.Y); break;
            case 0xA9: LDA(Md.IMM); break;
            case 0xAA: TAX(Ix.X); break;
            case 0xAB: PLT(); break;
            case 0xAC: LDX(Ix.Y, Md.A); break;
            case 0xAD: LDA(Md.A); break;
            case 0xAE: LDX(Ix.X, Md.A); break;
            case 0xAF: LDA(Md.AL); break;
            case 0xB0: BCC(CondCS()); break;
            case 0xB1: LDA(Md.DIY); break;
            case 0xB2: LDA(Md.DI); break;
            case 0xB3: LDA(Md.SIY); break;
            case 0xB4: LDX(Ix.Y, Md.DX); break;
            case 0xB5: LDA(Md.DX); break;
            case 0xB6: LDX(Ix.X, Md.DY); break;
            case 0xB7: LDA(Md.DLIY); break;
            case 0xB8: CLV(); break;
            case 0xB9: LDA(Md.AY); break;
            case 0xBA: TSX(); break;
            case 0xBB: TYX(); break;
            case 0xBC: LDX(Ix.Y, Md.AX); break;
            case 0xBD: LDA(Md.AX); break;
            case 0xBE: LDX(Ix.X, Md.AY); break;
            case 0xBF: LDA(Md.ALX); break;
            case 0xC0: CMPX(Ix.Y, Md.IMM); break;
            case 0xC1: CMP(Md.DXI); break;
            case 0xC2: REP(); break;
            case 0xC3: CMP(Md.S); break;
            case 0xC4: CMPX(Ix.Y, Md.D); break;
            case 0xC5: CMP(Md.D); break;
            case 0xC6: DECM(Md.D); break;
            case 0xC7: CMP(Md.DLI); break;
            case 0xC8: INCX(Ix.Y); break;
            case 0xC9: CMP(Md.IMM); break;
            case 0xCA: DECX(Ix.X); break;
            case 0xCB: WAI(); break;
            case 0xCC: CMPX(Ix.Y, Md.A); break;
            case 0xCD: CMP(Md.A); break;
            case 0xCE: DECM(Md.A); break;
            case 0xCF: CMP(Md.AL); break;
            case 0xD0: BCC(CondNE()); break;
            case 0xD1: CMP(Md.DIY); break;
            case 0xD2: CMP(Md.DI); break;
            case 0xD3: CMP(Md.SIY); break;
            case 0xD4: PEI(); break;
            case 0xD5: CMP(Md.DX); break;
            case 0xD6: DECM(Md.DX); break;
            case 0xD7: CMP(Md.DLIY); break;
            case 0xD8: CLM(); break;
            case 0xD9: CMP(Md.AY); break;
            case 0xDA: PHX(Ix.X); break;
            case 0xDB: STP(); break;
            case 0xDC: JMLAI(); break;
            case 0xDD: CMP(Md.AX); break;
            case 0xDE: DECM(Md.AX); break;
            case 0xDF: CMP(Md.ALX); break;
            case 0xE0: CMPX(Ix.X, Md.IMM); break;
            case 0xE1: SBC(Md.DXI); break;
            case 0xE2: SEP(); break;
            case 0xE3: SBC(Md.S); break;
            case 0xE4: CMPX(Ix.X, Md.D); break;
            case 0xE5: SBC(Md.D); break;
            case 0xE6: INCM(Md.D); break;
            case 0xE7: SBC(Md.DLI); break;
            case 0xE8: INCX(Ix.X); break;
            case 0xE9: SBC(Md.IMM); break;
            case 0xEA: NOP(); break;
            case 0xEB: PSH(Md.IMM); break;
            case 0xEC: CMPX(Ix.X, Md.A); break;
            case 0xED: SBC(Md.A); break;
            case 0xEE: INCM(Md.A); break;
            case 0xEF: SBC(Md.AL); break;
            case 0xF0: BCC(CondEQ()); break;
            case 0xF1: SBC(Md.DIY); break;
            case 0xF2: SBC(Md.DI); break;
            case 0xF3: SBC(Md.SIY); break;
            case 0xF4: PEA(); break;
            case 0xF5: SBC(Md.DX); break;
            case 0xF6: INCM(Md.DX); break;
            case 0xF7: SBC(Md.DLIY); break;
            case 0xF8: SEM(); break;
            case 0xF9: SBC(Md.AY); break;
            case 0xFA: PLX(Ix.X); break;
            case 0xFB: PUL(Md.IMM); break;
            case 0xFC: JSRAXI(); break;
            case 0xFD: SBC(Md.AX); break;
            case 0xFE: INCM(Md.AX); break;
            case 0xFF: SBC(Md.ALX); break;
            default: Unimplemented++; break;
        }
    }

    private void ExecB(int op)
    {
        switch (op)
        {
            case 0x01: ORB(Md.DXI); break;
            case 0x03: ORB(Md.S); break;
            case 0x05: ORB(Md.D); break;
            case 0x07: ORB(Md.DLI); break;
            case 0x09: ORB(Md.IMM); break;
            case 0x0A: BSL(); break;
            case 0x0D: ORB(Md.A); break;
            case 0x0F: ORB(Md.AL); break;
            case 0x11: ORB(Md.DIY); break;
            case 0x12: ORB(Md.DI); break;
            case 0x13: ORB(Md.SIY); break;
            case 0x15: ORB(Md.DX); break;
            case 0x17: ORB(Md.DLIY); break;
            case 0x19: ORB(Md.AY); break;
            case 0x1A: DECB(); break;
            case 0x1B: TBS(); break;
            case 0x1D: ORB(Md.AX); break;
            case 0x1F: ORB(Md.ALX); break;
            case 0x21: ANDB(Md.DXI); break;
            case 0x23: ANDB(Md.S); break;
            case 0x25: ANDB(Md.D); break;
            case 0x27: ANDB(Md.DLI); break;
            case 0x29: ANDB(Md.IMM); break;
            case 0x2A: ROLB(); break;
            case 0x2D: ANDB(Md.A); break;
            case 0x2F: ANDB(Md.AL); break;
            case 0x31: ANDB(Md.DIY); break;
            case 0x32: ANDB(Md.DI); break;
            case 0x33: ANDB(Md.SIY); break;
            case 0x35: ANDB(Md.DX); break;
            case 0x37: ANDB(Md.DLIY); break;
            case 0x39: ANDB(Md.AY); break;
            case 0x3A: INCB(); break;
            case 0x3B: TSB(); break;
            case 0x3D: ANDB(Md.AX); break;
            case 0x3F: ANDB(Md.ALX); break;
            case 0x41: EORB(Md.DXI); break;
            case 0x43: EORB(Md.S); break;
            case 0x45: EORB(Md.D); break;
            case 0x47: EORB(Md.DLI); break;
            case 0x48: PHAB(); break;
            case 0x49: EORB(Md.IMM); break;
            case 0x4A: LSRB(); break;
            case 0x4D: EORB(Md.A); break;
            case 0x4F: EORB(Md.AL); break;
            case 0x51: EORB(Md.DIY); break;
            case 0x52: EORB(Md.DI); break;
            case 0x53: EORB(Md.SIY); break;
            case 0x55: EORB(Md.DX); break;
            case 0x57: EORB(Md.DLIY); break;
            case 0x59: EORB(Md.AY); break;
            case 0x5B: TBD(); break;
            case 0x5D: EORB(Md.AX); break;
            case 0x5F: EORB(Md.ALX); break;
            case 0x61: ADCB(Md.DXI); break;
            case 0x63: ADCB(Md.S); break;
            case 0x65: ADCB(Md.D); break;
            case 0x67: ADCB(Md.DLI); break;
            case 0x68: PLAB(); break;
            case 0x69: ADCB(Md.IMM); break;
            case 0x6A: RORB(); break;
            case 0x6D: ADCB(Md.A); break;
            case 0x6F: ADCB(Md.AL); break;
            case 0x71: ADCB(Md.DIY); break;
            case 0x72: ADCB(Md.DI); break;
            case 0x73: ADCB(Md.SIY); break;
            case 0x75: ADCB(Md.DX); break;
            case 0x77: ADCB(Md.DLIY); break;
            case 0x79: ADCB(Md.AY); break;
            case 0x7B: TDB(); break;
            case 0x7D: ADCB(Md.AX); break;
            case 0x7F: ADCB(Md.ALX); break;
            case 0x81: STB(Md.DXI); break;
            case 0x83: STB(Md.S); break;
            case 0x85: STB(Md.D); break;
            case 0x87: STB(Md.DLI); break;
            case 0x8A: TXB(Ix.X); break;
            case 0x8D: STB(Md.A); break;
            case 0x8F: STB(Md.AL); break;
            case 0x91: STB(Md.DIY); break;
            case 0x92: STB(Md.DI); break;
            case 0x93: STB(Md.SIY); break;
            case 0x95: STB(Md.DX); break;
            case 0x97: STB(Md.DLIY); break;
            case 0x98: TXB(Ix.Y); break;
            case 0x99: STB(Md.AY); break;
            case 0x9D: STB(Md.AX); break;
            case 0x9F: STB(Md.ALX); break;
            case 0xA1: LDB(Md.DXI); break;
            case 0xA3: LDB(Md.S); break;
            case 0xA5: LDB(Md.D); break;
            case 0xA7: LDB(Md.DLI); break;
            case 0xA8: TBX(Ix.Y); break;
            case 0xA9: LDB(Md.IMM); break;
            case 0xAA: TBX(Ix.X); break;
            case 0xAD: LDB(Md.A); break;
            case 0xAF: LDB(Md.AL); break;
            case 0xB1: LDB(Md.DIY); break;
            case 0xB2: LDB(Md.DI); break;
            case 0xB3: LDB(Md.SIY); break;
            case 0xB5: LDB(Md.DX); break;
            case 0xB7: LDB(Md.DLIY); break;
            case 0xB9: LDB(Md.AY); break;
            case 0xBD: LDB(Md.AX); break;
            case 0xBF: LDB(Md.ALX); break;
            case 0xC1: CMPB(Md.DXI); break;
            case 0xC3: CMPB(Md.S); break;
            case 0xC5: CMPB(Md.D); break;
            case 0xC7: CMPB(Md.DLI); break;
            case 0xC9: CMPB(Md.IMM); break;
            case 0xCD: CMPB(Md.A); break;
            case 0xCF: CMPB(Md.AL); break;
            case 0xD1: CMPB(Md.DIY); break;
            case 0xD2: CMPB(Md.DI); break;
            case 0xD3: CMPB(Md.SIY); break;
            case 0xD5: CMPB(Md.DX); break;
            case 0xD7: CMPB(Md.DLIY); break;
            case 0xD9: CMPB(Md.AY); break;
            case 0xDD: CMPB(Md.AX); break;
            case 0xDF: CMPB(Md.ALX); break;
            case 0xE1: SBCB(Md.DXI); break;
            case 0xE3: SBCB(Md.S); break;
            case 0xE5: SBCB(Md.D); break;
            case 0xE7: SBCB(Md.DLI); break;
            case 0xE9: SBCB(Md.IMM); break;
            case 0xED: SBCB(Md.A); break;
            case 0xEF: SBCB(Md.AL); break;
            case 0xF1: SBCB(Md.DIY); break;
            case 0xF2: SBCB(Md.DI); break;
            case 0xF3: SBCB(Md.SIY); break;
            case 0xF5: SBCB(Md.DX); break;
            case 0xF7: SBCB(Md.DLIY); break;
            case 0xF9: SBCB(Md.AY); break;
            case 0xFD: SBCB(Md.AX); break;
            case 0xFF: SBCB(Md.ALX); break;
            default: Unimplemented++; break;
        }
    }

    private void Exec89(int op)
    {
        switch (op)
        {
            case 0x01: MPY(Md.DXI); break;
            case 0x03: MPY(Md.S); break;
            case 0x05: MPY(Md.D); break;
            case 0x07: MPY(Md.DLI); break;
            case 0x09: MPY(Md.IMM); break;
            case 0x0D: MPY(Md.A); break;
            case 0x0F: MPY(Md.AL); break;
            case 0x11: MPY(Md.DIY); break;
            case 0x12: MPY(Md.DI); break;
            case 0x13: MPY(Md.SIY); break;
            case 0x15: MPY(Md.DX); break;
            case 0x17: MPY(Md.DLIY); break;
            case 0x19: MPY(Md.AY); break;
            case 0x1D: MPY(Md.AX); break;
            case 0x1F: MPY(Md.ALX); break;
            case 0x21: DIV(Md.DXI); break;
            case 0x23: DIV(Md.S); break;
            case 0x25: DIV(Md.D); break;
            case 0x27: DIV(Md.DLI); break;
            case 0x28: XAB(); break;
            case 0x29: DIV(Md.IMM); break;
            case 0x2D: DIV(Md.A); break;
            case 0x2F: DIV(Md.AL); break;
            case 0x31: DIV(Md.DIY); break;
            case 0x32: DIV(Md.DI); break;
            case 0x33: DIV(Md.SIY); break;
            case 0x35: DIV(Md.DX); break;
            case 0x37: DIV(Md.DLIY); break;
            case 0x39: DIV(Md.AY); break;
            case 0x3D: DIV(Md.AX); break;
            case 0x3F: DIV(Md.ALX); break;
            case 0x49: RLA(Md.IMM); break;
            case 0xC2: LDT(Md.IMM); break;
            default: Unimplemented++; break;
        }
    }
}
