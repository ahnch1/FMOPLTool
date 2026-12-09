// Panasonic MN10200 (MN1020012A) — MAME src/devices/cpu/mn10200/mn10200.cpp를 C#으로 옮김.
// license:BSD-3-Clause, copyright-holders:Olivier Galibert, R. Belmont, hap
// 명령 몸통은 Mn10200.Ops.cs (docs/genmn102.py로 MAME execute_run에서 만든 것).
using System;

namespace AdlibComposer.Audio.Cpu;

/// <summary>MN10200이 보는 바깥 버스 (24비트 주소, 리틀 엔디언). 16비트 접근은 짝수 주소로만 온다.
/// 내부 입출력 (00FC00h~00FFFFh)은 CPU가 다룬다.</summary>
public interface IMn10200Bus
{
    byte Read8(uint addr);
    void Write8(uint addr, byte value);
    ushort Read16(uint addr);
    void Write16(uint addr, ushort value);
    /// <summary>포트 0~3 입력.</summary>
    byte PortIn(int port);
    void PortOut(int port, byte value);
}

/// <summary>
/// MN10200: 레지스터 D0~3 · A0~3 (24비트), PSW, MDR. 인터럽트 그룹 1~10 (ICRL · ICRH), 바깥 IRQ0~3 (그룹 8),
/// 8비트 타이머 10개 + 분주기 2개 (그룹 1~3). 사이클 = 시스템 클럭 (바깥 클럭 ÷ 2). 타이토 ZN · G-Net 사운드 (Zoom ZSG-2).
/// </summary>
public sealed partial class Mn10200
{
    private const uint FLAG_ZF = 0x0001, FLAG_NF = 0x0002, FLAG_CF = 0x0004, FLAG_VF = 0x0008,
        FLAG_ZX = 0x0010, FLAG_NX = 0x0020, FLAG_CX = 0x0040, FLAG_VX = 0x0080, FLAG_IE = 0x0800;
    private const int NUM_TIMERS = 10, NUM_GROUPS = 31;

    private readonly IMn10200Bus bus;

    private int m_cycles;
    private uint m_pc;
    private readonly uint[] m_d = new uint[4], m_a = new uint[4];
    private uint psw, mdr;
    private uint m_psw { get => psw; set => psw = value & 0xFFFF; }
    private uint m_mdr { get => mdr; set => mdr = value & 0xFFFF; }

    private readonly byte[] m_icrl = new byte[NUM_GROUPS], m_icrh = new byte[NUM_GROUPS];
    private byte m_nmicr, m_iagr, m_extmdl, m_extmdh, m_p4, m_pplul, m_ppluh, m_p3md;
    private bool m_possible_irq;

    private struct Simple { public byte mode, @base, cur; }
    private readonly Simple[] m_simple_timer = new Simple[NUM_TIMERS];
    private readonly Simple[] m_prescaler = new Simple[2];
    private readonly long[] timerNext = new long[NUM_TIMERS];
    private long nextEvent = long.MaxValue;

    private struct Port { public byte @out, dir; }
    private readonly Port[] m_port = new Port[4];
    private readonly byte[] serialRecv = new byte[2];

    /// <summary>지금까지 돈 사이클 (시스템 클럭).</summary>
    public long Cycles;
    public long Illegals;
    /// <summary>받은 인터럽트 수 (그룹마다, 진단).</summary>
    public readonly long[] Taken = new long[NUM_GROUPS];
    public uint PC => m_pc;
    public uint D(int i) => m_d[i];
    public uint A(int i) => m_a[i];
    public uint Psw => m_psw;
    /// <summary>진단: 인터럽트 제어 (그룹 g의 ICRL · ICRH), 바깥 IRQ 모드, 포트 4 핀.</summary>
    public string IrqState() { var s = new System.Text.StringBuilder(); for (int g = 1; g < 11; g++) s.Append(g).Append(':').Append(m_icrl[g].ToString("X2")).Append(m_icrh[g].ToString("X2")).Append(' '); return s.Append("extmd ").Append(m_extmdl.ToString("X2")).Append(" p4 ").Append(m_p4.ToString("X")).ToString(); }
    /// <summary>타이머 n이 넘친 수 (진단).</summary>
    public readonly long[] TimerFires = new long[NUM_TIMERS];

