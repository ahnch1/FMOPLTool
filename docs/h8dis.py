# H8/300H disassembler (port of MAME h8d.cpp + h8make.py table). usage: h8dis.py table.hxx bin start end
# 표 만들기: py -3 -I _incoming/mame-master/src/devices/cpu/h8/h8make.py h8.lst d h h8hd.hxx
import sys, re
tab = []
for l in open(sys.argv[1]):
    m = re.match(r'\s*\{ (\d+), 0x(\w+), 0x(\w+), 0x(\w+), 0x(\w+), "([^"]+)", DASM_(\w+), DASM_(\w+), (\d+)', l)
    if m:
        tab.append((int(m[1]), int(m[2],16), int(m[3],16), int(m[4],16), int(m[5],16), m[6], m[7], m[8], int(m[9])))
d = open(sys.argv[2],'rb').read()
def r8(a): return d[a] if 0 <= a < len(d) else 0
def r16(a): return r8(a)<<8 | r8(a+1)
def r32(a): return r16(a)<<16 | r16(a+2)
def s8(v): return v-256 if v&0x80 else v
def s16(v): return v-65536 if v&0x8000 else v
R8=["r0h","r1h","r2h","r3h","r4h","r5h","r6h","r7h","r0l","r1l","r2l","r3l","r4l","r5l","r6l","r7l"]
R16=["r0","r1","r2","r3","r4","r5","r6","r7","e0","e1","e2","e3","e4","e5","e6","e7"]
R32=["er0","er1","er2","er3","er4","er5","er6","sp"]
def am(a, pc, op, slot, off):
    epc = pc+off
    if a=="r8l": return R8[op&15]
    if a=="r8h": return R8[(op>>4)&15]
    if a=="r8u": return R8[(op>>8)&15]
    if a=="r16l": return R16[op&15]
    if a=="r16h": return R16[(op>>4)&15]
    if a=="r32l": return R32[op&7]
    if a=="r32h": return R32[(op>>4)&7]
    if a=="r16ih": return "@"+R16[(op>>4)&7]
    if a=="r16ihh": return "@"+R16[(op>>20)&7]
    if a=="pr16h": return "@-"+R16[(op>>4)&7]
    if a=="r16ph": return "@"+R16[(op>>4)&7]+"+"
    if a=="r16d16h": return "@(%x,%s)"%(r16(epc-2),R16[(op>>4)&7])
    if a=="r32ih": return "@"+R32[(op>>4)&7]
    if a=="r32ihh": return "@"+R32[(op>>20)&7]
    if a=="pr32h": return "@-"+R32[(op>>4)&7]
    if a=="r32pl": return "@"+R32[op&7]+"+"
    if a=="r32ph": return "@"+R32[(op>>4)&7]+"+"
    if a=="r32d16h": return "@(%x,%s)"%(r16(epc-2),R32[(op>>4)&7])
    if a=="r32d32hh": return "@(%x,%s)"%(r32(epc-4),R32[(op>>20)&7])
    if a=="psp": return "@-sp"
    if a=="spp": return "@sp+"
    if a=="r32n2l": return "%s-%s"%(R32[op&6],R32[(op&6)+1])
    if a=="r32n3l": return "%s-%s"%(R32[op&4],R32[(op&4)+2])
    if a=="r32n4l": return "%s-%s"%(R32[op&4],R32[(op&4)+3])
    if a=="abs8": return "@%06x"%(0xffff00|r8(pc+1))
    if a=="abs16": return "@%06x"%(s16(r16(epc-4 if slot==2 else epc-2))&0xffffff)
    if a=="abs32": return "@%06x"%(r32(epc-6 if slot==3 else epc-4))
    if a=="abs8i": return "@%02x"%r8(pc+1)
    if a=="abs16e": return "%04x"%r16(pc+2)
    if a=="abs22e": return "%06x"%(r32(pc)&0x3fffff)
    if a=="abs24e": return "%06x"%(r32(pc)&0xffffff)
    if a=="rel8": return "%06x"%((pc+2+s8(r8(pc+1)))&0xffffff)
    if a=="rel16": return "%06x"%((pc+4+s16(r16(pc+2)))&0xffffff)
    if a=="one": return "#1"
    if a=="two": return "#2"
    if a=="four": return "#4"
    if a=="imm2": return "#%x"%((op>>4)&3)
    if a=="imm3": return "#%x"%((op>>4)&7)
    if a=="imm6l": return "#%x"%(op&0x3f)
    if a=="imm8": return "#%02x"%r8(epc-1)
    if a=="imm16": return "#%04x"%r16(pc+2)
    if a=="imm32": return "#%08x"%r32(pc+2)
    return a
def dis(pc):
    slot=[r16(pc), r32(pc), r16(pc)<<16|r16(pc+4), r16(pc)<<16|r16(pc+6), r32(pc+2)]
    for (sl,val,mask,v0,m0,name,a1,a2,size) in tab:
        if (slot[sl]&mask)==val and (slot[0]&m0)==v0:
            s = name
            if a1!="none":
                s = "%-8s"%name + am(a1,pc,slot[sl],sl,size)
                if a2!="none": s += ", "+am(a2,pc,slot[sl],sl,size)
            return s, size
    return "illegal", 2
if __name__=="__main__":
    a=int(sys.argv[3],16); e=int(sys.argv[4],16)
    while a<e:
        s,n=dis(a)
        print("%06x  %-24s %s"%(a, " ".join("%02x"%r8(a+i) for i in range(n)), s))
        a+=n
