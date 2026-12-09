# 8086 / NEC V30 · V35 역어셈블러 (진단용, 흔한 명령만) — 아이렘 암호 V35면 명령 바이트 (접두어 포함)만 표로 풂.
# 쓰는 법: py -3 -I docs/necdis.py <rom.bin> <시작 hex> <개수> [subtype]
#   rom.bin = 짝 · 홀 롬을 엮은 사운드 프로그램 (00000h부터), subtype = hoot irem m92 subtype (src/AdlibComposer.Audio/Cpu/IremCpu.cs 순서)
import sys, re, os

R8 = ["al", "cl", "dl", "bl", "ah", "ch", "dh", "bh"]
R16 = ["ax", "cx", "dx", "bx", "sp", "bp", "si", "di"]
SEG = ["es", "cs", "ss", "ds"]
EA = ["bx+si", "bx+di", "bp+si", "bp+di", "si", "di", "bp", "bx"]
ALU = ["add", "or", "adc", "sbb", "and", "sub", "xor", "cmp"]
SH = ["rol", "ror", "rcl", "rcr", "shl", "shr", "sal", "sar"]
JCC = ["jo", "jno", "jb", "jnb", "jz", "jnz", "jbe", "ja", "js", "jns", "jp", "jnp", "jl", "jge", "jle", "jg"]


def load_table(sub):
    p = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "src", "AdlibComposer.Audio", "Cpu", "IremCpu.cs")
    s = open(p, encoding="utf-8").read()
    m = re.search(r"case %d: return (\w+);" % sub, s)
    body = re.search(r"private static readonly byte\[\] %s =\s*\{(.*?)\};" % m.group(1), s, re.S).group(1)
    return [int(x, 16) for x in re.findall(r"0x[0-9A-F]+", body)]


