# modizer 형식 대조 · 재생 추가 계획 (2026-11-22, v2.3.39 기준)

> 전체 순서 (hoot 재생 계획과 합친 것)는 [`total-plan.md`](total-plan.md) (2026-12-02).

- 참고 소스: `_incoming/modizer-master` (iOS 재생기, C / C++ 라이브러리 약 40개를 묶음). 확장자 표 = `src/ModizerConstants.h`의 `SUPPORTED_FILETYPE_*`.
- 우리 원칙: **외부 패키지 · 네이티브 라이브러리 없이 C#으로 옮긴다** (README). 그래서 modizer 라이브러리는 "그대로 붙이기"가 아니라 **옮겨 쓸 참고 코드**. 품을 가르는 것은 줄 수보다 "필요한 CPU · 칩이 이미 있느냐"다.
- 우리에게 이미 있는 것: CPU = Z80 · 6502 · 6801 · 6809 · LR35902 · M68000 · SPC700 · x86(386 리얼 모드). 칩 = OPL2/3(Nuked) · OPN/OPNA/OPNB/OPN2 · OPM · OPLL · PSG(AY) · SCC · SN76489 · SAA1099 · POKEY · NES APU + 확장 · GB APU · HuC6280 · S-DSP · OKI 6295/6258 · uPD7759 · QSound(HLE) · SegaPCM · RF5C68 · K007232 · K053260 · K054539 · C140 · CUS30/15XX · ES5505 · Y8950 ADPCM.

---

## 1. modizer가 재생하는 형식 (재생 엔진별)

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

## 2. 우리가 재생하는 것 (Jukebox · `ChipSongs` · `SongFolder.SongExtensions`)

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

## 3. 비교 — modizer에 있고 우리에게 없는 것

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

## 4. 계획 (단계 = 커밋 하나 · 버전 하나 · SelfTest 통과, `step-commit` 규칙)

### M1 — 있는 CPU · 칩만으로 (S 위주, 먼저)
- [x] M1-1 GYM → VgmSong (v2.4.0, `GymFormat`)
- [x] M1-2 NSFE 청크 · NSF/GBS 곁 M3U 곡 이름 · 길이 (v2.4.1, `Nsfe` — m3u는 NSF · GBS 모두 이미 `NezM3u`)
- [x] M1-3 SAP (type B · C · D) — 6502 + POKEY, 곡 여럿 (`ChipSongs.multi`) (v2.4.2, `Sap` + TYPE S, STEREO = VGM 둘째 POKEY. TYPE R은 v2.5.32)
- [x] M1-4 MGS · BGM · OPX · MPK · MBM → KSS 이미지 (libkss 드라이버 바이너리를 리소스로, 라이선스 확인) (v2.4.3, `KssDrivers` — 드라이버는 저작물이라 사용자가 resource\kssdrv에 둠 (.bin 또는 libkss .h), 확장 I/O 끝 · 되풀이 감지. MBM은 v2.5.30 (`KssDrivers.Mbm` = mbm2kss.c 그대로, `Kss` 포트 FEh 뱅크 밖 값 = 본 RAM으로 돌아감). 실제 곡 파일로 귀 확인 아직, MSX-AUDIO ADPCM은 소리 안 남)
- [x] M1-5 SGC (SMS · GG · Coleco) — 다음에 hoot SG-1000 7항목에 같은 코드 (v2.4.4, `Sgc` — hoot SG-1000은 아직)
- [x] M1-6 LHA -lh5- 풀기 (Formats) → YM · VTX 재생 + LZH 압축 폴더 (todo 5장 항목 같이 닫음) (v2.4.5, `Lha` · `AyDumpFormats` + PSG, YM5/6 특수 효과는 v2.5.31 (`AyDumpFormats.YmEffects` — 타이머 걸음마다 AY 쓰기), VTX 스테레오는 남김)
- [x] M1-7 PSF 컨테이너 공통 (zlib · `_lib` · 태그 · 길이) + QSF (Z80 + QSound, CPS-2 코드 재사용) (v2.4.6, `PsfFile` · `Qsf`, 실제 QSF 표본으로는 아직 확인 못 함)

### M2 — AdLib 형식 (프로젝트 본업, AdPlug 참고)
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

### M3 — 일본 FM 드라이버 단독 파일 (98fmplayer = libfmpmini를 옮김, 원본 C를 컴파일한 기준 프로그램과 OPNA 쓰기 기록 대조 — `tests/refharness`)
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

