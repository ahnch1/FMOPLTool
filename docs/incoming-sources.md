# `_incoming/*-master` 참고 소스 요약 (2026-12-07, v2.5.27 기준)

> 다음 단계 ([`total-plan.md`](total-plan.md) P1~P7)에서 **어느 소스의 어느 파일을 볼지** 정리한 표. 경로는 `_incoming/` 아래 기준.
> 규칙 (total-todo 1절): GPL 코드는 동작 참고만, 옮긴 코드는 머리에 출처 · 라이선스 주석. 라이선스가 없는 것은 원본 저장소에서 확인한 뒤에.

## 0. 한눈에

| 폴더 | 무엇 | 라이선스 | 주로 쓸 단계 |
|---|---|---|---|
| `mame-master` | MAME 전체 (드라이버 · CPU · 칩) | 저장소 전체 GPL-2.0, 파일 대부분 BSD-3 (머리 `license:` 줄) | U2-e Pico, U4 타이토, P3 칩, P4 CPU, 남김 보드 |
| `libvgm-master` | ValleyBell VGM 재생 · 칩 코어 (C) | 코어마다 다름 (5절) | P3 칩 (VGM 쪽 m-4), 칩 코어 C 원본 |
| `SMPSPlay-master` | SMPS 재생기 v2.20 (C, 엔진만) | 라이선스 파일 없음 | P5 메가드라이브 U3-3 |
| `98fmplayer-master` | PMD · FMP · PPZ8 + libopna (C) | BSD-2 | M3에서 이미 옮김 — PPS · P86 · EFC는 없음 |
| `pmdmini-master` | PMDWin 4.8 (C60) + fmgen (C++) | GPL-2 (fmgen 원 라이선스는 별도 · 제한적) | PMD PPS · P86 · 효과음 빈 곳 참고 |
| `modizer-master` | iOS 재생기, `libs/`에 재생 라이브러리 47개 | 라이브러리마다 다름 (6절) | m-1 · m-2 · m-3 · M2-4 · P6 |

## 1. 다음 단계별로 볼 파일

### P1 남은 것

| 단계 | 볼 파일 | 메모 |
|---|---|---|
| **U2-e Pico** | `mame-master/src/mame/sega/segapico.cpp` (pico_mem 343행), 바탕 `src/mame/sega/megadriv.cpp/.h`, uPD7759 `src/devices/sound/upd7759.cpp` · `libvgm-master/emu/cores/upd7759.c` | 68000 + SN76489 + uPD7759 모두 이미 있음 |
| **m-1 ORG** | `modizer-master/libs/libpixel/libpixel/src/organya/` (`in_org.c/.h`, 드럼 `.inc` 표) | ORG Player v1.07 (JTE), **WTFPL** — 그대로 옮겨도 됨 |
| **m-2 MBM** | `modizer-master/libs/libkss/libkss/src/kss/mbm2kss.c` (+ `kssplay.c`) | ISC 계열. MBM은 KSS로 바꿔 재생하는 방식 |
| **m-2 YM5/6 효과** | `modizer-master/libs/STSound/StSoundLibrary/YmMusic.cpp` (SID · DigiDrum · Sinus-SID · Sync-Buzzer), `digidrum.cpp` | GPL v2+ → 동작 참고만 |
| **m-2 SAP TYPE R** | `modizer-master/libs/asap/asap.c` (ASAP 6.0.1, fut 생성 단일 C) | 원본 GPL v2+ |
| **m-2 LZH -lh1-** | `modizer-master/libs/libopenmpt/openmpt-trunk/include/lhasa/lib/lh1_decoder.c` (lhasa, ISC), 같은 lhasa가 `libxmp-master/src/depackers/lhasa/`에도 | ISC — 옮기기 쉬움 |

### P2

