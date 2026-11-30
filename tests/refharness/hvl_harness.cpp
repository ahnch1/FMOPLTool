// hvl_replay (modizer libs/AHX, HivelyTracker 1.6 재생기) 기준 프로그램: 원본 소스는 그대로, 둘레만.
// 쓰기: hvlref 곡.ahx|hvl 출력.pcm 초 [곡번호] [AHX스테레오] [끌 채널 마스크]
//  - 원본 hvl_DecodeFrame을 초 × 50번 (프레임마다 irq × 속도 배수) → 44,100Hz 스테레오 16bit (modizer처럼 hvl_LoadTune(이름, 44100, 1))
#include <stdio.h>
#include <stdlib.h>
#include <string.h>
#include <stdint.h>
#include "hvl_replay.h"
#include "ModizerConstants.h"
#include "ModizerVoicesData.h"

int64_t generic_mute_mask = 0;
signed char *m_voice_buff[SOUND_MAXVOICES_BUFFER_FX];
int64_t m_voice_current_ptr[SOUND_MAXVOICES_BUFFER_FX];
unsigned int vgm_last_vol[SOUND_MAXVOICES_BUFFER_FX];
unsigned int vgm_last_note[SOUND_MAXVOICES_BUFFER_FX];
unsigned char vgm_last_instr[SOUND_MAXVOICES_BUFFER_FX];
int m_genNumVoicesChannels = 0;

int main(int argc, char **argv)
{
	if (argc < 4) { fprintf(stderr, "hvlref song out.pcm seconds [song] [ahxstereo]\n"); return 2; }
	for (int i = 0; i < SOUND_MAXVOICES_BUFFER_FX; i++) m_voice_buff[i] = (signed char *)calloc(SOUND_BUFFER_SIZE_SAMPLE * 2 * 4, 1);
	double seconds = atof(argv[3]);
	int song = argc > 4 ? atoi(argv[4]) : 0;
	int stereo = argc > 5 ? atoi(argv[5]) : 1;
	if (argc > 6) generic_mute_mask = strtol(argv[6], NULL, 0);   // 채널 끄기 (찾기용)
	hvl_InitReplayer();
	struct hvl_tune *ht = hvl_LoadTune(argv[1], 44100, stereo);
	if (!ht) { fprintf(stderr, "load failed\n"); return 1; }
	if (!hvl_InitSubsong(ht, song)) { fprintf(stderr, "no subsong\n"); return 1; }
	m_genNumVoicesChannels = ht->ht_Channels;
	FILE *o = fopen(argv[2], "wb");
	int per = 44100 / 50 / ht->ht_SpeedMultiplier * ht->ht_SpeedMultiplier;
	int8 *buf = (int8 *)malloc(per * 4 + 16);
	int frames = (int)(seconds * 50);
	for (int f = 0; f < frames; f++) {
		hvl_DecodeFrame(ht, buf, buf + 2, 4);
		fwrite(buf, 1, per * 4, o);
	}
	fclose(o);
	printf("channels %d subsongs %d speedmul %d end %d\n", ht->ht_Channels, ht->ht_SubsongNr, ht->ht_SpeedMultiplier, ht->ht_SongEndReached);
	return 0;
}
