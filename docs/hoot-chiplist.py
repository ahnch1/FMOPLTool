# 사용: py -3 -I docs/hoot-unplayable.py > unplay.txt; py -3 -I docs/hoot-chiplist.py unplay.txt _incoming/Hootarchive YM2203
# 재생 안 되는 hoot 항목 중 이름에 YM2151이 든 것: 드라이버 / 형식 / archive / rom 종류 / 옵션 / 이름
import os, re, sys, collections
sys.stdout.reconfigure(encoding="utf-8")
unplay, hoot = sys.argv[1], sys.argv[2]
key = sys.argv[3] if len(sys.argv) > 3 else "YM2151"
want = set()
for line in open(unplay, encoding="utf-8"):
    m = re.match(r"^  (\w+)\s+(\S+)\s+(\S+)\s+(\d+)\s+\[", line)
    if m:
        want.add((m.group(2), m.group(3)))
xd = os.path.join(hoot, "xml_all")
rows = []
for f in os.listdir(xd):
    if not f.endswith(".xml"):
        continue
    t = re.sub(r"<!--.*?-->", "", open(os.path.join(xd, f), encoding="cp932", errors="replace").read(), flags=re.S)
    for g in re.findall(r"<game>(.*?)</game>", t, re.S):
        d = re.search(r'<driver type="([^"]*)">([^<]*)</driver>', g)
        if not d or (d.group(2).strip(), d.group(1)) not in want:
            continue
        n = re.search(r"<name>(.*?)</name>", g, re.S).group(1).strip()
        if key.lower() not in n.lower():
            continue
        a = re.search(r'<romlist[^>]*archive="([^"]*)"', g)
        roms = collections.Counter(re.findall(r'<rom type="([^"]*)"', g))
        opts = re.findall(r'<option name="([^"]*)" value="([^"]*)"', g)
        titles = len(re.findall(r"<title ", g))
        rows.append((d.group(2).strip(), d.group(1), a.group(1) if a else "", dict(roms), opts, titles, n))
for r in sorted(rows, key=lambda r: (r[0], r[1], r[2], r[6])):
    print(f"{r[0]:12} {r[1]:12} {r[2]:12} roms={r[3]} opts={r[4]} titles={r[5]}  {r[6]}")
print(len(rows))
