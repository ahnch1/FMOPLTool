# 전체 계획 — hoot 재생 + modizer 형식 (2026-12-09, v3.0.19 — P4까지 끝)

> [`hoot-plan.md`](hoot-plan.md) (hoot zip 항목을 원래 드라이버로)와 [`modizer-plan.md`](modizer-plan.md) (단독 파일 형식)를 하나로 묶은 순서표. 단계별 자세한 기록 · 규칙은 두 파일에 그대로 두고, **무엇을 어떤 순서로 할지는 이 파일**을 본다.
> 진행 기록 · 다음 할 일 · 이어서 하는 법은 [`total-todo.md`](total-todo.md) (세션이 끊기면 그 파일 0절부터).
> 단계마다 볼 외부 소스 (`_incoming/*-master`의 파일 · 라이선스)는 [`incoming-sources.md`](incoming-sources.md).
> 목표: **재생 안 되는 파일을 줄여 마무리**. 음질 · 무음 손보기 (hoot H4~H7)는 맨 뒤.

## 1. 지금 상태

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

## 2. 순서와 작업량

품: **S** = 하루 안 · **M** = 며칠 · **L** = 한 주 넘게 · **XL** = 새 CPU + 새 칩. "단계" = 커밋 하나 (`vX.Y.Z`, SelfTest 통과).

### P1. 있는 CPU · 칩만으로 — 빨리 줄이기 (hoot 약 130 + modizer 작은 것)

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

### P2. 계획해 둔 것 마무리

| 단계 | 항목 수 | 품 | 할 일 | 외부 코드 |
|---|---:|---|---|---|
| U4 타이토 H2b · H3 | 16 (U4-a 7 끝 v2.5.34, U4-b 6 끝 v2.5.35, U4-c 2 끝 v2.5.36 — **U4 끝**, 16 중 15: 나머지 1은 U5 bshark — v2.5.50 끝) | M~L (요청 자리 찾기가 위험) | **U4-a 끝**: 옛 tnzs 서브 CPU (tnzs × 2 · kageki · chukatai · plumppop · insectx · arkanoid2) = `HootTaitoOpn.TnzsSub` — 공유 RAM 명령 · 큐, 메인 인사 · MCU 확인은 롬 고침, EFh 소리 켬. 469 → 462. **U4-b 끝**: kikikai (9FFFh) · kicknrun (A700h) = `Mexico86Sound`, kage = 래치 + YM2203 × 2, halleysc × 2 = `HootTaitoSj` + EFh. 462 → 457. **U4-c 끝**: cybertnk = `HootCyberTank` (사운드 CPU는 Z80, Y8950 × 2 → YMF262 + ADPCM 둘), galastrm = F3 보드 (pcms). 457 → 455. | MAME tnzs.cpp · mexico86.cpp · halleys.cpp · lkage.cpp · cybertnk.cpp |
| m-3 모듈 로더 (M4-4) | 10 형식 (m-3a 5 끝 v2.5.37, m-3b 4 끝 v2.5.38, m-3c MED 끝 v2.5.39 — **m-3 끝**) | M × 2~3 | MTM · 669 · ULT · FAR · PTM · OKT · MED · AMF · DBM · GDM → `ExtModule`. **m-3a 끝**: MTM · 669 · ULT · FAR · PTM = `XmpLoaders` (libxmp 효과 → XM 효과, XM에 없는 효과는 가까운 것 · 버림). **m-3b 끝**: OKT · AMF (DSMI) · DBM (봉투 포함) · GDM. **m-3c 끝**: MED MMD0 · MMD1 · MMDC · MMD2 · MMD3 (표본 악기, 옮김 · 3옥타브 감기는 악기 KeyNote로). 남긴 것: MED 신스 · 하이브리드 · IFF 옥타브 악기 (소리 없음), 옛 MED2 · MED3 · MED4 (드묾) | libxmp `src/loaders` |

**P2 합계: 약 6단계, hoot → 약 435** (U4-a 뒤 462, U4-b 뒤 457, U4-c 뒤 455) — **P2 끝 (v2.5.39)**: 실제 455 (bshark는 P3 · U5로)

### P3. 새 칩 (CPU는 있음 — 68000 · Z80) — **끝 (v2.5.40~v2.5.49, hoot 455 → 375)**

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

