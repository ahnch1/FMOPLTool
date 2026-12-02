// eup_harness의 "진짜 칩" 판: OPN2 = 원본 opn2.c + MAME fmopn.c (출력 = FM + PCM 섞인 값). 기록 줄은 틱 ("t")만.
#include <stdio.h>
#include <stdint.h>
#include <stdlib.h>
#include <new>
#include "ModizerVoicesData.h"

FILE *eup_trace = NULL;
signed char *m_voice_buff[SOUND_MAXVOICES_BUFFER_FX];
int64_t m_voice_current_ptr[SOUND_MAXVOICES_BUFFER_FX];
unsigned int vgm_last_vol[SOUND_MAXVOICES_BUFFER_FX];
unsigned int vgm_last_note[SOUND_MAXVOICES_BUFFER_FX];
unsigned char vgm_last_instr[SOUND_MAXVOICES_BUFFER_FX];
int m_voice_current_samplerate;
int eup_mutemask = 0;

void eup_stub_init()
{
	for (int i = 0; i < SOUND_MAXVOICES_BUFFER_FX; i++) m_voice_buff[i] = (signed char *)calloc(SOUND_BUFFER_SIZE_SAMPLE * 2 * 4, 1);
}

void *operator new(size_t n) { void *p = calloc(1, n ? n : 1); if (!p) throw std::bad_alloc(); return p; }
void *operator new[](size_t n) { void *p = calloc(1, n ? n : 1); if (!p) throw std::bad_alloc(); return p; }
void operator delete(void *p) noexcept { free(p); }
void operator delete[](void *p) noexcept { free(p); }
void operator delete(void *p, size_t) noexcept { free(p); }
void operator delete[](void *p, size_t) noexcept { free(p); }
