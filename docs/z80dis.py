# Z80 역어셈블러 (hoot 사운드 CPU 롬 보기용).
# 사용: py -3 -I docs/z80dis.py 롬파일 시작(16진) [개수=40] [롬안오프셋=0 (롬 파일의 0 = 주소 이 값)]
#   예: py -3 -I docs/z80dis.py tnzs.bin 00B0 30
import sys

R = ["b", "c", "d", "e", "h", "l", "(hl)", "a"]
RP = ["bc", "de", "hl", "sp"]
RP2 = ["bc", "de", "hl", "af"]
CC = ["nz", "z", "nc", "c", "po", "pe", "p", "m"]
ALU = ["add a,", "adc a,", "sub ", "sbc a,", "and ", "xor ", "or ", "cp "]
ROT = ["rlc", "rrc", "rl", "rr", "sla", "sra", "sll", "srl"]


def dis(mem, pc, base=0):
    def b(i):
        j = pc + i - base
        return mem[j] if 0 <= j < len(mem) else 0

    def w(i):
        return b(i) | b(i + 1) << 8

    n = 0
    ix = None
    op = b(0)
    if op in (0xDD, 0xFD):
        ix = "ix" if op == 0xDD else "iy"
        n = 1
        op = b(1)
    hl = ix or "hl"

    def reg(r, d_at):
        if r == 6 and ix:
            d = b(d_at)
            d = d - 256 if d > 127 else d
            return "(%s%+d)" % (ix, d), 1
        if ix and r in (4, 5):
            return ix + ("h" if r == 4 else "l"), 0
        return R[r], 0

    if op == 0xCB:
        if ix:
            d = b(n + 1)
            d = d - 256 if d > 127 else d
            o = b(n + 2)
            t = "(%s%+d)" % (ix, d)
            ln = n + 3
        else:
            o = b(n + 1)
            t = R[o & 7]
            ln = n + 2
        x, y = o >> 6, (o >> 3) & 7
        s = ["%s %s" % (ROT[y], t), "bit %d,%s" % (y, t), "res %d,%s" % (y, t), "set %d,%s" % (y, t)][x]
        return s, ln
    if op == 0xED:
        o = b(n + 1)
        x, y, z, p, q = o >> 6, (o >> 3) & 7, o & 7, (o >> 4) & 3, (o >> 3) & 1
        ln = n + 2
        if x == 1:
            if z == 0: return ("in %s,(c)" % R[y] if y != 6 else "in (c)"), ln
            if z == 1: return ("out (c),%s" % R[y] if y != 6 else "out (c),0"), ln
            if z == 2: return ("sbc hl,%s" if q == 0 else "adc hl,%s") % RP[p], ln
            if z == 3: return ("ld (%04Xh),%s" % (w(n + 2), RP[p]) if q == 0 else "ld %s,(%04Xh)" % (RP[p], w(n + 2))), ln + 2
            if z == 4: return "neg", ln
            if z == 5: return ("retn" if y != 1 else "reti"), ln
            if z == 6: return "im %s" % ["0", "0/1", "1", "2"][y & 3], ln
            return ["ld i,a", "ld r,a", "ld a,i", "ld a,r", "rrd", "rld", "nop", "nop"][y], ln
        if x == 2 and z <= 3 and y >= 4:
            return [["ldi", "cpi", "ini", "outi"], ["ldd", "cpd", "ind", "outd"], ["ldir", "cpir", "inir", "otir"], ["lddr", "cpdr", "indr", "otdr"]][y - 4][z], ln
        return "db EDh,%02Xh" % o, ln
    x, y, z, p, q = op >> 6, (op >> 3) & 7, op & 7, (op >> 4) & 3, (op >> 3) & 1
    ln = n + 1
    rp = lambda i: hl if i == 2 else RP[i]
    if x == 0:
        if z == 0:
            if y == 0: return "nop", ln
            if y == 1: return "ex af,af'", ln
            e = b(n + 1)
            e = e - 256 if e > 127 else e
            t = (pc + n + 2 + e) & 0xFFFF
            if y == 2: return "djnz %04Xh" % t, ln + 1
            if y == 3: return "jr %04Xh" % t, ln + 1
            return "jr %s,%04Xh" % (CC[y - 4], t), ln + 1
        if z == 1:
            if q == 0: return "ld %s,%04Xh" % (rp(p), w(n + 1)), ln + 2
            return "add %s,%s" % (hl, rp(p)), ln
        if z == 2:
            if q == 0:
                return [("ld (bc),a", 0), ("ld (de),a", 0), ("ld (%04Xh),%s" % (w(n + 1), hl), 2), ("ld (%04Xh),a" % w(n + 1), 2)][p][0], ln + [0, 0, 2, 2][p]
            return [("ld a,(bc)", 0), ("ld a,(de)", 0), ("ld %s,(%04Xh)" % (hl, w(n + 1)), 2), ("ld a,(%04Xh)" % w(n + 1), 2)][p][0], ln + [0, 0, 2, 2][p]
        if z == 3: return ("inc " if q == 0 else "dec ") + rp(p), ln
        if z in (4, 5):
            t, d = reg(y, n + 1)
            return ("inc " if z == 4 else "dec ") + t, ln + d
        if z == 6:
            t, d = reg(y, n + 1)
            return "ld %s,%02Xh" % (t, b(n + 1 + d)), ln + d + 1
        return ["rlca", "rrca", "rla", "rra", "daa", "cpl", "scf", "ccf"][y], ln
    if x == 1:
        if op == 0x76: return "halt", ln
        if ix and (y == 6 or z == 6):
            t1, d1 = reg(y, n + 1) if y == 6 else (R[y], 0)
            t2, d2 = reg(z, n + 1) if z == 6 else (R[z], 0)
            return "ld %s,%s" % (t1, t2), ln + d1 + d2
        t1, d1 = reg(y, n + 1)
        t2, d2 = reg(z, n + 1)
        return "ld %s,%s" % (t1, t2), ln + d1 + d2
    if x == 2:
        t, d = reg(z, n + 1)
        return ALU[y] + t, ln + d
    if z == 0: return "ret " + CC[y], ln
    if z == 1:
        if q == 0: return "pop " + (hl if p == 2 else RP2[p]), ln
        return ["ret", "exx", "jp (%s)" % hl, "ld sp,%s" % hl][p], ln
    if z == 2: return "jp %s,%04Xh" % (CC[y], w(n + 1)), ln + 2
    if z == 3:
        if y == 0: return "jp %04Xh" % w(n + 1), ln + 2
        if y == 2: return "out (%02Xh),a" % b(n + 1), ln + 1
        if y == 3: return "in a,(%02Xh)" % b(n + 1), ln + 1
        return ["", "", "", "", "ex (sp),%s" % hl, "ex de,hl", "di", "ei"][y], ln
    if z == 4: return "call %s,%04Xh" % (CC[y], w(n + 1)), ln + 2
    if z == 5:
        if q == 0: return "push " + (hl if p == 2 else RP2[p]), ln
        if p == 0: return "call %04Xh" % w(n + 1), ln + 2
    if z == 6: return ALU[y] + "%02Xh" % b(n + 1), ln + 1
    return "rst %02Xh" % (y * 8), ln


if __name__ == "__main__":
    mem = open(sys.argv[1], "rb").read()
    pc = int(sys.argv[2], 16)
    cnt = int(sys.argv[3]) if len(sys.argv) > 3 else 40
    base = int(sys.argv[4], 16) if len(sys.argv) > 4 else 0
    for _ in range(cnt):
        s, ln = dis(mem, pc, base)
        raw = " ".join("%02X" % mem[pc - base + i] for i in range(ln) if 0 <= pc - base + i < len(mem))
        print("%04X  %-12s %s" % (pc, raw, s))
        pc += ln