| 단계 | 볼 파일 (mame-master) | 메모 |
|---|---|---|
| **U4 tnzs 계열** | `src/mame/taito/tnzs.cpp` (서브 · 사운드 맵 1498~1622, tnzsb 1595) | |
| mexico86 · kicknrun · kikikai | `src/mame/taito/kikikai.cpp` (**mexico86.cpp 없음**, sound_map 685), MCU `src/mame/shared/taito68705.cpp` | |
| halleys · lkage | `src/mame/taito/halleys.cpp` (1674), `lkage.cpp` (sound_map 549, mcu 535) | |
| cybertnk | `src/mame/misc/cybertnk.cpp` (sound_mem 628) | **LGPL-2.1+** (이 파일만) |
| galastrm | `src/mame/taito/galastrm.cpp` + `taito_en.cpp` (en_sound_map 108, ES5505 = otis 135) | ES5505 칩 필요 (P3) |
| **m-3 모듈 로더** | `modizer-master/libs/libxmp/libxmp-master/src/loaders/` — `mtm_load.c` · `669_load.c` · `ult_load.c` · `far_load.c` · `ptm_load.c` · `okt_load.c` · `med2/3/4_load.c` · `mmd1/3_load.c` · `mmd_common.c` · `amf_load.c` · `dbm_load.c` · `gdm_load.c` | libxmp 4.6.3 (MIT) |

### P3 새 칩

| 칩 | MAME (`src/devices/sound/`) | libvgm (`emu/cores/`) | hoot 항목 · 메모 |
|---|---|---|---|
| SCSP (YMF292) | `scsp.cpp` + `scspdsp.cpp` | `scsp.c` · `scspdsp.c` · `scsplfo.c` (BSD-3, VGM 0xC5, 기본 DSP 건너뜀) | Model 2A `src/mame/sega/model2.cpp` scsp_map 2496, Model 3 `model3.cpp` 5733 · 5738. SSF는 `modizer-master/libs/highlytheoritical/` (`yam.c` = SCSP/AICA, `satsound.c`) |
| RF5C400 | `rf5c400.cpp` | **없음** | hornet `src/mame/konami/hornet.cpp` 1001, gticlub `gticlub.cpp` 550 |
| MultiPCM | `multipcm.cpp` | `multipcm.c` (BSD-3, 0xB5 · 0xC3) | Model 1 `src/mame/shared/segam1audio.cpp` (17 · 31 · 37), System Multi32 `src/mame/sega/segas32.cpp` 1246 |
| YMZ280B | `ymz280b.cpp` | `ymz280b.c` (BSD-3, 0x5D) | 케이브 `src/mame/atlus/cave.cpp` (Z80 맵 1359~1459) |
| X1-010 | `x1_010.cpp` | `x1_010.c` (BSD-3, 0xC8) | 세타 `src/mame/seta/seta.cpp` (여러 맵) |
| YMF278B (OPL4) | `ymopl.cpp` (ymfm 감쌈, 86행) + `3rdparty/ymfm/` | `ymf278b.c` (**GPL-2**, 0xD0, ROM 블록 0x84 · 0x87) | fuuki `src/mame/fuuki/fuukifg3.cpp` (420 · 428, fuuki32.cpp 없음). ymfm은 BSD-3 → 이쪽을 바탕으로 |
| VLM5030 · K005289 | `vlm5030.cpp`, `k005289.cpp` | `k005289.c` | 코나미 음성 7 · gx400 5 |
| ES5505 / ES5506 | `es5506.cpp` (es5505 219행) | **틀만 (38줄)** | galastrm, 타이토 F3 쪽 — MAME 쪽을 봐야 함 |
| C352 | `c352.cpp` | `c352.c` (BSD-3, 0xE1) | P4 남코 (아래) |
| C219 | `c140.cpp` 안 (따로 파일 없음) | `c219.c` | 남코 NA-1 · NB-1 |
| GA20 | `iremga20.cpp` | `iremga20.c` (BSD-3, 0xBF) | M92 (P4) |
| K007232 × 2 | `k007232.cpp` | `k007232.c` (0x41, 둘째 칩 = 듀얼 비트) | chqflag 291 · ajax 430 · spy 476 · bottom9 301 (`src/mame/konami/`) |
| ZSG-2 | `zsg2.cpp` | 없음 | 타이토 ZN (P4) |

