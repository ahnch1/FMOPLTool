// Hitachi H8/300H (H8/3002) — MAME src/devices/cpu/h8 (h8.cpp · h8h.cpp · h83002.cpp · h8_intc.cpp · h8_timer16.cpp)을 C#으로 옮김.
// license:BSD-3-Clause, copyright-holders:Olivier Galibert
// 명령 몸통은 H8300H.Ops.cs (h8.lst에서 만든 것).
using System;
using System.Collections.Generic;

namespace AdlibComposer.Audio.Cpu;

/// <summary>H8/300H가 보는 바깥 버스 (24비트 주소, 빅 엔디언). 16비트 접근은 짝수 주소로만 온다.
/// 내부 RAM (FFFD10h~FFFF0Fh) · 내부 레지스터 (FFFF10h~)는 CPU가 다룬다.</summary>
public interface IH8Bus
{
    byte Read8(int addr);
    void Write8(int addr, byte value);
    ushort Read16(int addr);
    void Write16(int addr, ushort value);
    /// <summary>포트 입력 (4 · 6 · 7 · 8 · 9 · A · B = 4, 6, 7, 8, 9, 10, 11).</summary>
    byte PortIn(int port);
    void PortOut(int port, byte value);
}

/// <summary>
/// H8/3002 (H8/300H 고급 모드, 24비트 주소): MAME 명령 목록을 그대로 옮긴 명령 + 인터럽트 제어기 (IRQ0~5 · 우선도 IPRA/IPRB · ISCR · IER · ISR) + 16비트 타이머 (ITU) 5채널 + 내부 RAM.
/// 사이클 = 입력 클럭 (MAME와 같이 버스 접근 2 · 내부 동작 n+1). 남코 System 12 · ND-1 사운드 / 입출력 MCU.
/// </summary>
public sealed partial class H8300H
{
    private const uint F_I = 0x80, F_UI = 0x40, F_H = 0x20, F_U = 0x10, F_N = 0x08, F_Z = 0x04, F_V = 0x02, F_C = 0x01;
    private const uint EXR_I = 0x07, EXR_NC = 0x78;
    private const int STATE_RESET = 0x10000, STATE_IRQ = 0x10001;

    private readonly IH8Bus bus;

    // MAME와 같은 이름 (m_)
    private uint m_PPC, m_NPC, m_PC, m_TMP1, m_TMP2;
    private ushort pir;
    private uint m_PIR { get => pir; set => pir = (ushort)value; }
    private readonly uint[] m_IR = new uint[5];
    private readonly ushort[] m_R = new ushort[16];
    private byte ccr, exr;
    private uint m_CCR { get => ccr; set => ccr = (byte)value; }
    private uint m_EXR { get => exr; set => exr = (byte)value; }
    private const bool m_mode_advanced = true, m_has_hc = true, m_standby_pending = false, m_has_mac = false;
    private int m_inst_state, m_requested_state = -1;
    private int m_irq_vector, m_taken_irq_vector, m_irq_level, m_taken_irq_level;
    private bool m_sleeping;

    public long Cycles;
    public long Illegal;
    /// <summary>받은 인터럽트 수 (벡터마다, 진단).</summary>
    public readonly long[] Taken = new long[64];

    public uint PC => m_NPC;
    public uint Er(int r) { return r32_r(r); }
    public bool Sleeping => m_sleeping;

    public H8300H(IH8Bus bus)
    {
        this.bus = bus;
        for (int i = 0; i < 5; i++) Timer[i] = new Timer16(this, i);
        Reset();
    }

    public void Reset()
    {
        Array.Clear(InternalRam, 0, InternalRam.Length);
        syscr = 0x09;
        iscr = ier = isr = 0; icr = 0; irqInput = 0; Array.Clear(pending, 0, pending.Length);
        tstr = 0;
        foreach (var t in Timer) t.Reset();
        m_CCR = 0; m_EXR = 0;
        m_requested_state = -1; m_irq_vector = 0; m_sleeping = false;
        m_inst_state = STATE_RESET;
        UpdateIrqState();
    }

    // ===================== 형 변환 · 조건 (C 의미) =====================

    private static bool T(bool b) => b;
    private static bool T(int v) => v != 0;
    private static bool T(uint v) => v != 0;
    private static bool T(long v) => v != 0;
    private static bool T(ulong v) => v != 0;
    private static int s8(long v) => (sbyte)(byte)v;
    private static int s16(long v) => (short)(ushort)v;
    private static int s32(long v) => (int)(uint)v;
    private static uint u8(long v) => (byte)v;
    private static uint u16(long v) => (ushort)v;

    // ===================== 레지스터 =====================

