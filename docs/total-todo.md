# total-todo — 이어서 하기 위한 작업 기록

> [`total-plan.md`](total-plan.md)의 순서를 **실제로 진행하며** 남기는 기록. 토큰 · 세션이 끊겨도 이 파일만 읽고 다음 단계를 이어갈 수 있게 쓴다.
> 단계 하나를 끝낼 때마다: 이 파일의 "지금 위치" · "단계 기록"을 고치고 같은 커밋에 넣는다.

## 0. 지금 위치 (맨 먼저 읽기)

- 브랜치: `main` (P1은 `p1-u1a`에서 했고 v2.5.33까지 main에 합친 뒤 지움, 2026-12-07). 단계마다 커밋 하나, push는 요청이 있을 때만.
- 마지막 버전: **v3.0.19** (`Directory.Build.props`).
- hoot 재생 안 됨: **276** (`py -3 -I docs/hoot-unplayable.py` 맨 끝 "합계" 줄).
- 끝난 단계: U1-a (v2.5.15), U1-b (v2.5.16), U1-c (v2.5.17), U1-d (v2.5.18), U1-e1 (v2.5.19), U1-e2 (v2.5.20), U1-e3 (v2.5.21), U1-f (v2.5.22), U1-g (v2.5.23) — **U1 끝**, U2-a (v2.5.24), U2-b (v2.5.25, dq1 · dq2 남김), U2-c (v2.5.26, rashin · burai · Dome · Laptick 남김), U2-d (v2.5.27), U2-e (v2.5.28) — **U2 끝**, m-1 ORG (v2.5.29), m-2a MBM (v2.5.30), m-2b YM5/6 효과 (v2.5.31), m-2c SAP TYPE R (v2.5.32), m-2d LZH -lh1- (v2.5.33) — **P1 끝**, U4-a 옛 tnzs 서브 CPU (v2.5.34), U4-b mexico86 · kage · halleys (v2.5.35), U4-c cybertnk · galastrm (v2.5.36) — **U4 끝**, m-3a MTM · 669 · ULT · FAR · PTM (v2.5.37), m-3b OKT · AMF · DBM · GDM (v2.5.38), m-3c MED MMD0~3 (v2.5.39) — **P2 끝**, p3-a SCSP · 세가 Model 2A · 3 (v2.5.40), p3-b RF5C400 · 코나미 Hornet · GTI Club (v2.5.41), p3-c MultiPCM · 세가 Model 1 보드 · System Multi 32 (v2.5.42), p3-d1 YMZ280B · 케이브 · Battle Bakraid (v2.5.43), p3-d2 X1-010 · 세타 계열 (v2.5.44), p3-e1 아케이드 YM2608 (v2.5.45), p3-e2 VLM5030 · 코나미 음성 (v2.5.46), p3-e3 K005289 · 코나미 gx400 (v2.5.47), p3-e4 YMF278B · 풍기 fg3 (v2.5.48), p3-f VGM 새 칩 (v2.5.49) — **P3 끝**, P2에서 넘어온 bshark · 같은 판 spacegun (v2.5.50).
- **다음 할 일: P4 이어서** — p4-a1 System 11 · 22 · NB-1 (v3.0.15) · p4-b System 12 · 23 · ND-1 (v3.0.16) · p4-c 아이렘 M92 (v3.0.17) · p4-d 타이토 ZOOM (v3.0.18) · p4-e 남코 NA-1 (v3.0.19) 끝. 남은 것: TMS57002 효과 (리버브 · 코러스, 선택), WSR (원더스완 형식, M5-2 — hoot 아님).
- 짬이 나면: msx dq1 · dq2 (U2-b 남김), pc98 rashin · burai · pc98dos amd98 Dome · pc88 Laptick (U2-c 남김), f1gp2 · tharrier · spbactn · aso 무음 (3절 남김), U1-a2.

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
- `src/AdlibComposer.Android/%LOCALAPPDATA%` 폴더는 사용자 파일 — 지우지 말 것. v3.0.13부터 csproj가 그 폴더를 항목에서 빼므로 (`DefaultItemExcludes`) 안드로이드도 이 작업 트리에서 바로 빌드된다 (`dotnet build src/AdlibComposer.Android -c Debug`, PowerShell).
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

### p4-e — 남코 NA-1 · NA-2 (C69 · C70 + C219) (v3.0.19) 끝
- 기판 `HootNamcoNa1.cs` (MAME namcona1.cpp): MCU 0800h 우편함 (68000 칸 4 쓰기 → IRQ0), 1000h C219 (LE), 2000h · 200000h 작업 RAM (바이트 주소 그대로 — MAME swapendian_int16은 낱말 → LE 변환일 뿐), 3000h RAM, C000h BIOS. 포트 4 bit 3 = 68000 리셋 풀기, 포트 5 bit 0 = bit 1. IRQ1 = 60Hz, 그때 F60h = 0 (MAME simulate_mcu). `Cpu/M37710.cs`에 `PortOut` 훅.
- hoot pcm = 68000 롬 공간 일부 (게임에 따라 프로그램 롬 ep0 또는 ep1, 200000h~ 데이터 마스크 롬) — hoot는 68000을 돌리지 않는 것으로 보임 (tinklpit · bkrtmaq는 게임 코드 롬이 빠짐). 그래서 라이브러리 흉내:
  ① 초기화 무늬 `33FC 001F 00EF FF1C 4238 0FBF` → 68000으로 세 번째 `move.b #3,$F72 · move.w #0,$3F8008` 뒤 bra까지 실행 (MCU 코드 조각 업로드, F60h 기다림). ② 적재: `move.b #n,$8F0` 앞 100h 안의 `lea/movea src,a0 · dst,a1 · move #n,d7` 블록 — 바퀴 수 (…FF면 n+1) × 고리 몸의 `22D8` 수 × 4 (긴 펼친 고리 = 4). 묶음은 롬 주소 차례, 겹치지 않는 블록만 보탬. 8F0h · 8F2h 값도 거기서. ③ 수직 귀선마다 FBFh 지움 · F72h bit 7 · 우편함 칸 4 (68000 vblank 처리). ④ 곡 = 요청 표 `move.w #(코드 << 8 | 40h),$08ss.w`에서 찾은 칸 (없으면 820h).
  - 순서 자료 뭉치: 머리 `xx00 xxxx xxxx 0000`, 12h부터 곡 코드마다 LE 포인터 (빈 곡 = 같은 포인터). knckhead는 장면마다 다른 뭉치를 실으니 곡이 든 묶음을 요청 때 골라 다시 실음. 프로그램 롬 없는 4항목은 `1200 … 0000` 머리 (1000h 경계)를 찾아 [Q − 50000h, Q + 10000h) → 20000h~ (다른 게임들의 배치와 같음), 초기화 업로드는 없이도 남.
  - xday2: hoot 목록은 dat2를 짝 · 홀 둘 다에 놓음 → dat3가 있으면 짝에 (MAME대로).
- 진단 (68000 전체 실행 시도 중 쓴 것): 68000 버스 (`Main68k`: 커스텀 키 · EEPROM · vreg · 레벨 4 인터럽트)는 그대로 둠. SelfTest `hootna1` (swcourt · knckhead · bkrtmaq; HOOT_SONGS · HOOT_PEEK · HOOT_WPEEK · HOOT_DIS 주소,개수,mx · HOOT_WATCH from,to[,pc] · HOOT_WR · HOOT_MAIL · HOOT_PC).
- 결과: 11항목 222곡 중 무음 knckhead 100h 넘는 코드 4개 (요청 방법 모름), fghtatck 0x13 (MCU 멈춤 — 데이터 롬만 있는 배치 짐작이 이 곡엔 틀린 듯), 거의 무음 fghtatck 0x15 · 0x1B · xday2 0x1C · 0x12 (짧은 효과 · 정비 모드로 보임). 넘침 몇 표본 → 레벨 0.8. 276 → 265. `HootArchive.Mark` → `94`.

### p4-d — MN10200 + ZSG-2 · 타이토 ZN · G-Net ZOOM 보드 (v3.0.18) 끝
- CPU `Cpu/Mn10200.cs` (MAME mn10200.cpp: 레지스터 · 더하기/빼기 플래그 · 인터럽트 그룹 1~10 ICRL/ICRH · 바깥 IRQ0~3 엣지/레벨 · 8비트 타이머 10 + 분주기 2 · 포트 · 내부 입출력 00FC00h~). 명령 몸통 `Cpu/Mn10200.Ops.cs`는 `docs/genmn102.py`가 MAME execute_run을 그대로 옮긴 것 (형변환 → S8/S16/U16, 정수 조건 → B()). 사이클 = 25MHz ÷ 4. 바깥 IRQ 핀은 높음에서 시작 (0이면 첫 IRQ0 떨어짐 엣지가 안 먹힘).
- 새 칩 `Chips/Zsg2.cs` (MAME zsg2.cpp: 48채널, 4바이트 → 4표본, 강조 필터 · 저역 필터 · 램프, 출력 4개). TMS57002 (리버브 · 코러스)는 안 옮김: 바로 출력 (2 왼 · 3 오른)만 내고, 계수 갱신 큐만 흉내 (안 빔 → IRQ1).
- 기판 `HootTaitoZoom.cs` (MAME taito_zm.cpp): ROM 080000h, RAM 400000h, ZSG-2 800000h, TMS57002 C00000h, 공유 RAM E00000h, 포트 1 = PLOAD · CLOAD. G-Net (taitogn.cpp)은 롬이 16비트 플래시 덤프라 워드마다 바이트를 바꿈 (pgmflash 첫 워드 · sndflash 머리말 항목 3Ch로 확인).
- 곡 요청 (raystorm 085130h 폴링 루틴을 추적해 찾음): IRQ0 → 깃발, 주 루프가 공유 RAM [80h + n + 3] == 55h를 보고 [80h + n] 명령 · [81h + n] 곡 코드를 읽고 55h를 지움, n += 4. 명령 01h = 곡 재생.
- SelfTest `hootzoom` (MN10200 · ZSG-2 자체 검사 + raystorm · raycris, HOOT_SONGS · HOOT_TRACE · HOOT_SET 칸=값 · HOOT_BOOT · HOOT_SEC). 7항목 133곡 중 무음은 "Stop" 5개와 raystorm 0x00 (타이틀, 드라이버가 곡 0을 멈춤으로 봄 — hoot 쪽 다른 경로 모름, 남김)뿐. xiistag은 hoot 목록이 Stop 하나. 넘침 없음, 꼭대기 0.1~0.83. 283 → 276. `HootArchive.Mark` → `93`.