    public Mn10200(IMn10200Bus bus)
    {
        this.bus = bus;
        Reset();
    }

    public void Reset()
    {
        m_pc = 0x80000; m_psw = 0;
        Array.Clear(m_d); Array.Clear(m_a); m_mdr = 0;
        m_nmicr = 0; m_iagr = 0;
        m_p4 = 0x0F;   // 바깥 IRQ 핀은 쉬면 높음 (MAME는 0에서 시작하나 보드는 곧바로 CLEAR_LINE을 줌 → 첫 떨어짐 엣지가 먹히게)
        for (int i = 0; i < NUM_TIMERS; i++) timerNext[i] = long.MaxValue;
        nextEvent = long.MaxValue;
        write_mem16(0xfc00, 0x8000);
        write_mem16(0xfc02, 0x0737);
        for (int i = 0; i < 2; i++)
            for (uint address = 0xfc04; address < 0x10000; address++)
                write_mem16(address, 0);
        m_possible_irq = false;
    }

    // ---------------- 메모리 ----------------
    private static bool Internal(uint a) => (a & 0xFFFC00) == 0x00FC00;

    private uint Rb(uint a) { a &= 0xFFFFFF; return Internal(a) ? IoRead(a - 0xFC00) : bus.Read8(a); }
    private uint Rw(uint a)
    {
        a &= 0xFFFFFE;
        return Internal(a) ? IoRead(a - 0xFC00) | IoRead(a - 0xFC00 + 1) << 8 : bus.Read16(a);
    }
    private void Wb(uint a, uint v) { a &= 0xFFFFFF; if (Internal(a)) IoWrite(a - 0xFC00, (byte)v); else bus.Write8(a, (byte)v); }
    private void Ww(uint a, uint v)
    {
        a &= 0xFFFFFE;
        if (Internal(a)) { IoWrite(a - 0xFC00, (byte)v); IoWrite(a - 0xFC00 + 1, (byte)(v >> 8)); }
        else bus.Write16(a, (ushort)v);
    }

    private uint read_arg8(uint a) => Rb(a);
    private uint read_arg16(uint a) => Rb(a) | Rb(a + 1) << 8;
    private uint read_arg24(uint a) => Rb(a) | Rb(a + 1) << 8 | Rb(a + 2) << 16;
    private uint read_mem8(uint a) => Rb(a);
    private uint read_mem16(uint a) => Rw(a & ~1u);
    private uint read_mem24(uint a) => Rw(a & ~1u) | Rb((a & ~1u) + 2) << 16;
    private void write_mem8(uint a, uint v) => Wb(a, v);
    private void write_mem16(uint a, uint v) => Ww(a & ~1u, v);
    private void write_mem24(uint a, uint v) { Ww(a & ~1u, v); Wb((a & ~1u) + 2, v >> 16); }
    private void change_pc(uint pc) { m_pc = pc & 0xffffff; }

    private static uint S8(uint v) => (uint)(sbyte)(byte)v;
    private static uint S16(uint v) => (uint)(short)(ushort)v;
    private static uint U8(uint v) => v & 0xFF;
    private static uint U16(uint v) => v & 0xFFFF;
    private static uint U32(uint v) => v;
    private static bool B(uint v) => v != 0;
    private static bool B(int v) => v != 0;
    private static bool B(bool v) => v;

    // ---------------- 실행 ----------------
    /// <summary>Cycles가 target에 이를 때까지 돈다.</summary>
    public void RunUntil(long target)
    {
        while (Cycles < target)
        {
            if (Cycles >= nextEvent) Timers();
            while (m_possible_irq) { m_possible_irq = false; check_irq(); }
            m_cycles = 0;
            m_cycles -= 1;
            uint op = read_arg8(m_pc);
            m_pc += 1;
            ExecuteOne(op);
            Cycles -= m_cycles;
        }
    }

    private void Illegal(uint prefix, uint op) { Illegals++; m_nmicr |= 2; }