### P4. 새 CPU + 새 칩 — **끝 (v3.0.15~v3.0.19, hoot 373 → 265)**

| 단계 | 항목 수 | 품 | 할 일 | 외부 코드 |
|---|---:|---|---|---|
| M37702 (M37710 계열) + C352 · C219 | 50 (System 11 12 · 22 17 · NB-1 10 · NA-1 11) | **XL** | 16비트 MCU 새로 + C352 (C140과 닮음) · C219 (C140 변형, 있는 `NamcoC140`에서) | MAME m37710 · c352.cpp · namcona1.cpp · namcos11/22.cpp, libvgm c352 |
| H8/3002 + C352 | 35 (System 12 32 · ND-1 3) | **XL** (C352는 위에서 재사용) | H8/300H 새로 | MAME h8 (h83002) |
| V30 / V35 + GA20 | 16 + WSR | L | x86 기계에 NEC 확장 명령, **M92 사운드 CPU는 암호화** (MAME irem_cpu 표), GA20 칩 S | MAME nec · irem_cpu.cpp · iremga20.cpp · m92.cpp, libwonderswan · ares (WSR) |
| 타이토 ZN · G-Net (ZSG2) | 7 | XL | MN10200 + TMS57002 DSP + ZSG2 — 맨 뒤 | MAME taito_zm.cpp · zsg2.cpp |

**P4 결과: 5단계, hoot 373 → 265** (예상 6~8단계 · 약 240). 단계마다 자세한 기록은 [`total-todo.md`](total-todo.md) 3절.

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

### P5. 메가드라이브 게임별 형식 100

| 단계 | 품 | 할 일 | 외부 코드 |
|---|---|---|---|
| U3-1 분류 | S | 100 형식을 사운드 엔진별로 (롬에서 SMPS · GEMS · 코나미 · 테크노소프트 · 팔콤 · Treasure … 서명 찾기) | — |
| U3-2 hoot.exe에서 진입점 | M | hoot는 형식 이름마다 드라이버 위치를 안다 → `_incoming/Hootarchive/hoot.exe` (Win32)를 capstone으로 보고 형식별 표 (주소 · 곡 요청 자리)를 뽑아 둠 | hoot.exe 자체 |
| U3-3 SMPS 68k (sonic1 · sonic2 · shinobi · ps2~4 …) | L | 68000 + Z80 + YM2612 + PSG (모두 있음), 엔진 하나에 게임별 표 | **SMPSPlay** (ValleyBell, 게임별 설정 · SMPS 해설), Sonic Retro 디스어셈블 |
| U3-4 나머지 엔진 묶음 | L × 여럿 | 엔진마다 | GEMS 해설 · 각 게임 디스어셈블, 귀 비교는 VGM 립 (project2612) |

**P5 합계: 약 6~10단계 (모르는 것이 가장 많음), hoot → 약 140**

### P6. modizer 큰 것 (hoot와 무관 — 원하면)

| 단계 | 품 | 외부 코드 |
|---|---|---|
| ASAP 형식 (CMC · RMT · TMC … M5-3) | M | asap.c (modizer) |
| SNDH · SC68 (M5-4, MFP 68901) | M~L | sc68 · libatariaudio (modizer), Hatari |
| SID (M5-5) | L | websid · reSID (libsidplayfp) |
| V2M | M~L | farbrausch fr_public (v2) |
| GSF (ARM7) — 사용자 표본 155곡 | XL | mGBA · libgsf (modizer) |
| SNSF (65816) · PSF/PSF2 · USF · 2SF · DSF · UADE | XL 각각 | highlyexperimental · lazyusf · vio2sf · uade (modizer) |
| 하지 않음 | — | Furnace · vgmstream · APE · FM 효과음 (EFC, 기준 없음) |

### P7. 마무리 품질 (예전 hoot H4~H7)