### p4-c — 암호 V35 + YM2151 + GA20 · 아이렘 M92 · M107 (v3.0.17) 끝
- CPU: 새 코어 대신 있는 `Cpu/X86.cs` (286 리얼 모드)에 NEC 모드 `Cpu/X86.Nec.cs`: 명령 바이트 (접두어 포함, 피연산자 · 0F 둘째 바이트는 아님)를 표로 풂 (`OpcodeTable`), 0F 10h~1Fh TEST1 · CLR1 · SET1 · NOT1, ROL4 · ROR4, FINT (`Fint`), BTCLR (`SfrRead` · `SfrWrite`), BRKN · BRKS, AAM · AAD 즉치 무시. 명령 읽기는 `CodeRead` (V25는 명령을 늘 프로그램 공간에서 — FFFF0h 리셋 벡터가 SFR 창과 겹침). 레지스터 뱅크 명령 · 인터럽트는 세기만 (M92 15항목 모두 0). `Fetch16`은 이제 `Fetch8` 둘.
- 풀기 표 `Cpu/IremCpu.cs` (MAME irem_cpu.cpp, 모르는 칸 90h): hoot subtype 0 rtypeleo (firebarr도) · 1 inthunt · 2 gunforce · 3 bomberman · 4 lethalth · 5 dynablaster · 6 mysticri · 7 majtitl2 · 8 hook · 9 leagueman · 0Ah psoldier · 0Bh lethalth (gunforc2, MAME와 같게) · 0Ch dsoccr94.
- 새 칩 `Chips/IremGA20.cs` (MAME iremga20.cpp: 4채널 8비트, 00h = 끝, 표본율 = 클럭 ÷ 4).
- 기판 `HootIremM92.cs` (MAME m92.cpp sound_map): ROM 00000h~1FFFFh (code offset 0 = 짝, 1 = 홀), RAM A0000h~, GA20 A8000h (짝 주소), YM2151 A8040h · A8042h, 래치 A8044h (읽기 · 받음 쓰기), 답 A8046h, FFFF0h = ROM 1FFF0h. V35 = 바깥 14.318MHz ÷ PCK (PRC), 내부 RAM · SFR 창은 IDB (게임은 9Fh로 옮김), EXIC · TMIC · ISPR · FINT 우선도, 타이머 0 · 1 · 시간 기준. YM2151 타이머 플래그 → INTP0 (올라갈 때), 래치 → INTP1.
- 곡 요청 (gunforce 10ECh INTP1 처리 · 11DEh 큐 읽기를 `docs/necdis.py`로 역어셈블해 찾음): 래치 바이트는 A0280h 16칸 큐로; 드라이버는 00h를 받은 뒤부터 ([0319h] = FFh) 0 아닌 바이트를 명령으로 봄 → 00h 다음 곡 번호 (CPU가 받은 뒤 다음 바이트).
- 섞기: hoot 기본 opm_mix 120h · pcm_mix 2D0h = MAME 비 (0.4 : 1.0)라 기본값을 1로 보고 `OpmLevel` 0.75 · `PcmLevel` 1.2 (15항목 첫 곡 넘침 없음, 꼭대기 0.2~0.65).
- SelfTest `hootm92` (GA20 · NEC 자체 검사 + gunforce · rtypeleo, HOOT_SONGS · HOOT_PC · HOOT_PEEK · HOOT_WAV). 15항목 (16) 첫 곡 모두 소리, gunforce 11곡 모두 소리. 299 → 283. `HootArchive.Mark` → `92`.

### p4-b — H8/3002 + C352 · 남코 System 12 · System 23 · Super 23 · Gorgon · ND-1 (v3.0.16) 끝
- 새 CPU `Cpu/H8300H.cs` (손으로: 레지스터 · 깃발 산술 · 해독 (첫 낱말 표 + 둘째 · 셋째 낱말 맞춤) · H8/3002 내부 RAM FFFD10h~FFFF0Fh · 인터럽트 제어기 (h8h_intc: ISCR · IER · ISR · ICR 우선도, IRQ0~5 = 벡터 12~17) · 16비트 타이머 ITU 5채널 (GRA · GRB · 넘침 인터럽트, 맞으면 지움) · 포트 · SCI는 늘 보낼 수 있음 (SSR 84h)) + `Cpu/H8300H.Ops.cs` (MAME h8.lst에서 `docs/genh8.py`로 만든 명령 몸통 264개 — 손으로 고치지 말고 다시 만들 것). 역어셈블 `docs/h8dis.py` (h8make.py d h 표 + 바이트 뒤바꾼 롬).
- 기판 `HootNamcoH8.cs` (MAME namcos12.cpp sub_program_map · namcos23.cpp s23h8rwmap · namcond1.cpp h8rwmap): System 12 · 23 = ROM 000000h~ (16비트 바이트 뒤바꿈), 공유 RAM 080000h~, C352 280000h (25.4016MHz ÷ 288), IRQ1 = 수직 귀선 동안; ND-1 = 공유 200000h, C352 A00000h (24.576MHz), IRQ5 펄스. hoot type system12에는 System 23 · Super 23 · Gorgon도 들어 있음 (같은 사운드 지도).
- 곡 요청 (tekken3 4030h 프레임 순회 · 4184h 처리를 역어셈블해 찾음): 공유 0100h + 2 × 트랙 낱말 (빅 엔디언)에 4000h | 번호 (11비트) → 드라이버가 8000h | 번호로 바꾸고 088000h 표의 3바이트 포인터로 시작. S22 BIOS와 같은 남코 드라이버 계열. 트랙 0만 씀.
- SelfTest `hooth8` (CPU 자체 검사 + finlflng · abcheck, 진단은 hootc352와 같음 + HOOT_TRACE 한 명령씩). "===== … =====" 머리줄 곡은 건넘.
- 35항목 (33 zip) 첫 곡 모두 소리. 334 → 299. `HootArchive.Mark` → `91`.

### p4-a1 — M37702 + C352 · 남코 System 11 · System 22 · NB-1 (v3.0.15) 끝
- 새 CPU `Cpu/M37710.cs` (MAME m37710 그대로: M · X 깃발을 실행 중에 보는 한 분기표, B 누산기 42h 앞붙이, 89h 곱셈 · 나눗셈 · LDT · RLA, 블록 옮김, 내부 레지스터 포트 · 타이머 A/B (타이머 모드) · A-D · 인터럽트 우선도, 내부 RAM 80h~27Fh) + `Cpu/M37710Dis.cs` (진단 역어셈블러, MAME m37710op.h 표에서 뽑음). 새 칩 `Chips/C352.cs` (MAME c352.cpp v2.0), `Chips/C219.cs` (MAME c219_device — NA-1용으로 미리 만듦, 아직 안 씀).
- 기판 `HootNamcoC352.cs` (MAME namcos22 mcu_s22_program · namcos11 c76_map · namconb1): C352 2000h, 공유 RAM 4000h~BFFFh, BIOS C000h~ = bios 롬 C000h (pr1data.8k "S22-BIOS ver1.41" — 모든 게임 같음), 사운드 롬 200000h (System 11은 080000h · 280000h 거울), 포트 4 = 10h, IRQ0 · IRQ2 60Hz (반 프레임 어긋남). C352 클럭: S11 25.4016MHz, S22 24.576MHz, NB-1 24.192MHz, ÷288.
- 곡 요청 (BIOS D6F0h 순회 · D788h 처리를 역어셈블해 찾음): 공유 4000h + 2 × 칸 낱말에 4000h | 번호 (11비트), BIOS가 8000h | 번호로 바꾸고 210000h + [210000h] + 3 × 번호의 24비트 포인터로 시작. 칸 0만 씀.
- 사운드 롬 200000h = 5500h이면 BIOS가 200004h를 JSL (패치) — System 22 옛 게임 (ridgerac · gslugrsj 등)의 패치는 C74 내장 BIOS용이라 BE00h~BF78h에 코드를 베껴 ver1.41의 공유 RAM 점프표 (BEE2h~)를 덮고 C110h JMP (BF54h)에서 엉뚱한 곳으로 → 패치 표시를 숨김 (`HidePatch`).
- SelfTest `hootc352` (진단 HOOT_PC · HOOT_RAM · HOOT_PEEK 주소,길이 · HOOT_DIS 주소,개수 · HOOT_TRACE (엉뚱한 곳으로 뛸 때까지 한 명령씩) · HOOT_SONGS · HOOT_WAV). 첫 곡이 "Stop the Music"이면 건넘.
- 39항목 (S11 12 · S22 17 · NB-1 10) 첫 곡 모두 소리, tekken 52 · ridgerac 37 · gslugrsj 69곡 모두 소리. 373 → 334. `HootArchive.Mark` → `90`.
- 남김 **NA-1 11 (C69 / C70 "NSA-BIOS ver1.21" + C219)**: 사운드 자료가 68000 프로그램에 있고 68000이 작업 RAM에 옮겨 우편함 (800h~, 68000 쓰기 offset 4 → IRQ0)으로 명령; hoot는 게임마다 `subtype` (0~0Ah)으로 따로 다룸 → 68000까지 돌리거나 게임마다 HLE가 필요.

### bshark · spacegun — 타이토 Z 시스템 Battle Shark · Space Gun (v2.5.50) 끝 (P2 → P3 넘어온 것)
- 사운드 맵 (MAME taito/taito_z.cpp bshark_cpub_map): 사운드 Z80 없음 — 서브 68000 (CPU B, 12MHz)이 YM2610 (8MHz, 600000h~600007h 낱말 아래 바이트: 주소 0 · 데이터 0 · 주소 1 · 데이터 1)을 직접. ROM 000000h~07FFFFh (hoot code0 = 짝 바이트 c34_74 · 75, code1 = 홀 바이트 c34_72 · 73), RAM 108000h~10BFFFh, 메인과 나눈 RAM 110000h~113FFFh, 팬 400000h, 도로 칩 800000h, 수직 귀선 IRQ4 (HOLD). 40000Ah 읽기 (MAME도 모름)는 FFh.
- 곡 요청 (hoot.exe 타이토 Z 클래스: 형식 문자열 "spacegun" = 0 · "bshark" = 1, 4FEC50h에서 고름; 메모리 배열 +80000h = 100000h): 부팅 뒤 [112DC0h] = 3, [112E8Eh] = 00112E4Fh, [112E92h] = 00112E4Eh, [112E4Eh] = EFh. 명령 = [112E95h] (읽기 포인터 아래 바이트) + 1 (8Eh 넘으면 4Eh) 칸 = 112DFFh + 칸에 코드, [112E91h] = 칸.
- `HootTaitoZ.cs` (스스로 도는 칩, YM2610 = `OpnChip`, hoot opnb_mix). SelfTest `hoottaitoz` (진단 HOOT_PC · HOOT_RAM (나눈 RAM 읽기) · HOOT_REGS (YM2610 레지스터) · HOOT_SONGS · HOOT_WAV).
- spacegun (MAME spacegun_cpub_map: ROM 000000h~03FFFFh, RAM 20C000h~20FFFFh, 나눈 RAM 210000h~21FFFFh, TC0510NIO 800000h, YM2610 C00000h, 팬 C20000h, 총 E00000h, ADC F00000h — I/O 쓰기는 버림): hoot 롬 패치 B74h = 4E71h (8DBEh 깃발 검사 → 매 프레임 명령 처리), B9Eh = 60h (롬 합계 [3FFFCh] 없으면 0x82 프레임 뒤 리셋하는 곳을 건넘). 곡 = 한 프레임 동안 [210DC0h] 낱말 = 코드, 다른 프레임은 00EFh (명령 큐 20FC00h → C0h 이상은 따로). 부팅이 길어 (롬 합계 + RAM 시험, 곡 작업은 2.1초쯤부터) 2.5초 돌림.
- zip → hoot 항목: `HootArchive` `ArchiveRx` · `HootLists`가 `archive="…"`만 읽어 `archive = "…"` (빈칸)으로 쓴 21항목 (taito galastrm · raystorm · spacegun …, capcom 1942 · pokonyan, atlus pwrinst2, seibu cshooter, success psyvaria · psyvarrv, sunsoft ikki 등)이 zip을 열어도 안 보였음 → `\s*=\s*`.
- 곡마다 (8초): bshark 12 · spacegun 17 모두 소리 (봉우리 0.06~0.39 · 0.05~0.37). 375 → 373. `HootArchive.Mark` → `89`.

### p3-f — VGM 재생기에 새 칩 (v2.5.49) 끝 — P3 끝
- `Audio/VgmPcmChips.cs`: hoot 보드에서 쓰던 칩 엔진을 `ISoundChip`으로 감쌈 (칩 표본율 → 44.1kHz 선형 보간). 명령 · 블록 번호는 VGM 1.71 명세 (libvgm vgmplayer_cmdhandler 표로 확인, 코드는 안 옮김).
  - YMF278B: 머리말 60h, D0h pp aa dd (pp 0 · 1 = FM 뱅크, 2 = PCM), ROM 블록 84h (전체 크기 = ROM 크기), RAM 블록 87h는 ROM 뒤에 (MoonSound 방식 0; 방식 1 주소 바꿈은 안 함). FM은 49,516Hz로 보간해 섞음.
  - YMZ280B: 68h, 5Dh aa dd, ROM 86h.
  - MultiPCM: 88h, B5h aa dd (aa = 칩 포트 0 · 1 · 2), C3h cc ll hh 세가 뱅크 (cc 3 + ll bit3 꺼짐 = 1MB Model 1, 아니면 512KB 낮은 · 높은 Multi 32 — 100000h 위 주소를 읽을 때 바꿈), ROM 89h.
  - X1-010: D8h, C8h mm ll dd, ROM 91h.
