// PPZ8 호출 기록 (C# Ppz8Recorder.Trace와 같은 형식) + 진짜 ppz8.c로 넘김.
#include "fmdriver/ppz8.h"
#include <stdio.h>
#include <stdlib.h>
#include <string.h>

extern FILE *out;
void ppz8_stub_init(void);
static void lg_play(struct ppz8 *p, uint8_t c, uint8_t v) { fprintf(out, "zp %x %x\n", c, v); ppz8_functbl.channel_play(p, c, v); }
static void lg_stop(struct ppz8 *p, uint8_t c) { fprintf(out, "zs %x\n", c); ppz8_functbl.channel_stop(p, c); }
static void lg_vol(struct ppz8 *p, uint8_t c, uint8_t v) { fprintf(out, "zv %x %x\n", c, v); ppz8_functbl.channel_volume(p, c, v); }
static void lg_freq(struct ppz8 *p, uint8_t c, uint32_t f) { fprintf(out, "zf %x %x\n", c, f); ppz8_functbl.channel_freq(p, c, f); }
static void lg_loop(struct ppz8 *p, uint8_t c, uint32_t s, uint32_t e) { fprintf(out, "zl %x %x %x\n", c, s, e); ppz8_functbl.channel_loopoffset(p, c, s, e); }
static void lg_pan(struct ppz8 *p, uint8_t c, uint8_t v) { fprintf(out, "zn %x %x\n", c, v); ppz8_functbl.channel_pan(p, c, v); }
static void lg_tvol(struct ppz8 *p, uint8_t v) { fprintf(out, "zt %x\n", v); ppz8_functbl.total_volume(p, v); }
static void lg_lvoice(struct ppz8 *p, uint8_t c, uint8_t v) { fprintf(out, "zo %x %x\n", c, v); ppz8_functbl.channel_loop_voice(p, c, v); }
static uint32_t lg_len(struct ppz8 *p, uint8_t v) { return ppz8_functbl.voice_length(p, v); }
static const struct ppz8_functbl ppz8_logtbl = { lg_play, lg_stop, lg_vol, lg_freq, lg_loop, lg_pan, lg_tvol, lg_lvoice, lg_len };

// 이름 대신 내용으로: "PZI"로 시작하면 PZI, 아니면 PVI (C# PmdFormat.Trace와 같음)
static bool ppz8_load_any(struct ppz8 *p, int bnum, const unsigned char *d, long n) {
  if (n >= 3 && !memcmp(d, "PZI", 3)) return ppz8_pzi_load(p, bnum, d, n, calloc(ppz8_pzi_decodebuf_samples(n) + 1, 2));
  return ppz8_pvi_load(p, bnum, d, n, calloc(ppz8_pvi_decodebuf_samples(n) + 1, 2));
}
