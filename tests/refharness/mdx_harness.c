// mdxplay (modizer libs/mdxplay, Daisuke Nagano, GPL 2.0) 기준 프로그램: 원본 소스는 그대로, 둘레만.
// 쓰기: mdxref 곡.mdx 출력.txt 초 [출력.pcm]
//  - 틱마다 (그 틱의 쓰기 뒤) "t 템포 표본위치" — 표본위치 = 그 틱 처리 때까지 만든 표본 수 (원본 시간 격자: 1ms = 44표본)
//  - YM2151 쓰기 "w 레지스터 값" (16진), PCM8 부름 "pn 채널 음색번호" · "pf 채널" · "pv 채널 음량" · "pp 팬" · "pr 채널 속도"
//  - 출력.pcm = PCM8만 섞은 44,100Hz 스테레오 16bit (FM 칩은 0을 냄)
// 원본 mdx_parse_mml_ym2151 (동기 판)과 같은 차례: 틱 → st += 1000×1024×(256−템포)/4000 µs → st > et 동안 do_pcm8 (1ms씩).
// 처음 st = et (원본은 gettimeofday 두 번 — 몇 µs 차이). 되풀이 끝 페이드는 끔 (max_infinite_loops = 0).
#include <stdio.h>
#include <stdlib.h>
#include <string.h>
#include <fcntl.h>
#include "mdx.h"
#include "pcm8.h"
#include "mdx_ym2151.h"
#include "ModizerConstants.h"
#include "ModizerVoicesData.h"

int64_t generic_mute_mask = 0;
signed char *m_voice_buff[SOUND_MAXVOICES_BUFFER_FX];
int64_t m_voice_current_ptr[SOUND_MAXVOICES_BUFFER_FX];
unsigned int vgm_last_vol[SOUND_MAXVOICES_BUFFER_FX];
unsigned int vgm_last_note[SOUND_MAXVOICES_BUFFER_FX];
unsigned char vgm_last_instr[SOUND_MAXVOICES_BUFFER_FX];
int MDXshoudlReset = 0;
float decode_pos_ms = 0;
int seek_needed = -1;
int PLAYBACK_FREQ = 44100;

static FILE *trace = NULL;
static FILE *pcmout = NULL;
static PDX_DATA *gpdx = NULL;
static long samples = 0;

// ---- 인스턴스 (원본 mdxmain.c와 같음)
extern void *_mdxmml_ym2151_initialize(void);
extern void *_mdx2151_initialize(void);
extern void *_pcm8_initialize(void);
static void *self_mdx2151, *self_mdxmml_ym2151, *self_pcm8;
void *_get_mdx2151(void) { return self_mdx2151; }
void *_get_mdxmml_ym2151(void) { return self_mdxmml_ym2151; }
void *_get_pcm8(void) { return self_pcm8; }
void *_get_ym2151_c(void) { return NULL; }

// ---- YM2151 자리 (쓰기 기록, 소리 0)
#ifndef MDX_REAL_OPM   // 진짜 칩 판 (-DMDX_REAL_OPM + mdx_ym2151.c): FM×750/1024가 섞인 출력 — 크기 비교용, 쓰기 기록 없음
static int dummy_chip;
void *YM2151Init(int index, int clock, int rate) { return &dummy_chip; }
void YM2151Shutdown(void *chip) {}
void YM2151ResetChip(void *chip) {}
void YM2151WriteReg(void *chip, int r, int v) { if (trace) fprintf(trace, "w %x %x\n", r & 0xff, v & 0xff); }
void YM2151UpdateOne(void *chip, SAMP **buffers, int length)
{
	for (int i = 0; i < length; i++) { buffers[0][i] = 0; buffers[1][i] = 0; }
}
#endif

// ---- freeverb 자리 (원본 mdx_load가 켬 — 여기서는 끔), 출력
void *create_freeverb(void) { return NULL; }
void delete_freeverb(void *self) {}
void setparams_freeverb(void *self, int srate, float predelay, float room, float damp, float width, float dry, float wet) {}
void process_freeverb(void *self, unsigned char *data, int len) {}
void mdx_update(unsigned char *data, int len, int end_reached) { if (pcmout) fwrite(data, 1, len, pcmout); }
void error_end(char *msg) { fprintf(stderr, "error: %s\n", msg); exit(1); }

