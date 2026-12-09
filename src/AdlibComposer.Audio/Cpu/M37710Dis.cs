using System;
using System.Text;

namespace AdlibComposer.Audio.Cpu;

/// <summary>M37710 역어셈블러 (진단용, MAME m37710op.h 표의 이름 · 주소 방식). 즉치 크기는 M · X 깃발을 따른다 (LDX · LDY · CPX · CPY = X, REP · SEP · PSH · PUL · LDT = 8비트).</summary>
public static class M37710Dis
{
    private static readonly string[][] Table =
    {
        new[] { "BRK|BRK|", "ORA|ORA|DXI", "unused|NOP|", "ORA|ORA|S", "SEB|SEB|D", "ORA|ORA|D", "ASL|ASLM|D", "ORA|ORA|DLI", "PHP|PHP|", "ORA|ORA|IMM", "ASL|ASL|", "PHD|PHD|", "SEB|SEB|A", "ORA|ORA|A", "ASL|ASLM|A", "ORA|ORA|AL", "BPL|BCC|COND_PL()", "ORA|ORA|DIY", "ORA|ORA|DI", "ORA|ORA|SIY", "CLB|CLB|D", "ORA|ORA|DX", "ASL|ASLM|DX", "ORA|ORA|DLIY", "CLC|CLC|", "ORA|ORA|AY", "DEA|DEC|", "TAS|TAS|", "CLB|CLB|A", "ORA|ORA|AX", "ASL|ASLM|AX", "ORA|ORA|ALX", "JSR|JSR|A", "AND|AND|DXI", "JSL|JSL|AL", "AND|AND|S", "BBS|BBS|D", "AND|AND|D", "ROL|ROLM|D", "AND|AND|DLI", "PLP|PLP|", "AND|AND|IMM", "ROL|ROL|", "PLD|PLD|", "BBS|BBS|A", "AND|AND|A", "ROL|ROLM|A", "AND|AND|AL", "BMI|BCC|COND_MI()", "AND|AND|DIY", "AND|AND|DI", "AND|AND|SIY", "BBC|BBC|D", "AND|AND|DX", "ROL|ROLM|DX", "AND|AND|DLIY", "SEC|SEC|", "AND|AND|AY", "INA|INC|", "TSA|TSA|", "BBC|BBC|A", "AND|AND|AX", "ROL|ROLM|AX", "AND|AND|ALX", "RTI|RTI|", "EOR|EOR|DXI", "prefix|PFB|", "EOR|EOR|S", "MVP|MVP|", "EOR|EOR|D", "LSR|LSRM|D", "EOR|EOR|DLI", "PHA|PHA|", "EOR|EOR|IMM", "LSR|LSR|", "PHK|PHK|", "JMP|JMP|A", "EOR|EOR|A", "LSR|LSRM|A", "EOR|EOR|AL", "BVC|BCC|COND_VC()", "EOR|EOR|DIY", "EOR|EOR|DI", "EOR|EOR|SIY", "MVN|MVN|", "EOR|EOR|DX", "LSR|LSRM|DX", "EOR|EOR|DLIY", "CLI|CLI|", "EOR|EOR|AY", "PHY|PHX|REG_Y", "TAD|TAD|", "JMP|JMPAL|", "EOR|EOR|AX", "LSR|LSRM|AX", "EOR|EOR|ALX", "RTS|RTS|", "ADC|ADC|DXI", "PER|PER|", "ADC|ADC|S", "LDM|LDM|D", "ADC|ADC|D", "ROR|RORM|D", "ADC|ADC|DLI", "PLA|PLA|", "ADC|ADC|IMM", "ROR|ROR|", "RTL|RTL|", "JMP|JMP|AI", "ADC|ADC|A", "ROR|RORM|A", "ADC|ADC|AL", "BVS|BCC|COND_VS()", "ADC|ADC|DIY", "ADC|ADC|DI", "ADC|ADC|SIY", "LDM|LDM|DX", "ADC|ADC|DX", "ROR|RORM|DX", "ADC|ADC|DLIY", "SEI|SEI|", "ADC|ADC|AY", "PLY|PLX|REG_Y", "TDA|TDA|", "JMP|JMPAXI|", "ADC|ADC|AX", "ROR|RORM|AX", "ADC|ADC|ALX", "BRA|BRA|", "STA|STA|DXI", "BRL|BRL|", "STA|STA|S", "STY|STX|REG_Y,D", "STA|STA|D", "STX|STX|REG_X,D", "STA|STA|DLI", "DEY|DECX|REG_Y", "prefix|PFXM|", "TXA|TXA|REG_X", "PHT|PHT|", "STY|STX|REG_Y,A", "STA|STA|A", "STX|STX|REG_X,A", "STA|STA|AL", "BCC|BCC|COND_CC()", "STA|STA|DIY", "STA|STA|DI", "STA|STA|SIY", "STY|STX|REG_Y,DX", "STA|STA|DX", "STX|STX|REG_X,DY", "STA|STA|DLIY", "TYA|TXA|REG_Y", "STA|STA|AY", "TXS|TXS|", "TXY|TXY|", "LDM|LDM|A", "STA|STA|AX", "LDM|LDM|AX", "STA|STA|ALX", "LDY|LDX|REG_Y,IMM", "LDA|LDA|DXI", "LDX|LDX|REG_X,IMM", "LDA|LDA|S", "LDY|LDX|REG_Y,D", "LDA|LDA|D", "LDX|LDX|REG_X,D", "LDA|LDA|DLI", "TAY|TAX|REG_Y", "LDA|LDA|IMM", "TAX|TAX|REG_X", "PLT|PLT|", "LDY|LDX|REG_Y,A", "LDA|LDA|A", "LDX|LDX|REG_X,A", "LDA|LDA|AL", "BCS|BCC|COND_CS()", "LDA|LDA|DIY", "LDA|LDA|DI", "LDA|LDA|SIY", "LDY|LDX|REG_Y,DX", "LDA|LDA|DX", "LDX|LDX|REG_X,DY", "LDA|LDA|DLIY", "CLV|CLV|", "LDA|LDA|AY", "TSX|TSX|", "TYX|TYX|", "LDY|LDX|REG_Y,AX", "LDA|LDA|AX", "LDX|LDX|REG_X,AY", "LDA|LDA|ALX", "CPY|CMPX|REG_Y,IMM", "CMP|CMP|DXI", "REP|REP|", "CMP|CMP|S", "CPY|CMPX|REG_Y,D", "CMP|CMP|D", "DEC|DECM|D", "CMP|CMP|DLI", "INY|INCX|REG_Y", "CMP|CMP|IMM", "DEX|DECX|REG_X", "WAI|WAI|", "CPY|CMPX|REG_Y,A", "CMP|CMP|A", "DEC|DECM|A", "CMP|CMP|AL", "BNE|BCC|COND_NE()", "CMP|CMP|DIY", "CMP|CMP|DI", "CMP|CMP|SIY", "PEI|PEI|", "CMP|CMP|DX", "DEC|DECM|DX", "CMP|CMP|DLIY", "CLM|CLM|", "CMP|CMP|AY", "PHX|PHX|REG_X", "STP|STP|", "JML|JMLAI|", "CMP|CMP|AX", "DEC|DECM|AX", "CMP|CMP|ALX", "CPX|CMPX|REG_X,IMM", "SBC|SBC|DXI", "SEP|SEP|", "SBC|SBC|S", "CPX|CMPX|REG_X,D", "SBC|SBC|D", "INC|INCM|D", "SBC|SBC|DLI", "INX|INCX|REG_X", "SBC|SBC|IMM", "NOP|NOP|", "PSH|PSH|IMM", "CPX|CMPX|REG_X,A", "SBC|SBC|A", "INC|INCM|A", "SBC|SBC|AL", "BEQ|BCC|COND_EQ()", "SBC|SBC|DIY", "SBC|SBC|DI", "SBC|SBC|SIY", "PEA|PEA|", "SBC|SBC|DX", "INC|INCM|DX", "SBC|SBC|DLIY", "SEM|SEM|", "SBC|SBC|AY", "PLX|PLX|REG_X", "PUL|PUL|IMM", "JSR|JSRAXI|", "SBC|SBC|AX", "INC|INCM|AX", "SBC|SBC|ALX" },
        new[] { null, "ORB|ORB|DXI", null, "ORB|ORB|S", null, "ORB|ORB|D", null, "ORB|ORB|DLI", null, "ORB|ORB|IMM", "BSL|BSL|", null, null, "ORB|ORB|A", null, "ORB|ORB|AL", null, "ORB|ORB|DIY", "ORB|ORB|DI", "ORB|ORB|SIY", null, "ORB|ORB|DX", null, "ORB|ORB|DLIY", null, "ORB|ORB|AY", "DEB|DECB|", "TBS|TBS|", null, "ORB|ORB|AX", null, "ORB|ORB|ALX", null, "ANDB|ANDB|DXI", null, "ANDB|ANDB|S", null, "ANDB|ANDB|D", null, "ANDB|ANDB|DLI", null, "ANDB|ANDB|IMM", "ROL|ROLB|", null, null, "ANDB|ANDB|A", null, "ANDB|ANDB|AL", null, "ANDB|ANDB|DIY", "ANDB|ANDB|DI", "ANDB|ANDB|SIY", null, "ANDB|ANDB|DX", null, "ANDB|ANDB|DLIY", null, "ANDB|ANDB|AY", "INB|INCB|", "TSB|TSB|", null, "ANDB|ANDB|AX", null, "ANDB|ANDB|ALX", null, "EORB|EORB|DXI", null, "EORB|EORB|S", null, "EORB|EORB|D", null, "EORB|EORB|DLI", "PHB|PHAB|", "EORB|EORB|IMM", "LSRB|LSRB|", null, null, "EORB|EORB|A", null, "EORB|EORB|AL", null, "EORB|EORB|DIY", "EORB|EORB|DI", "EORB|EORB|SIY", null, "EORB|EORB|DX", null, "EORB|EORB|DLIY", null, "EORB|EORB|AY", null, "TBD|TBD|", null, "EORB|EORB|AX", null, "EORB|EORB|ALX", null, "ADCB|ADCB|DXI", null, "ADCB|ADCB|S", null, "ADCB|ADCB|D", null, "ADCB|ADCB|DLI", "PLB|PLAB|", "ADCB|ADCB|IMM", "ROR|RORB|", null, null, "ADCB|ADCB|A", null, "ADCB|ADCB|AL", null, "ADCB|ADCB|DIY", "ADCB|ADCB|DI", "ADCB|ADCB|SIY", null, "ADCB|ADCB|DX", null, "ADCB|ADCB|DLIY", null, "ADCB|ADCB|AY", null, "TDB|TDB|", null, "ADCB|ADCB|AX", null, "ADCB|ADCB|ALX", null, "STB|STB|DXI", null, "STB|STB|S", null, "STB|STB|D", null, "STB|STB|DLI", null, null, "TXB|TXB|REG_X", null, null, "STB|STB|A", null, "STB|STB|AL", null, "STB|STB|DIY", "STB|STB|DI", "STB|STB|SIY", null, "STB|STB|DX", null, "STB|STB|DLIY", "TYB|TXB|REG_Y", "STB|STB|AY", null, null, null, "STB|STB|AX", null, "STB|STB|ALX", null, "LDB|LDB|DXI", null, "LDB|LDB|S", null, "LDB|LDB|D", null, "LDB|LDB|DLI", "TBY|TBX|REG_Y", "LDB|LDB|IMM", "TBX|TBX|REG_X", null, null, "LDB|LDB|A", null, "LDB|LDB|AL", null, "LDB|LDB|DIY", "LDB|LDB|DI", "LDB|LDB|SIY", null, "LDB|LDB|DX", null, "LDB|LDB|DLIY", null, "LDB|LDB|AY", null, null, null, "LDB|LDB|AX", null, "LDB|LDB|ALX", null, "CMPB|CMPB|DXI", null, "CMPB|CMPB|S", null, "CMPB|CMPB|D", null, "CMPB|CMPB|DLI", null, "CMPB|CMPB|IMM", null, null, null, "CMPB|CMPB|A", null, "CMPB|CMPB|AL", null, "CMPB|CMPB|DIY", "CMPB|CMPB|DI", "CMPB|CMPB|SIY", null, "CMPB|CMPB|DX", null, "CMPB|CMPB|DLIY", null, "CMPB|CMPB|AY", null, null, null, "CMPB|CMPB|AX", null, "CMPB|CMPB|ALX", null, "SBCB|SBCB|DXI", null, "SBCB|SBCB|S", null, "SBCB|SBCB|D", null, "SBCB|SBCB|DLI", null, "SBCB|SBCB|IMM", null, null, null, "SBCB|SBCB|A", null, "SBCB|SBCB|AL", null, "SBCB|SBCB|DIY", "SBCB|SBCB|DI", "SBCB|SBCB|SIY", null, "SBCB|SBCB|DX", null, "SBCB|SBCB|DLIY", null, "SBCB|SBCB|AY", null, null, null, "SBCB|SBCB|AX", null, "SBCB|SBCB|ALX" },
        new[] { null, "MPY|MPY|DXI", null, "MPY|MPY|S", null, "MPY|MPY|D", null, "MPY|MPY|DLI", null, "MPY|MPY|IMM", null, null, null, "MPY|MPY|A", null, "MPY|MPY|AL", null, "MPY|MPY|DIY", "MPY|MPY|DI", "MPY|MPY|SIY", null, "MPY|MPY|DX", null, "MPY|MPY|DLIY", null, "MPY|MPY|AY", null, null, null, "MPY|MPY|AX", null, "MPY|MPY|ALX", null, "DIV|DIV|DXI", null, "DIV|DIV|S", null, "DIV|DIV|D", null, "DIV|DIV|DLI", "XAB|XAB|", "DIV|DIV|IMM", null, null, null, "DIV|DIV|A", null, "DIV|DIV|AL", null, "DIV|DIV|DIY", "DIV|DIV|DI", "DIV|DIV|SIY", null, "DIV|DIV|DX", null, "DIV|DIV|DLIY", null, "DIV|DIV|AY", null, null, null, "DIV|DIV|AX", null, "DIV|DIV|ALX", null, null, null, null, null, null, null, null, null, "RLA|RLA|IMM", null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, "LDT|LDT|IMM", null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null },
    };


