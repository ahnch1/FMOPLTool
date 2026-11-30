// PMDWin (pmdmini-master, C60) 기준 프로그램 — PMD86 (P86) · PPS 경로 대조용.
// pmdwin.cpp의 getpcmdata와 같은 차례로 타이머를 돌리되 소리는 만들지 않고, 타이머 B 처리마다 "i", P86 · PPS 호출을 글로 (pmdwin_log.h).
// pmdwinref.exe 곡.M 출력.txt 초 [pps]   — pps를 주면 setppsuse(true)
// pmdwinref.exe --mix86 묶음.P86 출력.txt  — 정한 차례의 P86 호출 → 44,100Hz 3초 (p86drv.cpp Mix)
// pmdwinref.exe --mixpps 묶음.PPS 출력.txt  — 정한 차례의 PPS 호출 → 44,100Hz 2초 (ppsdrv.cpp Mix)
// pmdwinref.exe --render 곡.M 출력.raw 초 [mask]  — getpcmdata 전체 출력 (44,100Hz 스테레오 16bit). mask=1이면 PCM 파트(J) 가림
#include <stdio.h>
#include <stdlib.h>
#include <string.h>
#include <direct.h>
#include "pmdwin.h"

FILE *g_log = NULL;

static void chdir_to(char *path, char **base)
{
	char *s = strrchr(path, '\\'), *s2 = strrchr(path, '/');
	if (s2 > s) s = s2;
	if (s) { *s = 0; _chdir(path); *base = s + 1; } else *base = path;
}

static int mix86(const char *bank, const char *out)
{
	static P86DRV p;
	p.Init(44100, false);
	if (p.Load((char *)bank) != _P86DRV_OK) { fprintf(stderr, "load failed\n"); return 1; }
	FILE *f = fopen(out, "w");
	static Sample buf[44100 * 3 * 2];
	memset(buf, 0, sizeof(buf));
	int pos = 0;
	auto run = [&](int n) { p.Mix(buf + pos * 2, n); pos += n; };
	// 1: 음색 0, 가운데, 음량 12, o4c, 0.5초
	p.SetNeiro(0); p.SetPan(3, 0); p.SetVol(12); p.SetOntei(4, 0x4AADC & 0x1fffff); p.Play(); run(22050);
	// 2: 음색 1, 왼쪽 치우침, 되풀이, o5g, 0.5초 뒤 keyoff 0.25초
	p.SetNeiro(1); p.SetPan(1, 64); p.SetLoop(100, -50, 0x8000 - 0x10000, false); p.SetVol(15); p.SetOntei(5, 0x10000); p.Play(); run(22050);
	p.Keyoff(); run(11025);
	// 3: 음색 2, 오른쪽 역상, 되풀이 + 릴리스, o3c, 0.5초 + keyoff 0.5초
	p.SetNeiro(2); p.SetPan(2 | 4, 100); p.SetLoop(-200, 0, 300, false); p.SetVol(9); p.SetOntei(3, 0xAADC); p.Play(); run(22050);
	p.Keyoff(); run(22050);
	// 4: 음색 0, 역상 가운데, ADPCM 단위 되풀이, 높은 음, 나머지
	p.SetNeiro(0); p.SetPan(7, 0); p.SetLoop(2, -1, 0x8000 - 0x10000, true); p.SetVol(5); p.SetOntei(7, 0x1C000); p.Play(); run(44100 * 3 - pos);
	for (int i = 0; i < 44100 * 3; i++) fprintf(f, "%d %d\n", buf[i * 2], buf[i * 2 + 1]);
	fclose(f);
	return 0;
}

