# 앞으로 할 일 — hoot 재생 + modizer 형식 (2026-12-12, v4.0.7 기준)

> 이 파일에는 **앞으로 할 일만** 둔다. 끝난 단계 기록 (P1~P4), 옛 계획 · 현황 파일 (total-todo · hoot-plan · hoot-status · modizer-plan · incoming-sources)의 내용, 진단 방법 · 꼭 기억할 규칙은 모두 [`legacy.md`](legacy.md)에 옮겼다.
> 단계 하나를 끝내면 이 파일에서 그 줄을 지우고, 끝난 내용은 `legacy.md`에 붙인다.

## 0. 지금 위치

- hoot_all 재생 안 됨: **265 / 8,918** (아케이드 155 · 메가드라이브 100 · 가정용 10: MSX 2 · PC-88 1 · PC-98 7) — `py -3 -I docs/hoot-unplayable.py` 맨 끝 "합계" 줄.
- modizer 형식 남은 것: M4-5 V2M · M5 (VGM 칩 나머지 · WSR · ASAP · SNDH · SID) · M6 (SSF · GSF · PSF2 …).
- **다음: P5 메가드라이브.** 짬이 나면 2절 남김 항목.

## 1. P5. 메가드라이브 게임별 형식 100

| 단계 | 품 | 할 일 | 외부 코드 |
|---|---|---|---|
| U3-1 분류 | S | 100 형식을 사운드 엔진별로 (롬에서 SMPS · GEMS · 코나미 · 테크노소프트 · 팔콤 · Treasure … 서명 찾기) | — |
| U3-2 hoot.exe에서 진입점 | M | hoot는 형식 이름마다 드라이버 위치를 안다 → `_incoming/Hootarchive/hoot.exe` (Win32)를 capstone으로 보고 형식별 표 (주소 · 곡 요청 자리)를 뽑아 둠 | hoot.exe 자체 |
| U3-3 SMPS 68k (sonic1 · sonic2 · shinobi · ps2~4 …) | L | 68000 + Z80 + YM2612 + PSG (모두 있음), 엔진 하나에 게임별 표 | **SMPSPlay** (ValleyBell, 게임별 설정 · SMPS 해설), Sonic Retro 디스어셈블 |
| U3-4 나머지 엔진 묶음 | L × 여럿 | 엔진마다 | GEMS 해설 · 각 게임 디스어셈블, 귀 비교는 VGM 립 (project2612) |

- 약 6~10단계 (모르는 것이 가장 많음), hoot 265 → 약 165.
- SMPSPlay에는 게임별 정의가 없다 (`docs/ExampleFiles/` 약 20개뿐) → 게임 100개 표는 SMPSPlay 배포 묶음에서 구하거나 hoot.exe에서 뽑는다 (U3-2). 엔진 코드 `SMPSPlay-master/src/Engine/` (smps.c · smps_commands.c · smps_drums.c · dac.c), 형식 문서 `docs/Commands.txt` 등. 라이선스 파일 없음 → 동작 참고만.

## 2. 남김 항목 (아케이드 155 · 가정용 10, 짬이 날 때)

자세한 원인 · 부팅 분석은 `legacy.md`의 total-todo 3절 · hoot-plan 3~4절.

**무음 (배치는 있음)**
- [ ] f1gp2 (YM2610, 부팅 뒤 PC가 CCCC로 달아남 — 타이머 주기 · IRQ 중첩 의심)
- [ ] tharrier (YM2203, PC가 8248h 데이터 자리에 붙음)
- [ ] spbactn (YM3812, 큐를 읽는 본 고리가 무엇을 기다리는지)
- [ ] aso (YM3812, YM 타이머 IRQ가 첫 IRQ 전에 안 켜지는 듯)
- [ ] calorie · mainsnk · canvas (Z80 + AY)

**보드 배치 더하기 (있는 CPU · 칩)**
- [ ] U1-a2: raizing batrider (래치 둘) · toaplan sstriker · kingdmgp · mahou × 2 (공유 RAM 명령)
- [ ] YM2151 + OKI 남은 것: toaplan truxton2 · enmadaio · tp × 3, technosoft hyperduel, tatsumi apache3, jaleco lomakai, capcom sf1 (+ MSM5205), tad cabal, technos ddragon, sega system24 × 4, atari gauntlet × 2
- [ ] taito 2mindril (YM2610, rom 있음)
- [ ] 코나미: K007232 × 2 (chqflag · ajax · spy · bottom9 — VgmPlayer에 둘째 K007232), mainevt · 88games (uPD7759), rollerg (YM3812 + K053260), gyruss · megazone (8039), 메인 CPU 소리 (gberet · mrgoemon · kontest · divebomb · yiear · jailbrek · kicker), VLM 음성 (hyperspt · trackfld · sbasketb · salamander · jailbrek · yiear)
- [ ] 타이토 L System (fhawk = pc060ha, kurikint = 공유 RAM, flipull · cachat · horshoes · palamed = 메인 CPU 소리)
- [ ] sega angelkds · spcpostn (우편함 4바이트), systeme 3 · newufo · ufo21, MSM5232 equites × 2, kaneko bloodwar · nmk bjtwin (OKI만)
- [ ] toaplan wardner · pipibibs (공유 RAM), tecmo tbowl (YM3812 × 2 + MSM5205), technos spdodgeb · kuniokun (6809)
- [ ] 세타: blandia (명령 처리기 없음), seta2 grdians · gundamex · myangel × 2 (TMP68301), utoukond (Z80 + YM3438 + X1-010)