- `VgmFormat`: 네 클럭을 읽고 "지원 안 함" 목록에서 뺌, 칩 이름 · HasOther. `VgmPlayer`: 칩 만들기 · 명령 · ROM 블록.
- 안 넣은 것: SCSP (VGM C5h — 68000 없이 레지스터만 오는 VGM은 드묾), RF5C400 · VLM5030 (VGM 명령 없음), K005289 (VGM 1.72 새 명령 42h · RAM C3h — 지금 VGM 판독기가 1.71 기준).
- SelfTest `vgmpcm`: 칩마다 합성 VGM (ROM 블록 + 키 켬) → 칩 이름이 요약에 있고 소리 남.
- hoot 항목 수는 그대로 375 (VGM만).

### p3-e4 — YMF278B · 풍기 FG-3 Asura Blade (v2.5.48) 끝
- `Chips/Ymf278bPcm.cs`: ymfm_pcm.cpp (BSD-3, Aaron Giles) + ymfm_fm.ipp `attenuation_to_volume` · `attenuation_increment` 표를 옮김. 24채널, 표본율 = 클럭 / 768 (44.1kHz). 파형 머리 12바이트 (형식 8 · 12 · 16비트, 시작 · 되풀이 · 끝, LFO · ADSR · AM), 384번부터는 02h 헤더 뱅크. 엔벨로프 = 표본 둘에 한 번, TL은 키 켤 때 7Fh에서 표본마다 −38 / +19로 다가감 (02h bit0 = 바로), 팬 · 출력 채널 비트 (DO1), 의사 잔향, 메모리 읽기 · 쓰기 (03h~06h). 옥타브 −8 시프트는 ymfm에서 정의 안 됨 → 오른쪽 1.
- `Chips/Ymf278b.cs`: 포트 0 · 2 · 4 = FM 뱅크 0 · 1 · PCM 주소, 1 · 3 · 5 = 데이터, 읽기 0 = 상태, 5 = PCM 데이터 (02h는 | 20h). NEW2 (105h bit1) 전엔 PCM 쓰기 무시. FM = 이 저장소 `Opl3Emulator` (FM 표본율 클럭 / 684 = 49,516Hz로 보간 — 49,716Hz 칩을 이 비율로 돌려 음높이 맞춤). 타이머 (ymfm engine_mode_write): 04h bit7 = 깃발만 지움 (타이머는 그대로 돎), 아니면 bit6 · 5 = 깃발 지움, bit0 · 1 = 켬 / 끔, IRQ = 깃발 & ~(04h & 78h). 섞기 DO2 = (FM × F8h + PCM × F9h 표) / 2048 + DO1.
- `HootFuuki.cs` (MAME fuuki/fuukifg3.cpp sound_map): Z80 6MHz, ROM 0000h~5FFFh, RAM 6000h~6FFFh, 나눈 RAM 7FF0h~7FFFh, 8000h~FFFFh = srom 32KB 뱅크 (포트 00h), YMF278B 포트 40h~45h, IRQ = YMF (IM 1). 부팅: 사운드가 7FF0h = CDh를 쓰고 AEh를 기다림 → 바로 답함. 곡 = [7FF1h] 코드, [7FF0h] = A0h | 상위 (본 고리 0383h, 받으면 0으로; B0h · C0h · 7FF2h~ 효과음 칸은 안 씀). PCM ROM = pcm.u6 4MB.
- 처음엔 04h = 80h (IRQ 깃발 지우기)에서 타이머를 멈춰 박자가 안 갔음 → 위 ymfm 규칙으로 고침.
- SelfTest `hootfuuki`: 칩 (타이머 1 → IRQ · 80h로 지움, PCM 사각파 키 켬 → 소리, 끄면 조용) + asurabld 첫 곡 (진단: HOOT_ZIP · HOOT_SONGS · HOOT_PC · HOOT_WAV).
- 곡마다 (HOOT_SONGS, 8초): asurabld 41 모두 소리 (봉우리 0.12~). 376 → 375. `HootArchive.Mark` → `88`.
- ES5505 정리: 남은 안 됨 목록에 ES5505 항목 없음 (타이토 F3 · `Chips/Es5505`로 이미 됨) — 할 일 없음.

### p3-e3 — K005289 · 코나미 GX400 (Gradius · Galactic Warriors · Twinbee · Konami GT) (v2.5.47) 끝
- `Chips/K005289.cs`: MAME k005289.cpp (BSD-3, Bryan McPhail)를 옮김. 채널 2, 파형 PROM (채널마다 256바이트 = 32 표본 × 8), LD1 · LD2 = 주소 버스 12비트 (0FFFh − 주소 = 피치), TG1 · TG2 = 피치를 주파수로, 파형 번호 · 볼륨 = AY 포트. 클럭마다 걸음 → 구간 평균.
- `HootKonamiGx400.cs` (MAME konami/nemesis.cpp gx400_sound_map · sound_map): Z80 14.31818MHz / 8, AY-3-8910 × 2 (AY1 E006h · E106h · E086h, 포트 A 읽기 = 타이머 (사이클 / 512); AY2 E005h · E405h · E205h, 포트 A · B 쓰기 = K005289 채널 0 · 1), 래치 E001h (IRQ HOLD), LD1 A000h~AFFFh · LD2 C000h~CFFFh, TG E003h · E004h. 섞기 = hoot psgp_mix 80h · psgs_mix 5Fh · k5289_mix 100h.
  - Bubble System (gradius · gwarrior · twinbee · BIOS): 부트 ROM 0000h~1FFFh, 나눈 RAM 4000h~7FFFh, 수직 귀선 NMI. 부트 ROM이 램 검사로 4000h~7FFFh를 지우므로 1초 돈 뒤 버블 데이터 (바이트 엇갈림 둘, hoot bubble_offset부터 4000h바이트)를 옮기고 [4000h] = 1, 메인 ↔ 사운드 7FFCh 손잡기 대신 SP = 7FFAh · PC = 0220h (7E00h~ 지우기 → [4004h]로). IRQ는 0038h → [4002h].
  - Konami GT: ROM 0000h~3FFFh, RAM 4000h~47FFh, NMI 없음.
  - VLM5030 (8000h 음성 RAM)은 메인 CPU가 채우므로 뺌.
- SelfTest `hootgx400`: 칩 (사각 PROM → ±값, 주파수 = 클럭 / (32 × (피치 + 1))) + 실제 zip 5항목 첫 곡 (진단: HOOT_ZIP · HOOT_SONGS · HOOT_PC · HOOT_WAV).
- 곡마다 (HOOT_SONGS, 8초): gradius (BIOS 포함) 15 / 15, gwarrior 15 / 15, twinbee 15 / 16 (0x8A 조용), konamigt 7 / 7. 381 → 376. `HootArchive.Mark` → `87`.

### p3-e2 — VLM5030 · 코나미 Rock'n Rage · Double Dribble (v2.5.46) 끝
- `Chips/Vlm5030.cs`: MAME vlm5030.cpp (BSD-3, Tatsuyuki Satoh) + tms5110r.hxx `vlm5030_coeff` (디캡 계수표)를 옮김. 핀 RST (H→L = 매개변수: 2400 · 4800 · 9600bps 보간, 빠르기 8단, 피치 ±8) · ST (L→H = BSY 켬, H→L = 시작: 간접 = ROM 표 [래치 & FEh + (래치 & 1) << 8], VCU = 직접 주소) · BSY. 프레임 6바이트 (피치 5 · 에너지 5 · K1~K10 6 · 5 · 4 · 4 · 3 × 6비트), 첫 바이트 bit0 = 조용 / 끝. 유성 = 피치마다 펄스, 무성 = 잡음, 10차 격자 필터 / 512. 표본율 = 클럭 / 440.
- `HootKonamiVlm.cs` (스스로 도는 칩, 44.1kHz로 보간해 섞음):
  - Rock'n Rage (MAME konami/rockrage.cpp): MC6809E 1.5MHz, VLM 데이터 2000h · 바쁨 3000h · 핀 4000h (bit1 RST · bit0 ST), 래치 5000h (IRQ, 읽으면 내림), YM2151 6000h (IRQ 선 없음 — 프로그램이 상태 bit1 = 타이머 B를 돌려 봄), RAM 7000h. 곡 코드만으론 연주 깃발 ($7035)이 서지 않아 1/60초 뒤 3Ch를 더 보냄 (3Bh도 같은 소리).
  - Double Dribble (MAME konami/ddribble.cpp audiocpu_map): MC6809E 1.536MHz, 0000h~07FFh = 서브 CPU와 나눈 RAM: $0000 = 명령 코드 · $0001 = 새 명령 깃발 (사운드 CPU가 지움), $0002 · $0003 = 음성. 부팅 때 $0002 = 1 → 서브 CPU가 지우길 기다림 (흉내). YM2203 1000h (상태 = 타이머 깃발), SSG 포트 A 쓰기 = VLM 제어 (bit6 RST · bit5 ST · bit4 VCU · bit3 음성 ROM 64KB 뱅크), 포트 B 읽기 = 바쁨 (MAME처럼 임의 값), VLM 데이터 3000h.
  - 섞기: MAME 비율 그대로 크게 (YM2151 0.9 · VLM 1.8, YM2203 0.75 · VLM 3.0).
- SelfTest `hootvlm`: 칩 (유성 프레임 10 → 펄스, 끝나면 BSY 내림) + rockrage · ddribble 첫 곡 (진단: HOOT_ZIP · HOOT_SONGS · HOOT_PC · HOOT_RAM · HOOT_TRACE · HOOT_POST · HOOT_WAV).
- 곡마다 (HOOT_SONGS, 8초): rockrage 32 모두, ddribble 10 / 11 (0xFE Credit Inserted만 조용; National Anthem은 음성 7번). 383 → 381. `HootArchive.Mark` → `86`.
- 남음: jailbrek · yiear (사운드 CPU 없음 — 메인 CPU 게임 프로그램에 hoot 게임별 클래스), 이미 도는 hyperspt · trackfld · sbasketb · salamander 보드에 음성 더하기.

### p3-e1 — 아케이드 YM2608: Hatris · Tail to Nose · World Cup '90 (v2.5.45) 끝
- `HootYm2610Board.cs`에 YM2608 배치 셋 (`Layout.Opna`: VGM 0x56 · 0x57, rom type pcm = ADPCM 블록 81h, 리듬은 칩 안 ROM):
  - Hatris (MAME vsystem/pipedrm hatris_state): Z80 14.318MHz/4, ROM 0000h~77FFh, RAM 7800h, YM2608 포트 00h~03h (08h~0Bh 거울), 래치 04h, 받음 05h (bit0 읽기 · 쓰기 = 확인). MAME 주석대로 NMI 선 없음 → 프로그램이 받음 포트를 돌려 봄 (`NoNmi` · `PendingPort`).
  - Tail to Nose (MAME vsystem/tail2nos): Z80 5MHz, 래치 07h (NMI, 쓰기 = 받음), YM2608 쓰기 08h~0Bh, 읽기 18h~1Bh는 MAME에서 꺼 둠 (→ 0), 뱅크 8000h = YM2608 SSG 포트 B (레지스터 0Fh) & 1 × 32KB (영역 10000h부터, `BankFromSsgB`).
  - Tecmo World Cup '90 (MAME tecmo/wc90): Z80 4MHz, ROM 0000h~BFFFh, RAM F000h, YM2608 메모리 F800h~F803h · 래치 FC10h (`MemYm` · `MemLatch`, NMI).