    private void r8_w(long reg, long val)
    {
        int r = (int)reg;
        if ((r & 8) != 0) m_R[r & 7] = (ushort)((m_R[r & 7] & 0xff00) | (byte)val);
        else m_R[r & 7] = (ushort)((m_R[r & 7] & 0xff) | ((byte)val << 8));
    }
    private uint r8_r(long reg) { int r = (int)reg; return (r & 8) != 0 ? (uint)(m_R[r & 7] & 0xff) : (uint)(m_R[r & 7] >> 8); }
    private void r16_w(long reg, long val) { m_R[(int)reg & 0xf] = (ushort)val; }
    private uint r16_r(long reg) { return m_R[(int)reg & 0xf]; }
    private void r32_w(long reg, long val) { int r = (int)reg & 7; m_R[r] = (ushort)val; m_R[r | 8] = (ushort)((uint)val >> 16); }
    private uint r32_r(long reg) { int r = (int)reg & 7; return (uint)(m_R[r] | m_R[r | 8] << 16); }

    // ===================== 메모리 =====================

    public readonly byte[] InternalRam = new byte[0x200];   // FFFD10h~FFFF0Fh

    private uint read16i(long adr) { Cycles += 2; return Mem16((uint)adr & 0xfffffe); }
    private uint read8(long adr) { Cycles += 2; return Mem8((uint)adr & 0xffffff); }
    private uint read16(long adr) { Cycles += 2; return Mem16((uint)adr & 0xfffffe); }
    private void write8(long adr, long data) { Cycles += 2; MemW8((uint)adr & 0xffffff, (byte)data); }
    private void write16(long adr, long data) { Cycles += 2; MemW16((uint)adr & 0xfffffe, (ushort)data); }
    private void Internal(int cycles) { Cycles += cycles + 1; }

    private uint Mem8(uint a)
    {
        if (a >= 0xfffd10)
        {
            if (a < 0xffff10) return InternalRam[a - 0xfffd10];
            return IoRead(a & 0xff);
        }
        return bus.Read8((int)a);
    }

    private void MemW8(uint a, byte v)
    {
        if (a >= 0xfffd10)
        {
            if (a < 0xffff10) { InternalRam[a - 0xfffd10] = v; return; }
            IoWrite(a & 0xff, v); return;
        }
        bus.Write8((int)a, v);
    }

    private uint Mem16(uint a)
    {
        if (a >= 0xfffd10) return Mem8(a) << 8 | Mem8(a + 1);
        return bus.Read16((int)a);
    }

    private void MemW16(uint a, ushort v)
    {
        if (a >= 0xfffd10) { MemW8(a, (byte)(v >> 8)); MemW8(a + 1, (byte)v); return; }
        bus.Write16((int)a, v);
    }

    /// <summary>진단용 읽기 (사이클 안 셈).</summary>
    public byte Peek(int a) { return (byte)Mem8((uint)a & 0xffffff); }

    // ===================== 앞당겨 읽기 · 상태 (MAME h8.cpp) =====================

    private void prefetch_switch(long pc, long ir) { m_NPC = (uint)pc & 0xffffff; m_PC = (uint)pc + 2; m_PIR = (uint)ir; }

    private void take_interrupt() { m_inst_state = STATE_IRQ; m_taken_irq_vector = m_irq_vector; m_taken_irq_level = m_irq_level; }

    private void prefetch_done()
    {
        if (m_requested_state != -1) { m_inst_state = m_requested_state; m_requested_state = -1; }
        else if (m_irq_vector != 0) take_interrupt();
        else { m_IR[0] = m_PIR; m_inst_state = (int)m_PIR; }
    }
    private void prefetch_done_noirq() { m_IR[0] = m_PIR; m_inst_state = (int)m_PIR; }
    private void prefetch_done_notrace() { prefetch_done(); }
    private static bool exr_in_stack() => false;
    private void illegal() { Illegal++; }
    private long total_cycles() => Cycles;
    private void notify_standby(int s) { }
    private void suspend(int a, bool b) { }
    private void m_standby_cb(int s) { }
    private long m_standby_time;
    private const int SUSPEND_REASON_CLOCK = 0;
    private int trapa_setup() { if ((syscr & 8) != 0) m_CCR |= F_I; else m_CCR |= F_I | F_UI; return 8; }
    private void irq_setup() { if ((syscr & 8) != 0) m_CCR |= F_I; else m_CCR |= F_I | F_UI; }
    private void interrupt_taken() { Taken[m_taken_irq_vector & 63]++; IntcTaken(m_taken_irq_vector); }

    private void update_irq_filter()
    {
        if ((syscr & 8) == 0)
        {
            if ((m_CCR & (F_I | F_UI)) == (F_I | F_UI)) SetFilter(2);
            else if ((m_CCR & F_I) != 0) SetFilter(1);
            else SetFilter(0);
        }
        else SetFilter((m_CCR & F_I) != 0 ? 2 : 0);
    }

    // ===================== 깃발 · 산술 (MAME h8.cpp) =====================