// ---- PCM8 부름 기록 (pcm8.c는 real_ 이름으로 빌드)
extern int real_pcm8_note_on(int, int *, int, int *, int);
extern int real_pcm8_note_off(int);
extern int real_pcm8_set_volume(int, int);
extern int real_pcm8_set_pan(int);
extern int real_pcm8_set_pcm_freq(int, int);
extern int real_pcm8_set_master_volume(int);
static int tone_of(int *p)
{
	if (!gpdx || !p) return -1;
	for (int i = 0; i < MDX_MAX_PDX_TONE_NUMBER * MDX_MAX_PDX_BANK_NUMBER; i++) if (gpdx->tone[i].data == p) return i;
	return -1;
}
int pcm8_note_on(int ch, int *ptr, int size, int *orig, int osize) { if (trace) fprintf(trace, "pn %d %d\n", ch, tone_of(ptr)); return real_pcm8_note_on(ch, ptr, size, orig, osize); }
int pcm8_note_off(int ch) { if (trace) fprintf(trace, "pf %d\n", ch); return real_pcm8_note_off(ch); }
int pcm8_set_volume(int ch, int v) { if (trace) fprintf(trace, "pv %d %d\n", ch, v); return real_pcm8_set_volume(ch, v); }
int pcm8_set_pan(int v) { if (trace) fprintf(trace, "pp %d\n", v); return real_pcm8_set_pan(v); }
static int last_master = 128;   // pcm8_init 값 — 매 틱 부르므로 바뀔 때만 적음
int pcm8_set_master_volume(int v) { if (trace && v != last_master) { fprintf(trace, "pm %d\n", v); last_master = v; } return real_pcm8_set_master_volume(v); }
int pcm8_set_pcm_freq(int ch, int hz) { if (trace) fprintf(trace, "pr %d %d\n", ch, hz); return real_pcm8_set_pcm_freq(ch, hz); }

static unsigned char *load(const char *path, long *len)
{
	FILE *f = fopen(path, "rb");
	if (!f) return NULL;
	fseek(f, 0, SEEK_END); *len = ftell(f); fseek(f, 0, SEEK_SET);
	unsigned char *b = malloc(*len + 16);
	memset(b, 0, *len + 16);
	fread(b, 1, *len, f);
	fclose(f);
	return b;
}

// 출력.pcm 따로 (mdx_update는 원본 버퍼 크기 단위라 끝에서 모자람 → 직접 적지 않고 원본대로 둔다)
extern void do_pcm8(int flush_for_end);

int main(int argc, char **argv)
{
	if (argc < 4) { fprintf(stderr, "mdxref song.mdx out.txt seconds [out.pcm] [pdx]\n"); return 2; }
	_fmode = _O_BINARY;   // 원본 mdxfile.c가 fopen "r" — 윈도에서는 0x1A (제목 끝)에서 읽기가 멈추므로 바이너리로
	double seconds = atof(argv[3]);
	trace = fopen(argv[2], "wb");
	if (argc > 4 && strcmp(argv[4], "-") != 0) pcmout = fopen(argv[4], "wb");

	for (int i = 0; i < SOUND_MAXVOICES_BUFFER_FX; i++) m_voice_buff[i] = (signed char *)calloc(SOUND_BUFFER_SIZE_SAMPLE * 2 * 4, 1);
	self_mdx2151 = _mdx2151_initialize();
	self_mdxmml_ym2151 = _mdxmml_ym2151_initialize();
	self_pcm8 = _pcm8_initialize();

	MDX_DATA *mdx = mdx_open_mdx(argv[1]);
	if (!mdx) { fprintf(stderr, "open failed\n"); return 1; }
	mdx->is_use_pcm8 = FLAG_TRUE;
	mdx->is_use_fm = FLAG_TRUE;
	mdx->is_use_opl3 = FLAG_FALSE;
	mdx->is_use_ym2151 = FLAG_TRUE;
	mdx->is_use_fm_voice = FLAG_TRUE;
	mdx->master_volume = 127;
	mdx->fm_volume = 127;
	mdx->pcm_volume = 127;
	mdx->max_infinite_loops = 0;
	mdx->fade_out_speed = 5;
	mdx->is_use_fragment = FLAG_TRUE;
	mdx->is_use_reverb = FLAG_FALSE;
	if (mdx_get_voice_parameter(mdx) != 0) { fprintf(stderr, "voice failed\n"); return 1; }

	// PDX: 인수로 주거나 없음 (원본 _get_pdx 경로 찾기는 쓰지 않음)
	if (argc > 5) {
		long n = 0;
		unsigned char *b = load(argv[5], &n);
		if (b) { gpdx = mdx_open_pdx(b, n); mdx->pdx_enable = FLAG_TRUE; }
		else mdx->haspdx = FLAG_FALSE;
	} else mdx->haspdx = FLAG_FALSE;

	void *self = mdx_parse_mml_ym2151_async_initialize(mdx, gpdx);
	if (!self) { fprintf(stderr, "init failed\n"); return 1; }
	long long st = 0, et = 0;
	long limit = (long)(seconds * 44100);
	while (samples < limit) {
		if (!mdx_parse_mml_ym2151_async(self)) break;
		fprintf(trace, "t %d %ld\n", mdx->tempo, samples);
		st += 1000 * 1024 * (256 - mdx->tempo) / 4000;
		while (st > et) {
			do_pcm8(0);
			samples += 44;
			et += 1000;
		}
	}
	fclose(trace);
	if (pcmout) fclose(pcmout);
	return 0;
}