    private uint do_add(uint a, uint b, uint c = 0)
    {
        uint r = (a & 0xffffff) + (b & 0xffffff) + c;
        m_psw &= 0xff00;
        if (((a ^ r) & (b ^ r) & 0x00800000) != 0) m_psw |= FLAG_VX;
        if ((r & 0x01000000) != 0) m_psw |= FLAG_CX;
        if ((r & 0x00800000) != 0) m_psw |= FLAG_NX;
        if ((r & 0x00ffffff) == 0) m_psw |= FLAG_ZX;
        if (((a ^ r) & (b ^ r) & 0x00008000) != 0) m_psw |= FLAG_VF;
        if ((((a & 0xffff) + (b & 0xffff) + c) & 0x00010000) != 0) m_psw |= FLAG_CF;
        if ((r & 0x00008000) != 0) m_psw |= FLAG_NF;
        if ((r & 0x0000ffff) == 0) m_psw |= FLAG_ZF;
        return r;
    }

    private uint do_sub(uint a, uint b, uint c = 0)
    {
        uint r = (a & 0xffffff) - (b & 0xffffff) - c;
        m_psw &= 0xff00;
        if (((a ^ b) & (a ^ r) & 0x00800000) != 0) m_psw |= FLAG_VX;
        if ((r & 0x01000000) != 0) m_psw |= FLAG_CX;
        if ((r & 0x00800000) != 0) m_psw |= FLAG_NX;
        if ((r & 0x00ffffff) == 0) m_psw |= FLAG_ZX;
        if (((a ^ b) & (a ^ r) & 0x00008000) != 0) m_psw |= FLAG_VF;
        if ((((a & 0xffff) - (b & 0xffff) - c) & 0x00010000) != 0) m_psw |= FLAG_CF;
        if ((r & 0x00008000) != 0) m_psw |= FLAG_NF;
        if ((r & 0x0000ffff) == 0) m_psw |= FLAG_ZF;
        return r;
    }

    private void test_nz16(uint v)
    {
        m_psw &= 0xfff0;
        if ((v & 0x8000) != 0) m_psw |= FLAG_NF;
        if ((v & 0xFFFF) == 0) m_psw |= FLAG_ZF;
    }

    private void do_jsr(uint to, uint ret)
    {
        m_a[3] -= 4;
        write_mem24(m_a[3], ret);
        change_pc(to);
    }

    private void do_branch(bool condition)
    {
        if (condition)
        {
            m_cycles -= 1;
            change_pc(m_pc + S8(read_arg8(m_pc)));
        }
    }
    private void do_branch(uint condition) => do_branch(condition != 0);

    // ---------------- 인터럽트 ----------------
    private void take_irq(int level, int group)
    {
        m_cycles -= 7;
        write_mem24(m_a[3] - 4, m_pc);
        write_mem16(m_a[3] - 6, m_psw);
        m_a[3] -= 6;
        change_pc(0x80008);
        m_psw = (m_psw & 0xf0ff) | (uint)(level << 8);
        m_iagr = (byte)group;
        Taken[group]++;
    }

    private void check_irq()
    {
        if (m_nmicr == 0 && (m_psw & FLAG_IE) == 0) return;
        int level = (int)(m_psw >> 8 & 7);
        int group = 0;
        for (int i = 1; i < 11; i++)
        {
            if ((m_icrl[i] >> 4 & m_icrh[i] & 0xf) != 0 && (m_icrh[i] >> 4 & 7) < level)
            {
                level = m_icrh[i] >> 4 & 7;
                group = i;
            }
        }
        if (m_nmicr != 0 && group != 0) take_irq(level, 0);
        else if (m_nmicr != 0) take_irq(0, 0);
        else if (group != 0) take_irq(level, group);
    }

    private void check_ext_irq()
    {
        for (int i = 0; i < 4; i++)
            if ((m_p4 >> i & 1) == (m_extmdl >> (i * 2) & 3))
                m_icrl[8] |= (byte)(1 << (4 + i));
        m_possible_irq = true;
    }

    /// <summary>바깥 IRQ 핀 (0~3), state = 걸림.</summary>
    public void SetInput(int irqnum, bool state)
    {
        int pin = state ? 0 : 1;
        int old = m_p4 >> irqnum & 1;
        bool active = (m_extmdl >> (irqnum * 2) & 3) switch
        {
            0 => pin == 0,
            1 => pin == 1,
            2 => pin == 0 && old == 1,
            _ => pin == 1 && old == 0,
        };
        m_p4 = (byte)((m_p4 & ~(1 << irqnum)) | pin << irqnum);
        if (active)
        {
            m_icrl[8] |= (byte)(1 << (4 + irqnum));
            m_possible_irq = true;
        }
    }