    private void set_nzv8(long v) { m_CCR &= ~(F_N | F_V | F_Z); if ((byte)v == 0) m_CCR |= F_Z; else if ((sbyte)(byte)v < 0) m_CCR |= F_N; }
    private void set_nzv16(long v) { m_CCR &= ~(F_N | F_V | F_Z); if ((ushort)v == 0) m_CCR |= F_Z; else if ((short)(ushort)v < 0) m_CCR |= F_N; }
    private void set_nzv32(long v) { m_CCR &= ~(F_N | F_V | F_Z); if ((uint)v == 0) m_CCR |= F_Z; else if ((int)(uint)v < 0) m_CCR |= F_N; }
    private void set_nz16(long v) { m_CCR &= ~(F_N | F_Z); if ((ushort)v == 0) m_CCR |= F_Z; else if ((short)(ushort)v < 0) m_CCR |= F_N; }
    private void set_nz32(long v) { m_CCR &= ~(F_N | F_Z); if ((uint)v == 0) m_CCR |= F_Z; else if ((int)(uint)v < 0) m_CCR |= F_N; }

    private static ulong Mask(int bits) => bits == 32 ? 0xffffffffUL : (1UL << bits) - 1;
    private static ulong Sign(int bits) => 1UL << (bits - 1);
    private void NZ(ulong v, int bits) { v &= Mask(bits); if (v == 0) m_CCR |= F_Z; else if ((v & Sign(bits)) != 0) m_CCR |= F_N; }

    private uint Add(long a, long b, int bits, bool carryIn, bool withC, bool stickyZ, ulong hmask)
    {
        ulong v1 = (ulong)a & Mask(bits), v2 = (ulong)b & Mask(bits), c = carryIn && (m_CCR & F_C) != 0 ? 1UL : 0;
        ulong res = v1 + v2 + c;
        m_CCR &= stickyZ ? ~(F_N | F_V | F_C) : ~(F_N | F_V | F_Z | F_C);
        if (((v1 & hmask) + (v2 & hmask) + c & (hmask + 1)) != 0) m_CCR |= F_H; else m_CCR &= ~F_H;
        ulong r = res & Mask(bits);
        if (stickyZ) { if (r != 0) m_CCR &= ~F_Z; if ((r & Sign(bits)) != 0) m_CCR |= F_N; }
        else NZ(r, bits);
        if ((~(v1 ^ v2) & (v1 ^ res) & Sign(bits)) != 0) m_CCR |= F_V;
        if (withC && (res & (Mask(bits) + 1)) != 0) m_CCR |= F_C;
        return (uint)r;
    }

    private uint Sub(long a, long b, int bits, bool carryIn, bool stickyZ, ulong hmask)
    {
        ulong v1 = (ulong)a & Mask(bits), v2 = (ulong)b & Mask(bits), c = carryIn && (m_CCR & F_C) != 0 ? 1UL : 0;
        ulong res = v1 - v2 - c;
        m_CCR &= stickyZ ? ~(F_N | F_V | F_C) : ~(F_N | F_V | F_Z | F_C);
        if ((((v1 & hmask) - (v2 & hmask) - c) & (hmask + 1)) != 0) m_CCR |= F_H; else m_CCR &= ~F_H;
        ulong r = res & Mask(bits);
        if (stickyZ) { if (r != 0) m_CCR &= ~F_Z; if ((r & Sign(bits)) != 0) m_CCR |= F_N; }
        else NZ(r, bits);
        if (((v1 ^ v2) & (v1 ^ res) & Sign(bits)) != 0) m_CCR |= F_V;
        if ((res & (Mask(bits) + 1)) != 0) m_CCR |= F_C;
        return (uint)r;
    }

    private uint IncDec(long a, long b, int bits, bool dec)
    {
        ulong v1 = (ulong)a & Mask(bits), v2 = (ulong)b & Mask(bits);
        ulong res = (dec ? v1 - v2 : v1 + v2) & Mask(bits);
        m_CCR &= ~(F_N | F_V | F_Z);
        NZ(res, bits);
        ulong ov = dec ? (v1 ^ v2) & (v1 ^ res) : ~(v1 ^ v2) & (v1 ^ res);
        if ((ov & Sign(bits)) != 0) m_CCR |= F_V;
        return (uint)res;
    }

    private uint do_addx8(long a, long b) => Add(a, b, 8, true, true, true, 0xf);
    private uint do_subx8(long a, long b) => Sub(a, b, 8, true, true, 0xf);
    private uint do_add8(long a, long b) => Add(a, b, 8, false, true, false, 0xf);
    private uint do_add16(long a, long b) => Add(a, b, 16, false, true, false, 0xfff);
    private uint do_add32(long a, long b) => Add(a, b, 32, false, true, false, 0xfffffff);
    private uint do_sub8(long a, long b) => Sub(a, b, 8, false, false, 0xf);
    private uint do_sub16(long a, long b) => Sub(a, b, 16, false, false, 0xfff);
    private uint do_sub32(long a, long b) => Sub(a, b, 32, false, false, 0xfffffff);
    private uint do_inc8(long a, long b) => IncDec(a, b, 8, false);
    private uint do_inc16(long a, long b) => IncDec(a, b, 16, false);
    private uint do_inc32(long a, long b) => IncDec(a, b, 32, false);
    private uint do_dec8(long a, long b) => IncDec(a, b, 8, true);
    private uint do_dec16(long a, long b) => IncDec(a, b, 16, true);
    private uint do_dec32(long a, long b) => IncDec(a, b, 32, true);