- YM2608 29h (IRQ 켬) bit0 · 1을 따름 — 끈 타이머 깃발로 IRQ가 몰리던 것 (tail2nos 0x14) 고침.
- SelfTest `hoot2610`에 hatris · tail2nos · wc90. 곡마다 (HOOT_SONGS, 8초): hatris 4 · tail2nos 23 · wc90 37 모두 쓰기 있음 (tail2nos 0x0B만 FM · SSG 키 없음). 386 → 383. `HootArchive.Mark` → `85`.

### p3-d2 — X1-010 · 세타 계열 (v2.5.44) 끝
- `Chips/X1010.cs`: MAME x1_010.cpp (BSD-3, Luca Elia)를 옮김. 16음, 레지스터 8바이트씩: 상태 (bit0 키 온 · bit1 파형 · bit2 되풀이), 볼륨 (PCM) / 엔벨로프 번호 (파형), 주파수, 시작 · 끝 (PCM ×1000h). 파형 = 레지스터 공간 1000h~, 엔벨로프 = 0080h~. 표본율 = 클럭 / 512, 출력 = Σ 표본 × 볼륨 / 256.
- `HootSeta.cs`: hoot.exe 세타 클래스 (26게임 switch 표, 게임별 패치 · 지도 필드)를 옮김. 메인 68000 (16MHz, metafox · drgnunit · wits 8MHz) 게임 프로그램 + hoot 패치: 본 고리 = `bra *` (60FEh), IRQ 감싸개 (48e7…), E00000h 명령 처리기 → 게임의 소리 함수. 곡 요청 = E0000Dh에 코드, 그리고 예외 (처리기로). 지도: RAM (게임별 900000h · F00000h · 100000h · 200000h), ROM 2MB (LOAD16_BYTE 짝 · 혼자면 낱말 바이트 바꿈), 확장 E00000h 4KB, X1-010 (100000h · C00000h · D00000h). IRQ = 수직 귀선 60Hz (레벨 = 감싸개를 가리키는 벡터) 또는 uPD71054 카운터 0 (1MHz 셈, madshark · magspeed C00000h · msgundam D00000h, 레벨 4).
- 섞기: X1-010 표본을 44.1kHz 구간마다 평균, pcm_mix / 100h.
- SelfTest `hootx1010`: 칩 (PCM 사인 244Hz · 왼쪽만 · 끝에서 키 꺼짐 · 파형 + 엔벨로프) + daioh · madshark · metafox 첫 곡 (진단: HOOT_ZIP · HOOT_SONGS · HOOT_CODES · HOOT_PC · HOOT_WAV · HOOT_WAIT · HOOT_SECONDS).
- 곡마다 (HOOT_SONGS, 6초): atehate · metafox · drgnunit · stg · daioh · wits · madshark · magspeed · msgundam 154곡 중 153 소리 (metafox STOP만 조용). 395 → 386. `HootArchive.Mark` → `84`.
- 남음: blandia (hoot 표에 명령 처리기 없음, 게임의 소리 함수 [$300B1A]는 채널 0 효과음 하나만 — 곡 경로 못 찾음; MAME 표본 뱅크 500003h bit3~5 × 40000h), seta2 (grdians · gundamex · myangel · myangel2 — TMP68301 타이머 · 인터럽트 + X1 뱅크 8 × 20000h, hoot 패치는 풀어 둠), utoukond (Z80 + YM3438 + X1-010, 다른 클래스).

### p3-d1 — YMZ280B · 케이브 · Battle Bakraid (v2.5.43) 끝
- `Chips/Ymz280b.cs`: MAME ymz280b.cpp (BSD-3)를 옮김. 8음, 형식 1 = 4비트 ADPCM · 2 = 8비트 · 3 = 16비트 PCM, 시작 · 되풀이 시작 · 되풀이 끝 · 멈춤 주소 (니블 단위), 되풀이 (ADPCM은 첫 되풀이 시작의 신호 · 걸음을 기억), 멈춤에 닿으면 끄고 상태 비트 → IRQ (FEh 마스크 · FFh bit4), FFh bit7 = 키 온 켜기. 내부 표본율 = 클럭 / 192, 음마다 (fnum + 1) / 512 걸음으로 표본을 뽑아 앞 · 뒤 선형 보간, 끝난 음은 15/16씩 0으로 (MAME 램프). 상태 읽기 = 지움.
- `HootCave.cs` — 케이브 (driver cave): MAME atlus/cave.cpp 보드엔 사운드 CPU가 없다 → 메인 68000 16MHz 게임 프로그램을 돌림. hoot.exe 케이브 클래스 (형식 비교 순서 = 게임 번호, 게임별 switch 표)의 ROM 패치를 그대로 옮김: 본 고리 자리에 `lea $7F0000,a6; move #$2000,sr; 고리: tst.w (a6); bne; clr.w (a6); bra` + 코드 `move.w 4(a6),d0` → 게임의 소리 함수 (ddonpach는 깃발 둘: 7F0000h BGM · 7F0002h 효과음). gaia는 29CAh = RTS도. 우편함 깃발은 읽으면 0. 68000 clr.w는 읽고 쓰므로 (깃발이 tst와 clr 사이에 오면 지워짐) 요청은 CPU가 고리의 tst.w에 올 때 넣는다. 지도 (게임별, hoot와 같음): RAM 100000h (guwange 200000h · korokoro 300000h · crusherm 340000h), YMZ280B 300000h (guwange 800000h · korokoro · crusherm 240000h), IRQ 원인 800000h (guwange 300000h · uopoko 600000h · korokoro 1C0000h · crusherm 300000h; +4를 읽으면 수직 귀선 IRQ 지움), 나머지 읽기 FFFFh. 수직 귀선 = 15625 / 271.5 Hz, IRQ 레벨 1 (korokoro · crusherm 2), YMZ280B IRQ도 같은 줄. ROM = LOAD16_BYTE 둘 또는 낱말 바이트 바꿈 하나 (korokoro · crusherm). YMZ280B 16.9344MHz (gaia 16MHz).
- Battle Bakraid (driver eighting, MAME toaplan/raizing_batrider.cpp): Z80 5.333MHz, ROM 0~BFFFh, RAM C000h~, 포트 48h · 4Ah = 래치 (NMI 처리기가 (래치0, 래치1) 쌍을 C080h 큐에 넣음), 46h = NMI 지움, 80h · 81h = YMZ280B, IRQ 444Hz (RST 38h = 박자 셈). 곡 요청 = (1, 곡 코드) + NMI.
- 섞기: YMZ280B 내부 표본을 44.1kHz 구간마다 평균, pcm_mix / 100h (bbakraid 80h).
- SelfTest `hootymz`: 칩 (8비트 사인 441Hz · fnum 127 · 16비트 · 팬 1 · ADPCM 끝 IRQ) + ddonpachj · gaia · korokoro · bbakraid 첫 곡 (진단: HOOT_ZIP · HOOT_SONGS · HOOT_PC · HOOT_TRACE · HOOT_WAV · HOOT_WAIT · HOOT_SECONDS).
- 곡마다 (HOOT_SONGS, 6초): gaia 21 · korokoro 2 · crusherm 1 · uopoko 14 모두, guwange 141 / 142, bbakraid 17 / 18, ddonpach 160 / 256 (range 0~FFFh를 256까지 — 빈 코드). 402 → 395. `HootArchive.Mark` → `83`.

### p3-c — MultiPCM · 세가 Model 1 사운드 보드 · System Multi 32 (v2.5.42) 끝
- `Chips/MultiPcm.cs`: MAME multipcm.cpp + gew.cpp (BSD-3)를 옮김. 28슬롯 (슬롯 번호 0~31 중 7 · 15 · 23 · 31 없음), 악기 머리 12바이트 (시작 · 형식 bit22 = 12비트 · 되풀이 · 끝 · LFO · 엔벨로프), 앞 · 뒤 표본 선형 보간, 엔벨로프 4단 (키 비율), LFO, 총 레벨 보간, 팬 16단계 (8 = 끔, 7 · 9 = 한쪽 끔). 표본율 = 클럭 / 224 (10MHz → 44.64kHz). 표본 읽기는 `ReadByte` (보드가 뱅크).
- `HootSegaMultiPcm.cs` — 칩 셋 (YM3438 = `OpnChip` YM2612, MultiPCM 1~2)을 각자 표본율로 돌려 44.1kHz로 선형 보간해 섞음 (MAME 경로 크기: Model 1 FM 0.30 · PCM 0.5, Multi 32 FM 0.15 · PCM 0.35). YM3438 타이머 A · B와 상태 읽기는 보드가 셈.
- Model 1 사운드 보드 (MAME shared/segam1audio.cpp, type model2: vf · wingwar · daytona · vcop): 68000 10MHz, ROM 0~3FFFFh (낱말 바이트 바꿈) + 80000h~ 거울, UART C20000h (8251: 모드 → 명령, RxE = bit2, 받으면 IRQ2, 한 바이트 = 10비트 / 31250bps), MultiPCM C40000h · C60000h + 뱅크 C50000h · C70000h (100000h~1FFFFFh 창 = 1MB × 4), YM3438 D00000h (IRQ 선 없음), RAM F00000h. 곡 요청 = UART로 [pre_cmd (A0h)][코드 위 바이트][코드 아래 바이트] — Model 2 · 3 SCSP 드라이버와 같은 Ax 명령, 뱅크 10h = BGM. 드라이버는 키 온마다 C00001h (MAME에 없음)를 읽음 → 0.
- System Multi 32 (MAME segas32.cpp multi32_sound_map, type system_multi: orunners · scross · titlef · harddunk): Z80 8.05MHz, ROM 0~9FFFh + A000h 뱅크 (포트 A0h), MultiPCM C000h (뱅크 포트 B0h: 아래 3비트 = 100000h~, 위 3비트 = 180000h~, 512KB 단위, scross는 둘 다 아래 3비트), YM3438 포트 80h (타이머 → RST 38h), 공유 RAM E000h~. 드라이버 (넷 모두 같은 틀)는 MIDI 음원 (포트 F0h · F1h = 8251식 UART에서 받는 바깥 MIDI, MAME는 F1h만 더미) + 내부 시퀀서 둘: 본 고리 (orunners 41F2h)가 E700h · E800h를 보고 곡 표 (44DBh)로 시작. hoot 곡 코드 → E700h. 초기화 끝 = E740h ≠ 0. 노래는 팬 7 (한쪽)으로 한 캐비닛에 보내므로 모노로 섞음. System 32 쪽 (`HootSegaSystem18`)의 E000h 큐와 다름.
- SelfTest `hootmpcm`: 칩 (사인 446Hz · 옥타브 · 12비트 · 키 끄기 · 팬) + vf · orunners 첫 곡 (진단: HOOT_ZIP · HOOT_SONGS · HOOT_PC · HOOT_WAV · HOOT_WAIT · HOOT_SECONDS · HOOT_SLOTS).
- 곡마다 (HOOT_SONGS, 6초): 8게임 284곡 중 무음은 "Stop the Music" 여덟뿐. FM (YM3438) 키 온은 6초 안 어느 곡에서도 못 봄 — 이 드라이버들에서는 타이머로만 쓰는 듯. 410 → 402. `HootArchive.Mark` → `82`.