class Dis:
    def __init__(self, mem, table):
        self.m, self.t = mem, table

    def b(self):
        v = self.m[self.p % len(self.m)]; self.p += 1; return v

    def w(self):
        lo = self.b(); return lo | self.b() << 8

    def op(self):
        v = self.b(); return self.t[v] if self.t else v

    def modrm(self, word, seg):
        x = self.b(); mod, reg, rm = x >> 6, (x >> 3) & 7, x & 7
        if mod == 3: return reg, (R16 if word else R8)[rm]
        if mod == 0 and rm == 6: e = "[%04x]" % self.w()
        else:
            d = ""
            if mod == 1: v = self.b(); d = "%+d" % (v - 256 if v > 127 else v)
            elif mod == 2: d = "+%04x" % self.w()
            e = "[%s%s]" % (EA[rm], d)
        return reg, (seg + ":" if seg else "") + ("word " if word else "byte ") + e

    def one(self, at):
        self.p = at; seg = ""; pre = ""
        o = self.op()
        while o in (0x26, 0x2E, 0x36, 0x3E, 0xF2, 0xF3, 0xF0):
            if o in (0x26, 0x2E, 0x36, 0x3E): seg = SEG[(o >> 3) & 3]
            else: pre += {0xF2: "repne ", 0xF3: "rep ", 0xF0: "lock "}[o]
            o = self.op()
        s = self.ins(o, seg)
        return pre + s, self.p - at

    def ins(self, o, seg):
        if o < 0x40 and (o & 7) < 6:
            a = ALU[o >> 3]; k = o & 7
            if k < 4:
                r, e = self.modrm(k & 1, seg); rr = (R16 if k & 1 else R8)[r]
                return "%s %s, %s" % (a, e, rr) if k < 2 else "%s %s, %s" % (a, rr, e)
            return "%s al, %02x" % (a, self.b()) if k == 4 else "%s ax, %04x" % (a, self.w())
        if o in (0x06, 0x0E, 0x16, 0x1E): return "push " + SEG[o >> 3]
        if o in (0x07, 0x17, 0x1F): return "pop " + SEG[o >> 3]
        if 0x40 <= o < 0x48: return "inc " + R16[o & 7]
        if 0x48 <= o < 0x50: return "dec " + R16[o & 7]
        if 0x50 <= o < 0x58: return "push " + R16[o & 7]
        if 0x58 <= o < 0x60: return "pop " + R16[o & 7]
        if 0x70 <= o < 0x80: d = self.b(); return "%s %05x" % (JCC[o & 15], self.p + (d - 256 if d > 127 else d))
        if 0x91 <= o < 0x98: return "xchg ax, " + R16[o & 7]
        if 0xB0 <= o < 0xB8: return "mov %s, %02x" % (R8[o & 7], self.b())
        if 0xB8 <= o < 0xC0: return "mov %s, %04x" % (R16[o & 7], self.w())
        if o in (0x80, 0x81, 0x82, 0x83):
            r, e = self.modrm(o & 1, seg); v = self.w() if o == 0x81 else self.b()
            return "%s %s, %x" % (ALU[r], e, v)
        if o in (0x84, 0x85): r, e = self.modrm(o & 1, seg); return "test %s, %s" % (e, (R16 if o & 1 else R8)[r])
        if o in (0x86, 0x87): r, e = self.modrm(o & 1, seg); return "xchg %s, %s" % (e, (R16 if o & 1 else R8)[r])
        if 0x88 <= o <= 0x8B:
            r, e = self.modrm(o & 1, seg); rr = (R16 if o & 1 else R8)[r]
            return "mov %s, %s" % (e, rr) if o < 0x8A else "mov %s, %s" % (rr, e)
        if o == 0x8C: r, e = self.modrm(1, seg); return "mov %s, %s" % (e, SEG[r & 3])
        if o == 0x8E: r, e = self.modrm(1, seg); return "mov %s, %s" % (SEG[r & 3], e)
        if o == 0x8D: r, e = self.modrm(1, seg); return "lea %s, %s" % (R16[r], e)
        if o == 0x8F: r, e = self.modrm(1, seg); return "pop " + e
        if o == 0x90: return "nop"
        if o == 0x98: return "cbw"
        if o == 0x99: return "cwd"
        if o == 0x9A: ip = self.w(); return "call far %04x:%04x" % (self.w(), ip)
        if o == 0x9C: return "pushf"
        if o == 0x9D: return "popf"
        if o == 0xA0: return "mov al, %s[%04x]" % (seg + ":" if seg else "", self.w())
        if o == 0xA1: return "mov ax, %s[%04x]" % (seg + ":" if seg else "", self.w())
        if o == 0xA2: return "mov %s[%04x], al" % (seg + ":" if seg else "", self.w())
        if o == 0xA3: return "mov %s[%04x], ax" % (seg + ":" if seg else "", self.w())
        if 0xA4 <= o <= 0xAF:
            n = {0xA4: "movsb", 0xA5: "movsw", 0xA6: "cmpsb", 0xA7: "cmpsw", 0xAA: "stosb", 0xAB: "stosw", 0xAC: "lodsb", 0xAD: "lodsw", 0xAE: "scasb", 0xAF: "scasw"}
            if o == 0xA8: return "test al, %02x" % self.b()
            if o == 0xA9: return "test ax, %04x" % self.w()
            return n[o]
        if o in (0xC0, 0xC1, 0xD0, 0xD1, 0xD2, 0xD3):
            r, e = self.modrm(o & 1, seg)
            c = "%d" % self.b() if o < 0xC2 else "1" if o < 0xD2 else "cl"
            return "%s %s, %s" % (SH[r], e, c)
        if o == 0xC2: return "ret %x" % self.w()
        if o == 0xC3: return "ret"
        if o in (0xC4, 0xC5): r, e = self.modrm(1, seg); return "%s %s, %s" % ("les" if o == 0xC4 else "lds", R16[r], e)
        if o in (0xC6, 0xC7): r, e = self.modrm(o & 1, seg); return "mov %s, %x" % (e, self.w() if o & 1 else self.b())
        if o == 0xCA: return "retf %x" % self.w()
        if o == 0xCB: return "retf"
        if o == 0xCD: return "int %02x" % self.b()
        if o == 0xCF: return "iret"
        if o == 0xD7: return "xlat"
        if o == 0xE2: d = self.b(); return "loop %05x" % (self.p + (d - 256 if d > 127 else d))
        if o == 0xE3: d = self.b(); return "jcxz %05x" % (self.p + (d - 256 if d > 127 else d))
        if o == 0xE8: d = self.w(); return "call %05x" % ((self.p + d) & 0xFFFF)
        if o == 0xE9: d = self.w(); return "jmp %05x" % ((self.p + d) & 0xFFFF)
        if o == 0xEA: ip = self.w(); return "jmp far %04x:%04x" % (self.w(), ip)
        if o == 0xEB: d = self.b(); return "jmp %05x" % (self.p + (d - 256 if d > 127 else d))
        if o == 0xF4: return "hlt"
        if o in (0xF6, 0xF7):
            r, e = self.modrm(o & 1, seg)
            if r < 2: return "test %s, %x" % (e, self.w() if o & 1 else self.b())
            return "%s %s" % (["", "", "not", "neg", "mul", "imul", "div", "idiv"][r], e)
        if o in (0xF8, 0xF9, 0xFA, 0xFB, 0xFC, 0xFD): return ["clc", "stc", "di", "ei", "cld", "std"][o - 0xF8]
        if o in (0xFE, 0xFF):
            r, e = self.modrm(o & 1, seg)
            return ["inc", "dec", "call", "call far", "jmp", "jmp far", "push", "?"][r] + " " + e
        if o == 0x60: return "pusha"
        if o == 0x61: return "popa"
        if o == 0x68: return "push %04x" % self.w()
        if o == 0x6A: return "push %02x" % self.b()
        if o == 0xC8: s = self.w(); return "enter %x, %x" % (s, self.b())
        if o == 0xC9: return "leave"
        if o == 0x0F:
            sub = self.b()
            if 0x10 <= sub <= 0x1F:
                r, e = self.modrm(sub & 1, seg)
                n = ["test1", "clr1", "set1", "not1"][(sub >> 1) & 3]
                return "%s %s, %s" % (n, e, "%d" % self.b() if sub & 8 else "cl")
            if sub == 0x92: return "fint"
            if sub == 0x9C: a = self.b(); bit = self.b(); d = self.b(); return "btclr sfr%03x, %d, %05x" % (0x100 | a, bit & 7, self.p + (d - 256 if d > 127 else d))
            return "0f %02x ?" % sub
        return "db %02x ?" % o


if __name__ == "__main__":
    mem = open(sys.argv[1], "rb").read()
    tab = load_table(int(sys.argv[4], 0)) if len(sys.argv) > 4 else None
    d = Dis(mem, tab)
    a = int(sys.argv[2], 16)
    for _ in range(int(sys.argv[3])):
        s, n = d.one(a)
        print("%05x  %-18s %s" % (a, " ".join("%02x" % mem[(a + i) % len(mem)] for i in range(n)), s))
        a += n
