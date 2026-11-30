// PMDWin (pmdmini) 기준 프로그램용: P86DRV · PPSDRV 호출을 글로 적는 감싸개.
// pmdwin.h보다 먼저 -include (/FI) 되어, 원본 헤더로 클래스를 정의한 뒤 이름을 감싸개로 바꾼다.
// 원본 소스는 그대로 (pmdwin.cpp 안 p86drv.Play() 등이 이 감싸개를 부름).
#ifndef PMDWIN_LOG_H
#define PMDWIN_LOG_H

#ifdef WINDOWS
# include <windows.h>
# include <process.h>
# include <mbstring.h>
#endif
#include <stdio.h>
#include "compat.h"
#include "p86drv.h"
#include "ppsdrv.h"

extern FILE *g_log;

class P86LOG : public P86DRV
{
public:
	bool Stop(void) { if (g_log) fprintf(g_log, "ps\n"); return P86DRV::Stop(); }
	bool Play(void) { if (g_log) fprintf(g_log, "pk\n"); return P86DRV::Play(); }
	bool Keyoff(void) { if (g_log) fprintf(g_log, "pf\n"); return P86DRV::Keyoff(); }
	bool SetVol(int v) { if (g_log) fprintf(g_log, "pv %x\n", v); return P86DRV::SetVol(v); }
	bool SetOntei(int r, uint o) { if (g_log) fprintf(g_log, "po %x %x\n", r, o); return P86DRV::SetOntei(r, o); }
	bool SetPan(int f, int d) { if (g_log) fprintf(g_log, "pp %x %x\n", f, d); return P86DRV::SetPan(f, d); }
	bool SetNeiro(int n) { if (g_log) fprintf(g_log, "pn %x\n", n); return P86DRV::SetNeiro(n); }
	bool SetLoop(int a, int b, int c, bool adpcm) { if (g_log) fprintf(g_log, "pl %x %x %x %x\n", a & 0xffff, b & 0xffff, c & 0xffff, adpcm ? 1 : 0); return P86DRV::SetLoop(a, b, c, adpcm); }
};

class PPSLOG : public PPSDRV
{
public:
	bool Stop(void) { if (g_log) fprintf(g_log, "ss\n"); return PPSDRV::Stop(); }
	bool Play(int num, int shift, int volshift) { if (g_log) fprintf(g_log, "sp %x %x %x\n", num, shift & 0xff, volshift & 0xff); return PPSDRV::Play(num, shift, volshift); }
	bool SetParam(int p, bool d) { if (g_log) fprintf(g_log, "sa %x %x\n", p, d ? 1 : 0); return PPSDRV::SetParam(p, d); }
};

#define P86DRV P86LOG
#define PPSDRV PPSLOG

#endif