    // 시프트 · 회전 (n = 1 또는 2칸)
    private uint Shift(long val, int bits, int n, int kind)
    {
        ulong m = Mask(bits), s = Sign(bits), v = (ulong)val & m;
        bool cin = (m_CCR & F_C) != 0;
        m_CCR &= ~(F_N | F_V | F_Z | F_C);
        ulong r;
        switch (kind)
        {
            case 0: // shal
                {
                    if ((v & (s >> (n - 1))) != 0) m_CCR |= F_C;
                    ulong top = v >> (bits - 2) & 3;
                    bool vf = top == 1 || top == 2;
                    if (n == 2) { ulong t2 = v >> (bits - 3) & 3; vf |= t2 == 1 || t2 == 2; }
                    if (vf) m_CCR |= F_V;
                    r = (v << n) & m;
                    NZ(r, bits);
                    return (uint)r;
                }
            case 1: // shar
                {
                    if ((v & (1UL << (n - 1))) != 0) m_CCR |= F_C;
                    r = v >> n;
                    if (r == 0) m_CCR |= F_Z;
                    else if ((r & (s >> n)) != 0) { r |= m & ~(m >> n); m_CCR |= F_N; }
                    return (uint)r;
                }
            case 2: // shll
                if ((v & (s >> (n - 1))) != 0) m_CCR |= F_C;
                r = (v << n) & m; NZ(r, bits); return (uint)r;
            case 3: // shlr
                if ((v & (1UL << (n - 1))) != 0) m_CCR |= F_C;
                r = v >> n; if (r == 0) m_CCR |= F_Z; return (uint)r;
            case 4: // rotl
                if ((v & (s >> (n - 1))) != 0) m_CCR |= F_C;
                r = ((v << n) | (v >> (bits - n))) & m; NZ(r, bits); return (uint)r;
            case 5: // rotr
                if ((v & (1UL << (n - 1))) != 0) m_CCR |= F_C;
                r = ((v << (bits - n)) | (v >> n)) & m; NZ(r, bits); return (uint)r;
            case 6: // rotxl
                {
                    ulong c = cin ? 1UL : 0;
                    if ((v & (s >> (n - 1))) != 0) m_CCR |= F_C;
                    r = n == 1 ? ((v << 1) | c) & m : ((v << 2) | (c << 1) | (v >> (bits - 1))) & m;
                    NZ(r, bits); return (uint)r;
                }
            default: // rotxr
                {
                    ulong c = cin ? 1UL : 0;
                    if ((v & (1UL << (n - 1))) != 0) m_CCR |= F_C;
                    r = n == 1 ? ((v >> 1) | (c << (bits - 1))) & m : ((v >> 2) | (c << (bits - 2)) | (v << (bits - 1))) & m;
                    NZ(r, bits); return (uint)r;
                }
        }
    }

    private uint do_shal8(long v) => Shift(v, 8, 1, 0); private uint do_shal16(long v) => Shift(v, 16, 1, 0); private uint do_shal32(long v) => Shift(v, 32, 1, 0);
    private uint do_shar8(long v) => Shift(v, 8, 1, 1); private uint do_shar16(long v) => Shift(v, 16, 1, 1); private uint do_shar32(long v) => Shift(v, 32, 1, 1);
    private uint do_shll8(long v) => Shift(v, 8, 1, 2); private uint do_shll16(long v) => Shift(v, 16, 1, 2); private uint do_shll32(long v) => Shift(v, 32, 1, 2);
    private uint do_shlr8(long v) => Shift(v, 8, 1, 3); private uint do_shlr16(long v) => Shift(v, 16, 1, 3); private uint do_shlr32(long v) => Shift(v, 32, 1, 3);
    private uint do_rotl8(long v) => Shift(v, 8, 1, 4); private uint do_rotl16(long v) => Shift(v, 16, 1, 4); private uint do_rotl32(long v) => Shift(v, 32, 1, 4);
    private uint do_rotr8(long v) => Shift(v, 8, 1, 5); private uint do_rotr16(long v) => Shift(v, 16, 1, 5); private uint do_rotr32(long v) => Shift(v, 32, 1, 5);
    private uint do_rotxl8(long v) => Shift(v, 8, 1, 6); private uint do_rotxl16(long v) => Shift(v, 16, 1, 6); private uint do_rotxl32(long v) => Shift(v, 32, 1, 6);
    private uint do_rotxr8(long v) => Shift(v, 8, 1, 7); private uint do_rotxr16(long v) => Shift(v, 16, 1, 7); private uint do_rotxr32(long v) => Shift(v, 32, 1, 7);
    private uint do_shal2_8(long v) => Shift(v, 8, 2, 0); private uint do_shal2_16(long v) => Shift(v, 16, 2, 0); private uint do_shal2_32(long v) => Shift(v, 32, 2, 0);
    private uint do_shar2_8(long v) => Shift(v, 8, 2, 1); private uint do_shar2_16(long v) => Shift(v, 16, 2, 1); private uint do_shar2_32(long v) => Shift(v, 32, 2, 1);
    private uint do_shll2_8(long v) => Shift(v, 8, 2, 2); private uint do_shll2_16(long v) => Shift(v, 16, 2, 2); private uint do_shll2_32(long v) => Shift(v, 32, 2, 2);
    private uint do_shlr2_8(long v) => Shift(v, 8, 2, 3); private uint do_shlr2_16(long v) => Shift(v, 16, 2, 3); private uint do_shlr2_32(long v) => Shift(v, 32, 2, 3);
    private uint do_rotl2_8(long v) => Shift(v, 8, 2, 4); private uint do_rotl2_16(long v) => Shift(v, 16, 2, 4); private uint do_rotl2_32(long v) => Shift(v, 32, 2, 4);
    private uint do_rotr2_8(long v) => Shift(v, 8, 2, 5); private uint do_rotr2_16(long v) => Shift(v, 16, 2, 5); private uint do_rotr2_32(long v) => Shift(v, 32, 2, 5);
    private uint do_rotxl2_8(long v) => Shift(v, 8, 2, 6); private uint do_rotxl2_16(long v) => Shift(v, 16, 2, 6); private uint do_rotxl2_32(long v) => Shift(v, 32, 2, 6);
    private uint do_rotxr2_8(long v) => Shift(v, 8, 2, 7); private uint do_rotxr2_16(long v) => Shift(v, 16, 2, 7); private uint do_rotxr2_32(long v) => Shift(v, 32, 2, 7);

