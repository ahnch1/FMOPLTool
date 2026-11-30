// ppz8.c (modizer 판)가 쓰는 modizer 전역 (화면 표시용) — 기준 프로그램에서는 자리만 만든다.
#include <stdint.h>
#include <stdlib.h>
#include "ModizerVoicesData.h"

signed char *m_voice_buff[SOUND_MAXVOICES_BUFFER_FX];
int64_t m_voice_current_ptr[SOUND_MAXVOICES_BUFFER_FX];
unsigned int vgm_last_vol[SOUND_MAXVOICES_BUFFER_FX];
unsigned int vgm_last_note[SOUND_MAXVOICES_BUFFER_FX];
unsigned char vgm_last_instr[SOUND_MAXVOICES_BUFFER_FX];
int m_genNumVoicesChannels;
int m_voice_current_samplerate;
signed char m_voice_current_system;
int fmp_ppz8_maxChannel;

void ppz8_stub_init(void) {
  for (int i = 0; i < SOUND_MAXVOICES_BUFFER_FX; i++) m_voice_buff[i] = calloc(SOUND_BUFFER_SIZE_SAMPLE * 2 * 4, 1);
}
