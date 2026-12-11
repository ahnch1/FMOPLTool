# legacy — 끝난 일 · 옛 계획 기록 (2026-12-12 정리)

> 2026-12-12에 흩어진 관리 파일을 하나로 모았다. 앞으로 할 일은 [`total-plan.md`](total-plan.md)에만 둔다.
> 아래는 옛 파일 내용을 **그대로** 옮긴 것이다 (제목 단계만 하나씩 내림, 지운 파일로 가는 링크는 이 파일로 바꿈). 글 속 "이 파일" · "N절"은 원래 파일 기준.

## 목차

1. total-plan.md — 끝난 단계 (P1~P4 · 작업량 합계)
2. total-todo.md
3. hoot-plan.md
4. hoot-status.md
5. modizer-plan.md
6. incoming-sources.md

---

## 1. total-plan.md — 끝난 단계 (P1~P4 · 작업량 합계)

### 전체 계획 — hoot 재생 + modizer 형식 (2026-12-09, v3.0.19 — P4까지 끝)

> [`hoot-plan.md`](legacy.md) (hoot zip 항목을 원래 드라이버로)와 [`modizer-plan.md`](legacy.md) (단독 파일 형식)를 하나로 묶은 순서표. 단계별 자세한 기록 · 규칙은 두 파일에 그대로 두고, **무엇을 어떤 순서로 할지는 이 파일**을 본다.
> 진행 기록 · 다음 할 일 · 이어서 하는 법은 [`total-todo.md`](legacy.md) (세션이 끊기면 그 파일 0절부터).
> 단계마다 볼 외부 소스 (`_incoming/*-master`의 파일 · 라이선스)는 [`incoming-sources.md`](legacy.md).
> 목표: **재생 안 되는 파일을 줄여 마무리**. 음질 · 무음 손보기 (hoot H4~H7)는 맨 뒤.

#### 1. 지금 상태

| 쪽 | 됨 | 안 됨 | 세는 법 |
|---|---|---|---|
| hoot_all 항목 | 8,653 / 8,918 | **265** (아케이드 155 · 메가드라이브 100 · 가정용 10: MSX 2 · PC-88 1 · PC-98 7) | `py -3 -I docs/hoot-unplayable.py` |
| modizer 형식 | M1 · M2 · M3 · M4-1~3 끝 (GYM · NSFE · SAP · MGS · SGC · YM · VTX · QSF · AdPlug 형식 전부 · FMP · PMD (+PPZ8 · P86 · PPS) · EUP · MDX · AHX · PT3 · PT2 · STC · ASC · SQT · AY) | M4-4 모듈 로더 · M4-5 ORG · V2M · M5 · M6 | modizer-plan 4절 |

**겹치는 것** — 하나를 만들면 두 쪽이 같이 열린다:

| 만들 것 | hoot 쪽 | modizer 쪽 |
|---|---|---|
| SGC 코드 (이미 있음) | sega sg1000 7 (U2-a 끝) | M1-5 끝 |
| SCSP 칩 | Model 2A 24 · Model 3 9 | SSF (M6) |
| C352 · GA20 · YMZ280B · X1-010 · YMF278B · MultiPCM | 남코 C352 74 · M92 16 · 케이브 7 · 세타 12 · fuuki 1 · Model 1 / System Multi 8 | VGM 칩 (M5-1) |
| V30 / V35 CPU (x86 넓히기) | 아이렘 M92 16 | WSR (M5-2) |
| PSF 컨테이너 (이미 있음) | — | SSF · GSF · PSF2 … (M6) |

#### 2. 순서와 작업량

품: **S** = 하루 안 · **M** = 며칠 · **L** = 한 주 넘게 · **XL** = 새 CPU + 새 칩. "단계" = 커밋 하나 (`vX.Y.Z`, SelfTest 통과).

##### P1. 있는 CPU · 칩만으로 — 빨리 줄이기 (hoot 약 130 + modizer 작은 것)

| 단계 | 항목 수 | 품 | 할 일 | 외부 코드 |
|---|---:|---|---|---|
| U1-a YM2151 + OKI 보드 | 8 끝 (v2.5.15) | M | **끝 (Z80 보드)**: dooyong superx · atlus blazeon · wingforc · dataeast nslasher · raizing bgaregga · banpresto agallet × 2 · metmqstr — `HootOpmBoard`에 I/O 포트 · OKI 2 · 64KB 쪽 OKI 뱅크 · 래치 IRQ · 16비트 래치. **남김**: batrider (래치 둘) · sstriker · kingdmgp (공유 RAM 명령) → U1-a2. 68000 · V20 · V25 사운드 CPU 보드 (truxton2 · hyperduel · apache3 · tp · lomakai), MSM5205 (sf1 · cabal · ddragon), system24 · gauntlet은 U1-a 범위 밖 | MAME 드라이버 사운드 맵 |
| U1-b YM2610 보드 | 7 끝 (v2.5.16) | S~M | **끝**: videosystem fromanc4 · taotaido · f1gp (Part II는 아직 조용) · pipedrm · inufuku, psikyo sengoku, easttechnology gigandes (`HootTaito`). **남김**: taito 2mindril (rom 있음 — 예전 "rom 없음"은 `archive = "…"` 빈칸을 못 읽은 탓, 다른 판이라 남김), ~~spacegun · bshark~~ (Z 시스템 — v2.5.50 끝), f1gp2 무음 (total-todo) | MAME |
| U1-c YM2203 (+ OKI) 보드 | 20 끝 (v2.5.17) | M | **끝**: `HootOpmBoard`에 YM2203 모드 — 케이브 mazinger · hotdogst · pwrinst2, NMK pwrinst1 · macross2 · tdragon2 · tharrier (manybloc만 소리, tharrier 무음), 카네코 airbuster · djboy · hvyunit, 캡콤 lastduel · madgear, 잘레코 argus · valtric · butasan · momoko · exerizer. **남김**: nmk004 (TLCS-90 MCU), ninjakd2 (MC8123 암호), sega angelkds · spcpostn (우편함 4바이트, 명령 자리 모름), 타이토 L System (fhawk = pc060ha, kurikint = 공유 RAM, flipull · cachat · horshoes · palamed = 메인 CPU 소리), tharrier 무음 (total-todo) | MAME (nmk004는 MCU 롬 HLE 필요할 수 있음) |
| U1-d YM3812 보드 | 8 끝 (v2.5.18) | S | **끝**: `HootOpmBoard`에 OPL 모드 — deniam karianx · logicpro, crospang · heuksun, magicbub, snowbros, cclimbr2 · legion. **남김**: spbactn · aso 무음 (배치만), wardner · pipibibs (공유 RAM), fireshrk · vimana · tekipaki (HD647180), tbowl (YM3812 × 2 VGM 재생 + MSM5205) (total-todo) | MAME |
| U1-e 코나미 단독 보드 | 약 40 (U1-e1 4 · U1-e2 6 끝, v2.5.20) | M × 2 | **U1-e1 끝**: K054539 dadandan · gaiapolis · polycomm · prmrsocr (`HootKonami54539`). **U1-e2 끝**: K007232 blkpanther · flakattack · weclemans · gradius3 · tmnt, K053260 glfgreat. **U1-e3 끝 (v2.5.21)**: 새 `HootPsgBoard` circusc · mikie · trackfld · hyperspt · sbasketb, `HootKonamiAy` rocnrope · hustler. 남김: gyruss (AY × 5 + 8039), megazone (공유 RAM + 8039), 메인 CPU 소리 gberet · mrgoemon · kontest · divebomb (Z80) · yiear · jailbrek · kicker (6809). **남김**: K007232 × 2 (chqflag · ajax · spy · bottom9 — VGM 둘째 K007232), 88games · mainevt (uPD7759 다름), rollerg (YM3812 + K053260). K007232 · K053260 · K054539 · SN · AY 보드 (VLM5030 음성 · K005289는 빼고 먼저) | MAME konami 드라이버 |
| U1-f Z80 + AY · SN 옛 보드 | 약 25 (9 끝, v2.5.22) | M | **U1-f 끝**: `HootPsgBoard` bombjack · swimmer · guzzler · solomon · cop01 · magmax · tubep · fcombat · masao. 남김은 total-todo. 원래 후보: bombjack · solomon · magmax · tigerh · slapfght · btime · mrdo · bankp … (`HootKonamiAy` 같은 작은 틀 하나) | MAME |
| U1-g 남코 · 세가 WSG | 8 (4 끝, v2.5.23) | S | **U1-g 끝**: 새 `HootWsgMain` (메인 CPU가 WSG를 직접) pacman · jrpacman · rallyx · nrallyxb. 남김: pengo × 2 (315-5010 암호), pp · pp2 (zip 없음). 원래 후보: pacman · jrpacman · rallyx · polepos · pengo (`HootNamcoWsgZ80` 재사용) | MAME namco.cpp |
| U2-a SG-1000 | 7 끝 (v2.5.24) | S | **끝**: 새 `HootSg1000` — hoot.exe의 롬 CRC32 표 (시작 코드 · 자리 · play 주소)를 옮겨 `Sgc` 기계 SG-1000 모드 (기종 3)로. 7 / 7, 곡 모두 소리 | hoot.exe 표 (사실 정보) |
| U2-b MyVision · MSX ascii16 · dq1 · dq2 · X1 opn · PS/1 | 8 (6 끝, v2.5.25) | S~M | **끝**: 새 `HootMyVision` (hoot.exe 롬 CRC32 표) 4, `HootMsx` ASCII16 카트리지 (fmpac), `HootX1` opn (YM2203 00E0h, Ishtar), PC/AT ps1 (SN76496 205h, Silpheed). **남김**: msx dq1 · dq2 (hoot.exe에 규약 없음 — 소리 드라이버 직접 찾기, total-todo) | MAME myvision.cpp, openMSX (ASCII16), DOSBox-X ps1_sound.cpp |
| U2-c PC-98 amd98 · rashin · burai · soundorchestra, PC-88 4 | 19 (12 끝, v2.5.26) | M | **끝**: PC-98 AMD-98 보드 (AY × 3 D8h~DBh · 3번 = 1 · 2번 포트 B, 8253 DCh · DEh → IRQ3) pc98vx 5, Sound Orchestra (OPN + YM3812 18Ch · 18Eh) 3, pc88 starship (init_pc E000h) · konami snatcher (= pc88 opna 판) · pc80sr opn (Xanadu). **남김**: pc98 rashin 5 · burai 1 (hoot.exe 안 드라이버 규약), pc98dos amd98 Dome (MUSIC.COM = OPN SSG 포트 B로 칩 고름), pc88 8801-10 Laptick, mv2_98 (zip에 PROG 없음) | MAME · Neko Project II kai (AMD-98) |
| U2-d FM-7 팔콤 · Ys | 9 끝 (v2.5.27) | M | **끝**: `HootFm7` 팔콤 형식 — 리셋 벡터에서 시작, FD80h 명령 · FD82h prog · FD85h 깃발, FD83h · FD84h = prog · bgm을 Y 주소에, 타이머 IRQ = 받으면 내려감 · OPN 타이머 안 쓰는 PSG 곡만. xanadu · xanadu2 (PSG · OPN) · ys · ysav 9 / 9 | PATCH 디스어셈블 (hoot 2001 소스 없이) |
| U2-e Pico | 3 끝 (v2.5.28) | M | **끝**: 새 `HootPico` — hoot.exe 롬 CRC32 표 (SMPS 68k 드라이버 표 · 요청 바이트) → 68000 + PSG, 초기화 · 요청 · 갱신 60Hz. 3 / 3, 곡 모두 소리. **남김**: PCM (uPD7759 FIFO + IRQ3) | MAME segapico.cpp (I/O 설명) |
| m-1 ORG (Organya) | 끝 (v2.5.29) | S | **끝**: 새 `Organya` — in_org.c (WTFPL) 옮김, 선율 8 (Wave100) + 드럼 8 (표본 34), 파형 · 표본은 묶은 자원, 되돌이 · 끝, 스스로 도는 칩. 실제 .org 곡으로 들어 보기는 아직 | libpixel (modizer) · NXEngine-evo |
| m-2 MBM · YM5/6 효과 · SAP TYPE R · LZH -lh1- | MBM 끝 (v2.5.30), YM5/6 끝 (v2.5.31), SAP R 끝 (v2.5.32), LZH -lh1- 끝 (v2.5.33) — **m-2 끝, P1 끝** | S 각각 | modizer 남긴 것. **MBM 끝**: `KssDrivers.Mbm` (mbm2kss.c, ISC) + `Kss` 포트 FEh = libkss처럼 뱅크 밖이면 본 RAM. ADPCM 표본 소리는 남김 | libkss mbm2kss.c · STSound · asap |

**P1 합계: 약 16단계, hoot 580 → 약 450** (U1-a 뒤 572, U1-b 뒤 564, U1-c 뒤 544, U1-d 뒤 536, U1-e1 뒤 532, U1-e2 뒤 526, U1-e3 뒤 519, U1-f 뒤 510, U1-g 뒤 506 — U1 끝, U2-a 뒤 499, U2-b 뒤 492, U2-c 뒤 481, U2-d 뒤 472, U2-e 뒤 469 — U2 끝)

##### P2. 계획해 둔 것 마무리

| 단계 | 항목 수 | 품 | 할 일 | 외부 코드 |
|---|---:|---|---|---|
| U4 타이토 H2b · H3 | 16 (U4-a 7 끝 v2.5.34, U4-b 6 끝 v2.5.35, U4-c 2 끝 v2.5.36 — **U4 끝**, 16 중 15: 나머지 1은 U5 bshark — v2.5.50 끝) | M~L (요청 자리 찾기가 위험) | **U4-a 끝**: 옛 tnzs 서브 CPU (tnzs × 2 · kageki · chukatai · plumppop · insectx · arkanoid2) = `HootTaitoOpn.TnzsSub` — 공유 RAM 명령 · 큐, 메인 인사 · MCU 확인은 롬 고침, EFh 소리 켬. 469 → 462. **U4-b 끝**: kikikai (9FFFh) · kicknrun (A700h) = `Mexico86Sound`, kage = 래치 + YM2203 × 2, halleysc × 2 = `HootTaitoSj` + EFh. 462 → 457. **U4-c 끝**: cybertnk = `HootCyberTank` (사운드 CPU는 Z80, Y8950 × 2 → YMF262 + ADPCM 둘), galastrm = F3 보드 (pcms). 457 → 455. | MAME tnzs.cpp · mexico86.cpp · halleys.cpp · lkage.cpp · cybertnk.cpp |
| m-3 모듈 로더 (M4-4) | 10 형식 (m-3a 5 끝 v2.5.37, m-3b 4 끝 v2.5.38, m-3c MED 끝 v2.5.39 — **m-3 끝**) | M × 2~3 | MTM · 669 · ULT · FAR · PTM · OKT · MED · AMF · DBM · GDM → `ExtModule`. **m-3a 끝**: MTM · 669 · ULT · FAR · PTM = `XmpLoaders` (libxmp 효과 → XM 효과, XM에 없는 효과는 가까운 것 · 버림). **m-3b 끝**: OKT · AMF (DSMI) · DBM (봉투 포함) · GDM. **m-3c 끝**: MED MMD0 · MMD1 · MMDC · MMD2 · MMD3 (표본 악기, 옮김 · 3옥타브 감기는 악기 KeyNote로). 남긴 것: MED 신스 · 하이브리드 · IFF 옥타브 악기 (소리 없음), 옛 MED2 · MED3 · MED4 (드묾) | libxmp `src/loaders` |

**P2 합계: 약 6단계, hoot → 약 435** (U4-a 뒤 462, U4-b 뒤 457, U4-c 뒤 455) — **P2 끝 (v2.5.39)**: 실제 455 (bshark는 P3 · U5로)

##### P3. 새 칩 (CPU는 있음 — 68000 · Z80) — **끝 (v2.5.40~v2.5.49, hoot 455 → 375)**

| 단계 | 항목 수 | 품 | 할 일 | 외부 코드 |
|---|---:|---|---|---|
| SCSP (YMF292) | 33 + SSF (p3-a 33 끝 v2.5.40) | **L** | 68000 + SCSP (DSP 포함) → Model 2A 24 · Model 3 9, 그다음 SSF (PSF 틀 있음). **p3-a 끝**: `Chips/Scsp` (MAME scsp · scspdsp, BSD-3) + `HootSegaScsp` (Model 2 · 3 사운드 보드, 곡 요청 = MIDI [A0h][뱅크][곡]). 455 → 422. 남긴 것: SSF (M6), 곡 목록 없는 Model 3 셋, 게임마다 음량 차 (srallyc · sgt24h · overrev 작음) | MAME scsp.cpp, Highly Theoretical (modizer), libvgm |
| RF5C400 | 12 (p3-b 끝 v2.5.41) | M | 68000 + RF5C400 → Hornet · GTI Club. **p3-b 끝**: `Chips/Rf5c400` (MAME rf5c400, BSD-3) + `HootKonamiHornet` (곡 요청 = K056800 래치 32비트 + 인터럽트). 12항목 213곡 모두 소리, 422 → 410 | MAME rf5c400.cpp |
| MultiPCM + YM3438 | 8 (p3-c 끝 v2.5.42) | M | Model 1 · System Multi (68000). **p3-c 끝**: `Chips/MultiPcm` (MAME multipcm · gew, BSD-3) + `HootSegaMultiPcm` (Model 1 보드 68000 + UART, Multi 32 Z80 + 공유 RAM E700h). 284곡 중 무음은 정지 명령 여덟뿐, 410 → 402. VGM MultiPCM 명령 (B5h · C3h)은 M5-1에서 | MAME multipcm.cpp, libvgm |
| YMZ280B · X1-010 | 7 (p3-d1 끝 v2.5.43) · 12 | M + ? | 칩은 작음 (S). 단 **케이브 · 세타 항목은 메인 68000 프로그램**을 돌림 (rom code = 게임 롬) → hoot.exe가 게임마다 ROM을 패치함. **p3-d1 끝**: `Chips/Ymz280b` (MAME ymz280b, BSD-3) + `HootCave` (케이브 6 = 게임 프로그램 + hoot 패치 우편함, bbakraid = Z80). 402 → 395. **p3-d2 끝** (v2.5.44): `Chips/X1010` (MAME x1_010, BSD-3) + `HootSeta` (세타 1세대 9게임 = 게임 프로그램 + hoot 패치 E00000h 처리기). 395 → 386. 남음: blandia (hoot에도 명령 처리기 없음 — 게임 소리 함수는 효과음 하나만 냄), seta2 4게임 (grdians · gundamex · myangel · myangel2: TMP68301 타이머 · X1 뱅크), utoukond (Z80 + YM3438 + X1-010) | MAME ymz280b.cpp · x1_010.cpp · cave.cpp · seta.cpp, libvgm |
| YMF278B · YM2608 아케이드 · VLM5030 · K005289 · ES5505 정리 | 약 15 | S~M 각각 | ~~fuuki fg3~~ (**p3-e4 끝 v2.5.48**: `Chips/Ymf278b` · `Ymf278bPcm` (ymfm) + `HootFuuki`, 376 → 375; **ES5505 정리**: 남은 ES5505 항목 없음 — 타이토 F3 (`Chips/Es5505` + `HootTaitoF3`)로 모두 됨) · ~~wc90 · hatris · tail2nos~~ (**p3-e1 끝 v2.5.45**: `HootYm2610Board`에 YM2608 배치 셋, 386 → 383) · 코나미 음성 7 (**p3-e2 끝 v2.5.46**: `Chips/Vlm5030` + `HootKonamiVlm` ddribble · rocknrage, 383 → 381; jailbrek · yiear는 메인 CPU 프로그램이라 남김) · ~~gx400 5~~ (**p3-e3 끝 v2.5.47**: `Chips/K005289` + `HootKonamiGx400`, 381 → 376) | ymfm (OPL4), MAME vlm5030.cpp · k005289.cpp |
| m-4 VGM 칩 (M5-1) | — | 위와 같이 | 만든 칩을 VGM 재생기에 (명령 번호만). **p3-f 끝 v2.5.49**: `VgmPcmChips` — YMF278B (D0h · 84h · 87h) · YMZ280B (5Dh · 86h) · MultiPCM (B5h · C3h · 89h) · X1-010 (C8h · 91h). SCSP · RF5C400 · VLM5030 · K005289는 VGM 재생기에 안 넣음 (SCSP는 VGM에 68000 없이 드묾, RF5C400 · VLM5030은 VGM 명령 없음, K005289 VGM은 v1.72 새 명령) | libvgm (명령 · 블록 번호만) |

**P3 합계: 약 8단계 (SCSP가 절반), hoot → 약 345** (p3-a 뒤 422, p3-b 뒤 410, p3-c 뒤 402, p3-d1 뒤 395, p3-d2 뒤 386, p3-e1 뒤 383, p3-e2 뒤 381, p3-e3 뒤 376, p3-e4 뒤 375 — **P3 끝**, p3-f는 VGM만)

P2에서 넘어온 bshark (타이토 Z 시스템, 68000 둘 + YM2610) — **끝 v2.5.50** (`HootTaitoZ`, 같은 판 spacegun까지 375 → 373): 사운드 CPU가 따로 없고 서브 68000 (CPU B)이 YM2610 (600000h)을 직접 몬다. 메인 CPU 대신 hoot.exe 타이토 Z 클래스 (spacegun과 같은 클래스, bshark = 형식 1)처럼 나눈 RAM의 명령 고리 버퍼를 채움. spacegun (형식 0)은 롬 패치 둘 + 프레임마다 [210DC0h] 명령 낱말.

##### P4. 새 CPU + 새 칩 — **끝 (v3.0.15~v3.0.19, hoot 373 → 265)**

| 단계 | 항목 수 | 품 | 할 일 | 외부 코드 |
|---|---:|---|---|---|
| M37702 (M37710 계열) + C352 · C219 | 50 (System 11 12 · 22 17 · NB-1 10 · NA-1 11) | **XL** | 16비트 MCU 새로 + C352 (C140과 닮음) · C219 (C140 변형, 있는 `NamcoC140`에서) | MAME m37710 · c352.cpp · namcona1.cpp · namcos11/22.cpp, libvgm c352 |
| H8/3002 + C352 | 35 (System 12 32 · ND-1 3) | **XL** (C352는 위에서 재사용) | H8/300H 새로 | MAME h8 (h83002) |
| V30 / V35 + GA20 | 16 + WSR | L | x86 기계에 NEC 확장 명령, **M92 사운드 CPU는 암호화** (MAME irem_cpu 표), GA20 칩 S | MAME nec · irem_cpu.cpp · iremga20.cpp · m92.cpp, libwonderswan · ares (WSR) |
| 타이토 ZN · G-Net (ZSG2) | 7 | XL | MN10200 + TMS57002 DSP + ZSG2 — 맨 뒤 | MAME taito_zm.cpp · zsg2.cpp |

**P4 결과: 5단계, hoot 373 → 265** (예상 6~8단계 · 약 240). 단계마다 자세한 기록은 [`total-todo.md`](legacy.md) 3절.

| 단계 | 버전 | 만든 것 | 됨 | 뒤 안 됨 |
|---|---|---|---:|---:|
| p4-a1 | v3.0.15 | `Cpu/M37710` (M37702) + `Chips/C352` · 남코 System 11 · 22 · NB-1 (`HootNamcoC352`) | 39 | 334 |
| p4-b | v3.0.16 | `Cpu/H8300H` (H8/3002) · 남코 System 12 · 23 · ND-1 (`HootNamcoH8`) | 35 | 299 |
| p4-c | v3.0.17 | V35 암호 표 (irem_cpu) + `Chips/Ga20` · 아이렘 M92 · M107 (`HootIremM92`) | 16 | 283 |
| p4-d | v3.0.18 | `Cpu/Mn10200` + `Chips/Zsg2` · 타이토 ZN · G-Net ZOOM (`HootTaitoZoom`) | 7 | 276 |
| p4-e | v3.0.19 | C69 · C70 (M37702 재사용) + C219 · 남코 NA-1 · NA-2 (`HootNamcoNa1`, 롬 속 사운드 라이브러리 흉내) | 11 | 265 |

P4에서 남긴 것 (항목 수에는 안 듦 — 재생은 되나 일부 곡 · 소리):
- TMS57002 효과 DSP (ZOOM 리버브 · 코러스) 없음 — 바로 출력만 (선택).
- raystorm 0x00 (타이틀): 드라이버가 곡 0을 멈춤으로 봄.
- knckhead 100h 넘는 코드 4개 (요청 방법 모름), fghtatck 0x13 (데이터 롬만 있는 배치 짐작이 틀린 듯, MCU 멈춤).
- WSR (원더스완, V30 재사용)은 hoot가 아니라 modizer M5-2로.

##### 작업량 합계

| 묶음 | 단계 | hoot 안 됨 (뒤) | 어려움 |
|---|---:|---:|---|
| P1 | 약 16 | 약 450 | 쉬움 — 반복 일 |
| P2 | 약 6 | 약 435 | 요청 자리 찾기 |
| P3 | 약 8 | 약 345 | SCSP 큼 |
| P4 | **5 (끝)** | **265** | 새 CPU 셋 (M37702 · H8/3002 · MN10200) |
| P5 | 약 8 | 약 140 | 정보 없음 (hoot.exe 파기) |
| P6 · P7 | 각각 따로 | — | — |

hoot는 P1~P5 **약 45단계로 580 → 140 안팎**. 남는 140 = 메가드라이브 엔진 중 못 푼 것 · 메인 CPU 보드 일부.
**P4까지 끝 (v3.0.19): 265 남음** = 메가드라이브 100 (P5) · 아케이드 155 (hoot-plan 3절 남은 보드들) · 가정용 10. 다음은 P5.
항목 수 대비 수확이 큰 차례: P1 (단계당 약 8항목) > P3 (SCSP 하나로 33 + SSF) > P4 (M37702 하나로 50) > P5 > P2.

---

## 2. total-todo.md

### total-todo — 이어서 하기 위한 작업 기록

> [`total-plan.md`](legacy.md)의 순서를 **실제로 진행하며** 남기는 기록. 토큰 · 세션이 끊겨도 이 파일만 읽고 다음 단계를 이어갈 수 있게 쓴다.
> 단계 하나를 끝낼 때마다: 이 파일의 "지금 위치" · "단계 기록"을 고치고 같은 커밋에 넣는다.

#### 0. 지금 위치 (맨 먼저 읽기)

- 브랜치: `main` (P1은 `p1-u1a`에서 했고 v2.5.33까지 main에 합친 뒤 지움, 2026-12-07). 단계마다 커밋 하나, push는 요청이 있을 때만.
- 마지막 버전: **v3.0.19** (`Directory.Build.props`).
- hoot 재생 안 됨: **276** (`py -3 -I docs/hoot-unplayable.py` 맨 끝 "합계" 줄).
- 끝난 단계: U1-a (v2.5.15), U1-b (v2.5.16), U1-c (v2.5.17), U1-d (v2.5.18), U1-e1 (v2.5.19), U1-e2 (v2.5.20), U1-e3 (v2.5.21), U1-f (v2.5.22), U1-g (v2.5.23) — **U1 끝**, U2-a (v2.5.24), U2-b (v2.5.25, dq1 · dq2 남김), U2-c (v2.5.26, rashin · burai · Dome · Laptick 남김), U2-d (v2.5.27), U2-e (v2.5.28) — **U2 끝**, m-1 ORG (v2.5.29), m-2a MBM (v2.5.30), m-2b YM5/6 효과 (v2.5.31), m-2c SAP TYPE R (v2.5.32), m-2d LZH -lh1- (v2.5.33) — **P1 끝**, U4-a 옛 tnzs 서브 CPU (v2.5.34), U4-b mexico86 · kage · halleys (v2.5.35), U4-c cybertnk · galastrm (v2.5.36) — **U4 끝**, m-3a MTM · 669 · ULT · FAR · PTM (v2.5.37), m-3b OKT · AMF · DBM · GDM (v2.5.38), m-3c MED MMD0~3 (v2.5.39) — **P2 끝**, p3-a SCSP · 세가 Model 2A · 3 (v2.5.40), p3-b RF5C400 · 코나미 Hornet · GTI Club (v2.5.41), p3-c MultiPCM · 세가 Model 1 보드 · System Multi 32 (v2.5.42), p3-d1 YMZ280B · 케이브 · Battle Bakraid (v2.5.43), p3-d2 X1-010 · 세타 계열 (v2.5.44), p3-e1 아케이드 YM2608 (v2.5.45), p3-e2 VLM5030 · 코나미 음성 (v2.5.46), p3-e3 K005289 · 코나미 gx400 (v2.5.47), p3-e4 YMF278B · 풍기 fg3 (v2.5.48), p3-f VGM 새 칩 (v2.5.49) — **P3 끝**, P2에서 넘어온 bshark · 같은 판 spacegun (v2.5.50).
- **다음 할 일: P4 이어서** — p4-a1 System 11 · 22 · NB-1 (v3.0.15) · p4-b System 12 · 23 · ND-1 (v3.0.16) · p4-c 아이렘 M92 (v3.0.17) · p4-d 타이토 ZOOM (v3.0.18) · p4-e 남코 NA-1 (v3.0.19) 끝. 남은 것: TMS57002 효과 (리버브 · 코러스, 선택), WSR (원더스완 형식, M5-2 — hoot 아님).
- 짬이 나면: msx dq1 · dq2 (U2-b 남김), pc98 rashin · burai · pc98dos amd98 Dome · pc88 Laptick (U2-c 남김), f1gp2 · tharrier · spbactn · aso 무음 (3절 남김), U1-a2.

#### 1. 단계마다 하는 일 (total-plan 4절 규칙 요약)

1. `git fetch` → 브랜치 확인 (`git status -sb`).
2. 대상 항목 고르기: `py -3 -I docs/hoot-unplayable.py` 출력에서 (드라이버, 형식) 줄. 형식별 zip · rom 종류 보기는
   `docs/hoot-chiplist.py` (칩 이름으로 거름) (xml_all/*.xml을 cp932로 읽어 `<driver type="X">Y</driver>`, `<romlist archive>`, `<rom type>`, `<title code>`).
3. MAME 사운드 맵 찾기: `_incoming/mame-master/src/mame/<제작사>/<드라이버>.cpp` — `romlist archive` = MAME 세트 이름.
   `grep -rn "세트이름" _incoming/mame-master/src/mame --include=*.cpp` (GAME 줄 앞에 `/* 02 */` 같은 주석이 붙은 것도 있음).
   볼 것: 사운드 CPU 클럭 · `*_sound_map` / `*_sound_portmap` (메모리냐 I/O 포트냐) · 래치 (NMI / IRQ / 폴링, `data_pending_callback`) · 칩 IRQ가 이어졌나 · OKI 뱅크 함수 · 칩 클럭 · OKI 핀7.
4. 기존 보드 클래스에 배치 추가 (`Layout` 정적 필드 + `LayoutOf` 줄) → `src/AdlibComposer.Formats/HootArchive.cs` `Playable()`에 형식 추가.
   다른 시험이 "이 형식은 재생 안 됨"이라고 단언하고 있을 수 있음 → 전체 SelfTest에서 걸린다 (U1-a 때 HootDecoTests의 nslasher).
5. SelfTest 실-zip 목록에 zip 이름 추가 (예: `tests/AdlibComposer.SelfTest/HootOpmBoardTests.cs` `Real()` 배열).
6. 빌드 · 시험:
   - `cd src; dotnet build ../tests/AdlibComposer.SelfTest -c Release -v q -nologo`
   - 빠른 시험: `tests/AdlibComposer.SelfTest/bin/Release/net8.0/AdlibComposer.SelfTest.exe --test hootopm` (묶음 이름 = Program.cs `--test` 표: hootopm · hoot2610 · hoottaito · hoottoaplan · hootys · hootcapopn …)
   - 진단 환경 변수 (HootOpmBoardTests.Measure): `HOOT_PC=1` 가장 많이 돈 PC 24개, `HOOT_PCR=시작,끝` 범위 PC, `HOOT_REGS=1` 칩 레지스터 빈도, `HOOT_SONGS=1` 모든 곡 (느림).
   - 소리 안 날 때 순서: PC가 한 곳에서 돌면 그 주소의 ROM 바이트를 덤프 (`py -3 -I`로 파일 읽어 hex) → 무엇을 기다리는지 (포트 상태 · RAM 플래그 · 인사 바이트 · 주기 명령).
   - 전체 SelfTest: 인수 없이 실행 (약 10분+, background로). 끝 줄 `passed=… failed=…`.
   - **SelfTest를 중간에 멈추면 exe가 DLL을 잡고 있어 빌드가 실패** → `Stop-Process -Name AdlibComposer.SelfTest -Force`.
7. `Directory.Build.props` 버전 +1, README (해당 보드 설명 줄) · `docs/hoot-plan.md` (2절 숫자 · 3절 체크) · `docs/total-plan.md` (1절 숫자 · P1 표 줄) · **이 파일** 고침.
8. 커밋 (한국어 메시지 + 끝 줄 `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`). push는 요청이 있을 때만.

주의:
- `python`은 Windows 스토어 껍데기 → **`py -3 -I`**. bash heredoc 안 인라인 파이썬은 따옴표가 깨지기 쉬움 → `py -3 -I - <<'EOF'` 또는 스크래치 파일.
- 작업 트리 파일은 LF로 저장됨 (git autocrlf=true가 CRLF로 바꿈). 파이썬 치환은 `newline=''`로 읽고 `\n` 기준.
- `src/AdlibComposer.Android/%LOCALAPPDATA%` 폴더는 사용자 파일 — 지우지 말 것. v3.0.13부터 csproj가 그 폴더를 항목에서 빼므로 (`DefaultItemExcludes`) 안드로이드도 이 작업 트리에서 바로 빌드된다 (`dotnet build src/AdlibComposer.Android -c Debug`, PowerShell).
- 포팅 코드 머리 주석에 출처 · 라이선스. GPL 코드는 동작 참고만.

#### 2. 외부 코드 위치 (`_incoming/`, 커밋하지 않음)

| 폴더 | 쓰임 |
|---|---|
| `mame-master/src/mame/…` | 아케이드 보드 사운드 맵 · 칩 동작 (GPL-2.0+/BSD 섞임 — 맵은 사실 정보로 참고) |
| `libvgm-master` | VGM 칩 코어 (BSD 계열 많음) — OKI NMK112 읽기를 여기서 따름 |
| `hoot code` | hoot 원본 드라이버 규약 |
| `SMPSPlay-master` | 메가드라이브 SMPS (U3) |
| `pmdmini-master` · `98fmplayer-master` | PMD · PC-98 FM |
| **`modizer-master/libs/`** (2026-12-03 추가) | modizer 단독 형식 엔진: libxmp (모듈 로더 = m-3), libpixel (ORG = m-1), libkss (MBM = m-2), STSound (YM5/6), asap (SAP TYPE R), libvgm · libGME · libnsfplay · libnez · libfurnace · libsidplayfp · sc68 · uade · v2mplayer (V2M) · libopenmpt · highlyexperimental/theoritical (PSF/SSF) · libxsf · vio2sf · libwonderswan (WSR) · libgsf · libLazyusf · mdxplay · libpmdmini · libfmpmini · libeupmini · libpt3 · libzxtune · AHX · Adplug · gbsplay · libatariaudio · websid · libtim · libchpconv |

#### 3. 다음 단계 체크리스트

##### p4-e — 남코 NA-1 · NA-2 (C69 · C70 + C219) (v3.0.19) 끝
- 기판 `HootNamcoNa1.cs` (MAME namcona1.cpp): MCU 0800h 우편함 (68000 칸 4 쓰기 → IRQ0), 1000h C219 (LE), 2000h · 200000h 작업 RAM (바이트 주소 그대로 — MAME swapendian_int16은 낱말 → LE 변환일 뿐), 3000h RAM, C000h BIOS. 포트 4 bit 3 = 68000 리셋 풀기, 포트 5 bit 0 = bit 1. IRQ1 = 60Hz, 그때 F60h = 0 (MAME simulate_mcu). `Cpu/M37710.cs`에 `PortOut` 훅.
- hoot pcm = 68000 롬 공간 일부 (게임에 따라 프로그램 롬 ep0 또는 ep1, 200000h~ 데이터 마스크 롬) — hoot는 68000을 돌리지 않는 것으로 보임 (tinklpit · bkrtmaq는 게임 코드 롬이 빠짐). 그래서 라이브러리 흉내:
  ① 초기화 무늬 `33FC 001F 00EF FF1C 4238 0FBF` → 68000으로 세 번째 `move.b #3,$F72 · move.w #0,$3F8008` 뒤 bra까지 실행 (MCU 코드 조각 업로드, F60h 기다림). ② 적재: `move.b #n,$8F0` 앞 100h 안의 `lea/movea src,a0 · dst,a1 · move #n,d7` 블록 — 바퀴 수 (…FF면 n+1) × 고리 몸의 `22D8` 수 × 4 (긴 펼친 고리 = 4). 묶음은 롬 주소 차례, 겹치지 않는 블록만 보탬. 8F0h · 8F2h 값도 거기서. ③ 수직 귀선마다 FBFh 지움 · F72h bit 7 · 우편함 칸 4 (68000 vblank 처리). ④ 곡 = 요청 표 `move.w #(코드 << 8 | 40h),$08ss.w`에서 찾은 칸 (없으면 820h).
  - 순서 자료 뭉치: 머리 `xx00 xxxx xxxx 0000`, 12h부터 곡 코드마다 LE 포인터 (빈 곡 = 같은 포인터). knckhead는 장면마다 다른 뭉치를 실으니 곡이 든 묶음을 요청 때 골라 다시 실음. 프로그램 롬 없는 4항목은 `1200 … 0000` 머리 (1000h 경계)를 찾아 [Q − 50000h, Q + 10000h) → 20000h~ (다른 게임들의 배치와 같음), 초기화 업로드는 없이도 남.
  - xday2: hoot 목록은 dat2를 짝 · 홀 둘 다에 놓음 → dat3가 있으면 짝에 (MAME대로).
- 진단 (68000 전체 실행 시도 중 쓴 것): 68000 버스 (`Main68k`: 커스텀 키 · EEPROM · vreg · 레벨 4 인터럽트)는 그대로 둠. SelfTest `hootna1` (swcourt · knckhead · bkrtmaq; HOOT_SONGS · HOOT_PEEK · HOOT_WPEEK · HOOT_DIS 주소,개수,mx · HOOT_WATCH from,to[,pc] · HOOT_WR · HOOT_MAIL · HOOT_PC).
- 결과: 11항목 222곡 중 무음 knckhead 100h 넘는 코드 4개 (요청 방법 모름), fghtatck 0x13 (MCU 멈춤 — 데이터 롬만 있는 배치 짐작이 이 곡엔 틀린 듯), 거의 무음 fghtatck 0x15 · 0x1B · xday2 0x1C · 0x12 (짧은 효과 · 정비 모드로 보임). 넘침 몇 표본 → 레벨 0.8. 276 → 265. `HootArchive.Mark` → `94`.

##### p4-d — MN10200 + ZSG-2 · 타이토 ZN · G-Net ZOOM 보드 (v3.0.18) 끝
- CPU `Cpu/Mn10200.cs` (MAME mn10200.cpp: 레지스터 · 더하기/빼기 플래그 · 인터럽트 그룹 1~10 ICRL/ICRH · 바깥 IRQ0~3 엣지/레벨 · 8비트 타이머 10 + 분주기 2 · 포트 · 내부 입출력 00FC00h~). 명령 몸통 `Cpu/Mn10200.Ops.cs`는 `docs/genmn102.py`가 MAME execute_run을 그대로 옮긴 것 (형변환 → S8/S16/U16, 정수 조건 → B()). 사이클 = 25MHz ÷ 4. 바깥 IRQ 핀은 높음에서 시작 (0이면 첫 IRQ0 떨어짐 엣지가 안 먹힘).
- 새 칩 `Chips/Zsg2.cs` (MAME zsg2.cpp: 48채널, 4바이트 → 4표본, 강조 필터 · 저역 필터 · 램프, 출력 4개). TMS57002 (리버브 · 코러스)는 안 옮김: 바로 출력 (2 왼 · 3 오른)만 내고, 계수 갱신 큐만 흉내 (안 빔 → IRQ1).
- 기판 `HootTaitoZoom.cs` (MAME taito_zm.cpp): ROM 080000h, RAM 400000h, ZSG-2 800000h, TMS57002 C00000h, 공유 RAM E00000h, 포트 1 = PLOAD · CLOAD. G-Net (taitogn.cpp)은 롬이 16비트 플래시 덤프라 워드마다 바이트를 바꿈 (pgmflash 첫 워드 · sndflash 머리말 항목 3Ch로 확인).
- 곡 요청 (raystorm 085130h 폴링 루틴을 추적해 찾음): IRQ0 → 깃발, 주 루프가 공유 RAM [80h + n + 3] == 55h를 보고 [80h + n] 명령 · [81h + n] 곡 코드를 읽고 55h를 지움, n += 4. 명령 01h = 곡 재생.
- SelfTest `hootzoom` (MN10200 · ZSG-2 자체 검사 + raystorm · raycris, HOOT_SONGS · HOOT_TRACE · HOOT_SET 칸=값 · HOOT_BOOT · HOOT_SEC). 7항목 133곡 중 무음은 "Stop" 5개와 raystorm 0x00 (타이틀, 드라이버가 곡 0을 멈춤으로 봄 — hoot 쪽 다른 경로 모름, 남김)뿐. xiistag은 hoot 목록이 Stop 하나. 넘침 없음, 꼭대기 0.1~0.83. 283 → 276. `HootArchive.Mark` → `93`.

##### p4-c — 암호 V35 + YM2151 + GA20 · 아이렘 M92 · M107 (v3.0.17) 끝
- CPU: 새 코어 대신 있는 `Cpu/X86.cs` (286 리얼 모드)에 NEC 모드 `Cpu/X86.Nec.cs`: 명령 바이트 (접두어 포함, 피연산자 · 0F 둘째 바이트는 아님)를 표로 풂 (`OpcodeTable`), 0F 10h~1Fh TEST1 · CLR1 · SET1 · NOT1, ROL4 · ROR4, FINT (`Fint`), BTCLR (`SfrRead` · `SfrWrite`), BRKN · BRKS, AAM · AAD 즉치 무시. 명령 읽기는 `CodeRead` (V25는 명령을 늘 프로그램 공간에서 — FFFF0h 리셋 벡터가 SFR 창과 겹침). 레지스터 뱅크 명령 · 인터럽트는 세기만 (M92 15항목 모두 0). `Fetch16`은 이제 `Fetch8` 둘.
- 풀기 표 `Cpu/IremCpu.cs` (MAME irem_cpu.cpp, 모르는 칸 90h): hoot subtype 0 rtypeleo (firebarr도) · 1 inthunt · 2 gunforce · 3 bomberman · 4 lethalth · 5 dynablaster · 6 mysticri · 7 majtitl2 · 8 hook · 9 leagueman · 0Ah psoldier · 0Bh lethalth (gunforc2, MAME와 같게) · 0Ch dsoccr94.
- 새 칩 `Chips/IremGA20.cs` (MAME iremga20.cpp: 4채널 8비트, 00h = 끝, 표본율 = 클럭 ÷ 4).
- 기판 `HootIremM92.cs` (MAME m92.cpp sound_map): ROM 00000h~1FFFFh (code offset 0 = 짝, 1 = 홀), RAM A0000h~, GA20 A8000h (짝 주소), YM2151 A8040h · A8042h, 래치 A8044h (읽기 · 받음 쓰기), 답 A8046h, FFFF0h = ROM 1FFF0h. V35 = 바깥 14.318MHz ÷ PCK (PRC), 내부 RAM · SFR 창은 IDB (게임은 9Fh로 옮김), EXIC · TMIC · ISPR · FINT 우선도, 타이머 0 · 1 · 시간 기준. YM2151 타이머 플래그 → INTP0 (올라갈 때), 래치 → INTP1.
- 곡 요청 (gunforce 10ECh INTP1 처리 · 11DEh 큐 읽기를 `docs/necdis.py`로 역어셈블해 찾음): 래치 바이트는 A0280h 16칸 큐로; 드라이버는 00h를 받은 뒤부터 ([0319h] = FFh) 0 아닌 바이트를 명령으로 봄 → 00h 다음 곡 번호 (CPU가 받은 뒤 다음 바이트).
- 섞기: hoot 기본 opm_mix 120h · pcm_mix 2D0h = MAME 비 (0.4 : 1.0)라 기본값을 1로 보고 `OpmLevel` 0.75 · `PcmLevel` 1.2 (15항목 첫 곡 넘침 없음, 꼭대기 0.2~0.65).
- SelfTest `hootm92` (GA20 · NEC 자체 검사 + gunforce · rtypeleo, HOOT_SONGS · HOOT_PC · HOOT_PEEK · HOOT_WAV). 15항목 (16) 첫 곡 모두 소리, gunforce 11곡 모두 소리. 299 → 283. `HootArchive.Mark` → `92`.

##### p4-b — H8/3002 + C352 · 남코 System 12 · System 23 · Super 23 · Gorgon · ND-1 (v3.0.16) 끝
- 새 CPU `Cpu/H8300H.cs` (손으로: 레지스터 · 깃발 산술 · 해독 (첫 낱말 표 + 둘째 · 셋째 낱말 맞춤) · H8/3002 내부 RAM FFFD10h~FFFF0Fh · 인터럽트 제어기 (h8h_intc: ISCR · IER · ISR · ICR 우선도, IRQ0~5 = 벡터 12~17) · 16비트 타이머 ITU 5채널 (GRA · GRB · 넘침 인터럽트, 맞으면 지움) · 포트 · SCI는 늘 보낼 수 있음 (SSR 84h)) + `Cpu/H8300H.Ops.cs` (MAME h8.lst에서 `docs/genh8.py`로 만든 명령 몸통 264개 — 손으로 고치지 말고 다시 만들 것). 역어셈블 `docs/h8dis.py` (h8make.py d h 표 + 바이트 뒤바꾼 롬).
- 기판 `HootNamcoH8.cs` (MAME namcos12.cpp sub_program_map · namcos23.cpp s23h8rwmap · namcond1.cpp h8rwmap): System 12 · 23 = ROM 000000h~ (16비트 바이트 뒤바꿈), 공유 RAM 080000h~, C352 280000h (25.4016MHz ÷ 288), IRQ1 = 수직 귀선 동안; ND-1 = 공유 200000h, C352 A00000h (24.576MHz), IRQ5 펄스. hoot type system12에는 System 23 · Super 23 · Gorgon도 들어 있음 (같은 사운드 지도).
- 곡 요청 (tekken3 4030h 프레임 순회 · 4184h 처리를 역어셈블해 찾음): 공유 0100h + 2 × 트랙 낱말 (빅 엔디언)에 4000h | 번호 (11비트) → 드라이버가 8000h | 번호로 바꾸고 088000h 표의 3바이트 포인터로 시작. S22 BIOS와 같은 남코 드라이버 계열. 트랙 0만 씀.
- SelfTest `hooth8` (CPU 자체 검사 + finlflng · abcheck, 진단은 hootc352와 같음 + HOOT_TRACE 한 명령씩). "===== … =====" 머리줄 곡은 건넘.
- 35항목 (33 zip) 첫 곡 모두 소리. 334 → 299. `HootArchive.Mark` → `91`.

##### p4-a1 — M37702 + C352 · 남코 System 11 · System 22 · NB-1 (v3.0.15) 끝
- 새 CPU `Cpu/M37710.cs` (MAME m37710 그대로: M · X 깃발을 실행 중에 보는 한 분기표, B 누산기 42h 앞붙이, 89h 곱셈 · 나눗셈 · LDT · RLA, 블록 옮김, 내부 레지스터 포트 · 타이머 A/B (타이머 모드) · A-D · 인터럽트 우선도, 내부 RAM 80h~27Fh) + `Cpu/M37710Dis.cs` (진단 역어셈블러, MAME m37710op.h 표에서 뽑음). 새 칩 `Chips/C352.cs` (MAME c352.cpp v2.0), `Chips/C219.cs` (MAME c219_device — NA-1용으로 미리 만듦, 아직 안 씀).
- 기판 `HootNamcoC352.cs` (MAME namcos22 mcu_s22_program · namcos11 c76_map · namconb1): C352 2000h, 공유 RAM 4000h~BFFFh, BIOS C000h~ = bios 롬 C000h (pr1data.8k "S22-BIOS ver1.41" — 모든 게임 같음), 사운드 롬 200000h (System 11은 080000h · 280000h 거울), 포트 4 = 10h, IRQ0 · IRQ2 60Hz (반 프레임 어긋남). C352 클럭: S11 25.4016MHz, S22 24.576MHz, NB-1 24.192MHz, ÷288.
- 곡 요청 (BIOS D6F0h 순회 · D788h 처리를 역어셈블해 찾음): 공유 4000h + 2 × 칸 낱말에 4000h | 번호 (11비트), BIOS가 8000h | 번호로 바꾸고 210000h + [210000h] + 3 × 번호의 24비트 포인터로 시작. 칸 0만 씀.
- 사운드 롬 200000h = 5500h이면 BIOS가 200004h를 JSL (패치) — System 22 옛 게임 (ridgerac · gslugrsj 등)의 패치는 C74 내장 BIOS용이라 BE00h~BF78h에 코드를 베껴 ver1.41의 공유 RAM 점프표 (BEE2h~)를 덮고 C110h JMP (BF54h)에서 엉뚱한 곳으로 → 패치 표시를 숨김 (`HidePatch`).
- SelfTest `hootc352` (진단 HOOT_PC · HOOT_RAM · HOOT_PEEK 주소,길이 · HOOT_DIS 주소,개수 · HOOT_TRACE (엉뚱한 곳으로 뛸 때까지 한 명령씩) · HOOT_SONGS · HOOT_WAV). 첫 곡이 "Stop the Music"이면 건넘.
- 39항목 (S11 12 · S22 17 · NB-1 10) 첫 곡 모두 소리, tekken 52 · ridgerac 37 · gslugrsj 69곡 모두 소리. 373 → 334. `HootArchive.Mark` → `90`.
- 남김 **NA-1 11 (C69 / C70 "NSA-BIOS ver1.21" + C219)**: 사운드 자료가 68000 프로그램에 있고 68000이 작업 RAM에 옮겨 우편함 (800h~, 68000 쓰기 offset 4 → IRQ0)으로 명령; hoot는 게임마다 `subtype` (0~0Ah)으로 따로 다룸 → 68000까지 돌리거나 게임마다 HLE가 필요.

##### bshark · spacegun — 타이토 Z 시스템 Battle Shark · Space Gun (v2.5.50) 끝 (P2 → P3 넘어온 것)
- 사운드 맵 (MAME taito/taito_z.cpp bshark_cpub_map): 사운드 Z80 없음 — 서브 68000 (CPU B, 12MHz)이 YM2610 (8MHz, 600000h~600007h 낱말 아래 바이트: 주소 0 · 데이터 0 · 주소 1 · 데이터 1)을 직접. ROM 000000h~07FFFFh (hoot code0 = 짝 바이트 c34_74 · 75, code1 = 홀 바이트 c34_72 · 73), RAM 108000h~10BFFFh, 메인과 나눈 RAM 110000h~113FFFh, 팬 400000h, 도로 칩 800000h, 수직 귀선 IRQ4 (HOLD). 40000Ah 읽기 (MAME도 모름)는 FFh.
- 곡 요청 (hoot.exe 타이토 Z 클래스: 형식 문자열 "spacegun" = 0 · "bshark" = 1, 4FEC50h에서 고름; 메모리 배열 +80000h = 100000h): 부팅 뒤 [112DC0h] = 3, [112E8Eh] = 00112E4Fh, [112E92h] = 00112E4Eh, [112E4Eh] = EFh. 명령 = [112E95h] (읽기 포인터 아래 바이트) + 1 (8Eh 넘으면 4Eh) 칸 = 112DFFh + 칸에 코드, [112E91h] = 칸.
- `HootTaitoZ.cs` (스스로 도는 칩, YM2610 = `OpnChip`, hoot opnb_mix). SelfTest `hoottaitoz` (진단 HOOT_PC · HOOT_RAM (나눈 RAM 읽기) · HOOT_REGS (YM2610 레지스터) · HOOT_SONGS · HOOT_WAV).
- spacegun (MAME spacegun_cpub_map: ROM 000000h~03FFFFh, RAM 20C000h~20FFFFh, 나눈 RAM 210000h~21FFFFh, TC0510NIO 800000h, YM2610 C00000h, 팬 C20000h, 총 E00000h, ADC F00000h — I/O 쓰기는 버림): hoot 롬 패치 B74h = 4E71h (8DBEh 깃발 검사 → 매 프레임 명령 처리), B9Eh = 60h (롬 합계 [3FFFCh] 없으면 0x82 프레임 뒤 리셋하는 곳을 건넘). 곡 = 한 프레임 동안 [210DC0h] 낱말 = 코드, 다른 프레임은 00EFh (명령 큐 20FC00h → C0h 이상은 따로). 부팅이 길어 (롬 합계 + RAM 시험, 곡 작업은 2.1초쯤부터) 2.5초 돌림.
- zip → hoot 항목: `HootArchive` `ArchiveRx` · `HootLists`가 `archive="…"`만 읽어 `archive = "…"` (빈칸)으로 쓴 21항목 (taito galastrm · raystorm · spacegun …, capcom 1942 · pokonyan, atlus pwrinst2, seibu cshooter, success psyvaria · psyvarrv, sunsoft ikki 등)이 zip을 열어도 안 보였음 → `\s*=\s*`.
- 곡마다 (8초): bshark 12 · spacegun 17 모두 소리 (봉우리 0.06~0.39 · 0.05~0.37). 375 → 373. `HootArchive.Mark` → `89`.

##### p3-f — VGM 재생기에 새 칩 (v2.5.49) 끝 — P3 끝
- `Audio/VgmPcmChips.cs`: hoot 보드에서 쓰던 칩 엔진을 `ISoundChip`으로 감쌈 (칩 표본율 → 44.1kHz 선형 보간). 명령 · 블록 번호는 VGM 1.71 명세 (libvgm vgmplayer_cmdhandler 표로 확인, 코드는 안 옮김).
  - YMF278B: 머리말 60h, D0h pp aa dd (pp 0 · 1 = FM 뱅크, 2 = PCM), ROM 블록 84h (전체 크기 = ROM 크기), RAM 블록 87h는 ROM 뒤에 (MoonSound 방식 0; 방식 1 주소 바꿈은 안 함). FM은 49,516Hz로 보간해 섞음.
  - YMZ280B: 68h, 5Dh aa dd, ROM 86h.
  - MultiPCM: 88h, B5h aa dd (aa = 칩 포트 0 · 1 · 2), C3h cc ll hh 세가 뱅크 (cc 3 + ll bit3 꺼짐 = 1MB Model 1, 아니면 512KB 낮은 · 높은 Multi 32 — 100000h 위 주소를 읽을 때 바꿈), ROM 89h.
  - X1-010: D8h, C8h mm ll dd, ROM 91h.
- `VgmFormat`: 네 클럭을 읽고 "지원 안 함" 목록에서 뺌, 칩 이름 · HasOther. `VgmPlayer`: 칩 만들기 · 명령 · ROM 블록.
- 안 넣은 것: SCSP (VGM C5h — 68000 없이 레지스터만 오는 VGM은 드묾), RF5C400 · VLM5030 (VGM 명령 없음), K005289 (VGM 1.72 새 명령 42h · RAM C3h — 지금 VGM 판독기가 1.71 기준).
- SelfTest `vgmpcm`: 칩마다 합성 VGM (ROM 블록 + 키 켬) → 칩 이름이 요약에 있고 소리 남.
- hoot 항목 수는 그대로 375 (VGM만).

##### p3-e4 — YMF278B · 풍기 FG-3 Asura Blade (v2.5.48) 끝
- `Chips/Ymf278bPcm.cs`: ymfm_pcm.cpp (BSD-3, Aaron Giles) + ymfm_fm.ipp `attenuation_to_volume` · `attenuation_increment` 표를 옮김. 24채널, 표본율 = 클럭 / 768 (44.1kHz). 파형 머리 12바이트 (형식 8 · 12 · 16비트, 시작 · 되풀이 · 끝, LFO · ADSR · AM), 384번부터는 02h 헤더 뱅크. 엔벨로프 = 표본 둘에 한 번, TL은 키 켤 때 7Fh에서 표본마다 −38 / +19로 다가감 (02h bit0 = 바로), 팬 · 출력 채널 비트 (DO1), 의사 잔향, 메모리 읽기 · 쓰기 (03h~06h). 옥타브 −8 시프트는 ymfm에서 정의 안 됨 → 오른쪽 1.
- `Chips/Ymf278b.cs`: 포트 0 · 2 · 4 = FM 뱅크 0 · 1 · PCM 주소, 1 · 3 · 5 = 데이터, 읽기 0 = 상태, 5 = PCM 데이터 (02h는 | 20h). NEW2 (105h bit1) 전엔 PCM 쓰기 무시. FM = 이 저장소 `Opl3Emulator` (FM 표본율 클럭 / 684 = 49,516Hz로 보간 — 49,716Hz 칩을 이 비율로 돌려 음높이 맞춤). 타이머 (ymfm engine_mode_write): 04h bit7 = 깃발만 지움 (타이머는 그대로 돎), 아니면 bit6 · 5 = 깃발 지움, bit0 · 1 = 켬 / 끔, IRQ = 깃발 & ~(04h & 78h). 섞기 DO2 = (FM × F8h + PCM × F9h 표) / 2048 + DO1.
- `HootFuuki.cs` (MAME fuuki/fuukifg3.cpp sound_map): Z80 6MHz, ROM 0000h~5FFFh, RAM 6000h~6FFFh, 나눈 RAM 7FF0h~7FFFh, 8000h~FFFFh = srom 32KB 뱅크 (포트 00h), YMF278B 포트 40h~45h, IRQ = YMF (IM 1). 부팅: 사운드가 7FF0h = CDh를 쓰고 AEh를 기다림 → 바로 답함. 곡 = [7FF1h] 코드, [7FF0h] = A0h | 상위 (본 고리 0383h, 받으면 0으로; B0h · C0h · 7FF2h~ 효과음 칸은 안 씀). PCM ROM = pcm.u6 4MB.
- 처음엔 04h = 80h (IRQ 깃발 지우기)에서 타이머를 멈춰 박자가 안 갔음 → 위 ymfm 규칙으로 고침.
- SelfTest `hootfuuki`: 칩 (타이머 1 → IRQ · 80h로 지움, PCM 사각파 키 켬 → 소리, 끄면 조용) + asurabld 첫 곡 (진단: HOOT_ZIP · HOOT_SONGS · HOOT_PC · HOOT_WAV).
- 곡마다 (HOOT_SONGS, 8초): asurabld 41 모두 소리 (봉우리 0.12~). 376 → 375. `HootArchive.Mark` → `88`.
- ES5505 정리: 남은 안 됨 목록에 ES5505 항목 없음 (타이토 F3 · `Chips/Es5505`로 이미 됨) — 할 일 없음.

##### p3-e3 — K005289 · 코나미 GX400 (Gradius · Galactic Warriors · Twinbee · Konami GT) (v2.5.47) 끝
- `Chips/K005289.cs`: MAME k005289.cpp (BSD-3, Bryan McPhail)를 옮김. 채널 2, 파형 PROM (채널마다 256바이트 = 32 표본 × 8), LD1 · LD2 = 주소 버스 12비트 (0FFFh − 주소 = 피치), TG1 · TG2 = 피치를 주파수로, 파형 번호 · 볼륨 = AY 포트. 클럭마다 걸음 → 구간 평균.
- `HootKonamiGx400.cs` (MAME konami/nemesis.cpp gx400_sound_map · sound_map): Z80 14.31818MHz / 8, AY-3-8910 × 2 (AY1 E006h · E106h · E086h, 포트 A 읽기 = 타이머 (사이클 / 512); AY2 E005h · E405h · E205h, 포트 A · B 쓰기 = K005289 채널 0 · 1), 래치 E001h (IRQ HOLD), LD1 A000h~AFFFh · LD2 C000h~CFFFh, TG E003h · E004h. 섞기 = hoot psgp_mix 80h · psgs_mix 5Fh · k5289_mix 100h.
  - Bubble System (gradius · gwarrior · twinbee · BIOS): 부트 ROM 0000h~1FFFh, 나눈 RAM 4000h~7FFFh, 수직 귀선 NMI. 부트 ROM이 램 검사로 4000h~7FFFh를 지우므로 1초 돈 뒤 버블 데이터 (바이트 엇갈림 둘, hoot bubble_offset부터 4000h바이트)를 옮기고 [4000h] = 1, 메인 ↔ 사운드 7FFCh 손잡기 대신 SP = 7FFAh · PC = 0220h (7E00h~ 지우기 → [4004h]로). IRQ는 0038h → [4002h].
  - Konami GT: ROM 0000h~3FFFh, RAM 4000h~47FFh, NMI 없음.
  - VLM5030 (8000h 음성 RAM)은 메인 CPU가 채우므로 뺌.
- SelfTest `hootgx400`: 칩 (사각 PROM → ±값, 주파수 = 클럭 / (32 × (피치 + 1))) + 실제 zip 5항목 첫 곡 (진단: HOOT_ZIP · HOOT_SONGS · HOOT_PC · HOOT_WAV).
- 곡마다 (HOOT_SONGS, 8초): gradius (BIOS 포함) 15 / 15, gwarrior 15 / 15, twinbee 15 / 16 (0x8A 조용), konamigt 7 / 7. 381 → 376. `HootArchive.Mark` → `87`.

##### p3-e2 — VLM5030 · 코나미 Rock'n Rage · Double Dribble (v2.5.46) 끝
- `Chips/Vlm5030.cs`: MAME vlm5030.cpp (BSD-3, Tatsuyuki Satoh) + tms5110r.hxx `vlm5030_coeff` (디캡 계수표)를 옮김. 핀 RST (H→L = 매개변수: 2400 · 4800 · 9600bps 보간, 빠르기 8단, 피치 ±8) · ST (L→H = BSY 켬, H→L = 시작: 간접 = ROM 표 [래치 & FEh + (래치 & 1) << 8], VCU = 직접 주소) · BSY. 프레임 6바이트 (피치 5 · 에너지 5 · K1~K10 6 · 5 · 4 · 4 · 3 × 6비트), 첫 바이트 bit0 = 조용 / 끝. 유성 = 피치마다 펄스, 무성 = 잡음, 10차 격자 필터 / 512. 표본율 = 클럭 / 440.
- `HootKonamiVlm.cs` (스스로 도는 칩, 44.1kHz로 보간해 섞음):
  - Rock'n Rage (MAME konami/rockrage.cpp): MC6809E 1.5MHz, VLM 데이터 2000h · 바쁨 3000h · 핀 4000h (bit1 RST · bit0 ST), 래치 5000h (IRQ, 읽으면 내림), YM2151 6000h (IRQ 선 없음 — 프로그램이 상태 bit1 = 타이머 B를 돌려 봄), RAM 7000h. 곡 코드만으론 연주 깃발 ($7035)이 서지 않아 1/60초 뒤 3Ch를 더 보냄 (3Bh도 같은 소리).
  - Double Dribble (MAME konami/ddribble.cpp audiocpu_map): MC6809E 1.536MHz, 0000h~07FFh = 서브 CPU와 나눈 RAM: $0000 = 명령 코드 · $0001 = 새 명령 깃발 (사운드 CPU가 지움), $0002 · $0003 = 음성. 부팅 때 $0002 = 1 → 서브 CPU가 지우길 기다림 (흉내). YM2203 1000h (상태 = 타이머 깃발), SSG 포트 A 쓰기 = VLM 제어 (bit6 RST · bit5 ST · bit4 VCU · bit3 음성 ROM 64KB 뱅크), 포트 B 읽기 = 바쁨 (MAME처럼 임의 값), VLM 데이터 3000h.
  - 섞기: MAME 비율 그대로 크게 (YM2151 0.9 · VLM 1.8, YM2203 0.75 · VLM 3.0).
- SelfTest `hootvlm`: 칩 (유성 프레임 10 → 펄스, 끝나면 BSY 내림) + rockrage · ddribble 첫 곡 (진단: HOOT_ZIP · HOOT_SONGS · HOOT_PC · HOOT_RAM · HOOT_TRACE · HOOT_POST · HOOT_WAV).
- 곡마다 (HOOT_SONGS, 8초): rockrage 32 모두, ddribble 10 / 11 (0xFE Credit Inserted만 조용; National Anthem은 음성 7번). 383 → 381. `HootArchive.Mark` → `86`.
- 남음: jailbrek · yiear (사운드 CPU 없음 — 메인 CPU 게임 프로그램에 hoot 게임별 클래스), 이미 도는 hyperspt · trackfld · sbasketb · salamander 보드에 음성 더하기.

##### p3-e1 — 아케이드 YM2608: Hatris · Tail to Nose · World Cup '90 (v2.5.45) 끝
- `HootYm2610Board.cs`에 YM2608 배치 셋 (`Layout.Opna`: VGM 0x56 · 0x57, rom type pcm = ADPCM 블록 81h, 리듬은 칩 안 ROM):
  - Hatris (MAME vsystem/pipedrm hatris_state): Z80 14.318MHz/4, ROM 0000h~77FFh, RAM 7800h, YM2608 포트 00h~03h (08h~0Bh 거울), 래치 04h, 받음 05h (bit0 읽기 · 쓰기 = 확인). MAME 주석대로 NMI 선 없음 → 프로그램이 받음 포트를 돌려 봄 (`NoNmi` · `PendingPort`).
  - Tail to Nose (MAME vsystem/tail2nos): Z80 5MHz, 래치 07h (NMI, 쓰기 = 받음), YM2608 쓰기 08h~0Bh, 읽기 18h~1Bh는 MAME에서 꺼 둠 (→ 0), 뱅크 8000h = YM2608 SSG 포트 B (레지스터 0Fh) & 1 × 32KB (영역 10000h부터, `BankFromSsgB`).
  - Tecmo World Cup '90 (MAME tecmo/wc90): Z80 4MHz, ROM 0000h~BFFFh, RAM F000h, YM2608 메모리 F800h~F803h · 래치 FC10h (`MemYm` · `MemLatch`, NMI).
- YM2608 29h (IRQ 켬) bit0 · 1을 따름 — 끈 타이머 깃발로 IRQ가 몰리던 것 (tail2nos 0x14) 고침.
- SelfTest `hoot2610`에 hatris · tail2nos · wc90. 곡마다 (HOOT_SONGS, 8초): hatris 4 · tail2nos 23 · wc90 37 모두 쓰기 있음 (tail2nos 0x0B만 FM · SSG 키 없음). 386 → 383. `HootArchive.Mark` → `85`.

##### p3-d2 — X1-010 · 세타 계열 (v2.5.44) 끝
- `Chips/X1010.cs`: MAME x1_010.cpp (BSD-3, Luca Elia)를 옮김. 16음, 레지스터 8바이트씩: 상태 (bit0 키 온 · bit1 파형 · bit2 되풀이), 볼륨 (PCM) / 엔벨로프 번호 (파형), 주파수, 시작 · 끝 (PCM ×1000h). 파형 = 레지스터 공간 1000h~, 엔벨로프 = 0080h~. 표본율 = 클럭 / 512, 출력 = Σ 표본 × 볼륨 / 256.
- `HootSeta.cs`: hoot.exe 세타 클래스 (26게임 switch 표, 게임별 패치 · 지도 필드)를 옮김. 메인 68000 (16MHz, metafox · drgnunit · wits 8MHz) 게임 프로그램 + hoot 패치: 본 고리 = `bra *` (60FEh), IRQ 감싸개 (48e7…), E00000h 명령 처리기 → 게임의 소리 함수. 곡 요청 = E0000Dh에 코드, 그리고 예외 (처리기로). 지도: RAM (게임별 900000h · F00000h · 100000h · 200000h), ROM 2MB (LOAD16_BYTE 짝 · 혼자면 낱말 바이트 바꿈), 확장 E00000h 4KB, X1-010 (100000h · C00000h · D00000h). IRQ = 수직 귀선 60Hz (레벨 = 감싸개를 가리키는 벡터) 또는 uPD71054 카운터 0 (1MHz 셈, madshark · magspeed C00000h · msgundam D00000h, 레벨 4).
- 섞기: X1-010 표본을 44.1kHz 구간마다 평균, pcm_mix / 100h.
- SelfTest `hootx1010`: 칩 (PCM 사인 244Hz · 왼쪽만 · 끝에서 키 꺼짐 · 파형 + 엔벨로프) + daioh · madshark · metafox 첫 곡 (진단: HOOT_ZIP · HOOT_SONGS · HOOT_CODES · HOOT_PC · HOOT_WAV · HOOT_WAIT · HOOT_SECONDS).
- 곡마다 (HOOT_SONGS, 6초): atehate · metafox · drgnunit · stg · daioh · wits · madshark · magspeed · msgundam 154곡 중 153 소리 (metafox STOP만 조용). 395 → 386. `HootArchive.Mark` → `84`.
- 남음: blandia (hoot 표에 명령 처리기 없음, 게임의 소리 함수 [$300B1A]는 채널 0 효과음 하나만 — 곡 경로 못 찾음; MAME 표본 뱅크 500003h bit3~5 × 40000h), seta2 (grdians · gundamex · myangel · myangel2 — TMP68301 타이머 · 인터럽트 + X1 뱅크 8 × 20000h, hoot 패치는 풀어 둠), utoukond (Z80 + YM3438 + X1-010, 다른 클래스).

##### p3-d1 — YMZ280B · 케이브 · Battle Bakraid (v2.5.43) 끝
- `Chips/Ymz280b.cs`: MAME ymz280b.cpp (BSD-3)를 옮김. 8음, 형식 1 = 4비트 ADPCM · 2 = 8비트 · 3 = 16비트 PCM, 시작 · 되풀이 시작 · 되풀이 끝 · 멈춤 주소 (니블 단위), 되풀이 (ADPCM은 첫 되풀이 시작의 신호 · 걸음을 기억), 멈춤에 닿으면 끄고 상태 비트 → IRQ (FEh 마스크 · FFh bit4), FFh bit7 = 키 온 켜기. 내부 표본율 = 클럭 / 192, 음마다 (fnum + 1) / 512 걸음으로 표본을 뽑아 앞 · 뒤 선형 보간, 끝난 음은 15/16씩 0으로 (MAME 램프). 상태 읽기 = 지움.
- `HootCave.cs` — 케이브 (driver cave): MAME atlus/cave.cpp 보드엔 사운드 CPU가 없다 → 메인 68000 16MHz 게임 프로그램을 돌림. hoot.exe 케이브 클래스 (형식 비교 순서 = 게임 번호, 게임별 switch 표)의 ROM 패치를 그대로 옮김: 본 고리 자리에 `lea $7F0000,a6; move #$2000,sr; 고리: tst.w (a6); bne; clr.w (a6); bra` + 코드 `move.w 4(a6),d0` → 게임의 소리 함수 (ddonpach는 깃발 둘: 7F0000h BGM · 7F0002h 효과음). gaia는 29CAh = RTS도. 우편함 깃발은 읽으면 0. 68000 clr.w는 읽고 쓰므로 (깃발이 tst와 clr 사이에 오면 지워짐) 요청은 CPU가 고리의 tst.w에 올 때 넣는다. 지도 (게임별, hoot와 같음): RAM 100000h (guwange 200000h · korokoro 300000h · crusherm 340000h), YMZ280B 300000h (guwange 800000h · korokoro · crusherm 240000h), IRQ 원인 800000h (guwange 300000h · uopoko 600000h · korokoro 1C0000h · crusherm 300000h; +4를 읽으면 수직 귀선 IRQ 지움), 나머지 읽기 FFFFh. 수직 귀선 = 15625 / 271.5 Hz, IRQ 레벨 1 (korokoro · crusherm 2), YMZ280B IRQ도 같은 줄. ROM = LOAD16_BYTE 둘 또는 낱말 바이트 바꿈 하나 (korokoro · crusherm). YMZ280B 16.9344MHz (gaia 16MHz).
- Battle Bakraid (driver eighting, MAME toaplan/raizing_batrider.cpp): Z80 5.333MHz, ROM 0~BFFFh, RAM C000h~, 포트 48h · 4Ah = 래치 (NMI 처리기가 (래치0, 래치1) 쌍을 C080h 큐에 넣음), 46h = NMI 지움, 80h · 81h = YMZ280B, IRQ 444Hz (RST 38h = 박자 셈). 곡 요청 = (1, 곡 코드) + NMI.
- 섞기: YMZ280B 내부 표본을 44.1kHz 구간마다 평균, pcm_mix / 100h (bbakraid 80h).
- SelfTest `hootymz`: 칩 (8비트 사인 441Hz · fnum 127 · 16비트 · 팬 1 · ADPCM 끝 IRQ) + ddonpachj · gaia · korokoro · bbakraid 첫 곡 (진단: HOOT_ZIP · HOOT_SONGS · HOOT_PC · HOOT_TRACE · HOOT_WAV · HOOT_WAIT · HOOT_SECONDS).
- 곡마다 (HOOT_SONGS, 6초): gaia 21 · korokoro 2 · crusherm 1 · uopoko 14 모두, guwange 141 / 142, bbakraid 17 / 18, ddonpach 160 / 256 (range 0~FFFh를 256까지 — 빈 코드). 402 → 395. `HootArchive.Mark` → `83`.

##### p3-c — MultiPCM · 세가 Model 1 사운드 보드 · System Multi 32 (v2.5.42) 끝
- `Chips/MultiPcm.cs`: MAME multipcm.cpp + gew.cpp (BSD-3)를 옮김. 28슬롯 (슬롯 번호 0~31 중 7 · 15 · 23 · 31 없음), 악기 머리 12바이트 (시작 · 형식 bit22 = 12비트 · 되풀이 · 끝 · LFO · 엔벨로프), 앞 · 뒤 표본 선형 보간, 엔벨로프 4단 (키 비율), LFO, 총 레벨 보간, 팬 16단계 (8 = 끔, 7 · 9 = 한쪽 끔). 표본율 = 클럭 / 224 (10MHz → 44.64kHz). 표본 읽기는 `ReadByte` (보드가 뱅크).
- `HootSegaMultiPcm.cs` — 칩 셋 (YM3438 = `OpnChip` YM2612, MultiPCM 1~2)을 각자 표본율로 돌려 44.1kHz로 선형 보간해 섞음 (MAME 경로 크기: Model 1 FM 0.30 · PCM 0.5, Multi 32 FM 0.15 · PCM 0.35). YM3438 타이머 A · B와 상태 읽기는 보드가 셈.
- Model 1 사운드 보드 (MAME shared/segam1audio.cpp, type model2: vf · wingwar · daytona · vcop): 68000 10MHz, ROM 0~3FFFFh (낱말 바이트 바꿈) + 80000h~ 거울, UART C20000h (8251: 모드 → 명령, RxE = bit2, 받으면 IRQ2, 한 바이트 = 10비트 / 31250bps), MultiPCM C40000h · C60000h + 뱅크 C50000h · C70000h (100000h~1FFFFFh 창 = 1MB × 4), YM3438 D00000h (IRQ 선 없음), RAM F00000h. 곡 요청 = UART로 [pre_cmd (A0h)][코드 위 바이트][코드 아래 바이트] — Model 2 · 3 SCSP 드라이버와 같은 Ax 명령, 뱅크 10h = BGM. 드라이버는 키 온마다 C00001h (MAME에 없음)를 읽음 → 0.
- System Multi 32 (MAME segas32.cpp multi32_sound_map, type system_multi: orunners · scross · titlef · harddunk): Z80 8.05MHz, ROM 0~9FFFh + A000h 뱅크 (포트 A0h), MultiPCM C000h (뱅크 포트 B0h: 아래 3비트 = 100000h~, 위 3비트 = 180000h~, 512KB 단위, scross는 둘 다 아래 3비트), YM3438 포트 80h (타이머 → RST 38h), 공유 RAM E000h~. 드라이버 (넷 모두 같은 틀)는 MIDI 음원 (포트 F0h · F1h = 8251식 UART에서 받는 바깥 MIDI, MAME는 F1h만 더미) + 내부 시퀀서 둘: 본 고리 (orunners 41F2h)가 E700h · E800h를 보고 곡 표 (44DBh)로 시작. hoot 곡 코드 → E700h. 초기화 끝 = E740h ≠ 0. 노래는 팬 7 (한쪽)으로 한 캐비닛에 보내므로 모노로 섞음. System 32 쪽 (`HootSegaSystem18`)의 E000h 큐와 다름.
- SelfTest `hootmpcm`: 칩 (사인 446Hz · 옥타브 · 12비트 · 키 끄기 · 팬) + vf · orunners 첫 곡 (진단: HOOT_ZIP · HOOT_SONGS · HOOT_PC · HOOT_WAV · HOOT_WAIT · HOOT_SECONDS · HOOT_SLOTS).
- 곡마다 (HOOT_SONGS, 6초): 8게임 284곡 중 무음은 "Stop the Music" 여덟뿐. FM (YM3438) 키 온은 6초 안 어느 곡에서도 못 봄 — 이 드라이버들에서는 타이머로만 쓰는 듯. 410 → 402. `HootArchive.Mark` → `82`.

##### p3-b — RF5C400 · 코나미 Hornet · GTI Club (v2.5.41) 끝
- `Chips/Rf5c400.cs`: MAME rf5c400.cpp (BSD-3)를 옮김. 채널 32 · 16비트 / 8비트 아래 · 위 · 음수 ^7FFFh · 엔벨로프 (MAME의 실험 표) · 팬 sqrt (47h 이상 = 0) · 볼륨 4.5dB/16 · 위치 읽기 (09h) · 바깥 메모리 쓰기. 표본 메모리 = 리틀 엔디언 낱말 (ROM_LOAD 그대로). 출력 0 · 1만 (효과 보냄 2 · 3은 보드가 안 이음).
- `HootKonamiHornet.cs` (MAME hornet.cpp · gticlub.cpp sound_memmap): 68000 16MHz, ROM 0~7FFFFh (낱말 바이트 바꿈), Hornet RAM 100000h · RF5C400 200000h (480000h · 4C0000h 쓰기 무시), GTI Club RAM 200000h · RF5C400 400000h, K056800 300000h 홀수 바이트, 타이머 켬 500000h (bit0 = 0) · 받음 600000h. IRQ1 = 128표본마다 (344.5Hz), IRQ2 = K056800.
- 곡 요청: gradius4 IRQ2 처리 (1040h)가 사운드 쪽 레지스터 4를 0으로 (받음) → 레지스터 0~3을 4바이트 큐 (100004h~, 색인 100404h)에 → 레지스터 4 = 1. 첫 바이트 FFh · FCh는 특수 명령. hoot 코드 0x01010000 = [01][01][00][00] (위 바이트부터). 부팅 = K056800 인터럽트가 켜질 때까지 + 적어도 1초 (켜기 전 요청은 사라짐).
- hoot pcm_mix (100h · 120h · 160h · 1B0h)를 출력 크기 (÷100h)로. thunderh는 taito.xml에 있지만 driver = konami gticlub.
- SelfTest `hoothornet`: 칩 (사인 441Hz · 빠르기 2배 · 8비트 · 키 끄기 · 팬) + gradius4 · gticlub 첫 곡 (진단: HOOT_ZIP · HOOT_SONGS · HOOT_PC · HOOT_WAV · HOOT_WAIT · HOOT_SECONDS).
- 곡마다 (HOOT_SONGS, 6초): 12게임 213곡 모두 소리 (최고값 0.05~0.67). 422 → 410. `HootArchive.Mark` → `81`.

##### p3-a — SCSP · 세가 Model 2A · 3 (v2.5.40) 끝
- `Chips/Scsp.cs`: MAME scsp.cpp · scspdsp.cpp (BSD-3)를 옮김. 슬롯 32 · 엔벨로프 · LFO · FM 고리 버퍼 · DSP (128단계) · 타이머 A/B/C (표본 단위) · MIDI 입력 FIFO (MIBUF 읽기 = 한 바이트) · DMA. 인터럽트는 `IrqLines` 비트 (SCILV로 고른 수준, 68000 자동 벡터). 표본율 44.1kHz = 출력 표본 하나에 68000 256클럭.
- `HootSegaScsp.cs` (MAME model2.cpp model2_snd · model3.cpp model3_snd): RAM 0~7FFFFh (= SCSP 메모리), 레지스터 100000h (Model 3 #2 = RAM 200000h · 레지스터 300000h), 프로그램 600000h, 표본 800000h~ (Model 3 뱅크 = 400001h bit4). ROM은 낱말 바이트 바꿈. 리셋 때 ROM 처음 16바이트를 RAM으로.
- 곡 요청: 메인 → UART → SCSP MIDI 입력 (한 바이트 = 10비트 / 31250bps). 사운드 프로그램 (srallyc 600582h · vf3 600594h, 수준 3)은 MIDI를 큐에 넣고 본 고리에서 상태 위 4비트로 나눈다 — 8x · 9x · Bx · Cx · Ex = 트랙 (채널), **Ax = 소리 명령**: [A0h][뱅크][곡], 뱅크 10h = BGM (곡 수가 hoot 목록과 맞음), 11h~ = 효과음 · 목소리, 60h/70h~ = 체계 명령. 뱅크 표 두 모양 (srallyc · rchase2 = 긴 포인터 `0C00 0070 6400 … 49F9`, 나머지 = 낱말 오프셋 `0440 0010 2879`). hoot 코드 위 바이트 = 뱅크 (10h 이상 그대로: pltkids · vf2 1000h~, 아래면 10h + : gunblade · harley · lemans24 1xxh).
- 부팅: SCIEB에 MIDI가 켜질 때까지 + 적어도 4초 — manxtt는 MIDI를 켜고 MIBUF를 비운 뒤에도 muls 지연 고리 (6012F6h)를 돌고 큐를 다시 비워 3.6초 전에 보낸 명령은 사라짐.
- 출력 ×2 (`OutputGain`). hoot pcm_mix · pcm1_mix 옵션은 게임 사이 크기와 맞지 않아 안 씀. srallyc는 DSP 프로그램을 안 싣고 DISDL 3만 써서 작음 (메인 CPU가 음량 CC를 보낼 수 있음 — 확인 못 함).
- 곡 목록 (titlelist)이 없는 dirtdvls · magtruck · skichamp는 형식만 됨 (뱅크 10h에 17 · 30 · 20곡이 있음 — 목록을 만들면 들을 수 있음).
- SelfTest `hootscsp`: 칩 (사인 441Hz · 옥타브 · 8비트 · 키 끄기 · 타이머 A · MIDI FIFO) + srallyc · vf3 첫 곡 (진단: HOOT_ZIP · HOOT_SONGS · HOOT_PC · HOOT_DSP · HOOT_WAV · HOOT_PRE · HOOT_WAIT · HOOT_SECONDS).
- 곡마다 (HOOT_SONGS, 6초): 30게임 625곡 중 소리 없는 것은 정지 명령 둘 (vf2 1000h · rchase2 20h)뿐. 전체 SelfTest passed=1982 failed=0.
- 455 → 422. `HootArchive.Mark` → `80`.

##### m-3c — MED · OctaMED (v2.5.39) 끝
- `XmpLoaders.Med`: libxmp mmd1_load (MMD0 · MMD1 · MMDC 압축) · mmd3_load (MMD2 · MMD3) · mmd_common (효과 번역 · 빠르기). 주문 = MMD0/1 playseq, MMD2/3 첫 PlaySeq. 블록 줄 수 그대로 (3200 · 9999줄까지).
- 빠르기: MED 틱 = 2.64 × 0.25 ÷ 빠르기 초 → XM BPM = 빠르기 × 10 ÷ 2.64 (33 → 125), BPM 방식 × 박자 길이 ÷ 4, 8채널 = 표 그대로. 255를 넘을 수 있어 재생기의 BPM 위 끝을 `Kind`가 있는 모듈만 1000으로.
- 표본 악기만: 옮김 36 + strans (MMD3 · 확장 표본 −24), MMD0~2는 3옥타브 감기 (확장 표본 5) → 악기의 `KeyNote`. 재생기는 이제 XM에도 KeyNote를 씀 (XM은 KeyNote = 음이라 그대로). 16bit · 스테레오 (왼 · 오를 섞음) · 긴 되풀이 (V7) · 핑퐁 · 끈 악기.
- 남김: 신스 · 하이브리드 · IFF 옥타브 악기 (소리 없음), 옛 MED2 · MED3 · MED4 (med2 · med3 · med4_load.c), hold · decay.
- SelfTest `xmp`에 MMD1 손 파일 (MED 음 13 = C-2 → 261Hz).

##### m-3b — OKT · AMF · DBM · GDM (v2.5.38) 끝
- 같은 `XmpLoaders`에 더함: okt · amf · dbm · gdm 로더 (IFF 덩이 OKT · DBM = id + 크기 BE32).
- OKT: CMOD 나눈 채널 (4 → 최대 8), 7bit 표본 (방식 0 · 2)은 ×2, 효과 표 (아르페지오 3 · 4 · 5 → XM 0xx, 음 미끄럼은 버림). AMF: 트랙 표 (0 = 빈 트랙) → 패턴, 1.0 초기판 (되풀이 끝 없음) 검사. DBM: 악기 → 표본 (악기마다 KeySample), 볼륨 · 팬 봉투 (DBM 3은 팬 ÷ 4 + 32), 32bit 표본은 건너뜀. GDM: 채널 수 = 패턴 훑기, S3M식 잔 미끄럼은 XM E1x · E2x · X1x · X2x.
- SelfTest `xmp`에 형식마다 손으로 만든 파일 (C-4 → 261Hz) 넷 더함.

##### m-3a — MTM · 669 · ULT · FAR · PTM (v2.5.37) 끝
- `Formats/XmpLoaders.cs`: libxmp `src/loaders` (MIT)의 mtm · 669 · ult · far · ptm 로더를 옮겨 `ExtModule` (XM 모델, IsIt = false, `Kind` = 형식 이름, Amiga 미끄럼)로. 표본마다 악기 하나.
- 음: libxmp 음 − 12 (libxmp C-5 = 61 = 표본 기준 빠르기 ↔ XM C-4 = 49). libxmp 효과 번호 0x00~0x21은 XM과 같고, 형식 고유 효과 (669 · FAR · ULT 빠르기, S3M · IT 빠르기 · BPM, 잔 미끄럼 …)는 `ToXm`에서 가까운 XM 효과로 (음 미끄럼 등은 버림). 칸에 효과가 둘이면 (ULT · 669 · FAR 끊기) 볼륨 칸 (C · A · 8) → 흐름 효과 (B · D · F) 우선.
- FAR 빠르기: libxmp far_extras (틱 = 4.01373 × 0.25 ÷ bpm 초)로 줄 길이를 구해 XM 빠르기 4의 BPM으로.
- 진짜 파일이 _incoming에 없어 SelfTest `xmp`는 손으로 만든 작은 파일 (형식마다 C-4 → 261Hz). 진짜 파일은 `--extsurvey` · `--extrender` 폴더로 확인.
- 확장자 목록: `ExtModule.Extensions`, FileBrowser `TrackerExt`, JukeboxView · SongFolder `SongExtensions`.
- SelfTest 전체 실행은 Program.cs의 `--test` 표와 따로 된 차례 목록을 돈다 — 새 시험은 두 곳 모두에 넣는다 (U4-c `hootctank`이 빠져 있던 것을 여기서 더함).

##### U4-c — Cyber Tank · Galactic Storm (v2.5.36) 끝
- `HootCyberTank` (MAME misc/cybertnk.cpp sound_map): 사운드 CPU는 **Z80 3.579545MHz** (계획의 "68000"은 틀림), 롬 0000h~7FFFh, RAM 8000h~9FFFh, Y8950 #1 A000h (읽기 = 상태) · A001h (쓰기 = 자료, 읽기 = 명령 래치), #2 C000h · C001h, A005h · A006h nop. 명령 = 래치 IRQ hold (처리기 0038h가 A001h → 9000h), 본 고리가 Y8950 #1 타이머 깃발로 박자.
- FM 둘 = YMF262 두 뱅크 (`HootSnkOpl`과 같음), ADPCM 둘 = `VgmSong.Y8950Rom` · 새 `Y8950Rom2` (pcm1 ss1 · ss3 / pcm2 ss2 · ss4), 재생기는 Y8950Adpcm 칩 둘 — 명령 DCh rr vv **칩 번호** (00 · 01).
- 곡 F7h~FEh (BGM 8) · 효과음 01h~25h 모두 소리 (`--test hootctank`, HOOT_SONGS=1).
- galastrm: zip에 c99-07~10이 생김 → 표본 형식 `pcms`를 pcm으로 (`HootTaitoF3`). 10곡 중 8곡 소리.
- 457 → 455. `HootArchive.Mark` → `79`.

##### U4-b — mexico86 사운드 CPU · Legend of Kage · Halley's Comet (v2.5.35) 끝
- `HootTaitoOpn.Mexico86Sound` (MAME taito/kikikai.cpp sound_map): Z80 6MHz, 공유 RAM 8000h~A7FFh + A800h~BFFFh, YM2203 C000h (IRQ 안 이음), vblank IRQ. 명령 = 공유 RAM 한 바이트 (FFh = 빔) + EFh 소리 켬.
  - kikikai (a85-11): 부팅 롬 합 (0000h~7FFFh 합 = 0, 롬 그대로면 통과), 본 고리가 9FFFh ≠ FFh를 기다려 17D2h (타이토 큐) → 명령 9FFFh. (예전 메모의 9A9Dh는 깃발)
  - kicknrun (a87-06): IRQ가 다 함. 탐색으로 A700h (`HOOT_FROM=8000 HOOT_BOARD=m86`).
- kage (lkage a54-04, taito/lkage.cpp): 버블 보블 틀 — Z80 4MHz, RAM 8000h~87FFh, YM2203 9000h (IRQ → INT) · A000h, 래치 B000h, NMI 켬 B001h · 끔 B002h (처음 끔). `Layout.Opn2` (둘째 YM2203, 로그 chip 1, VGM bit30 + A5h). 예전 (HootCapcomOpn 배치)에 채널이 안 시작된 것은 **EFh 소리 켬**이 없어서.
- halleysc (halleys a62-13 · 14, benberob a26-12): taitosj 보드와 같은 배치 (YM2149 × 3 4800h~4805h, 래치 5000h + NMI, IRQ ≈ 36.6Hz) → `HootTaitoSj` (`Halleys`: RAM 2KB, DAC · 5001h 없음, 포트 쓰기 버림) + 부팅 뒤 EFh. 82곡 모두 소리.
- 462 → 457. `HootArchive.Mark` → `78`.

##### U4-a — 옛 tnzs 보드 서브 CPU (v2.5.34) 끝
- `HootTaitoOpn.TnzsSub` (MAME taito/tnzs.cpp base_sub_map): 서브 CPU 하나만 돌림 — Z80 6MHz, 뱅크 8000h~9FFFh (롬 8000h + 8KB × (A000h 쓰기 & 3)), YM2203 B000h (IRQ 안 이음), C000h~C002h 입력 · MCU, RAM D000h~DFFFh + 공유 E000h~EFFFh, vblank IRQ 60Hz. 메인 CPU · MCU (i8742, 롬 없음)는 없음.
- `Cmd.SharedRam`: 곡 번호를 공유 RAM 자리에 (FFh = 비어 있음), 먼저 EFh (소리 켬 — 드라이버의 DFA1h 깃발, EEh = 끔). DIP (YM2203 포트 A · B 읽기) = FFh — 0이면 kageki가 시험 모드 (E042h · E043h)로 감.
- 게임마다 (배치 `Pokes` · `Patches`, 고침은 원래 바이트가 맞을 때만):
  - tnzs (tnzsjo b53-11): EF11h = 1 (메인 인사), 00DBh MCU 초기화 (5Ah · A5h) 건너뜀, 0666h 롬 합은 0692h `ret z` → `ret`. 명령 EF10h. MCU 읽기 = C000h 00h (동전 0, 64h 넘으면 6026h에서 멈춤) · C001h 01h.
  - extrmatn (b06-19): 같은 틀, MCU 초기화 01D7h. plumppop (a98-11): 02A7h.
  - chukatai (b44-12w): 00C6h 인사 (E003h = 55h → AAh) 건너뜀, 명령 큐 E005h~E014h (16칸, FFh = 빔).
  - insectx (b97-07): 01D2h · 01EAh 인사 (EC09h = EEh · 0), MCU 없음, 큐 EC70h~EC7Fh.
  - kageki (b35-17): 인사 없음, 스스로 EFh, 명령 E03Eh (40h~6Fh = 목소리 표본 → 둘째 Z80 DAC, 안 함).
  - arkanoid2 (arknoid2j b08-06): 0A87h 롬 합 (0A9Ah → jr), MCU 인사 55h · AAh (0AFDh → jp 0B17h) · 5Ah (0B5Dh → jp 0B65h). 큐 E733h~E742h. 효과음은 SSG만.
- 도구: `docs/z80dis.py` (Z80 역어셈블러, 새로). 진단 `HOOT_PROBE=zip이름 --test hoottopn` = 쓰기 전에 읽는 공유 RAM 자리 → 자리마다 곡 번호 넣어 키온 세기. `HOOT_POKE=EF11=01` · `HOOT_PATCH=00DB=000000` · `HOOT_INPUT=0001FF` · `HOOT_IDLE=FF` · `HOOT_ON=EF` · `HOOT_CMD=EF10` · `HOOT_PCR=시작,끝` (PC 횟수) · `HOOT_PEEK=DFFD,E042` (RAM 값).
- 469 → 462. `HootArchive.Mark` → `77`.
- 남김: kageki 목소리 (둘째 Z80 + DAC), 귀로 들어 보기.

##### m-2d — LZH -lh1- (v2.5.33) 끝
- lhasa `lib/lh1_decoder.c` (ISC, © Simon Howard)를 `Lha.Lh1Decoder`로 그대로 옮김: 고리 4KB (빈칸으로 채움), 314 코드 적응 허프만 (빈도 같은 마디 묶음 · 묶음 우두머리와 바꾸기, 뿌리 빈도 32K에서 다시 짬), 거리 = 위 6비트 (3~8비트 고정 표) + 아래 6비트, 복사 길이 = 코드 − 256 + 3.
- 시험: lhasa 시험 압축 파일 (`modizer-master/libs/libzxtune/libzxtune/3rdparty/lhasa/test/archives/`: lengths 0 · 1 · 64K · 1M · 2M, LHarc 1.13 lh1 · long, 아미가 · OS/2) 8항목 CRC-16 모두 맞음.

##### m-2c — SAP TYPE R (v2.5.32) 끝
- **ASAP 6.0.1 (modizer asap.c)에는 TYPE R이 없음** (B · C · D · S만). 형식은 Furnace `src/engine/export/sapr.cpp` (GPL, 읽기만) 내보내기로 확인: 머리말 줄 (TYPE R, PAL/NTSC, FASTPLAY, TIME) → 빈 줄 → 재생 간격마다 $D200~$D208 9바이트 (STEREO = 18바이트, 둘째 POKEY $D210~).
- `Sap.ReadHeader`: 줄 끝을 하나씩만 건너뜀 (몸통 첫 바이트가 0Dh · 0Ah여도 됨), TYPE R이면 빈 줄 (또는 $FF $FF) 뒤가 몸통, `RFrames`. `RenderRegisters` = 바뀐 레지스터만 VGM BBh, SKCTL = 3 먼저. 길이 = TIME, 없으면 프레임 수 × 간격.
- 남김: 실제 TYPE R 곡으로 귀 확인.

##### m-2b — YM5 · YM6 특수 효과 (v2.5.31) 끝
- STSound (GPL v2+) YmMusic.cpp `player` · `readYm6Effect`, Ym2149Ex.cpp `sidVolumeCompute` · `syncBuzzer*`를 **읽기만** 하고 `AyDumpFormats.YmEffects`로 새로 씀.
- 타이머 Hz = 2,457,600 / ({0,4,10,16,50,64,100,200}[분주 레지스터 bit5~7] × 카운트 R14 · R15). 프레임마다: SID · Buzzer 멈춤 → 그 프레임 코드로 다시 시작, 디지드럼은 끝날 때까지 (코드 있는 프레임마다 처음부터).
- VGM으로: 44,100Hz 걸음마다 바뀐 레지스터만 씀 (쉼은 모아서). SID = R8+v 음량 ↔ 0 (위상은 계속 이어짐), 디지드럼 = R7에 그 채널 톤 · 노이즈 끔 (9 << v) + R8+v = 표본 (4비트 속성이면 그대로, 8비트면 STSound 음량 표 >> 7에 가장 가까운 단계), 끝나면 그 프레임 끝까지 R7 끔 + 프레임 음량 (STSound와 같이). Buzzer = R13 = 모양 (R8+v 아래 4비트).
- 남김: Sinus-SID (STSound에도 없음), 실제 YM5/6 효과 곡으로 귀 확인 (sc68 · STSound 곡 모음이 있으면).

##### m-2a — MBM (MoonBlaster 1.4) (v2.5.30) 끝
- `KssDrivers.Mbm(곡, MBK)` = libkss `src/kss/mbm2kss.c` (ISC, Mamiya mbm2kssx 바탕) 그대로: KSSX 머리 + 200h 틀 (3E00h, init 3E40h, play FD9Fh = H.TIMI) + MBR143 ("AB"부터, 머리 16바이트를 MBPLAY · MBKLOAD · MBMLOAD 점프로) + MBK (8038h) + 곡. 뱅크: MBK 있으면 4~6 (표본 4 · 5, 곡 6), 없으면 6 하나, MBKLOAD = RET. 장치 "2" = MSX-AUDIO + MSX-MUSIC.
- 드라이버 = `resource\kssdrv`의 mbr143.001 / .bin / .h (libkss modules/drivers/mbr143.h). MBK = 같은 이름 → 곡 0x140 이름 (같은 폴더, 대소문자 무시).
- **`Kss` 고침**: 포트 FEh (16KB 뱅크)에 뱅크 밖 값 = 본 RAM 쪽 2 (8000h~)로 돌아감 (libkss vm.c `MMAP_select_bank(…, VM_MAIN_SLOT, 2)`). 전에는 무시 → MBM 틀이 곡을 본 RAM으로 옮기는 것이 깨짐. 본 RAM 쪽은 `SelectPage2`가 따로 간직.
- 남김: MSX-AUDIO ADPCM (MBK 표본) — VGM Y8950 (0x5C)은 FM만. 실제 MBM 곡이 없어 귀로 들어 보지 못함 (빈 곡으로 드라이버가 돌고 Y8950에 씀까지만).

##### m-1 — ORG (Organya) (v2.5.29) 끝
- 원본: `_incoming/modizer-master/libs/libpixel` 안 JTE ORG Player v1.08 `in_org.c` (WTFPL v2). 선율 채널 0~7 = Wave100 (100 × 256, 부호 있음), 드럼 8~15 = 표본 (부호 없는 8비트, 22050 + pitch − 1000Hz).
  걸음 = tempo × 44100 / 1000 표본. 음 높이: 선율 2^(key/12 − 2.4) × (44100 + pitch − 1000) / 44100, 드럼 key / 28 × freq / 44100. 팬 L = min(1, 1.5 − pan/8), R = min(1, pan/8). 음량 = vol + 50, 표본 길이를 넘으면 3/4.
- 표본 묶음 = scratchpad `orgres.py`가 만든 `src/AdlibComposer.Audio/Resources/organya.bin.gz` ("ORGW", 개수, 표마다 길이 + 바이트, gzip). **csproj에 `WithCulture="false"` 꼭** — 이름 `organya.bin.gz`의 "bin"을 문화권으로 보고 위성 어셈블리 (`bin/AdlibComposer.Audio.resources.dll`)로 빼 버림.
- 다른 점: 16비트로 섞음 (원본 8비트 자름 대신 ×128), Org-03은 Org-02 드럼 표. 길이 = 되돌이 끝 + (끝 − 시작), 되돌이 안에 음표 없으면 되돌이 시작 (0이면 마지막 걸음 + 2초)에서 끝.
- 시험 `--test org` (메모리에 만든 Org-02 · Org-01 곡). 실제 .org 파일로는 아직 안 들어 봄.

##### U2-e — 세가 피코 (v2.5.28) 끝
- xml = 롬 하나 + 곡 번호 range (81h~)뿐 → **hoot.exe 롬 CRC32 표**: 한 줄 1Ch바이트 (CRC32 · 03334AF7h · FFFFFFFFh · 드라이버 표 주소 · 요청 주소 아래 16비트 · FFFFFFFFh · 0), 파일 오프셋 4B1098h~4B1CA0h에 111줄 + 4B2090h 근처 등 (찾는 법: 롬 CRC32를 바이트로). **같은 표에 메가드라이브 게임 줄이 섞여 있음 → U3 (smd 게임별 형식)에서 SMPS 68k 게임은 이 표로 바로 될 수 있음.**
- 드라이버 표 주소 = 롬 안 SMPS 68k 점프 표 ("…BNK  S28" 이름표 바로 뒤): 주소 − 4 = BRA 초기화, 주소 = BRA 갱신 (화면마다), 그 뒤 포인터들 · 드라이버 RAM 바탕 (FFF000h, sonic gameworld = FF0000h). 요청 = 바탕 + 09h.
- 새 `HootPico` (`--test hootpico`, HOOT_SONGS=1 = 곡마다): 68000 (A7 = FFFE00h, 돌아올 자리 7FFFF0h로 JSR 흉내) — 초기화 한 번, 요청 바이트, 갱신 60Hz. PSG C00011h~ 홀수 바이트, 800012h 읽기 = 8000h (PCM 준비), 800010h = 3Fh, VDP 상태 = 3408h.
- 3 / 3, BGM · SFX 모두 PSG 소리. 472 → 469. `HootArchive.Mark` → `76`.
- 남김: PCM (800010h FIFO에 uPD7759 자료, 800012h 제어, IRQ3로 더 달라 함) — 지금은 쓰기만 셈 (`PcmWrites`). sonic gameworld 목소리 · 드럼이 빠짐.

##### U2-d — FM-7 팔콤 · Ys (v2.5.27) 끝
- **fm7 · fm77av xanadu 2 · xanadu2 2, fm7 xanadu (PSG) 1 · xanadu2 (PSG) 1, mucomfm ysav 2 · ys 1** (9 / 9, `HootFm7.FalcomType`): 2001년 hoot 소스 없이 PATCH를 6809로 읽어 맞춤. PATCH가 FFxxh와 벡터를 덮음 → 리셋 벡터 (FFFEh)에서 시작.
  곡 코드 = prog (위 4비트) · bgm (4~11비트) · 깃발 (아래 4비트). FD80h 읽기 = 명령 (읽으면 비움), FD81h 쓰기 = 받음, FD82h = prog 번호 (0 = 멈춤), FD85h = 깃발 (xanadu bit0 싸움 · bit1 음식 없음, ys 곡 안 번호). FD83h · FD84h 쓰기 = prog · bgm 파일을 **Y 레지스터 주소에** (보통 Y = 쓴 값 × 100h, ys2만 Y = 8C00h · 값 = prog 번호). PATCH 앞 8바이트 × prog 표 (prog 쪽 · bgm 쪽 · 곡 번호 변수 · init · IRQ 처리기).
- 타이머: 팔콤 처리기는 FD03h를 읽지 않음 → 팔콤에선 타이머 IRQ를 받으면 내려가게, 그리고 OPN 타이머 IRQ (27h bit2 · 3)가 꺼져 있을 때만 (FD02h와 상관없이). xanadu2 OPN prog 1은 FD02h = 05h를 쓰지만 곡 박자는 OPN 타이머 B (IRQ마다 26h · 27h = 38h → 3Ah로 다시 걸기) — 2 ms 타이머까지 오면 4배 빨라짐. ys FM-7 prog 1~4는 FFE5h = 0 (PATCH가 지움) → PSG로 내고 2 ms 타이머로 박자, OMAKEP (prog 5)만 OPN.
- 남김: OPN 프리스케일러 (2Dh · 2Eh · 2Fh)는 아직 안 봄 (xanadu1 OPN이 2Dh · 2Eh = ÷3을 씀 → 박자 · 음높이가 다를 수 있음, 들어 볼 것).
- `HootArchive.Mark` `.fmopl_hoot74` → `75`. 481 → 472.

##### U2-c — PC-98 · PC-88 (v2.5.26) 끝 (rashin · burai · Dome · Laptick 남김)
- **pc98vx amd98 5** (relics98 × 2 · zone_98 · mv1_98 · mv2_98): `Pc98Machine.Board.Amd98` — AY-3-8910 × 3 (1.9968MHz로 둠, `Chips/PsgTriple`). 포트는 위 바이트 00h (relics) · 38h (zone · mv1) 모두: D8h · D9h = 1 · 2번 주소, DAh · DBh = 자료 (읽기 = 레지스터). 3번은 1번 포트 B (R15) = 자료 버스, 2번 포트 B = BDIR · BC1 (43h = 주소 잡기, 41h = 쓰기, 40h = 쉼). 8253 DEh 제어 (B6h) · DCh 카운터 (3E80h) → IRQ3 (INT 0Bh). 칩 쓰기 = 기록 종류 5 (칩 × 16 + R).
  relics: 8253 0번에 제어 (36h)만 쓰고 카운터는 IRQ0 처리기에서 4000h를 넣음 → Amd98 판만 제어 뒤에도 그 전 값으로 계속 (hoot 동작). mv2_98은 zip의 코드 파일 이름이 PROG가 아니라 「完成」이라 빠짐 (YM2203 판도 같음).
- **pc98vx soundorchestra 3** (valis298 · alba2_98 · zan98): `Board.SoundOrchestra` = OPN 188h · 18Ah + YM3812 18Ch (주소 · 상태) · 18Eh (자료), 기록 종류 6, 칩 = `Chips/ChipStack` (OPN + OPL2, 둘째 칩 선형 보간). valis298 VIS는 IN 33h bit3 = 0이면 멈춤 길 (JZ $)로 → Sound Orchestra 판만 33h = 08h.
- **pc88 starship 1 · konami snatcher 1 · pc80sr opn 1**: 2001년 hoot 소스 (starship.cpp · snatcher.cpp)대로 하려 했으나 지금 zip의 PATCH는 hoot 포트 (IN 00h · OUT 01h) 판 → `HootPc88` 그대로. starship = init_pc 없으면 E000h (bgm → 4000h). konami snatcher = pc88 opna 항목과 같은 판: init_pc 4000h · mdata 0h · 3000h, bgm offset = 그림 안 바이트 자리 (MUSIC 0h · MUSIC2 E000h), 곡 코드 16비트 → code << 8 (123곡). pc80sr opn (Xanadu PC-8001mkIISR) = pc88 hoot 포트 그대로 (FDh~FFh = 음량 · 토글 명령).
- **남김 pc98 rashin 5 · burai 1**: 코드 파일 = AL 기능 번호 (0~6) 받고 IRET로 끝나는 끼어들기 처리기 (기능 0 = ES:AX · BX · CX 주소 돌려줌), bootcs · funcvect 옵션 없음 → hoot.exe 안의 rashin · burai 드라이버가 부르는 법을 x86 역어셈블로 찾아야 함.
- **남김 pc98dos amd98 Dome**: MUSIC.COM은 AMD-98 포트를 안 쓰고 OPN 188h의 SSG 포트 B (R15) bit6 · 7로 칩을 고르는 판 → hoot의 이 규약을 더 봐야 함. **pc88 8801-10 Laptick**: 드라이버가 AY를 (6B7Eh) 포트 (A0h · A1h)로, RTC (E6h ← 1)로 박자 — RTC를 켜도 곡 시작 뒤 AY 쓰기가 없음 (PATCH2 곡 표 = HL · DE · BC 값, 부를 곳 모름).
- `HootArchive.Mark` `.fmopl_hoot70` → `74`.
- 492 → 481. (`docs/hoot-unplayable.py`가 `(d == "X" && t == ...)` 조건을 그 드라이버만으로 읽게 고침 — 전엔 pc98dos amd98도 됨으로 셌음)

##### U2-b — 작은 가정용 (v2.5.25) 끝 (dq1 · dq2 남김)
- **nichibutsu myvision 4** (새 `HootMyVision`, `--test hootmv`): hoot.exe 파일 오프셋 40EAB0h에 표 4줄 (10h바이트: CRC32 (롬 0000h~5FFFh, 빈 곳 0 — gomoku 16KB도 24KB로 셈) · play 주소 · 길이 10h · 시작 코드 포인터). 시작 코드 +00h init (게임 부팅 0044h와 같은 `LD A,FFh · LD (A7A0h),A · CALL 4800h · CALL 0347h`), +0Ch 요청 `LD (A7A0h),A`. 4800h = 소리 드라이버 틱 (IRQ가 부름). 시작 코드는 롬 밖 6000h에, 스택 A3E0h (게임과 같음).
- **msx ascii16 1** (fmpac_msx 견본 곡): `HootMsx`에 rom "rom" = ASCII16 카트리지 (6000h~67FFh · 7000h~77FFh 뱅크). fmpatch: H.TIMI → JP 411Fh, CALL 4113h (일터 3000h), 7000h ← 2 (곡 자료 뱅크), 명령 1 → IN 03h × 2로 표 (044Bh) → CALL 4116h. 5곡 OPLL 소리. 같은 zip의 winsltn fmbios도 그대로.
- **x1 opn 1** (x1ishtar): OPNX1.Z80이 OUT (C) BC = 00E0h 주소 · 상태 (bit7), 00E1h 자료, CTC 1FA0h. `HootX1` Opn: 00xxh 안 hoot 포트보다 먼저 봄, YM2203 4MHz. 곡 코드 아래 바이트 = bgm 번호 (16곡 소리). **FEh · FFh (효과음 12 · 보호 함정 #2)는 조용** — bgm을 안 싣고, 위 바이트 (효과음 번호)를 읽는 코드가 zip 안에 없음. CREDIT (00028408h)와 ROUND START (00000008h)가 같은 소리 — 위 바이트가 곡 안 위치일 수 있으나 읽는 곳 모름.
- **pcatdos ps1 1** (slphdps1_at): IBMCARD.DRV는 205h만 씀 → `PcAtMachine.Card.Ps1` = SN76496 205h 4MHz (DOSBox-X ps1_sound.cpp PS1_PSG_CLOCK). PcAtTests 실제 zip 목록에 더함.
- **남김 msx dq1 · dq2**: 이 hoot.exe에 dq 드라이버 · CRC 표 · 문자열 없음. 롬 (128KB · 256KB 메가롬)과 곡 코드만 — 게임 소리 드라이버 진입점과 요청 자리를 역어셈블로 찾아야 함 (이 PC에 Z80 · x86 역어셈블러 없음).
- `HootArchive.Mark` `.fmopl_hoot69` → `70`: v2.5.12 뒤로 Playable에 형식을 더하면서 안 올렸음 → 예전에 푼 zip 캐시는 U1 · U2 새 항목 (.hoot)이 안 생겼음.
- 499 → 492.
- 함께 고친 것: konami hustler (type hustler, U1-e3)는 롬 비트 바꿈 없이 돌려 0x050C에서 멈춰 무음이었음. U1-e3 시험은 같은 zip의 "[Frogger] Video Hustler" (type frogger, 비트 바꿈 → 소리 남) 항목을 골라 통과했던 것 — 표시 파일을 올려 캐시를 새로 풀자 hustler 항목을 골라 드러남. → hustler도 frogger처럼 앞 800h 비트 바꿈, 시험은 형식 = zip 이름 항목을 먼저 고름. 남김: hustler 80h~82h (Game Start · Clear · Ranking)는 쓰기 4개뿐 (조용).

##### U2-a — SG-1000 (v2.5.24) 끝
- xml에 진입 주소가 없음 → **hoot.exe가 롬 CRC32 표를 가짐**: 파일 오프셋 4B754Ch부터 1Ch바이트 줄 191개 (CRC · 01h 00h · 스택 F380h · 시작 코드 놓을 자리 · play · 바이트 4개 · init · 길이 · 시작 코드 포인터 (.rdata VA)). 찾는 법: 롬 CRC32를 hoot.exe에서 바이트로 찾기. 같은 표에 SMS · GG 게임 줄도 있음 (hoot sms · gamegear 항목이 생기면 그대로 씀).
- 시작 코드는 대개 `ADD A,80h · LD (요청),A · RET`. 새 `HootSg1000` (표 7줄) → `Sgc.Render(Header)` 기종 3 (롬 0000h~BFFFh, RAM 8KB 반복, PSG 포트 40h~7Fh, SN76489AN). `--test hootsg`, `HOOT_SONGS=1`로 곡마다.
- 7 / 7, 모든 곡 소리 (6초 PSG 음량 쓰기). 506 → 499.
- 이 PC 파이썬에 capstone 없음 (x86 역어셈블 못 함) — 이번엔 필요 없었음.

##### U1-g — 남코 WSG 메인 CPU (v2.5.23) 끝
- 새 `HootWsgMain` (`HootArchive.WsgMain` 집합 · `--test hootwsg`, 시험은 요청 없이 돌린 것이 조용해야 통과): 메인 롬을 통째로 돌림. 부팅 8초 (팩맨 롬 · 램 검사가 약 5초) 뒤 요청 비트를 켬.
- pacman · jrpacman: 요청 4ECCh · 4EDCh (00h~07h 음악), 4E9Ch (08h~), 4EACh (10h~), 4EBCh (18h~). IRQ 01B1h `jr nz`가 데모 (4E00h = 1)에서 4EACh · 4EBCh를 지움 → `jr`로 고침 (롬 검사에 걸리므로 Play 때 고침, 바이트 열로 찾음). jrpacman 롬 풀기 표 = MAME jrpacman.cpp (BSD-3).
- rallyx · nrallyxb (같은 형식 rallyx): 0000h = `jp 3800h` 자체 시험 → 시험 뒤 자리 0003h에서 시작 (시험을 돌리면 끝없이 다시 시작함, 원인 안 봄). IM 0 + 데이터 버스 F7h = RST 30h. 소리 드라이버 2400h, 요청 89F4h · 89F5h · 89F6h (번호 = 바이트 × 8 + 비트). IRQ가 크레딧 0이면 89F4h · 89F5h를 지우고 nrallyxb 데모는 제 소리를 켬 → Guard: Play 뒤 89F4h~89F6h는 PC 2400h~29FFh일 때만 써짐.
- 510 → 506.
- 남김: sega pengo · pengo2 (롬이 Sega 315-5010 암호 — MAME segacrpt_device 표를 옮겨야 함; MAME pengo.cpp 맵: ROM 0000h~7FFFh, RAM 8000h~8FFFh, WSG 9000h~901Fh, 래치 9040h~9047h (0 = IRQ 켬), 읽기 9000h DSW2 · 9040h DSW1 · 9080h IN1 · 90C0h IN0), namco pp · pp2 (hoot zip 없음).

##### U1-f — Z80 + AY (v2.5.22) 끝
- `HootPsgBoard` 배치 8개 (9항목): tehkan bombjack (I/O 마스크 91h, 6000h 래치 읽으면 지움 · 폴링, NMI 60Hz), tecmo solomon (8000h = NMI, IRQ 120Hz), nichibutsu cop01 (포트 06h = 명령 << 1 | LS74 Q), magmax, tubep (포트 06h 래치 + 07h 받음, bit7 = 대기), tehkan swimmer · guzzler, jaleco fcombat, bootleg masao.
- Layout 새 칸: AddrMask, IoMask, RomMask, LatchReadClears, LatchPending7, LatchAckW, Ls74Hz. 메모리 래치는 Io 보드에서도 읽힘 (전에는 Io면 무시).
- 519 → 510.
- 남김 (무음 · 어려움):
  - calorie (MAME tecmo/bombjack.cpp calorie_audio_map, 롬 epr10075.4d 16KB, 맵 맞음): 메인 0100h~014Fh = `ei; halt; di; ld a,(C000h); jp 0104h`, IRQ 38h → call 0195h (채널 11개 루프, 8189h 번호). IRQ가 1번만 들어가고 02A4h~02D3h (채널 카운터 감소)에서 시간을 다 씀 → 8000h 채널 표가 틀렸거나 0104h 쪽 04D3h 명령 처리 확인.
  - mainsnk · canvas (snk/mainsnk.cpp): NMI 1493h가 A000h를 80AEh 링 ((8080h)&3Fh)에 넣고 C000h 읽고 RETN, IRQ 38h = `di; jp 14B6h`. IRQ 1950번 · 쓰기 8번뿐 — 링에서 꺼내는 주 루프 (0F6Bh, 0206h/022Bh)가 무엇을 기다리는지 확인.
  - pbaction (Z80 CTC 데이지 체인), toaplan tigerh · alcon · getstar · perfrman (메인 ↔ 소리 공유 RAM), 메인 CPU 소리: universal mrdo, capcom higemaru, taito arkanoid · chaknpop, nintendo popeye. 6502 / 6809 소리 CPU: dataeast btime · disco, capcom sonson, technos matmania · bigprowr. SN × 3: sega bankp · combh, starforce (VGM은 SN 둘).

##### U1-e3 — 코나미 SN · AY (v2.5.21) 끝
- 새 `HootPsgBoard` (Z80 + AY · SN 범용, `HootArchive.PsgBoard` 집합 · `--test hootpsg`): circusc (SN 래치 A000h · A001h · A002h, 타이머 (사이클 >> 9) & 1Eh), mikie (SN 8002h · 8004h, #2 클럭 3.58MHz → 톤 주기 반으로), trackfld (SN 래치 A000h · C000h, 타이머 ÷1024 & 0Fh), hyperspt · sbasketb (SN 래치 E001h · E002h, 타이머 ÷1024 & 3). VLM5030 · DAC는 버림.
- `HootKonamiAy`: rocnrope (= timeplt_audio), hustler (frogger 맵, 롬 비트 바꿈 없음).
- 526 → 519. hoot 곡 목록이 `<range>`만 있는 항목 (trackfld · hyperspt)은 시험이 1~6을 씀.
- 남김: gyruss (AY × 5 + i8039 DAC), megazone (Z80 ↔ 메인 공유 RAM + i8039), 메인 CPU 소리: gberet · mrgoemon (Z80, SN = F200h 값 + F400h 쓰기, K005849 NMI 8번/화면), kontest (Z80, SN 00h · 04h), divebomb (Z80 셋, SN × 6), yiear · jailbrek · kicker (6809).

##### U1-e2 남김
- K007232 × 2: chqflag (YM2151 IRQ → NMI, soundlatch2 data_pending = IRQ, A01Ch 확장 음량), ajax (B80Ch 확장 음량), spy (YM3812 IRQ → NMI), bottom9 (YM 없음, NMI 8번/화면 F000h로 켬) — VgmPlayer에 둘째 K007232 (이 프로그램 안 명령 DBh에 칩 번호) 필요.
- mainevt: uPD7759 9000h 포트 · E000h (bit1 /RESET, bit0 START 반전, bit2 NMI 켬) · D000h 바쁨 · F000h 뱅크 (bit4~5 = uPD 뱅크), NMI 8번/화면. YM 없음.
- 88games: uPD7759 × 2 (E000h bit2 = 칩 고름).
- rollerg: YM3812 C000h + K053260 A000h, NMI 무장 FC00h → `HootKonami53260`에 YM3812 필요.
- overdriv: 사운드 CPU 6809 (뒤로).
- 약함: weclemans 첫 곡 0xC2 쓰기 33 (K007452 넣었어도 같음, PC 00FEh에서 돎), glfgreat 첫 곡 쓰기 168 · pcm 1, blkpanther pcm 0 (YM만).

##### U1-e2 — 코나미 K007232 · K053260 (v2.5.20) 끝
- `HootKonamiK007232.Layout` 새 칸: `RomEnd` · `RamStart` (Gradius III ROM ~EFFFh · RAM F800h), `BankWec`, `CodeBase` (Flak Attack hoot code 8000h → 0), `MathChip` (K007452 곱셈 · 나눗셈, 9000h). 배치: blkpanther · flakattack · weclemans · gradius3 · tmnt (= twin16 uPD 자리).
- `HootKonami53260`: type glfgreat — YM 없음 (opm 자리 FC00h로 비킴), K053260 F800h, NMI 무장 FA00h, `Tim2Period` (64 × 112 클럭마다 IRQ = 박자), 명령 = 포트 1이 바뀌면 포트 0을 읽음 (Play가 포트 1을 +1). NMI 처리기는 RETN만.
- 532 → 526. 시험 `--test hootk7232` (blkpnthr · mx5000 · wecleman · gradius3 · tmnt), `--test hootk53` (glfgreat).
- 주의: 이 두 파일은 CRLF로 저장돼 있음 (다른 파일은 LF) → 파이썬 치환은 `\r\n`을 `\n`으로 바꿔 고치고 되돌려 씀.

##### U1-e1 — 코나미 K054539 (v2.5.19) 끝
- `HootKonami54539.Handles`에 dadandan · gaiapolis · polycomm · prmrsocr. `Machine.Prmrsocr` = K054539 E000h~E12Fh (E100h~ → reg 200h~). 536 → 532. 시험 `--test hootk54` Archives에 mmaulers · gaiapols · plygonet · prmrsocr.
- 주의: prmrsocr 첫 곡 0x01은 쓰기 104 · pcm 1 (짧은 효과음일 수 있음), mmaulers · gaiapols 첫 곡 pcm 3~4. 시험 기준은 통과.

##### U1-d 남김
- **spbactn 무음** (tecmo spbactn): 배치 `TecmoPinballAction` (OKI F800h, YM F810h, 명령 FC20h NMI)는 HootOpmBoard에 있으나 `Playable`에서 뺌. 키온 없음, 쓰기 999. ISR 38h = OPL 04h에 81h 쓰고 FC00h 받음. NMI 66h = FC20h 래치를 F000h 큐에. 곡이 안 시작함 → 큐를 읽는 본 고리가 무엇을 기다리는지 (`HOOT_PC=1`) 보기.
- **aso 무음** (snk aso, code p7.bin 0 + p9.bin 8000h): 배치 `SnkAso`, `Playable`에서 뺌. IRQ 1번뿐. 부팅 F3 31 00 C8 C3 7E 00, 초기화 8Eh = F004h · F006h · E000h 읽고 `im 1; ei`, 본 고리 A4h = (C098h) bit7 기다림. IRQ 38h → 0505h: D000h 읽어 C0A6h, 0527h에서 F006h · F004h · F000h (YM 상태) 읽고 bit7 없으면 ret. 의심: YM 타이머가 첫 IRQ 전에 안 켜짐 → IRQ 선이 다시 안 섬 (IrqLine = timerFlags | latchFull). MAME snk.cpp aso의 YM IRQ · 명령 IRQ 합치는 방식 (`sound_status`) 확인.
- **logicpro 약함** (deniam16b): fm 0 · oki 1 (BGM 05 · 12 · 4f · 68). karianx는 소리 남. 시험 목록에서 뺌.
- **legion 약함** (nichibutsu cclimbr2 형식): 키온 9 (기준 바로 밑). 시험 목록에서 뺌.
- 못 한 것: toaplan wardner · pipibibs (공유 RAM 명령), fireshrk · vimana · tekipaki (HD647180 사운드 MCU), tecmo tbowl (YM3812 × 2 → VgmPlayer에 AAh 재생 필요 + MSM5205), konami rollerg · spy, technos spdodgeb · kuniokun (6809 계열).

##### U1-c 남김
- **tharrier 무음** (upl tharrier, archive tharrier, code "12" 64KB): 곡 명령 뒤 PC가 8248h (데이터 자리)에 붙어 8초 내내 그 PC만 셈 (`HOOT_PC=1`). 부팅: F3 ED 56 C3 9F 00, IRQ 38h = 포트 00h (YM 상태) bit0 보고 갈라짐. 같은 형식 manybloc은 소리 남 → 배치보다는 곡 데이터 · 뱅크 문제일 수 있음. 다음: 8248h로 뛰는 곳 찾기 (`HOOT_PCR=8000,8300`), MAME tharrier 사운드 롬 영역 (0x10000?) · 디코드 여부 확인.
- 못 한 것: nmk nmk004 × 3 (TLCS-90 MCU), upl ninjakid2 (MC8123 암호 — key 롬 있음), sega angelkds · spcpostn (포트 80h~83h 4바이트 우편함, hoot 명령 자리 모름), 타이토 L System (fhawk = pc060ha 통신 → HootTaito 방식, kurikint = MB8421 공유 RAM, flipull · cachat · horshoes · palamed = 소리가 메인 Z80), konami (bladestl · combatsc · ddribble · labyrunr = 메인 CPU 6809/6309 쪽, U1-e).

##### U1-b 남김
- **f1gp2 무음** (type f1gp, archive f1gp2, code rom5.v4 128KB): 부팅 뒤 PC가 CCCC로 달아남, irq 28,621 / 8초, 쓰기 21. 확인한 것: 리셋 ED 56 F3 31 00 80 (SP 8000h), ISR 38h = YM 상태 포트 18h bit1로 타이머 A/B 갈라 27h에 1Fh/2Fh, NMI 66h = 7801h 고리 버퍼, 본 고리 9Fh (7A1Eh · 780Ch · 780Dh 플래그). BankMask=1 넣어도 같음. 다음: HootYm2610Board.Machine에 PC 세기 (HootOpmBoard의 `PcCount`처럼) 넣어 어디서 달아나는지 — 스택이 RAM 밖으로 가는지 (IRQ 중첩: ISR가 `ei` 뒤 `reti`, 타이머 주기가 너무 짧을 수 있음 → TimerAPeriod 계산 (144 × (1024−TA) / 8MHz)과 MAME ym2610 타이머 비교).
- taito 2mindril: 예전엔 "rom 없음"으로 봤으나 rom 있음 (code d58-38 · 37, adpcma d58-11 — `archive = "…"` 빈칸을 못 읽은 탓). 2 Minute Drill 판은 아직 안 함. (~~spacegun~~: 같은 탓, v2.5.50 끝.)
- ~~taito bshark · spacegun~~: v2.5.50 끝 (위 "bshark · spacegun" 기록).

##### U1-a2 (남긴 것, 우선순위 낮음)
- raizing batrider: 래치 둘 (MAME raizing.cpp `batrider_sound_z80_*`), OKI 둘 핀7 다름, Z80 32MHz/6.
- toaplan sstriker · kingdmgp: 명령이 공유 RAM (C000h~DFFFh 근처, 주소 미확인) — MAME raizing.cpp `raizing_sound_z80_mem` · `shared_ram`.
- raizing mahou × 2 (sstriker 같은 보드).

#### 4. 단계 기록

##### U1-d — YM3812 · YM3526 보드 (v2.5.18) 끝
- 방법: `HootOpmBoard`에 OPL 모드. `Layout.Opl` (3812 / 3526): 타이머 02h · 03h · 04h (T1 = 288 × (256 − v) / 클럭, T2 = 1152 ×), 04h bit7 = 플래그 지움 · bit6 · 5 = 가림 (공통 `TimerControl`로 바꿔 보냄), 상태 = bit7 IRQ · bit6 T1 · bit5 T2, VGM 5Ah / 5Bh (둘째 = +50h). 새 칸: `IrqHz` (주기 IRQ, 받으면 내림 — irq0_line_hold), `LatchClear` (읽으면 래치 0), `LatchAck` 읽기 (받음), `OkiBankShift`.
- 8항목: 544 → 536 (deniam16b · crospang · yunsun16 · snowbros · cclimbr2 형식). 시험 `--test hootopm` 실-zip에 karianx · crospang · heuksun · magicbub · snowbros · cclimbr2.
- 알아낸 것: Crazy Climber 2 사운드는 YM IRQ를 안 이음 — 8MHz / 2 / 512 주기 IRQ로 돎. Deniam OKI 뱅크 = 포트 07h 값 bit6.

##### U1-c — YM2203 (+ OKI) 보드 (v2.5.17) 끝
- 방법: `HootOpmBoard`에 YM2203 모드. `Layout.Opn` (타이머 24h~27h 72 / 1152 분주, VGM 55h), `Ym2` (둘째 YM2203, 로그 chip 3, VGM A5h, 타이머 무시), `YmIo` (YM만 포트), `MemChips` (포트 보드에서 메모리로 받는 칩 자리), `BankWindow` (Mad Gear 5000h), `OkiPin7Low`, `Oki2SharesRom` (DJ Boy), `LatchOnYm2PortA` (Momoko), `YmStatus` (Mazinger 52h), `PcmShift` (Hotdog Storm 40000h), OKI 뱅크 `Nmk112` (포트 8개, 두 칩 모두 구절 표 페이징) · `HighPlus1` (tharrier). ROM 자리 (FixedEnd 아래) 메모리 쓰기는 버림.
- 20항목: 564 → 544. 시험 `--test hootopm` 49개 (tharrier 뺌).
- 알아낸 것:
  - Mazinger: 부팅 뒤 55h 인사 (NMI 1E2h에서 C001h = 0이면 55h를 기다림), 본 고리가 포트 52h (YM 상태 읽기)의 타이머 플래그를 폴링. IRQ 38h = RETI.
  - Hotdog Storm: 포트 30h 바이트 = 명령 종류 (73h · 6Dh = 음악 · 62h), 40h = 번호. hoot 코드 0x6D03은 위 바이트가 종류 → 30h에 위, 40h에 아래 (Metamoqester와 반대). hoot pcm offset 40000h = MAME 0.
  - NMK112 기본 page_mask = 두 칩 모두 페이징 (MAME nmk112.h `set_page_mask`는 반전 저장).
  - 하위 에이전트로 MAME 맵 24세트 정리 (사운드 CPU · 래치 · IRQ · 칩 · 뱅크 함수) → 그대로 배치로 옮김. 폴링 전용 (래치 IRQ 없음): nmk16 · lastduel · madgear · argus 계열 · momoko · skyfox. 래치 NMI: 케이브 · 카네코.

##### U1-b — YM2610 보드 (v2.5.16) 끝
- 더한 것: videosystem fromanc4 (= Fromanc2 배치) · taotaido (= Aerofgt 배치, MAME 맵이 같음) · f1gp (새 F1gp: 뱅크 포트 00h · 0Ch, 영역 8000h부터, & 1) · pipedrm (새: 뱅크 04h & 1 영역 10000h, 명령 16h, 받음 17h, YM 18h, Z80 3.58MHz) · inufuku (새: 뱅크 00h, 명령 04h, YM 08h, Z80 8MHz), psikyo sengoku (새 Sngkace: YM 00h, 뱅크 04h, 명령 08h), easttechnology gigandes (`HootTaito.Handles`에 추가, HootSongs는 `driver == "taito" || HootTaito.Handles`). 572 → 564.
- `HootYm2610Board.Layout` 새 칸: `BankPort2`, `BankMask`. `HootTaito.Machine.KindByte` (곡 번호를 포트 2 · 3, 종류 바이트를 포트 0 · 1).
- 알아낸 것: Gigandes 사운드는 IRQ 안 씀 (38h = RETI), TC0140SYT 상태를 폴링. 포트 0 · 1 바이트의 bit4 = 0 음악 / 1 효과음 (10h로 보내면 조용), 그 뒤 포트 2 · 3에서 번호를 읽음.
- 시험 묶음: `--test hoot2610` (HootYm2610BoardTests.Archives 배열), `--test hoottaito` (Real 배열에 gigandes).

##### U1-a — YM2151 + OKI Z80 보드 (v2.5.15, 커밋 87a3dda) 끝
- 더한 것: dooyong superx · atlus blazeon · wingforc · dataeast nslasher · raizing bgaregga · banpresto agallet · sailormn (agallet 형식) · metmqstr. 580 → 572.
- `HootOpmBoard.Layout` 새 칸: `Io` (포트) · `Oki2` · `Oki2BankReg` · `OkiBank` (Whole / Halves / High / Raizing) · `OkiBankMask` · `BankMask` · `RamMirrorEnd` · `LatchIrq` · `LatchAck` · `LatchPending` · `LatchHi` (16비트) · `YmIrq` · `YmCtOkiBank` · `CodeShift` · `Oki2Clock` · `Handshake` · `ZeroReads` · `TickHz`.
- `Okim6295`: VGM 0xB8 reg 0x0E (NMK112 켬, bit7 = 구절 표도 쪽마다) · 0x10~0x13 (64KB 칸 → ROM 64KB 쪽).
- 알아낸 것 (다시 틀리기 쉬움):
  - Battle Garegga: 부팅 뒤 메인이 **55h**를 먼저 보내야 C011h=1 → 그 뒤에야 곡 명령. hoot code offset 8000h = 실제 ROM 0 (`CodeShift`).
  - 케이브 Z80 (Air Gallet · Metamoqester): 포트 20h(메인 쪽 래치 상태)가 0이어야 진행.
  - Sailor Moon: 메인이 화면마다 명령 0000h를 보내야 본 고리가 돎 (`TickHz = 60`). 부팅 중에 보내면 Air Gallet이 멈춤 → 곡 시작부터 보냄.
  - Night Slashers: 첫 8초는 OKI만 (fm 0) — 정상.
  - Super-X · Sailor Moon은 제목 없음/range만 → 시험은 range 또는 1~6.
- U1-a 범위 밖으로 확인한 것 (사운드 CPU가 Z80 아님): truxton2 · hyprduel (68000), apache3 (V20), tp (V25), lomakai (68000 megasys1), sf1 · cabal · ddragon (MSM5205), system24, gauntlet.

---

## 3. hoot-plan.md

### hoot 재생 계획 (hoot zip 항목을 원래 드라이버로)

> 전체 순서 (modizer 형식과 합친 것)는 [`total-plan.md`](legacy.md).
> 2026-12-02 다시 씀: 이제부터는 **hoot_all에서 재생 형식이 없는 항목을 줄이는 것**이 먼저다 (2 · 3절). 예전 계획 (무음 · 음질, H4~H7)은 4절로 미뤘다.
> hoot 작업을 다시 시작할 때 이 파일부터 읽는다. v2.3.0~v2.3.28 (2026-11-21)의 원본 소스 대조 · 무음 정리 기록, v2.5.11~12 (H1 · H2a)를 바탕으로 했다.
> 항목별 판별 상세 · 진단 명령은 [`hoot-status.md`](legacy.md), 할 일 체크박스 전체는 [`todo.md`](todo.md).

#### 1. 기준

- **hoot 2001년판 소스** `_incoming/hoot code/hootsrc20011006` (Shift-JIS): 모호한 동작은 이 소스로 정하고, 루틴이 있으면 이 소스를 우선 (사용자 요청).
  - 있는 것: Z80 기종 드라이버 (PC-88 mucom88 · oldfalcom · hydlide3 · xtalsoft · ed2 · snatcher …, X1 mucomx1, MSX scc · kss · ds4, X68000 x68k · mxdrv, HES), 공통 칩 래퍼 (`ssFMTimer` · `ssYM2203/2608/2151` · `ssAY8910` · `ss051649` …).
  - **없는 것**: PC-98 x86 드라이버 전부, 뒤에 생긴 generic 규약 (pc98vx 7D0h, x68k E00010h, pc88 · x1 · msx generic 포트). 2001년 쪽이 더 낡은 부분은 따르지 않는다 (5절).
- 다음 판 hoot.exe의 옵션 설명 문자열은 `_incoming/Hootarchive/hoot.exe`에서 뽑아 쓴다 (예: `baseclock` = "Z80 execute base clock (MHz)", `use_vrtc` = "use VSYNC interrupt 1:15KHz 2:24KHz", X1 `data` = "I/O port memory").

#### 2. 지금 상태 — hoot_all 재생 형식 (2026-12-08, v2.5.50)

`_incoming/Hootarchive/hoot_all.xml` (`build_hoot_all.py`가 데이터 폴더의 zip 기준으로 만든 xml_all/) 8,918항목 중 **8,653 재생 가능 · 265 안 됨** (v3.0.19).
다시 세기: `py -3 -I docs/hoot-unplayable.py` (HootArchive.Playable 규칙을 C# 소스에서 읽음). "재생 가능" = 형식이 있다는 것뿐 — 소리가 나는지는 조사 명령 (6절)으로.

| 폴더 | 안 됨 / 전체 | 안 되는 것 |
|---|---|---|
| roms (아케이드) | **155 / 1,329** | 3절 U1 · U4 · U5 (v2.5.40: 세가 Model 2A · 3 SCSP 33 됨, v2.5.41: 코나미 Hornet · GTI Club RF5C400 12 됨, v2.5.42: 세가 Model 1 보드 · System Multi 32 MultiPCM 8 됨, v2.5.43: 케이브 · Battle Bakraid YMZ280B 7 됨, v2.5.44: 세타 계열 X1-010 9 됨, v2.5.45: 아케이드 YM2608 3 됨, v2.5.46: 코나미 VLM5030 2 됨, v2.5.47: 코나미 gx400 K005289 5 됨, v2.5.48: 풍기 fg3 YMF278B 1 됨, v2.5.50: 타이토 Z bshark 1 됨, v3.0.15: 남코 System 11 · 22 · NB-1 C352 39 됨, v3.0.16: 남코 System 12 · 23 · ND-1 H8/3002 + C352 35 됨, v3.0.17: 아이렘 M92 V35 + GA20 16 됨, v3.0.18: 타이토 ZN · G-Net ZOOM MN10200 + ZSG-2 7 됨, v3.0.19: 남코 NA-1 · NA-2 C69/C70 + C219 11 됨) |
| smd (메가드라이브) | **100 / 250** | 게임별 형식 100가지 (sonic1 · ps4 · gunstar …) — 3절 U3 |
| pc98 | 7 / 3,258 | rashin 5 · burai 1 · pc98dos amd98 Dome 1 (v2.5.26: pc98vx amd98 · soundorchestra 됨) |
| fm7 | 0 / 38 | (v2.5.27: fm7 · fm77av xanadu · xanadu2, mucomfm ys · ysav 됨) |
| sc3000 | 0 / 7 | (v2.5.24 `HootSg1000`로 모두 됨) |
| mv | 0 / 4 | (v2.5.25 `HootMyVision`로 모두 됨) |
| pc88 | 1 / 553 | pc88 8801-10 Laptick (v2.5.26: starship · pc80sr opn · konami snatcher 됨) |
| pico | 0 / 3 | (v2.5.28 `HootPico`로 모두 됨) |
| msx | 2 / 769 | dq1 · dq2 (hoot.exe에 드라이버 · 표 없음 — 게임 소리 드라이버를 직접 찾아야 함) |
| pc · x1 | 0 · 0 | (v2.5.25: pcatdos ps1 · x1 opn 됨) |
| X68k · snes · gb · nes · pc88va · pc9821 · fmtowns | 0 | — |

소리 남 (예전 조사, 표본): PC-98 DOS 295 / 303 · PC-88 522 / 535 · X1 150 / 152 · MSX 527 / 530 · X68000 510 / 553 (처음 몇 초의 키온 수, 귀로 확인 아님).

#### 3. 다음 단계 — 재생 안 되는 항목 줄이기 (추천 순)

- [ ] **U1. 있는 보드 배치 넓히기 (아케이드, 새 칩 없음, 약 120항목)** — MAME 사운드 맵을 보고 기존 클래스에 배치 · 형식 이름만 더한다. 묶음 하나 = 커밋 하나.
  - [x] **U1-a (v2.5.15)** YM2151 + OKI Z80 보드 8항목: dooyong superx, atlus blazeon · wingforc, dataeast nslasher, raizing bgaregga, banpresto agallet · sailormn · metmqstr (곡 8초 안 소리 8 / 8). 알아낸 것: Battle Garegga = 부팅 뒤 메인이 55h를 먼저 보내야 곡 명령을 받음 · hoot code offset 8000h는 실제 ROM 0. 케이브 Z80 = 포트 20h (메인 쪽 래치 상태)가 0이어야 진행. Sailor Moon = 메인이 화면마다 명령 0000h를 보내야 본 고리가 돎 (부팅 중엔 보내면 Air Gallet이 멈춤 → 곡 시작부터).
  - YM2151 + OKI (`HootOpmBoard`) 남은 것: raizing mahou × 2 · batrider, toaplan truxton2 · enmadaio · tp × 3, technosoft hyperduel, tatsumi apache3, jaleco lomakai, capcom sf1 (+ MSM5205), tad cabal, technos ddragon, sega system24 × 4, atari gauntlet × 2
  - [x] **U1-b (v2.5.16)** YM2610 7항목: videosystem fromanc4 (= fromanc2 배치) · taotaido (= aerofgt 배치) · f1gp · pipedrm · inufuku, psikyo sengoku (samuraia), easttechnology gigandes (타이토 X 사운드 — 포트 0 · 1 = 종류 바이트 0, 곡 번호는 포트 2 · 3). f1gp2 (같은 f1gp 형식)는 아직 조용.
  - YM2610 남은 것 (원래 목록): videosystem f1gp × 2 · fromanc4 · pipedrm · inufuku · taotaido, psikyo sengoku, easttechnology gigandes, taito ~~spacegun~~ · 2mindril · ~~bshark~~ (Z 시스템 — v2.5.50 `HootTaitoZ`: 서브 68000이 YM2610을 직접)
  - [x] **U1-c (v2.5.17)** YM2203 20항목 (`HootOpmBoard` Opn 모드): banpresto mazinger · macross2, marble hotdogst, atlus pwrinst1 · pwrinst2, nmk tdragon2, upl tharrier (manybloc), kaneko airbuster · djboy · hvyunit, capcom lastduel · madgear, jaleco argus · valtric · butasan × 2 · momoko · exerizer. tharrier 자체는 아직 조용.
  - [x] **U1-d (v2.5.18)** YM3812 · YM3526 8항목 (`HootOpmBoard` Opl 모드): deniam karianx · logicpro, f2system crospang · heuksun, yunsung magicbub, toaplan snowbros, nichibutsu cclimbr2 · legion. logicpro · legion은 소리가 약함, tecmo spbactn · snk aso는 배치만 (무음, 재생 목록에서 뺌).
  - [x] **U1-e1 (v2.5.19)** 코나미 K054539 4항목 (`HootKonami54539`): dadandan · gaiapolis · polycomm (mystwarr 맵), prmrsocr (E000h~E12Fh).
  - [x] **U1-e2 (v2.5.20)** 코나미 K007232 · K053260 6항목: blkpanther · flakattack · weclemans · gradius3 · tmnt (`HootKonamiK007232`), glfgreat (`HootKonami53260`). weclemans · glfgreat 첫 곡은 약함.
  - [x] **U1-e3 (v2.5.21)** 코나미 SN · AY 7항목: 새 `HootPsgBoard` (circusc · mikie · trackfld · hyperspt · sbasketb), `HootKonamiAy` (rocnrope · hustler).
  - [x] **U1-f (v2.5.22)** Z80 + AY 9항목 (`HootPsgBoard`): bombjack · swimmer (guzzler) · solomon · cop01 · magmax · tubep · fcombat · masao. calorie · mainsnk · canvas는 무음 (total-todo).
  - [x] **U1-g (v2.5.23)** 남코 WSG 메인 CPU 4항목 (새 `HootWsgMain`): pacman · jrpacman · rallyx · nrallyxb. pengo × 2 (Sega 315-5010 암호 CPU) · pp · pp2 (zip 없음)는 남김.
  - YM2203 남은 것 (원래 목록): nmk nmk004 × 3 · tdragon2, banpresto mazinger · macross2, atlus pwrinst1 · pwrinst2, kaneko airbuster · djboy · hvyunit, marble hotdogst, upl tharrier × 2 · ninjakid2, capcom lastduel · madgear (`HootCapcomOpn`), jaleco argus · valtric · exerizer · momoko · butasan × 2, sega angelkds · spcpostn, 타이토 L System (cachat · horshoes · palamed · kurikint · flipull · fhawk)
  - YM3812 (`HootToaplan` · `HootYunsung`): toaplan snowbros · fireshrk · vimana · tekipaki · wardner · pipibibs, deniam16b × 2, crospang × 2, tecmo spbactn, yunsun16
  - 코나미 단독 보드 약 40: K007232 (ajax · chqflag · gradius3 · flakattack · blkpanther · weclemans · spy · bottom9 · fastlane · hotchase · mainevt · tmnt), K053260 (glfgreat · overdrive · rollerg), K054539 (gaiapolis · dadandan · polycomm · prmrsocr · zr107 × 4), YM2151 (contra · jackal · surpatk), YM2203 (labyrunr · bladestl · combatsc × 2), SN76496 / AY (gberet · mrgoemon · circusc · shaolins · kontest · divebomb · mikie · megazone · rocnrope · hustler · gyruss · ~~gx400 × 5~~ (**p3-e3 끝, v2.5.47** `Chips/K005289` + `HootKonamiGx400`))
  - Z80 + AY × 2~3 옛 보드 약 25: tehkan bombjack · pbaction · swimmer × 2 · worldcup × 2 · starforce × 3 (SN), tecmo solomon, nichibutsu magmax · cop01 · tubep, toaplan tigerh · perfrman · slapfght × 2, capcom higemaru · sonson · 1942, dataeast btime · disco, sega calorie, snk mainsnk × 2, taito chaknpop · arkanoid, nintendo popeye, bootleg masao, technos excthour · bigprowr, jaleco fcombat, universal mrdo (SN), sega bankp · combh (SN × 3)
  - 남코 WSG (`HootNamcoWsgZ80` 재사용 시험): pacman · jrpacman · rallyx × 2 · pp · pp2, sega pengo × 2
- [ ] **U2. 작은 가정용 (칩은 이미 있음)**: ~~sega sg1000 7~~ (**U2-a 끝, v2.5.24** `HootSg1000`: hoot.exe 롬 CRC32 표 → `Sgc` SG-1000 모드), ~~nichibutsu myvision 4~~ (**U2-b 끝, v2.5.25** `HootMyVision`, ascii16 · x1 opn · ps1도), ~~fm7 팔콤 xanadu · xanadu2 · mucomfm ys 9~~ (**U2-d 끝, v2.5.27** `HootFm7` 팔콤 형식: PATCH의 FD80h~FD85h 규약), ~~sega pico 3~~ (**U2-e 끝, v2.5.28** `HootPico`: hoot.exe 롬 CRC32 표 → 68000 + SMPS 68k), msx dq1 · dq2 2 (남음), ~~pc88 4 · pc98 15~~ (**U2-c 끝, v2.5.26**: amd98 · soundorchestra · starship · snatcher · pc80sr 됨, 남음 = rashin 5 · burai 1 · pc98dos amd98 Dome · pc88 8801-10), ~~pcatdos ps1 · x1 opn 각 1~~
- [ ] **U3. 메가드라이브 게임별 형식 100**: 롬 한 개 + 곡 코드뿐, 진입 주소 옵션 없음 → hoot가 게임마다 드라이버 위치를 안다. 엔진별로 묶어 (SMPS 68k: sonic1 · sonic2 · shinobi …, 코나미 · 테크노소프트 tf2~4 · 팔콤 등) 엔진 하나에 진입점 표를 두는 방식. 먼저 100개를 엔진별로 분류.
- [x] **U4. 이미 계획했던 타이토 보드 (16)**: (**U4-c 끝, v2.5.36**: cybertnk = `HootCyberTank` (사운드 CPU는 68000이 아니라 Z80 + Y8950 × 2, ADPCM 칩 둘), galastrm = F3 보드 (pcms 표본 형식); **U4-a 끝, v2.5.34**: tnzs × 2 · insectx · plumppop · kageki · chukatai · arkanoid2 = `HootTaitoOpn.TnzsSub`; **U4-b 끝, v2.5.35**: kikikai · kicknrun = `HootTaitoOpn.Mexico86Sound`, kage = YM2203 × 2, halleysc × 2 = `HootTaitoSj`) H2b (tnzs × 2 · insectx · plumppop · kageki · chukatai · arkanoid2 · kicknrun · kikikai · halleysc × 2 · kage), H3 cybertnk (68000 + Y8950 × 2), galastrm (ROM 이름 차이) — 아래 H2 · H3에 자세히
- [ ] **U5. 새 칩 · 새 CPU (약 190, 항목 많은 순)**
  - **C352** + 사운드 CPU H8/3002 · M37702: 남코 System 11 · 12 · 22 · NB-1 · ND-1 **74**
  - ~~SCSP (세가 Model 2A) 24 · YMF292 (Model 3) 9~~ (**P3 p3-a 끝, v2.5.40** `HootSegaScsp` + `Chips/Scsp`: 곡 요청 = MIDI [A0h][뱅크 10h~][곡], 부팅 4초) · ~~YM3438 + 315-5560 (Model 1 · System Multi) 8~~ (**P3 p3-c 끝, v2.5.42** `HootSegaMultiPcm` + `Chips/MultiPcm`: Model 1 = UART [A0h][위][아래], Multi 32 = E700h)
  - GA20 (아이렘 M92, + V30 계열 사운드 CPU) 16
  - ~~RF5C400 (코나미 Hornet · GTI Club) 12~~ (**P3 p3-b 끝, v2.5.41** `HootKonamiHornet` + `Chips/Rf5c400`: 곡 요청 = K056800 레지스터 0~3 + 7)
  - ~~X1-010 (세타 계열) 9~~ (**P3 p3-d2 끝, v2.5.44** `HootSeta` + `Chips/X1010`: 메인 68000 + hoot 패치 E00000h 처리기) — 남음: blandia · gundamex · grdians · myangel × 2 (seta2 TMP68301) · utoukond (Z80 + YM3438)
  - ~~YM2608 아케이드 (hatris · tail2nos · wc90) 3~~ (**P3 p3-e1 끝, v2.5.45** `HootYm2610Board` Hatris · Tail2nos · Wc90 배치)
  - C219 (남코 NA-1) 11 · C140 (System 21 · 21B) 7 — C140은 있음, CPU만 확인
  - ~~YMZ280B (케이브 · eighting) 7~~ (**P3 p3-d1 끝, v2.5.43** `HootCave` + `Chips/Ymz280b`: 케이브 = 메인 68000 + hoot 패치 우편함 7F0000h, bbakraid = Z80 래치 + NMI) · ZSG2 (타이토 ZN · G-Net) 7 · ~~YMF278B (fuuki fg3) 1~~ (**p3-e4 끝, v2.5.48** `Chips/Ymf278b` · `Ymf278bPcm` + `HootFuuki`) · YM2608 아케이드 (tecmo wc90 · videosystem hatris · tail2nos) 3
  - VLM5030 음성 (코나미 hyperspt · jailbrek · sbasketb · trackfld · yiear · ddribble · rocknrage) — **p3-e2 끝, v2.5.46** `Chips/Vlm5030` + `HootKonamiVlm`: ~~ddribble · rocknrage~~ 됨. 남음: jailbrek · yiear (사운드 CPU 없음 — 메인 CPU 게임 프로그램, hoot는 게임별 클래스), hyperspt · trackfld · sbasketb · salamander 음성 (보드는 이미 돌지만 VLM은 뺌)
  - 그 밖: sega systeme 3 (세가 PSG) · newufo · ufo21, MSM5232 equites × 2 (`Chips/Msm5232` 있음), kaneko bloodwar · nmk bjtwin (OKI만, 68000 쪽)

##### 예전 단계 (H) — 진행 기록

- [x] **H1. MSM5232 칩** — v2.5.11: `Chips/Msm5232` + `HootTaitoMsm` (flstory 5 · nycaptor 3 · msisaac · buggychl, 10 / 10 · 426 / 449곡). 배치는 MAME sound_map (flstory · 40love · nycaptor · wyvernf0 · msisaac · buggychl.cpp), 드라이버는 "소리 켬" 명령 (EFh, buggychl FFh) 전에는 곡을 안 틂. lsasquad는 MSM5232가 아니라 YM2203 + AY → H2로.
- [x] **H2. 타이토 래치식 보드** (YM2203 계열 먼저 — 사용자가 들어 보고 싶어 함). H2a ✅ v2.5.12 `HootTaitoOpn`: lsasquad · kabukiz (래치, 20 / 20곡). H2b-1 ✅ v2.5.34 옛 tnzs 서브 CPU 7항목 (`Cmd.SharedRam`, 메인 인사 · MCU 확인은 롬 고침으로 건너뜀, EFh 소리 켬 — total-todo U4-a). H2b-2 ✅ v2.5.35 kikikai (명령 9FFFh) · kicknrun (A700h) · kage (래치 + NMI, YM2203 둘 — 전에 안 된 것은 EFh 소리 켬이 없어서) · halleysc (SJ 보드 그대로 + EFh) — H2 끝. 아래는 옛 기록: 공유 RAM으로 요청을 받는 보드 — 옛 tnzs 보드의 서브 CPU (extrmatn · tnzsjo · kageki · chukatai · insectx · plumppop: ROM ~7FFFh + 뱅크 8000h~9FFFh (A000h), YM2203 B000h, RAM D000h~, 공유 E000h~EFFFh, vblank IRQ) · mexico86 계열 사운드 CPU (kicknrun · kikikai: 공유 8000h~A7FFh, YM2203 C000h) — 게임마다 요청 자리를 디스어셈블로 찾아야 함. 알아낸 것 (2026-12-01): kikikai 사운드 CPU는 부팅 때 ROM 0000h~7FFFh 합이 0인지 확인 (아니면 007Fh에서 멈춤), IRQ마다 9A9Dh (0이 아니면 처리 · 지움) · 9A95h · 9A99h~ (0까지 목록)를 읽음 — 9A9Dh는 곡 번호가 아니라 깃발로 보임. 다음 방법: 사운드 CPU를 몇 초 돌려 공유 RAM에서 읽기만 하고 쓰지 않는 자리 (메인 → 소리 입력)를 모은 뒤, 자리마다 곡 번호를 넣어 FM 키온이 나는 곳을 찾는 시험 (HootTaitoOpn에 Cmd.SharedRam 추가). 이 보드들도 "소리 켬" (EFh) 같은 문이 있을 수 있음 — H1 · H2a의 victnine · nycaptor · buggychl (FFh) · lsasquad 모두 있었음. 그다음 tnzs 계열 (tnzs · kageki · chukatai · plumppop · arkanoid2 · insectx · kabukiz), halleysc (AY × 4), kikikai · kicknrun, Legend of Kage 마무리 (4절). MAME 사운드 맵을 보고 `HootCapcomOpn` (래치 + YM2203 둘) · `HootTaitoOpm` (TC0140SYT) 배치로.
- [x] **H3. 68000 사운드 보드**: ~~bshark~~ · ~~spacegun~~ ✅ v2.5.50 (`HootTaitoZ`: MAME taito/taito_z.cpp bshark_cpub_map · spacegun_cpub_map — 서브 68000 + YM2610, hoot 타이토 Z 클래스의 나눈 RAM 명령 고리 버퍼 / 프레임마다 명령 낱말). ~~cybertnk~~ ✅ v2.5.36 (`HootCyberTank`: MAME misc/cybertnk.cpp — 사운드 CPU Z80 3.58MHz, Y8950 × 2 → YMF262 두 뱅크 + Y8950 ADPCM 둘, 이 프로그램 안 명령 DCh rr vv 칩 번호, 곡 F7h~FEh · 효과음 01h~25h 54곡 모두 소리).
- 아래 H4~H7 · 그 밖은 이미 재생 형식이 있는 항목의 무음 · 음질 일 → **U1~U5 뒤로 미룸** (2026-12-02).
- [ ] **H4. PC-88 남은 13** (4절) · Lizard 추적, **OPNA ADPCM RAM** (mazekun · hardrank 효과음 · PMD88).
- [ ] **H5. PC-98 86 PCM 소리** (지금 포트 A466h~A46Ch 흉내만 · 무음): 86 PCM FIFO를 칩으로. PMD86의 P86DRV 동작은 modizer M3-3b (`Chips/P86Chip`, PMDWin p86drv.cpp)에서 알아 둔 것을 참고하되, hoot는 원래 드라이버가 포트를 직접 쓰므로 하드웨어 (FIFO · 속도 · 음량 · 팬 레지스터) 쪽으로 만든다. 함께: fm_mix / ssg_mix · pcm_mix 옵션 반영.
- [ ] **H6. 곡 길이 · 이동**: 기계 흉내 곡은 지금 3분 고정 + 페이드 → 되풀이 · 무음 감지, 이동은 기계 상태 저장 · 되돌리기로 빠르게.
- [ ] **H7. 귀로 확인**: 아케이드 보드들 (8-8a~h) · PC-98 · X68000의 템포 · 음높이를 hoot / MAME와 비교.
- [ ] 그 밖 (`todo.md` 4장): PC/AT 무음 6 · SB16 PCM, X68000 PCM8 (TRAP #2) 12항목, TMS5220 음성, M72 DAC 샘플, uPD7759 마스터 모드, VGM 내보내기 듀얼 칩 클럭.

#### 4. 남은 무음 · 미지원과 알아낸 원인

| 기종 | 항목 | 알아낸 것 |
|---|---|---|
| PC-98 | 5th2 (UKKY MDZN) | 드라이버가 파일 열기 실패 때 `OR CS:[BP+4],1`로 자기 코드 (02A4h)를 1비트 고침. mdznplay가 DS:DX = CS:07E2h (쓰레기 이름)로 기능 0을 부름. hoot가 이 열기를 어떻게 넘기는지 모름 |
| PC-98 | regpow3s | 아무도 안 가로챈 INT EFh를 부름 (다른 상주 프로그램 필요) |
| PC-98 | strodai2 · zenith | 여러 드라이버 얽힘 / MIDI 판 — 못 봄 |
| PC-88 | Lizard | 메인 고리에서 도는 시퀀서 (00B2h 대기 루틴이 EI 후 타이머 IRQ로 B1h를 지움). 더 추적 필요 |
| PC-88 | Gall Force · Byouin · Shutendouji · P1 데모 × 2 | 인터럽트가 안 들어옴 (byouin은 N88-BASIC F3xxh 벡터 · E814h 훅 기대) |
| PC-88 | Prajator × 2 | 부팅이 명령 대기에 안 닿음 |
| PC-88 | Yokosuka Wars · Super Pit Fall | 칩 쓰기는 있는데 키온 없음 |
| PC-88 | Mazekun (ADPCM만) · Wingman Special (zip에 곡 파일 없음) | ADPCM RAM 미구현 / 자료 문제 |
| X1 | Super Laydock × 2 | PROG 재생 루틴이 곡 자료를 HL = 6000h에서 읽음. xml에 mdata_addr 없음 (기본 4000h를 바꾸면 다른 40여 항목 무음) |
| MSX | Rona × 2 | 시작 코드 049Dh가 6개 넣고 CALL D2F0h, D2F0h 끝은 6개 꺼내고 RET → 돌아갈 곳 어긋남 (항목 자체 결함) |
| MSX | fukujin1 PSG | 목록의 첫 곡들이 FM 자료 (FM00~FM04) |
| X68000 | cos68snd + tank.x 묶음 약 13 | xml 오프셋 ↔ zip의 큰 TANK.X 판 차이 |
| 타이토 | opwolf ADPCM · darius ADPCM | ADPCM 칩 자리 다름 / 둘째 Z80 (MSM5205) 미구현 |

#### 5. 꼭 기억할 규칙 (다시 틀리기 쉬운 것)

- **OPN 타이머 (hoot ssFMTimer)**: 깃발은 LOAD (27h bit0/1)만으로 선다, IRQ는 ENABLE (bit2/3)일 때 넘칠 때마다 한 번씩. PC-98 · PC-88에 적용. X68000 OPM은 실기 규칙 그대로 (hoot 규칙으로 바꾸면 bw68snd가 무음).
- **RAZE**: hoot의 Z80은 레지스터 0으로 시작 (KOEI X1 PATCH가 E239h `NOP · RET M`으로 들어감). Mega Drive Z80에는 적용하면 하나 줄어서 안 함.
- **DOS (hoot식, 실제 DOS 아님)**: 프로그램 시작 DI = 0, 주 8259 = SFNM (ICW4 1Dh), 핸들 256개 (rom file offset = 핸들 번호), `dummysndrom` = A3FEEh bit3, 파일 이름: 폴더 없으면 잎 이름, fileNN.EXT는 zip 순서 NN번째.
- **PC-88**: `baseclock` 기본 8MHz; mfile_size > mdata_size = 파일 버퍼 · 곡 코드 8~23비트 = 위치; RTC · VRTC는 `use_rtc` · `use_vrtc`로만; 사운드 보드 II (A8h~)는 모든 형식에 둠 (OPN 판에서 빼면 thexder88이 무음); OPN 판 46h/47h를 FFh로 하면 f_crisis가 멈춤.
- **MSX**: BIOS 0000h~3FFFh = C9h (단 0006h/0007h = 98h, 002Bh~002Fh = 0); FM-PAC 롬이 있으면 SLTWRK (FD09h + sec×8 + 2) = 3000h · FCC1h bit7; 시스템 타이머 E6h; SCC+ 카트리지는 A8h 슬롯 ≠ 3인 페이지에만.
- **SCC VGM 클럭**: 규약 1.789772MHz (÷16). 재생기는 2.5MHz 아래면 두 배로 읽음 (`SccEmulator.InputClock`).
- **푼 zip 표시 (`HootArchive.Mark`, 지금 `.fmopl_hoot76` — v2.5.12 뒤 U1 · U2-a 동안 안 올렸던 것을 v2.5.25에서 올림)**: 색인은 첫 풀 때 Playable인 항목만 넣는다 → **Playable에 형식을 더할 때마다 숫자를 올린다**. archive="a,b" = 이 zip + 같이 쓰는 zip (`HootArchive.Files`).
- **SelfTest 실제 파일 시험은 저장소의 bin에서 돌릴 때만** 돈다 (스크래치에 복사한 exe는 `_incoming`을 못 찾아 SKIP). zip 시험이 "missing …"으로 많이 실패하면 `%TEMP%\FMOPLTool\zip` 캐시 (표시는 남고 파일이 지워짐)를 치운다.
- 조사 결과 비교는 줄마다 상태를 맞대어 본다 (게임 이름에 깨진 글자가 있으면 키가 어긋나 놓친 적 있음 — Blassty).
- hoot 속도 시험 (pc98dos PMDB2 Daydream · pc98vx Lord Monarch의 "실시간 배수")은 기계가 바쁘면 떨어진다 — 다른 일을 돌리지 않을 때 다시 볼 것.

#### 6. 도구 · 진단 방법

- **Z80 역어셈블**: z80dis가 anaconda에 있음 → `/c/Users/Lenovo/anaconda3/python.exe`로 실행 (기본 python에는 없음). 스크래치에 `zdis.py`를 만들어 `python zdis.py 파일 적재주소 시작주소 개수 [파일오프셋]`:
  ```python
  from z80dis import z80
  def dis(data, base, start, count):
      pc = start
      for _ in range(count):
          off = pc - base; dec = z80.decode(data[off:off+4], pc); n = dec.len or 1
          print('%04X  %-12s %s' % (pc, data[off:off+n].hex(' '), z80.disasm(data[off:off+4], pc))); pc += n
  ```
- **x86 · 68000 역어셈블**: 기본 python의 capstone (`capstone.Cs(CS_ARCH_X86, CS_MODE_16)`).
- **조사 명령** (SelfTest, 폴더는 `_incoming/Hootarchive/…`): `--hoot98survey pc98 300 6` · `--hoot88survey pc88 1000 8` · `--hootx1survey x1 1000 8` · `--hootmsxsurvey msx 1000 8` · `--hootx68survey X68k 1000 6` · `--hootatsurvey pc 1000 6` · `--hootmdsurvey smd 1000 6` · `--kssurvey msx 1000 6`. 곡마다: `HOOT_SONGS=1 … --test hoottaitoopm` 등.
- **PC-98 추적**: `--hoot98trace zip 항목 초` + 환경 `HOOT_STEP=세그먼트 HOOT_STEP_NOW=1` (명령 하나씩), `HOOT_TITLE=n` (몇째 곡).
- **임시 진단 (커밋 안 함)**: MSX · PC-88 기계를 부팅 → 곡 → `Run(작게)` 반복하며 PC 표본 · 메모리 덤프 · "SP가 튈 때 / IFF가 꺼질 때 / 어떤 바이트가 바뀔 때" 직전 PC 고리를 찍는 `DiagMsx.cs` (`--diagmsx` · `--diag88`)를 만들어 썼다. 다시 필요하면 같은 모양으로 (Boot · Play · `m.Run(1)` 고리 + `Queue<string>`).
- **버전별 재현**: `git worktree add 스크래치/wt 커밋` → 그 안에서 빌드 · 한 zip만 든 폴더로 조사 → `git worktree remove`.

#### 7. 작업 방식

- 한 단계 = 커밋 하나 (`vX.Y.Z: …` 한국어), `Directory.Build.props` 판 올림, `README.md` · `docs/hoot-status.md` · `docs/todo.md` · 이 파일 갱신, SelfTest 시험 추가 → 전체 SelfTest 통과 후 커밋. 푸시는 요청이 있을 때만. 시작 전에 `git fetch` (두 PC에서 푸시).
- U 단계마다 `py -3 -I docs/hoot-unplayable.py`로 "안 됨" 수가 준 것을 2절 표에 적는다 (형식을 Playable에 더했으면 5절대로 푼 zip 표시 숫자도 올림).
- 바꾸기 전 · 뒤 조사를 같은 설정으로 돌려 줄어든 항목이 없는지 줄마다 비교. 근거 없는 변경 · 효과 없는 변경은 되돌린다 (v2.3.x에서 되돌린 것: 명령 포트 래치, OPN 판 46h/47h = FFh, starship 형식, FM-PAC 7FF4h/7FF5h, Mega Drive 레지스터 0, PC-88 보드 II를 OPNA만, X1 기본 6000h, Kage).

#### 8. 끝난 단계 (원본 소스 대조 v2.3.0~v2.3.28)

| 판 | 내용 | 결과 |
|---|---|---|
| 2.3.0 | PC-98 OPN 타이머 = hoot 규칙 (깃발은 LOAD만, IRQ는 ENABLE일 때 넘칠 때마다), 8259 종 요청 보존, VA 사운드 보드 II | PC-98 표본 283 → 285 |
| 2.3.1 | X1 `data` = I/O 메모리, 나머지 포트 되읽기, CTC 카운터 TC 없이 256 | X1 143 → 148 |
| 2.3.2 | X68000 24비트 버스, DMA SCR = 주소 증가, PPI 처음 값, zip 안 ZMSC.X | X68000 499 → 510 |
| 2.3.3 | PC-88 타이머 규칙 · SINTM (32h/AAh) · 사운드 보드 II A8h~ADh | PC-88 487 → 499 |
| 2.3.4 | MSX BIOS 영역 = RET · 빠진 진입점 · JIFFY · PSG 되읽기 · SCC 미러 | MSX 481 → 494 |
| 2.3.5 | PC-88 `baseclock` (기본 8MHz) | 499 → 503 |
| 2.3.6 | PC-88 옛 팔콤 (oldfalcom.cpp 이식: xanadu · xanadu2 · asteka2 · romancia), 8801-11 · generic | 509 / 533 |
| 2.3.7 | MSX ds4 (ds4.cpp 이식, Legacy of the Wizard) | 58 / 58 |
| 2.3.8 | KSS: BIOS = RET, PSG 되읽기, `--kssurvey` | 314 / 330 그대로 |
| 2.3.9 | MSX SCC+ 카트리지 RAM 따로 (kgc3) | 495 / 498 |
| 2.3.10 | X1 · PC-88 · MSX Z80을 레지스터 0으로 시작 (RAZE) | X1 150, ASTEKA II 7 / 8 |
| 2.3.11 | SCC VGM 클럭 = 1.789772MHz (÷16) | K007232 보드 SCC 옥타브 고침 |
| 2.3.12 | HES VBlank IRQ1, PC-98 OPN FM 레지스터 읽기 = 0 | — |
| 2.3.13 | X68000 mxdrv → MDX 재생기 | sz2w · kowin3 |
| 2.3.14 | archive="a,b" 항목 · MSX fmbios, 푼 zip 표시 62 | MSX 524 / 530 |
| 2.3.15 | PC-88 곡 덩어리 위치 = 곡 코드 8~23비트 (KOEI · Snatcher) | 517 / 535 |
| 2.3.16 | PC-98 `dummysndrom` = 메모리 스위치 4 bit3 | majoriko |
| 2.3.17 | PC-98 파일 이름 맞추기 (폴더 없는 묶기 · fileNN 별칭) | 289 / 303 |
| 2.3.18 | DOS 시작 DI = 0 | 291 |
| 2.3.19 | PC-98 8259 주 PIC SFNM | 293 |
| 2.3.20 | DOS 핸들 256, PC-98 조사 sound-later | 295 / 303 |
| 2.3.21 | MSX FM-PAC 부팅 상태 (SLTWRK · 슬롯 0 확장) | 526 / 530 |
| 2.3.22 | MSX 시스템 타이머 E6h · E7h | 527 / 530 |
| 2.3.23 | PC-88 RTC · VRTC는 옵션으로만 (E6h 무시) | 522 / 535 |
| 2.3.24 | 타이토 ringrage · ridingf · gseeker → F3 보드 | 43 / 46곡 |
| 2.3.25 | 타이토 rainbow · opwolf · daisenpuu (Taito X 배치) | Twin Hawk 8 / 8 |
| 2.3.26 | 타이토 volfied | 12 / 12 |
| 2.3.27 | 타이토 darius (YM2203 둘) | 18 / 19 |
| 2.3.28 | 타이토 mlanding | 7 / 7 |

---

## 4. hoot-status.md

### hoot 재생 작업 현황 (2026-11-20, v2.1.13)

다른 PC(회사)에서 이어 하기 위한 기록. 자세한 할 일 목록은 원래 `_incoming/Todo.md`(git에 안 들어감)에 있었고, 그중 이어 하는 데 필요한 것을 여기에 옮겼다.

#### 0. 이어 하기 전에

- **시험 자료는 저장소에 없다**: `_incoming/Hootarchive/` (hoot 배포본: `xml_new/` 목록 · `pc98/` 1,709 zip · `pc/` 480 zip · `snes/` · `msx/` · `nes/` · `gb/` …)는 `.gitignore`. 회사 PC에도 같은 자리(`_incoming/Hootarchive`)에 두면 실제 파일 시험 · 진단이 돈다. 없으면 실제 파일 시험은 `SKIP`으로 넘어간다 (합성 시험은 그대로 통과).
- 작업 방식: 단계마다 커밋 하나 (`vX.Y.Z: …` 한국어 메시지), `Directory.Build.props` 버전 마지막 번호 올림, README 갱신, SelfTest 전부 통과 후 커밋.
- 시험: `dotnet run -c Release --project tests/AdlibComposer.SelfTest` (전체, 지금 890개 통과), 묶음만: `-- --test pc98` · `hoot98` · `hootgen` · `hootmsx` · `hoot88` · `hootx1` · `hootneo` · `hoottaito` · `hootopm` · `hootarcade` · `hootdeco` · `hootms1` · `hoots16` · `hootcps2` · `hootspcm` · `hootmd` · `hootx68` · `pcat` · `hoot`.
- hoot 문서: http://retropc.net/yui/hoot/PC98.TXT (https 안 됨, http로). 그 밖의 기종(PC/AT · MSX · PC-88 · X1 …) 문서는 없음 — 목록의 시작 코드(rom "patch" 등)를 역어셈블해 규약을 맞춘다.

#### 1. 지금까지 (v1.21.0 ~ v2.1.13)

| 판 | 단계 | 내용 |
|---|---|---|
| 1.21.0 | 7b-1 | x86 CPU (80286 리얼 모드) `Audio/Cpu/X86.cs` |
| 1.22.0 | 7b-2 | MS-DOS 흉내 `Dos/DosMachine.cs` · `DosFileSystem.cs` |
| 1.23.0 | 7b-3 | PC-98 기계 `Dos/Pc98Machine.cs` (PIC · PIT · OPN/OPNA · BEEP · hoot 포트 7E0h~) |
| 1.24.0 | 7b-4 | hoot 항목 → `.hoot` 파일 (zip을 풀 때) → Jukebox, 스스로 도는 칩 |
| 1.25.0 / .1 | — | 왼쪽 목록 **[hoot]** 트리 (제작사 → 장비 → 게임 → 곡), 곡 파일 없음 = 빨강 |
| 1.26.0 | 8-1 | SPC · KSS · NSF · GBS 항목을 곡 코드로 재생 (717항목 · 17,972곡) |
| 1.27.0 | 8-2 | PC-98 무음 고치기: 보드 INT5 (IRQ12), 마우스 타이머 IRQ13, 공용 드라이버, Shift_JIS 이름 |
| 1.28.0 | 8-3 | PC/AT DOS 기계 `Dos/PcAtMachine.cs` (AdLib OPL2 · SB16 OPL3 · 스피커) |
| 1.29.0 | 8-4 | MIDI 판: MPU-401 / MPU-PC98 (`Dos/Mpu401.cs`, UART + 지능 모드) → 살아 있는 MIDI 곡 |
| 1.29.1 | 8-5 | pc98vx · pc98 (DOS 없는 PC-98, PC-98generic): `HootPc98.BootGeneric` + `Pc98Machine.Generic` (7D0h I/O, 요인 0 → bgm 넣기 → 요인 1) |
| 1.29.2 ~ .7 | — | UI: Jukebox 첫 페이지 · 열기는 왼쪽 목록 / Jukebox만, 파일 안 이전 · 다음 곡, Note · Orgel 곡 길이 막대, 칩 곡 → 노트(`VgmToSong`, 진행 막대), 목록 찾기, 오류 기록 |
| 2.0.0 | 8-6 (MSX) | hoot msx generic: `Audio/HootMsx.cs` (MSX 기계 · hoot 포트 02h~07h, 미리 렌더) |
| 2.0.1 | 8-6 (PC-88) | hoot pc88 opn · opna: `Audio/HootPc88.cs` (PC-8801 기계 · hoot 포트 00h · 01h · 80h, IM 2 VRTC · RTC · OPN 타이머) |
| 2.0.2 | 8-6 (X1) | hoot x1 psg · opm: `Audio/HootX1.cs` (X1 기계 · 16비트 I/O · Z80 CTC · I/O VRAM) |
| 2.0.3 | 8-6 (네오지오) | hoot neogeo: `Audio/HootNeoGeo.cs` (사운드 보드 Z80 + YM2610, M1 ROM 그대로, NMI 명령 · 뱅크 · ADPCM ROM 블록) |
| 2.0.4 | 8-6 (메가드라이브) | hoot megadrive generic_z80 · iyinc: `Audio/HootMegaDrive.cs` (Z80 사운드 쪽 · 카트리지의 Z80 드라이버를 RAM에, 요청 주소) |
| 2.0.5 | 8-7 (X68000) | MC68000 `Audio/Cpu/M68000.cs` + hoot x68k generic: `Audio/HootX68k.cs` (OPM · ADPCM · DMA · MFP, E00010h = hoot가 대신 하는 IOCS · DOS) |
| 2.0.6 | 8-7 (X68000 MIDI) | x68k MIDI 판: YM3802 MIDI 보드 (EAFA00h) → 살아 있는 MIDI 곡 (`HootX68k.LoadMidi`) |
| 2.5.12 | H2a 타이토 YM2203 래치 보드 | hoot taito lsasquad · kabukiz: `Audio/HootTaitoOpn.cs` (Z80 + YM2203 (+ AY), 배치 = MAME lsasquad_sound_map · tnzsb 셋째 CPU (kabukiz_cpu2_map, I/O YM2203 · 래치, 뱅크 = YM 포트 A)). lsasquad = 래치 + NMI (input_merger), YM 타이머 → INT, "소리 켬" EFh (879Eh 깃발, 디스어셈블); kabukiz = 래치 → IRQ hold, YM 타이머 → NMI. 2 / 2, 20 / 20곡. 푼 zip 표시 69 |
| 2.5.11 | H1 타이토 MSM5232 보드 | 새 칩 MSM5232: `Audio/Chips/Msm5232.cs` (MAME msm5232.cpp, Furnace 판에서 옮김 · 출력 속도에서 바로 셈, VGM 안 명령 C9h), hoot taito flstory · nycaptor · msisaac · buggychl: `Audio/HootTaitoMsm.cs` (Z80 + AY · YM2149 (×1 · ×2) + MSM5232, 배치 = MAME sound_map 넷, 래치 + NMI (input_merger), 부팅 때 "소리 켬" 명령 EFh (buggychl FFh)). 10 / 10, 426 / 449곡. 푼 zip 표시 68 |
| 2.3.28 | 타이토 mlanding | `HootTaitoOpm` Rastan 배치 7 / 7 (ADPCM ROM이 항목에 없으면 MSM5205 시작을 무시 — 빈 바이트 스트림을 안 씀). 푼 zip 표시 67 |
| 2.3.27 | 타이토 darius | `HootTaitoOpm` Darius 배치 (MAME darius_sound_map): Z80 4MHz, YM2203 4MHz 둘 (9000h = IRQ · A000h → VGM A5h), TC0140SYT B000h · B001h, 뱅크 DC00h. 18 / 19 (Credit = ADPCM만 — 둘째 Z80 · MSM5205는 아직). 푼 zip 표시 66 |
| 2.3.26 | 타이토 volfied | `HootTaitoOpm` Volfied 배치 (MAME volfied_sound_map: Z80 + YM2203 9000h, RAM 8000h~87FFh, TC0140SYT 8800h · 8801h) 12 / 12. 푼 zip 표시 65 |
| 2.3.25 | 타이토 rainbow · opwolf · daisenpuu | `HootTaitoOpm`: rainbow · opwolf = Rastan 사운드 맵 그대로 (Rainbow Islands 28 / 28, Operation Wolf 곡 소리 — ADPCM 칩 자리 다름, 효과음 일부만), daisenpuu (Twin Hawk) = 새 `XSystem` 배치 (MAME taito_x: RAM C000h~DFFFh, YM2151 E000h, TC0140SYT E200h · E201h, 뱅크 F200h) 8 / 8. 틱마다 모든 레지스터를 다시 쓰는 드라이버를 위해 같은 값 YM2151 쓰기는 VGM에서 뺌 (08h · 01h · 19h 빼고) — Twin Hawk 8초 쓰기 144k → 600. 푼 zip 표시 64 |
| 2.3.24 | 타이토 F3 게임 형식 | taito ringrage · ridingf · gseeker = F3 사운드 보드 (rom main0~3 · sub0~1 · pcm, 옵션 없음) → `HootTaitoF3`: Ring Rage 10 / 10, Riding Fight 18 / 19, Grid Seeker 15 / 17. galastrm은 zip의 표본 ROM (c99-06~09)이 목록 (c99-07~10)과 달라 뺌. 푼 zip 표시 63 |
| 2.3.23 | PC-88 RTC · VRTC | 포트 E6h (인터럽트 마스크) 쓰기로 RTC · VRTC를 켜던 것을 뺌 — hoot는 옵션 use_rtc · use_vrtc로만. Kami no Machi는 E6h ← 3을 쓰지만 RTC · VRTC 벡터가 EI 없는 RET라 첫 RTC 뒤 인터럽트가 영영 꺼졌다 (Blassty · Hard Rank · 100Yen Disk 2도 같음). z80dis로 확인. PC-88 517 → 522 / 535 |
| 2.3.22 | MSX 시스템 타이머 | 포트 E6h · E7h = MSX2+ · turbo R 시스템 타이머 (3.911µs마다 하나씩, E6h에 쓰면 0부터). Illusion City 드라이버는 OPLL 쓰기 사이를 E6h로 재며 기다림 — 예전엔 늘 FFh라 영영 기다림. MSX 526 → 527 / 530. 남은 무음: Rona × 2 (시작 코드 스택 어긋남), fukujin1 PSG (목록의 첫 곡들이 FM 자료 FM00~FM04) |
| 2.3.21 | MSX FM-PAC 부팅 상태 | 4000h~에 MSX-MUSIC 롬 ("…OPLL")이 있으면 실기 부팅 때 롬 초기화가 해 두는 것처럼: SLTWRK (슬롯 0-0~3 · 페이지 1)에 작업 영역 3000h, EXPTBL FCC1h bit7 (슬롯 0 확장, 시작 코드의 OUT A8,3Fh · (FFFFh) ← 04h = FM-PAC 0-1). Ryu Kyu: INIOPL 전에 MSTOP → 0인 SLTWRK로 0000h+3Dh부터 11바이트 걸음으로 0을 써 인터럽트 처리기를 지웠음. Yoshida Konzern: RDSLT로 "OPLL"을 찾는데 슬롯 0에서 찾아 번호 0을 "없음"으로 봄. (Z80 역어셈블 z80dis로 확인) MSX 524 → 526 / 530. 남은 무음: Rona × 2 (시작 코드 049Dh가 6개 넣고 CALL D2F0h — D2F0h 끝은 6개 꺼내고 RET이라 돌아갈 곳이 어긋남), Illusion City, fukujin1 |
| 2.3.20 | DOS 핸들 256 | MaxHandles 64 → 256: rom type="file" offset = 핸들 번호인데 xak_98은 40h~44h (곡 코드 0x0d0040 …) → 묶기가 조용히 실패해 첫 곡들이 무음. --hoot98survey: 첫 곡이 조용하면 다음 곡 2개까지 (sound-later — quizb 첫 곡 = NOMUSIC.MUS). 300 zip 표본 293 → 295 / 303 (xak · quizb) |
| 2.3.19 | 8259 SFNM | `Pic8259.Sfnm` · `Cascade` (ICW4 bit4 · ICW3), PC-98 주 PIC 처음 값 = BIOS ICW4 1Dh (SFNM, 종 = IR7): 종 연결 입력이 들어가 있어도 종의 새 요청을 받음. Kuni's MDRV (pduo · charm)는 처리기에서 종에만 EOI → 주 ISR bit7이 남아 첫 IRQ 뒤 멈췄음. 300 zip 표본 291 → 293 / 303, emagic · dismix1 키온 크게 늘음, pc98vx writes-no-keyon 3 → 1 |
| 2.3.18 | DOS 시작 DI = 0 | 프로그램 시작 레지스터 DI = 0 (예전 = 실제 MS-DOS처럼 SP). NIHON CREATE SS_98은 곡 이름 주소를 XOR DI,DX로 만들어 INT 41h에 넘김 → DI = FFFEh면 빈 이름. 300 zip 표본 289 → 291 / 303 (Super 野球道 × 2), 거의 무음이던 toge · giddy2 · kankin · egee16 키온 크게 늘음, PC/AT 그대로 |
| 2.3.17 | PC-98 파일 이름 | rom type="file" 묶기: 목록의 폴더 경로 (DISC_1/AMUS.DAT)가 zip에 없으면 이름만 같은 파일 (예전엔 조용히 못 묶어 MAKO_98이 곡 파일을 못 읽음), fileNN.EXT가 없으면 zip 순서 NN번째 .EXT (koroshi: 원래 일본어 이름 zip). 300 zip 표본 286 → 289 / 303 (rance3h · xix · koroshi) |
| 2.3.16 | PC-98 dummysndrom | hoot 옵션 dummysndrom (목록 74항목)을 무시해 왔음: majoriko MJSND.COM은 포트를 안 보고 A300:0FEEh (메모리 스위치 4) bit3만 보고 없으면 "サウンドボードがありません" → 이 옵션이면 bit3을 세움. 300 zip 표본 285 → 286 / 303 (majoriko), pc98vx no-chip-writes 3 → 2. PC-88VA DOS 12 / 14 (v2.3.0 사운드 보드 II 포트 덕) |
| 2.3.15 | PC-88 곡 덩어리 위치 | hoot snatcher.cpp (OUT 00h → bgm[code]에서 3000h)와 KOEI PATCH (IN 01h → OUT 01h, DE = 4000h를 바로 드라이버에, IN 02h/03h는 안 읽음)로: mfile_size > mdata_size면 파일 = 버퍼, 곡 코드 8~23비트 = 버퍼 안 위치에서 mdata_size만 mdata_addr에. 예전엔 늘 0에서 → KOEI 곡이 모두 첫 덩어리, 첫 덩어리가 곡이 아니면 무음. 새로 소리: 大航海時代 · L'Empereur · 伊忍道 · Operation Europe · Snatcher × 2 → PC-88 517 / 535 (KOEI 12항목 곡마다 다른 덩어리) |
| 2.3.14 | archive="a,b" · fmbios | 색인은 archive의 첫 zip 이름으로 (예전엔 "rona_msx,fmpac_msx" 전체가 이름이라 어떤 zip과도 안 맞음 — MSX 34 · PC-88 1), 파일은 `HootArchive.Files` (푼 zip → 같은 폴더의 뒤 zip들), MSX fmbios = FMPAC.ROM 4000h~ 16KB 뱅크. 푼 zip 표시 62 (v2.3.7 ds4 · v2.3.13 mxdrv처럼 Playable이 는 형식은 전에 푼 zip에 .hoot가 없었음). MSX 495 / 498 → 524 / 530 (새 항목 32 중 29), PC-88 511 / 535 |
| 2.3.13 | X68000 mxdrv | x68k mxdrv (sz2w68snd · chorensha68snd · kowin368snd): 2001년 mxdrv.cpp (자체 mxdrv.bin + MDX 한 파일)와 다른 뒤 형식 — data 줄 offset = 곡 코드, 파일 = MDX → `Mdx.Load` (PDX는 같은 폴더). 로컬 zip 2 (sz2w · kowin3) |
| 2.3.12 | HES · PC-98 OPN 읽기 | hoot hes.cpp: VBlank IRQ1을 VDC 레지스터 5 bit3과 상관없이 → VDC 설정을 뺀 HES 립도 (레지스터 5를 쓴 곡은 예전처럼 bit3을 따름). PC-98 OPN 데이터 읽기: FM 레지스터 = 0, SSG = 쓴 값 (fmgen GetReg) — 300 zip 표본 그대로 |
| 2.3.11 | SCC 클럭 규약 | hoot scc.cpp · kss.cpp `m_051649->Initialize(3579545 / 2)` · ss051649 음 = clock / ((f + 1) × 16) = VGM 규약. 재생기 (`SccEmulator.InputClock`)는 2.5MHz 아래를 두 배로 (입력 클럭 ÷32), 렌더 (HootMsx · Kss)는 `SccEmulator.VgmClock` = 1.789772MHz로 적음. 코나미 K007232 계열 (1.79MHz로 적어 옴)의 SCC가 한 옥타브 낮게 나던 것 · 이 앱의 MSX VGM이 다른 재생기에서 한 옥타브 높던 것 해결 |
| 2.3.10 | Z80 시작 레지스터 | hoot (RAZE z80_reset)처럼 X1 · PC-88 · MSX 기계를 레지스터 0으로 시작 (예전 = 실기 리셋 AF · BC … = FFFFh). 維新の嵐 · 水滸伝 PATCH는 E239h (NOP · RET M)로 초기화에 들어가 S = 0 · B = 0에 기댐 → X1 150 / 152 (+ めぞん一刻), PC-88 Shin Ku Gyoku Den, ASTEKA II 1 → 7 / 8 (v2.3.6에 적은 "APRG 판 차이"는 틀림 — 이것이 원인). 남은 X1 무음: Super Laydock × 2 (use_psgpcm) |
| 2.3.9 | MSX SCC+ 카트리지 | sccp 줄 = 따로인 카트리지 RAM 128KB (`HootMsx.Cart`): 4000h~BFFFh 중 A8h 슬롯 ≠ 3인 페이지에 8KB 뱅크 4개 (5000h · 7000h · 9000h · B000h), 모드 BFFEh (bit4 = 모두 쓰기 · bit0~2 = 뱅크별 · bit5 = SCC+), SCC 9800h~ (뱅크 2 = 3Fh) · SCC+ B800h~ (뱅크 3 bit7). kgc3 Nemesis SCC+ (GRA.BIN 본체 + GRASCC.BIN 카트리지) 소리 → MSX 495 / 498 |
| 2.3.8 | KSS (hoot 원본) | `Kss.Render`: 0001h~3FFFh = C9h (kss.cpp memset), PSG 읽기 = 레지스터 값 · R14 = FFh (ssAY8910; 예전엔 0). 새 진단 `--kssurvey 폴더 [zip 수] [초]` — hoot msx 폴더 KSS 330곡 중 314곡 소리 (그대로; 무음 16은 #0 = 멈춤 곡). 볼륨 쓰기 수가 바뀐 곡 (dds · gundam 줄고 ashguine3 · nobuz 늚)은 귀로 확인 필요 |
| 2.3.7 | MSX ds4 | hoot ds4.cpp 이식 (`HootMsx.BootDs4`): 롬 256KB, 4000h~7FFFh = 롬 0~3FFFh, 8000h · A000h = 8KB 뱅크 (7000h · 7800h 쓰기, 처음 2 · 3), RAM 0000h~3FFFh · C000h~, IPL (IM 1, CALL 48F2h, 고리 IN 00h → IN 01h → C094h → CALL 729Dh, 0038h → CALL 7236h), PSG 93h · 96h → 1102h · 110Eh, 10000클럭 뒤 C042h · C043h · C095h · C098h. 80h 이상 = 효과음 (C095h, 효과음만 틀 때는 EI). Legacy of the Wizard 58 / 58 |
| 2.3.6 | PC-88 옛 팔콤 | hoot oldfalcom.cpp 이식 (`HootPc88` Falcom): 곡 코드 위 바이트 = prog (24KB → 0000h, romancia 1 = 1000h, asteka2 = 8000h), sndadr 표 → E00Eh~E015h (2012년 PATCH가 그대로 읽음), iffadr ← E0h, Xanadu 음량 · 음식 · 거울 · 싸움 바이트와 Ending 2, Xanadu II OUT 02h = bgm 13KB → 5C00h (+ 60A5h = FFh), 4MHz, 타이머 B만 IRQ. 1xh 코드 (2001년 뒤 "음식 없음")는 드라이버 x + 음식 바이트 안 채움. Xanadu 9 / 9, Xanadu II 54 / 55 (0600 IPL = 표에 없음), ASTEKA II 1 / 8 (zip의 APRG는 2018년 16KB — 2001년 표와 판이 다름). 8801-11 · generic도 Playable (thexder88 · arcus2 × 2). 푼 zip 표시 61. PC-88 509 / 533 |
| 2.3.5 | PC-88 클럭 | 옵션 baseclock = "Z80 execute base clock (MHz)" (hoot.exe 문자열), 없으면 8MHz (hoot 20050924 "4MHzモードをサポート", 목록 14항목은 모두 4). 예전엔 clock_mul만 봐서 모두 4MHz. 499 → 503 / 527 (yakyufan · 100yen4 · hardrank · castle × 2) |
| 2.3.4 | MSX (hoot 원본) | kss.cpp: 0000h~3FFFh = C9h (없는 BIOS를 부르면 NOP으로 미끄러져 시작 코드를 다시 돌던 문제) + 0006h/0007h = 98h · 002Bh~ = 0 (mmabtl이 읽음), GTSTCK · GTTRIG · RSLREG · WSLREG · RDVDP · SNSMAT · CALLF (RST 30h), WRTPSG 본체를 0390h로; JIFFY += 1; ssAY8910: PSG 읽기 = 레지스터 (R14 = FFh); SCC 9890h~989Fh 미러. 481 → 494 / 498 (Cybernetic Hi-School 1 · 2 · 3 · 데모, Ultima IV, 探偵団X, Golvellius 2 × 2, 銀河英雄伝説 × 2, mbsp, Herzog, NG Warp). 남은 무음: Rona PSG · kgc3 (SCC+ 카트리지 기억) · Illusion City · fukujin1 |
| 2.3.3 | PC-88 (hoot 원본) | mucom88.cpp · ed2.cpp · mistyblue.cpp: OPN 타이머 깃발 = LOAD만, IRQ = ENABLE일 때 넘칠 때마다 (깃발을 안 지워도), 32h · AAh bit7 = SINTM (사운드 인터럽트 버림), 사운드 보드 II A8h · A9h · ACh · ADh = 같은 칩. 487 → 499 / 527 (rst88v1 · xzr × 2 · liberty · luxsor · tnmbox · thexder88 · andrgyns · saziri × 2 · ginga). OPN 판 46h/47h = FFh는 f_crisis가 멈춰서 안 함 |
| 2.3.2 | X68000 (hoot 원본) | x68k.cpp: 24비트 버스 (`cpu_init_memmap24`, wasp · wa3 예외 2 해결), DMA ch3 SCR = 04h (MAC 증가 — 시작 코드 142개가 C6h를 안 써서 ADPCM이 한 바이트 되풀이 = 무음이었음, 진짜 ADPCM 48 → 112항목), PPI C = 08h (ssMSM6258V), zmusic.x 대신 zip 안 ZMSC.X (판 차이 9). 499 → 510 / 553 (조사는 ADPCM 바이트가 500번 넘게 바뀌어야 소리로 셈). 남은 무음: cos68snd.bin + tank.x 묶음 약 13 (xml 오프셋 ↔ zip의 큰 TANK.X), boot-not-waiting 23 · missing 10 · no-keyon 10 |
| 2.3.1 | X1 (hoot 원본) | mucomx1.cpp: data 줄 = I/O 포트 메모리 (`IoRam`, KOEI `.CIM`), 나머지 포트 = 쓴 값을 되읽음, CTC 카운터는 시간 상수 없이도 256으로 셈. 143 → 148 / 152 (三国志 II · Blassty 등). 남은 무음: Super Laydock × 2 (use_psgpcm), 維新の嵐 · 水滸伝 (본체 CTC ch0을 안 세움, ch3만 D5h:01) |
| 2.3.0 | hoot 원본 소스 | `_incoming/hoot code` (hoot 2001년판 소스) 대조 시작. PC-98: `Pc98Machine` OPN 타이머 = hoot `ssFMTimer` (깃발 = LOAD만, IRQ = ENABLE일 때 넘칠 때마다 — 깃발을 안 지우는 드라이버도 틱), 종 PIC가 막은 동안의 요청을 지우지 않음 (주 IRQ7 = 종의 열린 요청), VA 사운드 보드 II (A8h~ADh, AAh = 32h). 300 zip 표본 283 → 285 / 303 (usodom · cheryjam), msqrade · hiiro · roseblod 틱 정상 |
| 2.2.7 | 타이토 F3 | hoot taito f3system: `Audio/HootTaitoF3.cs` + `Chips/Es5505.cs` (MAME es5506 · taito_en · es5510 소스로 맞춤) — 68000 15.24MHz, DUART 타이머 IRQ6, ESP 호스트 기억 (쓰고 되읽어 확인), DPRAM 메시지 고리 (480h 쓰기 · 482h 읽기 포인터), 81h = 재생 · 86h = 음량 · 88h · 8Dh · 8Eh, tbloffs 표 → 메인 CPU 루틴 흉내. Jukebox = 스스로 도는 칩 (표본 ROM 16MB까지). 36 / 36, 곡 469 / 688 |
| 2.2.6 | 반프레스토 | dbz · ultraman = `HootOpmBoard` 배치 (Z80 + YM2151 + OKI, 명령 NMI), godzilla · sdgndmps = `HootSeibu` raiden2 배치 (세이부 사운드 + YM2151) — 5 / 5 |
| 2.2.5 | PC-88VA | hoot pc88va · pc88vados: `Pc98Machine.Va` — PC-98 기계 + VA 포트 (OPN 44h~47h, 8259 주 188h/18Ah · 종 184h/186h, 8253 1A0h~1A6h, 32h SINTM, 사운드 = 종 IRQ4), pc88va 24 / 24 · pc88vados 10 / 14 |
| 2.2.4 | PC-98 SB16 | hoot pc98dos soundblaster16: `Pc98Machine.Board.Sb16` (PC-98용 SB16: 20D2h~23D2h OPL3, 24D2h · 25D2h 믹서, 26D2h DSP 리셋 · 2AD2h 읽기 · 2CD2h 쓰기 · 2ED2h 상태, 81D2h), Jukebox 칩 = OPL3, 6 / 6 |
| 2.2.3 | 곡 목록 | titlelist · range가 없는 항목은 bgm 파일이 곧 곡 목록 (코드 = bgm 번호, 제목 = 파일 이름 — FM-7 Reviver · WiBARM 등이 트리에서 재생됨) |
| 2.2.2 | FM-7 · FM77AV | hoot fm7 · fm77av generic: `Audio/HootFm7.cs` (6809 + 타이머 IRQ · PSG · OPN · WHG, hoot FD58h~FD5Ch), 29 / 29항목 · 곡 279 / 308 |
| 2.2.1 | PC-98 벡터 · 곡 핸들 | 사용자 벡터 40h~7Fh를 0060:xxxx 함정으로 (NEC MS-DOS — MUSIC.COM "ＦＭ音源ドライバー"는 INT 48h 세그먼트가 0060h가 아니면 이미 상주로 보고 풀어 버림), 곡 요청 때 닫힌 곡 핸들 다시 열기 (FUGA OPNDRV가 상주 전에 핸들 0~31을 닫음) → pc98dos 300 표본 271 → 283 / 303, PC/AT 그대로 |
| 2.2.0 | 판 올림 | 2.1.x 정리: 아케이드 보드 70여 가지 · 386 리얼 모드 · DOS 로더 · Game Blaster / Tandy · Hoot 페이지 화면 — docs/todo.md 현황 다시 잼 |
| 2.1.76 | Hoot 페이지 화면 | 가사가 없으니 표시 방식 단추 · 가사 상자를 빼고 믹서 (Implay) | 작은 악보 (Ocplay)를 좌우로 (`JukeboxView` hootLayout) |
| 2.1.75 | DOS 로더 | 64KB 넘는 EXE 그림을 선형 주소로 (오프셋 감김 → 그림 앞이 덮여 깨짐), 4B03h 오버레이 = 머리말 그림 크기만, device= 전략 · 인터럽트를 DS = 드라이버로 부름 · 명령 줄의 파일 이름 뒤 NUL (MS-DOS SYSINIT) → pc98dos 300 표본 235/303 → 271/303 (Present · FP2 · Mirror · Nut Berry · Kyrandia · Ultima IV · Rakuichi · Xak · SBP · Logical …), PC/AT 그대로 |
| 2.1.74 | 386 · 86 PCM 포트 | x86 386 리얼 모드 (`Cpu/X86.386.cs`: 32비트 레지스터 · FS · GS · 66h · 67h · 0F 확장, pc9821dos에서 켬) → pc9821dos 12 / 12. 86 보드 PCM 포트 A466h~A46Ch (IRQ 깃발 0, 소리 없음) → pc98dos 300 표본 86 8→10 · opna 26→28 |
| 2.1.73 | pc9821dos | hoot pc9821dos (PC-9821용 판) = pc98dos 기계 그대로 (4 / 12), 푼 zip 표시 `.fmopl_hoot55` (v2.1.71 · 72 항목도 이미 푼 zip에 다시 씀) |
| 2.1.72 | PC/AT Game Blaster · Tandy | hoot pcatdos gameblaster · tandy (시에라 SCI CMS.DRV · JR.DRV, Silpheed · Zeliard · Wibarm): `PcAtMachine` 카드 둘, `Chips/Saa1099Pair.cs` |
| 2.1.71 | 남코 갤러그 계열 | hoot namco wsgz80 (Bosconian · Galaga · Dig Dug · Xevious): `Audio/HootNamcoWsgZ80.cs` (Z80 + WSG, WSG 쓰기를 15XX 목소리로 옮겨 D8h) |
| 2.1.70 | 8-9l 더함 (타이토 tokio) | hoot taito tokio (Tokio 원래 ROM · Bubble Bobble 시제품): `HootTaitoBubble` tokio 배치 (9000h 명령, A000h · A800h NMI, B000h YM2203) |
| 2.1.69 | 캡콤 Exed Exes | hoot capcom exedexes: `Audio/HootCapcomPsg.cs` (Z80 + AY-3-8910 + SN76489 × 2, MAME exedexes) |
| 2.1.68 | 캡콤 Bionic Commando | hoot capcom bionicc: `HootOpmBoard.BionicCommando` (MAME bionicc: 8000h YM2151 상태 폴링, A000h 명령 NMI, RAM C000h, OKI 없음) |
| 2.1.67 | 캡콤 YM2203 × 2 더함 (Commando) | hoot capcom commando: `HootCapcomOpn` 배치에 RAM 자리 (Commando = 4000h — 처음엔 C000h 고정이라 스택이 안 써져 다시 부팅) |
| 2.1.66 | 캡콤 YM2203 × 2 더함 | hoot capcom sidearms (Side Arms) · blktiger (Black Tiger): `HootCapcomOpn` 배치 둘 더 |
| 2.1.65 | 8-9h 더함 (비디오시스템 welltris · fromanc2) | hoot videosystem welltris (Welltris · Quiz 18-Kin) · fromanc2 (Final Romance 2 · R): `HootYm2610Board` 배치 둘 더 |
| 2.1.64 | 8-9n (윤성) | hoot yunsung nmg5 · pclubys (Multi 5 · Search Eye · Wonder Stick · Puzzle Club · Garogun Seroyang · 7 Ordi): `Audio/HootYunsung.cs` (Z80 + YM3812 + OKIM6295) |
| 2.1.63 | 8-9m 더함 (세이부 raiden2) | hoot seibu raiden2 (Raiden II · Raiden DX): `HootSeibu` YM2151 + OKIM6295 × 2 변형 |
| 2.1.62 | 8-9m (세이부 사운드 시스템) | hoot seibu raiden (Raiden · Toki no Mahjong Paradise · Heated Barrel · Seibu Cup Soccer): `Audio/HootSeibu.cs` (Z80 + YM3812 + OKIM6295) |
| 2.1.61 | 8-9l (타이토 Bubble Bobble) | hoot taito bubblebobble (Bubble Bobble · Tokio): `Audio/HootTaitoBubble.cs` (Z80 + YM2203 + YM3526) |
| 2.1.60 | 8-8j 더함 (타이토 B YM2203) | hoot taito masterw (Master of Weapon · Tetris · Champion Wrestler) · viofight (Violence Fight · Hit the Ice · Camel Try): `HootTaitoOpm` YM2203 (+ OKIM6295) 변형 |
| 2.1.59 | 8-9k 더함 (Y8950 ADPCM) | 새 칩 Y8950 ADPCM (`Audio/Chips/Y8950Adpcm.cs`, delta-T, 이 프로그램 안 명령 DCh) — hoot snk 3526_8950 목소리 항목 |
| 2.1.58 | 8-9k 더함 (SNK fitegolf) | hoot snk fitegolf (Fighting Golf · Country Club): `HootSnkOpl` YM3812 하나 (VGM 5Ah 그대로) |
| 2.1.57 | 8-9k (SNK OPL × 2) | hoot snk 3526_8950 · 3526x2 (Victory Road · Psycho Soldier · Bermuda Triangle · TouchDown Fever · Guerrilla War · Athena · Ikari Warriors): `Audio/HootSnkOpl.cs` — YM3526 + Y8950 / YM3526 × 2를 YMF262 하나로 |
| 2.1.56 | 8-9i 더함 (코나미 battlantis) | hoot konami battlantis (Battlantis · Rack 'em Up): `HootKonamiK007232` 배치 — YM3812 × 2를 YMF262 하나로 (#1 = 뱅크 0, #2 = 뱅크 1, C0h 왼 · 오 bit, 01h 파형 허락 → E0h 가림) |
| 2.1.55 | 8-9j (코나미 Z80 + YM2203) | hoot konami ironhors (Iron Horse · Scooter Shooter): `Audio/HootKonamiIronHorse.cs` |
| 2.1.54 | 8-9a 더함 (코나미 frogger) | hoot konami frogger (Frogger · Hustler): `HootKonamiAy` frogger 배치 (AY 하나, I/O bit6 자료 · bit7 주소, RAM 4000h, 사운드 ROM 앞 800h bit0 · 1 되돌림, 타이머 bit3 · 5 바꿈) |
| 2.1.53 | 8-9e 더함 (코나미 lethal) | hoot konami lethal (Lethal Enforcers · G.I. Joe): `HootKonami54539` lethal 배치 (ROM ~EFFFh, RAM F000h, K054539 F800h, K054321 FC00h, YM2151 없음) |
| 2.1.52 | 8-9i 더함 (코나미 Twin16) | uPD7759 마스터 모드 (칩이 ROM 머리 표에서 직접, VGM 8Ch bit31 · ROM 블록 92h · 뱅크 레지스터 3) + hoot konami twin16 (Devil World · Vulcan Venture · Final Round · Cue Brick · M.I.A.): `HootKonamiK007232` 배치 |
| 2.1.51 | 8-9i 더함 (코나미 K007232 보드 셋) | hoot konami salamander (Salamander · Life Force) · hcastle (Haunted Castle · City Bomber · Kitten Kaboodle — YM3812 + SCC + K007232) · crimfght (Crime Fighters · Aliens): `HootKonamiK007232` 배치 표 |
| 2.1.50 | 8-9i (코나미 K007232) | 새 칩 K007232 (`Audio/Chips/K007232.cs`, 이 프로그램 안 명령 DBh) + hoot konami scontra · thundercross (Super Contra · Gang Busters · Crazy Cop · Thunder Cross · Block Hole): `Audio/HootKonamiK007232.cs` |
| 2.1.49 | 8-9h (비디오시스템 · 사이쿄 YM2610) | hoot videosystem turbofrc · aerofgt (Turbo Force · Spinal Breakers · Power Spikes · Karate Blazers · Aero Fighters · Goal! '92), psikyo gunbird (Gunbird · Battle K-Road · Strikers 1945): `Audio/HootYm2610Board.cs` |
| 2.1.48 | 8-9a 더함 (코나미 pooyan) | hoot konami pooyan (Pooyan · Loco-Motion · Tactician): `HootKonamiAy` timeplt 보드, Pooyan 코드는 bit7을 빼고 |
| 2.1.47 | 8-9g (코나미 System GX) | hoot konami systemgx (17항목: Fantastic Journey · Lethal Enforcers II · Golfing Greats 2 · Puzzle Dama · Racin' Force · Soccer Superstars · Dragoon Might · Taisen Puzzle-dama · Tokimeki Memorial · Daisu-Kiss · Run and Gun 2 · Rushing Heroes · Salamander 2 · Sexy Parodius · Tokkae · Versus Net Soccer · Winning Spike): `Audio/HootKonamiGx.cs` (68000 + K054539 × 2) |
| 2.1.46 | 8-9f 더함 (세가 System 32) | hoot sega system32 (Air Rescue · Spider-Man · Arabian Fight · Burning Rival · Golden Axe RoG · Holosseum · Dark Edge · F1 Super Lap · F1 Exhaust Note): `HootSegaSystem18` System 32 배치 |
| 2.1.45 | 8-9f (세가 System 18) | 새 칩 RF5C68: `Audio/Chips/Rf5c68.cs`, VGM 둘째 YM2612 · RF5C68, hoot sega system18 (Shadow Dancer · Alien Storm · Bloxeed · Moonwalker · Clutch Hitter · Pontoon): `Audio/HootSegaSystem18.cs`; `FindFile` 앞부분 맞춤 대안 |
| 2.1.44 | 8-9e (코나미 K054539, Z80 판) | 새 칩 K054539: `Audio/Chips/K054539.cs` (VGM A0h · D3h · 8Ch, 둘), hoot konami 054539 · 054539x2 (Xexex · Bucky O'Hare · Moo Mesa · X-Men · Poly-Net Warriors · Run and Gun · Metamorphic Force · Martial Champion · Mystic Warriors · Violent Storm): `Audio/HootKonami54539.cs` |
| 2.1.43 | 8-9d (코나미 K053260) | 새 칩 K053260: `Audio/Chips/K053260.cs` (VGM ACh · BAh · 8Eh), hoot konami 053260 (Lightning Fighters · Parodius · Escape Kids · Thunder Cross II · Vendetta · Punk Shot · Sunset Riders · Bells & Whistles · TMNT 2 · Quiz Gakumon · Simpsons): `Audio/HootKonami53260.cs` |
| 2.1.42 | 8-9c 더함 (System 2 C140 요청) | PCM 묶음 7200h (FM으로 1.5초 시도 → 없으면 다시 부팅해 7200h), C140 출력 × 8 |
| 2.1.41 | 8-9c (남코 System 2, 일부) | 새 칩 C140: `Audio/Chips/NamcoC140.cs` (VGM A8h · D4h · 8Dh), hoot namco system2: `Audio/HootNamcoSys2.cs` (6809 + YM2151 + C140) — FM 곡만 |
| 2.1.40 | 8-9b (타이토 SJ) | hoot taito taitosj (Elevator Action · Front Line · Alpine Ski · Time Tunnel · Wild Western · Bio Attack · Tinstar · Kick Start · Sea Fighter Poseidon …): `Audio/HootTaitoSj.cs` (Z80 + AY × 3 + DAC), VGM 셋째 AY (안 명령 D9h) |
| 2.1.39 | 8-9a (코나미 Z80 + AY × 2) | hoot konami scramble · timeplt (Scramble · Super Cobra · Amidar · The End · Strategy X · Turtles · Super Fighter X · Time Pilot · Tutankham · Jungler): `Audio/HootKonamiAy.cs`, hoot 롬 이름이 다른 zip은 기판 위치 코드로 찾기 (`HootArchive.ByBoardLocation`) |
| 2.1.38 | 8-8z (아이렘 M62 / M52) | hoot irem m62 (Kung-Fu Master · Lode Runner 1~4 · Spelunker 1 · 2 · Kid Niki · Battle Road · Lot Lot · Horizon · Youjyuden · Moon Patrol · Traverse USA · 10-Yard Fight): `Audio/HootIremM62.cs` (M6803 + AY × 2 + MSM5205), VGM 듀얼 AY |
| 2.1.37 | 8-8y (남코 Pac-Land 계열) | hoot namco wsg63701 (Dragon Buster · Pac-Land · Baraduke · Metro-Cross · Sky Kid · Hopping Mappy): `HootNamcoSys86` 슬롯 요청, 6301 문서 밖 명령 12h · 13h |
| 2.1.36 | 8-8x (6801 계열 CPU · 남코 System 86) | 새 CPU 6801 / HD63701: `Audio/Cpu/Cpu6801.cs`, hoot namco system86 (Sky Kid DX · Return of Ishtar · Genpei · Rolling Thunder · Wonder Momo): `Audio/HootNamcoSys86.cs` (MCU + YM2151 + CUS30) |
| 2.1.35 | 8-8w (남코 매피 계열) | hoot namco wsg6809 (Mappy · Super Pac-Man · Pac & Pal · Phozon · Grobda · Libble Rabble · Druaga · Gaplus · Dig Dug II · Motos · Toy Pop): `Audio/HootNamcoWsg6809.cs` (6809 + 15XX), `NamcoCus30` 15XX 모드 |
| 2.1.34 | 8-8v 더함 (CUS30) | 새 칩 남코 CUS30: `Audio/Chips/NamcoCus30.cs`, VGM 안 명령 D8h (`VgmSong.Cus30Clock`), System 1 효과음 슬롯 시도 |
| 2.1.33 | 8-8v (남코 System 1) | hoot namco system1 (22항목: Shadowland · Dragon Spirit · Blazer · Pac-Mania · Galaga '88 · World Stadium …): `Audio/HootNamcoSys1.cs` (6809 + YM2151, CUS30 소리는 아직) |
| 2.1.32 | 8-8u (6809 CPU · 데이터 이스트 6809) | 새 CPU 6809: `Audio/Cpu/Cpu6809.cs`, hoot dataeast brkthru · exprraid (Break Thru · Darwin 4078 · Express Raider): `Audio/HootDeco6809.cs` (6809 + YM2203 + YM3526) |
| 2.1.31 | 8-8t 더함 (POKEY) | 새 칩 POKEY: `Audio/Chips/Pokey.cs`, VGM 머리말 B0h · 명령 BBh (읽기 · 재생 · 쓰기), 아타리 System 1 효과음 |
| 2.1.30 | 8-8t (아타리 System 1) | hoot atari system1 (Marble Madness · Peter Pack-Rat · Indiana Jones · Road Runner): `Audio/HootAtariSys1.cs` (6502 + YM2151, POKEY · TMS5220 없음) |
| 2.1.29 | 8-8s (캡콤 YM2203 × 2) | hoot capcom opn2 · rushcrsh · tigerroad (Ghosts'n Goblins · Gun.Smoke · Section Z · Legendary Wings · Trojan · 1943 · 1943 Kai · Avengers · Speed Rumbler · Tiger Road · F-1 Dream): `Audio/HootCapcomOpn.cs` (Z80 + YM2203 × 2) |
| 2.1.28 | 8-8r (테크모 YM3812 + MSM5205) | hoot tecmo rygar · gemini (Rygar · Silk Worm · Gemini Wing · Back Fire): `Audio/HootTecmoAdpcm.cs` |
| 2.1.27 | 8-8q (테크모 Ninja Gaiden) | hoot tecmo gaiden (Shadow Warriors · 龍剣伝 · Tecmo Knight · Raiga Strato Fighter): `Audio/HootGaiden.cs` (Z80 + YM2203 × 2 + OKIM6295) |
| 2.1.26 | 8-8e 더함 (테크모 16) | hoot tecmo tecmo16 (Final Star Force · Ganbare Ginkun · Riot): `HootOpmBoard.Tecmo16` 배치, `Layout.BootSeconds` |
| 2.1.25 | 8-8p (UPL robokid) | hoot upl robokid (Psychic 5 · Ark Area · Mutant Night · Atomic Robo-kid · Omega Fighter): `Audio/HootUpl.cs` (Z80 + YM2203 × 2), VGM 재생기 듀얼 YM2203 (`VgmSong.Ym2203Clock2`, 명령 A5h) |
| 2.1.24 | 8-8o (알파 68k2) | hoot alpha 68k2 (Sky Adventure · Gang Wars · Super Champion Baseball · Time Soldiers · Sky Soldiers · Gold Medalist): `Audio/HootAlpha68k.cs` (Z80 + YM2203 + YM2413 + DAC, 주기 NMI) |
| 2.1.23 | 8-8n (니치부츠) | hoot nichibutsu terracre · terraf: `Audio/HootNichibutsu.cs` (Z80 + YM3526/YM3812 + DAC → VGM YM2612 DAC, 주기 IRQ, 명령 (코드 << 1) | 1) |
| 2.1.22 | 8-8m (SNK68) | hoot snk 3812 (P.O.W. · SAR · Street Smart · Ikari III): `Audio/HootSnk68.cs` (Z80 + YM3812 + uPD7759, 명령 0Dh × 2 = 음악 켬) |
| 2.1.21 | 8-8b 더함 (midres) | hoot dataeast midres (Midnight Resistance): `Audio/HootDeco.cs` midres 배치 — YM3812 (타이머 = IRQ2) · YM2203 · OKIM6295 · 명령 138000h |
| 2.1.20 | — (UI) | **Hoot 페이지** (PLAY, Jukebox 옆): 같은 `JukeboxView` + 왼쪽 `Shell/HootBrowser.cs` (목록 고르기 · 설정 · `HootTree`), 왼쪽 목록 접점 `ISongList`, 설정 Preferences → Hoot (HootXmlFolders · HootDataFolder), 처음 열 때 읽음. 왼쪽 목록 [hoot] 버튼은 없앰 |
| 2.1.19 | 8-8l (데이터 이스트 6502) | hoot dataeast cobracom · drgninja · karnov · triothep · lastmisn · makyosen: `Audio/HootDeco6502.cs` (6502 + YM2203 + YM3812/YM3526 + OKIM6295), 6502 `DecimalMode` · `OpcodeMap` |
| 2.1.18 | 8-8k (토아플랜 1 · generic) | hoot toaplan generic (Flying Shark · Twin Cobra · Rally Bike · Truxton · Hellfire · Zero Wing · Demon's World · Out Zone · Gulf War 2): `Audio/HootToaplan.cs` (Z80 + YM3812, 같이 쓰는 RAM 명령) |
| 2.1.17 | 8-8j (타이토 YM2151 · fullt) | hoot taito fullt (Rastan · Top Speed · Asuka · Cadash · Exzisus · Visco 3): `Audio/HootTaitoOpm.cs` (Z80 + YM2151 + TC0140SYT + MSM5205 → VGM OKIM6258) |
| 2.1.16 | 8-6 더함 (메가드라이브 1c00 · koei) | hoot megadrive 1c00 (세가 SMPS Z80) · koei (드라이버 · 우편함 · 곡 표를 카트리지에서 찾음): `Audio/HootMegaDrive.cs`, 진단 `--hootkoeitrace` (MD 버스 68000 부팅) |
| 2.1.15 | 8-8i (CPS-1 QSound · ZN) | hoot capcom cps1qs · zn: `Audio/HootCps2.cs` (Kabuki 풀기 · 래치 + NMI), Z80 `OpcodeRead` (명령 바이트 따로 읽기) |
| 2.1.14 | — (도구) | hoot 목록의 없는 zip 목록 · 폴더 구성 CSV: `Formats/HootMissing.cs` (트리 오른쪽 클릭, `--hootmissing`) |
| 2.1.13 | 8-8h (세가 PCM 보드 · 새 칩 SegaPCM) | hoot sega outrun · X · Y · hangon 계열: `Audio/HootSegaPcmBoard.cs`, 새 칩 `Audio/Chips/SegaPcm.cs` (VGM C0h) |
| 2.1.12 | 8-8g (CPS-2 · 새 칩 QSound) | hoot capcom cps2: `Audio/HootCps2.cs`, 새 칩 `Audio/Chips/QSound.cs` (DSP 없는 HLE, VGM C4h) |
| 2.1.11 | 8-8f (System 16 · 새 칩 uPD7759) | hoot sega system16a · 16b: `Audio/HootSegaSystem16.cs`, 새 칩 `Audio/Chips/Upd7759.cs` (슬레이브 모드, VGM B6h) |
| 2.1.10 | 8-8e (Mega System 1) | hoot jaleco megasys1: `Audio/HootMegaSys1.cs` (MC68000 다시 씀, YM2151 + OKI 둘) |
| 2.1.9 | 8-8d (데이터 이스트) | hoot dataeast HuC6280 보드: `Audio/HootDeco.cs` (HES의 HuC6280 다시 씀, YM2151 + YM2203 + OKI 둘), `HootOkiVoices` (OKI 음성 상태), VGM 듀얼 OKIM6295 |
| 2.1.8 | 8-8c (System 1 · M72) | hoot sega system1 (`HootSegaSystem1.cs`, SN76489 2MHz + 4MHz → VGM 듀얼 SN76489) · irem m72 계열 (`HootM72.cs`, RST_NEG 인터럽트, transfer, 핸드셰이크 00h) |
| 2.1.7 | 8-8b (YM2151 + OKIM6295) | hoot capcom cps1 · technos ddragon2 · ddragon3 · ctribe: `Audio/HootOpmBoard.cs` (보드 배치 표, YM2151 타이머 IRQ, OKI 음성 상태) |
| 2.1.6 | 8-8a (타이토 YM2610) | hoot taito f2system · bsystem · dual68 · xsystem · fx1a · sonicb: `Audio/HootTaito.cs` (Z80 + YM2610(B) + TC0140SYT, 소리 켬 EFh) |

##### 구조 (어디를 보면 되나)

- `Formats/HootArchive.cs` — hoot 목록 색인 (zip 이름 = `<romlist archive>`), `.hoot` 파일 쓰기 (`WriteEntries` · `WriteEntry`), 재생 가능 판단 (`Playable` · `PlayableGame` · `MidiPlayable`), `MissingRom`, `FindFile`. 표시 파일 `.fmopl_hoot4` (재생 가능 범위가 늘면 숫자를 올려 이미 푼 zip에도 다시 씀)
- `Formats/ZipFolder.cs` — zip 풀 때 `.hoot` 쓰기, `SourceZip(dir)` (푼 폴더 → 원래 zip)
- `Audio/HootSongs.cs` — `.hoot` 읽기를 드라이버별로: pc98dos · pcatdos → `HootPc98`, snes · msx · nes · gb → 그 파일 재생기, `IsMidi` / `LoadMidi`
- `Audio/Dos/HootPc98.cs` — 항목 → 기계 세우기 (`BootAny` · `BootDirAny`: rom 줄 file · conin · device · code · string · shell 차례로; pc98vx · pc98은 `BootGeneric`: code · binary(16진 패치) · string을 주소에, bgm · bgm2 · strlist는 `Pc98Machine.GenericData`로, bootcs:bootip에서 시작), `IHootMachine`, `HootDosChip` (기계를 품은 칩: OPN/OPNA · OPL2/OPL3 + BEEP), MIDI 판 `LoadMidi`
- `Audio/Dos/Pc98Machine.cs` · `PcAtMachine.cs` · `Pic8259.cs` · `Mpu401.cs` · `SharedPrograms.cs` (zip에 없는 셸 프로그램 = 같은 폴더 다른 zip)
- `Formats/MidiSong.cs` (`Extend` · `RenderedTicks` · `PrepareLive`) + `Audio/MidiPlayer.cs` — 살아 있는 MIDI 곡 (재생기가 1초 앞까지 오디오 스레드에서 채움)
- `App/Shell/HootTree.cs` · `HootBrowser.cs` (Hoot 페이지 왼쪽, v2.1.20 — 그 전엔 `FileBrowser.cs`의 [hoot] 버튼) · `Views/JukeboxView.cs` (.hoot MIDI 판 → MIDI 재생, MT-32 판 강제)

##### 지금 결과 (첫 곡 기준)

| 대상 | 소리 남 | 측정 |
|---|---|---|
| PC-98 pc9821dos (opn · opna · 86) | 12 / 12 (v2.1.74 386) | `--hoot98survey 폴더 50 8` |
| PC-98 DOS FM (opn · opna · 86 · beep) | 300 zip 표본 295 / 303 (약 97%, v2.3.20) | `--hoot98survey pc98 300 6` |
| PC-98 pc98vx · pc98 FM (opn · opna · 86 · beep) | 354항목 중 314 (약 89%) — vx opn 168/198 · opna 18/20 · 86 9/9 · beep 36/40, pc98 opn 77/81 | `--hoot98survey _vx 400 6` (pc98vx · pc98 항목이 든 zip 285개를 따로 모은 폴더) |
| MIDI 판 pc98vx · pc98 | 97 / 109 | `--hootmidisurvey _vx 400 20` |
| PC/AT DOS gameblaster · tandy | 8 / 8 · 4 / 4 | `--hootatsurvey 폴더 50 8` (HOOT_TITLE = 몇째 곡) |
| PC/AT DOS (adlib · sb16 · beep) | 482 / 488 | `--hootatsurvey pc 1000 6` |
| MIDI 판 PC/AT | 571 / 586 | `--hootmidisurvey pc 1000 20` |
| MIDI 판 PC-98 | 360 / 641 | `--hootmidisurvey pc98 1709 20` |
| MSX generic (PSG · OPLL · SCC · SCC+ · MSX-AUDIO) | 527 / 530 (v2.3.22, 첫 곡이 조용하면 다음 곡 5개까지) | `--hootmsxsurvey msx 1000 8` |
| PC-88 (opn · opna) | 522 / 535 — opn 378/385 · opna 138/143 · 8801-11 · generic 2 · xanadu · xanadu2 · asteka2 (v2.3.23) | `--hoot88survey pc88 1000 6` |
| FM-7 · FM77AV (generic) | 29 / 29, 곡 279 / 308 | `--test hootfm7` (HOOT_SONGS=1) |
| X1 (psg · opm) | 150 / 152 — opm 70/71 · psg 80/81 (v2.3.10) | `--hootx1survey x1 1000 8` |
| 네오지오 | 137 / 146 (음악일 만한 코드 10h 이상 3곡까지) | `--hootneosurvey roms 200 6` |
| 타이토 YM2610 보드 (f2 · b · dual68 · x · fx1a · sonicb) | 67 / 67 (첫 곡이 조용하면 다음 곡 3개까지) | `--hoottaitosurvey roms 200 6` |
| 데이터 이스트 6502 (cobracom · drgninja · karnov · triothep · lastmisn · makyosen) | 20 / 20, 곡 283 / 285 (무음 2 = cobracom SE 12 · ghostb 효과음 하나) | `--test hootdeco65` (HOOT_SONGS=1 = 곡마다) |
| UPL robokid | 5 / 5, 108 / 109곡 (남은 하나 = 정지 명령) | `--test hootupl` (HOOT_SONGS=1) |
| 알파 68k2 | 6 / 6, 83곡 모두 (YM2413 키온) | `--test hootalpha` (HOOT_SONGS=1) |
| 니치부츠 (terracre · terraf) | 10 / 10, 곡 161 / 161 (terracre 0x00 = 목록의 구분 줄) | `--test hootnichi` (HOOT_SONGS=1) |
| SNK68 (snk 3812) | 4 / 4, 146곡 모두 (키온 또는 uPD7759) | `--test hootsnk` (HOOT_SONGS=1, HOOT_SNKINIT=16진,… 부팅 명령 바꾸기, HOOT_SNKSCAN=곡 = 부팅 명령 00h~FFh 훑기, HOOT_PC · HOOT_PCQ=주소,…) |
| 토아플랜 1 · Twin Cobra (generic) | 9 / 9, 125곡 모두 (키온) | `--test hoottoaplan` (HOOT_SONGS=1 = 곡마다, HOOT_PROBE=1 = I/O 포트 · 68000 쪽 RAM 후보) |
| 타이토 YM2151 보드 (fullt) · 타이토 B YM2203 (masterw · viofight) | 15 / 15, 241곡 모두 (FM 키온 또는 MSM 바이트) | `--test hoottaitoopm` (HOOT_SONGS=1 = 곡마다, HOOT_REGS · HOOT_PC · HOOT_PCQ · HOOT_RAM · HOOT_MSMLOG) |
| 비디오시스템 · 사이쿄 YM2610 | 13 / 13, 275곡 모두 (welltris · fromanc2 106곡 더함) | `--test hoot2610` (HOOT_SONGS=1) |
| 코나미 K007232 (scontra · thundercross · salamander · hcastle · crimfght · twin16 · battlantis) | 21 / 21, 431곡 중 424 (무음 = 00h 머리 · 정지 항목 6 · Thunder Cross 8Fh) | `--test hootk7232` (HOOT_SONGS=1) |
| 코나미 System GX (systemgx) | 17 / 17, 489곡 모두 | `--test hootgx` (HOOT_SONGS=1) |
| 세가 System 18 · 32 (system18 · system32) | 15 / 15, 388 / 397곡 (남은 9 = 정지 명령) | `--test hoots18` (RF5C68 합성 포함, HOOT_SONGS=1) |
| 코나미 K054539 (054539 · 054539x2 · lethal) | 12 / 12, 317 / 318곡 (lethal 51곡 모두) | `--test hootk54` (K054539 합성 포함, HOOT_SONGS=1, HOOT_DEBUG=1 = YM2151 타이머) |
| 코나미 K053260 (053260) | 11 / 11, 606 / 616곡 (남은 10 = 정지 명령 7 · 효과음 3) | `--test hootk53` (K053260 합성 포함, HOOT_SONGS=1) |
| 남코 System 2 (system2) | 25 / 26항목, 827 / 870곡 (C140 키온 498곡) — 무음 43 = Four Trax 27 (옵션 foutrax) · Final Lap 9 · Rolling Thunder 2 4 · 그 밖 3 | `--test hootns2` (HOOT_SONGS=1, HOOT_DEBUG=1 = C140 레지스터 분포) |
| 타이토 SJ (taitosj) | 12 / 12, 285곡 모두 | `--test hootsj` (HOOT_SONGS=1) |
| 타이토 YM2203 래치 보드 (lsasquad · kabukiz) | 2 / 2, 20 / 20곡 | `--test hoottopn` (HOOT_SONGS=1) |
| 타이토 AY + MSM5232 (flstory · nycaptor · msisaac · buggychl) | 10 / 10, 426 / 449곡 (무음 = buggychl 22 — hoot 목록 7Ch~FFFh가 쓰는 번호 (~FDh)를 넘음, wyvernf0 1) | `--test hootmsm` (MSM5232 합성 포함, HOOT_SONGS=1) |
| 코나미 Z80 + AY (scramble · timeplt · pooyan · frogger) | 15 / 15, 139 / 200 (pooyan 18 / 18, frogger 34 / 40) — 무음 41 = 한 곡을 채널마다 나눈 ch2 · ch3 파트와 일부 BGM (혼자 보내면 AY 쓰기 없음) | `--test hootkonay` (HOOT_SONGS=1) |
| 코나미 Z80 + YM2203 (ironhors) | 2 / 2, 40곡 모두 | `--test hootih` (HOOT_SONGS=1) |
| SNK OPL (3526_8950 · 3526x2 · fitegolf) | 10 / 10, 372곡 중 347 (무음 25 = 머리 줄 · Victory Road 목소리 D2h~DBh) (무음 77 = Y8950 ADPCM 목소리 · 머리 줄) | `--test hootsnkopl` (HOOT_SONGS=1) |
| 타이토 Bubble Bobble (bubblebobble · tokio) | 4 / 4, 80곡 중 77 (무음 = 머리 줄 · SSG-OFF · 시제품 1Ch) | `--test hootbub` (HOOT_SONGS=1, HOOT_DEBUG=1 = PC 표) |
| 세이부 사운드 시스템 (raiden · raiden2) | 6 / 6, 99곡 중 90 (무음 = Raiden 북 파트 · Cup Soccer 홀수 번호 · raiden2 둘) | `--test hootseibu` (HOOT_SONGS=1) |
| 윤성 (nmg5 · pclubys) | 6 / 6, 64곡 모두 | `--test hootys` (HOOT_SONGS=1) |
| 아이렘 M62 / M52 (m62) | 15 / 15, 137 / 145 (남은 8 = Traverse USA 효과음 — MSM #2로 보임) | `--test hootm62` (HOOT_SONGS=1) |
| 남코 Pac-Land 계열 (wsg63701) | 6 / 6, 157곡 모두 | `--test hootns86` (HOOT_SONGS=1, HOOT_DEBUG=1 = 슬롯 · 요청 바이트) |
| 남코 System 86 (system86) | 5 / 5, 71곡 모두 (63701X 음성은 없음) | `--test hootns86` (6801 합성 둘 포함, HOOT_SONGS=1) |
| 남코 갤러그 계열 (wsgz80) | 4 / 4, 71 / 71 | `--test hootwsg` (HOOT_SONGS=1) |
| 남코 매피 계열 (wsg6809) | 11 / 11, 262 / 263 (남은 하나 = Phozon "Sound Initialize" 명령) | `--test hootwsg` (HOOT_SONGS=1) |
| 남코 System 1 (system1) | 22 / 22, 799 / 818곡 (남은 19 = 정지 명령) — FM 또는 CUS30 | `--test hootns1` (HOOT_SONGS=1) |
| 데이터 이스트 6809 (brkthru · exprraid) | 3 / 3, 19곡 모두 (YM3526 키온) | `--test hootdeco69` (6809 합성 시험 둘 포함, HOOT_SONGS=1) |
| 아타리 System 1 (system1) | 4 / 4 (Road Blasters는 곡 목록 없음), 179 / 275곡 — 무음 96 = TMS5220 음성 (Indy 92 · Road Runner 3 · 음성칩 시험 1) | `--test hootatari1` (HOOT_SONGS=1, HOOT_DEBUG=1, HOOT_PCS=1 = PC 분포 · RAM 0200h~) |
| 캡콤 YM2203 × 2 (opn2 · rushcrsh · tigerroad · commando · sidearms · blktiger) | 15 / 15, 388 / 390곡 (무음 = Gun.Smoke · Commando 정지 명령) | `--test hootcapopn` (HOOT_SONGS=1, HOOT_DEBUG=1 = 많이 쓴 레지스터) |
| 테크모 YM3812 + MSM5205 (rygar · gemini) | 4 / 4, 122곡 모두 (MSM5205 23곡) | `--test hoottecmo` (HOOT_SONGS=1) |
| 테크모 Ninja Gaiden (gaiden) | 4 / 4, 231 / 300 (곡은 모두 — 무음 = Strato Fighter 효과음 · 목소리 65, 龍剣伝 Round Clear 3 · 4, 코드 모름 1) | `--test hoottecmo` (HOOT_SONGS=1) |
| 테크모 16 (tecmo16, HootOpmBoard) | 3 / 3, 112곡 모두 (8곡 = OKI 효과음 하나) | `--test hootopm` (HOOT_SONGS=1, HOOT_PCQ=주소,… · HOOT_PCR=시작,끝 — PCR은 부팅부터 셈) |
| 캡콤 Bionic Commando (bionicc, HootOpmBoard) | 1 / 1, 14곡 모두 | `--test hootopm` (HOOT_SONGS=1) |
| 캡콤 Exed Exes (exedexes) | 1 / 1, 39곡 중 38 (무음 = 정지 명령) | `--test hootexed` (HOOT_SONGS=1) |
| CPS-1 · Double Dragon 2 · 3 (YM2151 + OKIM6295) | 39 / 39 (FM 키온 16개 또는 OKI 2번 이상, 처음 6곡까지) | `--hootopmsurvey roms 200 6` |
| 세가 System 1 · 아이렘 M72 계열 | 52 / 52 — system1 29/29 · m72 23/23 | `--hootarcadesurvey roms 200 6` (HOOT_ONLY=zip이름,…) |
| 데이터 이스트 HuC6280 보드 | 41 / 43 — 빠진 2: wizdfire (zip에 사운드 ROM 없음), hangzo (시제품, 곡 목록이 틀뿐) | `--hootdecosurvey roms 300 6` |
| 잘레코 Mega System 1 | 16 / 16 | `--hootms1survey roms 100 6` |
| 세가 System 16A · 16B | 37 / 38 (eswat = zip에 사운드 ROM 없음), uPD7759는 처음 10곡 안에서 쓰는 8개에서 확인 | `--hoots16survey roms 100 4` |
| 캡콤 CPS-2 (QSound HLE) | 38 / 38 | `--hootcps2survey roms 100 6` |
| 세가 PCM 보드 (Out Run · X · Y · Hang-On 계열) | 20 / 24 | `--hootspcmsurvey roms 100 6` |
| 메가드라이브 (generic_z80 · iyinc · 1c00 · koei) | 112 / 150 (smd zip에 있는 것) — generic_z80 70/108 · iyinc 23/23 · 1c00 5/5 · koei 14/14 | `--hootmdsurvey smd 400 6` (HOOT_TYPE · HOOT_SONGS) |
| X68000 generic (OPM · ADPCM) | 510 / 553 — generic 337/370 · mfp 173/183 (v2.3.2) | `--hootx68survey X68k 1000 6` |
| MIDI 판 X68000 | 141 / 166 (노트) | `--hootx68midisurvey X68k 1000 10` |
| SPC · KSS · NSF · GBS | 717항목 파일 있음 (KSS 71항목은 zip에 .kss 없음) | — |

"소리 남" = 처음 몇 초 안에 키온 · 노트가 나옴. 템포 · 음높이가 hoot와 맞는지는 아직 귀로 비교하지 않았다.

##### 진단 명령 (SelfTest)

```
--hoot98survey  <pc98 폴더> [zip 수] [초]   PC-98 FM: 원인 분류 (vector-not-hooked · hoot-disabled · writes-no-keyon · no-chip-writes · unknown-op · shell-not-found · no-memory)
--hoot98trace   <zip> [항목 번호] [초]       1초마다 PIC · PIT · OPN 타이머 · 인터럽트 · BIOS/DOS 호출 · 포트, 도는 곳 바이트, 못 연 파일, MPU 명령
                환경 변수 HOOT_MIDI=n (n번째부터 MIDI 바이트), HOOT_STEP=세그먼트 (명령 단위 추적, 느림)
--hootatsurvey  <pc 폴더> [zip 수] [초]      PC/AT
--hootmidisurvey <폴더> [zip 수] [초]        MIDI 판
--kssurvey      <msx 폴더> [zip 수] [초]    KSS: zip 안 .kss 곡 (앞 3곡)마다 PSG 볼륨 · OPLL 키온 · SCC 볼륨 쓰기
--hootmsxsurvey <msx 폴더> [zip 수] [초]    MSX generic: 원인 분류 (boot-not-waiting · no-chip-writes · writes-no-keyon · missing-file), 조용하면 많이 쓴 레지스터
--hoot88survey  <pc88 폴더> [zip 수] [초]   PC-88: 원인 분류 (no-interrupts 추가)
--hootx1survey  <x1 폴더> [zip 수] [초]     X1: CTC 채널마다 제어어:시간 상수 · 벡터도
--hootneosurvey <roms 폴더> [zip 수] [초]   네오지오 (hoot 목록에 neogeo로 있는 zip만)
--hoottaitosurvey <roms 폴더> [zip 수] [초]  타이토 YM2610 보드 (환경 변수 HOOT_PC=1 · HOOT_PCQ=주소,… · HOOT_RAM=주소,길이 · HOOT_WATCH=주소 · HOOT_REGS=1로 PC 분포 · RAM · 읽은 곳 · 레지스터)
--hootopmsurvey <roms 폴더> [zip 수] [초]   CPS-1 · Double Dragon 2 · 3 · Combatribes (HOOT_PC · HOOT_REGS)
--hootarcadesurvey <roms 폴더> [zip 수] [초] 세가 System 1 · 아이렘 M72 계열 (HOOT_ONLY · HOOT_PC · HOOT_PCQ, 타이머 레지스터 표시)
--hootdecosurvey <roms 폴더> [zip 수] [초]  데이터 이스트 HuC6280 보드 (HOOT_ONLY · HOOT_PC)
--hootms1survey <roms 폴더> [zip 수] [초]   잘레코 Mega System 1 (YM2151 타이머 레지스터 표시)
--hoots16survey <roms 폴더> [zip 수] [초]   세가 System 16A · 16B (FM · uPD7759 바이트 수, HOOT_ONLY · HOOT_PC)
--hootcps2survey <roms 폴더> [zip 수] [초] [모양] 캡콤 CPS-2 (명령 묶음 모양 0 = C001h 코드 · 1 = C000h 코드, HOOT_ONLY)
--hootspcmsurvey <roms 폴더> [zip 수] [초]  세가 PCM 보드 (HOOT_ONLY · HOOT_PC)
--hootmdsurvey  <smd 폴더> [zip 수] [초]    메가드라이브 Z80 드라이버
--hootx68survey <X68k 폴더> [zip 수] [초]  X68000: 원인 분류 (boot-not-waiting · exception-N …), 처리 못 한 IOCS · DOS 부름 횟수
--hootx68midisurvey <X68k 폴더> [zip 수] [초]  X68000 MIDI 판: 보낸 바이트 · 노트, YM3802 레지스터별 마지막 값 (환경 변수 HOOT_ONLY=zip이름,… 로 고르기)
--hootx68trace  <zip> [곡 번째] [초]         X68000: 예외 · hoot 부름 (IOCS · DOS의 D0 · D1 · A1) · MFP 쓰기, 1초마다 상태
--hoottree      <xml 폴더>                   트리 자료 읽는 시간 · 장비 수
```

#### 2. 다음 할 일 (8단계 계획, 품 대비 곡 수 순서)

##### 8-5. pc98vx (DOS 없는 PC-98) — ✅ v1.29.1
- `HootPc98.BootGeneric`: DOS 없이 code (파일을 주소에) · binary (16진 바이트 패치, 아니면 파일) · string, addressing (목록에 `adressing`으로도 씀) 0 = 선형 · 1 = 세그먼트 << 16 | 오프셋, bootcs:bootip에서 시작, 7E8h ← 81h + IF가 켜질 때까지 (최대 2억 클럭) 돌린다. pc98 = PIC 자동 EOI, 버스트 클럭 모드는 흉내 내지 않음
- `Pc98Machine.Generic`: hoot 인터럽트를 F000:0420 함정 (F1 0201h + IRET)을 거쳐 넣어 처리기가 돌아온 때를 안다 (1초 넘게 안 돌아오면 돌아온 것으로). 재생 = 요인 0 → bgm / bgm2 (곡 코드 아래 16비트 번호)를 dataaddr / data2addr에 filesize까지 → 넣었으면 요인 1. 7D0h 기능 10h · 11h · 18h · 20h · 21h · 30h · 31h, 상태 0 / FFh
- MPU-PC98은 MIDI 판에만 (`Pc98Machine.MpuPresent`): FM 판에 MPU가 보이면 Wolfteam 등 드라이버가 MIDI로만 냄 (pc98dos는 아직 늘 꽂혀 있음 — 같은 문제가 있는지 확인할 것)
- titlelist에 제목 없이 range만 있으면 range = 곡 목록 (`HootArchive.Parse`), 진단은 bgm이 있는 첫 곡 · "Stop"이 아닌 첫 곡을 돌림
- 남은 무음 (40): writes-no-keyon 19 (sorc98v2/v3 · biblem · lesserm98 · dorse_sa · eldmnon · yaksa · ed3r …), no-chip-writes 13 (schwarz 1~3 · navitn · arugies · wg2 · trader(포트 43h) · tentochi · aftdark · fh98 · fukujin1 · rolw1), unknown-op 2 (dolly · revery: 0000:0063 — 벡터 표 자리 실행), vector-not-hooked 2 (valis2), hoot-disabled 2 (jnbgszm · mv2)
- 아직 없음: dummysndrom (26K 사운드 BIOS ROM 흉내, 63항목이 씀), amd98 · soundorchestra · rashin · burai 형식, fm_mix · ssg_mix

##### 8-6. Z80 기계들 — 큼 (Z80 · 칩은 다 있음, 기종별 hoot 규약을 찾아야 함)
- 대상: msx generic 498 / 6,873곡, pc88 opn 389 · opna 142, x1 psg 83 · opm 71, neogeo 146, megadrive generic_z80 · iyinc · koei 145 — 합계 약 1,500항목 · 2.9만 곡
- **MSX generic — ✅ v2.0.0** (`Audio/HootMsx.cs`, 481 / 498). 문서가 없어 시작 코드 424개를 훑어 맞춘 규약:
  - hoot 포트: IN 02h = 명령 (1 = 재생, 그 밖 = 정지; 읽으면 비움 — 곡이 코드에 든 시작 코드는 OUT 03h를 안 쓰고 다시 기다림), OUT 02h = 받음, IN 03h~06h = 곡 코드 바이트 0~3 (04h는 템포 나눗수 등으로 씀), OUT 03h,n = bgm n을 mdata_addr에 (mdata_size까지 0, mfile_size까지 복사), IN 07h = use_opll이면 1
  - 기계: 64KB RAM, VDP 60Hz (IM 1 / IM 2, 99h 읽으면 받음), 작은 BIOS (0038h → 0060h 처리기: H.KEYI FD9Ah · H.TIMI FD9Fh, WRTPSG · RDPSG · GICINI · RDSLT · WRSLT · CALSLT · ENASLT). 칩: PSG A0h~, OPLL 7Ch · 7Dh, MSX-AUDIO C0h · C1h, SCC (9000h ← 3Fh, use_scc면 늘), SCC+ (BFFEh 모드 → B800h~)
  - rom: code (주소를 넘는 큰 rom = 16KB 뱅크 카트리지, FM-PAC 64KB는 7FF7h 뱅크), binary, sccp (Konami SCC+ 카트리지 RAM → 4000h~), bgm. fmbios · rom 형은 아직
  - 곡: 재생 명령부터 180초를 미리 렌더 (끝 4초 줄임, 부팅 중 칩 설정은 0초에) → VGM
  - 남은 무음 17: Cybernetic Hi-School 1~3 (PSG R7만 씀), Golvellius 2 · Rona (칩 쓰기 없음), Ultima IV · mbsp · herzog (볼륨 0), Nemesis SCC+ (PSG만 볼륨 0), 銀河英雄伝説 OPLL/PSG (OPLL 16h~ 쓰는데 키온 없음), Illusion City, Tanteidan X (부팅이 명령 대기에 안 닿음), 福神漬, Disk NG
- **PC-88 opn · opna — ✅ v2.0.1** (`Audio/HootPc88.cs`, 487 / 527). 시작 코드 108개 + 실패 항목을 보고 맞춘 규약:
  - hoot 포트: IN 00h = 명령 (읽으면 비움), OUT 00h = 받음, IN 01h = 곡 코드 아래 바이트 (02h · 03h = 그 위), OUT 01h,n = bgm n을 mdata_addr에 (**없으면 4000h**, 0도 주소) + voice n을 vdata_addr에 (vdata_size · vfile_size), IN 80h = 곡 코드 맨 위 바이트 (음색 묶음 · 변형)
  - 기계: Z80 3.9936MHz (clock_mul 2 = 2배), 64KB RAM, init_pc 없으면 0에서 시작. 인터럽트 IM 2 (I·256 + 레벨×2): VRTC 레벨 1 (60Hz, use_vrtc 또는 E6h bit1), RTC 레벨 2 (600Hz, use_rtc 또는 E6h bit0), OPN 타이머 A · B 레벨 4 (27h). **벡터 칸이 0이면 넘김** (N88-BASIC이 채우던 F300h 표를 시작 코드가 일부만 씀). E4h 레벨 · 32h SINTM은 무시
  - 칩: OPN 44h · 45h (44h 읽기 = 타이머 상태, FFh = ID), OPNA 46h · 47h. VGM = YM2203 / YM2608
  - 남은 무음 40: 인터럽트 없음 6 (byouin_88 · gallforc · hardrank · p1demo1 · shuten88 · tnmbox_88 — VRTC를 E6h 없이 쓰거나 OPN 타이머 인터럽트 켜는 길이 다름), 부팅이 명령 대기에 안 닿음 3 (prajator · rst88v1 · skugyoku), 칩 쓰기 없음 1 (thexder88), 파일 없음 1 (wingsp88 — 반각 가나 이름), 키온 없음 23 (100yen2 · 4 · andrgyns · blassty · castle · castleex · daikokai · europe · ginga · inindou · kami · liberty_88 · lizard88 · lmpereur · luxsor · mazekun · saziri · snatcher · spitfl88 · xzr · yakyufan · yokosuka …: 대부분 인터럽트 몇 번 뒤 PC가 0 근처 → 벡터 · BASIC ROM 루틴을 기대)
  - 아직 없음: adpcm rom (OPNA ADPCM 메모리), file · shell · conin · prog (디스크 BASIC), use_n88rom, pc88va · pc88vados, 8801-10 · 8801-11 등 형식
- **X1 psg · opm — ✅ v2.0.2** (`Audio/HootX1.cs`, 143 / 152). 시작 코드 153개 + 실패 항목으로 맞춘 규약:
  - I/O는 16비트 주소 (OUT (C) = BC). hoot 포트 (상위 바이트 0): IN 0000h = 명령, OUT 0000h = 받음, IN 0001h = 곡 코드 아래 바이트, OUT 0001h,n = bgm n (mdata_addr, 없으면 4000h) + voice n (vdata_addr), IN 000Fh = 곡 코드 맨 위 바이트
  - Z80 CTC (본체 1FA0h~, FM 보드 0704h~) IM 2: 채널 0 벡터 바이트, 제어어, 타이머 = 4MHz ÷ 16/256 ÷ 시간 상수, 채널 3 카운터 = 채널 0 출력 (X1 배선). **시간 상수를 받으면 리셋(bit1)이 풀림**, 읽기 = 남은 수 (x1rv가 CTC 있는지 써 보고 읽음). 옵션 use_ctcN = 시작 코드가 시간 상수를 안 쓸 때의 값 (x1wibarm ch3 = 80h → 61Hz)
  - 칩: PSG 1C00h 레지스터 · 1B00h 데이터 (2MHz), OPM 0700h · 0701h (4MHz). **FM 보드 (OPM · 0704h CTC)는 opm 판에만** (PSG 판에 보이면 드라이버가 OPM으로 냄)
  - **I/O 2000h~FFFFh = VRAM (쓰고 읽는 메모리)**: Sorcerian 등이 그래픽 VRAM을 작업 메모리로 씀. 8255 PPI 1A01h = bit7 수직 귀선 · 서브 CPU 늘 준비됨, 서브 CPU 1900h 읽기 = 0
  - 남은 무음 9: Super Laydock (OPM · PSG), 三国志 1 · 2, 維新の嵐, 戦国群雄伝, 水滸伝 (KOEI — 인터럽트가 없거나 ch3만 시간 상수 1), Hydlide (ch3가 시간 상수를 기다림, 옵션 없음)
  - 아직 없음: opmx2 (OPM 둘) 2, x1 opn 1
- **네오지오 — ✅ v2.0.3** (`Audio/HootNeoGeo.cs`, 137 / 146). hoot 전용 시작 코드 없음 — 실제 사운드 보드 (MAME neogeo와 같은 배치):
  - Z80 4MHz, 0000h~7FFFh M1 고정, 8000h~ · C000h~ · E000h~ · F000h~ = 16 · 8 · 4 · 2KB 뱅크 창 (IN 0Bh · 0Ah · 09h · 08h의 주소 상위 바이트, 처음 02h · 06h · 0Eh · 1Eh), F800h~ RAM
  - 명령 = NMI (00h 읽기, 08h 쓰기 = NMI 켬 · 18h = 끔), 0Ch = 68000에 답. YM2610 04h~07h, 타이머 A · B (8MHz: A = 144 × (1024 − TA), B = 2304 × (256 − TB) / 8MHz) → IRQ IM 1 (플래그를 지울 때까지)
  - **SNK 사운드 드라이버 (Mr.Pac Ver 2.0 · MAKOTO Ver 3.0 · "Sound Driver Ver … To SNK")는 처음에 음악이 꺼져 있어 명령 08h를 먼저 보낸다** (aof: 곡 시작 루틴이 FE34h ≠ 0이면 건너뜀, 명령 08h · 09h가 지움). 다른 드라이버 (ADK maglord · mslug 등)는 보내지 않음 (mslug는 받으면 안 남). 옵션 code_play가 있으면 곡 명령 0.1초 뒤 그 명령도
  - VGM = YM2610 + ADPCM-A ROM (82h) · ADPCM-B ROM (83h, adpcmb가 없으면 A ROM을 같이) 데이터 블록. 180초 미리 렌더
  - 남은 무음 9: 파일 없음 3 (diggerma · kof2001 · zupapa — zip에 m1 · v1 없음), m1_decrypt (mslug5), bstars · ganryu · pulstar (MAKOTO인데 08h로도 안 됨), s1945p (IRQ 없음), wjammers (음수 offset 줄)
  - **암호화 V ROM (neo_pcm2_swap · neo_pcm2_snk_1999) 10항목**: 키온은 나지만 ADPCM 소리가 깨짐 (복호 아직)
- **메가드라이브 generic_z80 · iyinc — ✅ v2.0.4** (`Audio/HootMegaDrive.cs`, 93 / 131). 68000은 흉내 내지 않고 Z80 사운드 쪽만:
  - Z80 3.58MHz, 0000h~1FFFh Z80 RAM (거울 ~3FFFh), 4000h~4003h YM2612 (읽기 = 타이머 플래그 — 메가드라이브는 YM2612 IRQ가 없어 드라이버가 상태를 봄, A = 144 × (1024 − TA), B = 2304 × (256 − TB) / 7.67MHz), 6000h 뱅크 (bit0을 9비트로 밀어 넣음), 7F11h PSG, 8000h~ = 카트리지 32KB 창, 수직 귀선 60Hz INT (IM 1)
  - hoot 옵션: 카트리지 ROM의 topaddr부터 size1 (· size2 …) 바이트를 Z80 RAM data1 (· data2 …)에 올리고 0.5초 돌린 뒤, 곡 번호를 reqaddr에 (**없으면 1FFFh** — iyinc · lordmon 본 고리가 1FFFh를 봄), trigadr · trigvalue (trigsubadr · trigsubval)를 씀. 처음 뱅크 = topaddr의 32KB 칸. VGM = YM2612 + SN76489 (세가 되먹임)
  - reqaddr = 1FFFh 항목은 모두 소리 남. 남은 무음 38은 다른 요청 주소를 쓰는 generic_z80 (드라이버마다 요청 방식이 다름 — verytex는 Z80 안에 사운드 테스트 UI가 있어 버튼 입력 0104h로 고름, madoumon은 곡 0 = 요청 없음): advdaisn · arrow · bahamuts · columns1 · columns3j · dahna · ddanpei · djboyj · dynduke · earnest · elvientoj · eswatj · f1circus · kujaku2 · leynos · magichat · mazinsagj · miracle9 · nhktaidr · nikkan · rastan2j · runark · sangoret · shikinjo · shougi · shuramon · smasters · soldeace · sswordj · supermanu · surging · topgear2 · verytex · volfied · waniwani · wboy3 · wimbled · zoom
  - **1c00 — ✅ v2.1.16 (5 / 5)**: 세가 SMPS Z80 (변수 칸 1C00h~). 소리 큐 1C0Ah~1C0Ch (1C09h = 지금 소리) — ryukoken 68000 코드 `move.b d7,$A01C0A`. 곡 표 위치 1C02h~1C03h는 68000이 씀 (ryukoken = 8000h, 뱅크 창) → 올린 그림에서 0000h · FFFFh면 8000h로. data · size가 없는 castlillj는 topaddr부터 1C00h바이트. 진단 `--hootmdprobe zip`: 요청 주소를 1C00h~1C3Fh에서 바꿔 보기
  - **koei — ✅ v2.1.16 (14 / 14)**: hoot 옵션이 하나도 없어 카트리지에서 찾는다. 진단 `--hootkoeitrace rom|zip [초]` = 작은 MD 버스 (ROM · 작업 RAM · Z80 창 · VDP 상태 · 패드)에서 MC68000으로 게임을 부팅해 68000이 Z80 RAM에 쓰는 것을 PC와 함께 적음 (r3k2 38초 · uw 26초 · nobu 25초에 첫 곡)
    - 드라이버: 68000 적재 루틴 `lea end(pc),a0 · lea start(pc),a1 · suba.l a1,a0 · … dbf` (41FA · 43FA · 91C9) → ROM 조각을 Z80 0000h에. 두 세대: `F3 31 00 20 C3 E0 00` (옛, 11게임) · `F3 31 00 20 CD 00 05` (새: r3k2 · uw · gemfi)
    - 우편함 = 68000 코드의 가장 작은 `movea.l #$A000xx,a1` (옛 07h · 새 09h): 바탕 = 명령, +1 = 인자, +3~+5 = 24비트 ROM 주소 (위 바이트 먼저), +6 ← 02h (Z80이 받으면 지움). 곡 = 명령 2 (멈춤) → 0 (주소) → 3 (인자 1, 연주). 새 세대는 부팅 때 명령 1 · C8h
    - 곡 표: 68000 쪽 32비트 ROM 주소 줄 — 가리키는 것이 게임마다 다르다 (r3k2 = 곡 머리 `08 00 …`, uw = 8바이트 채널 기록, nobu = 곡 묶음 맨 앞의 표). 길이가 곡 코드 최대 ~ +2인 줄을 후보로, 후보마다 첫 곡을 3초 돌려 키온이 가장 많은 것. 추적과 맞음: r3k2 47E92h (1번 = 05C000h) · nobu 07C000h (1번 = 07C0C8h) · uw D0902h (22번 = 0F81CAh)
    - g_nobbus (Bushou Fuuunroku)는 smd 폴더에 zip 없음
  - 아직 없음: 게임별 형식 수십 개 (68000 드라이버: puyopuyo · sonic · gunstar …), smd 폴더에 없는 generic_z80 29 (g_* 아카이브)
- 8-6 끝 (MSX · PC-88 · X1 · 네오지오 · 메가드라이브). 다음: 8-7 X68000 (MC68000 새로) — ✅ v2.0.5 · MIDI 판 v2.0.6. 다음: PCM8, 또는 8-8

##### 8-7. X68000 — ✅ v2.0.5 (FM · ADPCM 판, `Audio/HootX68k.cs`, 499 / 553)
- **MC68000** (`Audio/Cpu/M68000.cs`): 명령 전부 (BCD · MOVEM · MOVEP · 비트 · 시프트 · 예외 · 사용자 모드). 무작위 명령 약 2만 개를 Unicorn (QEMU)과 맞춰 봄 — 다른 것은 Unicorn 쪽 잘못 (68020 확장 워드 · −(A7) 바이트 걸음 · 메모리 ASR) 이나 정해지지 않은 깃발 (DIV 넘침 N · 잘못된 BCD · CHK, Musashi와 같게). 홀수 주소 워드 접근은 주소 오류 대신 바이트 둘 (bakkon 등이 그렇게 돌아야 함, `AddressErrors` 끔)
- 시작 코드 ("X680x0 SOUND DRIVER EMULATOR for 'hoot'", 442가지)를 읽어 맞춘 규약:
  - 0번지 벡터 표 (SSP 00F0FFFEh), 리셋 뒤 400h~ 표 (초기화 · 재생 · 타이머)를 부르고 E00000h를 기다림. E00000h = 명령 (CLR로 비움), E00001h · E00002h = 곡 코드, E00800h 읽기 = 쉼 (다음 일까지 건너뜀 — 180초가 약 1초), E00801h · E00802h = midiout · midiout_type
  - **E00010h 쓰기 = hoot 부름**: 2Fh = IOCS (TRAP #15를 시작 코드가 처리 안 한 번호), FFh = DOS (F줄 FFxxh, 쌓인 PC +2), 22h = PCM8 (TRAP #2, 아직 없음), 그 밖 = 예외 보고 (그 뒤 시작 코드는 쉼 고리)
  - IOCS: ADPCMOUT · AOT · LOT · SNS · MOD (DMA 채널 3), OPMSET · OPMSNS, OPMINTST (벡터 43h — mfp 없는 판이면 OPM 인터럽트를 벡터 43h로: 자동 벡터 처리기가 RTE뿐인 시작 코드), TIMERDST · VDISPST (MFP 타이머 D · A를 켬), B_INTVCS (100h~ = IOCS 표 400h~), DMAMOVE · A · L, ONTIME. DOS: _INTVCS · _INTVCG · _SUPER · _MALLOC · _OPEN · _READ · _SEEK · _CLOSE (zip 안 파일) · _BUS_ERR (확장 보드 자리는 없음) · _VERNUM
  - OPM IRQ: mfp 없는 판 = 타이머가 넘칠 때마다 레벨 6 자동 벡터 하나 (레벨로 두면 처리기가 없을 때 인터럽트 폭주). mfp 판 = MFP GPIP3 (가장자리), VR 처음 40h
  - rom: code · data, x (Human68k 실행 파일: 머리말 64바이트 빼고 text · data, bss 0, 재배치). zip에 없는 파일은 같은 폴더 다른 zip에서 (`SharedPrograms`가 이제 모든 이름을 색인)
- 남은 무음 54: boot-not-waiting 32 (같이 쓰는 zmusic.x · cos68snd.bin이 다른 판이라 데이터로 뛰어듦 — jotei3 · 4 · drkysmky · carat · conti · himihana · mayumi · will · xix …, ao: 시작 코드가 FM_DRV.68K 가운데로 JSR, arcus2 · mai: F000h · FD80h F줄, tt: A줄), missing-file 10, writes-no-keyon 10, 예외 2
- **MIDI 판 — ✅ v2.0.6** (141 / 166): YM3802 (CZ-6BM1, EAFA01h~EAFA0Fh 홀수 = R00~R03 · 묶음 R01의 Rg4~Rg7), midiout이 있을 때만 보드가 있음 (_BUS_ERR도). R56 (TDR) = 보낸 바이트, TSR R54 = 늘 빔, 인터럽트 레벨 4 · 벡터 = R04 & E0h + 원인 × 2. 범용 타이머 (R84 · R85, 1MHz로 셈, ISR bit7)는 있지만 쓰는 곡이 없음 — 거의 모든 드라이버가 OPM · MFP 타이머로 템포를 잡고 IER(R06) = 0. TX 빔 인터럽트는 없음 (bit6으로 걸면 robokid가 맴돔). 곡 = 8-4와 같은 살아 있는 MIDI 곡 (MIDI만, 같이 나는 FM · ADPCM은 버림), midiout_type → MT-32 / GS / GM은 PC-98과 같게
  - 남은 무음 25: missing-file 16 (ZML · ZMG 등 zip에 없음), bytes-no-note 6, boot-not-waiting 2 (geogseal: 무엇을 기다리는지 모름), no-midi-bytes 1
- 아직 없음: PCM8 (TRAP #2, pcm8 옵션 12항목 — ADPCM 여러 채널 섞기, VGM으로는 MSM6258 하나뿐이라 새 길이 필요), mxdrv 형식 3, 래스터 · H-SYNC 인터럽트

##### 8-8. 아케이드 · 그 밖 — 보드마다 CPU · 칩이 다름 (약 600항목). 있는 CPU · 칩으로 되는 보드부터 하위 단계로

- 있는 것으로 되는 보드 (zip 있는 항목): 타이토 Z80 + YM2610 ≈ 67 → **8-8a ✅**, Z80 + YM2151 + OKIM6295 (capcom cps1 29 · technos ddragon2 7 · …) ≈ 40, irem m72 (Z80 + YM2151 + DAC) 23, sega system1 (Z80 + SN76489 × 2) 29, Z80 + YM2203 계열 (taito 소품 · dataeast …)
- 새 칩 · CPU가 필요: capcom cps2 (QSound) 38, taito f3system (68000 + ES5505) 40, namco system1 · 2 (6809 + YM2151 + C140), sega system16 (YM2151 + uPD7759), konami (K053260 · K054539), model2 · 3 · zn …
- **8-8a. 타이토 YM2610 보드 — ✅ v2.1.6 (67 / 67, `Audio/HootTaito.cs`)**
  - 기계 (MAME taito_f2 · taito_b · taito_h · ninjaw · taito_x · taitofx1): Z80 4MHz, 0000h~3FFFh 고정, 4000h~7FFFh 뱅크 (F200h = n → ROM n × 4000h, MAME의 (n − 1) & 7 + CONTINUE와 같은 자리), RAM C000h~DFFFh, YM2610 E000h~E003h (E000h 읽기 = 타이머 플래그), E400h · EA00h … 읽기 = 0
  - TC0140SYT (슬레이브): E200h = 모드, E201h 읽기 = 모드 0~3 니블 (1 · 3 읽으면 포트 01 · 23 다 읽음), 모드 4 = 상태 (bit0 포트 01 참 · bit1 포트 23 참), 쓰기 모드 0~3 = 68000에 답 (버림), 5 · 6 = NMI 끔 · 켬. 쓴 드라이버들은 모두 NMI를 끄고 타이머 IRQ 안에서 상태를 읽는다
  - 타이토 드라이버 (Kitaro 계열)는 처음 소리가 꺼져 있음 — 명령 EFh = 소리 켬 (CF2Ch = 7), EEh = 끔. 처리 코드 `FE EF C0 3E`가 있으면 부팅 뒤 EFh를 먼저 보냄. 명령 3Eh 미만 = 곡, C0h~EFh = 볼륨 · 팬 등, F0h~ = 특수
  - 곡 코드 = 포트 0 · 1 (낮은 · 높은 니블), 256 이상 (fx1a Magical Date EX 0x1A4 …)은 위 바이트를 포트 2 · 3에 먼저
- **8-8b. Z80 + YM2151 + OKIM6295 보드 — ✅ v2.1.7 (39 / 39, `Audio/HootOpmBoard.cs`)**
  - 배치 표 `Layout` (MAME cps1 · ddragon · ddragon3): CPS-1은 래치 F008h를 IRQ 안에서 앞 값과 비교 (68000이 쓰지 않을 때 FFh), 뱅크 F004h bit0 → ROM 8000h + n × 4000h (MAME CONTINUE 자리), OKI 1MHz. DD2 · Combatribes · DD3은 래치를 쓰면 NMI, OKI 1.056MHz, DD3만 OKI 뱅크 E800h (VGM OKI 레지스터 0Fh)
  - YM2151 타이머 A (64 × (1024 − TA) / 클럭) · B (1024 × (256 − TB) / 클럭), 상태 = 플래그 (바쁨 없음). OKI 읽기 F0h | 울리는 음성 — 구절 표 (구절 × 8, 시작 · 끝 18비트)의 길이 ÷ (클럭 / 132)로 계산
  - 곡 목록 첫 줄이 "Stop the Music" (F0h)인 게임이 있어 조사 기준을 FM 키온 16개 · OKI 2번 이상으로 조임
- **8-8c. 세가 System 1 · 아이렘 M72 계열 — ✅ v2.1.8 (52 / 52)**
  - System 1 (MAME system1 sound_map): RAM 8000h~ (2KB 거울), SN76489 #1 A000h = 2MHz · #2 C000h = 4MHz (SN76489A: 되먹임 0006h · 15비트), 명령 E000h~ 읽기 · 보낼 때 NMI, IRQ = 화면 줄 32부터 64줄마다 (HOLD_LINE). VGM은 같은 칩 둘 (클럭 bit30, 명령 30h · 3Fh)로 쓰고 곡 객체에 Sn76489Clock2 = 4MHz — VgmFormat · VgmPlayer에 표준 듀얼 SN76489 읽기 · 재생을 더함 (파일로 내보내면 두 칩이 같은 클럭이 됨)
  - irem m72 형식은 여러 보드: M72 · M75 · M77 · M81 = 포트 02h · 06h, M82 · M84 · M90 · M97 = 80h · 83h (MAME rtype2_sound_portmap), New Dyna Blaster · Pound for Pound = YM2151 40h · 41h · 명령 42h. 모두 받게 함
  - 인터럽트: RST_NEG 버퍼 (YM2151 = RST 28h, 명령 = RST 18h, 둘 다 RST 08h). 드라이버가 IM 1이면 모두 0038h, IM 2면 벡터 표. 타이머 A = 명령 처리 빈도, 타이머 B = 음악 틱 (Air Duel FF57h · FF58h)
  - 아이렘 드라이버는 부팅 뒤 메인 CPU가 보내는 명령 00h를 받기 전 명령을 버린다 (Air Duel FF56h) → 부팅 1초 뒤 00h. 이것으로 12 → 21, 포트 40h~43h로 23
  - transfer 1: rom code offset 0 · 1 = V30 짝수 · 홀수 바이트, z80_offset부터 64KB를 RAM 0000h에 (MAME는 메인 CPU가 옮김)
  - 빠진 것: M72 DAC 샘플 (북 · 목소리, zip에 있는 v0 ROM · 포트 80h~84h · 주기 NMI), System 1의 다른 사운드 보드 변형
- **8-8d. 데이터 이스트 HuC6280 보드 — ✅ v2.1.9 (41 / 43, `Audio/HootDeco.cs`)**
  - 형식 thndzone · thunderzone · supbtime · deco32 · wolffang · generic이 모두 같은 사운드 보드 (MAME cninja · darkseal · supbtime · deco32 sound_map). nslasher (Z80 판)는 뺌
  - HuC6280: 리셋 때 MPR7 = 0 → FFFEh = ROM 1FFEh. 인터럽트 우선 = 내부 타이머 (FFFAh) · IRQ1 명령 (FFF8h, 140000h를 읽으면 내림) · IRQ2 YM2151 (FFF6h), 1FF402h 막기 · 1FF403h 대기/타이머 확인. 내부 타이머 = (값 + 1) × 1024 사이클
  - 클럭 (32.22MHz 결정): CPU ÷ 8, YM2151 ÷ 9, YM2203 ÷ 8, OKI #1 ÷ 32 · #2 ÷ 16 (핀7 높음). YM2151 레지스터 1Bh의 CT 출력 = OKI 뱅크 (deco32: bit0 → #1 · bit1 → #2, 그 밖: bit0 → #2)
  - VGM 듀얼 OKIM6295를 더함 (VgmFormat Okim6295Clock2 · VgmPlayer 둘째 칩 · 레지스터 bit7 · ROM 블록 크기 bit31). 메모리 속 곡은 둘째 칩 클럭 2MHz (파일로 내보내면 같은 클럭)
  - 처음부터 핸드셰이크 없이 소리 남 — 데이터 이스트 드라이버는 명령 IRQ1만으로 곡을 받는다
- **8-8e. 잘레코 Mega System 1 — ✅ v2.1.10 (16 / 16, `Audio/HootMegaSys1.cs`)**
  - MAME megasys1A_sound_map: 68000 7MHz, ROM 000000h~01FFFFh (hoot 목록의 code 두 줄 = ROM_LOAD16_BYTE 짝수 · 홀수), 명령 040000h 읽기 (System C = 060000h — 64th Street · Big Striker · Chimera Beast는 이것이 빠져 처음 무음), YM2151 080001h · 080003h, OKIM6295 #1 0A0001h · #2 0C0001h (4MHz, 핀7 높음), RAM 0E0000h~0FFFFFh
  - 처음엔 YM2151을 060000h로 잘못 둬서 드라이버가 080002h 바쁨 비트 (OKI 상태 F0h)를 기다리며 멈춤 → 배치를 바로잡음
  - 명령 · YM2151 = IRQ 4 (자동 벡터)지만 실제 드라이버는 SR 마스크 7로 막고 YM2151 타이머 A 플래그와 명령을 폴링한다
- **8-8f. 세가 System 16A · 16B + 새 칩 uPD7759 — ✅ v2.1.11 (37 / 38)**
  - "새 칩"은 실물이 아니라 소프트웨어 흉내 — 샘플 ROM은 hoot zip 안에 있다. 예외: CPS-2 QSound를 정확히 하려면 DSP 내부 ROM (dl-1425)이 필요한데 아카이브에 없음 → 할 때는 근사
  - 사운드 ROM을 먼저 읽어 맞춘 배치: YM2151 포트 00h~3Fh, 제어 40h~7Fh (bit7 START · bit6 /RESET · 뱅크), uPD7759 80h~BFh (읽기 bit7 = 바쁨 아님), 명령 C0h~FFh. IRQ 처리기는 명령만 받는다 (YM2151 IRQ를 이어 두면 8초에 10만 번 들어옴 — 연결 안 된 것). 16A는 명령을 NMI로 (0038h는 비어 있음)
  - uPD7759 슬레이브 모드: DRQ (21클럭) = NMI, 처리기가 보조 레지스터 HL'의 바이트를 OUT (C),B로. 칩은 빈 바이트 · 주소 아랫자리 같은 상태에서도 DRQ를 올리고 그 바이트를 다음 바이트로 덮어쓴다 → 재생기 칩은 "DRQ마다 한 바이트"로 짝지음 (읽을 때마다 꺼내면 순서가 밀려 무음)
  - START는 올라가는 가장자리만 (MAME). Ryu Kyu처럼 곡 시작 전부터 스트림을 흘리던 보드는 곡 시작 때 RESET 높음 · START를 다시 쓰고, 재생기 칩은 밀린 바이트를 소리 없이 따라잡는다
  - 뱅크: 171-5358 = D2~D5 중 0인 비트로 ROM 고르기 + D0 · D1 × 4000h (hoot는 ROM을 adpcm offset 간격으로 둠), 171-5521 · 5704 · 5797 = D3 × 20000h + D0~D2 × 4000h, boardtype이 없으면 offset 간격으로 짐작
- **8-8g. 캡콤 CPS-2 + 새 칩 QSound — ✅ v2.1.12 (38 / 38)**
  - Z80 (MAME cps2 qsound_sub_map): 뱅크 8000h~BFFFh = ROM 8000h + (D003h & 0Fh) × 4000h, 공유 RAM C000h~CFFFh, QSound D000h 위 · D001h 아래 · D002h 레지스터, D007h = 준비 (80h), RAM F000h~, IRQ 250Hz
  - 부팅: Z80이 CFFFh ← 77h를 쓰고 FFh가 될 때까지 기다린다 (68000 응답) — 이것이 없으면 00DDh에서 멈춤. IRQ마다 CFFDh = 88h (68000 준비)이면 C00Fh를 보고, FFh가 아니면 C000h~C00Fh 16바이트를 큐로 옮기고 C00Fh ← FFh
  - 명령 묶음: C000h = 위 바이트 (0), C001h = 곡 코드 (68000 공유 RAM 아랫 바이트 차례) — C000h에 코드를 두면 효과음 수준 활동뿐이라 실험으로 확정
  - QSound: 예전 MAME qsound.cpp HLE (뱅크 레지스터가 다음 채널에 걸리는 버릇 포함), 출력 = 클럭 / 166. 실제 DSP (dl-1425) 3D · 반향 · 필터는 없다 — ROM이 아카이브에 없음
- **8-8h. 세가 PCM 보드 + 새 칩 SegaPCM — ✅ v2.1.13 (20 / 24)**
  - 사운드 ROM에서 확인: Out Run · X · Y 보드 = ROM ~EFFFh, 세가 PCM F000h (256바이트 거울, F088h 등), RAM F800h, YM2151 포트 00h · 01h, 명령 = NMI (처리기가 IN B,(C) · C = 40h), 0038h는 주 루프 (Out Run · X는 IRQ를 쓰지 않음, Y는 YM2151 타이머 IRQ). Hang-On 계열 = RAM C000h (SP C800h), YM2203 D000h (IY로 접근), 세가 PCM E000h, 명령 40h = NMI, YM2203 타이머 IRQ
  - 세가 PCM: 끝 레지스터 (ch × 8 + 6) + 1 = 주소 위 바이트 (256바이트 단위)에서 멈춤 · 되풀이, 86h bit0 = 멈춤 (칩이 씀), 뱅크 = (86h &amp; 마스크) &lt;&lt; 자리 — Out Run · X · Hang-On = BANK_512 (64KB), Y 보드 = BANK_12M · 마스크 F8h. Out Run의 32KB PCM ROM은 MAME처럼 64KB 뱅크마다 하나 (거울)
  - 클럭: Out Run · X · Y = 4MHz (31.25kHz), Hang-On 계열 8MHz — 이 둘은 MAME 기억이고 ROM으로 확인 못 함 (음높이가 이상하면 여기부터)
  - 무음 4: endurob2 (eropnx2 = YM2203 둘 해적판 보드, 7F35h에서 멈춤), outrunb (해적판 보드), smgp (Super Monaco GP — X 보드인데 사운드 배치가 다름)
- **8-8i. 캡콤 CPS-1 QSound · ZN — ✅ v2.1.15 (14 / 14)** — CPS-2 길 (`HootCps2`)에 보드 종류 `Board`를 더함
  - CPS-1 QSound (wof · dino · punisher · slammast): Z80 배치 · 명령 묶음은 CPS-2와 같다. Z80 ROM 0000h~7FFFh가 **Kabuki** 암호 (MAME kabuki.cpp) — 명령 바이트 select = 주소 + addr_key, 자료 바이트 select = (주소 ^ 1FC0h) + addr_key + 1. 뱅크 쪽은 암호 없음
  - 열쇠 4개 (MAME *_decode) 중 풀린 명령이 F3 ED 56 31 (DI · IM 1 · LD SP)로 시작하는 것을 고른다 → 이름(클론)에 기대지 않음. 네 게임 모두 맞음 (자료 쪽도 FF FF · 00 F0 … = ZN 드라이버 시작과 같은 모양)
  - Z80에 `OpcodeRead` 추가: M1 읽기 (첫 바이트 · DD/FD/CB/ED 뒤 명령 바이트)만 따로, 즉시값 · 변위 · DDCB 명령 바이트는 보통 읽기
  - ZN (ZN-1 · ZN-2, sfex · sfex2 · sfex2p · starglad · plsmaswd · rvschool · strider2 · techromn · tgmj · ts2): Z80 ROM 암호 없음, C000h~CFFFh = 그냥 RAM. 명령 = 포트 00h 래치 + NMI, 바이트 하나에 NMI 하나 — 드라이버가 둘씩 묶는다 (sfex: F100h + F015h에 쌓고 F017h로 셈). 곡 코드 16비트 (tgmj 0x409, techromn 0x8020)를 **위 바이트 먼저** (거꾸로면 16비트 코드 게임 4개 무음) · 1ms 사이
  - 곡마다 확인 (`HOOT_SONGS=5`): 곡 코드마다 쓰기 수가 다름 = 정말 곡을 고름. "Credit" 코드는 짧은 효과음 (키온 80~90), tgmj 0xFF04 · 0xFF05 (모노 · 스테레오 전환)는 소리 없는 명령
  - Z80 ROM이 없어 못 하는 ZN: 타이토 ZN (Ray Storm · G Darius · Fighters' Impact = ZSG2, archive 없음)
- **8-8j. 타이토 YM2151 보드 (fullt) — ✅ v2.1.17 (9 / 9, 147곡 모두)** — `Audio/HootTaitoOpm.cs`
  - v2.1.60 타이토 B masterw · viofight (MAME taito_b masterw · viofight_sound_map): 같은 Z80 · TC0140SYT 배치, 9000h = YM2203 3MHz (IRQ = 타이머, 포트 A 0Eh = 뱅크 아래 2비트), viofight B000h · B001h = OKIM6295 1.056MHz 핀7 높음 (ROM = pcm). 처음 EFh (소리 켬)도 같음
  - 배치 (MAME rastan · taito_asuka · topspeed · exzisus): Z80 4MHz, ROM 0000h~3FFFh + 뱅크 4000h~7FFFh (YM2151 1Bh의 CT1 · CT2 = bit6~7 → ROM n × 4000h, 32KB ROM은 뱅크 없음), RAM 8000h~8FFFh, YM2151 9000h · 9001h (타이머 = IRQ), TC0140SYT (PC060HA) A000h 모드 · A001h 통신 — 니블 · NMI는 `HootTaito`와 같음
  - YM2610 드라이버처럼 처음엔 소리 꺼짐 — 명령 EFh = 소리 켬 (Rastan 0368h: EEh → 8F26h = 0, EFh → 1, 곡 시작 02FEh가 8F26h = 0이면 그냥 돌아감). 처리 코드 `FE EF C0 3E`가 있으면 부팅 뒤 EFh (9개 모두)
  - 드라이버가 주 루프에서 1Bh (뱅크)를 쉴 새 없이 씀 (8초에 약 6만 번) → VGM에는 LFO 파형 (bit0~1)이 바뀔 때만
  - MSM5205 (384kHz ÷ 48 = 8kHz): 하드웨어가 VCK마다 ADPCM ROM에서 위 니블 먼저 넣음. VGM에 MSM5205가 없어 같은 4비트 OKI ADPCM인 OKIM6258 (4.096MHz ÷ 512 = 8kHz, 12비트)에 바이트마다 0xB7 쓰기 (니블 바꿔서), 시작 = 명령 2 · 멈춤 = 1
  - Rastan · Asuka 배치: B000h = 주소 위 바이트, C000h = 시작, D000h = 멈춤. 곡에서는 안 씀 (Rastan · Asuka · Mofflott의 ADPCM은 효과음) → 음악은 FM만
  - Top Speed: B000h~ = 칩 1 · C000h~ = 칩 2, 주소 bit10~11: B000h = 주소 위 바이트, B400h = 시작 (약 10ms 뒤), B800h = 멈춤 (쉴 때 틱마다 씀), D000h~D600h = 볼륨 (안 씀). 드럼 = 칩 1 (곡 04h~07h · 09h · 0Ah), 0x09 Accel #1은 MSM만. pcm 둘째 ROM (10000h) = 칩 2, VGM OKIM6258은 하나라 칩 2는 칩 1이 쉴 때만
  - hoot 옵션 opm_mix · pcm_mix (음량 비)는 안 씀. 소리는 귀로 아직 확인 안 함
- **8-8k. 토아플랜 1 · Twin Cobra (toaplan generic) — ✅ v2.1.18 (9 / 9, 125곡 모두)** — `Audio/HootToaplan.cs`
  - hoot 옵션 없음 (rom code 하나뿐). 배치 (MAME toaplan1 · twincobr): Z80 3.5MHz, ROM 0000h~7FFFh, 8000h~87FFh = 68000과 같이 쓰는 RAM, YM3812 3.5MHz (hoot 이름은 YM3526) = I/O 포트, 타이머 1 넘침 = IRQ (IM 1)
  - YM 포트는 게임마다 다름 (fshark · twincobr · demonwld · outzone · gulfwar2 = 00h, rallybik · truxton = 60h, hellfire = 70h, zerowing = A8h — MAME와 같음) → ROM의 `OUT (n),A` 중 n · n + 1이 둘 다 있는 짝수 n에서 가장 많은 것
  - 부팅: 드라이버가 8000h ← FFh, 8001h ← 00h을 쓰고 8001h = AAh (68000)를 기다림 → ROM 합 · RAM 시험 (AAh · 55h) → 주 루프. 0.05초 뒤 8001h ← AAh
  - 명령 = 8000h (FFh = 없음): IRQ에서 읽음 (twincobr 0085h: FFh 그냥, FEh 멈춤, F0h~ 특수, E0h~ 포트 출력, 그 아래 = 곡 · 효과음), 처리하면 FFh로 되돌림. 8002h도 주 루프가 기다리지만 곡 명령 자리가 아님 (처음엔 8002h로 했다가 fshark만 읽고 소리 없음)
  - 드라이버가 IRQ마다 레지스터를 거의 다 다시 씀 (8초에 약 4만9천) → 값이 바뀔 때만 VGM에 (OPL은 같은 값 다시 쓰기가 아무 일 없음) → 8초에 수백
  - 진단 `HOOT_PROBE=1 --test hoottoaplan`: 맞춤 뒤 2초 동안 OUT · IN 포트 횟수, Z80이 읽기만 하는 RAM (68000 쪽 자리 후보)
- **8-8l. 데이터 이스트 6502 보드 — ✅ v2.1.19 (20 / 20)** — `Audio/HootDeco6502.cs`
  - 칩: YM2203 1.5MHz + YM3812 (이름에 YM3526이면 YM3526) 3MHz + OKIM6295 1MHz ÷132 (rom pcm이 있을 때), 6502 1.5MHz. 명령 = 래치 + NMI, IRQ = OPL 타이머 (레벨)
  - 배치 셋 (MAME dec0 · dec8 · karnov) — ROM에서 래치 자리를 LDA abs로 가장 많이 읽는 것으로 고름: dec0 = 래치 3000h, YM2203 0800h, OPL 1000h, OKI 3800h (hbarrel · baddudes · birdtry · robocop · stadhero · hippodrm · actfancr · triothep · lastmisn · shackled), dec8 = 래치 6000h, YM2203 2000h, OPL 4000h (cobracom · garyoret · meikyuh · gondo · ghostb · srdarwin · oscar), karnov = 래치 0800h, YM2203 1000h, OPL 1800h (karnov · wndrplnt · chelnov). 처음 고른 배치로 18개 모두 바로 소리
  - triothep = code offset 0 · 64KB → 4000h~FFFFh를 파일 그대로 (벡터 40xxh)
  - hoot 옵션 decrypt (ghostb · srdarwin · oscar) = DECO222: 8000h 이상의 명령 바이트만 bit5 · bit6 바꿈 → `Cpu6502.OpcodeMap`. 10진 모드는 2A03에 없어 `Cpu6502.DecimalMode`를 새로 (기본 꺼짐, NES · HuC6280 그대로)
  - OPL은 바뀐 레지스터만 VGM에 (토아플랜과 같음). 곡 코드 위 바이트 (extcode, gondo 0x10A 등)는 버림
  - 빠진 것: midres (HuC6280 사운드 CPU), brkthru · darwin · exprraid (6809 사운드 CPU — 스캔하면 벡터가 엉뚱함)
- **midres (v2.1.21, 1 / 1 · 12곡)**: HuC6280 보드인데 YM2151 대신 YM3812. 칩 자리는 ROM이 TAM으로 MPR2에 넣는 쪽 번호 (84h = 108000h YM3812, 8Ch = 118000h YM2203, 98h = 130000h OKI, 9Ch = 138000h 명령)로 확인 — MAME dec0 midres_s_map과 같음. 벡터: IRQ1 = NMI = E111h (명령 처리), IRQ2 = 타이머 = E0CAh (음악 틱, YM3812 타이머 1을 다시 건다) → YM3812 타이머 = IRQ2. 클럭 YM3812 3MHz · YM2203 1.5MHz · OKI 1MHz (MAME 기억). 0x5A (Intermission)는 8초에 OKI 하나 — 짧은 징글일 수 있음
- **8-8m. SNK68 (snk 3812) — ✅ v2.1.22 (4 / 4, 146곡 모두)** — `Audio/HootSnk68.cs`
  - 배치 (MAME snk68): Z80 4MHz, ROM ~EFFFh, RAM F000h~F7FFh, 명령 F800h (NMI), I/O 00h YM3812 주소 · 상태 · 20h 자료 · 40h uPD7759 곡 번호 (START) · 80h uPD7759 /RESET. YM3812 4MHz 타이머 = IRQ (처리기가 상태 60h를 보고 틱)
  - uPD7759 640kHz 마스터 모드 (칩이 ROM을 읽음) → VGM은 슬레이브 모드뿐이라 보드가 DRQ마다 ROM 바이트를 넣는다: FFh (슬레이브 칩은 "마지막 곡 번호"가 10h 이상이어야 계속) · 빈 · 주소 위 (ROM 5 + 2n) · 아래 (6 + 2n) · (위 << 9 | 아래 << 1)부터 차례로 (첫 바이트는 DUMMY2가 버림 = 마스터의 offset++). 곡 번호 쓰기는 VGM 데이터로 내지 않음 (재생기 칩이 쌓아 두므로 한 바이트 밀림). 되풀이 블록 (C0h)은 되감지 않음
  - **음악 켬**: 드라이버 깃발 (P.O.W. F115h, SAR F116h) 처음 0Ch — bit2 = BGM 끔 (곡 처리기 09ACh가 그냥 돌아감), bit3 = 효과음 · 목소리 끔. 명령 형식 표 (ROM, 0 무시 · 1 제어 · 2 BGM · 3 효과음 · 4 …)의 형식 1 중 낮은 니블만 있는 명령 (00h~0Fh)은 **같은 값이 두 번 연달아** 와야 처리 (F12Fh에 앞 값), 처리기는 bit1 = 끔 · bit0 = 켬 (bit2 BGM · bit3 효과음) → 0Dh 두 번 = 둘 다 켬. 35h는 P.O.W. · Ikari III에서만 BGM 켬 (SAR · Street Smart는 형식 표가 달라 그냥 돌아감)
  - 찾은 길: 타이머 쓰기 기록 (부팅 80h · 60h · 21h 뒤 곡 명령에서 r4 = 6Bh = 두 타이머 가림) → 곡 처리기의 깃발 검사 → 깃발 지우는 RES 2 · 그 앞 분기 · 두 번 오기 검사. 진단 `HOOT_SNKSCAN` (부팅 명령 훑기)은 3Ah · BFh처럼 자기 소리를 내는 명령도 걸리니 조심
  - 3Ah = 소리 초기화 (RAM · ROM 시험 뒤 다시 시작), BFh = 짧은 효과 — hoot 목록 맨 앞 줄
- **8-8n. 니치부츠 terracre · terraf — ✅ v2.1.23 (10 / 10)** — `Audio/HootNichibutsu.cs`
  - 배치 (MAME terracre · galivan · armedf가 같은 꼴): Z80 4MHz, ROM (48KB 이하면 ~BFFFh · RAM C000h~, 아니면 ~F7FFh · RAM F800h~ — terraf 계열은 SP 0000h로 FFFFh부터), I/O 00h · 01h OPL (이름에 YM3812면 3812, 아니면 3526, 4MHz), 02h · 03h DAC 둘, 04h 읽기 = 명령 지움, 06h 읽기 = 명령
  - 인터럽트 = 4MHz / 512 = 7812.5Hz 주기 IRQ (HOLD, IM 1 / IM 2) — 음악 틱 (C00Ch를 세어 1Fh마다)과 DAC 출력. OPL 타이머 · 상태는 안 씀
  - 명령: 주 루프가 06h를 읽어 bit0이 1일 때만 받고 오른쪽으로 민다 → 68000이 (코드 << 1) | 1로 쓴다 (처음엔 코드 그대로 넣어 홀수 코드만 소리 났음)
  - DAC 둘 → VGM에 그냥 DAC가 없어 YM2612 DAC (2Bh = 80h, 2Ah = 둘의 평균, 바뀔 때만). 드럼 곡은 8초에 DAC 쓰기 1만~2만 개
- **8-8o. 알파 68k2 (Alpha 68k II · V) — ✅ v2.1.24 (6 / 6, 83곡 모두)** — `Audio/HootAlpha68k.cs`
  - 배치 (MAME alpha68k II sound_map · iomap): Z80 4MHz, ROM 0000h~7FFFh, RAM 8000h~87FFh (SP 87FFh), 뱅크 창 C000h~FFFFh (I/O 0Eh = n → 영역 10000h + n × 4000h, Alpha 68k V 판은 주 루프까지 뱅크 창에서 돎), I/O 00h 명령 읽기 · 쓰기 = 지움, 08h DAC, 0Ah · 0Bh YM2413 (3.58MHz), 0Ch · 0Dh YM2203 (3MHz)
  - hoot 목록은 code 파일을 두 번 (0 · 18000h) 적는다 = MAME ROM_LOAD 32KB + ROM_CONTINUE → 앞 반 · 뒤 반으로 나눔. pcm = 뱅크 영역 소리 ROM
  - 인터럽트 = 7614Hz 주기 **NMI** (0066h: II 판 = 바로 처리기, V 판 = JP 0100h → JP 처리기 — 다시 시작이 아님, 처음에 잘못 읽어 IRQ로 바꿨다가 되돌림). 처리기가 DAC 샘플을 내고 틱을 세어 8004h · 8003h를 세우면 DI인 주 루프가 RST 38h · RST 30h로 음악 틱
  - 명령: 주 루프가 00h를 두 번 읽어 같으면 받는다 (NMI · IRQ 없음 — 처음엔 명령 NMI로 해서 0066h가 틱으로 한 번만 돌고 조용했음)
  - 곡은 모두 YM2413만 (YM2203 · DAC는 목록 곡에서 안 씀 — 효과음 · 목소리일 듯). DAC는 VGM YM2612 DAC로 내도록 해 둠
- **8-8p. UPL robokid — ✅ v2.1.25 (5 / 5)** — `Audio/HootUpl.cs`
  - 배치 (MAME ninjakd2 · psychic5): Z80 5MHz, ROM ~BFFFh, RAM C000h~, 명령 E000h (폴링), I/O 00h · 01h YM2203 #1 · 80h · 81h YM2203 #2 (각 1.5MHz), YM2203 #1 타이머 = IRQ (A = 72 × (1024 − TA), B = 1152 × (256 − TB) 클럭). 다섯 게임이 같은 드라이버 (ROM 스캔: 포트 · E000h · 벡터 같음)
  - VGM 재생기에 듀얼 YM2203을 더함: 머리말 0x44 클럭 bit30 → `Ym2203Clock2`, 명령 A5h = 둘째 칩 (SN76489 · OKIM6295 둘과 같은 방식). 시험 = A5h로만 키온해서 소리
  - ninjakid2 (Ninja-kun 아수라)는 사운드 Z80이 MC-8123 암호 (rom key 파일) — 따로
- **테크모 16 (v2.1.26, 3 / 3)**: `HootOpmBoard.Tecmo16` — ROM ~EFFFh, RAM F000h~FBFFh (SP FC00h), OKI FC00h (1MHz), YM2151 FC04h (4MHz), 명령 FC08h (NMI), FC0Ch = 와치독. NMI 처리기가 명령을 거르는 값 (F5FEh = 곡 표 수 7Fh)은 RAM 시험 뒤 드라이버가 스스로 리셋 (FFh)을 한 번 처리한 다음에야 들어가서, 1초에 보내면 버려짐 → `Layout.BootSeconds` = 3초. 진단할 때 PC 세기를 곡 명령부터 하면 부팅 경로가 안 보인다 (`HOOT_PCR`은 부팅부터)
- **8-8q. 테크모 Ninja Gaiden — ✅ v2.1.27 (4 / 4)** — `Audio/HootGaiden.cs`
  - 배치 (MAME gaiden sound_map, ROM 스캔으로 넷 다 같음): Z80 4MHz, ROM ~DFFFh, RAM F000h~F7FFh (SP F800h), F800h OKIM6295 (1MHz), F810h · F811h YM2203 #1, F820h · F821h YM2203 #2 (각 4MHz), FC00h 와치독, FC20h 명령 (NMI — 처리기가 F000h~ 큐에 쌓음)
  - IRQ = YM2203 #1 타이머만. 처음엔 두 칩의 OR로 했다가 드라이버가 #2의 플래그를 안 지워 IRQ가 끝없이 → 스택이 FFxxh까지 내려가 PC가 85xxh로 (Round 4 · 5 곡이 중간에 멈춤)
  - SSG 레지스터 (00h~0Ch)는 바뀔 때만 VGM에 (틱마다 다시 써서 8초에 6만 개 넘음, 0Dh는 쓰면 엔벌로프가 다시 시작이라 늘)
  - VGM = 듀얼 YM2203 (v2.1.25) + OKIM6295
- **8-8r. 테크모 YM3812 + MSM5205 (rygar · gemini) — ✅ v2.1.28 (4 / 4)** — `Audio/HootTecmoAdpcm.cs`
  - 배치 (MAME tecmo rygar_sound_map · tecmo_sound_map, ROM 스캔으로 확인): Rygar = ROM ~3FFFh (파일 8KB), RAM 4000h (SP 4800h), YM3812 8000h, C000h 명령 읽기 · ADPCM 시작 쓰기, D000h 끝, E000h 볼륨, F000h NMI 확인. Silk Worm · Gemini Wing = ROM ~7FFFh, RAM 8000h (SP 8800h), YM3812 A000h, C000h / C400h / C800h / CC00h. Back Fire = Silk Worm 배치 + RAM 2000h~27FFh (부팅 때 ROM 0103h~의 루틴을 2000h~로 베껴 부름 — 처음엔 쓰기가 막혀 0028h에서 멈춤, hoot 형식이 같아 이름으로 고름)
  - Z80 · YM3812 4MHz, 명령 = NMI, YM3812 타이머 = IRQ
  - MSM5205 400kHz ÷ 48: 하드웨어가 시작 × 100h ~ (끝 + 1) × 100h 앞까지 ADPCM ROM 바이트를 위 니블 먼저 (MAME adpcm_int) → VGM OKIM6258 (4.2667MHz ÷ 512, 12비트), 바이트 니블 바꿔서. 부팅 때 드라이버가 조용한 샘플을 한 번 시작함 (starts 1 · 바이트 0은 이것)
- **8-8s. 캡콤 YM2203 × 2 (opn2 · rushcrsh · tigerroad) — ✅ v2.1.29 (12 / 12)** — `Audio/HootCapcomOpn.cs`
  - 배치 (MAME gng · 1943 · lwings · srumbler · tigeroad sound_map, ROM 스캔으로 확인): ROM ~7FFFh, RAM C000h~C7FFh (SP C800h), 명령 = 래치 읽기 (폴링, IM 1)
  - opn2 = 래치 C800h, YM2203 E000h · E002h, Z80 3MHz · YM 1.5MHz, IRQ 주기 240Hz (Section Z · Legendary Wings · Trojan · Avengers = lwings 222Hz — 이름으로 고름)
  - Avengers: 래치를 E006h (soundlatch2)에 썼다가 다시 읽어 C001h와 비교 → 쓴 값을 돌려주지 않으면 명령을 못 받아 모두 무음 (`Layout.Echo`)
  - rushcrsh (Speed Rumbler) = 래치 E000h, YM2203 8000h · A000h (4MHz), IRQ 240Hz. tigerroad (Tiger Road · F-1 Dream) = 같은 배치, Z80 · YM 3.579545MHz, IRQ = YM2203 #1 타이머. 샘플 CPU (MSM5205) 쪽 포트는 버림
  - 같은 값 다시 쓰기는 VGM에 안 넣음 (드라이버가 IRQ마다 SSG를 모두 다시 써 8초에 4만 5천 → 약 1천), 28h · 0Dh · 27h · A0h~AEh는 늘 넣음
  - 클럭 · IRQ 주기는 MAME 기억 — 귀로 템포 확인 필요
- **8-8t. 아타리 System 1 — ✅ v2.1.30 (4 / 4)** — `Audio/HootAtariSys1.cs`
  - 배치 (MAME atarisy1 sound_map, ROM 스캔으로 확인): 6502 1.79MHz (10진 모드 있음), RAM 0000h~0FFFh, VIA 1000h (TMS5220 — 없음, 읽기 0), YM2151 1800h (3.58MHz, 타이머 = IRQ), 1810h 명령 (메인이 쓰면 NMI) · 응답, 1820h 스위치, 1824h LED, POKEY 1870h (없음, 쓰기만 셈), ROM 4000h~
  - 1820h: bit0~2 동전 (높음 = 안 눌림), bit3 = 명령 있음, bit4 = 응답 안 읽힘 (늘 0 — NMI 처리기가 이게 1이면 기다림), **bit7 = 자가 시험 끔** — 0이면 Indiana Jones가 RAM 시험 + 대기 루프로 부팅이 1초를 넘겨 첫 명령이 큐 대신 자료 받기 길 (0213h = 0)로 빠져 모두 무음
  - YM2151 같은 값 다시 쓰기는 VGM에 안 넣음 (08h · 01h는 늘) — 8초에 3만 → 수백
  - v2.1.31 POKEY (`Chips/Pokey.cs`): 1.79MHz 사이클마다 돌림 (분주기 4, poly 4 · 5 · 9 · 17 LFSR, AUDCTL 64k / 15k · 1.79MHz · 16비트 연결 · 고역 필터, SKCTL 0 = 멈춤), 출력 = 샘플 동안 평균. 다시 채움 = AUDF + 1 / + 4 (1.79MHz) / 16비트 + 7. 소리 레지스터 0~9 · Fh만 VGM에 (같은 값 다시 쓰기 버림, STIMER는 늘), RANDOM (187Ah) 읽기는 LFSR — 효과음 · 칩 시험 49곡이 소리를 냄
  - 남은 것: TMS5220 (음성 96곡, VIA 6522 뒤) — VGM에 TMS5220 명령이 없어 새 칩 + 이 프로그램 안 명령이 필요
- **8-8u. 6809 CPU + 데이터 이스트 6809 (brkthru · exprraid) — ✅ v2.1.32 (3 / 3)** — `Audio/Cpu/Cpu6809.cs`, `Audio/HootDeco6809.cs`
  - 6809: 페이지 1 · 2 (10h) · 3 (11h) 전부 (6309 확장 없음), 색인 포스트바이트 전부 (5비트 · 8 · 16 · A/B/D,R · 자동 증감 · PC 기준 · [간접]), NMI · FIRQ · IRQ · SWI1~3 · CWAI · SYNC, 사이클 = 모토로라 표 근사. 합성 시험: 합 루프 · MUL · DAA · ,X+ 베끼기 · JSR · IRQ/RTI
  - 배치 (MAME brkthru · exprraid sound_map, ROM 스캔으로 확인): 6809 1.5MHz, RAM 0000h~1FFFh, ROM 8000h~, 래치 = NMI, YM3526 타이머 = IRQ. brkthru (Break Thru · Darwin 4078) = YM3526 2000h (3MHz) · 래치 4000h · YM2203 6000h, exprraid = YM2203 2000h · YM3526 4000h (3.58MHz) · 래치 6000h
  - 음악은 YM3526만 (ROM에 YM2203 쓰기가 두 곳뿐)
- **8-8v. 남코 System 1 — ✅ v2.1.33 (22 / 22, FM 710 / 818곡)** — `Audio/HootNamcoSys1.cs`
  - 배치 (MAME namcos1 + 블레이저 · Galaga '88 · Shadowland 디스어셈블): 6809 1.536MHz, 0000h~3FFFh 뱅크 = 사운드 ROM (s0 + s1) 16KB 단위, C000h · C001h에 쓴 값의 bit4~6 (ROM의 뱅크 자가 검사: 뱅크 n의 3FFFh = n × 10h), C000h~FFFFh = s0 첫 16KB, YM2151 4000h, CUS30 5000h~53FFh (+ 거울), 공유 RAM 7000h~77FFh, RAM 8000h~9FFFh, D001h 와치독, E000h IRQ 확인
  - IRQ = 화면 60Hz (E000h까지 걸려 있음), **FIRQ = YM2151 타이머** (FM 드라이버가 FIRQ에서 도는 판: 블레이저 · Pac-Mania · World Stadium · Mappy Maze · Blast Off — 처리기 첫 줄이 14h ← 15h)
  - 부팅 맞춤: 5000h = A6h (5001h = A6h면 자가 시험), 옛 판 (Shadowland · Beraboh Man · Mappy Maze · Blast Off)은 7000h = A6h 다음 7001h = 0
  - 곡 요청 (대부분): 공유 RAM 7100h + 2 × 묶음 = 곡 번호, 다음 바이트 = 명령 (bit5~6 → 시작, 드라이버가 80h로). hoot 코드 = 묶음 << 8 | 곡 (묶음 0 = 음악, 1~ = 효과음 — 묶음 0만 넣었을 땐 549곡). 블레이저만 7100h 한 바이트 (1~84h, 받으면 F0h) + 5240h + 슬롯 = CUS30 효과음 (ROM에 LDB $7100 … CMPB #$85로 고름)
  - v2.1.34 CUS30 (`Chips/NamcoCus30.cs`, MAME namco_audio namcos1 모드): 파형 RAM 000h~0FFh (4비트 둘씩 위 먼저, 32칸 × 16), 레지스터 100h + 목소리 × 8 (+0 왼쪽 음량, +1 파형 · 주파수 위, +2 · +3 주파수, +4 오른쪽 음량 · bit7 = 다음 목소리 노이즈), 음높이 = 주파수 × 24kHz / 2^20, 노이즈 = 17비트 LFSR (주파수 아래 바이트 × 187.5Hz). VGM 안 명령 D8h aa bb dd (NSF의 D7h처럼 렌더가 `VgmSong.Cus30Clock`을 세움 — VGM 파일로 내보내면 다른 플레이어에선 그 파트 없음). 바뀐 쓰기만 기록
  - 코드 1xxh: 게임마다 FM 묶음 1 (Shadowland · Galaga '88 · Rompers …) 또는 CUS30 효과음 슬롯 5240h + n (Blazer · World Stadium · Mappy Maze · Blast Off · Credit 하나뿐인 게임) — `Start`가 FM 묶음으로 1.5초 돌려 보고 소리 (키온 · CUS30 음량)가 없으면 다시 부팅해 슬롯으로
- **8-8w. 남코 매피 계열 (wsg6809) — ✅ v2.1.35 (11 / 11)** — `Audio/HootNamcoWsg6809.cs`
  - 기계 (MAME mappy · gaplus · toypop 사운드 CPU + 매피 디스어셈블): 6809 1.536MHz, 0000h~03FFh = 15XX와 나누는 RAM (00h~3Fh = 레지스터), 래치 2000h~, ROM E000h~ (Super Pac-Man · Pac & Pal은 F000h 4KB). 요청 = 0040h + 소리 번호에 1
  - 15XX = `NamcoCus30(is15xx)`: 목소리 × 8바이트 (+3 음량, +4 · +5 · +6 주파수, +6 bit4~6 파형), 파형 PROM (rom pcm 256바이트, 아래 4비트, VGM D8h 200h~로), 클럭 24kHz, 모노
  - 메인 CPU 몫 흉내 (게임마다, hoot seq_type): MOTO (Grobda · Motos) = 0040h "CK" → 사운드 CPU가 0042h "OK" → 0040h "GO", GAPL (Gaplus) = 0040h 11h, 0041h에 0 아닌 값을 쓰면 0040h · 0041h 지움 (Phozon · Pac & Pal · Super Pac-Man), SUPE (Super Pac-Man) = IRQ 벡터가 리셋이라 IRQ 대신 00FBh를 화면마다 올림
  - IRQ = 화면 60Hz, 처음부터 켜짐 · 받으면 내려감 (Toy Pop은 처리기가 확인을 안 써 끝없이 걸렸음), irq_enable_addr 옵션이 있으면 화면마다 다시 켬 (메인이 켜는 자리), 없으면 2001h · 4000h 쓰기가 켬 (Libble Rabble · Toy Pop = 4000h)
- **8-8x. 6801 계열 CPU + 남코 System 86 — ✅ v2.1.36 (5 / 5, 71곡)** — `Audio/Cpu/Cpu6801.cs`, `Audio/HootNamcoSys86.cs`
  - CPU: 6800 + 6801 (LSRD · ASLD · PSHX · PULX · ABX · MUL · LDD · STD · ADDD · SUBD) + 6301 (XGDX · SLP · AIM · OIM · EIM · TIM), 내부 레지스터 00h~1Fh (포트 1~4 방향 · 자료 → 버스 PortRead/PortWrite, TCSR · FRC · OCR, OCF · TOF 인터럽트), 벡터 FFFEh~FFEEh. 합성 시험: MUL · PSHX/PULX · OIM · JSR, OCF 65536 E 사이클
  - System 86 사운드 = MCU (HD63701, E 1.536MHz): 내부 ROM cus60 (F000h~, 남코 MCU 공용 OS — [8000h] = A6h면 외부 ROM 진입점 [8001h], 벡터는 [00AEh] 표로 넘김), 외부 ROM 4000h~BFFFh, CUS30 1000h~13FFh, RAM 1400h~1FFFh, YM2151 = 옵션 opmaddr (없으면 ROM의 STA 확장 쓰기 짝으로 찾음 — Genpei 2800h). IRQ = 화면, OCF = 작업 전환 (OCR = 0100h)
  - 요청: 1380h에 곡 번호 (받으면 FFh). Return of Ishtar는 hoot가 롬을 0000h에도 올림 → 2000h~3FFFh를 롬으로 (곡 6개가 그 자리 자료를 읽음)
  - 남은 것: 63701X 음성 (rom pcm, Genpei · Rolling Thunder · Wonder Momo의 북 · 목소리)
- **8-8y. 남코 Pac-Land 계열 (wsg63701) — ✅ v2.1.37 (6 / 6, 157곡)** — `HootNamcoSys86` (`Slots`)
  - 같은 MCU · OS (cus60 / Sky Kid = cus63), 외부 ROM 8000h~, RAM C000h~C7FFh, YM2151 없음 (Hopping Mappy만 System 86 보드 — YM2151 2000h를 색인으로 써서 늘 2000h에 둠, 다른 게임은 2000h에 와치독만)
  - 요청 = 슬롯: OS의 기준 [00BDh] (= 1285h) + 코드에 1 (슬롯 목록 = [00AEh]+46h 표, 종류 = +42h 표 — System 1의 5240h 방식과 같음). [BD+41h] ≠ 0이면 데모 목록 (동전 소리만): Baraduke는 [BD+41h] = ~[118Ch] & 1을 화면마다 다시 세워서 118Ch bit0 (메인 CPU의 "게임 중")을 세움
  - CPU: HD6301 문서 밖 12h · 13h (ASX1 · ASX2: X += [S+1]) — OS가 PSHA 다음 표 찾기에 씀, 없으면 TRAP으로 무너짐
- **8-8z. 아이렘 M62 / M52 — ✅ v2.1.38 (15 / 15, 137 / 145)** — `Audio/HootIremM62.cs`
  - MAME irem_audio: M6803 (3.58MHz ÷ 4), AY × 2 (0.89MHz)는 포트로 — 포트 1 = 자료, 포트 2 bit0 1→0 = 스트로브, bit2 = 주소/자료, bit3 · bit4 = AY #1 · #2. 명령 = AY #1 포트 A (레지스터 14) 읽기, 메인이 쓰면 IRQ, 확인 = M62 0800h (거울) · M52 1000h~ · 10-Yard 2000h
  - **NMI = MSM5205 VCK** (AY #1 포트 B bit2~3: S96 4kHz · S48 8kHz · S64 6kHz · 슬레이브 = 없음): 드라이버가 AY 쓰기 박자를 NMI로 맞춤 (없으면 <$BD를 기다리며 멈춤). 첫 NMI는 한 주기 뒤 (리셋 직후 걸면 스택 전이라 무너짐)
  - MSM5205 #1 (자료 = M62 0801h / M52 홀수 0000h~, 리셋 = 포트 B bit0): VCK마다 받은 니블 → VGM OKIM6258 (클럭 = 속도 × 1024, ÷1024, 니블 둘 = 한 바이트) — Moon Patrol 효과음 · Traverse USA Honk
  - VGM 듀얼 AY: `VgmSong.AyClock2` (74h bit30), 명령 A0h aa bit7 → 둘째 `PsgEmulator`
- **8-9a. 코나미 Z80 + AY × 2 — ✅ v2.1.39 (10 / 10, 75 / 116)** — `Audio/HootKonamiAy.cs`
  - MAME galaxian konami_sound · timeplt_audio: Z80 · AY 1.79MHz, 명령 = AY #1 포트 A, 포트 B = 코나미 타이머 표 [(사이클 ÷ 512) mod 10], 메인이 IRQ (hold)
  - scramble: RAM 8000h~ (쓰기 9000h~ = 필터), I/O bit6/bit7 = AY #1 주소/자료, bit4/bit5 = AY #2 (처음엔 반대로 넣어 명령을 못 읽었음). timeplt: 메모리 4000h~7000h, RAM 3000h — Jungler는 locomotn 배치 (RAM 2000h, 3000h = 필터: ROM이 가리키는 RAM 쪽으로 고름)
  - 무음 41: Scramble · Amidar · Strategy X · Turtles · Jungler의 "ch2 · ch3" 파트와 몇 BGM — 명령은 받고 빈 슬롯에 넣지만 AY 쓰기가 없음 (앞 파트와 함께여야 하는 듯, 먼저 보내 본 실험은 결론 없음)
  - hoot 롬 이름 불일치 (amidar.5c ↔ zip s1.5c, 11-7a.bin ↔ s1.7a): `FindFile`이 못 찾으면 기판 위치 코드 (숫자 + 글자 2~3자)가 하나로 맞는 파일
- **8-9b. 타이토 SJ — ✅ v2.1.40 (12 / 12, 285곡)** — `Audio/HootTaitoSj.cs`
  - MAME taitosj + Elevator Action 디스어셈블: Z80 3MHz, ROM ~3FFFh, RAM 4000h~43FFh, AY × 3 (1.5MHz) 4800h · 4802h · 4804h (LD (nn),HL = 주소 + 자료 한 번에), 명령 5000h = NMI, 5001h 읽기 = 깃발 (bit3 = 명령 있음 — 많은 판이 이걸 보고 받음, 5001h 쓰기로 지움), IRQ 주기 36.6Hz, E000h 진단 ROM = 없음
  - DAC = AY #1 포트 A (볼륨 = 포트 B 반전) → VGM YM2612 DAC (Bio Attack 등)
  - VGM 셋째 AY: `VgmSong.AyClock3` + 이 프로그램 안 명령 D9h rr vv 00 (VGM 파일 밖에선 그 칩 없음)
- **8-9c. 남코 System 2 — 일부 v2.1.41 (FM 344 / 870곡)** — `Audio/HootNamcoSys2.cs`, `Audio/Chips/NamcoC140.cs`
  - 기계 (MAME namcos2 + Metal Hawk · Burning Force 디스어셈블): 6809 2.048MHz, 뱅크 0000h~ = ROM n × 4000h (C000h · C001h 값 >> 4, 롬보다 크면 감쌈 — MAME식 C000h/10000h 어긋남은 모두 무음이 되어 버림), YM2151 4000h, C140 5000h~ (200h 거울), 공유 RAM 7000h, RAM 8000h, ROM 첫 16KB = C000h
  - FIRQ = C140 타이머 (1FEh bit0, 주기 1F8h × 2 / 21.3kHz, 1FAh 확인), IRQ 120Hz (처리기는 RTI만). 부팅 맞춤 703Ah = A6h · 703Bh = 0, 뱅크 8 "KOBA"/"KOMO" 확인 실패 (77FEh = FFh)면 메인이 77FDh에 A6h → 6Ah로 답함 (Burning Force · Marvel Land · Golly Ghost · Bubble Trouble)
  - 요청: 옵션 codeaddr (7100h · 7110h) + 2 × 묶음 = 곡, 다음 = 명령 40h (System 1과 같음, ack = (cmd & 3Fh) | 80h)
  - C140 칩 (MAME c140 고전 구현): 목소리 24, 모드 bit7 키온 · bit4 반복 · bit3 압축 ((s>>3)<<(s&7) ± 표), 선형 = 8비트 << 4, System 2 주소 ((bank<<16 + a) & 200000h) >> 2 | & 7FFFFh, VGM A8h · 96h (형식) · D4h · 블록 8Dh. 합성 시험은 통과
  - v2.1.42: **C140 효과음 · 음성은 따로 묶음 7200h~720Fh** (FIRQ의 D7F9h가 훑음 — FM 7100h와 같은 (곡, 명령 40h) 꼴, C140 채널 키온은 상태 6,Y = 40h · 8,Y = 0일 때 D9EAh → DC11h). hoot 코드에 구분이 없어 FM으로 1.5초 돌려 보고 소리가 없으면 다시 부팅해 7200h로 (`Start`) → 무음 526 → 43
  - C140 출력 = 8 × 합 (MAME 고전 c140), 그래도 FM보다 작을 수 있음 — 귀로 확인
  - 남은 것: Four Trax 전부 (hoot 옵션 foutrax — 요청 방식 다른 듯), Final Lap 9 · Rolling Thunder 2 4
- **8-9d. 코나미 K053260 — ✅ v2.1.43 (11 / 11, 606 / 616)** — `Audio/HootKonami53260.cs`, `Audio/Chips/K053260.cs`
  - 배치는 hoot 옵션 (ram_addr · ram_size · opm_addr · pcm_addr · opm_mirror · bank_addr), Z80 · YM2151 · K053260 3.58MHz
  - 명령 = K053260 포트 0 · 1 (pcm_addr + 0 · 1 읽기, 코드 위 바이트 = 포트 1) + IRQ (hold). 박자 = YM2151 타이머 상태 폴링 또는 NMI: K053260이 FC00h면 FA00h (FA00h면 FC00h)에 쓰면 무장 → SH1 끝 (64클럭 뒤) NMI 한 번 (MAME z80_arm_nmi_w, 처리기가 다시 무장) — Vendetta · Escape Kids · Punk Shot · Simpsons · Thunder Cross II
  - Parodius · Vendetta: 부팅 때 K053260 ROM 읽기 포트 (2Eh, 목소리 0 시작부터 하나씩)로 PCM 롬 전체 검사 → 부팅을 IRQ가 켜질 때까지 (최대 8초) 돌림. Thunder Cross II: opm_mirror 0011h (YM2151 F810h · F811h)
  - K053260 칩 (MAME): 4목소리, 클럭/64마다 카운터 += 64 · 1000h 넘으면 − 1000h + 피치, 8비트 부호 PCM 또는 KADPCM (아래 니블 먼저, 표 0 1 2 4 8 16 32 64 −128 −64 …), 반복, 팬 3비트 (cos/sin 근사), 2Fh bit1 = 소리 켬
- **8-9e. 코나미 K054539 (Z80 판) — ✅ v2.1.44 (10 / 10, 266 / 267)** — `Audio/HootKonami54539.cs`, `Audio/Chips/K054539.cs`
  - MAME xexex · xmen · mystwarr: Z80 8MHz, ROM 0000h~7FFFh, 뱅크 8000h~BFFFh (F800h 아래 4비트 × 16KB), RAM C000h~DFFFh, K054539 #1 E000h~E22Fh · #2 E400h~E62Fh (사이는 RAM), YM2151 E800h (EC00h 거울), K054321 F000h~F003h (F002h = 명령, F003h = 음량)
  - v2.1.53 lethal (MAME lethal · gijoe 사운드 맵): Z80 8MHz, 0000h~EFFFh ROM, F000h~F7FFh RAM, F800h~FA2Fh K054539 (타이머 = NMI), FC02h = 명령 (IRQ hold)
  - IRQ = 명령 (K054321 — 메인이 쓰면, hold; Xexex는 EI … DI 창에서만 받고 박자는 YM2151 타이머 B 상태를 폴링) 또는 YM2151 타이머 (Bucky · Moo Mesa · X-Men), NMI = K054539 #1 타이머 (227h: 38 × (255 − 값) / 18.432MHz마다 바뀜, 22Fh bit5 켬 — 054539x2 판)
  - K054539 칩 (MAME): 채널 8, 피치 24비트 16.16 걸음, 8비트 (끝 80h) · 16비트 (끝 8000h) · 4비트 DPCM (끝 88h, 표 0 1 4 9 16 25 36 49 −64 …), 반복 (200h+ch×2 +1 bit0), 역재생 (+0 bit5), 감쇠 −36dB/40h, 팬 √, 22Ch = 재생 비트, 22Dh = ROM 읽기 포트, 22Fh bit0 = 켬, 48kHz. 잔향 없음. 같은 값 다시 쓰기 버림
- **8-9g. 코나미 System GX — ✅ v2.1.47 (17 / 17, 489곡)** — `Audio/HootKonamiGx.cs` (스크래치 68000 디스어셈블러로 확인)
  - 68000 8MHz, 사운드 롬 두 파일 바이트 엇갈림 (짝수 = 첫 파일 → SSP 00103E00h · PC 1400h), RAM 100000h~10FFFFh
  - **K054539 둘 = 200000h~2004FFh** (레지스터 = (주소 − 200000h) ÷ 2, 짝수 바이트 = #1 · 홀수 = #2 — 처음 MAME 새 맵을 기억해 180000h로 넣어 칩 쓰기가 하나도 안 보였음), TMS57002 = 300000h · 500000h (없음, 상태 500001h = 07h)
  - K056800 400000h~: 사운드 쪽 읽기 400011h~17h (오프셋 8~11) = 메인 레지스터 0~3, IRQ 1 처리기가 네 바이트를 큐 (103C80h~)에. 레지스터 0 = 소리 번호, 1 = 묶음 (아래 3비트) → hoot 코드 = 묶음 << 8 | 번호
  - IRQ 2 = K054539 #1 타이머 (227h = 6Dh, 22Fh = 21h → 올라가는 끝마다), 처리기가 틱을 셈 (2틱마다 음악 한 걸음)
- **8-9f. 세가 System 18 — ✅ v2.1.45 (6 / 6, 246 / 251)** — `Audio/HootSegaSystem18.cs`, `Audio/Chips/Rf5c68.cs`
  - MAME segas18: Z80 8MHz, ROM 0~9FFFh, 뱅크 A000h~BFFFh = PCM 롬 8KB 단위 (포트 A0h bit6~7 = 롬 번호, 아래 6비트 = 뱅크 — hoot pcm 파일 차례대로), RF5C68 레지스터 C000h~ · 메모리 창 D000h~DFFFh (뱅크 = 레지스터 7), RAM E000h~, YM3438 #1 · #2 = 포트 80h · 90h (8MHz), 명령 = 포트 C0h + NMI
  - RF5C68 (MAME): 8채널, 부호-크기 8비트, FFh = 반복 표시, 걸음 11비트 소수, 팬 아래 니블 = 왼쪽, 클럭 10MHz ÷ 384. VGM: 요청 때 RAM 그림을 블록 C0h로, 그 뒤 메모리 쓰기는 C1h (바뀐 바이트만)
  - VGM 둘째 YM2612 (`Ym2612Clock2`, A2h · A3h). Shadow Dancer의 xml 이름 "mpr-12715.b4b4" → `FindFile` 앞부분 맞춤
  - v2.1.46 System 32 (MAME segas32): Z80 · YM3438 8.05MHz, RF5C68 12.5MHz, 명령 = 공유 RAM E000h~E008h 큐 (빈 칸 80h 또는 00h — 판마다, 드라이버가 한 틱에 하나씩 밀어냄), 박자 = YM 타이머 A 폴링 (인터럽트 안 씀), 뱅크 = 포트 A0h (아래 6비트) · B0h (bit2 → 6, bit0~1 → 7~8) → 사운드 영역 100000h + 뱅크 × 2000h (100000h~ = 코드 롬 거울, 200000h + hoot 오프셋 = PCM 롬, 1MB 칸 거울)
- **8-9h. 비디오시스템 · 사이쿄 Z80 + YM2610 — ✅ v2.1.49 (9 / 9, 169곡)** — `Audio/HootYm2610Board.cs`
  - v2.1.65 welltris (MAME welltris: YM 08h, 뱅크 00h — ROM 처음부터, 명령 10h, RAM 7800h) · fromanc2 (MAME fromanc2: Z80 8MHz, ROM ~DFFFh, RAM E000h~FFFFh, 명령 00h, YM 08h, rom adpcm 하나를 ADPCM-A · B가 같이). f1gp는 아직 (f1gp 11곡 중 6 무음, f1gp2는 IRQ가 쉬지 않음 — 타이머 A 확인 필요)
  - 같은 드라이버 계열 (NMI 처리기가 래치를 7801h 링에, IRQ = YM2610 타이머), 포트만 다름: turbofrc = YM 18h · 래치 14h · 뱅크 00h (값 & 3, **영역 10000h부터** — 처음 0부터로 해 Spinal Breakers · Power Spikes 곡 절반이 무음), aerofgt = YM 00h · 뱅크 04h · 래치 0Ch, gunbird = YM 04h · 뱅크 00h ((값 >> 4) & 3, 창은 8200h · 뱅크의 200h부터) · 래치 08h · RAM 8000h
- **8-9i. 코나미 Z80 + YM2151 + K007232 — ✅ v2.1.50 (6 / 6, 84 / 89곡)** — `Audio/HootKonamiK007232.cs`, 새 칩 `Audio/Chips/K007232.cs`
  - MAME thunderx scontra_sound_map: Z80 3.58MHz, RAM 8000h, A000h 래치 (IRQ hold), B000h~B00Dh K007232 (12 = 바깥 포트 → 음량 위 니블 채널 0 · 아래 채널 1), C000h · C001h YM2151 (타이머 폴링), F000h 뱅크 (채널마다 2비트, 128KB 단위)
  - K007232 (MAME 옛 구현): 2채널, 피치 9비트 → 걸음 32 / (512 − f) (클럭 ÷ 128), 표본 bit7 = 끝, reg 13 = 반복. 음량 · 뱅크는 보드 바깥이라 가짜 레지스터 10h~15h
  - Block Hole은 E00Ch에 쓰지만 MAME에도 K007232가 없음 → YM2151만
  - v2.1.56 battlantis (MAME battlnts): K007232 없음, A000h · C000h YM3812 × 2 3.58MHz (박자 = #1 상태 폴링), E000h 명령. VGM 재생기에 둘째 YM3812가 없어 YMF262 (14.32MHz, NEW = 1)로 옮김 — #2의 리듬 (BDh)은 버림
  - v2.1.52 twin16 (MAME twin16): scontra 배치 + RAM ~8FFFh, 9000h bit1 = uPD7759 /RESET, D000h = 번호, E000h bit0 = START, F000h 읽기 = 쉬는 중 (1). uPD7759 마스터 모드 (MAME): 시작 때 번호 = 데이터 포트, ROM[0] = 마지막 번호, ROM[5 + 2n] · [6 + 2n] = 주소 (× 512 · × 2), 빈 바이트 뒤 블록, C0h 되풀이 = 자리로 돌아감. 음악은 uPD를 안 씀 (목소리 효과음)
  - v2.1.51 배치 표 (`Layouts`): salamander (MAME nemesis salamand — RAM 8000h~8FFFh, E000h 읽기 = VLM5030 바쁨 → 0을 돌려줘야 부팅 · D000h · F000h VLM 빼고, 뱅크 없음; K007232는 효과음 채널 8 · 9만 — 음악은 FM만), hcastle (9800h SCC 3.58 / 2MHz → VGM D2h, A000h YM3812 — 타이머 IRQ = NMI, C000h 뱅크, D000h 명령), crimfght · aliens (A000h YM2151, C000h 명령, E000h K007232, 음량 아래 니블 = 채널 0, 뱅크 = YM2151 1Bh CT 핀 bit7 · bit6)
- **8-9j. 코나미 Z80 + YM2203 — ✅ v2.1.55 (2 / 2, 40곡)** — `Audio/HootKonamiIronHorse.cs`
  - MAME ironhors · scotrsht: Z80 3.072MHz, ROM ~3FFFh, RAM 4000h, 8000h 명령 (IRQ hold), I/O 00h · 01h YM2203 3.072MHz. 박자 = 본 고리가 YM2203 상태 bit1 (타이머 B)을 폴링
- **8-9k. SNK Z80 + OPL × 2 — ✅ v2.1.57 (8 / 8, 235 / 312곡)** — `Audio/HootSnkOpl.cs`
  - MAME snk.cpp YM3526_YM3526 · YM3526_Y8950 사운드 맵: Z80 4MHz, ROM ~BFFFh, RAM C000h, E000h 명령, E800h · EC00h YM3526 #1, F000h · F400h YM #2, F800h 상태 (bit0 · 1 = YM IRQ, bit2 바쁨, bit3 명령 IRQ, 쓰기 bit4~7 = 0이면 지움), IRQ 줄 = 상태 & 0Bh (레벨)
  - 드라이버는 켤 때 받는 설정 명령 0Dh (00h~0Fh: bit0 켬 · bit1 끔, bit2 음악, bit3 효과음) 전에는 곡 명령을 버림 (C100h bit2 · 3) → 부팅 뒤 0Dh를 먼저. 박자 = YM #1 타이머 2 (4h bit5 = 가림을 곡 시작 때 풂)
  - v2.1.58 fitegolf (MAME YM3812_sound_map): 같은 배치에 YM #2 없음, YM3812 4MHz → VGM YM3812 그대로 (01h 파형 허락 남김)
  - OPL 둘 → YMF262 (16MHz) 뱅크 0 · 1 (리듬 쓰는 칩이 뱅크 0), 파형 0, C0h 왼 · 오
  - v2.1.59 Y8950 ADPCM (MAME ymdeltat): 07h 제어 (bit7 시작 · bit4 되풀이 · bit0 리셋), 09h~0Ch 시작 · 끝 × 32바이트, 10h · 11h 델타-N (속도 = 4MHz ÷ 72 × N ÷ 65536), 12h 음량 → 칩 `Y8950Adpcm`, 이 프로그램 안 명령 DCh rr vv 00, ROM = rom pcm. Victory Road 목소리 D2h~DBh는 아직 무음 (리셋 줄 뒤 항목 — 앞 명령이 필요할 수 있음)
- **8-9l. 타이토 Bubble Bobble — ✅ v2.1.61 (2 / 2, 26 / 28곡)** — `Audio/HootTaitoBubble.cs`
  - MAME bublbobl sound_map: Z80 3MHz, RAM 8000h~8FFFh, 9000h YM2203 · A000h YM3526 (둘 다 3MHz, 타이머 = IRQ), B000h 명령 (대기 → NMI, B001h 켬 · B002h 끔). Tokio는 hoot가 고친 ROM이라 같은 배치 (YM3526 없음, 9800h 읽기 = 응답 래치 상태 → 0)
  - v2.1.70 type tokio (MAME tokio_sound_map, 고치지 않은 ROM): 9000h 명령 (쓰기 = 답), 9800h 답 상태 (0), A000h NMI 끔 · A800h 켬, B000h · B001h YM2203. Bubble Bobble 시제품 (bublboblp) 41곡 중 40
  - 부팅 때 YM2203 SSG 7h에 3Fh를 써서 되읽음 (9001h) — 다르면 RST 0으로 다시 부팅. 소리 켬 = 명령 EFh (8FAAh 깃발, EEh = 끔) — 부팅 뒤 먼저 보냄
- **8-9m. 세이부 사운드 시스템 — ✅ v2.1.62 (4 / 4, 61 / 68곡)** — `Audio/HootSeibu.cs`
  - MAME seibusound.cpp: Z80 3.58MHz, ROM 0000h~7FFFh (hoot ROM은 SEI80BU 암호를 푼 것) + 8000h~FFFFh = 뒤 32KB, RAM 2000h~27FFh, 4008h · 4009h YM3812, 4010h · 4011h 명령 낱말, 4012h 답 대기 (0), 6000h OKIM6295 1MHz 핀7 높음
  - 인터럽트 IM 0: YM3812 IRQ = RST 10h, 명령 = RST 18h (4003h = 받음). 명령 낱말 4011h = 동작 (80h 곡 시작 · 81h 멈춤 · 84h · 90h 리셋 …), 4010h = 번호 (0이면 버림) — hoot 코드는 번호
  - v2.1.63 raiden2 (MAME raiden2): 4008h · 4009h = YM2151 3.58MHz (상태는 4009h로 읽음, 타이머 IRQ = RST 10h), 6000h · 6002h = OKIM6295 × 2 (1.023MHz 핀7 높음, ROM = pcm 자리 0 · 나머지)
  - YM3812 IRQ 받기: 드라이버가 4h에 42h를 써서 (T1 가림 + 깃발 지움) IRQ를 내림 — MAME fmopl처럼 4h bit6 · 5 = 그 깃발 지움 + 남은 게 다 가려지면 IRQ 내림 (bit7 리셋만 따르면 IRQ가 쉬지 않음)
- **8-9n. 윤성 Z80 + YM3812 + OKIM6295 — ✅ v2.1.64 (6 / 6, 64곡)** — `Audio/HootYunsung.cs`
  - MAME nmg5.cpp: Z80 4MHz, ROM ~DFFFh, RAM E000h (pclubys 배치는 F800h~FFFFh, 스택 0000h → FFFFh), I/O 00h OKI 뱅크 · 10h · 11h YM3812 · 18h 명령 (NMI) · 1Ch OKIM6295 1MHz. IRQ = YM3812 (fmopl 깃발 지움)
- **8-9o. 남코 갤러그 계열 (wsgz80) — ✅ v2.1.71 (4 / 4, 71곡)** — `Audio/HootNamcoWsgZ80.cs`
  - MAME galaga · bosco · digdug · xevious 셋째 Z80: 3.072MHz, ROM 0000h~3FFFh, WSG 6800h~681Fh (팩맨 배치 니블), 6822h = NMI 끔 · 켬 (사운드 CPU가 부팅 때 끄고 메인이 켬 → 흉내에선 늘 켬), NMI = 줄 64 · 192 (약 121Hz). 나머지는 같이 쓰는 RAM
  - 요청 = seq_addr (bosco 8A08h · galaga 9AA0h · digdug 9A80h · xevious A000h) + 소리 번호에 1. 파형 PROM = 첫 rom pcm. WSG 목소리 3개 → 15XX 목소리 0~2 (클럭 96kHz, 주파수 공식 같음), VGM 안 명령 D8h
- 다음: 타이토 F3 (ES5505 + MC68681, 36항목), 아이렘 M92 (V35 + GA20), 코나미 K007232 보드 (매피 계열, 6809 + 남코 WSG 15xx) · system86 (HD63701)
- 그 다음 (8-8v): Z80 + YM2151 + OKIM6295 작은 보드 (tecmo16 · raizing mahou · bgaregga · banpresto dbz · dooyong …) — MAME 배치를 하나씩 확인해 `HootOpmBoard.Layout`에, atari system1 (6502), 그 뒤 새 칩
  - 남은 것 (8-8a): "소리 남" 기준이 처음 6초에 키온 하나라 몇 항목은 ADPCM 하나뿐 (driftout · liquidk · megablst 등 첫 곡이 짧은 효과음일 수 있음) — 귀로 확인, bshark (code0 · code1 둘), taito z 계열 다른 보드

##### 남은 문제 (단계와 따로)
- PC-98 FM 무음 (300 zip 표본): vector-not-hooked 25 (98stdium · g3: 0으로 찬 메모리로 뛰어감), writes-no-keyon 24 (FUGA fgplay_h · MAKO · ARTDI_98이 hoot 인터럽트를 끔), unknown-op 9 (386 접두어 66h · 65h), no-chip-writes 8, koroshi 같은 이름 불일치 (xml = file01.MUS, zip = 일본어 원래 이름)
- PC-98 MIDI 무음 (드라이버별): DOFMDX98 50 · FUGA 50 · ARTDI 32 · FMX 16 · MINT/NLP 16 · MFD 12 · valky 11, RS-MIDI (내장 8251) 없음
- PC/AT: 무음 6 (rakuen · kurodan · eshoutei · darksun · globaleffect · nestory2), SB16 PCM (DSP DMA) 없음, Game Blaster 8 · Tandy 4는 v2.1.72 (Tandy는 BIOS 모델 바이트 FFh · F000:C000 = 21h를 보는 드라이버가 있음), CPU 기준 클럭 (1.193MHz × clockmul로 추정) 확인
- 공통: 이동(seek) = 기계를 처음부터 그만큼 돌림 (오디오 스레드에서 기다림) → 상태 저장 · 되돌리기, 곡 길이 3분 고정 → 끝 · 되풀이 찾기, 86 PCM · OPNA ADPCM, fm_mix · ssg_mix 옵션, 트리 장비 이름 정리 (PC-98 / PC-9801 …), zip은 있지만 .kss가 없는 KSS 71항목을 트리에서 미리 빨강으로

---

## 5. modizer-plan.md

### modizer 형식 대조 · 재생 추가 계획 (2026-11-22, v2.3.39 기준)

> 전체 순서 (hoot 재생 계획과 합친 것)는 [`total-plan.md`](legacy.md) (2026-12-02).

- 참고 소스: `_incoming/modizer-master` (iOS 재생기, C / C++ 라이브러리 약 40개를 묶음). 확장자 표 = `src/ModizerConstants.h`의 `SUPPORTED_FILETYPE_*`.
- 우리 원칙: **외부 패키지 · 네이티브 라이브러리 없이 C#으로 옮긴다** (README). 그래서 modizer 라이브러리는 "그대로 붙이기"가 아니라 **옮겨 쓸 참고 코드**. 품을 가르는 것은 줄 수보다 "필요한 CPU · 칩이 이미 있느냐"다.
- 우리에게 이미 있는 것: CPU = Z80 · 6502 · 6801 · 6809 · LR35902 · M68000 · SPC700 · x86(386 리얼 모드). 칩 = OPL2/3(Nuked) · OPN/OPNA/OPNB/OPN2 · OPM · OPLL · PSG(AY) · SCC · SN76489 · SAA1099 · POKEY · NES APU + 확장 · GB APU · HuC6280 · S-DSP · OKI 6295/6258 · uPD7759 · QSound(HLE) · SegaPCM · RF5C68 · K007232 · K053260 · K054539 · C140 · CUS30/15XX · ES5505 · Y8950 ADPCM.

---

#### 1. modizer가 재생하는 형식 (재생 엔진별)

| 묶음 | 엔진 (libs/) | 기종 · 칩 | 확장자 | 소스 크기 |
|---|---|---|---|---:|
| 일본 FM 드라이버 | libpmdmini (pmdwin) | PC-98 YM2608 + PPZ8 · P86 | M · M2 · MZ (+ PZI · P86 · PPC · PPS) | pmdwincore 9.1k |
| | libfmpmini (98fmplayer) | PC-98 FMP · PMD (C 재구현) | OVI · OPI · OZI (+ PPZ · PVI) | fmdriver_pmd 6.1k · _fmp 3.6k |
| | mdxplay | X68000 YM2151 + MSM6258 | MDX (+ PDX) | 12.6k |
| | libeupmini | FM Towns YM2612 계열 + RF5C68 | EUP (+ FMB · PMB) | 코어 2.5k |
| | libkss | MSX (Z80 · PSG · SCC · OPLL · Y8950) | KSS, **MGS · BGM · OPX · MPK · MBM** (드라이버 바이너리 동봉: `modules/drivers/mgsdrv.h` 등) | 12k |
| 칩 기록 | libvgm | VGM 칩 전부 | VGM · VGZ · S98 · GYM · DRO(DR0) | 104k |
| 콘솔 · 컴퓨터 (CPU 흉내) | libGME | NES · GB · PCE · SMS · SNES | NSF · NSFE · GBS · HES · KSS · SAP · SPC · SFM · GYM · VGM · AY | 39k |
| | libnsfplay | NES + 확장 음원 | NSF · NSFE | 34k |
| | gbsplay | 게임보이 | GBS · GBR | 11k |
| | libnez (webnez) | HES · SGC(SMS · GG · Coleco) · ZXAY · NSD | HES · SGC | 52k |
| | libwonderswan | 원더스완 (V30 + WS 음원) | WSR | 13k |
| | asap | 아타리 8비트 (6502 + POKEY) | SAP · CMC · CM3 · CMR · CMS · DMC · DLT · MPT · MPD · RMT · TMC · TM8 · TM2 | **asap.c 하나 8.2k** (재생기 내장) |
| | libsidplayfp · websid | C64 (6510 + SID 6581/8580) | SID · PSID · RSID · MUS · PRG · P00 · C64 | 155k · 29k |
| | libatariaudio · sc68 | 아타리 ST (68000 + YM2149 + MFP · STE DMA) · 아미가 | SNDH · SC68 | 59k · 74k |
| | STSound | 아타리 ST · CPC AY 레지스터 기록 (LHA 압축) | YM | 6.6k |
| | libpt3 · libzxtune | ZX 스펙트럼 AY 트래커 · 기록 · 디스크 | PT3, AY · ASC · STC · STP · PT1 · PT2 · PSG · PSM · SQT · VTX · TRD · SCL … (60여 가지) | 1.9k · 167k |
| PSF 계열 (xSF) | highlyexperimental | PS1 · PS2 (MIPS + SPU) | PSF · MINIPSF · PSF2 | 57k |
| | highlytheoritical | 새턴 (68000 + **SCSP**) · 드림캐스트 (ARM7 + AICA) | SSF · DSF (+ MINI) | 55k |
| | HighlyQuixotic | 캡콤 QSound (**Z80 + QSound**) | QSF · MINIQSF | **5k** |
| | libLazyusf | N64 (MIPS + RSP) | USF · MINIUSF | 74k |
| | libgsf | GBA (ARM7) | GSF · MINIGSF | 27k |
| | vio2sf · libxsf | DS (ARM7/9) | 2SF · NCSF (+ MINI) | 53k · 122k |
| | snsf · libxsf_snsf | 슈퍼 패미컴 전체 (65816 + SPC700) | SNSF · MINISNSF | 29k |
| 트래커 · 모듈 | libopenmpt · libxmp | PC · 아미가 모듈 | MOD · S3M · XM · IT · MPTM · 669 · AMF · AMS · DBM · DMF · DSM · FAR · GDM · IMF · MDL · MED · MMD0~4 · MT2 · MTM · OKT · PSM · PTM · STM · STX · ULT · UMX · MO3 · RTM · LIQ · FNK … (60여 가지) | 1.1M · 100k |
| | AHX (hvl_replay) | 아미가 신스 트래커 | AHX · HVL | **2.3k** |
| | uade 2.13 | 아미가 (68000 + Paula, 이글플레이어 68k 바이너리 158개) | MDAT · TFMX · FC · SID(아미가) · DW · JAM … (300여 가지) | 129k |
| | libfurnace | Furnace · DefleMask · FamiTracker | FUR · DMF · FTM · 0CC | 3.1M |
| | v2mplayer | Farbrausch V2 신스 | V2M · V2MZ | 6.3k |
| | libpixel | Organya · PxTone | ORG · PTCOP · PTTUNE | 73k (ORG 부분은 작음) |
| AdLib | Adplug | OPL2/3 각종 PC 게임 · 트래커 | A2M · A2T · ADL · AGD · AMD · BAM · BMF · CFF · CMF · D00 · DFM · DMO · DRO · DTM · GOT · HA2 · HSC · HSP · HSQ · IMF · IMS · JBM · KSM · LAA · LDS · M · MAD · MDI · MDY · MID · MKJ · MSC · MTK · MTR · MUS · PIS · PLX · RAC · RAD · RAW · RIX · ROL · S3M(AdLib) · SA2 · SAT · SCI · SDB · SNG · SOP · SQX · WLF · XAD · XMS · XSM | 48k |
| MIDI | libtim (Timidity++) | GM + SF2 | MID · MIDI | 195k |
| 녹음 오디오 | vgmstream · ffmpeg · monkeyaudio | 게임 스트림 · 일반 오디오 | ADX · BRSTM · HCA · … 400여 가지, MP3 · OGG · FLAC · APE | 273k + |

---

#### 2. 우리가 재생하는 것 (Jukebox · `ChipSongs` · `SongFolder.SongExtensions`)

| 묶음 | 확장자 | 방식 (클래스) |
|---|---|---|
| AdLib 곡 | ROL · IMS · MUS · SOP | `RolFormat` · `ImsFormat` · `SopPlayer` (OPL2 / OPL3) |
| AdLib 스트림 | IMF · WLF · HSC · CMF · DRO · RAW (+ AD · OPL 악기) | `AdlibStreamFormats` |
| 트래커 | MOD · NST · S3M · STM (편집도) · XM · IT (재생만) | `TrackerModule` · `ExtModule` |
| MIDI | MID · MIDI · WRK · XMI · MDI | `MidiPlayer` (OPL · GM 출력 · MT-32) |
| 칩 기록 | VGM · VGZ · S98 | `VgmPlayer` (칩 30여 가지, 듀얼 칩 일부) |
| CPU 흉내 | KSS · NSF · HES · GBS · GBR · SPC · MDX(+PDX) | `Kss` · `Nsf` · `Hes` · `Gbs` · `Spc` · `Mdx` |
| hoot | .hoot (zip 안 항목) | 기계 흉내 7,434 항목 — `docs/todo.md` |
| 녹음 오디오 | WAV · MP3 · WMA · M4A · AAC · FLAC | `AudioFileReader` (Windows Media Foundation) |
| 그 밖 | ZIP 폴더, D88 · FDI · HDM 디스크 이미지 꺼내기 | `ZipFolder` · `DiskImage` |

---

#### 3. 비교 — modizer에 있고 우리에게 없는 것

> "재사용" = 우리에게 이미 있는 CPU · 칩. 품: S(하루 안) · M(며칠) · L(한 주 넘게) · XL(새 CPU + 새 칩).

| 형식 | 필요한 것 | 재사용 | 새로 | 참고 소스 | 품 | 덤 (hoot 등) |
|---|---|---|---|---|---|---|
| **GYM** | YM2612 + SN76489 기록 → VgmSong | 둘 다 | 읽기만 | libvgm · GME `Gym_Emu` | S | — |
| **NSFE** · NSF/GBS용 M3U | 청크 읽기 | `Nsf` · `NezM3u` | 청크 파서 | GME `Nsfe_Emu` | S | — |
| **SAP** (type B · C · D) | 6502 + POKEY | 둘 다 | SAP 헤더 · 실행 틀 | asap.c | S | — |
| **CMC · RMT · TMC · MPT · DLT …** | 6502 + POKEY + ASAP 내장 재생기 | 둘 다 | 재생기 바이너리 · 실행 틀 | asap.c | M | — |
| **QSF · MINIQSF** | Z80 + QSound + PSF 컨테이너 (zlib, _lib 묶기) | Z80 · QSound HLE · Kabuki 풀기 | PSF 컨테이너 (다른 xSF 공통 기반) | HighlyQuixotic | S~M | xSF 공통 틀 |
| **MGS · BGM · OPX · MPK · MBM** | 파일 + MSX 드라이버 → KSS 이미지 | `Kss` 전체 | KSS 감싸기 (드라이버 바이너리 libkss에 동봉) | libkss `src/kss/*2kss.c` | S~M | todo 6장 보류 "MGS" 풀림 |
| **SGC** | Z80 + SN76489 (+ FM, GG 스테레오) | 둘 다 · OPLL | SGC 헤더 · 매퍼 | libnez `m_sgc.c` | S~M | hoot 세가 SG-1000 7항목 |
| **YM** (YM2 ~ YM6) | AY 레지스터 기록 + **LHA -lh5- 풀기** + 디지드럼 · SID 효과 | `PsgEmulator` | LHA 풀기 (todo 5장 "LHA / LZH"와 같음) | STSound | S~M | LZH 압축 폴더 |
| **VTX · PSG** (ZX) | AY 기록 (VTX는 LHA) | `PsgEmulator` | 읽기 | zxtune | S | — |
| **AY** (ZXAYEMUL) | Z80 + AY (+ 스펙트럼 · CPC 포트) | 둘 다 | AY 헤더 · 기계 틀 | libnez `m_zxay.c` · GME `Ay_Emu` | M | — |
| **PT3 · PT2 · STC · ASC · SQT …** | ZX 트래커 재생 (네이티브 재생기) | `PsgEmulator` | 형식마다 재생기 | libpt3 (1.9k) · zxtune | M (PT3 먼저) | — |
| **AHX · HVL** | 소프트웨어 신스 재생 | — (순수 계산) | 재생기 2.3k 옮기기 | AHX `hvl_replay.cpp` | M | — |
| **AdPlug 형식** (RAD · D00 · A2M · HSP · SA2 · AMD · DTM · LDS · KSM · BAM · RIX · ADL · XAD · CFF · DMO · MTK · JBM · GOT · SNG · …) | OPL 이벤트 재생기 (형식마다 수백~2천 줄) | Nuked OPL2/3 · `AdlibStreamFormats` 틀 | 형식마다 플레이어 | Adplug `src/*.cpp` | 형식마다 S~M | 프로젝트 본업 (AdLib), todo 5장 "D00 · RAD · A2M" |
| **PMD 단독 파일** (M · M2 · MZ + P86 · PPZ) | PMD 드라이버 재구현 | `OpnChip` (YM2608 · ADPCM) | 드라이버 6k 옮기기 + PPZ8 · 86 PCM | libfmpmini `fmdriver_pmd.c` (pmdwin보다 짧고 C) | L | todo 6장 보류 "PMD · FMP 이식" — hoot 밖 단독 파일. 86 PCM 무음(todo 4장)에도 도움 |
| **FMP** (OPI · OVI · OZI + PVI · PPZ) | FMP 드라이버 재구현 | `OpnChip` | 3.6k + PPZ8 공용 | libfmpmini `fmdriver_fmp.c` | M | PMD와 PPZ8 · ADPCM 공유 |
| **EUP** (FM Towns) | 이벤트 재생 + YM2612 × 2 + RF5C68 | OPN2 · `Rf5c68` | 플레이어 2.5k | libeupmini `eupplayer*.cpp` | M | — |
| **모듈 더** (MTM · 669 · ULT · FAR · PTM · OKT · MED/MMD · AMF · DBM · GDM · DSM · PSM · UMX …) | 로더 → 우리 모듈 구조 | `TrackerModule` / `ExtModule` 재생 | 형식마다 로더 | libxmp `src/loaders/*.c` (openmpt보다 작음) | 형식마다 S~M | — |
| **ORG** (Organya) | 단순 파형 신스 | — | 재생기 + 파형 표 | libpixel (org 부분) | S~M | — |
| **V2M** | V2 신스 | — | 6.3k | v2mplayer | M~L | — |
| **WSR** (원더스완) | V30 + WS 음원 | x86 (V30 ≈ 8086 + 몇 명령) | WS 음원 칩 (작음) | libwonderswan | M | hoot 아이렘 M92 (V35) 16항목 쪽 V30 계열 |
| **SNDH · SC68** | 68000 + YM2149 + MFP 68901 타이머 (+ STE DMA) | M68000 · AY | MFP · 아타리 ST 틀 · ICE 풀기 | libatariaudio · sc68 | M~L | — |
| **SID** (PSID · RSID) | 6510 + SID 칩 | 6502 | SID 칩 (6581 · 8580 필터) + CIA · VIC 타이밍 | websid (짧음) · sidplayfp | L | — |
| **SSF** (새턴) | 68000 + **SCSP** | M68000 · PSF 틀 | SCSP (DSP 포함) | highlytheoritical | L | hoot 세가 Model 2A 24 · Model 3 9 (todo 3.3 "SCSP 큼") |
| **SNSF** | 65816 + SPC700 | SPC700 · S-DSP | 65816 + SNES 메모리 | snsf | L | — |
| **GSF** | ARM7 + GBA 음원 | GB APU 일부 | ARM7 · GBA DMA 음원 | libgsf | XL | — |
| **PSF · PSF2** | MIPS R3000 + SPU | — | 둘 다 | highlyexperimental | XL | — |
| **USF · 2SF · NCSF · DSF** | MIPS + RSP · ARM9/7 · AICA | — | 전부 | lazyusf · vio2sf · libxsf | XL | — |
| UADE 아미가 형식 300여 | 68000 + Paula + 아미가 OS 틀 + 이글플레이어 바이너리 | M68000 | Paula · 아미가 틀 | uade (GPL) | XL | — |
| Furnace · FTM · DMF | 거대 트래커 | — | — | libfurnace 3.1M | 하지 않음 | — |
| vgmstream · APE · OGG 등 | 녹음 오디오 디코더 | — | — | — | 하지 않음 (칩 음악 아님) | — |
| VGM 칩 더 (libvgm) | YMF278B · YMF271 · YMZ280B · RF5C164 · PWM · MultiPCM · C352 · GA20 · ES5503 · ES5506 · X1-010 · SCSP · 원더스완 · VSU · YM2151 × 2 | 기존 VGM 틀 | 칩마다 | libvgm `emu/cores` | 칩마다 S~L | hoot: GA20 (M92) · MultiPCM (model2 · system_multi) · C352 (남코 11 · 12) · YM2151 × 2 |

우리에게만 있는 것 (modizer에 없음): hoot 기계 흉내 전체, ROL · IMS · SOP 편집, WRK · MDI, MT-32 흉내, PC-98 디스크 이미지 꺼내기.

---

#### 4. 계획 (단계 = 커밋 하나 · 버전 하나 · SelfTest 통과, `step-commit` 규칙)

##### M1 — 있는 CPU · 칩만으로 (S 위주, 먼저)
- [x] M1-1 GYM → VgmSong (v2.4.0, `GymFormat`)
- [x] M1-2 NSFE 청크 · NSF/GBS 곁 M3U 곡 이름 · 길이 (v2.4.1, `Nsfe` — m3u는 NSF · GBS 모두 이미 `NezM3u`)
- [x] M1-3 SAP (type B · C · D) — 6502 + POKEY, 곡 여럿 (`ChipSongs.multi`) (v2.4.2, `Sap` + TYPE S, STEREO = VGM 둘째 POKEY. TYPE R은 v2.5.32)
- [x] M1-4 MGS · BGM · OPX · MPK · MBM → KSS 이미지 (libkss 드라이버 바이너리를 리소스로, 라이선스 확인) (v2.4.3, `KssDrivers` — 드라이버는 저작물이라 사용자가 resource\kssdrv에 둠 (.bin 또는 libkss .h), 확장 I/O 끝 · 되풀이 감지. MBM은 v2.5.30 (`KssDrivers.Mbm` = mbm2kss.c 그대로, `Kss` 포트 FEh 뱅크 밖 값 = 본 RAM으로 돌아감). 실제 곡 파일로 귀 확인 아직, MSX-AUDIO ADPCM은 소리 안 남)
- [x] M1-5 SGC (SMS · GG · Coleco) — 다음에 hoot SG-1000 7항목에 같은 코드 (v2.4.4, `Sgc` — hoot SG-1000은 아직)
- [x] M1-6 LHA -lh5- 풀기 (Formats) → YM · VTX 재생 + LZH 압축 폴더 (todo 5장 항목 같이 닫음) (v2.4.5, `Lha` · `AyDumpFormats` + PSG, YM5/6 특수 효과는 v2.5.31 (`AyDumpFormats.YmEffects` — 타이머 걸음마다 AY 쓰기), VTX 스테레오는 남김)
- [x] M1-7 PSF 컨테이너 공통 (zlib · `_lib` · 태그 · 길이) + QSF (Z80 + QSound, CPS-2 코드 재사용) (v2.4.6, `PsfFile` · `Qsf`, 실제 QSF 표본으로는 아직 확인 못 함)

##### M2 — AdLib 형식 (프로젝트 본업, AdPlug 참고)
- [x] M2-1 RAD (v1 · v2) (v2.4.7, `RadPlayer` + 공통 틀 `AdPlugHost`, AdPlug testref 3곡 줄 단위 일치)
- [x] M2-2 D00 (EdLib) (v2.4.8, `D00Player`, AdPlug testref 2곡 줄 단위 일치)
- [x] M2-3 A2M · A2T (AdLib Tracker 2, 큰 편 — OPL3 · 4op)
  - [x] M2-3a 옛 판 1 · 4 · 5 · 8 (a2m.cpp + Sixpack 풀기) (v2.4.17, `AdPlugA2m`, testref MARIO.A2M 줄 단위 일치)
  - [x] M2-3b 판 2 · 3 · 6 · 7 · 9~14 · A2T (a2m-v2.cpp 약 4,000줄 + aPLib · LZH · LZW · LZSS 풀기) (v2.4.18, `A2mV2.*`, testref AB_JULIA.A2T · fank5 (판 11) · fm-troni (판 14) 줄 단위 일치)
- [ ] M2-4 나머지 묶음: HSP · SA2 · AMD · DTM · LDS · KSM · BAM · RIX · ADL · XAD · CFF · DMO · MTK · JBM · GOT · SNG · MAD · MKJ — 실제 파일 많은 순으로 몇 개씩
  - [x] 작은 형식 12가지 HSP · SNG · MAD · GOT · MTK · MKJ · BAM · AMD · SA2 · JBM · DTM · KSM (v2.4.9, `AdPlugMod` · `AdPlugHsc` · `AdPlugSmall`, testref 12곡 줄 단위 일치)
  - [x] M2-5 LDS · LD0 · RIX · CFF · DMO (+ AdPlug S3M 재생기 바탕) · SNG 둘 (Adlib Tracker + .ins · Faust Music Creator) (v2.4.14, `AdPlugLdsRix` · `AdPlugS3m` · `AdPlugModMore`, testref 8곡 줄 단위 일치, .sng는 AdPlug 순서대로 셋 중 되는 것)
  - [x] M2-6 XAD 묶음 (BMF · FLASH · HYBRID · HYP · PSI · RAT) + 머리말 없는 BMF (v2.4.15, `AdPlugXad`, testref 7곡 줄 단위 일치, 머리말 fmt로 재생기 고름)
  - [x] M2-7 ADL (Westwood v1 · v3 · v4, ScummVM Kyra 드라이버) (v2.4.16, `AdPlugAdl`, testref 3곡 줄 단위 일치, 소리가 걸린 부곡만 곡 목록으로, Coktel ADL은 거름) — M2-4 묶음 끝
- 실제 파일 확인: Modland AdLib 폴더 등으로 표본 모으기, AdPlug 결과와 귀로 비교

##### M3 — 일본 FM 드라이버 단독 파일 (98fmplayer = libfmpmini를 옮김, 원본 C를 컴파일한 기준 프로그램과 OPNA 쓰기 기록 대조 — `tests/refharness`)
- [x] M3-1 OPNA 드라이버 틀 (`OpnaHost`: 타이머 A/B · 상태 · 레지스터 → VGM YM2608, ADPCM 메모리 쓰기 → 자료 덩어리 0x81) + FMP (OPI · OVI · OZI, PVI = ADPCM) (v2.4.19, `Fmp/*`, hoot zip 10개의 FMP 곡 230개 모두 120초까지 원본과 기록이 줄마다 같음. PPZ8 · PDZF 파트는 M3-3부터 소리, PVI는 M3-3에서 MF.PVI로 섞기 확인)
- [x] M3-2 PMD (M · M2 · MZ, 곡 메모의 PPC = ADPCM) (v2.4.20, `Pmd/*`, 기준 프로그램 `tests/refharness/pmd_harness.c` (zig cc로도 빌드 — FMP 기준 SHA와 같음 확인). hoot zip 36개의 PMD 곡 811개 모두 120초까지 원본과 기록이 줄마다 같음 (PPC 있는 zip은 PPC 넣고, PMD 아닌 .M 225개는 원본처럼 거부). 예외 1곡 (mjgensk1_98 MF98N03.M)은 원본 C가 음표 없는 되풀이에서 영원히 멈춤 → C#은 되풀이 안전장치로 그 파트만 끝냄 (멈추기 전까지는 같음). PPZ8 · PPS · P86 · FM 효과음은 아직 소리 없음 — 원본도 PPS · FM 효과음 없음)
- [x] M3-3 PPZ8 소프트웨어 PCM (v2.4.21, `Fmp/Ppz8Data` (PVI · PZI 읽기 · `Ppz8Recorder` = 드라이버 호출 → 이 프로그램 안 VGM 명령 DDh) + `Chips/Ppz8Chip` (ppz8.c 섞기, 7탭 sinc), `VgmSong.Ppz8`. 기준 프로그램이 진짜 ppz8.c를 붙여 호출을 "z…" 줄로 기록 — eveppz8_98 PMDPPZ 65곡 (EVE.PZI) · FMP 230곡 모두 120초까지 같음, 섞기 출력은 `ppz8_mixtest.c`와 표본 하나까지 같음 (PZI · PVI). 98fmplayer에 P86 (PMD86) 경로가 없어 **P86은 남김** — hoot 86 PCM 무음 (todo 4장)은 따로)
- [x] M3-3b P86 (PMD86 · 86 PCM) (v2.5.8, 98fmplayer에 없어 PMDWin (`_incoming/pmdmini-master`, C60, GPL 2)을 옮김: `Pmd/PmdDriver.9.cs` = pcm86main · volset8 · otodasi8 · fnumset8 · keyoff8 · commands8 (ADPCM 명령 표에서 다른 칸만), `Pmd/P86.cs` = P86 읽기 · `P86Recorder` (VGM 안 명령 DAh), `Chips/P86Chip` = p86drv.cpp 섞기 (보간 없음). PCM 고르기 = PMDWin music_load3 (메모 확장자 .P86이면 P86 먼저, 아니면 PPC 먼저 · 없으면 같은 이름의 다른 쪽). 기준 프로그램 `tests/refharness/pmdwin_harness.cpp` (MSVC, 원본 소스 그대로 + P86DRV 감싸개). hoot zip 7개 (avg2 · fc98v12 · imd ×4 · grnseed) PMD 곡 531개의 PPC/P86 고르기가 모두 같고, P86를 쓰는 119곡 (avg2 23 · fc98v12 96) 모두 120초까지 P86 호출이 줄마다 같음. 섞기는 CMLPCM9 · GS_PCM 묶음으로 표본 하나까지 같음. 음량표는 PMDWin 뒤 판의 직선 표 (pmdmini 판 지수 표는 음량 12 이상에서 16bit를 크게 넘음). 이 프로그램 YM2608 = fmgen의 0.75배 → `P86Chip.FmBalance` 0.75. 원본 그대로: PMD86 파트의 포르타멘토는 1바이트만 건너뜀, 음량 0이면 86 음량 대신 ADPCM 음량 레지스터를 씀)
- [x] M3-3c PPS (PPSDRV, 리듬 파트 SSG 드럼 → 4bit PCM 2음) (v2.5.9, 98fmplayer는 TODO뿐이라 PMDWin을 옮김: `Pmd/PmdDriver.10.cs` = rhythmon 뒷부분 · effgo · eff_main PPS 갈래 · effend · psgmain 첫머리 (SSG 3 강제 키 끄기) + 보통 효과음이 PPS를 끊음, `Pmd/Pps.cs` = PPS 읽기 (4bit 펼치기 · 끝 160표본 줄이기) · `PpsRecorder` (VGM 안 명령 DAh의 함수 16~), `Chips/PpsChip` = ppsdrv.cpp Play · Mix. 메모의 PPS 파일을 읽었을 때만 켬 (PMDWin setppsuse — pmdmini는 늘 끔). 기준 프로그램 `pmdwin_harness.cpp` (pps 켬): PPS zip 7개 PMD 곡 343개 모두 120초까지 P86 · PPS 호출이 줄마다 같음 (PPS 켜진 곡 46 = vangel_98 16 · fc98v13 21 · mp_box_98 9), 섞기는 PPS 묶음 4개로 표본 하나까지 같음. 다르게 한 것: 리듬 파트의 음량 더하기 · 빼기 (E3h · E2h)는 PMDWin처럼 15를 넘거나 0 밑이면 바꾸지 않음 (98fmplayer는 15 · 0에서 멈춤 — 리듬 파트 음량은 PPS 음량으로만 쓰임). 원본 그대로: 한 박에 소리가 둘 이상이면 둘째부터 번호를 하나씩 덜 셈. PMDWin과 다른 채로 둔 것: 타이머 A에서 PPS 0번 (80h)일 때도 보통 효과음 진행을 돌리는 PMDWin 조건 (`== 0x80`) 대신 98fmplayer 조건 (80h 미만만) — OPNA SSG 3 쓰기만 달라지고 PPS 호출은 같음. tmix98 (메모 PPS02.PPS가 zip에 없음) · rusty98 (메모에 PPS 없음, 게임이 장면마다 고름) · avg2 (메모 CMLPPS1.PPS ≠ 파일 CMLPCM1.PPS)는 PMDWin처럼 PPS 없음)
- [ ] FM 효과음 (EFC, D3h — 효과음 자료는 PMD 상주부 밖의 .EFC 파일) — 98fmplayer는 명령만 건너뛰고 PMDWin도 빈 함수라 옮길 기준이 없음 → **하지 않음** (명령은 원본처럼 건너뜀)
- [x] M3-4 EUP (FM Towns) (v2.5.1, `Eup/*` (eupmini의 eupplayer · TownsFmEmulator2 · TownsPcmEmulator를 옮김, GPL 2.0) + `Chips/EupPcmChip` (PCM 장치 8, VGM 안 명령 DEh), YM2612 클럭 = 44,100 × 144 (원본이 MAME를 55,555Hz로 만들고 44,100Hz로 꺼내 쓰는 소리와 같게). 기준 프로그램 `tests/refharness/eup_harness.cpp` (원본 소스 그대로 + OPN2 자리 = 쓰기 기록, zig c++). 실제 음색 glyph.FMB · albus.PMB (_incoming/FM_TOWNS_EUP_An_Empty_Tome-main)로 만든 시험 곡 5개 모두 60초까지 YM2612 쓰기 · PCM 출력이 원본과 표본 하나까지 같음. 이 프로그램 YM2612는 MAME의 0.735배 크기 (파형 상관 0.97) → 재생기가 PCM에도 같은 비를 곱함. 실제 .eup 곡은 아직 없음 (귀 확인은 표본을 구한 뒤). 원본처럼 FC 트랙 명령 · 사용자 호출 · 패턴 · 애프터터치는 건너뜀)
- [x] M3-5 MDX를 mdxplay와 대조 (v2.5.2, 대조만으로는 모자라 mdxplay를 옮김: `Mdx` = mdxmml_ym2151.c + mdx2151.c, `MdxPdx` = pdxfile.c, `Chips/Pcm8Chip` = pcm8.c (VGM 안 명령 DFh, `VgmSong.MdxPcm8`). 기준 프로그램 `tests/refharness/mdx_harness.c` (zig) — hoot X68k zip 7개의 MDX 55곡 모두 120초까지 OPM 쓰기 · PCM8 부름이 줄마다 같고, PCM8 곡 37개는 60초까지 PCM 출력이 표본 하나까지 같음. 템포: 원본은 1ms 격자에 44표본 (0.2% 빠름 · 틱이 1ms 단위로 흔들림) → 이 프로그램은 타이머 B 시간 그대로 (틱 단위로 대조). FM : PCM 크기 = 원본 (MAME YM2151 × 750/1024)과 이 프로그램 YM2151이 0.98~1.04배 → `Pcm8Chip.FmBalance` = 1. 예전 근사 재생기와 달라진 점: 음량 셈 · 키온 늦춤 (F0, 원본도 무시) · 동기 · PCM8 (MSM6258 하나 → 8채널))
- 라이선스: 98fmplayer = BSD 2-Clause (Takamichi Horikawa, `_incoming/98fmplayer-master/LICENSE`, 2026-12-01 확인) → `Fmp/FmpTypes.cs` · `Pmd/PmdTypes.cs` 머리에 저작권 · 조건 그대로 적음. PMDWin (pmdmini) = GPL 2 → 옮긴 파일 (PmdDriver.9 · 10, P86, Pps, P86Chip, PpsChip) 머리에 적음 (eupmini와 같은 처리)
- **M3 끝 (v2.5.9)**: FMP · PMD (+ PPZ8 · P86 · PPS) · EUP · MDX 모두 원본 소스를 컴파일한 기준과 대조. 남은 것은 FM 효과음 (기준 없음)과, 메모 밖에서 PCM 파일을 고르는 곡 (hoot가 따로 주는 경우 — hoot zip 항목으로는 원래 드라이버로 재생됨)

##### M4 — 소프트 신스 · 트래커 더
- [x] M4-1 AHX · HVL (v2.5.3, `Hvl` = hvl_replay.cpp 옮김 (읽기 · 파형 표 · play_irq · mixchunk, 셈 자리 넘침 그대로) + 스스로 도는 칩 `Hvl.Chip`, 확장자 .ahx · .hvl · .thx, 부곡 = "경로::번호". 기준 프로그램 `tests/refharness/hvl_harness.cpp` (zig c++) — 시험 곡 6개 (AHX 판 0 · 1, HVL 판 0 · 1, 4 · 6 · 8채널, 속도 배수 2 · 3, 부곡, 위치 뛰기 · 패턴 끊기 · F00 끝, 링 변조 · 팬 · EF1 · 하드 컷 · 음 늦춤 · 자르기 · 필터 · 사각 변조 · 잡음) 7가지가 60초까지 표본 하나까지 같음. 필터 표 만들기의 `mid += high × fre` · `low += mid × fre`는 FMA로 (modizer = clang ARM64, 기준 = zig 네이티브 모두 묶어 셈; 안 묶으면 몇 값이 1 다름). 원본 버그: 하드 컷 놓기 악기를 싣는 줄의 ECx는 0으로 나눠 멈춤 → C#은 0 (시험 곡은 피함). 실제 AHX · HVL 곡으로는 아직 못 들어 봄)
- [x] M4-2a PT3 (v2.5.4, `Pt3Format` = libpt3 pt3player.c 옮김 → AY 레지스터 프레임 → VGM (AY ×1 · ×2). 기준 프로그램 `tests/refharness/pt3_harness.c` (zig cc) — _incoming의 실제 PT3 8개 (zxtune 견본 3 · modizer 견본 5, 02TS 터보사운드 4 · 곡 안 터보사운드 1) 모두 3000 프레임 (60초) 레지스터가 같음. 곡 안 터보사운드 (머리 98번째 ≠ 공백)의 둘째 칩은 libpt3가 복사만 하고 내지 않음 → 여기서는 func_restart_music으로 세워 냄 (기준 프로그램도 같게 돌려 대조). 원본의 연산자 우선순위 버그 (엔벨로프 미끄럼 `(b0>>1) | 0xF0 + 미끄럼`)도 그대로)
- [x] M4-2b PT2 (v2.5.5, `Zx/ZxTracker` = zxtune 공통 틀 (TrackCursor = tracking.cpp: 줄 · 위치 · 템포 · 루프 자리 상태, TrackBuilder = aym_base_track.cpp: 프레임마다 쓴 레지스터 마스크, 음 표) + `Zx/Pt2` = protracker2.cpp 읽기 + pt2_supp.cpp 재생. 기준 프로그램 `tests/refharness/zxay_harness.cpp` = zxtune 소스 그대로 (형식마다 *_supp.cpp를 넣어 Factory → DataIterator), zig c++ · 따라온 boost. zxtune 견본 PT2 2곡 3000 프레임 (루프 넘어) 마스크 · 값 모두 같음)
- [x] M4-2c STC (v2.5.6, `Zx/Stc` = soundtracker_compiled.cpp 읽기 (표에 적힌 차례로 쓰는 패턴 · 표본 · 꾸밈만, 원본 프로그램 이름 표의 쉼표 빠짐까지) + soundtracker.cpp 재생 (표본 32줄 · 되풀이 커서, 엔벨로프 한 번 쓰고 0). 견본 STC 2곡 3000 프레임 같음)
- [x] M4-2d ASC (v2.5.7, `Zx/Asc` = ascsoundmaster.cpp 읽기 (Ver1 = .asc) + asc_supp.cpp 재생 (미끄럼 · 음 미끄럼 · 음량 미끄럼 · 표본 끊기 · 이어가기, 엔벨로프 톤 더하기 uint32). 견본 ASC 2곡 3000 프레임 같음)
- [x] M4-2e SQT (v2.5.8, `Zx/Sqt` = sqtracker_compiled.cpp 읽기 (주소 = 머리 표본 자리 − 10만큼 옮김, 채널 하나짜리 원 패턴) + sqt_supp.cpp 재생 (같은 위치끼리 묶어 위치마다 3채널 패턴으로, 효과 켠 채널만 템포 · 감쇠, 채널 C → A 차례). 견본 SQT 2곡 3000 프레임 같음 → M4-2 끝)
- [x] M4-3 AY (v2.5.9, modizer는 AY를 zxtune로 냄 → `AyEmul` = ay.cpp (곡 · 블록 · 0번지 IM1/IM2 재생기 · 메모리 채움) + ay_supp.cpp (Computer: 프레임마다 인터럽트 창 24틱 + Execute, PortsPlexer: ZX · CPC 자동, 비퍼) 옮김, Z80 = `Cpu/ZxZ80` (기존 Z80에서 갈라 z80ex처럼 접두어마다 한 걸음 · 표 T-state (`ZxZ80Timing` = opcodes/*.dat에서 생성) · EI/접두어 뒤 인터럽트 막음 · HALT · IM0/1 13T · IM2 19T). 프레임 끝 = zxtune Oscillator 고정소수 셈 그대로 (틱당 20105355/65536 · 213/65536 — 실제 프레임은 약 69,795틱). 기준 프로그램 `tests/refharness/zxay_emul_harness.cpp` (zxtune + z80ex 그대로) — 견본 5개 · 8곡 3000 프레임 포트 쓰기가 틱까지 같음. 소리 = 이 프로그램 AY 흉내 + 비퍼 (zxtune 소리 칩과의 크기 대조는 안 함))
- [ ] M4-4 모듈 로더: MTM · 669 · ULT · FAR · PTM · OKT · MED · AMF · DBM · GDM (libxmp 로더 → `ExtModule`)
- [ ] M4-5 ORG (Organya) · V2M — **ORG 끝 (v2.5.29, `Organya` = JTE ORG Player in_org.c (WTFPL, modizer libpixel) 옮김: 선율 Wave100 · 드럼 표본 34개를 `Resources/organya.bin.gz`로, 스스로 도는 칩. 16비트로 섞음 (원본 8비트 자름 대신), Org-03 드럼 = Org-02 표)**. V2M은 남김

##### M5 — 새 칩 · 작은 새 기계 (hoot와 겹치는 것 먼저)
- [ ] M5-1 VGM 칩: YM2151 × 2 · GA20 · ~~MultiPCM · YMZ280B~~ · C352 · ~~YMF278B(ROM 필요)~~ — 각각 hoot 항목도 같이 엶 (v2.5.49: MultiPCM · YMZ280B · YMF278B · X1-010 VGM 재생 — P3 p3-f)
- [ ] M5-2 WSR (V30 + WS 음원) — x86 확장, M92 V35 준비
- [ ] M5-3 CMC · RMT · TMC 등 ASAP 네이티브 형식
- [ ] M5-4 SNDH · SC68 (MFP 68901)
- [ ] M5-5 SID (websid 기준으로 6581 · 8580)

##### M6 — 큰 것 (나중에, 하나씩 따로 정함)
- [ ] SSF (SCSP — hoot Model 2A · 3과 함께) · SNSF (65816) · GSF (ARM7) · PSF/PSF2 · USF · 2SF/NCSF · DSF · UADE
- 하지 않음: Furnace · vgmstream · APE (칩 음악 재현이 목적이 아님)

---

#### 4.1 진행 기록 · 이어 하기 (2026-11-23, v2.4.9)

- 끝난 단계 (커밋 하나씩, SelfTest 1676 통과): v2.4.0 GYM · v2.4.1 NSFE · v2.4.2 SAP (+ VGM 둘째 POKEY · 스테레오) · v2.4.3 MGS · BGM · MPK · OPX (`KssDrivers`, + `Kss.Render` 확장 I/O 끝 · 되풀이 감지) · v2.4.4 SGC · v2.4.5 LHA 풀기 · YM · VTX · PSG · LZH 압축 폴더 · v2.4.6 PSF 컨테이너 (`PsfFile`) + QSF · MINIQSF (`Qsf`, `HootCps2.Machine` 재사용 + `PlainShared`).
- 시험: `SelfTest --modizer` = 이 계획의 시험만 (`tests/AdlibComposer.SelfTest/ModizerFormatTests.cs`). 실제 표본은 `D:\Retro\fmopldata\Modizer` (환경 변수 `FMOPL_MODIZER_SAMPLES`), 지금 있는 것은 GYM · NSF · GBS · KSS · GSF · PSF2 · SPC. SAP · SGC · MGS · YM · VTX 실제 파일은 없음 → 만든 파일로만 시험함. 표본을 구하면 귀로 확인할 것.
- M1 (있는 CPU · 칩만으로) 전부 끝. M2-1 RAD v2.4.7 · M2-2 D00 v2.4.8 · M2-4 작은 형식 12가지 v2.4.9 · M2-5 LDS · RIX · CFF · DMO · SNG 둘 v2.4.14 · M2-6 XAD v2.4.15 · M2-7 ADL v2.4.16. M2-3a A2M 옛 판 v2.4.17 · M2-3b A2M 판 9~14 · A2T v2.4.18 — M2 (AdLib 형식) 끝. 다음 (사용자 결정): M3 일본 FM 드라이버 단독 파일 (약 4,300줄, 가장 큼).
- M2 시험 방법: AdPlug `test/testmus` 곡을 `AdPlugHost.Trace`로 돌린 글 기록이 `test/testref/*.ref`와 줄마다 같아야 함 (`ModizerFormatTests.AdPlugRef`). AdPlug에서 옮긴 파일은 LGPL 2.1 (파일 머리에 적음). PSF 컨테이너가 생겼으므로 M6의 xSF (GSF · PSF2 …)는 CPU만 더하면 됨 — 사용자 표본에 GSF 155개 · PSF2가 있다.
- QSF는 만든 파일로만 확인 (라이브러리 + 미니, 태그, 실제 wof Kabuki 열쇠로 암호화한 작은 롬). 실제 QSF 표본으로 귀 확인 아직.
- 남긴 것: MBM (MoonBlaster — MSX-AUDIO ADPCM + MBK, `mbm2kss.c`), YM5/6 특수 효과 (v2.5.31 끝, Sinus-SID 빼고), VTX 스테레오 방식 (ABC · ACB …), SAP 코복스 (TYPE R은 v2.5.32 끝), SGC를 hoot SG-1000 7항목에. (LZH -lh1-은 v2.5.33 끝)
- 사용자 표본 폴더에 GSF 155 · PSF2가 많다 (M6 "큰 것"): ARM7 (GBA) · MIPS + SPU2는 새 CPU라 따로 정할 일.
- 작업 요령: bash heredoc 안 파이썬은 `\0` · `\t` · `\x..`를 진짜 바이트로 바꿔 버린다 → C# 글에 역슬래시가 들어가면 파일로 쓴 스크립트 (JSON 바꾸기 목록)를 쓸 것. CRLF 파일 주의.
- 드라이버 바이너리 (MGSDRV 등)는 저작물이라 저장소에 넣지 않음: `resource\kssdrv`에 원래 파일 또는 libkss `.h`를 사용자가 둔다 (시험은 `_incoming/modizer-master`의 `.h`를 읽음).

---

#### 5. 주의

- **라이선스**: Adplug · libxmp = LGPL, sidplayfp · uade · zxtune · Timidity = GPL, asap = GPL, 98fmplayer · libkss · webnez · eupmini 등은 단계마다 각 폴더의 LICENSE를 확인 (이 표는 기억 기준, 아직 대조 안 함). 코드를 옮길 때 줄 단위 번역은 원 라이선스를 따른다 → 옮긴 파일 머리에 출처 · 라이선스 적기, GPL 소스는 동작만 참고하고 다시 쓰는 쪽을 기본으로.
- **드라이버 바이너리** (MGSDRV · MPK · OPX4KSS · MBR, ASAP 내장 재생기, UADE 이글플레이어): 저작권이 원작자에 있음 → 앱에 넣을지 · 사용자가 넣게 할지 (`Defaults` 폴더처럼) 단계마다 정함.
- 안드로이드도 같은 `ChipSongs`를 쓰므로 Formats · Audio에만 넣으면 두 쪽에 다 들어간다. 무거운 흉내(xSF 등)는 안드로이드 속도 따로 확인.
- 표본 파일: Modland · HVSC · ASMA · SNDH · zxart (modizer 온라인 DB 목록 = `src/ModizerConstants.h` 앞부분) — 단계마다 표본 몇 개를 `D:\Retro` 쪽에 두고 SelfTest에 경로 옵션으로.

---

## 6. incoming-sources.md

### `_incoming/*-master` 참고 소스 요약 (2026-12-07, v2.5.27 기준)

> 다음 단계 ([`total-plan.md`](legacy.md) P1~P7)에서 **어느 소스의 어느 파일을 볼지** 정리한 표. 경로는 `_incoming/` 아래 기준.
> 규칙 (total-todo 1절): GPL 코드는 동작 참고만, 옮긴 코드는 머리에 출처 · 라이선스 주석. 라이선스가 없는 것은 원본 저장소에서 확인한 뒤에.

#### 0. 한눈에

| 폴더 | 무엇 | 라이선스 | 주로 쓸 단계 |
|---|---|---|---|
| `mame-master` | MAME 전체 (드라이버 · CPU · 칩) | 저장소 전체 GPL-2.0, 파일 대부분 BSD-3 (머리 `license:` 줄) | U2-e Pico, U4 타이토, P3 칩, P4 CPU, 남김 보드 |
| `libvgm-master` | ValleyBell VGM 재생 · 칩 코어 (C) | 코어마다 다름 (5절) | P3 칩 (VGM 쪽 m-4), 칩 코어 C 원본 |
| `SMPSPlay-master` | SMPS 재생기 v2.20 (C, 엔진만) | 라이선스 파일 없음 | P5 메가드라이브 U3-3 |
| `98fmplayer-master` | PMD · FMP · PPZ8 + libopna (C) | BSD-2 | M3에서 이미 옮김 — PPS · P86 · EFC는 없음 |
| `pmdmini-master` | PMDWin 4.8 (C60) + fmgen (C++) | GPL-2 (fmgen 원 라이선스는 별도 · 제한적) | PMD PPS · P86 · 효과음 빈 곳 참고 |
| `modizer-master` | iOS 재생기, `libs/`에 재생 라이브러리 47개 | 라이브러리마다 다름 (6절) | m-1 · m-2 · m-3 · M2-4 · P6 |

#### 1. 다음 단계별로 볼 파일

##### P1 남은 것

| 단계 | 볼 파일 | 메모 |
|---|---|---|
| **U2-e Pico** | `mame-master/src/mame/sega/segapico.cpp` (pico_mem 343행), 바탕 `src/mame/sega/megadriv.cpp/.h`, uPD7759 `src/devices/sound/upd7759.cpp` · `libvgm-master/emu/cores/upd7759.c` | 68000 + SN76489 + uPD7759 모두 이미 있음 |
| **m-1 ORG** | `modizer-master/libs/libpixel/libpixel/src/organya/` (`in_org.c/.h`, 드럼 `.inc` 표) | ORG Player v1.07 (JTE), **WTFPL** — 그대로 옮겨도 됨 |
| **m-2 MBM** | `modizer-master/libs/libkss/libkss/src/kss/mbm2kss.c` (+ `kssplay.c`) | ISC 계열. MBM은 KSS로 바꿔 재생하는 방식 |
| **m-2 YM5/6 효과** | `modizer-master/libs/STSound/StSoundLibrary/YmMusic.cpp` (SID · DigiDrum · Sinus-SID · Sync-Buzzer), `digidrum.cpp` | GPL v2+ → 동작 참고만 |
| **m-2 SAP TYPE R** | `modizer-master/libs/asap/asap.c` (ASAP 6.0.1, fut 생성 단일 C) | 원본 GPL v2+ |
| **m-2 LZH -lh1-** | `modizer-master/libs/libopenmpt/openmpt-trunk/include/lhasa/lib/lh1_decoder.c` (lhasa, ISC), 같은 lhasa가 `libxmp-master/src/depackers/lhasa/`에도 | ISC — 옮기기 쉬움 |

##### P2

| 단계 | 볼 파일 (mame-master) | 메모 |
|---|---|---|
| **U4 tnzs 계열** | `src/mame/taito/tnzs.cpp` (서브 · 사운드 맵 1498~1622, tnzsb 1595) | |
| mexico86 · kicknrun · kikikai | `src/mame/taito/kikikai.cpp` (**mexico86.cpp 없음**, sound_map 685), MCU `src/mame/shared/taito68705.cpp` | |
| halleys · lkage | `src/mame/taito/halleys.cpp` (1674), `lkage.cpp` (sound_map 549, mcu 535) | |
| cybertnk | `src/mame/misc/cybertnk.cpp` (sound_mem 628) | **LGPL-2.1+** (이 파일만) |
| galastrm | `src/mame/taito/galastrm.cpp` + `taito_en.cpp` (en_sound_map 108, ES5505 = otis 135) | ES5505 칩 필요 (P3) |
| **m-3 모듈 로더** | `modizer-master/libs/libxmp/libxmp-master/src/loaders/` — `mtm_load.c` · `669_load.c` · `ult_load.c` · `far_load.c` · `ptm_load.c` · `okt_load.c` · `med2/3/4_load.c` · `mmd1/3_load.c` · `mmd_common.c` · `amf_load.c` · `dbm_load.c` · `gdm_load.c` | libxmp 4.6.3 (MIT) |

##### P3 새 칩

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

##### P4 새 CPU

| CPU | MAME 경로 | 쓰는 보드 (사운드 맵) |
|---|---|---|
| M37710 / M37702 | `src/devices/cpu/m37710/` | namcos11 `src/mame/namco/namcos11.cpp` c76_map 671, namcona1 677, namcos22 2604 · 2611 · 2748, namconb1 namcoc75_am 1117 (C352 0x2000), `namcomcu.cpp` |
| H8/3002 (H8/300H) | `src/devices/cpu/h8/h83002.cpp` · `h8h.cpp` (+ timer16 · intc · dma · sci) | namcos12 sub_program_map 1275, namcond1 h8rwmap 475 |
| V30 / V35 | `src/devices/cpu/nec/nec.cpp` (V30), `v25.cpp` · `v25sfr.cpp` (V25/V35) | m92 `src/mame/irem/m92.cpp` sound_map 390, 암호 표 `src/mame/irem/irem_cpu.cpp`. 토아플랜 V25 표 `src/mame/toaplan/toaplan_v25_tables.h`. WSR은 `modizer-master/libs/libwonderswan/` (Oswan, GPL v2) |
| MN10200 + TMS57002 | `src/devices/cpu/mn10200/`, `src/devices/cpu/tms57002/` (`tmsinstr.lst`에서 명령 생성) | 타이토 ZN `src/mame/sony/taito_zm.cpp` 114 · 127 |

##### P5 메가드라이브 (U3)

- **SMPSPlay에는 게임별 정의 (SMPSDefs · Data/Songs)가 없다** — `docs/ExampleFiles/` 약 20개 (Flicky · Shinobi2 · SpaceHarrier2 드라이버 정의, 드럼 9, DAC 5)뿐. 게임 100개 표는 ValleyBell SMPSPlay 배포 묶음에서 따로 구하거나 hoot.exe에서 뽑아야 함 (U3-2).
- 엔진 코드: `SMPSPlay-master/src/Engine/` — `smps.c` (시퀀서 4,003줄), `smps_commands.c` (명령 2,230줄), `smps_drums.c`, `dac.c`, `necpcm.c`, 상수 `smps_structs.h`. 정의 읽기 `src/loader_def.c` · `loader_smps.c` · `loader_ini.c`.
- 엔진 차이는 정의 파일의 설정 조합: 포인터 (PRE68K · Z80REL · 68K · RST · Z80), 템포 (TIMEOUT · OVERFLOW · OVERFLOW2 (Sonic 2) · TOUT_OFLW (Golden Axe III) · TOUT_REV …), 모듈레이션 (68K · 68K_1 · Z80 · Z80_b), 드럼 (FM · PSG · preSMPS 2-op), 32X PWM · 다채널 DAC (Ristar) · NEC PCM.
- 형식 문서: `SMPSPlay-master/docs/Commands.txt` (드라이버별 명령 번호 · 길이), `Format_preSMPS.txt`, `Format_Drums_FM-PSG.txt`, `Format_InsLib.txt`, `Format_PanAni.txt`, `config.ini` (주석 견본).
- 라이선스 파일 없음 → 동작 참고로만.

##### 남김 항목 (total-todo)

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

#### 2. modizer 형식 (P6 · M2-4)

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

#### 3. PMD 빈 곳 (98fmplayer ↔ pmdmini)

- 98fmplayer (`fmdriver/fmdriver_pmd.c` 6,114줄, BSD-2 — M3에서 옮긴 바탕): **PPS · P86 없음** (`pmd_cmdf1_ppsdrv` 빈 함수, "TODO: PPSDRV"), PPZ8 일부, libopna에 SSG-EG · 하드웨어 LFO 없음, ADPCM 부정확. SSG 효과 표 `pmd_ssgeff.h`는 있음.
- pmdmini (`src/pmdwin/`: `pmdwin.cpp` · `p86drv.cpp` · `ppsdrv.cpp` · `ppz8l.cpp`, fmgen `src/fmgen/`): P86 · PPS · PPZ8 모두, FM 효과음 자료 (`efcdat`) · SSG 효과 (`psgefcnum`) 있음 → EFC를 "기준 없음"으로 뺀 판단 (modizer-plan M3)을 다시 볼 수 있음. **GPL-2** → 동작 참고만, fmgen 코드는 옮기지 않음.
- 98fmplayer에서 아직 안 쓴 것: `fmdsp/` (FMDSP 화면), `tonedata/` (음색 보기), `oscillo/`, `fft/`, `libopna/s98gen.c` (S98 쓰기).

#### 4. 이름이 바뀐 MAME 파일 (찾을 때 주의)

| 예전 이름 | 지금 |
|---|---|
| mexico86.cpp | `src/mame/taito/kikikai.cpp` |
| pc060ha | `src/mame/shared/taitosnd.cpp/.h` |
| fuuki32.cpp | `src/mame/fuuki/fuukifg3.cpp` |
| toaplan2.cpp | `src/mame/toaplan/*.cpp` (raizing · raizing_batrider · gp9001 …) |
| ym2151 · ym2203 · ym2610 .cpp | `src/devices/sound/ymopm.cpp` · `ymopn.cpp` (ymfm 감쌈), 코어 `3rdparty/ymfm/src/` (BSD-3) |
| c219 | `src/devices/sound/c140.cpp` 안 |

#### 5. libvgm 코어 라이선스 (옮길 때)

- BSD-3: MAME에서 온 대부분 (c352 · iremga20 · multipcm · ymz280b · x1_010 · scsp · k007232 · k054539 · c140 · c219 · upd7759 · okim6295 …)
- GPL-2+: fmopl · fmopn · ym2151 · ym2413 · ymf262 · **ymf278b** · nes_apu · msm5232 · nukedopll / GPL (판 없음): Ootake_PSG · pwm · vsu
- LGPL-2.1+: nukedopm · nukedopl3 · ym3438 / MIT: mikey · sameboy_apu
- 표시 없음: ym2612 (Gens) · emu2413 · emu2149 · scd_pcm · ws_audio · qsound_ctr · np_* · `*intf`
- 없는 것: **RF5C400**, **ES5505/ES5506 (틀만)** → MAME 쪽으로.

#### 6. 라이선스 주의 (modizer)

- 쓰지 않음: websid (CC BY-NC-SA, 비상업), snes9x (비상업).
- GPL (동작 참고만): STSound · ASAP · sc68 (v3) · sidplayfp · UADE · lazyusf · vio2sf · libgsf · libwonderswan · Furnace · pmdmini.
- LGPL: AdPlug · gme. 옮기기 쉬움: libxmp (MIT) · libkss (ISC 계열) · lhasa (ISC) · vgmstream (ISC) · Organya (WTFPL) · V2M (Artistic 2.0).
- 표시 없음 (원본 확인 필요): Highly Theoretical · Highly Experimental · AtariAudio · libxsf · modizer 안 libvgm 사본.
