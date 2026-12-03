# total-todo — 이어서 하기 위한 작업 기록

> [`total-plan.md`](total-plan.md)의 순서를 **실제로 진행하며** 남기는 기록. 토큰 · 세션이 끊겨도 이 파일만 읽고 다음 단계를 이어갈 수 있게 쓴다.
> 단계 하나를 끝낼 때마다: 이 파일의 "지금 위치" · "단계 기록"을 고치고 같은 커밋에 넣는다.

## 0. 지금 위치 (맨 먼저 읽기)

- 브랜치: `p1-u1a` (main에서 갈라짐, **push 안 함**). 단계마다 커밋 하나.
- 마지막 버전: **v2.5.17** (`Directory.Build.props`).
- hoot 재생 안 됨: **544** (`py -3 -I docs/hoot-unplayable.py` 맨 끝 "합계" 줄).
- 끝난 단계: U1-a (v2.5.15), U1-b (v2.5.16), U1-c (v2.5.17).
- **다음 할 일: U1-d YM3812 보드** (아래 3절 체크리스트). 그 뒤 U1-e → U1-f → … (total-plan 2절 P1 표 순서).
- 짬이 나면: f1gp2 · tharrier 무음 (3절 남김), U1-a2.

## 1. 단계마다 하는 일 (total-plan 4절 규칙 요약)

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
- `src/AdlibComposer.Android/%LOCALAPPDATA%` 폴더는 사용자 파일 — 지우지 말 것 (안드로이드 빌드는 임시 worktree에서).
- 포팅 코드 머리 주석에 출처 · 라이선스. GPL 코드는 동작 참고만.

## 2. 외부 코드 위치 (`_incoming/`, 커밋하지 않음)

| 폴더 | 쓰임 |
|---|---|
| `mame-master/src/mame/…` | 아케이드 보드 사운드 맵 · 칩 동작 (GPL-2.0+/BSD 섞임 — 맵은 사실 정보로 참고) |
| `libvgm-master` | VGM 칩 코어 (BSD 계열 많음) — OKI NMK112 읽기를 여기서 따름 |
| `hoot code` | hoot 원본 드라이버 규약 |
| `SMPSPlay-master` | 메가드라이브 SMPS (U3) |
| `pmdmini-master` · `98fmplayer-master` | PMD · PC-98 FM |
| **`modizer-master/libs/`** (2026-12-03 추가) | modizer 단독 형식 엔진: libxmp (모듈 로더 = m-3), libpixel (ORG = m-1), libkss (MBM = m-2), STSound (YM5/6), asap (SAP TYPE R), libvgm · libGME · libnsfplay · libnez · libfurnace · libsidplayfp · sc68 · uade · v2mplayer (V2M) · libopenmpt · highlyexperimental/theoritical (PSF/SSF) · libxsf · vio2sf · libwonderswan (WSR) · libgsf · libLazyusf · mdxplay · libpmdmini · libfmpmini · libeupmini · libpt3 · libzxtune · AHX · Adplug · gbsplay · libatariaudio · websid · libtim · libchpconv |

## 3. 다음 단계 체크리스트

### U1-d YM3812 보드 (12항목) — 다음
- 대상 (total-plan P1 표): toaplan snowbros · fireshrk · vimana · tekipaki · wardner · pipibibs, deniam16b × 2, crospang × 2, tecmo spbactn, yunsun16.
- 먼저: `py -3 -I docs/hoot-unplayable.py > unplay.txt` 뒤 `py -3 -I docs/hoot-chiplist.py unplay.txt _incoming/Hootarchive YM3812`.
- 기존 클래스: `HootToaplan` (토아플랜 1 · Twin Cobra, Z80 + YM3812), `HootYunsung` (Z80 + YM3812 + OKI). 배치가 많으면 `HootOpmBoard`에 YM3812 모드를 더하는 것도 방법 (U1-c의 Opn 모드처럼: 타이머 02h~04h, VGM 5Ah).
- MAME 맵 모으기: 하위 에이전트 (sonnet)에게 세트 이름 목록을 주고 "사운드 CPU 맵 · 포트 · 래치 방식 · IRQ · 칩 클럭 · OKI 뱅크 함수 원문"을 표로 받으면 빠름 (U1-c 때 24세트 5분).
- 기록: (아직 시작 안 함)

### U1-c 남김
- **tharrier 무음** (upl tharrier, archive tharrier, code "12" 64KB): 곡 명령 뒤 PC가 8248h (데이터 자리)에 붙어 8초 내내 그 PC만 셈 (`HOOT_PC=1`). 부팅: F3 ED 56 C3 9F 00, IRQ 38h = 포트 00h (YM 상태) bit0 보고 갈라짐. 같은 형식 manybloc은 소리 남 → 배치보다는 곡 데이터 · 뱅크 문제일 수 있음. 다음: 8248h로 뛰는 곳 찾기 (`HOOT_PCR=8000,8300`), MAME tharrier 사운드 롬 영역 (0x10000?) · 디코드 여부 확인.
- 못 한 것: nmk nmk004 × 3 (TLCS-90 MCU), upl ninjakid2 (MC8123 암호 — key 롬 있음), sega angelkds · spcpostn (포트 80h~83h 4바이트 우편함, hoot 명령 자리 모름), 타이토 L System (fhawk = pc060ha 통신 → HootTaito 방식, kurikint = MB8421 공유 RAM, flipull · cachat · horshoes · palamed = 소리가 메인 Z80), konami (bladestl · combatsc · ddribble · labyrunr = 메인 CPU 6809/6309 쪽, U1-e).

