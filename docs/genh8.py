# h8.lst (MAME) -> C# partial class for H8/300H (type "h").
# 쓰는 법: py -3 -I docs/genh8.py _incoming/mame-master/src/devices/cpu/h8/h8.lst src/AdlibComposer.Audio/Cpu/H8300H.Ops.cs
import sys, re

LST = sys.argv[1]
OUT = sys.argv[2]
DTYPE = 1

def name_to_type(n):
    return {"o": 0, "h": 1, "s20": 2, "s26": 3, "g": 4}[n]

def hexsplit(s):
    return [int(s[i:i+2], 16) for i in range(0, len(s), 2)]

class Opcode:
    def __init__(self, val, mask, skip, name, am1, am2, otype):
        self.name = name; self.val = hexsplit(val); self.mask = hexsplit(mask); self.skip = int(skip)
        self.am1 = am1; self.am2 = am2; self.otype = otype; self.source = []
        self.enabled = otype == -1 or (otype != 0 and DTYPE >= otype)
        extra = 0
        if (am1 in ("abs16", "abs16e", "abs22e", "abs24e") or am2 == "abs16") and self.skip == 0: extra += 1
        if (am1 == "abs32" or am2 == "abs32") and self.skip == 0: extra += 2
        if am1 in ("imm16", "rel16", "r16d16h", "r32d16h") or am2 in ("r16d16h", "r32d16h"): extra += 1
        if am1 in ("imm32", "r32d32hh") or am2 == "r32d32hh": extra += 2
        base = len(self.val) // 2 + self.skip
        for i in range(extra):
            self.source.append("\tm_IR[%d] = read16i(m_PC);" % (i + base))
            self.source.append("\tm_PC += 2;")
    def fname(self):
        n = self.name.replace(".", "_")
        if self.am1 != "-": n += "_" + self.am1
        if self.am2 != "-": n += "_" + self.am2
        return n

class Special:
    def __init__(self, val, name, otype):
        self.val = int(val, 16); self.name = name; self.otype = otype; self.source = []
        self.enabled = otype == -1 or (otype != 0 and DTYPE >= otype) if otype != -1 else True

class Macro:
    def __init__(self, tokens):
        self.name = tokens[1]; self.params = tokens[2:]; self.source = []
    def apply(self, target, tokens):
        values = []
        if len(self.params) > 1:
            for i in range(len(self.params) - 1): values.append(tokens[i + 1])
        lval = " ".join(tokens[len(self.params):])
        values.append(lval)
        for line in self.source:
            for j, p in enumerate(self.params): line = line.replace(p, values[j])
            toks = line.split()
            if toks and toks[0] in macros: macros[toks[0]].apply(target, toks)
            else: target.source.append(line)

macros = {}
opcodes = []
specials = []
inf = None
for line in open(LST):
    if line.startswith("#"): continue
    line = line.rstrip()
    if not line: continue
    if line[0] in " \t":
        if inf is None: continue
        toks = line.split()
        if toks[0] in macros: macros[toks[0]].apply(inf, toks)
        else: inf.source.append(line)
    else:
        toks = line.split()
        if toks[0] == "macro":
            inf = Macro(toks); macros[inf.name] = inf
        elif len(toks) in (2, 3):
            otype = name_to_type(toks[2]) if len(toks) >= 3 else -1
            inf = Special(toks[0], toks[1], otype); specials.append(inf)
        else:
            otype = name_to_type(toks[6]) if len(toks) >= 7 else -1
            if otype == -1 or (otype != 0):
                inf = Opcode(toks[0], toks[1], toks[2], toks[3], toks[4], toks[5], otype); opcodes.append(inf)
            else:
                inf = None

# ---------------- C -> C# ----------------
UINTVARS = r"m_TMP1|m_TMP2|m_PC|m_NPC|m_CCR|m_EXR|m_PIR|m_IR\[[^\]]+\]"

def balanced(s, i):
    # s[i] == '(' ; return index after matching ')'
    d = 0
    for j in range(i, len(s)):
        if s[j] == '(': d += 1
        elif s[j] == ')':
            d -= 1
            if d == 0: return j + 1
    raise Exception("unbalanced: " + s)

def split_top(s, ops):
    parts = []; d = 0; last = 0; i = 0; seps = []
    while i < len(s):
        c = s[i]
        if c in "([": d += 1
        elif c in ")]": d -= 1
        elif d == 0:
            for op in ops:
                if s.startswith(op, i):
                    parts.append(s[last:i]); seps.append(op); i += len(op); last = i; break
            else:
                i += 1; continue
            continue
        i += 1
    parts.append(s[last:])
    return parts, seps

def fully_wrapped(s):
    s = s.strip()
    return s.startswith("(") and balanced(s, 0) == len(s)

def conv_cond(e):
    e = e.strip()
    parts, seps = split_top(e, ["||", "&&"])
    out = []
    for p in parts:
        p = p.strip()
        if p.startswith("!") and not p.startswith("!="):
            inner = p[1:].strip()
            if fully_wrapped(inner): inner = inner[1:-1]
            out.append("!T(" + conv_cond(inner) + ")")
        elif fully_wrapped(p):
            out.append("T(" + conv_cond(p[1:-1]) + ")")
        else:
            out.append("T(" + p + ")")
    r = out[0]
    for s, o in zip(seps, out[1:]): r += " " + s + " " + o
    return r