### p3-b — RF5C400 · 코나미 Hornet · GTI Club (v2.5.41) 끝
- `Chips/Rf5c400.cs`: MAME rf5c400.cpp (BSD-3)를 옮김. 채널 32 · 16비트 / 8비트 아래 · 위 · 음수 ^7FFFh · 엔벨로프 (MAME의 실험 표) · 팬 sqrt (47h 이상 = 0) · 볼륨 4.5dB/16 · 위치 읽기 (09h) · 바깥 메모리 쓰기. 표본 메모리 = 리틀 엔디언 낱말 (ROM_LOAD 그대로). 출력 0 · 1만 (효과 보냄 2 · 3은 보드가 안 이음).
- `HootKonamiHornet.cs` (MAME hornet.cpp · gticlub.cpp sound_memmap): 68000 16MHz, ROM 0~7FFFFh (낱말 바이트 바꿈), Hornet RAM 100000h · RF5C400 200000h (480000h · 4C0000h 쓰기 무시), GTI Club RAM 200000h · RF5C400 400000h, K056800 300000h 홀수 바이트, 타이머 켬 500000h (bit0 = 0) · 받음 600000h. IRQ1 = 128표본마다 (344.5Hz), IRQ2 = K056800.
- 곡 요청: gradius4 IRQ2 처리 (1040h)가 사운드 쪽 레지스터 4를 0으로 (받음) → 레지스터 0~3을 4바이트 큐 (100004h~, 색인 100404h)에 → 레지스터 4 = 1. 첫 바이트 FFh · FCh는 특수 명령. hoot 코드 0x01010000 = [01][01][00][00] (위 바이트부터). 부팅 = K056800 인터럽트가 켜질 때까지 + 적어도 1초 (켜기 전 요청은 사라짐).
- hoot pcm_mix (100h · 120h · 160h · 1B0h)를 출력 크기 (÷100h)로. thunderh는 taito.xml에 있지만 driver = konami gticlub.
- SelfTest `hoothornet`: 칩 (사인 441Hz · 빠르기 2배 · 8비트 · 키 끄기 · 팬) + gradius4 · gticlub 첫 곡 (진단: HOOT_ZIP · HOOT_SONGS · HOOT_PC · HOOT_WAV · HOOT_WAIT · HOOT_SECONDS).
- 곡마다 (HOOT_SONGS, 6초): 12게임 213곡 모두 소리 (최고값 0.05~0.67). 422 → 410. `HootArchive.Mark` → `81`.

