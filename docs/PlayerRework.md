# Player Rework — hoot 기종 칩으로 MIDI · ROL 재생 (v3.0~)

> 소리 스타일 "8-bit" (GXSCC 방식 칩 MIDI 신디, `Audio/ChipMidiSynth*.cs`)를 hoot 작업으로 생긴 칩 · 보드로 넓히는 작업 정리.
> 진행한 것 (C0~C12, v3.0.0~v4.0.11)과 앞으로 할 것 (H: 듣고 다듬기). 단계 표 요약은 [chipmidi-plan.md](chipmidi-plan.md).
> 규칙: 단계 = 커밋 하나 (`chipmidi Cn: … (vX.Y.Z)`), `Directory.Build.props` 마지막 번호 올림, README 갱신, SelfTest 전부 통과 후 커밋.

## 1. 배경과 판단

- 소리 스타일은 원래 소리 (OPL FM · MT-32 곡은 MT-32 에뮬) · Windows 신디사이저 · Roland MT-32 · 8-bit 칩 (8종)이었다.
- 8-bit 칩 신디 = MIDI 이벤트 → 음 배정 · GM 16갈래 → 칩 레지스터. hoot용으로 만든 칩 (`Chips/`)은 거의 모두 `ISoundChip`
  (레지스터 쓰기 → 샘플)이라 같은 방식으로 붙일 수 있다 → **기술적으로 타당**.
- 칩 갈래별 난이도:

| 갈래 | 예 | 난이도 | 할 것 |
|---|---|---|---|
| FM | YM2151 · YM2203 / 2608 / 2610 · Y8950 · OPL4 FM | 쉬움 | GM 4연산자 음색 표 (메가드라이브 것을 OPN · OPM 공용으로) |
| PSG · 파형 메모리 | AY · SN76489 · SAA1099 · Pokey · 남코 WSG · K005289 · MSM5232 | 쉬움 | 파형 표 + 프레임 엔벨로프 + 노이즈 드럼 |
| 음높이 있는 PCM | SegaPCM · C140 · QSound · K007232 · K053260 · K054539 · RF5C68 · MultiPCM · YMZ280B · X1-010 · ES5505 · SCSP | 중간 | 합성 파형 · 드럼을 칩 형식으로 인코딩한 가짜 ROM |
| 고정 속도 ADPCM | OKI6295 · MSM6258 · uPD7759 · ADPCM-A | 드럼만 | 드럼 샘플 |
| 음성 | VLM5030 | 뺌 | — |

## 2. 진행한 것 (C0~C12)

