using System;

namespace AdlibComposer.Audio.Cpu;

/// <summary>
/// NEC V30 · V25 / V35 확장 (MAME nec · v25instr.hxx를 따름): <see cref="Nec"/>를 켜면 0F 접두 명령 (TEST1 · CLR1 · SET1 · NOT1 · ROL4 · ROR4,
/// V25의 BRKCS · RETRBI · FINT · TSKSW · MOVSPA · MOVSPB · BTCLR · STOP), BRKN (63h) · BRKS (F1h), AAM · AAD (즉치 무시, 10).
/// <see cref="OpcodeTable"/> = 아이렘 암호 V35처럼 명령 바이트 (접두어 포함, 피연산자 아님)를 바꾸는 표.
/// 레지스터 뱅크 (V25 내부 RAM)는 흉내 내지 않음 — 쓰면 <see cref="NecBankOps"/>를 세고 무시.
/// </summary>
public sealed partial class X86
{
    /// <summary>NEC 명령 (V30 · V25 / V35).</summary>
    public bool Nec;
    /// <summary>명령 바이트 풀기 표 (null = 그대로).</summary>
    public byte[] OpcodeTable;
    /// <summary>FINT (인터럽트 끝 알림, V25).</summary>
    public Action Fint;
    /// <summary>BTCLR sfr, bit, rel8의 SFR 읽기 · 쓰기 (주소 = 100h | sfr, V25 내부 데이터 공간).</summary>
    public Func<int, int> SfrRead;
    public Action<int, int> SfrWrite;
    /// <summary>진단: 레지스터 뱅크 명령 (BRKCS · RETRBI · TSKSW · MOVSPA · MOVSPB) 수.</summary>
    public int NecBankOps;
    /// <summary>명령 읽기 (피연산자 포함) 바깥 경로 (null = 데이터와 같음). V25는 명령을 늘 프로그램 공간에서 읽는다 (내부 RAM · SFR 창은 데이터만).</summary>
    public Func<int, int> CodeRead;

    private int FetchOp()
    {
        int v = Fetch8();
        return OpcodeTable != null ? OpcodeTable[v] : v;
    }

    private bool ExecuteNec(int op)
    {
        switch (op)
        {
            case 0x0F: NecOp0F(); return true;
            case 0x63: Interrupt(Fetch8()); Cycles += 50; return true;   // BRKN
            case 0xF1: Interrupt(Fetch8()); Cycles += 50; return true;   // BRKS
            case 0xD4: Fetch8(); { int a = AL; AH = a / 10; AL = a % 10; SzP(AL, false); } return true;
            case 0xD5: Fetch8(); AL = (AH * 10 + AL) & 0xFF; AH = 0; SzP(AL, false); return true;
        }
        return false;
    }

    private void NecOp0F()
    {
        int sub = Fetch8();
        if (sub >= 0x10 && sub <= 0x1F)
        {
            bool word = (sub & 1) != 0;
            ModRm();
            int v = word ? Rm16() : Rm8();
            int bit = (sub & 8) != 0 ? Fetch8() : CL;
            bit &= word ? 15 : 7;
            int m = 1 << bit;
            switch ((sub >> 1) & 3)
            {
                case 0: SetFlag(ZF, (v & m) == 0); SetFlag(CF, false); SetFlag(OF, false); return;   // TEST1
                case 1: v &= ~m; break;   // CLR1
                case 2: v |= m; break;    // SET1
                default: v ^= m; break;   // NOT1
            }
            if (word) SetRm16(v); else SetRm8(v);
            Cycles += 4;
            return;
        }
        switch (sub)
        {
            case 0x28:   // ROL4
                {
                    ModRm();
                    int t = (Rm8() << 4) | (AL & 0xF);
                    AL = (AL & 0xF0) | ((t >> 8) & 0xF);
                    SetRm8(t & 0xFF);
                    Cycles += 13; return;
                }
            case 0x2A:   // ROR4
                {
                    ModRm();
                    int t = Rm8(), t2 = (AL & 0xF) << 4;
                    AL = (AL & 0xF0) | (t & 0xF);
                    SetRm8(t2 | (t >> 4));
                    Cycles += 17; return;
                }
            case 0x92: Fint?.Invoke(); interruptShadow = true; Cycles += 2; return;   // FINT
            case 0x9C:   // BTCLR sfr, imm3, rel8
                {
                    int sfr = 0x100 | Fetch8(), mask = 1 << (Fetch8() & 7), d = (sbyte)(byte)Fetch8();
                    int value = SfrRead != null ? SfrRead(sfr) : 0;
                    if ((value & mask) != 0) { SfrWrite?.Invoke(sfr, value & ~mask); IP = (IP + d) & 0xFFFF; Cycles += 29; }
                    else Cycles += 21;
                    return;
                }
            case 0x9E: Halted = true; return;   // STOP
            case 0x2D: case 0x94: case 0x95: ModRm(); NecBankOps++; return;   // BRKCS · TSKSW · MOVSPB
            case 0x91: case 0x25: NecBankOps++; return;   // RETRBI · MOVSPA
        }
        Unknown(0x0F00 | sub);
    }
}
