# 칩 MIDI 신디 넓히기 — hoot 기종 소리로 MIDI · ROL 재생 (v3.0~)

> 자세한 정리 (진행한 것 · 할 것)는 [PlayerRework.md](PlayerRework.md).
> 소리 스타일 "8-bit" (`Audio/ChipMidiSynth.cs`, GXSCC 방식)을 hoot 작업으로 생긴 칩 · 보드로 넓힌다.
> MIDI 이벤트 → 음 배정 · GM 갈래 → 칩 레지스터. 곡 쪽 (MidiPlayer · ROL · IMS)은 그대로, 칩 쪽만 늘린다.

## 기술 판단

| 칩 갈래 | 예 | 난이도 | 할 것 |
|---|---|---|---|
| FM | YM2151 (OPM) · YM2203 / 2608 / 2610 (OPN) · Y8950 · OPL4 FM | 쉬움 | GM 16갈래 4연산자 음색 (메가드라이브 음색을 OPM · OPN 공용으로) |
| PSG · 파형 메모리 | AY · SN76489 · SAA1099 · Pokey · 남코 WSG · K005289 · MSM5232 | 쉬움 | 지금 SCC · PCE 방식 (파형 표 + 프레임 엔벨로프 + 노이즈 드럼) |
| 음높이 있는 PCM | SegaPCM · C140 · QSound · K007232 · K053260 · K054539 · RF5C68 · MultiPCM · YMZ280B · X1-010 · ES5505 · SCSP · ADPCM-B | 중간 | 합성 파형 · 드럼을 칩 형식으로 인코딩한 가짜 ROM (슈퍼패미컴 BRR처럼) |
| 고정 속도 ADPCM | OKI6295 · MSM6258 · uPD7759 · ADPCM-A | 드럼만 | 드럼 샘플 |
| 음성 | VLM5030 | 뺌 | — |

## 단계 (단계 = 커밋 하나, SelfTest 통과)

| 단계 | 판 | 내용 |
|---|---|---|
| C0 | 3.0.0 | 버전 3.0, 제목 표시줄에 버전, 이 계획 |
| C1 | 3.0.1 끝 | `ChipMidiSynth` 구조 정리: 공통 코어 (음 배정 · GM 갈래 · 엔벨로프 · 드럼 판정) + 칩마다 백엔드 (`ChipMidiBackends.cs`). 기존 8종 소리는 샘플 하나까지 같게 |
| C2 | 3.0.2 끝 | GM 4연산자 FM 음색을 OPM · OPN 공용으로 (`FmVoice`, OPM 연산자 칸 M1 · C1 · M2 · C2) + X68000 스타일 (YM2151 4MHz 8음 + PCM8: 만든 드럼을 OKI ADPCM으로 인코딩한 PDX) |
| C3 | 3.0.3 끝 | PC-98 스타일 (YM2608 OPNA: FM 6 + SSG 3 + 리듬 음원). OPN FM 음 쓰기를 메가드라이브와 같이 씀 (`OpnWriteTone`) |
| C4 | 3.0.4 끝 | 네오지오 스타일 (YM2610: FM 4 + SSG 3 + ADPCM-A 드럼 6, `EncodeAdpcmA`) |
| C5 | 3.0.5 끝 | 캡콤 CPS-1 (YM2151 + OKIM6295 드럼 4, `EncodeOki6295`), 공용 틀 `OpmPcmBackend` (OPM FM 8 + PCM 칩 음 칸) · `PcmVoices` |
| C6 | 3.0.6 끝 | 세가 System 16 (YM2151 4MHz + 세가 PCM: 멜로디 7 = 되풀이 파형 · 드럼 6), 공용 `SampleBank` |
| C7 | 3.0.7 끝 | 코나미 GX (YM2151 4MHz + K054539: 멜로디 4 · 드럼 4, 16비트 되풀이 파형) |
| C8 | 3.0.8 끝 | 남코 System 1 · 2 (YM2151 + CUS30 파형 8 + C140 드럼 6, `SplitVoices`), `MaxTones` 24 |
| C9 | 3.0.9 끝 | PSG 갈래: 게임 블래스터 (SAA1099 × 2) · 아타리 POKEY × 2 · 타이토 MSM5232 + AY (`ChipMidiPsgFamily.cs`) |
| C10 | 3.0.10 끝 | PCM 웨이브테이블: 캡콤 CPS-2 (QSound) · 야마하 OPL4 (YMF278B PCM), FM 없는 보드 (`OpmPcmBackend` OPM 클럭 0) |
| C11 | 4.0.10 끝 | 풍 목록을 묶음 셋 (가정용 게임기 · MSX / 컴퓨터 · 사운드 카드 / 아케이드)으로 — Jukebox 소리 상자 · Preferences · Sound 메뉴 · 안드로이드, Piano 페이지 20풍 시험 |
| C12 | 4.0.11 끝 | 게임 음색 뽑기: 칩 기록 곡의 OPM · OPN 음색 → GM 16갈래 뱅크 (.fmv), FM 풍에 넣기 — Windows Sound → Game FM Voices (`FmVoiceHarvest` · `FmVoiceBank` · `ChipMidiSynth.SetGameVoices`) |
| H | — | 듣고 다듬기 — [PlayerRework.md](PlayerRework.md) 3절 |