    // ===================== 해독 · 실행 =====================

    private sealed class OpInfo
    {
        public readonly ushort[] Val, Mask; public readonly int Skip; public readonly string Name, Am1, Am2;
        public OpInfo(ushort[] v, ushort[] m, int skip, string name, string am1, string am2) { Val = v; Mask = m; Skip = skip; Name = name; Am1 = am1; Am2 = am2; }
    }

    private static int[][] firstWord;

    private static void BuildTable()
    {
        if (firstWord != null) return;
        var lists = new List<int>[65536];
        for (int i = 0; i < Ops.Length; i++)
        {
            var o = Ops[i];
            for (int w = 0; w < 65536; w++)
                if ((w & o.Mask[0]) == o.Val[0]) (lists[w] ??= new List<int>()).Add(i);
        }
        var t = new int[65536][];
        for (int w = 0; w < 65536; w++) t[w] = lists[w]?.ToArray();
        firstWord = t;
    }

    /// <summary>명령 하나 (또는 인터럽트 · 리셋 상태 하나).</summary>
    public void Step()
    {
        if (m_sleeping)
        {
            if (m_irq_vector == 0) { Cycles += 2; return; }
            m_sleeping = false;
            prefetch_done();
            return;
        }
        if (m_inst_state == STATE_RESET) { state_reset(); return; }
        if (m_inst_state == STATE_IRQ) { state_irq(); return; }
        m_PPC = m_NPC;
        BuildTable();
        var cand = firstWord[m_IR[0] & 0xffff];
        if (cand == null) { Illegal++; Internal(1); prefetch_start_manual(); return; }
        var o0 = Ops[cand[0]];
        if (o0.Val.Length == 1) { Dispatch(cand[0]); return; }
        // 둘째 낱말 (건너뛰는 낱말 포함)
        int skip = o0.Skip;
        for (int i = 1; i <= 1 + skip; i++) { m_IR[i] = read16i(m_PC); m_PC += 2; }
        int found = -1;
        foreach (int c in cand)
        {
            var o = Ops[c];
            if (o.Val.Length < 2 || o.Skip != skip) continue;
            if ((m_IR[1 + skip] & o.Mask[1]) != o.Val[1]) continue;
            if (o.Val.Length == 2) { found = c; break; }
            found = -2;
        }
        if (found >= 0) { Dispatch(found); return; }
        if (found == -2)
        {
            m_IR[2] = read16i(m_PC); m_PC += 2;
            foreach (int c in cand)
            {
                var o = Ops[c];
                if (o.Val.Length != 3) continue;
                if ((m_IR[1] & o.Mask[1]) != o.Val[1] || (m_IR[2] & o.Mask[2]) != o.Val[2]) continue;
                Dispatch(c); return;
            }
        }
        Illegal++;
        prefetch_start_manual();
    }

    private void prefetch_start_manual() { m_NPC = m_PC & 0xffffff; m_PIR = read16i(m_PC); m_PC += 2; prefetch_done(); }

    /// <summary>사이클 end까지 (타이머 · 인터럽트 포함).</summary>
    public void RunUntil(long end)
    {
        while (Cycles < end)
        {
            long next = TimerNextEvent(end);
            while (Cycles < next) Step();
            TimerUpdate();
        }
    }