### M4 — 소프트 신스 · 트래커 더
- [x] M4-1 AHX · HVL (v2.5.3, `Hvl` = hvl_replay.cpp 옮김 (읽기 · 파형 표 · play_irq · mixchunk, 셈 자리 넘침 그대로) + 스스로 도는 칩 `Hvl.Chip`, 확장자 .ahx · .hvl · .thx, 부곡 = "경로::번호". 기준 프로그램 `tests/refharness/hvl_harness.cpp` (zig c++) — 시험 곡 6개 (AHX 판 0 · 1, HVL 판 0 · 1, 4 · 6 · 8채널, 속도 배수 2 · 3, 부곡, 위치 뛰기 · 패턴 끊기 · F00 끝, 링 변조 · 팬 · EF1 · 하드 컷 · 음 늦춤 · 자르기 · 필터 · 사각 변조 · 잡음) 7가지가 60초까지 표본 하나까지 같음. 필터 표 만들기의 `mid += high × fre` · `low += mid × fre`는 FMA로 (modizer = clang ARM64, 기준 = zig 네이티브 모두 묶어 셈; 안 묶으면 몇 값이 1 다름). 원본 버그: 하드 컷 놓기 악기를 싣는 줄의 ECx는 0으로 나눠 멈춤 → C#은 0 (시험 곡은 피함). 실제 AHX · HVL 곡으로는 아직 못 들어 봄)
- [x] M4-2a PT3 (v2.5.4, `Pt3Format` = libpt3 pt3player.c 옮김 → AY 레지스터 프레임 → VGM (AY ×1 · ×2). 기준 프로그램 `tests/refharness/pt3_harness.c` (zig cc) — _incoming의 실제 PT3 8개 (zxtune 견본 3 · modizer 견본 5, 02TS 터보사운드 4 · 곡 안 터보사운드 1) 모두 3000 프레임 (60초) 레지스터가 같음. 곡 안 터보사운드 (머리 98번째 ≠ 공백)의 둘째 칩은 libpt3가 복사만 하고 내지 않음 → 여기서는 func_restart_music으로 세워 냄 (기준 프로그램도 같게 돌려 대조). 원본의 연산자 우선순위 버그 (엔벨로프 미끄럼 `(b0>>1) | 0xF0 + 미끄럼`)도 그대로)
- [x] M4-2b PT2 (v2.5.5, `Zx/ZxTracker` = zxtune 공통 틀 (TrackCursor = tracking.cpp: 줄 · 위치 · 템포 · 루프 자리 상태, TrackBuilder = aym_base_track.cpp: 프레임마다 쓴 레지스터 마스크, 음 표) + `Zx/Pt2` = protracker2.cpp 읽기 + pt2_supp.cpp 재생. 기준 프로그램 `tests/refharness/zxay_harness.cpp` = zxtune 소스 그대로 (형식마다 *_supp.cpp를 넣어 Factory → DataIterator), zig c++ · 따라온 boost. zxtune 견본 PT2 2곡 3000 프레임 (루프 넘어) 마스크 · 값 모두 같음)
- [x] M4-2c STC (v2.5.6, `Zx/Stc` = soundtracker_compiled.cpp 읽기 (표에 적힌 차례로 쓰는 패턴 · 표본 · 꾸밈만, 원본 프로그램 이름 표의 쉼표 빠짐까지) + soundtracker.cpp 재생 (표본 32줄 · 되풀이 커서, 엔벨로프 한 번 쓰고 0). 견본 STC 2곡 3000 프레임 같음)
- [x] M4-2d ASC (v2.5.7, `Zx/Asc` = ascsoundmaster.cpp 읽기 (Ver1 = .asc) + asc_supp.cpp 재생 (미끄럼 · 음 미끄럼 · 음량 미끄럼 · 표본 끊기 · 이어가기, 엔벨로프 톤 더하기 uint32). 견본 ASC 2곡 3000 프레임 같음)
- [x] M4-2e SQT (v2.5.8, `Zx/Sqt` = sqtracker_compiled.cpp 읽기 (주소 = 머리 표본 자리 − 10만큼 옮김, 채널 하나짜리 원 패턴) + sqt_supp.cpp 재생 (같은 위치끼리 묶어 위치마다 3채널 패턴으로, 효과 켠 채널만 템포 · 감쇠, 채널 C → A 차례). 견본 SQT 2곡 3000 프레임 같음 → M4-2 끝)
- [x] M4-3 AY (v2.5.9, modizer는 AY를 zxtune로 냄 → `AyEmul` = ay.cpp (곡 · 블록 · 0번지 IM1/IM2 재생기 · 메모리 채움) + ay_supp.cpp (Computer: 프레임마다 인터럽트 창 24틱 + Execute, PortsPlexer: ZX · CPC 자동, 비퍼) 옮김, Z80 = `Cpu/ZxZ80` (기존 Z80에서 갈라 z80ex처럼 접두어마다 한 걸음 · 표 T-state (`ZxZ80Timing` = opcodes/*.dat에서 생성) · EI/접두어 뒤 인터럽트 막음 · HALT · IM0/1 13T · IM2 19T). 프레임 끝 = zxtune Oscillator 고정소수 셈 그대로 (틱당 20105355/65536 · 213/65536 — 실제 프레임은 약 69,795틱). 기준 프로그램 `tests/refharness/zxay_emul_harness.cpp` (zxtune + z80ex 그대로) — 견본 5개 · 8곡 3000 프레임 포트 쓰기가 틱까지 같음. 소리 = 이 프로그램 AY 흉내 + 비퍼 (zxtune 소리 칩과의 크기 대조는 안 함))
- [ ] M4-4 모듈 로더: MTM · 669 · ULT · FAR · PTM · OKT · MED · AMF · DBM · GDM (libxmp 로더 → `ExtModule`)
- [ ] M4-5 ORG (Organya) · V2M — **ORG 끝 (v2.5.29, `Organya` = JTE ORG Player in_org.c (WTFPL, modizer libpixel) 옮김: 선율 Wave100 · 드럼 표본 34개를 `Resources/organya.bin.gz`로, 스스로 도는 칩. 16비트로 섞음 (원본 8비트 자름 대신), Org-03 드럼 = Org-02 표)**. V2M은 남김

### M5 — 새 칩 · 작은 새 기계 (hoot와 겹치는 것 먼저)
- [ ] M5-1 VGM 칩: YM2151 × 2 · GA20 · ~~MultiPCM · YMZ280B~~ · C352 · ~~YMF278B(ROM 필요)~~ — 각각 hoot 항목도 같이 엶 (v2.5.49: MultiPCM · YMZ280B · YMF278B · X1-010 VGM 재생 — P3 p3-f)
- [ ] M5-2 WSR (V30 + WS 음원) — x86 확장, M92 V35 준비
- [ ] M5-3 CMC · RMT · TMC 등 ASAP 네이티브 형식
- [ ] M5-4 SNDH · SC68 (MFP 68901)
- [ ] M5-5 SID (websid 기준으로 6581 · 8580)

### M6 — 큰 것 (나중에, 하나씩 따로 정함)
- [ ] SSF (SCSP — hoot Model 2A · 3과 함께) · SNSF (65816) · GSF (ARM7) · PSF/PSF2 · USF · 2SF/NCSF · DSF · UADE
- 하지 않음: Furnace · vgmstream · APE (칩 음악 재현이 목적이 아님)

---

## 4.1 진행 기록 · 이어 하기 (2026-11-23, v2.4.9)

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

## 5. 주의

- **라이선스**: Adplug · libxmp = LGPL, sidplayfp · uade · zxtune · Timidity = GPL, asap = GPL, 98fmplayer · libkss · webnez · eupmini 등은 단계마다 각 폴더의 LICENSE를 확인 (이 표는 기억 기준, 아직 대조 안 함). 코드를 옮길 때 줄 단위 번역은 원 라이선스를 따른다 → 옮긴 파일 머리에 출처 · 라이선스 적기, GPL 소스는 동작만 참고하고 다시 쓰는 쪽을 기본으로.
- **드라이버 바이너리** (MGSDRV · MPK · OPX4KSS · MBR, ASAP 내장 재생기, UADE 이글플레이어): 저작권이 원작자에 있음 → 앱에 넣을지 · 사용자가 넣게 할지 (`Defaults` 폴더처럼) 단계마다 정함.
- 안드로이드도 같은 `ChipSongs`를 쓰므로 Formats · Audio에만 넣으면 두 쪽에 다 들어간다. 무거운 흉내(xSF 등)는 안드로이드 속도 따로 확인.
- 표본 파일: Modland · HVSC · ASMA · SNDH · zxart (modizer 온라인 DB 목록 = `src/ModizerConstants.h` 앞부분) — 단계마다 표본 몇 개를 `D:\Retro` 쪽에 두고 SelfTest에 경로 옵션으로.