| 단계 | 판 · 커밋 | 내용 |
|---|---|---|
| C0 | v3.0.0 `0eb2831` | 버전 3.0. 제목 표시줄 = `MainForm.AppTitle` ("FMOPL Tool v3.0.0", 페이지 이름이 붙는 제목도). 계획 문서 |
| C1 | v3.0.1 `2e9f6e4` | `ChipMidiSynth` 구조 정리: 코어 + 칩 백엔드. 기존 8종 출력은 샘플 하나까지 같음 (무작위 MIDI 이벤트 렌더 SHA-256 비교) |
| C2 | v3.0.2 `356b890` | **X68000**: YM2151 4MHz FM 8음 + PCM8 드럼 4음 (만든 드럼을 OKI ADPCM 15.6kHz로 인코딩한 PDX) |
| C3 | v3.0.3 `cfdc391` | **PC-98**: YM2608 FM 6음 (먼저) + SSG 3음, 드럼 = 칩 리듬 음원 (BD · SD · CY · HH · TOM · RIM) |
| C4 | v3.0.4 `577323f` | **네오지오**: YM2610 FM 4음 (칩 1 · 2 · 4 · 5번) + SSG 3음, 드럼 = ADPCM-A 6채널 (만든 드럼을 ADPCM-A로 인코딩한 ROM) |
| C5 | v3.0.5 `a7c7b04` | **캡콤 CPS-1**: YM2151 3.58MHz FM 8음 + OKIM6295 드럼 4음 (구절 표 + 7.6kHz ADPCM ROM). 공용 틀 `ChipMidiArcade.cs`: `OpmPcmBackend` · `PcmVoices`, OPM 음 쓰기 공용 (`OpmNoteOn` · `OpmWriteTone` · `OpmInit`, X68000도 이것을 씀). 샘플 드럼은 코어 드럼 엔벨로프가 끝나도 끊지 않음 (`DrumEnded`, 새 풍만) |
| C6 | v3.0.6 `d1530ae` | **세가 System 16 · Out Run**: YM2151 4MHz FM 8음 + 세가 PCM (31.25kHz 8비트) 멜로디 7음 + 드럼 6음. 멜로디 = 갈래 파형 한 주기를 되풀이하는 샘플 (주기 길이 512~4칸 중 음마다 속도 한계 안에서 가장 긴 것, 음높이 오차 1센트 안팎), 공용 `SampleBank` (`ChipMidiArcade.cs`) |
| C7 | v3.0.7 `0e096b4` | **코나미 GX (Xexex 계열)**: YM2151 4MHz FM 8음 + K054539 (48kHz 16비트) 멜로디 4음 + 드럼 4음. 걸음이 16.16이라 음높이 오차 없음, 샘플 = [빈 칸, 데이터, 8000h 끝] (칩이 걸음 뒤에 읽으므로). `SampleBank.Parts` · `Index` · `LengthOf`로 세가 PCM과 샘플 목록을 같이 씀 |
| C8 | v3.0.8 `c5ee17a` | **남코 System 1 · 2**: YM2151 3.58MHz FM 8음 + CUS30 파형 메모리 8음 (갈래 파형을 32칸 4비트로, 20비트 주파수) + C140 드럼 6음 (21.3kHz 8비트, 64KB 뱅크). 두 칩을 한 줄 음 칸으로 묶는 `SplitVoices`. `MaxTones` 15 → 24 (기존 출력 그대로) |
| C9 | v3.0.9 `e4778cb` | **PSG 갈래 셋** (`ChipMidiPsgFamily.cs`): 게임 블래스터 (SAA1099 둘: 사각파 9 + 드럼 3), 아타리 POKEY 둘 (16비트로 묶은 순음 3 + 8비트 드럼 2), 타이토 (MSM5232 8음 16' 발 + AY 드럼 3). 한쪽으로만 흔들리는 칩 출력은 직류 막기 (`DcBlock`, 보드의 결합 축전기처럼). AY × 3 (타이토 SJ)은 `psg` 풍이 이미 같은 짜임, 남코 WSG · K005289는 파형 메모리 방식이라 `namco` (CUS30) · `chip` (SCC) 풍이 대신함 |
| C10 | v3.0.10 | **PCM 웨이브테이블 둘** (FM 없는 보드, `OpmPcmBackend`에 OPM 클럭 0): 캡콤 CPS-2 (QSound 16채널 8비트 HLE: 멜로디 12 + 드럼 4) · 야마하 OPL4 (YMF278B PCM 24채널 16비트: 멜로디 18 + 드럼 6, 파형 머리 12바이트를 메모리 앞에). OPL4는 같은 채널을 다시 칠 때 키 놓음을 칩이 한 샘플 본 뒤 키를 누름. 드럼 크기 배율 `drumLevel` (CPS-2 0.6). 음 수 시험을 24음으로 |
| C11 | v4.0.10 | **풍 목록 묶기 · Piano 시험**: 8-bit 칸 20개를 묶음 셋 (`ChipMidiSynth.GroupOf` · `GroupName`: 가정용 게임기 · MSX / 컴퓨터 · 사운드 카드 / 아케이드 보드)으로, 화면 순서 `JukeboxSession.ChipStylesGrouped` (저장 순서 `ChipStyles`는 그대로 — 안드로이드 저장 번호 유지). Windows 소리 상자 · Preferences = 묶음 첫 칸 위에 머리글 줄 (`SoundStyle.AttachGroupedDraw`), Sound 메뉴 8-bit Style = 머리글 + 구분선, 안드로이드 = 고를 수 없는 머리글 줄 (`JukeboxPrefs.StyleMenu`). SelfTest: Piano 페이지에서 20풍 모두 건반 · 드럼 소리 · 떼면 조용, 묶음 목록 = 같은 풍 · 묶음 셋 차례 |
| C12 | v4.0.11 | **게임 음색 뽑기** (`FmVoiceHarvest` · `FmVoiceBank`, `FmVoiceBank.cs`): 칩 기록 곡 (VGM · GYM · S98 · hoot 아케이드 보드처럼 VGM 명령으로 된 곡)의 YM2151 · YM2612 · YM2203 · YM2608 · YM2610 레지스터 쓰기를 명령만 읽어 따라가며 (소리 없이, 빠름) 키온마다 채널 음색을 모음 — 캐리어 TL은 가장 큰 캐리어 = 0으로 맞춰 모양만. 서로 다른 음색을 소리 모양 (평균 음 · 캐리어 엔벨로프 · 어택 · 캐리어 수 · 밝기)으로 GM 16갈래에 점수로 나눔 (많이 울린 것에 덤, 같은 음색 겹치면 깎음, 16갈래 모두 채움). `ChipMidiSynth.SetGameVoices` = FM 풍 (메가드라이브 · X68000 · PC-98 · 네오지오 · CPS-1 · System 16 · 코나미 GX · 남코)의 갈래 음색을 바꿈 (`AudioEngine.MidiGameVoices`, 엔진 하나라 Jukebox · Hoot · Piano 같이). Windows: Sound → Game FM Voices (끔 · gamevoices 폴더의 .fmv · Extract from Current Song... · Open Folder), 설정 `GameVoices`. 시험: 만든 OPM VGM (베이스 · 오르간 음색) → 갈래, .fmv 왕복, 4풍 소리 바뀜 · null = 기본, 실제 Golden Axe GYM → 9가지 음색 |

### 2.1 구조 (C1~)

| 파일 | 맡은 일 |
|---|---|
| `ChipMidiSynth.cs` | 코어: MIDI 쪽 API (NoteOn · NoteOff · SetBend · SetSustain · SetChannelGain · AllOff), 음 배정 (빈 음 → 놓은 음 → 오래된 음), GM 16갈래 (`Families`: 파형 · 엔벨로프 · 비브라토), 1/60초 프레임 엔벨로프, 드럼 판정 (`KindOf` → Kick · Snare · ClosedHat · OpenHat · Cymbal · Tom · Click), 풍 표 (`StyleInfo`: 설정 값 · 이름 · 설명 · 영어 이름), 4연산자 음색 표 `MdVoices` |
| `ChipMidiBackends.cs` | `Backend` (추상) · `Resampler` (칩 속도 → 44.1kHz) · 기존 8종 백엔드 (PSG + SCC · PSG · FM-PAC · PC엔진 · NES · 메가드라이브 · 게임보이 · 슈퍼패미컴), BRR 인코더 · 합성 킥 / 스네어 |
| `ChipMidiFmBoards.cs` | hoot 기종 백엔드 (X68000 · PC-98 · 네오지오), OPN 공용 FM 음 쓰기 (`OpnNoteOn` · `OpnWriteTone` · `OpnFmInit` · `SsgWriteTone`), OPM 도우미 (`OpmLoadVoice` · `OpmKeyCode`), 인코더 (`EncodeOkiAdpcm` · `EncodeAdpcmA`), 드럼 키트 (`SynthDrumKit`: 킥 · 스네어 · 하이햇 둘 · 심벌 · 탐 셋 · 클릭) |
| `ChipMidiArcade.cs` | 아케이드 보드 (v3.0.5~): `OpmPcmBackend` (YM2151 FM 8 + PCM 칩 음 칸), `PcmVoices` (칩마다: OKIM6295 · 세가 PCM …), `SampleBank` (드럼 키트 + 되풀이 파형 여러 길이), `EncodeOki6295` |
| `ChipMidiPsgFamily.cs` | PSG 갈래 (v3.0.9~): `SaaBackend` · `PokeyBackend` · `TaitoBackend`, 직류 막기 `DcBlock` |

`Backend`가 정하는 것: `ToneCount` · `DrumCount` · `Reset` · `NoteOn` (파형 · 음색 넣기) · `WriteTone` (음높이 · 크기 · 키) · `Preferred` (갈래별로 먼저 쓸 음 칸) · `DrumAllowed` · `DirectDrum` (칩 리듬 모드처럼 바로 치는 풍) · `Drum` · `DrumSilence` · `AllOff` · `Mixer` · `Generate`.
백엔드는 풍을 처음 쓸 때 만든다 (예전엔 모든 칩을 늘 만들고 Reset마다 모두 초기화).

**새 풍 더하는 법**: `ChipSound`에 값 (끝에) → `Backend` 하나 → `CreateBackend`에 case → `Styles`에 `StyleInfo` (설정 값 · 이름) → `XxxGain` →
`JukeboxSession.ChipStyles` 끝에 (설정 창 · Jukebox · 안드로이드 목록이 여기서 나옴, 끝에 붙여야 안드로이드 저장 번호가 안 바뀜) →
`AppSettings`의 MidiSynth 설명 줄 → `ChipMidiTests` 풍 목록 (음높이 · 음 수 · 드럼 · 화음 크기 · 설정 값).

### 2.2 기종별 정리

| 풍 (설정 값) | 칩 | 멜로디 | 드럼 | 크기 |
|---|---|---|---|---|
| X68000 (`x68k`) | YM2151 4MHz + PCM8 | FM 8 (OPM 칸 M1 · C1 · M2 · C2 = 논리 1~4, KC · KF는 3.579545MHz 기준을 클럭으로 맞춤) | PCM8 채널 0~3, 15.6kHz OKI ADPCM 샘플 (PDX 뱅크 하나를 `MdxPdx`로) | `X68000Gain` 0.42 · `X68000DrumGain` 0.6 |
| PC-98 (`pc98`) | YM2608 | FM 6 먼저 → SSG 3 (사각파 · 코어 엔벨로프) | 리듬 음원 키 비트, 악기 레벨 = 벨로시티 (0.75dB 칸) | `Pc98Gain` 0.42 |
| 네오지오 (`neogeo`) | YM2610 | FM 4 먼저 → SSG 3 | ADPCM-A 6채널, 샘플 시작 · 끝은 256바이트 단위 | `NeoGeoGain` 0.42 |
| 캡콤 CPS-1 (`cps1`) | YM2151 3.58MHz + OKIM6295 | FM 8 | OKI 4채널, 7.6kHz ADPCM (음높이 없음) | `Cps1Gain` 0.42 · `Cps1PcmGain` 0.8 |
| 세가 System 16 (`sys16`) | YM2151 4MHz + 세가 PCM | FM 8 먼저 → PCM 7 (8비트 되풀이 파형, 속도 레지스터로 음높이) | PCM 6채널, 31.25kHz 8비트 (속도 255 = 0.4% 느림) | `Sys16Gain` 0.42 · `Sys16PcmGain` 1.0 |
| 코나미 GX (`konami`) | YM2151 4MHz + K054539 | FM 8 먼저 → PCM 4 (16비트 되풀이 파형, 24비트 걸음) | PCM 4채널, 48kHz 16비트, 감쇠 0.5625dB 칸 | `KonamiGain` 0.42 · `KonamiPcmGain` 1.4 |
| 남코 System 1 · 2 (`namco`) | YM2151 3.58MHz + CUS30 + C140 | FM 8 먼저 → CUS30 8 (파형 RAM, 음량 4비트) | C140 6채널, 21.3kHz 8비트 | `NamcoGain` 0.42 · `NamcoPcmGain` 2.4 · `NamcoDrumGain` 0.65 |
| 게임 블래스터 (`saa`) | SAA1099 × 2 (8MHz) | 사각파 9 (옥타브 + 8비트 주파수, 음량 4비트 L · R) | 칩 B 3~5: 톤 쓸기 · 묶음 2 노이즈 (속도 셋) | `SaaGain` 3.1 |
| 아타리 POKEY (`pokey`) | POKEY × 2 (1.79MHz) | 1+2 · 3+4 16비트 순음 3 (N = 클럭 / 2f − 7) | B 3 · 4: 8비트 64kHz 순음 · poly17 노이즈 2 | `PokeyGain` 1.9 |
| 타이토 MSM5232 (`taito`) | MSM5232 2MHz + AY | 8음, 키 코드 (반음, 칩을 돌려 만든 표에서 가장 가까운 것), 크기 없음 (벨로시티 못 냄) · 칩 엔벨로프, 코어 엔벨로프가 다 줄면 키 놓음 | AY 3 (`PsgDrumBackend`) | `TaitoGain` 0.96 |
| 캡콤 CPS-2 (`cps2`) | QSound 4MHz (HLE, 24.1kHz) | PCM 12 (8비트 되풀이 파형, 속도 1000h = 한 칸) | PCM 4 (크기 × 0.6) | `Cps2Gain` 0.5 |
| 야마하 OPL4 (`opl4`) | YMF278B PCM 33.8688MHz (44.1kHz) | PCM 18 (16비트 되풀이 파형, 옥타브 + F-수, TL 0.375dB) | PCM 6 (끝에 빈 64칸 되풀이), 키 놓으면 RR 9 | `Opl4Gain` 0.83 |

FM 음색은 세 기종 모두 메가드라이브와 같은 GM 16갈래 4연산자 표 (`MdVoices`). 크기 = 캐리어 TL에 감쇠 (0.75dB 칸), 엔벨로프는 칩이.

### 2.3 확인한 것

- SelfTest (`dotnet run -c Release --project tests/AdlibComposer.SelfTest`, 묶음만 `-- --test chipmidi`): 2091 통과 (v3.0.10, `_incoming`의 실제 곡 시험은 빼고).
- 풍마다: A3 (프로그램 73) ≈ 220Hz, 최대 음 수, 드럼 소리, 같은 화음의 크기 ≈ PSG + SCC (0.6~1.6배) — X68000 1.05 · PC-98 1.12 · 네오지오 1.08 · CPS-1 1.09 · System 16 1.05 · 코나미 1.05 · 남코 1.09 · 게임 블래스터 0.88 · POKEY 0.94 · 타이토 1.17 · CPS-2 0.97 · OPL4 1.11.
- 인코더 왕복: OKI ADPCM → `MdxPdx` 풀이, ADPCM-A → 칩과 같은 풀이, 사인 감쇠파 최대 오차 400 안팎.
- 드럼 · 멜로디 크기 비 (킥 RMS / 화음 RMS): X68000 0.24 · PC-98 0.18 · 네오지오 0.19 · CPS-1 0.24 · System 16 0.20 · 코나미 0.20 · 남코 0.20 · 게임 블래스터 0.23 · POKEY 0.25 · 타이토 0.15 · CPS-2 0.20 · OPL4 0.19 (기존 풍 0.07~0.69 사이).
- 기존 8종: 무작위 MIDI 이벤트 렌더 해시가 C1 앞과 같음 (C1~C10마다 다시 확인).

### 2.4 아직 확인 못 한 것 · 알려진 제한

- 앱을 띄워 제목 표시줄 · 새 풍 소리를 귀로 들어 보지 않았다 (시험은 수치만).
- 안드로이드: v3.0.13에서 빌드를 고침 (프로젝트 안 `%LOCALAPPDATA%` 폴더의 .jar를 빼게), APK 3.0.13 만듦 — 새 풍은 태블릿에서 아직 들어 보지 않음. 목록은 `ChipStyles`에서 나오므로 코드 변경은 없음.
- 샘플 드럼은 코어 드럼 엔벨로프가 끝나면 끊긴다 (킥 0.15초 · 심벌 0.67초) — 샘플 길이와 맞추거나 놓아 두게 고칠 수 있음.
- 탐 음높이는 샘플 셋 (낮음 · 가운데 · 높음)으로만 (PCM8 · ADPCM-A는 음높이를 못 바꿈).
- SSG는 FM이 다 찼을 때만 쓴다 (뺏을 때도 FM 칸만) — 갈래 (신스 리드 등)에 따라 SSG를 먼저 쓰게 바꿀 수 있음.
- `MaxTones` 24 (v3.0.8~), `MaxDrums` 8: 넘는 풍은 백엔드를 만들 때 예외.
- ~~Piano 페이지도 같은 칩 풍을 쓰지만 새 풍으로 따로 시험하지 않았다.~~ → C11 (v4.0.10)에 Piano 시험 (20풍).

## 3. 앞으로 할 것 (C5~)

순서 = 이미 만든 것 (OPM · 드럼 키트 · 인코더)을 가장 많이 다시 쓰는 것부터.

| 단계 | 기종 (설정 값 안) | 칩 | 할 일 | 다시 쓰는 것 |
|---|---|---|---|---|
| C5 **끝 v3.0.5** | 캡콤 CPS-1 (`cps1`) | YM2151 3.579545MHz + OKIM6295 1MHz | FM 8 + OKI 4채널 드럼. OKI ROM = 구절 표 (구절마다 시작 · 끝 3바이트씩) + 4비트 ADPCM (7.6kHz), 명령 = 구절 번호 + 채널 · 감쇠 | `OpmLoadVoice` · `OpmKeyCode` · `EncodeOkiAdpcm` (OKI6295 단계 표가 같은지 먼저 확인) |
| C6 **끝 v3.0.6** | 세가 System 16 · Out Run (`sys16`) | YM2151 + SegaPCM (16채널 8비트 PCM, 음높이 있음) | FM 8 + PCM 멜로디 일부 (갈래 파형 한 주기를 반복 샘플로, SNES BRR처럼) + PCM 드럼 | 위 + 파형 표 `Waves` |
| C7 **끝 v3.0.7** | 코나미 (`konami`) | YM2151 + K007232 (2채널) 또는 K054539 (8채널 PCM · DPCM) | FM 8 + PCM 드럼 (K054539면 멜로디 PCM도) | 위 |
| C8 **끝 v3.0.8** | 남코 System 1 · 2 (`namco`) | YM2151 + CUS30 (파형 RAM 8음) / C140 (PCM 24) | FM 8 + 파형 8음 (CUS30) + C140 드럼 | `Waves` · 드럼 키트 |
| C9 **끝 v3.0.9** | PSG 갈래 묶음 (`saa` · `pokey` · `taito`) | SAA1099 (Game Blaster) · POKEY (아타리) · MSM5232 (타이토) — AY × 3 · 남코 WSG · K005289는 기존 풍이 대신 | 칩마다 작은 백엔드 (PSG + SCC · PC엔진 방식) | `PsgDrumBackend` · `Waves` |
| C10 **끝 v3.0.10** | PCM 웨이브테이블 (`cps2` · `opl4`) | QSound (CPS-2) · YMF278B (OPL4) — MultiPCM · SCSP는 아직 (같은 `SampleBank` 방식으로 더할 수 있음) | 지금은 갈래 파형 한 주기 되풀이 (멀티샘플 · 사운드폰트는 H 뒤에), `MaxTones` 24 (C8) | 인코더 · 드럼 키트 |
| C11 **끝 v4.0.10** | UI | — | 풍이 20개를 넘으면 목록을 "제조사 · 기종"으로 묶기 (Jukebox 상자 · 설정 창 · 안드로이드), Piano 페이지 새 풍 시험 | `StyleInfo` |
| C12 **끝 v4.0.11** | 게임 음색 뽑기 | OPM · OPN | hoot 곡 재생 중 FM 레지스터 쓰기를 모아 그 게임의 음색을 GM 갈래로 → "이 게임 음색으로 MIDI 재생" 뱅크 (`VgmToSong`이 칩 기록을 이미 읽음) | VGM 렌더 · `MdVoices` 형식 |
| H | 듣고 다듬기 | — | 실제 MIDI · ROL 곡으로 풍마다 음색 · 드럼 크기 · 끊김 (2.4절) 손보기 | — |

하지 않을 것: 게임 사운드 드라이버 자체로 MIDI를 재생하기 (드라이버마다 곡 데이터 형식을 거꾸로 풀어야 함), VLM5030 같은 음성 칩.