VGM 명령 표: `libvgm-master/player/vgmplayer_cmdhandler.cpp` `_CMD_INFO[0x100]` (20행 근처), 칩 설정 `player/vgmplayer.cpp` 1320~1610행.

### P4 새 CPU

| CPU | MAME 경로 | 쓰는 보드 (사운드 맵) |
|---|---|---|
| M37710 / M37702 | `src/devices/cpu/m37710/` | namcos11 `src/mame/namco/namcos11.cpp` c76_map 671, namcona1 677, namcos22 2604 · 2611 · 2748, namconb1 namcoc75_am 1117 (C352 0x2000), `namcomcu.cpp` |
| H8/3002 (H8/300H) | `src/devices/cpu/h8/h83002.cpp` · `h8h.cpp` (+ timer16 · intc · dma · sci) | namcos12 sub_program_map 1275, namcond1 h8rwmap 475 |
| V30 / V35 | `src/devices/cpu/nec/nec.cpp` (V30), `v25.cpp` · `v25sfr.cpp` (V25/V35) | m92 `src/mame/irem/m92.cpp` sound_map 390, 암호 표 `src/mame/irem/irem_cpu.cpp`. 토아플랜 V25 표 `src/mame/toaplan/toaplan_v25_tables.h`. WSR은 `modizer-master/libs/libwonderswan/` (Oswan, GPL v2) |
| MN10200 + TMS57002 | `src/devices/cpu/mn10200/`, `src/devices/cpu/tms57002/` (`tmsinstr.lst`에서 명령 생성) | 타이토 ZN `src/mame/sony/taito_zm.cpp` 114 · 127 |

### P5 메가드라이브 (U3)

- **SMPSPlay에는 게임별 정의 (SMPSDefs · Data/Songs)가 없다** — `docs/ExampleFiles/` 약 20개 (Flicky · Shinobi2 · SpaceHarrier2 드라이버 정의, 드럼 9, DAC 5)뿐. 게임 100개 표는 ValleyBell SMPSPlay 배포 묶음에서 따로 구하거나 hoot.exe에서 뽑아야 함 (U3-2).
- 엔진 코드: `SMPSPlay-master/src/Engine/` — `smps.c` (시퀀서 4,003줄), `smps_commands.c` (명령 2,230줄), `smps_drums.c`, `dac.c`, `necpcm.c`, 상수 `smps_structs.h`. 정의 읽기 `src/loader_def.c` · `loader_smps.c` · `loader_ini.c`.
- 엔진 차이는 정의 파일의 설정 조합: 포인터 (PRE68K · Z80REL · 68K · RST · Z80), 템포 (TIMEOUT · OVERFLOW · OVERFLOW2 (Sonic 2) · TOUT_OFLW (Golden Axe III) · TOUT_REV …), 모듈레이션 (68K · 68K_1 · Z80 · Z80_b), 드럼 (FM · PSG · preSMPS 2-op), 32X PWM · 다채널 DAC (Ristar) · NEC PCM.
- 형식 문서: `SMPSPlay-master/docs/Commands.txt` (드라이버별 명령 번호 · 길이), `Format_preSMPS.txt`, `Format_Drums_FM-PSG.txt`, `Format_InsLib.txt`, `Format_PanAni.txt`, `config.ini` (주석 견본).
- 라이선스 파일 없음 → 동작 참고로만.

### 남김 항목 (total-todo)