    /// <summary>addr의 명령 하나: (글, 길이).</summary>
    public static (string text, int length) One(Func<int, byte> read, int addr, bool m8, bool x8)
    {
        int pg = addr & 0xff0000, pc = addr & 0xffff, len = 1;
        Func<int, int> rb = o => read(pg | ((pc + o) & 0xffff));
        int op = rb(0), tbl = 0;
        string pre = "";
        if (op == 0x42) { tbl = 1; op = rb(1); len = 2; pre = ""; }
        else if (op == 0x89) { tbl = 2; op = rb(1); len = 2; }
        string e = Table[tbl][op];
        if (e == null) return ("db " + op.ToString("X2") + " ?", len);
        var p = e.Split('|');
        string mn = p[0], name = p[1], mode = p[2];
        if (tbl == 1 && (mn.StartsWith("LDA") || mn.StartsWith("STA"))) mn = mn.Replace('A', 'B');
        bool xImm = name == "LDX" || name == "CMPX";
        bool b8 = name == "REP" || name == "SEP" || name == "PSH" || name == "PUL" || name == "LDT";
        int immSize = b8 ? 1 : xImm ? (x8 ? 1 : 2) : (m8 ? 1 : 2);
        var sb = new StringBuilder(pre + mn);
        int o = len;
        Func<int, int> w = k => rb(k) | rb(k + 1) << 8;
        Func<int, int> l = k => rb(k) | rb(k + 1) << 8 | rb(k + 2) << 16;
        string reg = mode.StartsWith("REG_") ? mode.Split(',')[0] : null;
        if (reg != null) mode = mode.Contains(",") ? mode.Split(',')[1] : "";
        if (name == "BCC" || name == "BRA") { int d = (sbyte)rb(o); o++; sb.Append(" " + ((pc + o + d) & 0xffff).ToString("X4")); return (sb.ToString(), o); }
        if (name == "BRL" || name == "PER") { int d = (short)w(o); o += 2; sb.Append(" " + ((pc + o + d) & 0xffff).ToString("X4")); return (sb.ToString(), o); }
        if (name == "JMPAL" || name == "JSL") { sb.Append(" " + l(o).ToString("X6")); return (sb.ToString(), o + 3); }
        if (name == "JMLAI") { sb.Append(" [" + w(o).ToString("X4") + "]"); return (sb.ToString(), o + 2); }
        if (name == "JMPAXI" || name == "JSRAXI") { sb.Append(" (" + w(o).ToString("X4") + ",X)"); return (sb.ToString(), o + 2); }
        if (name == "MVN" || name == "MVP") { sb.Append(" " + rb(o).ToString("X2") + "," + rb(o + 1).ToString("X2")); return (sb.ToString(), o + 2); }
        if (name == "REP" || name == "SEP") { sb.Append(" #" + rb(o).ToString("X2")); return (sb.ToString(), o + 1); }
        if (name == "PEA") { sb.Append(" #" + w(o).ToString("X4")); return (sb.ToString(), o + 2); }
        if (name == "PEI") { sb.Append(" (" + rb(o).ToString("X2") + ")"); return (sb.ToString(), o + 1); }
        string arg = "";
        switch (mode)
        {
            case "": break;
            case "IMM": arg = "#" + (immSize == 1 ? rb(o).ToString("X2") : w(o).ToString("X4")); o += immSize; break;
            case "D": arg = rb(o).ToString("X2"); o++; break;
            case "DX": arg = rb(o).ToString("X2") + ",X"; o++; break;
            case "DY": arg = rb(o).ToString("X2") + ",Y"; o++; break;
            case "DI": arg = "(" + rb(o).ToString("X2") + ")"; o++; break;
            case "DLI": arg = "L(" + rb(o).ToString("X2") + ")"; o++; break;
            case "DXI": arg = "(" + rb(o).ToString("X2") + ",X)"; o++; break;
            case "DIY": arg = "(" + rb(o).ToString("X2") + "),Y"; o++; break;
            case "DLIY": arg = "L(" + rb(o).ToString("X2") + "),Y"; o++; break;
            case "S": arg = rb(o).ToString("X2") + ",S"; o++; break;
            case "SIY": arg = "(" + rb(o).ToString("X2") + ",S),Y"; o++; break;
            case "A": arg = w(o).ToString("X4"); o += 2; break;
            case "AX": arg = w(o).ToString("X4") + ",X"; o += 2; break;
            case "AY": arg = w(o).ToString("X4") + ",Y"; o += 2; break;
            case "AI": arg = "(" + w(o).ToString("X4") + ")"; o += 2; break;
            case "AL": arg = l(o).ToString("X6"); o += 3; break;
            case "ALX": arg = l(o).ToString("X6") + ",X"; o += 3; break;
            default: arg = mode; break;
        }
        if (arg.Length > 0) sb.Append(" " + arg);
        if (name == "CLB" || name == "SEB" || name == "LDM" || name == "BBS" || name == "BBC")
        {
            int ms = m8 ? 1 : 2;
            sb.Append(", #" + (ms == 1 ? rb(o).ToString("X2") : w(o).ToString("X4"))); o += ms;
            if (name == "BBS" || name == "BBC") { int d = (sbyte)rb(o); o++; sb.Append(", " + ((pc + o + d) & 0xffff).ToString("X4")); }
        }
        return (sb.ToString(), o);
    }
}