    // ---------------- 타이머 ----------------
    private int timer_tick_simple(int tmr)
    {
        int next = tmr + 1;
        if (next < NUM_TIMERS && (m_simple_timer[next].mode & 0x83) != 0 && (m_simple_timer[next].mode & 0x83) == 0x81)
        {
            if (--m_simple_timer[next].cur == 0xff)
            {
                if (timer_tick_simple(next) != 2)
                {
                    m_simple_timer[next].cur = m_simple_timer[next].@base;
                    return 1;
                }
            }
            return 2;
        }
        m_icrl[1 + (tmr >> 2)] |= (byte)(1 << (4 + (tmr & 3)));
        m_possible_irq = true;
        TimerFires[tmr]++;
        return 0;
    }

    private void refresh_timer(int tmr)
    {
        int p = m_simple_timer[tmr].mode & 1;
        if ((m_simple_timer[tmr].mode & 0x82) == 0x82 && (m_prescaler[p].mode & 0x80) != 0)
            timerNext[tmr] = Cycles + (long)(m_prescaler[p].@base + 1) * (m_simple_timer[tmr].cur + 1);
        else
            timerNext[tmr] = long.MaxValue;
        UpdateNext();
    }

    private void refresh_all_timers() { for (int t = 0; t < NUM_TIMERS; t++) refresh_timer(t); }

    private void UpdateNext()
    {
        long n = long.MaxValue;
        for (int t = 0; t < NUM_TIMERS; t++) if (timerNext[t] < n) n = timerNext[t];
        nextEvent = n;
    }

    private void Timers()
    {
        for (int t = 0; t < NUM_TIMERS; t++)
        {
            if (timerNext[t] > Cycles) continue;
            long due = timerNext[t];
            if (timer_tick_simple(t) == 2) m_simple_timer[t].cur = 0xff;
            else m_simple_timer[t].cur = m_simple_timer[t].@base;
            refresh_timer(t);
            // 늦게 본 만큼 당김 (MAME 타이머는 정확한 시각에 다시 맞춰짐)
            if (timerNext[t] != long.MaxValue) timerNext[t] -= Cycles - due;
        }
        UpdateNext();
    }

    // ---------------- 내부 입출력 (00FC00h~) ----------------
    private void IoWrite(uint offset, byte data)
    {
        switch (offset)
        {
            case 0x040: m_nmicr &= data; break;
            case 0x042: case 0x044: case 0x046: case 0x048: case 0x04a:
            case 0x04c: case 0x04e: case 0x050: case 0x052: case 0x054:
                m_icrl[(offset & 0x3f) >> 1] &= data;
                if (offset == 0x050) check_ext_irq();
                break;
            case 0x043: case 0x045: case 0x047: case 0x049: case 0x04b:
            case 0x04d: case 0x04f: case 0x051: case 0x053: case 0x055:
                m_icrh[(offset & 0x3f) >> 1] = data;
                m_possible_irq = true;
                break;
            case 0x056: m_extmdl = data; check_ext_irq(); break;
            case 0x057: m_extmdh = (byte)(data & 3); break;
            case 0x210: case 0x211: case 0x212: case 0x213: case 0x214:
            case 0x215: case 0x216: case 0x217: case 0x218: case 0x219:
                m_simple_timer[offset & 0xf].@base = data;
                break;
            case 0x21a: case 0x21b: m_prescaler[offset & 1].@base = data; break;
            case 0x220: case 0x221: case 0x222: case 0x223: case 0x224:
            case 0x225: case 0x226: case 0x227: case 0x228: case 0x229:
                m_simple_timer[offset & 0xf].mode = (byte)(data & 0xc3);
                if ((data & 0x40) != 0) m_simple_timer[offset & 0xf].cur = m_simple_timer[offset & 0xf].@base;
                refresh_timer((int)(offset & 0xf));
                break;
            case 0x22a: case 0x22b:
                m_prescaler[offset & 1].mode = (byte)(data & 0xc0);
                if ((data & 0x40) != 0) m_prescaler[offset & 1].cur = m_prescaler[offset & 1].@base;
                refresh_all_timers();
                break;
            case 0x3b0: m_pplul = (byte)(data & 0x7f); break;
            case 0x3b1: m_ppluh = (byte)(data & 0x3f); break;
            case 0x3c0: m_port[0].@out = data; bus.PortOut(0, (byte)(m_port[0].@out | (m_port[0].dir ^ 0xff))); break;
            case 0x264: m_port[1].@out = data; bus.PortOut(1, (byte)(m_port[1].@out | (m_port[1].dir ^ 0xff))); break;
            case 0x3c2: m_port[2].@out = (byte)(data & 0x0f); bus.PortOut(2, (byte)(m_port[2].@out | (m_port[2].dir ^ 0x0f))); break;
            case 0x3c3: m_port[3].@out = (byte)(data & 0x1f); bus.PortOut(3, (byte)(m_port[3].@out | (m_port[3].dir ^ 0x1f))); break;
            case 0x3e0: m_port[0].dir = data; break;
            case 0x3e1: m_port[1].dir = data; break;
            case 0x3e2: m_port[2].dir = (byte)(data & 0x0f); break;
            case 0x3e3: m_port[3].dir = (byte)(data & 0x1f); break;
            case 0x3f3: m_p3md = (byte)(data & 0x7f); break;
            default: break;   // 메모리 제어 · 직렬 · DMA · 16비트 타이머 등: MAME도 기록만
        }
    }