| 항목 | MAME 경로 |
|---|---|
| batrider · sstriker · kingdmgp (U1-a2) | `src/mame/toaplan/raizing_batrider.cpp` (729 · 737), `raizing.cpp` (raizing_sound_z80_mem 689) — toaplan2.cpp는 `src/mame/toaplan/`로 나뉨 |
| 타이토 L System (fhawk · kurikint …) | `src/mame/taito/taito_l.cpp` (fhawk_3 526, raimais_3 560, champwr_3 595, kurikint_2 619), pc060ha = `src/mame/shared/taitosnd.cpp` |
| nmk004 · tharrier | `src/mame/nmk/nmk004.cpp` (mem_map 83), TLCS-90 `src/devices/cpu/tlcs90/`, `src/mame/nmk/nmk16.cpp` (tharrier 643) |
| ninjakd2 (MC8123) | `src/mame/upl/ninjakd2.cpp` (1129 · 1135 · 1141), `src/devices/cpu/z80/mc8123.cpp` |
| pengo (315-5010) | `src/mame/pacman/pengo.cpp` (120 · 138), `src/devices/machine/segacrpt_device.cpp` (230) |
| fireshrk · vimana · tekipaki (HD647180) | `src/devices/cpu/z180/hd647180x.cpp` |
| gyruss · megazone (i8039) | `src/mame/konami/gyruss.cpp` (430 · 459), `megazone.cpp` (529 · 545), `src/devices/cpu/mcs48/mcs48.cpp` |
| 88games · mainevt · rollerg | `src/mame/konami/88games.cpp` 262, `mainevt.cpp` 379 · 391, `rollerg.cpp` 207 |

## 2. modizer 형식 (P6 · M2-4)

| 형식 | `modizer-master/libs/` 경로 | 라이선스 |
|---|---|---|
| **AdPlug 나머지 18 (M2-4)** | `Adplug/adplug-master/src/` — hsp · sa2 · amd · dtm · lds · ksm · bam · rix · adl · xad (+ bmf · flash · hybrid · hyp · psi · rat) · cff · dmo · mtk · jbm · got · sng · mad · mkj `.cpp` 모두 있음 | LGPL 2.1 (AdPlug 2.3.3) |
| V2M | `v2mplayer/v2mplayer/src/` (`v2mplayer.cpp`, `synth_core.cpp`, `v2mconv.cpp`, `ronan.cpp`) | Artistic 2.0 |
| ASAP (CMC · RMT · TMC …) | `asap/asap.c` | GPL v2+ (원본) |
| SNDH · SC68 | `sc68/` (GPL v3), `libatariaudio/AtariAudio/` (`SndhFile.cpp` · `Mk68901.cpp`, 라이선스 표시 없음) | |
| SID | `libsidplayfp/` (3.0.0a, GPL v2), `websid/` (**CC BY-NC-SA — 쓰지 않음**) | |
| SSF · DSF | `highlytheoritical/highlytheoritical/` (`sega.c` · `yam.c` · `satsound.c` · `dcsound.c` · `arm.c`) | 표시 없음 |
| PSF · PSF2 | `highlyexperimental/.../Core/` (`psx.c` · `iop.c` · `r3000.c` · `spu.c`) + `libpsflib/psflib/` | 표시 없음 |
| USF | `libLazyusf/libLazyusf/` (`usf/usf.c`) | Mupen64plus GPL v2 |
| 2SF · NCSF | `vio2sf/` (DeSmuME, GPL), `libxsf/src/in_2sf` · `in_ncsf` | GPL |
| GSF | `libgsf/` (VBA, GPL), `libxsf/src/in_gsf` — **mGBA 없음** | GPL |
| SNSF | `snsf/snsf9x/` (snes9x — **비상업 라이선스**), `libxsf/src/in_snsf` | |
| UADE | `uade-2.13/` | GPL · LGPL 섞임 |
| WSR | `libwonderswan/libwonderswan/` (Oswan) | GPL v2 |
| (하지 않음) Furnace · vgmstream | `libfurnace/` (GPL v2+), `libvgmstream/` (ISC) | |