// 정한 차례의 PPS 호출 → 44,100Hz 2초 (ppsdrv.cpp Mix). 둘째 소리 겹침 · 음정 · 음량 · 멈춤 · 반 속도.
static int mixpps(const char *bank, const char *out)
{
	static PPSDRV p;
	p.Init(44100, false);
	p.SetVolume(0);
	if (p.Load((char *)bank) != _PPSDRV_OK) { fprintf(stderr, "load failed\n"); return 1; }
	FILE *f = fopen(out, "w");
	static Sample buf[44100 * 2 * 2];
	memset(buf, 0, sizeof(buf));
	int pos = 0;
	auto run = [&](int n) { p.Mix(buf + pos * 2, n); pos += n; };
	p.Play(0, 0, 0); run(8000);
	p.Play(1, 10, 3); run(3000);
	p.Play(2, -20, 0); run(9000);
	p.Stop(); run(2000);
	p.Play(3, 40, 6); run(6000);
	p.SetParam(1, true); p.Play(0, -5, 2); run(8000);
	p.SetParam(1, false); p.Play(1, 0, 0); p.Play(1, 0, 0); run(44100 * 2 - pos);
	for (int i = 0; i < 44100 * 2; i++) fprintf(f, "%d %d\n", buf[i * 2], buf[i * 2 + 1]);
	fclose(f);
	return 0;
}

int main(int argc, char **argv)
{
	if (argc >= 4 && strcmp(argv[1], "--mixpps") == 0) return mixpps(argv[2], argv[3]);
	if (argc >= 4 && strcmp(argv[1], "--mix86") == 0) return mix86(argv[2], argv[3]);
	bool render = argc >= 5 && strcmp(argv[1], "--render") == 0;
	if (render) { argv++; argc--; }
	if (argc < 4) { fprintf(stderr, "usage: pmdwinref song.M out.txt seconds [pps]\n"); return 1; }
	char song[1024]; strcpy(song, argv[1]);
	double seconds = atof(argv[3]);
	char outpath[1024]; _fullpath(outpath, argv[2], sizeof(outpath));
	char *base;
	chdir_to(song, &base);
	static PMDWIN pmd;
	if (!pmd.init((char *)"./")) { fprintf(stderr, "init failed\n"); return 1; }
	pmd.setpcmrate(SOUND_44K);
	if (argc >= 5 && strcmp(argv[4], "pps") == 0) pmd.setppsuse(true);
	// music_load는 곡 경로의 폴더를 PCM 찾는 곳으로 쓴다 — 이름만 주면 "/" + 이름 (뿌리)을 찾으므로 "./"를 붙임
	char rel[1100]; sprintf(rel, "./%s", base);
	int r = pmd.music_load(rel);
	if (r != PMDWIN_OK && r != WARNING_PPC_ALREADY_LOAD && r != WARNING_P86_ALREADY_LOAD && r != WARNING_PPS_ALREADY_LOAD) fprintf(stderr, "music_load = %d (continue)\n", r);
	if (r == ERR_WRONG_MUSIC_FILE || r == ERR_OPEN_MUSIC_FILE) return 2;
	if (argc >= 6) { int r2 = pmd.p86_load(argv[5]); if (r2 != PMDWIN_OK && r2 != WARNING_P86_ALREADY_LOAD) fprintf(stderr, "p86_load = %d\n", r2); }   // 메모에 PCM 이름이 없는 곡 (hoot가 따로 줌)
	if (render)
	{
		FILE *o = fopen(outpath, "wb");
		pmd.music_start();
		if (argc >= 5 && strcmp(argv[4], "1") == 0) pmd.maskon(9);   // ADPCM 파트 (J)
		static short b[4410 * 2];
		for (int n = 0; n < (int)(seconds * 10); n++) { pmd.getpcmdata(b, 4410); fwrite(b, 4, 4410, o); }
		fclose(o);
		return 0;
	}
	g_log = fopen(outpath, "w");
	fprintf(g_log, "use_p86 %d pps %d\n", pmd.open_work.use_p86 ? 1 : 0, pmd.pmdwork.ppsdrv_flag ? 1 : 0);
	pmd.music_start();
	double us_total = 0;
	while (us_total < seconds * 1e6)
	{
		if (pmd.opna.ReadStatus() & 0x01) pmd.TimerA_main();
		if (pmd.opna.ReadStatus() & 0x02) { fprintf(g_log, "i\n"); pmd.TimerB_main(); }
		pmd.opna.SetReg(0x27, pmd.open_work.ch3mode | 0x30);
		int us = pmd.opna.GetNextEvent();
		pmd.opna.Count(us);
		us_total += us;
		if (pmd.getloopcount() >= 2) break;
	}
	fclose(g_log);
	return 0;
}