### p3-a — SCSP · 세가 Model 2A · 3 (v2.5.40) 끝
- `Chips/Scsp.cs`: MAME scsp.cpp · scspdsp.cpp (BSD-3)를 옮김. 슬롯 32 · 엔벨로프 · LFO · FM 고리 버퍼 · DSP (128단계) · 타이머 A/B/C (표본 단위) · MIDI 입력 FIFO (MIBUF 읽기 = 한 바이트) · DMA. 인터럽트는 `IrqLines` 비트 (SCILV로 고른 수준, 68000 자동 벡터). 표본율 44.1kHz = 출력 표본 하나에 68000 256클럭.
- `HootSegaScsp.cs` (MAME model2.cpp model2_snd · model3.cpp model3_snd): RAM 0~7FFFFh (= SCSP 메모리), 레지스터 100000h (Model 3 #2 = RAM 200000h · 레지스터 300000h), 프로그램 600000h, 표본 800000h~ (Model 3 뱅크 = 400001h bit4). ROM은 낱말 바이트 바꿈. 리셋 때 ROM 처음 16바이트를 RAM으로.
- 곡 요청: 메인 → UART → SCSP MIDI 입력 (한 바이트 = 10비트 / 31250bps). 사운드 프로그램 (srallyc 600582h · vf3 600594h, 수준 3)은 MIDI를 큐에 넣고 본 고리에서 상태 위 4비트로 나눈다 — 8x · 9x · Bx · Cx · Ex = 트랙 (채널), **Ax = 소리 명령**: [A0h][뱅크][곡], 뱅크 10h = BGM (곡 수가 hoot 목록과 맞음), 11h~ = 효과음 · 목소리, 60h/70h~ = 체계 명령. 뱅크 표 두 모양 (srallyc · rchase2 = 긴 포인터 `0C00 0070 6400 … 49F9`, 나머지 = 낱말 오프셋 `0440 0010 2879`). hoot 코드 위 바이트 = 뱅크 (10h 이상 그대로: pltkids · vf2 1000h~, 아래면 10h + : gunblade · harley · lemans24 1xxh).
- 부팅: SCIEB에 MIDI가 켜질 때까지 + 적어도 4초 — manxtt는 MIDI를 켜고 MIBUF를 비운 뒤에도 muls 지연 고리 (6012F6h)를 돌고 큐를 다시 비워 3.6초 전에 보낸 명령은 사라짐.
- 출력 ×2 (`OutputGain`). hoot pcm_mix · pcm1_mix 옵션은 게임 사이 크기와 맞지 않아 안 씀. srallyc는 DSP 프로그램을 안 싣고 DISDL 3만 써서 작음 (메인 CPU가 음량 CC를 보낼 수 있음 — 확인 못 함).
- 곡 목록 (titlelist)이 없는 dirtdvls · magtruck · skichamp는 형식만 됨 (뱅크 10h에 17 · 30 · 20곡이 있음 — 목록을 만들면 들을 수 있음).
- SelfTest `hootscsp`: 칩 (사인 441Hz · 옥타브 · 8비트 · 키 끄기 · 타이머 A · MIDI FIFO) + srallyc · vf3 첫 곡 (진단: HOOT_ZIP · HOOT_SONGS · HOOT_PC · HOOT_DSP · HOOT_WAV · HOOT_PRE · HOOT_WAIT · HOOT_SECONDS).
- 곡마다 (HOOT_SONGS, 6초): 30게임 625곡 중 소리 없는 것은 정지 명령 둘 (vf2 1000h · rchase2 20h)뿐. 전체 SelfTest passed=1982 failed=0.
- 455 → 422. `HootArchive.Mark` → `80`.

### m-3c — MED · OctaMED (v2.5.39) 끝
- `XmpLoaders.Med`: libxmp mmd1_load (MMD0 · MMD1 · MMDC 압축) · mmd3_load (MMD2 · MMD3) · mmd_common (효과 번역 · 빠르기). 주문 = MMD0/1 playseq, MMD2/3 첫 PlaySeq. 블록 줄 수 그대로 (3200 · 9999줄까지).
- 빠르기: MED 틱 = 2.64 × 0.25 ÷ 빠르기 초 → XM BPM = 빠르기 × 10 ÷ 2.64 (33 → 125), BPM 방식 × 박자 길이 ÷ 4, 8채널 = 표 그대로. 255를 넘을 수 있어 재생기의 BPM 위 끝을 `Kind`가 있는 모듈만 1000으로.
- 표본 악기만: 옮김 36 + strans (MMD3 · 확장 표본 −24), MMD0~2는 3옥타브 감기 (확장 표본 5) → 악기의 `KeyNote`. 재생기는 이제 XM에도 KeyNote를 씀 (XM은 KeyNote = 음이라 그대로). 16bit · 스테레오 (왼 · 오를 섞음) · 긴 되풀이 (V7) · 핑퐁 · 끈 악기.
- 남김: 신스 · 하이브리드 · IFF 옥타브 악기 (소리 없음), 옛 MED2 · MED3 · MED4 (med2 · med3 · med4_load.c), hold · decay.
- SelfTest `xmp`에 MMD1 손 파일 (MED 음 13 = C-2 → 261Hz).

### m-3b — OKT · AMF · DBM · GDM (v2.5.38) 끝
- 같은 `XmpLoaders`에 더함: okt · amf · dbm · gdm 로더 (IFF 덩이 OKT · DBM = id + 크기 BE32).
- OKT: CMOD 나눈 채널 (4 → 최대 8), 7bit 표본 (방식 0 · 2)은 ×2, 효과 표 (아르페지오 3 · 4 · 5 → XM 0xx, 음 미끄럼은 버림). AMF: 트랙 표 (0 = 빈 트랙) → 패턴, 1.0 초기판 (되풀이 끝 없음) 검사. DBM: 악기 → 표본 (악기마다 KeySample), 볼륨 · 팬 봉투 (DBM 3은 팬 ÷ 4 + 32), 32bit 표본은 건너뜀. GDM: 채널 수 = 패턴 훑기, S3M식 잔 미끄럼은 XM E1x · E2x · X1x · X2x.
- SelfTest `xmp`에 형식마다 손으로 만든 파일 (C-4 → 261Hz) 넷 더함.

### m-3a — MTM · 669 · ULT · FAR · PTM (v2.5.37) 끝
- `Formats/XmpLoaders.cs`: libxmp `src/loaders` (MIT)의 mtm · 669 · ult · far · ptm 로더를 옮겨 `ExtModule` (XM 모델, IsIt = false, `Kind` = 형식 이름, Amiga 미끄럼)로. 표본마다 악기 하나.
- 음: libxmp 음 − 12 (libxmp C-5 = 61 = 표본 기준 빠르기 ↔ XM C-4 = 49). libxmp 효과 번호 0x00~0x21은 XM과 같고, 형식 고유 효과 (669 · FAR · ULT 빠르기, S3M · IT 빠르기 · BPM, 잔 미끄럼 …)는 `ToXm`에서 가까운 XM 효과로 (음 미끄럼 등은 버림). 칸에 효과가 둘이면 (ULT · 669 · FAR 끊기) 볼륨 칸 (C · A · 8) → 흐름 효과 (B · D · F) 우선.
- FAR 빠르기: libxmp far_extras (틱 = 4.01373 × 0.25 ÷ bpm 초)로 줄 길이를 구해 XM 빠르기 4의 BPM으로.
- 진짜 파일이 _incoming에 없어 SelfTest `xmp`는 손으로 만든 작은 파일 (형식마다 C-4 → 261Hz). 진짜 파일은 `--extsurvey` · `--extrender` 폴더로 확인.
- 확장자 목록: `ExtModule.Extensions`, FileBrowser `TrackerExt`, JukeboxView · SongFolder `SongExtensions`.
- SelfTest 전체 실행은 Program.cs의 `--test` 표와 따로 된 차례 목록을 돈다 — 새 시험은 두 곳 모두에 넣는다 (U4-c `hootctank`이 빠져 있던 것을 여기서 더함).

### U4-c — Cyber Tank · Galactic Storm (v2.5.36) 끝
- `HootCyberTank` (MAME misc/cybertnk.cpp sound_map): 사운드 CPU는 **Z80 3.579545MHz** (계획의 "68000"은 틀림), 롬 0000h~7FFFh, RAM 8000h~9FFFh, Y8950 #1 A000h (읽기 = 상태) · A001h (쓰기 = 자료, 읽기 = 명령 래치), #2 C000h · C001h, A005h · A006h nop. 명령 = 래치 IRQ hold (처리기 0038h가 A001h → 9000h), 본 고리가 Y8950 #1 타이머 깃발로 박자.
- FM 둘 = YMF262 두 뱅크 (`HootSnkOpl`과 같음), ADPCM 둘 = `VgmSong.Y8950Rom` · 새 `Y8950Rom2` (pcm1 ss1 · ss3 / pcm2 ss2 · ss4), 재생기는 Y8950Adpcm 칩 둘 — 명령 DCh rr vv **칩 번호** (00 · 01).
- 곡 F7h~FEh (BGM 8) · 효과음 01h~25h 모두 소리 (`--test hootctank`, HOOT_SONGS=1).
- galastrm: zip에 c99-07~10이 생김 → 표본 형식 `pcms`를 pcm으로 (`HootTaitoF3`). 10곡 중 8곡 소리.
- 457 → 455. `HootArchive.Mark` → `79`.

### U4-b — mexico86 사운드 CPU · Legend of Kage · Halley's Comet (v2.5.35) 끝
- `HootTaitoOpn.Mexico86Sound` (MAME taito/kikikai.cpp sound_map): Z80 6MHz, 공유 RAM 8000h~A7FFh + A800h~BFFFh, YM2203 C000h (IRQ 안 이음), vblank IRQ. 명령 = 공유 RAM 한 바이트 (FFh = 빔) + EFh 소리 켬.
  - kikikai (a85-11): 부팅 롬 합 (0000h~7FFFh 합 = 0, 롬 그대로면 통과), 본 고리가 9FFFh ≠ FFh를 기다려 17D2h (타이토 큐) → 명령 9FFFh. (예전 메모의 9A9Dh는 깃발)
  - kicknrun (a87-06): IRQ가 다 함. 탐색으로 A700h (`HOOT_FROM=8000 HOOT_BOARD=m86`).
- kage (lkage a54-04, taito/lkage.cpp): 버블 보블 틀 — Z80 4MHz, RAM 8000h~87FFh, YM2203 9000h (IRQ → INT) · A000h, 래치 B000h, NMI 켬 B001h · 끔 B002h (처음 끔). `Layout.Opn2` (둘째 YM2203, 로그 chip 1, VGM bit30 + A5h). 예전 (HootCapcomOpn 배치)에 채널이 안 시작된 것은 **EFh 소리 켬**이 없어서.
- halleysc (halleys a62-13 · 14, benberob a26-12): taitosj 보드와 같은 배치 (YM2149 × 3 4800h~4805h, 래치 5000h + NMI, IRQ ≈ 36.6Hz) → `HootTaitoSj` (`Halleys`: RAM 2KB, DAC · 5001h 없음, 포트 쓰기 버림) + 부팅 뒤 EFh. 82곡 모두 소리.
- 462 → 457. `HootArchive.Mark` → `78`.

### U4-a — 옛 tnzs 보드 서브 CPU (v2.5.34) 끝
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

### m-2d — LZH -lh1- (v2.5.33) 끝
- lhasa `lib/lh1_decoder.c` (ISC, © Simon Howard)를 `Lha.Lh1Decoder`로 그대로 옮김: 고리 4KB (빈칸으로 채움), 314 코드 적응 허프만 (빈도 같은 마디 묶음 · 묶음 우두머리와 바꾸기, 뿌리 빈도 32K에서 다시 짬), 거리 = 위 6비트 (3~8비트 고정 표) + 아래 6비트, 복사 길이 = 코드 − 256 + 3.
- 시험: lhasa 시험 압축 파일 (`modizer-master/libs/libzxtune/libzxtune/3rdparty/lhasa/test/archives/`: lengths 0 · 1 · 64K · 1M · 2M, LHarc 1.13 lh1 · long, 아미가 · OS/2) 8항목 CRC-16 모두 맞음.

### m-2c — SAP TYPE R (v2.5.32) 끝
- **ASAP 6.0.1 (modizer asap.c)에는 TYPE R이 없음** (B · C · D · S만). 형식은 Furnace `src/engine/export/sapr.cpp` (GPL, 읽기만) 내보내기로 확인: 머리말 줄 (TYPE R, PAL/NTSC, FASTPLAY, TIME) → 빈 줄 → 재생 간격마다 $D200~$D208 9바이트 (STEREO = 18바이트, 둘째 POKEY $D210~).
- `Sap.ReadHeader`: 줄 끝을 하나씩만 건너뜀 (몸통 첫 바이트가 0Dh · 0Ah여도 됨), TYPE R이면 빈 줄 (또는 $FF $FF) 뒤가 몸통, `RFrames`. `RenderRegisters` = 바뀐 레지스터만 VGM BBh, SKCTL = 3 먼저. 길이 = TIME, 없으면 프레임 수 × 간격.
- 남김: 실제 TYPE R 곡으로 귀 확인.

### m-2b — YM5 · YM6 특수 효과 (v2.5.31) 끝
- STSound (GPL v2+) YmMusic.cpp `player` · `readYm6Effect`, Ym2149Ex.cpp `sidVolumeCompute` · `syncBuzzer*`를 **읽기만** 하고 `AyDumpFormats.YmEffects`로 새로 씀.
- 타이머 Hz = 2,457,600 / ({0,4,10,16,50,64,100,200}[분주 레지스터 bit5~7] × 카운트 R14 · R15). 프레임마다: SID · Buzzer 멈춤 → 그 프레임 코드로 다시 시작, 디지드럼은 끝날 때까지 (코드 있는 프레임마다 처음부터).
- VGM으로: 44,100Hz 걸음마다 바뀐 레지스터만 씀 (쉼은 모아서). SID = R8+v 음량 ↔ 0 (위상은 계속 이어짐), 디지드럼 = R7에 그 채널 톤 · 노이즈 끔 (9 << v) + R8+v = 표본 (4비트 속성이면 그대로, 8비트면 STSound 음량 표 >> 7에 가장 가까운 단계), 끝나면 그 프레임 끝까지 R7 끔 + 프레임 음량 (STSound와 같이). Buzzer = R13 = 모양 (R8+v 아래 4비트).
- 남김: Sinus-SID (STSound에도 없음), 실제 YM5/6 효과 곡으로 귀 확인 (sc68 · STSound 곡 모음이 있으면).

### m-2a — MBM (MoonBlaster 1.4) (v2.5.30) 끝
- `KssDrivers.Mbm(곡, MBK)` = libkss `src/kss/mbm2kss.c` (ISC, Mamiya mbm2kssx 바탕) 그대로: KSSX 머리 + 200h 틀 (3E00h, init 3E40h, play FD9Fh = H.TIMI) + MBR143 ("AB"부터, 머리 16바이트를 MBPLAY · MBKLOAD · MBMLOAD 점프로) + MBK (8038h) + 곡. 뱅크: MBK 있으면 4~6 (표본 4 · 5, 곡 6), 없으면 6 하나, MBKLOAD = RET. 장치 "2" = MSX-AUDIO + MSX-MUSIC.
- 드라이버 = `resource\kssdrv`의 mbr143.001 / .bin / .h (libkss modules/drivers/mbr143.h). MBK = 같은 이름 → 곡 0x140 이름 (같은 폴더, 대소문자 무시).
- **`Kss` 고침**: 포트 FEh (16KB 뱅크)에 뱅크 밖 값 = 본 RAM 쪽 2 (8000h~)로 돌아감 (libkss vm.c `MMAP_select_bank(…, VM_MAIN_SLOT, 2)`). 전에는 무시 → MBM 틀이 곡을 본 RAM으로 옮기는 것이 깨짐. 본 RAM 쪽은 `SelectPage2`가 따로 간직.
- 남김: MSX-AUDIO ADPCM (MBK 표본) — VGM Y8950 (0x5C)은 FM만. 실제 MBM 곡이 없어 귀로 들어 보지 못함 (빈 곡으로 드라이버가 돌고 Y8950에 씀까지만).

### m-1 — ORG (Organya) (v2.5.29) 끝
- 원본: `_incoming/modizer-master/libs/libpixel` 안 JTE ORG Player v1.08 `in_org.c` (WTFPL v2). 선율 채널 0~7 = Wave100 (100 × 256, 부호 있음), 드럼 8~15 = 표본 (부호 없는 8비트, 22050 + pitch − 1000Hz).
  걸음 = tempo × 44100 / 1000 표본. 음 높이: 선율 2^(key/12 − 2.4) × (44100 + pitch − 1000) / 44100, 드럼 key / 28 × freq / 44100. 팬 L = min(1, 1.5 − pan/8), R = min(1, pan/8). 음량 = vol + 50, 표본 길이를 넘으면 3/4.
- 표본 묶음 = scratchpad `orgres.py`가 만든 `src/AdlibComposer.Audio/Resources/organya.bin.gz` ("ORGW", 개수, 표마다 길이 + 바이트, gzip). **csproj에 `WithCulture="false"` 꼭** — 이름 `organya.bin.gz`의 "bin"을 문화권으로 보고 위성 어셈블리 (`bin/AdlibComposer.Audio.resources.dll`)로 빼 버림.
- 다른 점: 16비트로 섞음 (원본 8비트 자름 대신 ×128), Org-03은 Org-02 드럼 표. 길이 = 되돌이 끝 + (끝 − 시작), 되돌이 안에 음표 없으면 되돌이 시작 (0이면 마지막 걸음 + 2초)에서 끝.
- 시험 `--test org` (메모리에 만든 Org-02 · Org-01 곡). 실제 .org 파일로는 아직 안 들어 봄.

### U2-e — 세가 피코 (v2.5.28) 끝
- xml = 롬 하나 + 곡 번호 range (81h~)뿐 → **hoot.exe 롬 CRC32 표**: 한 줄 1Ch바이트 (CRC32 · 03334AF7h · FFFFFFFFh · 드라이버 표 주소 · 요청 주소 아래 16비트 · FFFFFFFFh · 0), 파일 오프셋 4B1098h~4B1CA0h에 111줄 + 4B2090h 근처 등 (찾는 법: 롬 CRC32를 바이트로). **같은 표에 메가드라이브 게임 줄이 섞여 있음 → U3 (smd 게임별 형식)에서 SMPS 68k 게임은 이 표로 바로 될 수 있음.**
- 드라이버 표 주소 = 롬 안 SMPS 68k 점프 표 ("…BNK  S28" 이름표 바로 뒤): 주소 − 4 = BRA 초기화, 주소 = BRA 갱신 (화면마다), 그 뒤 포인터들 · 드라이버 RAM 바탕 (FFF000h, sonic gameworld = FF0000h). 요청 = 바탕 + 09h.
- 새 `HootPico` (`--test hootpico`, HOOT_SONGS=1 = 곡마다): 68000 (A7 = FFFE00h, 돌아올 자리 7FFFF0h로 JSR 흉내) — 초기화 한 번, 요청 바이트, 갱신 60Hz. PSG C00011h~ 홀수 바이트, 800012h 읽기 = 8000h (PCM 준비), 800010h = 3Fh, VDP 상태 = 3408h.
- 3 / 3, BGM · SFX 모두 PSG 소리. 472 → 469. `HootArchive.Mark` → `76`.
- 남김: PCM (800010h FIFO에 uPD7759 자료, 800012h 제어, IRQ3로 더 달라 함) — 지금은 쓰기만 셈 (`PcmWrites`). sonic gameworld 목소리 · 드럼이 빠짐.

### U2-d — FM-7 팔콤 · Ys (v2.5.27) 끝
- **fm7 · fm77av xanadu 2 · xanadu2 2, fm7 xanadu (PSG) 1 · xanadu2 (PSG) 1, mucomfm ysav 2 · ys 1** (9 / 9, `HootFm7.FalcomType`): 2001년 hoot 소스 없이 PATCH를 6809로 읽어 맞춤. PATCH가 FFxxh와 벡터를 덮음 → 리셋 벡터 (FFFEh)에서 시작.
  곡 코드 = prog (위 4비트) · bgm (4~11비트) · 깃발 (아래 4비트). FD80h 읽기 = 명령 (읽으면 비움), FD81h 쓰기 = 받음, FD82h = prog 번호 (0 = 멈춤), FD85h = 깃발 (xanadu bit0 싸움 · bit1 음식 없음, ys 곡 안 번호). FD83h · FD84h 쓰기 = prog · bgm 파일을 **Y 레지스터 주소에** (보통 Y = 쓴 값 × 100h, ys2만 Y = 8C00h · 값 = prog 번호). PATCH 앞 8바이트 × prog 표 (prog 쪽 · bgm 쪽 · 곡 번호 변수 · init · IRQ 처리기).
- 타이머: 팔콤 처리기는 FD03h를 읽지 않음 → 팔콤에선 타이머 IRQ를 받으면 내려가게, 그리고 OPN 타이머 IRQ (27h bit2 · 3)가 꺼져 있을 때만 (FD02h와 상관없이). xanadu2 OPN prog 1은 FD02h = 05h를 쓰지만 곡 박자는 OPN 타이머 B (IRQ마다 26h · 27h = 38h → 3Ah로 다시 걸기) — 2 ms 타이머까지 오면 4배 빨라짐. ys FM-7 prog 1~4는 FFE5h = 0 (PATCH가 지움) → PSG로 내고 2 ms 타이머로 박자, OMAKEP (prog 5)만 OPN.
- 남김: OPN 프리스케일러 (2Dh · 2Eh · 2Fh)는 아직 안 봄 (xanadu1 OPN이 2Dh · 2Eh = ÷3을 씀 → 박자 · 음높이가 다를 수 있음, 들어 볼 것).
- `HootArchive.Mark` `.fmopl_hoot74` → `75`. 481 → 472.

### U2-c — PC-98 · PC-88 (v2.5.26) 끝 (rashin · burai · Dome · Laptick 남김)
- **pc98vx amd98 5** (relics98 × 2 · zone_98 · mv1_98 · mv2_98): `Pc98Machine.Board.Amd98` — AY-3-8910 × 3 (1.9968MHz로 둠, `Chips/PsgTriple`). 포트는 위 바이트 00h (relics) · 38h (zone · mv1) 모두: D8h · D9h = 1 · 2번 주소, DAh · DBh = 자료 (읽기 = 레지스터). 3번은 1번 포트 B (R15) = 자료 버스, 2번 포트 B = BDIR · BC1 (43h = 주소 잡기, 41h = 쓰기, 40h = 쉼). 8253 DEh 제어 (B6h) · DCh 카운터 (3E80h) → IRQ3 (INT 0Bh). 칩 쓰기 = 기록 종류 5 (칩 × 16 + R).
  relics: 8253 0번에 제어 (36h)만 쓰고 카운터는 IRQ0 처리기에서 4000h를 넣음 → Amd98 판만 제어 뒤에도 그 전 값으로 계속 (hoot 동작). mv2_98은 zip의 코드 파일 이름이 PROG가 아니라 「完成」이라 빠짐 (YM2203 판도 같음).
- **pc98vx soundorchestra 3** (valis298 · alba2_98 · zan98): `Board.SoundOrchestra` = OPN 188h · 18Ah + YM3812 18Ch (주소 · 상태) · 18Eh (자료), 기록 종류 6, 칩 = `Chips/ChipStack` (OPN + OPL2, 둘째 칩 선형 보간). valis298 VIS는 IN 33h bit3 = 0이면 멈춤 길 (JZ $)로 → Sound Orchestra 판만 33h = 08h.
- **pc88 starship 1 · konami snatcher 1 · pc80sr opn 1**: 2001년 hoot 소스 (starship.cpp · snatcher.cpp)대로 하려 했으나 지금 zip의 PATCH는 hoot 포트 (IN 00h · OUT 01h) 판 → `HootPc88` 그대로. starship = init_pc 없으면 E000h (bgm → 4000h). konami snatcher = pc88 opna 항목과 같은 판: init_pc 4000h · mdata 0h · 3000h, bgm offset = 그림 안 바이트 자리 (MUSIC 0h · MUSIC2 E000h), 곡 코드 16비트 → code << 8 (123곡). pc80sr opn (Xanadu PC-8001mkIISR) = pc88 hoot 포트 그대로 (FDh~FFh = 음량 · 토글 명령).
- **남김 pc98 rashin 5 · burai 1**: 코드 파일 = AL 기능 번호 (0~6) 받고 IRET로 끝나는 끼어들기 처리기 (기능 0 = ES:AX · BX · CX 주소 돌려줌), bootcs · funcvect 옵션 없음 → hoot.exe 안의 rashin · burai 드라이버가 부르는 법을 x86 역어셈블로 찾아야 함.
- **남김 pc98dos amd98 Dome**: MUSIC.COM은 AMD-98 포트를 안 쓰고 OPN 188h의 SSG 포트 B (R15) bit6 · 7로 칩을 고르는 판 → hoot의 이 규약을 더 봐야 함. **pc88 8801-10 Laptick**: 드라이버가 AY를 (6B7Eh) 포트 (A0h · A1h)로, RTC (E6h ← 1)로 박자 — RTC를 켜도 곡 시작 뒤 AY 쓰기가 없음 (PATCH2 곡 표 = HL · DE · BC 값, 부를 곳 모름).
- `HootArchive.Mark` `.fmopl_hoot70` → `74`.
- 492 → 481. (`docs/hoot-unplayable.py`가 `(d == "X" && t == ...)` 조건을 그 드라이버만으로 읽게 고침 — 전엔 pc98dos amd98도 됨으로 셌음)

### U2-b — 작은 가정용 (v2.5.25) 끝 (dq1 · dq2 남김)
- **nichibutsu myvision 4** (새 `HootMyVision`, `--test hootmv`): hoot.exe 파일 오프셋 40EAB0h에 표 4줄 (10h바이트: CRC32 (롬 0000h~5FFFh, 빈 곳 0 — gomoku 16KB도 24KB로 셈) · play 주소 · 길이 10h · 시작 코드 포인터). 시작 코드 +00h init (게임 부팅 0044h와 같은 `LD A,FFh · LD (A7A0h),A · CALL 4800h · CALL 0347h`), +0Ch 요청 `LD (A7A0h),A`. 4800h = 소리 드라이버 틱 (IRQ가 부름). 시작 코드는 롬 밖 6000h에, 스택 A3E0h (게임과 같음).
- **msx ascii16 1** (fmpac_msx 견본 곡): `HootMsx`에 rom "rom" = ASCII16 카트리지 (6000h~67FFh · 7000h~77FFh 뱅크). fmpatch: H.TIMI → JP 411Fh, CALL 4113h (일터 3000h), 7000h ← 2 (곡 자료 뱅크), 명령 1 → IN 03h × 2로 표 (044Bh) → CALL 4116h. 5곡 OPLL 소리. 같은 zip의 winsltn fmbios도 그대로.
- **x1 opn 1** (x1ishtar): OPNX1.Z80이 OUT (C) BC = 00E0h 주소 · 상태 (bit7), 00E1h 자료, CTC 1FA0h. `HootX1` Opn: 00xxh 안 hoot 포트보다 먼저 봄, YM2203 4MHz. 곡 코드 아래 바이트 = bgm 번호 (16곡 소리). **FEh · FFh (효과음 12 · 보호 함정 #2)는 조용** — bgm을 안 싣고, 위 바이트 (효과음 번호)를 읽는 코드가 zip 안에 없음. CREDIT (00028408h)와 ROUND START (00000008h)가 같은 소리 — 위 바이트가 곡 안 위치일 수 있으나 읽는 곳 모름.
- **pcatdos ps1 1** (slphdps1_at): IBMCARD.DRV는 205h만 씀 → `PcAtMachine.Card.Ps1` = SN76496 205h 4MHz (DOSBox-X ps1_sound.cpp PS1_PSG_CLOCK). PcAtTests 실제 zip 목록에 더함.
- **남김 msx dq1 · dq2**: 이 hoot.exe에 dq 드라이버 · CRC 표 · 문자열 없음. 롬 (128KB · 256KB 메가롬)과 곡 코드만 — 게임 소리 드라이버 진입점과 요청 자리를 역어셈블로 찾아야 함 (이 PC에 Z80 · x86 역어셈블러 없음).
- `HootArchive.Mark` `.fmopl_hoot69` → `70`: v2.5.12 뒤로 Playable에 형식을 더하면서 안 올렸음 → 예전에 푼 zip 캐시는 U1 · U2 새 항목 (.hoot)이 안 생겼음.
- 499 → 492.
- 함께 고친 것: konami hustler (type hustler, U1-e3)는 롬 비트 바꿈 없이 돌려 0x050C에서 멈춰 무음이었음. U1-e3 시험은 같은 zip의 "[Frogger] Video Hustler" (type frogger, 비트 바꿈 → 소리 남) 항목을 골라 통과했던 것 — 표시 파일을 올려 캐시를 새로 풀자 hustler 항목을 골라 드러남. → hustler도 frogger처럼 앞 800h 비트 바꿈, 시험은 형식 = zip 이름 항목을 먼저 고름. 남김: hustler 80h~82h (Game Start · Clear · Ranking)는 쓰기 4개뿐 (조용).

### U2-a — SG-1000 (v2.5.24) 끝
- xml에 진입 주소가 없음 → **hoot.exe가 롬 CRC32 표를 가짐**: 파일 오프셋 4B754Ch부터 1Ch바이트 줄 191개 (CRC · 01h 00h · 스택 F380h · 시작 코드 놓을 자리 · play · 바이트 4개 · init · 길이 · 시작 코드 포인터 (.rdata VA)). 찾는 법: 롬 CRC32를 hoot.exe에서 바이트로 찾기. 같은 표에 SMS · GG 게임 줄도 있음 (hoot sms · gamegear 항목이 생기면 그대로 씀).
- 시작 코드는 대개 `ADD A,80h · LD (요청),A · RET`. 새 `HootSg1000` (표 7줄) → `Sgc.Render(Header)` 기종 3 (롬 0000h~BFFFh, RAM 8KB 반복, PSG 포트 40h~7Fh, SN76489AN). `--test hootsg`, `HOOT_SONGS=1`로 곡마다.
- 7 / 7, 모든 곡 소리 (6초 PSG 음량 쓰기). 506 → 499.
- 이 PC 파이썬에 capstone 없음 (x86 역어셈블 못 함) — 이번엔 필요 없었음.

### U1-g — 남코 WSG 메인 CPU (v2.5.23) 끝
- 새 `HootWsgMain` (`HootArchive.WsgMain` 집합 · `--test hootwsg`, 시험은 요청 없이 돌린 것이 조용해야 통과): 메인 롬을 통째로 돌림. 부팅 8초 (팩맨 롬 · 램 검사가 약 5초) 뒤 요청 비트를 켬.
- pacman · jrpacman: 요청 4ECCh · 4EDCh (00h~07h 음악), 4E9Ch (08h~), 4EACh (10h~), 4EBCh (18h~). IRQ 01B1h `jr nz`가 데모 (4E00h = 1)에서 4EACh · 4EBCh를 지움 → `jr`로 고침 (롬 검사에 걸리므로 Play 때 고침, 바이트 열로 찾음). jrpacman 롬 풀기 표 = MAME jrpacman.cpp (BSD-3).
- rallyx · nrallyxb (같은 형식 rallyx): 0000h = `jp 3800h` 자체 시험 → 시험 뒤 자리 0003h에서 시작 (시험을 돌리면 끝없이 다시 시작함, 원인 안 봄). IM 0 + 데이터 버스 F7h = RST 30h. 소리 드라이버 2400h, 요청 89F4h · 89F5h · 89F6h (번호 = 바이트 × 8 + 비트). IRQ가 크레딧 0이면 89F4h · 89F5h를 지우고 nrallyxb 데모는 제 소리를 켬 → Guard: Play 뒤 89F4h~89F6h는 PC 2400h~29FFh일 때만 써짐.
- 510 → 506.
- 남김: sega pengo · pengo2 (롬이 Sega 315-5010 암호 — MAME segacrpt_device 표를 옮겨야 함; MAME pengo.cpp 맵: ROM 0000h~7FFFh, RAM 8000h~8FFFh, WSG 9000h~901Fh, 래치 9040h~9047h (0 = IRQ 켬), 읽기 9000h DSW2 · 9040h DSW1 · 9080h IN1 · 90C0h IN0), namco pp · pp2 (hoot zip 없음).

### U1-f — Z80 + AY (v2.5.22) 끝
- `HootPsgBoard` 배치 8개 (9항목): tehkan bombjack (I/O 마스크 91h, 6000h 래치 읽으면 지움 · 폴링, NMI 60Hz), tecmo solomon (8000h = NMI, IRQ 120Hz), nichibutsu cop01 (포트 06h = 명령 << 1 | LS74 Q), magmax, tubep (포트 06h 래치 + 07h 받음, bit7 = 대기), tehkan swimmer · guzzler, jaleco fcombat, bootleg masao.
- Layout 새 칸: AddrMask, IoMask, RomMask, LatchReadClears, LatchPending7, LatchAckW, Ls74Hz. 메모리 래치는 Io 보드에서도 읽힘 (전에는 Io면 무시).
- 519 → 510.
- 남김 (무음 · 어려움):
  - calorie (MAME tecmo/bombjack.cpp calorie_audio_map, 롬 epr10075.4d 16KB, 맵 맞음): 메인 0100h~014Fh = `ei; halt; di; ld a,(C000h); jp 0104h`, IRQ 38h → call 0195h (채널 11개 루프, 8189h 번호). IRQ가 1번만 들어가고 02A4h~02D3h (채널 카운터 감소)에서 시간을 다 씀 → 8000h 채널 표가 틀렸거나 0104h 쪽 04D3h 명령 처리 확인.
  - mainsnk · canvas (snk/mainsnk.cpp): NMI 1493h가 A000h를 80AEh 링 ((8080h)&3Fh)에 넣고 C000h 읽고 RETN, IRQ 38h = `di; jp 14B6h`. IRQ 1950번 · 쓰기 8번뿐 — 링에서 꺼내는 주 루프 (0F6Bh, 0206h/022Bh)가 무엇을 기다리는지 확인.
  - pbaction (Z80 CTC 데이지 체인), toaplan tigerh · alcon · getstar · perfrman (메인 ↔ 소리 공유 RAM), 메인 CPU 소리: universal mrdo, capcom higemaru, taito arkanoid · chaknpop, nintendo popeye. 6502 / 6809 소리 CPU: dataeast btime · disco, capcom sonson, technos matmania · bigprowr. SN × 3: sega bankp · combh, starforce (VGM은 SN 둘).

### U1-e3 — 코나미 SN · AY (v2.5.21) 끝
- 새 `HootPsgBoard` (Z80 + AY · SN 범용, `HootArchive.PsgBoard` 집합 · `--test hootpsg`): circusc (SN 래치 A000h · A001h · A002h, 타이머 (사이클 >> 9) & 1Eh), mikie (SN 8002h · 8004h, #2 클럭 3.58MHz → 톤 주기 반으로), trackfld (SN 래치 A000h · C000h, 타이머 ÷1024 & 0Fh), hyperspt · sbasketb (SN 래치 E001h · E002h, 타이머 ÷1024 & 3). VLM5030 · DAC는 버림.
- `HootKonamiAy`: rocnrope (= timeplt_audio), hustler (frogger 맵, 롬 비트 바꿈 없음).
- 526 → 519. hoot 곡 목록이 `<range>`만 있는 항목 (trackfld · hyperspt)은 시험이 1~6을 씀.
- 남김: gyruss (AY × 5 + i8039 DAC), megazone (Z80 ↔ 메인 공유 RAM + i8039), 메인 CPU 소리: gberet · mrgoemon (Z80, SN = F200h 값 + F400h 쓰기, K005849 NMI 8번/화면), kontest (Z80, SN 00h · 04h), divebomb (Z80 셋, SN × 6), yiear · jailbrek · kicker (6809).

### U1-e2 남김
- K007232 × 2: chqflag (YM2151 IRQ → NMI, soundlatch2 data_pending = IRQ, A01Ch 확장 음량), ajax (B80Ch 확장 음량), spy (YM3812 IRQ → NMI), bottom9 (YM 없음, NMI 8번/화면 F000h로 켬) — VgmPlayer에 둘째 K007232 (이 프로그램 안 명령 DBh에 칩 번호) 필요.
- mainevt: uPD7759 9000h 포트 · E000h (bit1 /RESET, bit0 START 반전, bit2 NMI 켬) · D000h 바쁨 · F000h 뱅크 (bit4~5 = uPD 뱅크), NMI 8번/화면. YM 없음.
- 88games: uPD7759 × 2 (E000h bit2 = 칩 고름).
- rollerg: YM3812 C000h + K053260 A000h, NMI 무장 FC00h → `HootKonami53260`에 YM3812 필요.
- overdriv: 사운드 CPU 6809 (뒤로).
- 약함: weclemans 첫 곡 0xC2 쓰기 33 (K007452 넣었어도 같음, PC 00FEh에서 돎), glfgreat 첫 곡 쓰기 168 · pcm 1, blkpanther pcm 0 (YM만).

### U1-e2 — 코나미 K007232 · K053260 (v2.5.20) 끝
- `HootKonamiK007232.Layout` 새 칸: `RomEnd` · `RamStart` (Gradius III ROM ~EFFFh · RAM F800h), `BankWec`, `CodeBase` (Flak Attack hoot code 8000h → 0), `MathChip` (K007452 곱셈 · 나눗셈, 9000h). 배치: blkpanther · flakattack · weclemans · gradius3 · tmnt (= twin16 uPD 자리).
- `HootKonami53260`: type glfgreat — YM 없음 (opm 자리 FC00h로 비킴), K053260 F800h, NMI 무장 FA00h, `Tim2Period` (64 × 112 클럭마다 IRQ = 박자), 명령 = 포트 1이 바뀌면 포트 0을 읽음 (Play가 포트 1을 +1). NMI 처리기는 RETN만.
- 532 → 526. 시험 `--test hootk7232` (blkpnthr · mx5000 · wecleman · gradius3 · tmnt), `--test hootk53` (glfgreat).
- 주의: 이 두 파일은 CRLF로 저장돼 있음 (다른 파일은 LF) → 파이썬 치환은 `\r\n`을 `\n`으로 바꿔 고치고 되돌려 씀.

### U1-e1 — 코나미 K054539 (v2.5.19) 끝
- `HootKonami54539.Handles`에 dadandan · gaiapolis · polycomm · prmrsocr. `Machine.Prmrsocr` = K054539 E000h~E12Fh (E100h~ → reg 200h~). 536 → 532. 시험 `--test hootk54` Archives에 mmaulers · gaiapols · plygonet · prmrsocr.
- 주의: prmrsocr 첫 곡 0x01은 쓰기 104 · pcm 1 (짧은 효과음일 수 있음), mmaulers · gaiapols 첫 곡 pcm 3~4. 시험 기준은 통과.

### U1-d 남김
- **spbactn 무음** (tecmo spbactn): 배치 `TecmoPinballAction` (OKI F800h, YM F810h, 명령 FC20h NMI)는 HootOpmBoard에 있으나 `Playable`에서 뺌. 키온 없음, 쓰기 999. ISR 38h = OPL 04h에 81h 쓰고 FC00h 받음. NMI 66h = FC20h 래치를 F000h 큐에. 곡이 안 시작함 → 큐를 읽는 본 고리가 무엇을 기다리는지 (`HOOT_PC=1`) 보기.
- **aso 무음** (snk aso, code p7.bin 0 + p9.bin 8000h): 배치 `SnkAso`, `Playable`에서 뺌. IRQ 1번뿐. 부팅 F3 31 00 C8 C3 7E 00, 초기화 8Eh = F004h · F006h · E000h 읽고 `im 1; ei`, 본 고리 A4h = (C098h) bit7 기다림. IRQ 38h → 0505h: D000h 읽어 C0A6h, 0527h에서 F006h · F004h · F000h (YM 상태) 읽고 bit7 없으면 ret. 의심: YM 타이머가 첫 IRQ 전에 안 켜짐 → IRQ 선이 다시 안 섬 (IrqLine = timerFlags | latchFull). MAME snk.cpp aso의 YM IRQ · 명령 IRQ 합치는 방식 (`sound_status`) 확인.
- **logicpro 약함** (deniam16b): fm 0 · oki 1 (BGM 05 · 12 · 4f · 68). karianx는 소리 남. 시험 목록에서 뺌.
- **legion 약함** (nichibutsu cclimbr2 형식): 키온 9 (기준 바로 밑). 시험 목록에서 뺌.
- 못 한 것: toaplan wardner · pipibibs (공유 RAM 명령), fireshrk · vimana · tekipaki (HD647180 사운드 MCU), tecmo tbowl (YM3812 × 2 → VgmPlayer에 AAh 재생 필요 + MSM5205), konami rollerg · spy, technos spdodgeb · kuniokun (6809 계열).

### U1-c 남김
- **tharrier 무음** (upl tharrier, archive tharrier, code "12" 64KB): 곡 명령 뒤 PC가 8248h (데이터 자리)에 붙어 8초 내내 그 PC만 셈 (`HOOT_PC=1`). 부팅: F3 ED 56 C3 9F 00, IRQ 38h = 포트 00h (YM 상태) bit0 보고 갈라짐. 같은 형식 manybloc은 소리 남 → 배치보다는 곡 데이터 · 뱅크 문제일 수 있음. 다음: 8248h로 뛰는 곳 찾기 (`HOOT_PCR=8000,8300`), MAME tharrier 사운드 롬 영역 (0x10000?) · 디코드 여부 확인.
- 못 한 것: nmk nmk004 × 3 (TLCS-90 MCU), upl ninjakid2 (MC8123 암호 — key 롬 있음), sega angelkds · spcpostn (포트 80h~83h 4바이트 우편함, hoot 명령 자리 모름), 타이토 L System (fhawk = pc060ha 통신 → HootTaito 방식, kurikint = MB8421 공유 RAM, flipull · cachat · horshoes · palamed = 소리가 메인 Z80), konami (bladestl · combatsc · ddribble · labyrunr = 메인 CPU 6809/6309 쪽, U1-e).

### U1-b 남김
- **f1gp2 무음** (type f1gp, archive f1gp2, code rom5.v4 128KB): 부팅 뒤 PC가 CCCC로 달아남, irq 28,621 / 8초, 쓰기 21. 확인한 것: 리셋 ED 56 F3 31 00 80 (SP 8000h), ISR 38h = YM 상태 포트 18h bit1로 타이머 A/B 갈라 27h에 1Fh/2Fh, NMI 66h = 7801h 고리 버퍼, 본 고리 9Fh (7A1Eh · 780Ch · 780Dh 플래그). BankMask=1 넣어도 같음. 다음: HootYm2610Board.Machine에 PC 세기 (HootOpmBoard의 `PcCount`처럼) 넣어 어디서 달아나는지 — 스택이 RAM 밖으로 가는지 (IRQ 중첩: ISR가 `ei` 뒤 `reti`, 타이머 주기가 너무 짧을 수 있음 → TimerAPeriod 계산 (144 × (1024−TA) / 8MHz)과 MAME ym2610 타이머 비교).
- taito 2mindril: 예전엔 "rom 없음"으로 봤으나 rom 있음 (code d58-38 · 37, adpcma d58-11 — `archive = "…"` 빈칸을 못 읽은 탓). 2 Minute Drill 판은 아직 안 함. (~~spacegun~~: 같은 탓, v2.5.50 끝.)
- ~~taito bshark · spacegun~~: v2.5.50 끝 (위 "bshark · spacegun" 기록).

### U1-a2 (남긴 것, 우선순위 낮음)
- raizing batrider: 래치 둘 (MAME raizing.cpp `batrider_sound_z80_*`), OKI 둘 핀7 다름, Z80 32MHz/6.
- toaplan sstriker · kingdmgp: 명령이 공유 RAM (C000h~DFFFh 근처, 주소 미확인) — MAME raizing.cpp `raizing_sound_z80_mem` · `shared_ram`.
- raizing mahou × 2 (sstriker 같은 보드).

## 4. 단계 기록

### U1-d — YM3812 · YM3526 보드 (v2.5.18) 끝
- 방법: `HootOpmBoard`에 OPL 모드. `Layout.Opl` (3812 / 3526): 타이머 02h · 03h · 04h (T1 = 288 × (256 − v) / 클럭, T2 = 1152 ×), 04h bit7 = 플래그 지움 · bit6 · 5 = 가림 (공통 `TimerControl`로 바꿔 보냄), 상태 = bit7 IRQ · bit6 T1 · bit5 T2, VGM 5Ah / 5Bh (둘째 = +50h). 새 칸: `IrqHz` (주기 IRQ, 받으면 내림 — irq0_line_hold), `LatchClear` (읽으면 래치 0), `LatchAck` 읽기 (받음), `OkiBankShift`.
- 8항목: 544 → 536 (deniam16b · crospang · yunsun16 · snowbros · cclimbr2 형식). 시험 `--test hootopm` 실-zip에 karianx · crospang · heuksun · magicbub · snowbros · cclimbr2.
- 알아낸 것: Crazy Climber 2 사운드는 YM IRQ를 안 이음 — 8MHz / 2 / 512 주기 IRQ로 돎. Deniam OKI 뱅크 = 포트 07h 값 bit6.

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
