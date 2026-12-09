# MAME mn10200.cpp execute_run의 명령 switch를 C# (src/AdlibComposer.Audio/Cpu/Mn10200.Ops.cs)로 옮김.
# 쓰는 법: py -3 -I docs/genmn102.py <mame>/src/devices/cpu/mn10200/mn10200.cpp src/AdlibComposer.Audio/Cpu/Mn10200.Ops.cs
# 레지스터는 모두 uint: (int8_t) · (int16_t) 형변환은 부호 늘린 uint (S8 · S16), 조건은 B()로 bool.
import re, sys

src = open(sys.argv[1], encoding="utf-8").read().split("\n")
start = next(i for i, l in enumerate(src) if l.startswith("void mn10200_device::execute_run()"))
sw = next(i for i in range(start, len(src)) if src[i].strip() == "switch (op)")
end = next(i for i in range(sw, len(src)) if "// end main switch" in src[i])
body = "\n".join(src[sw:end + 1])


def operand_end(s, i):
    """s[i:]에서 형변환 뒤 피연산자 한 개의 끝."""
    while s[i] == " ": i += 1
    if s[i] == "(":
        d = 0
        for j in range(i, len(s)):
            if s[j] == "(": d += 1
            elif s[j] == ")":
                d -= 1
                if d == 0: return i, j + 1
    m = re.match(r"[A-Za-z_][\w]*", s[i:])
    j = i + m.end()
    while j < len(s) and s[j] in "([":
        o, c = s[j], ")" if s[j] == "(" else "]"
        d = 0
        for k in range(j, len(s)):
            if s[k] == o: d += 1
            elif s[k] == c:
                d -= 1
                if d == 0: j = k + 1; break
    return i, j


CASTS = {"int8_t": "S8", "int16_t": "S16", "uint8_t": "U8", "uint16_t": "U16", "uint32_t": "U32"}


def casts(s):
    while True:
        m = re.search(r"\((u?int(?:8|16|32)_t)\)", s)
        if not m: return s
        a, b = operand_end(s, m.end())
        s = s[:m.start()] + CASTS[m.group(1)] + "(" + s[a:b] + ")" + s[b:]


def wrap_cond(s, kw):
    out, i = "", 0
    while True:
        m = re.compile(r"\b" + kw + r" \(").search(s, i)
        if not m: return out + s[i:]
        j = m.end() - 1; d = 0
        for k in range(j, len(s)):
            if s[k] == "(": d += 1
            elif s[k] == ")":
                d -= 1
                if d == 0: break
        out += s[i:j] + "(B(" + s[j + 1:k] + "))"; i = k + 1


body = casts(body)
body = re.sub(r"\b(?:uint8_t|uint16_t|uint32_t|int)\s+(\w+)\s*=", r"uint \1 =", body)
body = body.replace("uint32_t n, d, q, r;", "uint n, d, q, r;")
body = wrap_cond(body, "if")
body = re.sub(r"\((m_psw & FLAG_\w+)\) \? ", r"(\1) != 0 ? ", body)
body = re.sub(r"do_branch\(\(m_psw & (FLAG_Z[FX])\) \|\|", r"do_branch((m_psw & \1) != 0 ||", body)
body = body.replace("illegal(", "Illegal(")
body = re.sub(r"!\(", "!B(", body)
body = body.replace("do_branch();", "do_branch(true);")
body = re.sub(r"\? (0x[0-9a-f]+|\d+) : (0x[0-9a-f]+|\d+)", r"? \1u : \2u", body)
body = body.replace("(m_d[op>>2&3] & 0x8000) ?", "(m_d[op>>2&3] & 0x8000) != 0 ?")
head = """// 자동 생성: docs/genmn102.py (MAME mn10200.cpp execute_run) — 손으로 고치지 말 것
namespace AdlibComposer.Audio.Cpu;

#pragma warning disable CS0162, CS0164
public sealed partial class Mn10200
{
    private void ExecuteOne(uint op)
    {
"""
lines = ["\t" + l for l in body.split("\n")]
open(sys.argv[2], "w", encoding="utf-8", newline="\n").write(head + "\n".join(lines).replace("\t", "    ") + "\n    }\n}\n")