    /// <summary>지금 명령의 이름 (진단).</summary>
    public string Disassemble(int addr)
    {
        BuildTable();
        uint w0 = (uint)(Peek(addr) << 8 | Peek(addr + 1));
        var cand = firstWord[w0];
        if (cand == null) return "illegal " + w0.ToString("X4");
        foreach (int c in cand)
        {
            var o = Ops[c];
            bool ok = true;
            for (int k = 1; k < o.Val.Length && ok; k++)
            {
                int a = addr + 2 * (k + (k >= 1 ? o.Skip : 0));
                uint w = (uint)(Peek(a) << 8 | Peek(a + 1));
                ok = (w & o.Mask[k]) == o.Val[k];
            }
            if (ok) return o.Name + " " + o.Am1 + "," + o.Am2 + " [" + w0.ToString("X4") + "]";
        }
        return "? " + w0.ToString("X4");
    }

    // ===================== 내부 레지스터 (H8/3002) =====================

    private byte syscr, iscr, ier, isr, irqInput, tstr;
    private uint icr;
    private readonly uint[] pending = new uint[2];
    private int icrFilter;
    private readonly byte[] portDdr = new byte[12], portDr = new byte[12];
    public readonly Timer16[] Timer = new Timer16[5];
    public readonly Dictionary<int, int> IoReads = new Dictionary<int, int>(), IoWrites = new Dictionary<int, int>();

    private static readonly int[] VectorToSlot =
    {
        -1, -1, -1, -1, -1, -1, -1, -1, -1, -1, -1, -1, 0, 1, 2, 2,
        3, 3, 3, 3, 4, 4, 4, 4, 5, 5, 5, 5, 6, 6, 6, 6,
        7, 7, 7, 7, 8, 8, 8, 8, 9, 9, 9, 9, 10, 10, 10, 10,
        11, 11, 11, 11, 12, 12, 12, 12, 13, 13, 13, 13, 14, 14, 14, 14,
    };

    private static int PortOf(uint r)
    {
        switch (r)
        {
            case 0xc5: case 0xc7: return 4;
            case 0xc9: case 0xcb: return 6;
            case 0xce: return 7;
            case 0xcd: case 0xcf: return 8;
            case 0xd0: case 0xd2: return 9;
            case 0xd1: case 0xd3: return 10;
            case 0xd4: case 0xd6: return 11;
        }
        return -1;
    }

    private static void Count(Dictionary<int, int> d, int k) { d.TryGetValue(k, out int c); d[k] = c + 1; }

    private uint IoRead(uint r)
    {
        if (r >= 0x60 && r <= 0x9f) { uint? t = TimerRead(r); if (t.HasValue) return t.Value; }
        switch (r)
        {
            case 0xf2: return syscr;
            case 0xf4: return iscr;
            case 0xf5: return ier;
            case 0xf6: return isr;
            case 0xf8: return icr & 0xff;
            case 0xf9: return icr >> 8 & 0xff;
            case 0xe8: return 0x80;   // A/D 끝남
            case 0xb4: case 0xbc: return 0x84;   // SCI SSR: 보낼 자리 빔 · 보내기 끝 (받은 것 없음)
        }
        if (r >= 0xb0 && r <= 0xbf) return 0;
        if (r >= 0xe0 && r <= 0xe7) return 0;
        int p = PortOf(r);
        if (p >= 0)
        {
            bool ddrReg = r == 0xc5 || r == 0xc9 || r == 0xcd || r == 0xd0 || r == 0xd1 || r == 0xd4;
            if (ddrReg) return 0xff;
            byte d = portDdr[p];
            return (uint)((bus.PortIn(p) & ~d) | (portDr[p] & d)) & 0xff;
        }
        Count(IoReads, (int)r);
        return 0;
    }

    private void IoWrite(uint r, byte v)
    {
        if (r >= 0x60 && r <= 0x9f && TimerWrite(r, v)) return;
        switch (r)
        {
            case 0xf2: syscr = v; update_irq_filter(); return;
            case 0xf4: iscr = v; CheckLevelIrqs(true); return;
            case 0xf5: ier = v; UpdateIrqState(); return;
            case 0xf6: isr &= v; CheckLevelIrqs(false); UpdateIrqState(); return;
            case 0xf8: icr = (icr & 0xff00) | v; UpdateIrqState(); return;
            case 0xf9: icr = (icr & 0x00ff) | (uint)v << 8; UpdateIrqState(); return;
        }
        if (r >= 0xb0 && r <= 0xbf) return;   // SCI (보낸 것은 버림)
        int p = PortOf(r);
        if (p >= 0)
        {
            bool ddrReg = r == 0xc5 || r == 0xc9 || r == 0xcd || r == 0xd0 || r == 0xd1 || r == 0xd4;
            if (ddrReg) portDdr[p] = v; else { portDr[p] = v; bus.PortOut(p, v); }
            return;
        }
        Count(IoWrites, (int)r);
    }

    // ----- 인터럽트 제어기 (h8h_intc) -----

    private bool Edge(int irq) => (iscr >> irq & 1) != 0;

