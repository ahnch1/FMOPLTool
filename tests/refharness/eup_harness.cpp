// eupmini (modizer 판, libeupmini) 기준 프로그램: EUP 곡을 원본 그대로 돌려
//   - YM2612 쓰기 "뱅크 레지스터 값" (16진) 줄과 틱마다 "t 표본수" 줄 → 출력.txt
//   - PCM만 섞은 44,100Hz 스테레오 16bit (FM은 0) → 출력.pcm (넷째 인자가 있을 때)
// 쓰는 법: eupref 곡.eup 출력.txt 초 [출력.pcm]
// 읽기는 emscripten/Adapter.cpp의 loadFile과 같다 (같은 폴더의 FMB · PMB, 이름 대소문자는 곡 확장자를 따름).
#include <stdio.h>
#include <stdlib.h>
#include <string.h>
#include <string>
#include "eupplayer.hpp"
#include "eupplayer_townsEmulator.hpp"

struct pcm_struct eup_pcm;
extern FILE *eup_trace;
void eup_stub_init();

static unsigned char *readAll(const char *path, long *size)
{
	FILE *f = fopen(path, "rb");
	if (!f) return NULL;
	fseek(f, 0, SEEK_END);
	*size = ftell(f);
	fseek(f, 0, SEEK_SET);
	unsigned char *b = (unsigned char *)malloc(*size + 16);
	fread(b, 1, *size, f);
	fclose(f);
	return b;
}

static std::string nameAt(unsigned char *p)
{
	char n[9];
	memcpy(n, p, 8);
	n[8] = 0;
	for (int i = 7; i > 0; i--) { if (n[i] == ' ') n[i] = 0; else break; }
	return std::string(n);
}

int main(int argc, char **argv)
{
	if (argc < 4) { fprintf(stderr, "usage: eupref song.eup out.txt seconds [out.pcm]\n"); return 2; }
	long size;
	unsigned char *eup = readAll(argv[1], &size);
	if (!eup) { fprintf(stderr, "cannot read %s\n", argv[1]); return 1; }
	eup_trace = fopen(argv[2], "wb");
	FILE *pcmOut = argc > 4 ? fopen(argv[4], "wb") : NULL;
	double seconds = atof(argv[3]);
	eup_stub_init();

	std::string fn(argv[1]);
	size_t slash = fn.find_last_of("/\\");
	std::string dir = slash == std::string::npos ? "" : fn.substr(0, slash + 1);
	bool upper = fn.size() >= 3 && fn[fn.size() - 3] == 'E';

	EUP_TownsEmulator *dev = new EUP_TownsEmulator;
	EUPPlayer *pl = new EUPPlayer();
	dev->rate(streamAudioRate);
	pl->outputDevice(dev);
	memset(&eup_pcm, 0, sizeof(eup_pcm));
	eup_pcm.on = true;

	pl->tempo(eup[2048 + 5] + 30);
	for (int n = 0; n < 32; n++) pl->mapTrack_toChannel(n, eup[0x394 + n]);
	for (int n = 0; n < 6; n++) dev->assignFmDeviceToChannel(eup[0x6d4 + n], n);
	for (int n = 0; n < 8; n++) dev->assignPcmDeviceToChannel(eup[0x6da + n]);
	{
		unsigned char instrument[] = {
			' ', ' ', ' ', ' ', ' ', ' ', ' ', ' ',
			17, 33, 10, 17, 25, 10, 57, 0, 154, 152, 218, 216, 15, 12, 7, 12,
			0, 5, 3, 5, 38, 40, 70, 40, 20, 0xc0,
			0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
		};
		for (int n = 0; n < 128; n++) dev->setFmInstrumentParameter(n, instrument);
	}
	std::string fmb = nameAt(eup + 0x6e2), pmb = nameAt(eup + 0x6ea);
	if (fmb.size()) {
		long s1; unsigned char *b = readAll((dir + fmb + (upper ? ".FMB" : ".fmb")).c_str(), &s1);
		if (b) { for (int n = 0; n < (s1 - 8) / 48; n++) dev->setFmInstrumentParameter(n, b + 8 + 48 * n); }
		else fprintf(stderr, "FMB not found: %s\n", fmb.c_str());
	}
	if (pmb.size()) {
		long s1; unsigned char *b = readAll((dir + pmb + (upper ? ".PMB" : ".pmb")).c_str(), &s1);
		if (b) dev->setPcmInstrumentParameters(b, s1);   // 원본처럼 버퍼를 계속 가리킴 (풀지 않음)
		else fprintf(stderr, "PMB not found: %s\n", pmb.c_str());
	}
	pl->startPlaying(eup + 2048 + 6);

	long long total = 0, limit = (long long)(seconds * streamAudioRate);
	while (pl->isPlaying() && total < limit) {
		int before = eup_pcm.write_pos;
		pl->nextTick();
		int after = eup_pcm.write_pos;
		int n = after - before;
		if (n < 0) n += streamAudioBufferSamples;
		int16_t *buf = (int16_t *)eup_pcm.buffer;
		if (pcmOut) {
			for (int i = 0; i < n; i++) fwrite(&buf[(before + i) % streamAudioBufferSamples], 2, 1, pcmOut);
		}
		fprintf(eup_trace, "t %d\n", n / 2);
		total += n / 2;
	}
	fclose(eup_trace);
	if (pcmOut) fclose(pcmOut);
	return 0;
}