**새 CPU · 암호가 필요한 것**
- [ ] nmk004 × 3 (TLCS-90 MCU), ninjakd2 (MC8123), pengo × 2 (315-5010), fireshrk · vimana · tekipaki (HD647180)

**가정용**
- [ ] msx dq1 · dq2 (hoot.exe에 규약 없음 — 소리 드라이버 직접 찾기)
- [ ] pc98 rashin 5 · burai 1 (hoot.exe 안 드라이버 규약), pc98dos amd98 Dome, pc88 8801-10 Laptick

**재생은 되나 일부 곡 · 소리 빠짐**
- [ ] 타이토 ZOOM: TMS57002 효과 DSP (리버브 · 코러스, 선택), raystorm 0x00 (타이틀)
- [ ] 남코 NA-1: knckhead 100h 넘는 코드 4개, fghtatck 0x13
- [ ] 세가 Pico PCM (uPD7759 FIFO + IRQ3), MBM ADPCM 표본, MED 신스 · 하이브리드 악기, 옛 MED2~4
- [ ] SCSP: 곡 목록 없는 Model 3 셋, 게임마다 음량 차 (srallyc · sgt24h · overrev 작음)
- [ ] 약한 소리: logicpro · legion · weclemans · glfgreat · blkpanther (pcm 0)

## 3. P6. modizer 큰 것 (hoot와 무관 — 원하면)

| 단계 | 품 | 외부 코드 |
|---|---|---|
| ASAP 형식 (CMC · RMT · TMC … M5-3) | M | asap.c (modizer) |
| SNDH · SC68 (M5-4, MFP 68901) | M~L | sc68 · libatariaudio (modizer), Hatari |
| SID (M5-5) | L | websid · reSID (libsidplayfp) |
| V2M | M~L | farbrausch fr_public (v2) |
| WSR (원더스완, M5-2 — V30 재사용) | M | libwonderswan · ares |
| SSF (SCSP 있음, PSF 틀 있음 — M6) | M | Highly Theoretical (modizer) |
| GSF (ARM7) — 사용자 표본 155곡 | XL | mGBA · libgsf (modizer) |
| SNSF (65816) · PSF/PSF2 · USF · 2SF · DSF · UADE | XL 각각 | highlyexperimental · lazyusf · vio2sf · uade (modizer) |
| 하지 않음 | — | Furnace · vgmstream · APE · FM 효과음 (EFC, 기준 없음) |

## 4. P7. 마무리 품질 (예전 hoot H4~H7)

- [ ] PC-88 남은 13 (Lizard · Gall Force · Prajator …) · OPNA ADPCM RAM (mazekun · hardrank · PMD88)
- [ ] PC-98 86 PCM 보드 소리 (FIFO · 속도 · 음량 · 팬 레지스터, `Chips/P86Chip` 참고) · fm_mix / ssg_mix · pcm_mix 옵션
- [ ] 곡 길이 · 되풀이 · 무음 감지, 이동 (기계 상태 저장 · 되돌리기)
- [ ] 귀로 확인: 아케이드 · PC-98 · X68000 템포 · 음높이를 hoot / MAME와 비교, 실제 표본 (SAP · SGC · MGS · YM · QSF · EUP · AHX · ORG)
- [ ] PC/AT 무음 6 · SB16 PCM, X68000 PCM8 (TRAP #2) 12항목 · cos68snd + tank.x 약 13, TMS5220 음성, M72 DAC 샘플, opwolf · darius ADPCM, uPD7759 마스터 모드, VGM 내보내기 듀얼 칩 클럭
- [ ] PC-98 5th2 · regpow3s · strodai2 · zenith, X1 Super Laydock × 2, MSX Rona × 2 · fukujin1 PSG

## 5. 구해야 할 외부 코드

| 소스 | 어디 | 쓰는 곳 |
|---|---|---|
| **SMPSPlay** | github.com/ValleyBell/SMPSPlay | P5 SMPS 게임별 설정 · 드라이버 해설 |
| **MAME** | github.com/mamedev/mame | 2절 보드 사운드 맵, TLCS-90 · MC8123 · HD647180 · mcs48 |
| libvgm | github.com/ValleyBell/libvgm | 칩 짧은 C 판, VGM 명령 규약 |
| modizer-master | 회사 PC `_incoming` | asap · sc68 · websid · highly* · v2m · libwonderswan |
| hoot.exe | `_incoming/Hootarchive/hoot.exe` | 메가드라이브 진입점 (U3-2), rashin · burai · dq1 · dq2 규약 |

- 옮길 때: 외부 패키지 없이 C#으로, 옮긴 파일 머리에 출처 · 라이선스, GPL은 동작 참고 위주. 칩 · CPU는 기준 프로그램 (`tests/refharness`)으로 원본과 대조.

## 6. 작업 방식

- 단계 = 커밋 하나, `Directory.Build.props` 판 올림, README · 이 파일 갱신, SelfTest 통과 후 커밋. 시작 전에 `git fetch` (두 PC).
- hoot 형식을 Playable에 더하면 `HootArchive.Mark` 숫자를 올린다. 단계 끝에 `docs/hoot-unplayable.py`로 줄어든 수를 0절에 적는다.
- 단계별 절차 · 진단 환경 변수 · 꼭 기억할 규칙은 `legacy.md` (total-todo 1절, hoot-plan 5~6절).