그 밖에 `libs/`: AHX · HighlyQuixotic (QSF) · STSound · libGME (0.6.4, LGPL) · libkss · libnez · libnsfplay · gbsplay · libzxtune · libpt3 · libpmdmini · libfmpmini · libeupmini · mdxplay · libopenmpt · libtim · libchpconv · 코덱 (ffmpeg-kit · monkeyaudiocodec · LibAtrac9 · libg719 · node-lame) · freeverb · binio.

## 3. PMD 빈 곳 (98fmplayer ↔ pmdmini)

- 98fmplayer (`fmdriver/fmdriver_pmd.c` 6,114줄, BSD-2 — M3에서 옮긴 바탕): **PPS · P86 없음** (`pmd_cmdf1_ppsdrv` 빈 함수, "TODO: PPSDRV"), PPZ8 일부, libopna에 SSG-EG · 하드웨어 LFO 없음, ADPCM 부정확. SSG 효과 표 `pmd_ssgeff.h`는 있음.
- pmdmini (`src/pmdwin/`: `pmdwin.cpp` · `p86drv.cpp` · `ppsdrv.cpp` · `ppz8l.cpp`, fmgen `src/fmgen/`): P86 · PPS · PPZ8 모두, FM 효과음 자료 (`efcdat`) · SSG 효과 (`psgefcnum`) 있음 → EFC를 "기준 없음"으로 뺀 판단 (modizer-plan M3)을 다시 볼 수 있음. **GPL-2** → 동작 참고만, fmgen 코드는 옮기지 않음.
- 98fmplayer에서 아직 안 쓴 것: `fmdsp/` (FMDSP 화면), `tonedata/` (음색 보기), `oscillo/`, `fft/`, `libopna/s98gen.c` (S98 쓰기).

## 4. 이름이 바뀐 MAME 파일 (찾을 때 주의)

| 예전 이름 | 지금 |
|---|---|
| mexico86.cpp | `src/mame/taito/kikikai.cpp` |
| pc060ha | `src/mame/shared/taitosnd.cpp/.h` |
| fuuki32.cpp | `src/mame/fuuki/fuukifg3.cpp` |
| toaplan2.cpp | `src/mame/toaplan/*.cpp` (raizing · raizing_batrider · gp9001 …) |
| ym2151 · ym2203 · ym2610 .cpp | `src/devices/sound/ymopm.cpp` · `ymopn.cpp` (ymfm 감쌈), 코어 `3rdparty/ymfm/src/` (BSD-3) |
| c219 | `src/devices/sound/c140.cpp` 안 |

## 5. libvgm 코어 라이선스 (옮길 때)

- BSD-3: MAME에서 온 대부분 (c352 · iremga20 · multipcm · ymz280b · x1_010 · scsp · k007232 · k054539 · c140 · c219 · upd7759 · okim6295 …)
- GPL-2+: fmopl · fmopn · ym2151 · ym2413 · ymf262 · **ymf278b** · nes_apu · msm5232 · nukedopll / GPL (판 없음): Ootake_PSG · pwm · vsu
- LGPL-2.1+: nukedopm · nukedopl3 · ym3438 / MIT: mikey · sameboy_apu
- 표시 없음: ym2612 (Gens) · emu2413 · emu2149 · scd_pcm · ws_audio · qsound_ctr · np_* · `*intf`
- 없는 것: **RF5C400**, **ES5505/ES5506 (틀만)** → MAME 쪽으로.

## 6. 라이선스 주의 (modizer)

- 쓰지 않음: websid (CC BY-NC-SA, 비상업), snes9x (비상업).
- GPL (동작 참고만): STSound · ASAP · sc68 (v3) · sidplayfp · UADE · lazyusf · vio2sf · libgsf · libwonderswan · Furnace · pmdmini.
- LGPL: AdPlug · gme. 옮기기 쉬움: libxmp (MIT) · libkss (ISC 계열) · lhasa (ISC) · vgmstream (ISC) · Organya (WTFPL) · V2M (Artistic 2.0).
- 표시 없음 (원본 확인 필요): Highly Theoretical · Highly Experimental · AtariAudio · libxsf · modizer 안 libvgm 사본.
