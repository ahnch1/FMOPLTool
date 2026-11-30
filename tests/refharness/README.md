# 기준 프로그램 (원본 C 드라이버로 레지스터 기록 만들기)

modizer 대조 M3 (일본 FM 드라이버를 C#으로 옮기기)에서, 옮긴 코드가 원본과 똑같이 움직이는지 보려고 쓴다.
원본 C (`_incoming/modizer-master/libs/libfmpmini`)를 그대로 컴파일하고, C# 쪽 `OpnaHost`와 같은 타이머 흉내
(55,467Hz 표본, 타이머 B = (256 − 값) × 16, A = 1024 − 값)로 돌려 OPNA 쓰기를 글로 낸다.

- 형식: 레지스터 쓰기마다 `레지스터 값` (16진, 소문자), 타이머 인터럽트마다 `i`. 윈도에서 C가 CRLF로 쓰므로 비교 전에 CR을 뺀다.
- C# 쪽 같은 기록: `AdlibComposer.SelfTest --fmptrace` · `--pmdtrace` (아래)

## FMP

1. `build_fmp.bat` (Visual Studio 2022 Build Tools, `/std:c11 /experimental:c11atomics` 필요) → `fmpref.exe`
2. `fmpref.exe 곡.OPI 출력.txt 120 [음색.PVI|-] [PPZ용.PVI|+]` — 되풀이 2번 또는 초까지. 다섯째 인자가 있으면 PPZ8 (진짜 `ppz8.c`)을 붙이고 호출을 `z…` 줄로 (C#: `--fmptrace 곡 출력 [초] [pvi|-] [ppz|+]`)
3. 2026-11-30: hoot zip 10개의 FMP 곡 230개 모두 120초까지 C#과 줄마다 같음. SelfTest에는 10곡 (60초)의 SHA-256만 넣었다 (`ModizerFormatTests.FmpRefs`).

## PMD

1. `build_pmd.bat` → `pmdref.exe` · `ppz8mix.exe`
2. `pmdref.exe 곡.M 출력.txt 120 [음색.PPC|-] [PPZ 묶음 (.PZI 또는 .PVI)]` · C# 쪽: `AdlibComposer.SelfTest --pmdtrace 곡 출력 [초] [ppc|-] [ppz]`. PPZ8은 늘 붙어 있다 (98fmplayer처럼).
3. 2026-11-30: hoot zip 36개의 PMD 곡 811개 모두 120초까지 원본과 기록이 줄마다 같음 (PPC 있는 zip은 PPC 넣고, PMD 아닌 .M 225개는 원본처럼 거부). 예외 1곡 (mjgensk1_98 MF98N03.M)은 원본 C가 음표 없는 되풀이에서 영원히 멈춤 → C#은 되풀이 안전장치로 그 파트만 끝냄 (멈추기 전까지는 같음). SelfTest에는 10곡 (60초, PPC 없이)의 SHA-256만 (`ModizerFormatTests.PmdRefs`).

## PPZ8

- 드라이버 호출: 위 기록의 `z…` 줄 (`zp 채널 음색` · `zs` · `zv` 음량 · `zf` 주파수 · `zl` 되풀이 시작 끝 · `zn` 팬 · `zt` 전체 음량 · `zo` 되풀이 음색). 2026-11-30: eveppz8_98 PMDPPZ 65곡 (EVE.PZI) · FMP 230곡 (`+`) 모두 120초까지 같음.
- 섞기: `ppz8mix.exe 묶음.PZI|PVI 출력.txt` (정한 순서의 호출 → 44,100Hz 3초 표본) · C#: `--ppz8mix 묶음 출력` (`Ppz8Chip`). EVE.PZI · MF.PVI 둘 다 표본 하나까지 같음.
- `ppz8.c`는 modizer 판이라 화면용 전역을 쓴다 → `ppz8_stub.c`가 자리만 만든다 (`_incoming/modizer-master/src/ModizerVoicesData.h` 필요).

## MSVC가 없으면 (zig)

`zig cc -O2 -std=c11 -I<SRC> -I<MZ> pmd_harness.c ppz8_stub.c <SRC>/fmdriver/fmdriver_pmd.c <SRC>/fmdriver/fmdriver_common.c <SRC>/fmdriver/ppz8.c -o pmdref.exe`
(SRC = `_incoming/modizer-master/libs/libfmpmini/libfmpmini`, MZ = `_incoming/modizer-master/src`, FMP · `ppz8_mixtest.c`도 같은 식). zig로 만든 FMP 기준이 MSVC 판 SHA와 같음을 확인했다.

이 폴더는 빌드에 들어가지 않는다 (참고용 소스).

## EUP (FM TOWNS, M3-4)

원본 = `_incoming/modizer-master/libs/libeupmini/libeupmini/eupmini` (C++). 소스는 그대로 두고 둘레만 바꿔 빌드한다 (zig, MSVC 없음):

```
SRC=../../_incoming/modizer-master/libs/libeupmini/libeupmini; MZ=../../_incoming/modizer-master/src
zig c++ -O2 -w -include eup_compat.h -I. -I$SRC/eupmini -I$SRC/mame -I$MZ eup_harness.cpp eup_opn2_log.cpp \
  $SRC/eupmini/eupplayer.cpp $SRC/eupmini/eupplayer_townsEmulator.cpp $SRC/eupmini/TownsFmEmulator2.cpp $SRC/eupmini/sintbl.cpp -o eupref.exe
```

- `eupref.exe 곡.eup 출력.txt 초 [출력.pcm]`: YM2612 쓰기 `뱅크 레지스터 값` (16진) + 틱마다 `t 표본수`, PCM만 섞은 44,100Hz 스테레오 16bit (`eup_opn2_log.cpp`가 OPN2 자리 — 쓰기를 적고 FM 출력은 0). 같은 폴더의 FMB · PMB를 곡 머리 이름으로 (곡 확장자가 대문자면 .FMB · .PMB).
- C# 쪽: `AdlibComposer.SelfTest --euptrace 곡 출력.txt [초] [출력.pcm]`. 시험 곡 만들기: `--eupmake 폴더` (EUPTEST0~4.EUP + glyph.FMB · albus.PMB 복사).
- `eup_compat.h` = BSD `u_char` · `u_int`. `operator new`를 0으로 채운 메모리로 바꿨다: 원본이 장치 velocity를 초기화하지 않아 첫 음 전에 CC7이 오면 쓰레기 값으로 TL을 쓴다 (소리에는 차이 없음 — 음을 낼 때 TL을 다시 씀).
- 진짜 칩 판 (FM + PCM 섞인 출력, 크기 비교용): `eup_harness.cpp eup_stub_full.cpp` + 원본 `opn2.c` · `mame/fmopn.c` (`zig cc -include stdint.h -DSNDDEV_SELECT -DSNDDEV_YM2612 -Wno-implicit-function-declaration`). `--eupfm 곡 출력.raw 초` (이 프로그램 YM2612만)와 RMS를 견주어 `EupPcmChip.FmBalance` (0.735)를 정했다.
- 2026-11-30: 시험 곡 5개 (실제 음색 glyph.FMB · albus.PMB) 모두 60초까지 기록 · PCM이 표본 하나까지 같음 → SelfTest `EupTests.Refs`에 SHA.

## PT2 · STC · ASC · SQT (zxtune, M4-2b~)

원본 = `_incoming/modizer-master/libs/libzxtune/libzxtune` (C++, boost는 같이 들어 있음). 플러그인 등록 틀 없이 형식마다 `*_supp.cpp`를 하니스에 넣어 그 Factory → Chiptune → DataIterator로 프레임마다 레지스터를 꺼낸다 (`CreatePlayerPlugin`만 자리). 필요한 소스 (src 기준):

```
binary/src/container.cpp debug/src/log.cpp formats/chiptune/aym/{protracker2,ascsoundmaster,sqtracker_compiled,soundtracker_compiled,soundtracker}.cpp
core/plugins/players/ay/{aym_base_track,aym_base_stream,aym_parameters,soundtracker,freq_tables}.cpp core/plugins/players/{tracking,iterator,module_properties,streaming}.cpp
formats/chiptune/{builder_meta_stub,builder_pattern_stub,metainfo}.cpp binary/format/{matching,scanning,composite,expression,grammar,lexic_analysis,static_expression,syntax}.cpp
tools/src/{crc,error,range_checker}.cpp tools/text/tools.cpp l10n/stub/stub.cpp parameters/src/container.cpp core/src/parameters.cpp
sound/impl/{render_params,parameters}.cpp formats/text/chiptune.cpp core/text/core.cpp
```

플래그: `zig c++ -std=c++11 -O1 -w -DMODIZER -I<Z> -I<Z>/src -I<Z>/include` (`MODIZER` = types.h의 rint32_t 정의). 물체로 만들어 두고 하니스만 다시 빌드.

- `zxayref 형식(pt2|stc|asc|sqt) 곡 출력.txt 프레임수`: 프레임마다 `f 마스크 r0 … r13` (16진, 마스크 = 그 프레임에 쓴 레지스터, 안 쓴 것은 00), `NextFrame(true)` (되돌아가며 이어서). 처음에 전체 프레임 수 · 루프 프레임을 찍음.
- C# 쪽: `--zxtrace 곡 출력.txt [프레임]`.
- 2026-11-30: PT2 · STC · ASC · SQT 견본 2곡씩 3000 프레임 같음 → SelfTest `ZxTrackerTests.Refs`.

## AY (ZXAYEMUL, zxtune + z80ex, M4-3)

`zxay_emul_harness.cpp` = `ay_supp.cpp`를 넣고 그 ModuleData · PortsPlexer로 Z80 (`devices/z80/z80.cpp` + `3rdparty/z80ex/z80ex.c`)을 돌리며 포트 쓰기를 가로챈다. 위 zxtune 목록에 더해 `devices/z80/z80.cpp formats/chiptune/aym/ay.cpp`, z80ex는 C로 따로:

```
zig cc -O1 -w -DZ80EX_API_REVISION=1 -DZ80EX_VERSION_MAJOR=1 -DZ80EX_VERSION_MINOR=19 -DZ80EX_RELEASE_TYPE='""' -I<stub> -I<Z>/3rdparty/z80ex -I<Z>/3rdparty/z80ex/include -c z80ex.c
```

(`<stub>/boost/detail/endian.hpp` = 빈 파일 — 새 boost에 없음, 작은 끝 그대로). 하니스는 `-I<modizer>/src`도 (ay_supp.cpp가 modizer 전역을 씀; 소리 칩 · 분석기 · 전역은 하니스에 자리).

- `zxayemul 곡.ay 출력.txt 프레임수 [곡]`: 프레임마다 `f 번호`, 포트 쓰기 `틱 포트 값` (Z80 3.5MHz 틱, 명령 시작 시각). `ZXAY_DEBUG=1`이면 프레임마다 인터럽트 창 뒤 `i 틱` · 끝 `e 틱`.
- C# 쪽: `--aytrace 곡.ay 출력.txt 프레임 [곡]` (같은 `ZXAY_DEBUG`).
- 2026-11-30: 견본 5개 · 8곡 3000 프레임 같음 → SelfTest `ZxTrackerTests.AyRefs`.

## PT3 (libpt3, M4-2a)

원본 = `_incoming/modizer-master/libs/libpt3/pt3player.c` (C, 그대로):

```
L=../../_incoming/modizer-master/libs/libpt3
zig cc -O2 -w -I$L pt3_harness.c $L/pt3player.c -o pt3ref.exe
```

- `pt3ref.exe 곡.pt3 출력.txt 프레임수`: 프레임마다 칩마다 `f 칩 [*] r0 … r13` (16진, `*` = 되돌아감). 칩 수 = func_setup_music 값, 곡 안 터보사운드면 func_restart_music(1)로 둘째 칩도.
- C# 쪽: `--pt3trace 곡 출력.txt [프레임]`.
- 2026-11-30: _incoming의 PT3 8개 3000 프레임 모두 같음 → SelfTest `Pt3Tests.Refs`에 SHA.

## AHX · HVL (hvl_replay, M4-1)

원본 = `_incoming/modizer-master/libs/AHX` (C++). 원본이 `../../../../src/ModizerVoicesData.h`를 가리키므로 MDX처럼 임시 폴더 `B/l1/l2/l3/AHX` + `B/src`:

```
zig c++ -O2 -w -include stdint.h -IB/l1/l2/l3/AHX -IB/src hvl_harness.cpp B/l1/l2/l3/AHX/hvl_replay.cpp -o hvlref.exe
```

- `hvlref.exe 곡 출력.pcm 초 [부곡] [AHX스테레오] [끌 채널 마스크]`: 원본 `hvl_DecodeFrame`을 초 × 50번 → 44,100Hz 스테레오 16bit (modizer처럼 `hvl_LoadTune(이름, 44100, 1)`).
- C# 쪽: `--hvlmake 폴더` (시험 곡 test0~2.ahx · test3~5.hvl), `--hvlpcm 곡 출력.pcm 초 [부곡] [AHX스테레오] [끌 채널 마스크(16진)]`.
- zig는 이 PC의 CPU를 대상으로 빌드해 clang이 `a += b × c`를 FMA로 묶는다 (modizer의 ARM64 빌드도 같음). `-ffp-contract=off`로 빌드하면 필터 표가 몇 값 다르다 — C#은 FMA 쪽 (`Math.FusedMultiplyAdd`)에 맞췄다.
- 2026-11-30: 시험 곡 7가지 60초 모두 같음 → SelfTest `HvlTests.Refs`에 SHA.

## MDX (mdxplay, M3-5)

원본 = `_incoming/modizer-master/libs/mdxplay` (C). 원본이 `#include "../../../../src/ModizerVoicesData.h"`로 modizer 폴더 밖을 가리키므로 소스를 임시 폴더 `B/l1/l2/l3/mdxplay`에 복사하고 `B/src`에 `ModizerVoicesData.h` · `ModizerConstants.h`를 둔다. `mdx_compat/`에 빈 `iconv.h` · `sys/ioctl.h`. pcm8.c는 PCM8 부름을 기록하려고 이름을 바꿔 따로 빌드:

```
M=B/l1/l2/l3/mdxplay
F="-O2 -w -include stdint.h -Wno-implicit-function-declaration -Imdx_compat -I$M -IB/src"
zig cc $F -c $M/pcm8.c -Dpcm8_note_on=real_pcm8_note_on -Dpcm8_note_off=real_pcm8_note_off -Dpcm8_set_volume=real_pcm8_set_volume \
  -Dpcm8_set_pan=real_pcm8_set_pan -Dpcm8_set_pcm_freq=real_pcm8_set_pcm_freq -Dpcm8_set_master_volume=real_pcm8_set_master_volume -o B/pcm8.o
zig cc $F mdx_harness.c $M/mdxfile.c $M/pdxfile.c $M/mdxmml_ym2151.c $M/mdx2151.c B/pcm8.o -o mdxref.exe
```

- `mdxref.exe 곡.mdx 출력.txt 초 [출력.pcm 또는 -] [PDX]`: OPM 쓰기 `w 레지스터 값` (16진), PCM8 부름 `pn 채널 음색` · `pf` · `pv` · `pp` · `pr` · `pm` (주 음량, 바뀔 때만), 틱마다 `t 템포 표본위치`, PCM8만 섞은 44,100Hz 스테레오 16bit (YM2151 자리는 쓰기를 적고 0을 냄). 원본 동기 판 (mdx_parse_mml_ym2151)과 같은 시간 격자 (틱 → µs 정수 누적 → 1ms = 44표본씩), 되풀이 페이드 끔. 원본 mdxfile.c가 `fopen "r"`이라 윈도에서는 `_fmode = _O_BINARY` (0x1A에서 읽기가 멈춤).
- C# 쪽: `--mdxtrace 폴더 출력폴더 [초]` (폴더 안 MDX 모두 + `list.txt` = 곡|PDX|이름; 기준 줄의 표본위치를 지우고 견줌), `--mdxpcm 기준기록.txt PDX 출력.pcm` (기준 기록의 PCM8 부름을 그 표본위치에 `Pcm8Chip`으로), `--mdxfm 곡 출력.raw 초` (이 프로그램 YM2151, 62,500Hz).
- 진짜 칩 판 (FM × 750/1024 섞인 출력, 크기 비교용): `-DMDX_REAL_OPM` + 원본 `mdx_ym2151.c`.
- 2026-11-30: hoot X68k zip 7개의 MDX 55곡 120초 기록 모두 같음, PCM8 곡 37개 60초 PCM 출력 모두 같음 → SelfTest `MdxTests.Refs`에 4곡 SHA. FM 크기: 6곡 RMS 비 (이 프로그램 ÷ 원본) 0.978~1.044 → `Pcm8Chip.FmBalance` = 1.