    private uint IoRead(uint offset)
    {
        switch (offset)
        {
            case 0x00e: return (uint)(m_iagr << 1);
            case 0x040: return m_nmicr;
            case 0x042: case 0x044: case 0x046: case 0x048: case 0x04a:
            case 0x04c: case 0x04e: case 0x050: case 0x052: case 0x054:
            {
                int g = (int)((offset & 0x3f) >> 1);
                return (uint)((m_icrl[g] & 0xf0) | (m_icrl[g] >> 4 & m_icrh[g]));
            }
            case 0x043: case 0x045: case 0x047: case 0x049: case 0x04b:
            case 0x04d: case 0x04f: case 0x051: case 0x053: case 0x055:
                return m_icrh[(offset & 0x3f) >> 1];
            case 0x056: return m_extmdl;
            case 0x057: return (uint)(m_extmdh | (m_p4 << 4));
            case 0x182: return serialRecv[0]++;
            case 0x183: return 0x10;
            case 0x200: case 0x201: case 0x202: case 0x203: case 0x204:
            case 0x205: case 0x206: case 0x207: case 0x208: case 0x209:
                return m_simple_timer[offset & 0xf].cur;
            case 0x20a: case 0x20b: return m_prescaler[offset & 1].cur;
            case 0x210: case 0x211: case 0x212: case 0x213: case 0x214:
            case 0x215: case 0x216: case 0x217: case 0x218: case 0x219:
                return m_simple_timer[offset & 0xf].@base;
            case 0x21a: case 0x21b: return m_prescaler[offset & 1].@base;
            case 0x220: case 0x221: case 0x222: case 0x223: case 0x224:
            case 0x225: case 0x226: case 0x227: case 0x228: case 0x229:
                return m_simple_timer[offset & 0xf].mode;
            case 0x22a: case 0x22b: return m_prescaler[offset & 1].mode;
            case 0x3b0: return m_pplul;
            case 0x3b1: return m_ppluh;
            case 0x3c0: return m_port[0].@out;
            case 0x264: return m_port[1].@out;
            case 0x3c2: return m_port[2].@out;
            case 0x3c3: return m_port[3].@out;
            case 0x3d0: return (uint)(bus.PortIn(0) | m_port[0].dir);
            case 0x3d1: return (uint)(bus.PortIn(1) | m_port[1].dir);
            case 0x3d2: return (uint)((bus.PortIn(2) & 0x0f) | m_port[2].dir);
            case 0x3d3: return (uint)((bus.PortIn(3) & 0x1f) | m_port[3].dir);
            case 0x3e0: return m_port[0].dir;
            case 0x3e1: return m_port[1].dir;
            case 0x3e2: return m_port[2].dir;
            case 0x3e3: return m_port[3].dir;
            case 0x3f3: return m_p3md;
            default: return 0;
        }
    }
}
