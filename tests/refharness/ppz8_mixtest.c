// ppz8.c 섞기 대조: 음색 묶음 하나로 정한 순서의 호출 → 44,100Hz 표본 3초를 "왼 오" 줄로. C#: SelfTest --ppz8mix 묶음 출력
#include <stdio.h>
FILE *out;
#include "ppz8_log.h"

static struct ppz8 ppz;

int main(int argc, char **argv) {
  if (argc < 3) { fprintf(stderr, "ppz8_mixtest bank.pzi|pvi out\n"); return 1; }
  FILE *f = fopen(argv[1], "rb"); if (!f) return 2;
  fseek(f, 0, SEEK_END); long n = ftell(f); fseek(f, 0, SEEK_SET);
  unsigned char *d = malloc(n + 16); fread(d, 1, n, f); fclose(f);
  out = fopen(argv[2], "w");
  ppz8_stub_init();
  ppz8_init(&ppz, 44100, 0xa000);
  if (!ppz8_load_any(&ppz, 0, d, n)) { fprintf(out, "load failed\n"); return 3; }
  int vl[128], vn = 0;
  for (int i = 0; i < 128; i++) if (ppz.buf[0].voice[i].len) vl[vn++] = i;
  if (!vn) { fprintf(out, "no voices\n"); return 4; }
  const struct ppz8_functbl *t = &ppz8_functbl;
  int v[8];
  for (int k = 0; k < 8; k++) {
    v[k] = vl[k * vn / 8];
    t->channel_loop_voice(&ppz, k, v[k]);
    t->channel_play(&ppz, k, v[k]);
    t->channel_volume(&ppz, k, 8 + k);
    t->channel_pan(&ppz, k, 1 + k);
    t->channel_freq(&ppz, k, 0x8000 + k * 0x4000);
  }
  static int16_t buf[735 * 2];
  for (int blk = 0; blk < 180; blk++) {
    if (blk == 60) {
      t->channel_stop(&ppz, 2);
      t->channel_freq(&ppz, 3, 0x20000);
      t->channel_loopoffset(&ppz, 4, 0x100, 0x800);
      t->channel_play(&ppz, 4, v[4]);
      t->channel_play(&ppz, 0, v[0]);
    }
    if (blk == 120) { t->channel_volume(&ppz, 5, 0); t->channel_pan(&ppz, 6, 9); t->channel_play(&ppz, 7, v[7]); }
    memset(buf, 0, sizeof(buf));
    ppz8_mix(&ppz, buf, 735);
    for (int i = 0; i < 735; i++) fprintf(out, "%d %d\n", buf[i * 2], buf[i * 2 + 1]);
  }
  fclose(out);
  return 0;
}