    /// <summary>바깥 IRQ0~5 줄 (참 = 올림).</summary>
    public void SetIrq(int irq, bool state)
    {
        byte mask = (byte)(1 << irq);
        bool cur = (irqInput & mask) != 0, set = Edge(irq) ? state && !cur : state;
        if (state) irqInput |= mask; else irqInput &= (byte)~mask;
        if (set) { isr |= mask; UpdateIrqState(); }
    }

    private void CheckLevelIrqs(bool update)
    {
        bool set = false;
        for (int i = 0; i < 8; i++)
        {
            byte m = (byte)(1 << i);
            if (!Edge(i) && (irqInput & m) != 0 && (isr & m) == 0) { isr |= m; set = true; }
        }
        if (set && update) UpdateIrqState();
    }

    /// <summary>내부 인터럽트 (타이머 등) 벡터 올림 · 내림.</summary>
    internal void InternalInterrupt(int vector) { pending[vector >> 5] |= 1u << (vector & 31); UpdateIrqState(); }
    internal void ClearInterrupt(int vector) { pending[vector >> 5] &= ~(1u << (vector & 31)); UpdateIrqState(); }

    private void SetFilter(int f) { icrFilter = f; UpdateIrqState(); }

    private void UpdateIrqState()
    {
        uint m = 0xff;
        pending[0] &= ~(m << 12);
        pending[0] |= ((uint)(isr & ier) & m) << 12;
        int curVector = 0, curLevel = -1;
        for (int i = 0; i < 2; i++)
        {
            uint p = pending[i];
            if (p == 0) continue;
            for (int j = 0; j < 32; j++)
            {
                if ((p & (1u << j)) == 0) continue;
                int vect = i * 32 + j;
                int pri = vect == 7 ? 2 : VectorToSlot[vect] < 0 ? 0 : (int)(icr >> (VectorToSlot[vect] ^ 7) & 1);
                if (pri >= icrFilter && pri > curLevel) { curVector = vect; curLevel = pri; }
            }
        }
        m_irq_vector = curVector; m_irq_level = curLevel;
    }

    private void IntcTaken(int vector)
    {
        if (vector >= 12 && vector < 20)
        {
            int irq = vector - 12;
            byte mask = (byte)(1 << irq);
            if (Edge(irq) || (irqInput & mask) == 0) isr &= (byte)~mask;
        }
        UpdateIrqState();
    }

    // ----- 16비트 타이머 (ITU, h8h_timer16_channel) -----

    public sealed class Timer16
    {
        private readonly H8300H cpu;
        public readonly int Index;
        public byte Tcr, Tior, Tier, Tsr;
        public ushort Tcnt;
        public readonly ushort[] Tgr = new ushort[2];
        public readonly ushort[] Tbr = new ushort[2];
        public long LastUpdate, Fires;
        private int Vector => 24 + Index * 4;
        public Timer16(H8300H cpu, int index) { this.cpu = cpu; Index = index; }
        public void Reset() { Tcr = 0; Tior = 0; Tier = 0x78; Tsr = 0x78; Tcnt = 0; Tgr[0] = Tgr[1] = 0xffff; LastUpdate = 0; }
        public bool Running => (cpu.tstr >> Index & 1) != 0;
        public int Divider { get { int c = Tcr & 7; return c < 4 ? 1 << c : 0; } }   // 4~7 = 바깥 클럭 (없음)

        /// <summary>이번 사이클까지 세고 맞으면 인터럽트.</summary>
        public void Update(long now)
        {
            if (!Running || Divider == 0) { LastUpdate = now; return; }
            int div = Divider;
            long ticks = now / div - LastUpdate / div;
            LastUpdate = now;
            while (ticks > 0)
            {
                // 다음 일 (GRA · GRB 맞음, 넘침)까지
                long toA = ((Tgr[0] - Tcnt) & 0xffff), toB = ((Tgr[1] - Tcnt) & 0xffff), toO = 0x10000 - Tcnt;
                if (toA == 0) toA = 0x10000; if (toB == 0) toB = 0x10000;
                long step = Math.Min(Math.Min(toA, toB), toO);
                if (step > ticks) { Tcnt = (ushort)(Tcnt + ticks); return; }
                ticks -= step;
                int nc = Tcnt + (int)step;
                Tcnt = (ushort)nc;
                int clr = Tcr >> 5 & 3;
                if (step == toA && Tcnt == Tgr[0]) { Tsr |= 1; if ((Tier & 1) != 0) cpu.InternalInterrupt(Vector); if (clr == 1) Tcnt = 0; Fires++; }
                if (step == toB && Tcnt == Tgr[1]) { Tsr |= 2; if ((Tier & 2) != 0) cpu.InternalInterrupt(Vector + 1); if (clr == 2) Tcnt = 0; }
                if (nc >= 0x10000) { Tsr |= 4; if ((Tier & 4) != 0) cpu.InternalInterrupt(Vector + 2); }
            }
        }