def wrap_shifts(s):
    out = ""; i = 0
    while i < len(s):
        if (s.startswith("<<", i) or s.startswith(">>", i)) and not s.startswith("<<=", i) and not s.startswith(">>=", i):
            out += s[i:i+2]; i += 2
            while i < len(s) and s[i] == ' ': out += ' '; i += 1
            if s[i] == '(':
                j = balanced(s, i)
            else:
                j = i
                while j < len(s) and (s[j].isalnum() or s[j] in "_"): j += 1
                if j < len(s) and s[j] == '[':
                    j = s.index(']', j) + 1
                if j < len(s) and s[j] == '(':
                    j = balanced(s, j)
            out += "(int)(" + wrap_shifts(s[i:j]) + ")"
            i = j
        else:
            out += s[i]; i += 1
    return out

def conv_line(line):
    l = line
    if "debugger_" in l: return None
    l = l.replace("internal(", "Internal(")
    l = l.replace("h8_dtc_device::", "")
    # if / while / else if conditions
    m = re.match(r"^(\s*(?:\}\s*else\s+)?(?:if|while))\((.*)$", l)
    if m:
        head = m.group(1); rest = "(" + m.group(2)
        j = balanced(rest, 0)
        cond = rest[1:j-1]; tail = rest[j:]
        l = head + "(" + conv_cond(cond) + ")" + tail
    # unary minus on unsigned temporaries (divxs)
    l = re.sub(r"(?<![\w\)\]])-m_TMP([12])", r"(0u - m_TMP\1)", l)
    l = wrap_shifts(l)
    # compound assignment to uint members
    m = re.match(r"^(\s*)(" + UINTVARS + r")\s*(\+|-|\||&|\^|<<|>>)=\s*(.*);(.*)$", l)
    if m:
        l = "%s%s = (uint)(%s %s (%s));%s" % (m.group(1), m.group(2), m.group(2), m.group(3), m.group(4), m.group(5))
    else:
        m = re.match(r"^(\s*)(" + UINTVARS + r")\s*=\s*(.*);(.*)$", l)
        if m:
            l = "%s%s = (uint)(%s);%s" % (m.group(1), m.group(2), m.group(3), m.group(4))
        else:
            m = re.match(r"^(\s*)(int |)(q|r|m_taken_irq_vector)\s*=\s*(.*);(.*)$", l)
            if m:
                l = "%s%s%s = (int)(%s);%s" % (m.group(1), m.group(2), m.group(3), m.group(4), m.group(5))
    return l

def emit_body(src, f):
    for line in src:
        if "eat-all-cycles" in line:
            f.write("\t\t\tm_sleeping = true; return;\n"); continue
        c = conv_line(line)
        if c is None: continue
        if c.strip().startswith("while(!T(m_irq_vector))"):
            f.write("\t\tif(m_irq_vector == 0) { m_sleeping = true; return; }\n"); continue
        f.write("\t" + c + "\n")

# skip the sleep loop structure: handled by emitting if-return; remove the while's braces
def fix_sleep(op):
    out = []; skip = 0
    i = 0
    s = op.source
    while i < len(s):
        if "while(!m_irq_vector)" in s[i]:
            out.append("\tif(!m_irq_vector) {")
            out.append("\t\teat-all-cycles;")
            out.append("\t}")
            i += 3; continue
        out.append(s[i]); i += 1
    op.source = out

enabled = [o for o in opcodes if o.enabled]
for o in enabled:
    if o.name == "sleep": fix_sleep(o)

# decode table per first word
groups = {}
for idx, o in enumerate(enabled):
    v0 = o.val[0] << 8 | o.val[1]; m0 = o.mask[0] << 8 | o.mask[1]
    groups.setdefault((v0, m0), []).append(idx)

f = open(OUT, "w", encoding="utf-8", newline="\n")
f.write("// 이 파일은 MAME src/devices/cpu/h8/h8.lst (license:BSD-3-Clause, copyright-holders:Olivier Galibert)에서 genh8.py로 만든 것 — 손으로 고치지 말 것.\n")
f.write("// H8/300H (type h) 명령만. 사이클 세기는 MAME와 같다 (접근 2 · 내부 n+1).\n")
f.write("#pragma warning disable IDE1006, CS0162, CS0675\nnamespace AdlibComposer.Audio.Cpu;\n\npublic sealed partial class H8300H\n{\n")
names = []
for i, o in enumerate(enabled):
    fn = "op_%d_%s" % (i, o.fname())
    names.append(fn)
    f.write("\t// %s %s %s\n" % (o.name, o.am1, o.am2))
    f.write("\tprivate void %s()\n\t{\n\t\tunchecked {\n" % fn)
    emit_body(o.source, f)
    f.write("\t\t}\n\t}\n\n")

for sp in specials:
    if sp.name == "reset" or (sp.name == "irq" and sp.otype == 1):
        f.write("\tprivate void state_%s()\n\t{\n\t\tunchecked {\n" % sp.name)
        emit_body(sp.source, f)
        f.write("\t\t}\n\t}\n\n")

# opcode table
f.write("\tprivate static readonly OpInfo[] Ops =\n\t{\n")
for i, o in enumerate(enabled):
    words_v = [o.val[k] << 8 | o.val[k+1] for k in range(0, len(o.val), 2)]
    words_m = [o.mask[k] << 8 | o.mask[k+1] for k in range(0, len(o.mask), 2)]
    f.write("\t\tnew OpInfo(new ushort[] { %s }, new ushort[] { %s }, %d, \"%s\", \"%s\", \"%s\"),\n" % (
        ", ".join("0x%04x" % w for w in words_v), ", ".join("0x%04x" % w for w in words_m), o.skip, o.name, o.am1, o.am2))
f.write("\t};\n\n")
f.write("\tprivate void Dispatch(int i)\n\t{\n\t\tswitch (i)\n\t\t{\n")
for i, n in enumerate(names):
    f.write("\t\t\tcase %d: %s(); break;\n" % (i, n))
f.write("\t\t}\n\t}\n}\n")
f.close()
print("opcodes", len(enabled))