PC-88 남은 13 · OPNA ADPCM RAM, PC-98 86 PCM 보드 소리 (P86Chip 참고), 곡 길이 · 되풀이 감지 · 이동, 귀로 확인 (아케이드 · PC-98 · X68000), PC/AT 무음 6 · SB16 PCM, X68000 PCM8 (TRAP #2), TMS5220 · M72 DAC · uPD7759 마스터 모드. 실제 표본 귀 확인 (SAP · SGC · MGS · YM · QSF · EUP · AHX).

### 작업량 합계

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

## 3. 구해야 할 외부 코드 (이 PC의 `_incoming`에는 지금 Hootarchive만 있음)

| 소스 | 어디 | 쓰는 곳 | 라이선스 (옮기기 전 LICENSE 확인) |
|---|---|---|---|
| **MAME** | github.com/mamedev/mame | 거의 모든 아케이드 사운드 맵 (U1 · U4), 칩 c352 · iremga20 · x1_010 · ymz280b · rf5c400 · scsp · multipcm · vlm5030 · k005289 · zsg2 · namco WSG, CPU m37710 · h8 · nec (V30/V35) · irem_cpu (M92 풀기) · mn10200 | 파일마다 BSD-3-Clause 또는 GPL-2.0 (머리 주석) |
| **libvgm** | github.com/ValleyBell/libvgm | 같은 칩의 짧은 C 판 (C352 · GA20 · X1-010 · YMZ280B · MultiPCM · YMF278B …) — MAME보다 옮기기 쉬움, VGM 명령 규약 | 코어마다 다름 (MAME 유래 BSD · GPL) |
| **SMPSPlay** | github.com/ValleyBell/SMPSPlay | 메가드라이브 SMPS 게임별 설정 · 드라이버 해설 (P5) | 저장소 LICENSE 확인 |
| ymfm | github.com/aaronsgiles/ymfm | YMF278B (OPL4) FM 부분 | BSD-3-Clause |
| Furnace | github.com/tildearrow/furnace | 이미 MSM5232를 가져온 곳 — `src/engine/platform/sound/`에 c140_c219 · ga20 · x1_010 · namco WSG 등이 짧게 있음 | GPL-2.0 |
| Neko Project II kai | github.com/AZO234/NP2kai | PC-98 AMD-98 · 보드 동작 (U2-c) | 저장소 LICENSE 확인 |
| openMSX | github.com/openMSX/openMSX | MSX ASCII16 매퍼 등 | GPL-2.0 |
| DOSBox-X | github.com/joncampbell123/dosbox-x | PS/1 오디오 카드 | GPL-2.0 |
| PicoDrive | github.com/notaz/picodrive | Sega Pico | 비상업 조건 — 동작만 참고 |
| libxmp | github.com/libxmp/libxmp | 모듈 로더 (P2 m-3) | MIT (로더 파일 머리말 확인, `XmpLoaders.cs`에 허락문) |
| modizer-master | (회사 PC `_incoming`) | asap · sc68 · websid · highly* · libpixel · libkss mbm2kss · v2m | 라이브러리마다 |
| hoot 2001 소스 · hoot.exe | 회사 PC `_incoming/hoot code`, `Hootarchive/hoot.exe` | FM-7 팔콤 규약, 메가드라이브 진입점 (hoot.exe 역어셈블) | — |

- 이 PC에는 `modizer-master` · `hoot code` · `98fmplayer-master` · `pmdmini-master`가 없다 → 회사 PC에서 가져오거나, 그 단계는 회사 PC에서.
- 옮길 때 원칙 (modizer-plan 5절): 외부 패키지 없이 C#으로, 옮긴 파일 머리에 출처 · 라이선스, GPL은 동작 참고 위주. 칩 · CPU는 기준 프로그램 (`tests/refharness`)으로 원본과 대조하는 지금 방식을 그대로.

## 4. 작업 방식

- 단계를 끝내면 [`total-todo.md`](total-todo.md)의 지금 위치 · 단계 기록도 같은 커밋에.
- 단계 = 커밋 하나, `Directory.Build.props` 판 올림, README · 해당 plan 파일 · 이 파일의 체크 갱신, SelfTest 통과 후 커밋. 시작 전에 `git fetch` (두 PC).
- hoot 형식을 Playable에 더하면 푼 zip 표시 숫자를 올린다 (hoot-plan 5절). 단계 끝에 `docs/hoot-unplayable.py`로 줄어든 수를 1절 표에 적는다.
- 항목 수가 많은 묶음 (U1)은 MAME 맵을 표로 옮기는 반복 일이므로, 드라이버 파일 여러 개를 한 번에 읽어 배치 표를 만드는 쪽으로.
