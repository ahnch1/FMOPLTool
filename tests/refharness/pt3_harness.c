// libpt3 pt3player.c (modizer libs/libpt3) 기준 프로그램: 원본 소스는 그대로.
// 쓰기: pt3ref 곡.pt3 출력.txt 프레임수
//  - 프레임마다 칩마다 "f 칩 [*] r0 … r13" (16진, * = func_play_tick이 1 = 되돌아감)
//  - 칩 수 = func_setup_music의 값 (02TS · 03TS 꼬리). 꼬리가 없고 곡 머리 98번째가 공백이 아니면 (곡 안 터보사운드) 둘째 칩도:
//    원본이 PlConsts[1]에 복사해 두지만 칩 수에 넣지 않으므로 func_restart_music(1)로 세워 같이 돌린다.
#include <stdio.h>
#include <stdlib.h>
#include <string.h>
#include <stdint.h>
#include "pt3player.h"

int main(int argc, char **argv)
{
	if (argc < 4) { fprintf(stderr, "pt3ref song.pt3 out.txt frames\n"); return 2; }
	FILE *f = fopen(argv[1], "rb");
	if (!f) return 1;
	fseek(f, 0, SEEK_END); long n = ftell(f); fseek(f, 0, SEEK_SET);
	uint8_t *buf = calloc(1, n + 64);
	fread(buf, 1, n, f); fclose(f);
	int frames = atoi(argv[3]);
	int chips = func_setup_music(buf, (int)n, 0, 0);
	if (chips <= 0) { fprintf(stderr, "setup failed\n"); return 1; }
	if (chips == 1 && buf[98] != 0x20) { func_restart_music(1); chips = 2; }
	FILE *o = fopen(argv[2], "wb");
	uint8_t r[14];
	for (int fr = 0; fr < frames; fr++)
		for (int c = 0; c < chips; c++) {
			int end = func_play_tick(c);
			func_getregs(r, c);
			fprintf(o, "%d %d%s", fr, c, end ? " *" : "");
			for (int i = 0; i < 14; i++) fprintf(o, " %02x", r[i]);
			fprintf(o, "\n");
		}
	fclose(o);
	return 0;
}
