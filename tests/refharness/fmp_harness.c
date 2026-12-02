#include "fmdriver/fmdriver_fmp.h"
#include <stdio.h>
#include <stdlib.h>
#include <string.h>

FILE *out;
#include "ppz8_log.h"
static unsigned regs[0x200];
static unsigned timera, timerb, timerb_cnt, status;
static int ta_load, ta_en, tb_load, tb_en;

static void wr(struct fmdriver_work *w, unsigned a, unsigned d) {
  (void)w; a &= 0x1ff; d &= 0xff; regs[a] = d;
  fprintf(out, "%x %x\n", a, d);
  switch (a) {
  case 0x24: timera = (timera & ~0xffu) | d; break;
  case 0x25: timera = (timera & 0xff) | ((d & 3) << 8); break;
  case 0x26: timerb = d; timerb_cnt = timerb << 4; break;
  case 0x27:
    ta_load = d & 1; ta_en = d & 4; tb_load = d & 2; tb_en = d & 8;
    if (d & 0x10) status &= ~1u;
    if (d & 0x20) status &= ~2u;
    break;
  }
}
static unsigned rd(struct fmdriver_work *w, unsigned a) { (void)w; return regs[a & 0x1ff]; }
static uint8_t st(struct fmdriver_work *w, bool a1) { (void)w; uint8_t s = status; if (!a1) s &= 0x83; return s; }

static struct fmdriver_work work;
static struct driver_fmp fmp;
static struct ppz8 ppz;

static void advance(unsigned samples) {
  while (samples) {
    unsigned gen = samples;
    if (tb_en && tb_load) { unsigned t = (1u << 12) - timerb_cnt; if (t < gen) gen = t; }
    if (ta_en && ta_load) { unsigned t = (1u << 10) - timera; if (t < gen) gen = t; }
    samples -= gen;
    if (ta_load) {
      timera = (timera + gen) & 1023;
      if (!timera && ta_en && !(status & 1)) { status |= 1; fprintf(out, "i\n"); work.driver_opna_interrupt(&work); }
    }
    if (tb_load) {
      timerb_cnt = (timerb_cnt + gen) & 4095;
      if (!timerb_cnt && tb_en && !(status & 2)) { status |= 2; fprintf(out, "i\n"); work.driver_opna_interrupt(&work); }
    }
  }
}

static unsigned char *readall(const char *p, long *n) {
  FILE *f = fopen(p, "rb"); if (!f) return 0;
  fseek(f, 0, SEEK_END); *n = ftell(f); fseek(f, 0, SEEK_SET);
  unsigned char *b = malloc(*n + 16); fread(b, 1, *n, f); fclose(f); return b;
}

int main(int argc, char **argv) {
  if (argc < 4) { fprintf(stderr, "harness song out seconds [pvi|-] [ppz-pvi|+]\n"); return 1; }
  long n; unsigned char *data = readall(argv[1], &n);
  if (!data) return 2;
  out = fopen(argv[2], "w");
  double secs = atof(argv[3]);
  work.opna_writereg = wr; work.opna_readreg = rd; work.opna_status = st; work.ppz8_functbl = 0;
  // 다섯째 인자가 있으면 PPZ8을 붙이고 호출을 "z…" 줄로 기록 ("+" = 묶음 없이, 아니면 PVI 파일을 PPZ8 묶음 0으로)
  if (argc > 5) { ppz8_stub_init(); ppz8_init(&ppz, 55467, 0xa000); work.ppz8 = &ppz; work.ppz8_functbl = &ppz8_logtbl; }
  if (!fmp_load(&fmp, data, (uint16_t)n)) { fprintf(out, "load failed\n"); return 3; }
  fmp_init(&work, &fmp);
  if (argc > 4 && strcmp(argv[4], "-")) { long pn; unsigned char *pvi = readall(argv[4], &pn); if (pvi) fmp_adpcm_load(&work, pvi, pn); }
  if (argc > 5 && strcmp(argv[5], "+")) { long zn; unsigned char *z = readall(argv[5], &zn); if (z) ppz8_load_any(&ppz, 0, z, zn); }
  long long total = 0, limit = (long long)(secs * 55467);
  while (work.playing && work.loop_cnt < 2 && total < limit) { advance(512); total += 512; }
  fclose(out);
  return 0;
}
