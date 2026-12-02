// eupmini (modizer 판) 기준 프로그램용 OPN2 자리: 진짜 칩 (MAME fmopn) 대신 쓰기를 글로 기록하고 FM 출력은 0.
// → eup_harness의 PCM 출력 = PCM 섞기만 (FM 없이), 쓰기 기록 = YM2612 레지스터 대조용.
#include <stdio.h>
#include <stdint.h>
#include <stdlib.h>
#include "ModizerVoicesData.h"

extern "C" {
#include "opn2.h"
}

FILE *eup_trace = NULL;

extern "C" void initOPN2() {}

extern "C" void writeOPN2Reg(int regBank, int addr, int value)
{
	// 원본 opn2.c와 같은 뱅크 고르기 (0x30 아래 = 늘 뱅크 0)
	int bank = regBank && (addr >= 0x30) ? 1 : 0;
	if (eup_trace) fprintf(eup_trace, "%d %x %x\n", bank, addr & 0xff, value & 0xff);
}

extern "C" void ym2612_stream_update(stream_sample_t **outputs, int samples)
{
	for (int i = 0; i < samples; i++) { outputs[0][i] = 0; outputs[1][i] = 0; }
}

extern "C" void device_stop_ym2612() {}

// modizer 화면용 전역 (자리만)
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

// 원본은 장치의 velocity를 초기화하지 않는다 (MonophonicAudioSynthesizer) → 첫 음 전에 CC7이 오면 쓰레기 값으로 TL을 쓴다.
// 기준 기록을 결정적으로 만들려고 new를 0으로 채운 메모리로 (C#도 0에서 시작). 소리에는 차이 없음 (음을 낼 때 TL을 다시 씀).
#include <new>
void *operator new(size_t n) { void *p = calloc(1, n ? n : 1); if (!p) throw std::bad_alloc(); return p; }
void *operator new[](size_t n) { void *p = calloc(1, n ? n : 1); if (!p) throw std::bad_alloc(); return p; }
void operator delete(void *p) noexcept { free(p); }
void operator delete[](void *p) noexcept { free(p); }
void operator delete(void *p, size_t) noexcept { free(p); }
void operator delete[](void *p, size_t) noexcept { free(p); }
