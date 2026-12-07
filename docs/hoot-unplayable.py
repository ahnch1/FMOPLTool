# -*- coding: utf-8 -*-
"""hoot_all (xml_all/*.xml) 항목 중 재생 형식이 없는 것 세기 — HootArchive.Playable 규칙을 C# 소스에서 그대로 읽는다.

  py -3 -I docs/hoot-unplayable.py              (저장소 맨 위에서)
  py -3 -I docs/hoot-unplayable.py <Hootarchive 폴더> <HootArchive.cs>

출력: 폴더별 재생 가능 / 전체, 그리고 재생 안 되는 (폴더, 드라이버, 형식)별 개수 · 항목 이름.
"재생 가능" = 형식이 있다는 뜻일 뿐, 소리가 나는지는 --hoot*survey로 따로 본다.
"""
import os, re, sys, collections

sys.stdout.reconfigure(encoding="utf-8")
HERE = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
ROOT = sys.argv[1] if len(sys.argv) > 1 else os.path.join(HERE, "_incoming", "Hootarchive")
CS = sys.argv[2] if len(sys.argv) > 2 else os.path.join(HERE, "src", "AdlibComposer.Formats", "HootArchive.cs")

src = open(CS, encoding="utf-8").read()
body = src[src.index("public static bool Playable("):src.index("public static bool MidiPlayable")]
rules = {}
only = collections.defaultdict(set)   # (d == "X" && t == "Y") · (d == "X" && (t == "Y" || ...)) = 그 드라이버만 (v2.5.26~)
for m in re.finditer(r'((?:case\s+"[^"]+":\s*)+)return(.*?);', body, re.S):
    expr = m.group(2)
    for dm in re.finditer(r'\(d == "([^"]+)" && (\([^()]*\)|t == "[^"]+")\)', expr):
        only[dm.group(1)] |= set(re.findall(r't == "([^"]+)"', dm.group(2)))
    expr = re.sub(r'\(d == "([^"]+)" && (\([^()]*\)|t == "[^"]+")\)', '', expr)
    types = set(re.findall(r't == "([^"]+)"', expr))
    for d in re.findall(r'"([^"]+)"', m.group(1)):
        rules[d] = set(types)
for d, ts in only.items():
    rules.setdefault(d, set()).update(ts)
# HootArchive.PsgBoard = { "드라이버/형식", ... } (v2.5.21~)
# HootArchive.WsgMain도 같은 꼴 (v2.5.23~)
for mp in re.finditer(r'(?:PsgBoard|WsgMain) = new HashSet<string>\s*\{(.*?)\}', src, re.S):
    for k in re.findall(r'"([^"/]+)/([^"]+)"', mp.group(1)):
        rules.setdefault(k[0], set()).add(k[1])
mb = src[src.index("public static bool MidiPlayable"):src.index("public static bool IsPc98Generic")]
midi = set(re.findall(r'd == "([^"]+)"', mb)) | {"pc98vx", "pc98", "pc88va"}

data = {}
for d in os.listdir(ROOT):
    p = os.path.join(ROOT, d)
    if os.path.isdir(p) and not d.startswith("xml"):
        for f in os.listdir(p):
            if f.lower().endswith(".zip"):
                data[f[:-4].lower()] = d

res, ok, names = collections.Counter(), collections.Counter(), collections.defaultdict(list)
xml_dir = os.path.join(ROOT, "xml_all")
for f in sorted(os.listdir(xml_dir)):
    if not f.endswith(".xml"):
        continue
    t = re.sub(r"<!--.*?-->", "", open(os.path.join(xml_dir, f), encoding="cp932", errors="replace").read(), flags=re.S)
    for g in re.findall(r"<game>(.*?)</game>", t, re.S):
        dm = re.search(r'<driver\s+type\s*=\s*"([^"]*)"\s*>([^<]*)</driver>', g)
        typ, drv = (dm.group(1).strip().lower(), dm.group(2).strip().lower()) if dm else ("?", "?")
        mo = "midiout" in g
        a = re.search(r'archive\s*=\s*"([^"]*)"', g)
        fold = data.get(a.group(1).split(",")[0].strip().lower() if a else "", "?")
        n = re.search(r"<name>(.*?)</name>", g, re.S).group(1).strip()
        play = (drv in midi) if mo else (typ in rules.get(drv, set()))
        key = (fold, drv, typ + (" [midi]" if mo else ""))
        res[key] += 1
        if play:
            ok[fold] += 1
        else:
            names[key].append(n)

tot = collections.Counter()
for k, v in res.items():
    tot[k[0]] += v
print("== 폴더: 재생 가능 / 전체 ==")
for fd in sorted(tot):
    print(f"  {fd:8s} {ok[fd]:5d} / {tot[fd]:5d}  안 됨 {tot[fd] - ok[fd]}")
print(f"  합계     {sum(ok.values()):5d} / {sum(tot.values()):5d}  안 됨 {sum(tot.values()) - sum(ok.values())}")
print("\n== 안 됨 (폴더, 드라이버, 형식): 개수 ==")
for k in sorted(names, key=lambda k: (k[0], -len(names[k]), k[1], k[2])):
    print(f"  {k[0]:7s} {k[1]:14s} {k[2]:22s} {len(names[k]):4d}  " + " / ".join(names[k][:6]))