### U1-b 남김
- **f1gp2 무음** (type f1gp, archive f1gp2, code rom5.v4 128KB): 부팅 뒤 PC가 CCCC로 달아남, irq 28,621 / 8초, 쓰기 21. 확인한 것: 리셋 ED 56 F3 31 00 80 (SP 8000h), ISR 38h = YM 상태 포트 18h bit1로 타이머 A/B 갈라 27h에 1Fh/2Fh, NMI 66h = 7801h 고리 버퍼, 본 고리 9Fh (7A1Eh · 780Ch · 780Dh 플래그). BankMask=1 넣어도 같음. 다음: HootYm2610Board.Machine에 PC 세기 (HootOpmBoard의 `PcCount`처럼) 넣어 어디서 달아나는지 — 스택이 RAM 밖으로 가는지 (IRQ 중첩: ISR가 `ei` 뒤 `reti`, 타이머 주기가 너무 짧을 수 있음 → TimerAPeriod 계산 (144 × (1024−TA) / 8MHz)과 MAME ym2610 타이머 비교).
- taito spacegun · 2mindril: hoot 항목에 rom 없음 (titles만) → 재생 불가로 둠.
- taito bshark: code0 × 2 · code1 × 2 (Z 시스템), MAME taito/taito_z.cpp bshark 사운드 맵 확인 필요.

### U1-a2 (남긴 것, 우선순위 낮음)
- raizing batrider: 래치 둘 (MAME raizing.cpp `batrider_sound_z80_*`), OKI 둘 핀7 다름, Z80 32MHz/6.
- toaplan sstriker · kingdmgp: 명령이 공유 RAM (C000h~DFFFh 근처, 주소 미확인) — MAME raizing.cpp `raizing_sound_z80_mem` · `shared_ram`.
- raizing mahou × 2 (sstriker 같은 보드).

## 4. 단계 기록

### U1-c — YM2203 (+ OKI) 보드 (v2.5.17) 끝
- 방법: `HootOpmBoard`에 YM2203 모드. `Layout.Opn` (타이머 24h~27h 72 / 1152 분주, VGM 55h), `Ym2` (둘째 YM2203, 로그 chip 3, VGM A5h, 타이머 무시), `YmIo` (YM만 포트), `MemChips` (포트 보드에서 메모리로 받는 칩 자리), `BankWindow` (Mad Gear 5000h), `OkiPin7Low`, `Oki2SharesRom` (DJ Boy), `LatchOnYm2PortA` (Momoko), `YmStatus` (Mazinger 52h), `PcmShift` (Hotdog Storm 40000h), OKI 뱅크 `Nmk112` (포트 8개, 두 칩 모두 구절 표 페이징) · `HighPlus1` (tharrier). ROM 자리 (FixedEnd 아래) 메모리 쓰기는 버림.
- 20항목: 564 → 544. 시험 `--test hootopm` 49개 (tharrier 뺌).
- 알아낸 것:
  - Mazinger: 부팅 뒤 55h 인사 (NMI 1E2h에서 C001h = 0이면 55h를 기다림), 본 고리가 포트 52h (YM 상태 읽기)의 타이머 플래그를 폴링. IRQ 38h = RETI.
  - Hotdog Storm: 포트 30h 바이트 = 명령 종류 (73h · 6Dh = 음악 · 62h), 40h = 번호. hoot 코드 0x6D03은 위 바이트가 종류 → 30h에 위, 40h에 아래 (Metamoqester와 반대). hoot pcm offset 40000h = MAME 0.
  - NMK112 기본 page_mask = 두 칩 모두 페이징 (MAME nmk112.h `set_page_mask`는 반전 저장).
  - 하위 에이전트로 MAME 맵 24세트 정리 (사운드 CPU · 래치 · IRQ · 칩 · 뱅크 함수) → 그대로 배치로 옮김. 폴링 전용 (래치 IRQ 없음): nmk16 · lastduel · madgear · argus 계열 · momoko · skyfox. 래치 NMI: 케이브 · 카네코.

### U1-b — YM2610 보드 (v2.5.16) 끝
- 더한 것: videosystem fromanc4 (= Fromanc2 배치) · taotaido (= Aerofgt 배치, MAME 맵이 같음) · f1gp (새 F1gp: 뱅크 포트 00h · 0Ch, 영역 8000h부터, & 1) · pipedrm (새: 뱅크 04h & 1 영역 10000h, 명령 16h, 받음 17h, YM 18h, Z80 3.58MHz) · inufuku (새: 뱅크 00h, 명령 04h, YM 08h, Z80 8MHz), psikyo sengoku (새 Sngkace: YM 00h, 뱅크 04h, 명령 08h), easttechnology gigandes (`HootTaito.Handles`에 추가, HootSongs는 `driver == "taito" || HootTaito.Handles`). 572 → 564.
- `HootYm2610Board.Layout` 새 칸: `BankPort2`, `BankMask`. `HootTaito.Machine.KindByte` (곡 번호를 포트 2 · 3, 종류 바이트를 포트 0 · 1).
- 알아낸 것: Gigandes 사운드는 IRQ 안 씀 (38h = RETI), TC0140SYT 상태를 폴링. 포트 0 · 1 바이트의 bit4 = 0 음악 / 1 효과음 (10h로 보내면 조용), 그 뒤 포트 2 · 3에서 번호를 읽음.
- 시험 묶음: `--test hoot2610` (HootYm2610BoardTests.Archives 배열), `--test hoottaito` (Real 배열에 gigandes).

### U1-a — YM2151 + OKI Z80 보드 (v2.5.15, 커밋 87a3dda) 끝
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