        /// <summary>다음 일까지 사이클 (없으면 long.MaxValue).</summary>
        public long NextEvent(long now)
        {
            if (!Running || Divider == 0 || (Tier & 7) == 0) return long.MaxValue;
            int div = Divider;
            long toA = ((Tgr[0] - Tcnt) & 0xffff), toB = ((Tgr[1] - Tcnt) & 0xffff), toO = 0x10000 - Tcnt;
            if (toA == 0) toA = 0x10000; if (toB == 0) toB = 0x10000;
            long t = long.MaxValue;
            if ((Tier & 1) != 0) t = Math.Min(t, toA);
            if ((Tier & 2) != 0) t = Math.Min(t, toB);
            if ((Tier & 4) != 0) t = Math.Min(t, toO);
            return (now / div + t) * div;
        }

        public void ClearFlags(byte v)
        {
            byte old = Tsr;
            Tsr = (byte)(Tsr & (v | 0xf8));
            for (int i = 0; i < 3; i++) if ((old >> i & 1) != 0 && (Tsr >> i & 1) == 0) cpu.ClearInterrupt(Vector + i);
        }
    }

    private long TimerNextEvent(long end)
    {
        long n = end;
        foreach (var t in Timer) { long e = t.NextEvent(Cycles); if (e < n) n = e; }
        return Math.Max(n, Cycles + 1);
    }

    private void TimerUpdate() { foreach (var t in Timer) t.Update(Cycles); }

    private uint? TimerRead(uint r)
    {
        TimerUpdate();
        if (r == 0x60) return (uint)(tstr | 0xe0);
        if (r >= 0x61 && r <= 0x63) return 0;
        if (r == 0x90 || r == 0x91) return 0;
        var (t, off) = TimerOf(r);
        if (t == null) return null;
        switch (off)
        {
            case 0: return t.Tcr;
            case 1: return t.Tior;
            case 2: return t.Tier;
            case 3: return t.Tsr;
            case 4: return (uint)(t.Tcnt >> 8);
            case 5: return (uint)(t.Tcnt & 0xff);
            case 6: return (uint)(t.Tgr[0] >> 8);
            case 7: return (uint)(t.Tgr[0] & 0xff);
            case 8: return (uint)(t.Tgr[1] >> 8);
            case 9: return (uint)(t.Tgr[1] & 0xff);
            case 10: return (uint)(t.Tbr[0] >> 8);
            case 11: return (uint)(t.Tbr[0] & 0xff);
            case 12: return (uint)(t.Tbr[1] >> 8);
            case 13: return (uint)(t.Tbr[1] & 0xff);
        }
        return 0;
    }

    private bool TimerWrite(uint r, byte v)
    {
        TimerUpdate();
        if (r == 0x60) { tstr = (byte)(v & 0x1f); foreach (var x in Timer) x.LastUpdate = Cycles; return true; }
        if (r >= 0x61 && r <= 0x63 || r == 0x90 || r == 0x91) return true;
        var (t, off) = TimerOf(r);
        if (t == null) return false;
        switch (off)
        {
            case 0: t.Tcr = v; break;
            case 1: t.Tior = v; break;
            case 2: t.Tier = (byte)(v | 0x78); break;
            case 3: t.ClearFlags(v); break;
            case 4: t.Tcnt = (ushort)((t.Tcnt & 0xff) | v << 8); break;
            case 5: t.Tcnt = (ushort)((t.Tcnt & 0xff00) | v); break;
            case 6: t.Tgr[0] = (ushort)((t.Tgr[0] & 0xff) | v << 8); break;
            case 7: t.Tgr[0] = (ushort)((t.Tgr[0] & 0xff00) | v); break;
            case 8: t.Tgr[1] = (ushort)((t.Tgr[1] & 0xff) | v << 8); break;
            case 9: t.Tgr[1] = (ushort)((t.Tgr[1] & 0xff00) | v); break;
            case 10: t.Tbr[0] = (ushort)((t.Tbr[0] & 0xff) | v << 8); break;
            case 11: t.Tbr[0] = (ushort)((t.Tbr[0] & 0xff00) | v); break;
            case 12: t.Tbr[1] = (ushort)((t.Tbr[1] & 0xff) | v << 8); break;
            case 13: t.Tbr[1] = (ushort)((t.Tbr[1] & 0xff00) | v); break;
        }
        return true;
    }

    private (Timer16, int) TimerOf(uint r)
    {
        // 채널 0 64h~6Dh, 1 6Eh~77h, 2 78h~81h, 3 82h~8Fh (TBR 8Ch~8Fh), 4 92h~9Fh (TBR 9Ch~9Fh)
        if (r >= 0x64 && r <= 0x6d) return (Timer[0], (int)(r - 0x64));
        if (r >= 0x6e && r <= 0x77) return (Timer[1], (int)(r - 0x6e));
        if (r >= 0x78 && r <= 0x81) return (Timer[2], (int)(r - 0x78));
        if (r >= 0x82 && r <= 0x8f) return (Timer[3], (int)(r - 0x82));
        if (r >= 0x92 && r <= 0x9f) return (Timer[4], (int)(r - 0x92));
        return (null, 0);
    }
}
