# 메뉴 구성 정리 계획 (v3.0.19 기준, 코드 변경 전)

[Support_Filetype.md](../Support_Filetype.md)의 확장자 분류와 기능 표를 바탕으로 Windows 앱 메뉴를 다시 짜는 계획입니다.
이 문서는 계획만 담고 있으며 코드는 아직 바꾸지 않았습니다.

---

## 1. 지금 구성과 문제점

### 1-1. 지금 메뉴 (`MainForm.BuildMenu`, `NavBar`)

| 메뉴 | 보이는 페이지 | 들어 있는 것 |
|---|---|---|
| File (F5) | 모든 페이지 | New · Revert · Save · Save As / Instrument Bank File · New Bank · Save Bank · Save Bank As · Import/Export Instrument (.INS) · Export Score (text) · Export VGM · Extract Disk Image · Compare Hoot Game Lists / Preferences / Exit |
| Edit (F6) | Composer | 복사 · 잘라내기 · 붙이기 · 조옮김 · Undo · 이벤트 편집 |
| Option (F6) | Instrument Maker | 건반 옮기기 · Additive · 모드 6개 · Master Volume |
| Playback (F7) | Composer | Play · Play Voice · Interrupt · Basic Tempo · Loop |
| Display (F8) | Composer | 밴드 · 격자 · Ticks/Beat · Snap · Zoom |
| Options (F9) | Composer | 퍼커션 모드 · Audio Feedback · Pitch Bend · Master Volume · Preferences |
| Help (F10) | 모든 페이지 | **페이지 이동 10개** (Jukebox … Transcribe, Ctrl+0~9) · About |
| NavBar | 모든 페이지 | PLAY (Jukebox · Piano · Hoot) / CREATE (Composer · Instrument · Tracker) / SCORE (Note · Orgel · Transcribe) / TOOLS (Organizer) |

### 1-2. 문제점

| # | 문제 | 근거 |
|---|---|---|
| P1 | **File에 "열기"가 없음.** 곡은 왼쪽 파일 목록이나 끌어다 놓기로만 열 수 있음 | `fileMenu` 항목 |
| P2 | **File에 성격이 다른 것들이 섞여 있음.** 곡 · 뱅크 · 악기 · 내보내기 · 도구(디스크 이미지, hoot 비교) · 설정이 한 메뉴에 있음 | `BuildMenu` 563~585행 |
| P3 | **페이지 이동이 Help 메뉴 안에 있음.** NavBar의 PLAY/CREATE/SCORE/TOOLS 묶음과도 순서가 다름 | `helpMenu.Insert` 741~750행 |
| P4 | **Jukebox · Note · Orgel · Tracker · Transcribe에는 메뉴가 File/Help뿐임.** 소리 스타일과 노래방 표시 방식은 Jukebox 화면의 콤보 상자와 단추에만 있음 | `SyncMenus` 887~889행, `JukeboxView.chipBox`, `JukeboxControls.ModeNames` |
| P5 | **소리 스타일이 곡 종류와 맞지 않아도 그냥 고를 수 있음.** ROL·IMS에서 Windows 신디나 MT-32를 고르면 말없이 OPL2로 나고, 칩 곡 · 모듈에서는 아무것도 바뀌지 않음 | `JukeboxView.StartAt` 1404~1432행 |
| P6 | **내보내기 메뉴가 흩어져 있음.** VGM · 텍스트 악보는 File에, MusicXML · MIDI · PNG는 Note 화면에, 오르골 PNG는 Orgel 화면에, 트래커 저장은 Tracker 화면에 있음 | `NoteView` · `OrgelView` · `TrackerView` `AskSave` |
| P7 | **"어떤 파일로 무엇을 할 수 있는지"가 코드 곳곳에 따로 있음.** 같은 확장자 배열이 여러 군데 복제되어 있고, 페이지마다 판정이 다름 | `FileBrowser.AdlibExt/TrackerExt/AudioExt`, `JukeboxView.SongExtensions`, `SongFolder.SongExtensions`, `ZipPath.DirectSongExtensions`, `MainForm.PullsFromJukebox` |

---

## 2. 원칙

1. **원본 Visual Composer 메뉴 자리는 지킵니다.** F5 File · F6 Edit · F7 Playback · F8 Display · F9 Options의 이름 · 키 · 원본 항목 순서는 그대로 두고, 추가 기능은 지금처럼 구분선 아래에 둡니다 (`BuildMenu` 주석의 규칙).
2. **메뉴 묶음은 기능 분류(재생 · 작곡/편집 · 악보/변환 · 도구)와 맞춥니다.** NavBar의 PLAY / CREATE / SCORE / TOOLS와 같은 순서를 씁니다.
3. **고를 수 없는 것은 회색으로 둡니다 (숨기지 않음).** 이유는 툴팁으로 알려 줍니다. 판정은 Support_Filetype.md 기능 표 하나만 따릅니다.
4. **단축키는 바꾸지 않습니다.** Ctrl+0~9, F5~F10, Ctrl+N/S/B 그대로 둡니다.
5. **메뉴 글자는 영어로 씁니다** (5장 1번 결정). 설명(툴팁 · 상태 줄 · 로그)은 한국어로 둡니다.

---

## 3. 새 메뉴 구성안

맨 위 메뉴 줄: **File (F5) · [페이지 문맥 메뉴 F6~F9] · Sound · Export · View · Tools · Help (F10)**

### 3-1. File (F5): 곡 · 뱅크만

```
File (F5)
├ New                        Ctrl+N
├ Open...                    Ctrl+O   ← 새로 추가 (P1)
├ Open Recent              ▶          ← 새로 추가 (선택)
├ Revert
├ Save                       Ctrl+S
├ Save As...
├ ─────────
├ Instrument Bank File...    Ctrl+B
├ New Bank / Save Bank / Save Bank As...
├ Import Instrument (.INS)...
├ Export Instrument (.INS)...
├ ─────────
├ Preferences...             Ctrl+,
└ Exit                       Alt+F4
```

**Open 대화상자 필터**는 Support_Filetype.md 분류 순서를 따릅니다:
All Supported Songs · Editable Songs (ROL IMS MUS SOP) · MIDI · Tracker Modules · OPL Songs · Chip Logs · Chip Songs · Japanese PC Drivers · hoot · Audio (→ Transcribe) · Archives (zip / LHA) · All files

여는 페이지는 지금 `OpenFromBrowser`와 같은 규칙으로 정합니다: 오디오는 Transcribe로, 지금 페이지가 그 곡을 받을 수 있으면 그 페이지로, 아니면 Jukebox로 갑니다.

### 3-2. 페이지 문맥 메뉴 (F6~F9): 지금과 같음 + Tracker 추가

| 페이지 | F6 | F7 | F8 | F9 |
|---|---|---|---|---|
| Composer | Edit | Playback | Display | Options (원본 그대로) |
| Instrument Maker | Option | — | — | — |
| Jukebox · Hoot | — | **Playback** (Play/Pause · Previous · Next · Repeat · Shuffle) | **Display** (Implay · Ocplay · Karaoke · Karaoke (Cyberfunk)) | — |
| Tracker | **Edit** (지금 화면 단축키를 메뉴로 옮김) | **Playback** | — | — |
| Note · Orgel Note · Transcribe | — | **Playback** (Play · Play from Cursor · Stop, 지금 툴바와 같음) | **Display** (Note: Voices · Quantize · Zoom / Orgel: Transpose · Grid) | — |

이렇게 하면 P4가 해결됩니다. Jukebox 화면의 단추 · 콤보는 그대로 두고, 메뉴와 같은 명령을 공유합니다.

### 3-3. Sound: 새 메뉴 (P4 · P5)

```
Sound
├ ● Original Sound
├ ○ Windows Synthesizer
├ ○ Roland MT-32
├ 8-bit Style             ▶  PSG · PSG+SCC · FM-PAC · PC Engine · NES · Mega Drive · Game Boy · Super Famicom ·
│                            X68000 · PC-98 · NeoGeo · CPS1 · System16 · Konami · Namco · SAA · POKEY · Taito · CPS2 · OPL4
├ ─────────
├ ☐ Mono
├ ☐ Rough Timbre
├ ☐ Vintage Speaker
├ ─────────
└ GM FM Bank (.op2 · .bnk · .ad · .opl)...   ← 지금 Preferences에 있는 MIDI FM 뱅크
```

**켜고 끄는 규칙** (Support_Filetype.md 기능 표와 같음, 지금 Jukebox 곡 기준):

| 지금 곡 | 원래 소리 | Windows | MT-32 | 8-bit |
|---|---|---|---|---|
| ROL · IMS · MUS | ✅ | 회색 | 회색 | ✅ |
| SOP | ✅ | 회색 | 회색 | 회색 |
| MIDI · hoot MIDI 항목 | ✅ | ✅ | ✅ | ✅ |
| 트래커 · 확장 모듈 · 칩 기록 · 칩 곡 · OPL 곡 · 드라이버 곡 · hoot | ✅ | 회색 | 회색 | 회색 |
| 곡 없음 | 모두 고를 수 있음 (다음 곡부터 적용) | | | |

회색 항목의 툴팁 예시: "이 형식(VGM)은 칩 기록이라 원래 소리로만 납니다".
설정 값(`SoundStyle`)은 회색일 때도 바꾸지 않습니다. 다음 MIDI 곡에서 다시 그대로 쓰입니다.

### 3-4. Export: 새 메뉴 (P6)

지금 곡(작업 곡)을 내보내는 것을 한 곳에 모읍니다. 항목은 대상에 따라 켜고 끕니다.

```
Export
├ Song (Composer)
│ ├ VGM / VGZ (chip log)...
│ └ Score (text)...
├ Score (Note)
│ ├ MusicXML...
│ ├ MIDI...
│ ├ PNG...
│ └ Print...
├ Orgel Strip (Orgel Note)
│ ├ PNG...
│ └ Print (Actual Size)...
└ Tracker Module (Tracker)
  ├ Save As S3M / STM / MOD / NST...
  └ Sample WAV...
```

- Note와 Orgel 항목은 그 페이지로 가서 실행합니다 (작업 곡이 같기 때문입니다).
- 각 화면의 내보내기 단추는 그대로 둡니다.

### 3-5. View: 새 메뉴 (P3, 페이지 이동을 Help에서 옮김)

NavBar와 같은 묶음 · 순서를 씁니다:

```
View
├ PLAY
│ ├ Jukebox              Ctrl+1
│ ├ Piano                Ctrl+0
│ └ Hoot                 Ctrl+9
├ CREATE
│ ├ Composer             Ctrl+2
│ ├ Instrument Maker     Ctrl+3
│ └ Tracker              Ctrl+6
├ SCORE
│ ├ Note                 Ctrl+4
│ ├ Orgel Note           Ctrl+5
│ └ Transcribe           Ctrl+8
├ TOOLS
│ └ Organizer            Ctrl+7
├ ─────────
├ Send Current Song To   ▶  Composer · Note · Orgel Note · Tracker
├ ─────────
└ ☐ Log Panel
```

**Send Current Song To**(지금 곡을 다른 페이지로 보내기)도 이 메뉴에 둡니다 (현재 Jukebox 곡 기준으로 켜고 끔):

| 지금 곡 | Composer | Note | Orgel Note | Tracker |
|---|---|---|---|---|
| ROL · IMS · MUS · SOP | ✅ 열기 | ✅ | ✅ | 회색 |
| 칩 기록 · 칩 곡 · OPL 곡 · 드라이버 곡 · hoot 칩 항목 | ✅ 노트 변환 (120 BPM) | ✅ 노트 변환 | ✅ 노트 변환 | 회색 |
| S3M · STM · MOD · NST | 회색 | 회색 | 회색 | ✅ |
| MIDI · XM · IT 등 · hoot MIDI 항목 | 회색 ("MIDI 가져오기 없음") | 회색 | 회색 | 회색 |

### 3-6. Tools: 새 메뉴 (P2에서 도구를 분리)

```
Tools
├ Organizer (Find Duplicates)          Ctrl+7
├ Extract Disk Image (D88 · FDI · HDM …)...
├ Compare Hoot Game Lists...
└ ─────────
  Open Folder in File List...           ← 왼쪽 목록 "폴더 열기"와 같은 명령
```

### 3-7. Help (F10)

```
Help (F10)
├ Supported File Types...   ← Support_Filetype.md 내용을 보이는 창 (새로 추가)
├ Keyboard Shortcuts...     ← 선택
└ About
```

### 3-8. 왼쪽 파일 목록 오른쪽 클릭 메뉴 (P7, 새로 추가)

고른 파일의 종류에 따라 항목을 켜고 끕니다. 판정은 3-3 · 3-5와 같은 표를 씁니다.

```
Play in Jukebox
Open in Composer / Note / Orgel Note / Tracker
Open in Transcribe        (오디오일 때만)
─────────
Open as Bank              (.bnk · .snd)
Extract Disk Image        (.d88 …)
Show in Explorer
```

---

## 4. 구현할 때 바꿀 곳 (계획)

| 단계 | 내용 | 파일 |
|---|---|---|
| 0 | **기능 표 하나로 모으기.** 확장자 → (분류, 소리 스타일 가능, 보낼 수 있는 페이지)를 돌려주는 `FileCapabilities` 정적 클래스를 만듭니다. 흩어진 확장자 배열은 이 클래스를 참조하도록 바꿉니다 | 새 `src/AdlibComposer.Player/FileCapabilities.cs`, `FileBrowser.cs`, `JukeboxView.cs`, `SongFolder.cs`, `MainForm.PullsFromJukebox` |
| 1 | View 메뉴 만들기 · Help에서 페이지 항목 옮기기 (단축키 그대로) | `MainForm.BuildMenu` |
| 2 | File 정리: Open · Open Recent 추가, 내보내기 · 도구 항목을 Export · Tools로 옮기기 | `MainForm.BuildMenu`, `AppSettings` (최근 파일) |
| 3 | Sound 메뉴: `SoundStyle` · Jukebox 콤보와 같은 상태를 공유하고, 회색 규칙 적용 | `MainForm`, `SoundStyle.cs`, `JukeboxView.cs` (콤보도 같은 규칙으로 회색) |
| 4 | Export 메뉴: Note · Orgel · Tracker의 `AskSave` 내보내기를 공개 명령으로 꺼내 메뉴에서 부르기 | `NoteView.cs`, `OrgelView.cs`, `TrackerView.cs` |
| 5 | 페이지 문맥 메뉴 F7/F8: Jukebox · Tracker · Note · Orgel · Transcribe용 Playback/Display 만들기, `SyncMenus` 보이기 규칙 넓히기 | `MainForm.SyncMenus`, 각 View |
| 6 | 파일 목록 오른쪽 클릭 메뉴 | `FileBrowser.cs` |
| 7 | Help → 지원 파일 형식 창 | 새 폼 또는 기존 로그/정보 창 재사용 |
| 8 | Android: 같은 `FileCapabilities`로 소리 스타일 회색 처리 (메뉴 구조는 Android 화면에 맞춰 따로) | `JukeboxPrefs.cs`, `MainActivity.cs` |

단계 0을 먼저 하면 나머지 단계는 서로 독립적이라, 하나씩 따로 커밋할 수 있습니다.

---

## 5. 정해야 할 것

1. ~~새 맨 위 메뉴 이름~~ → **결정 (2026-12-09): 영어.** 새 메뉴 · 하위 항목 · 오른쪽 클릭 메뉴 · Open 필터 이름을 모두 영어로 합니다 (원본 메뉴와 같은 방식). 툴팁 · 상태 줄 · 로그는 지금처럼 한국어로 둡니다.
2. **Help의 페이지 항목**: View로 옮긴 뒤 Help에서 바로 지울지, 한 버전 동안 둘 다 둘지 정해야 합니다.
3. **회색 대신 숨기기**: 문맥 메뉴(오른쪽 클릭)만 숨기기로 할지 정해야 합니다. 이 계획은 모두 회색으로 두는 쪽입니다.
4. ~~MIDI → Composer/Note 가져오기~~ → **v4.0.1에서 만듦** (`MidiToSong`, 6.3절).

---

## 6. 구현 결과 (v4.0.0, 2026-12-09)

단계 0~7을 구현했습니다. 단계 8 (Android)은 하지 않았습니다. Android 소리 고르기는 전체 설정이라 지금 곡 기준 회색 처리가 맞지 않아, 메뉴 구조와 같이 따로 정합니다.

| 정할 것 | 결과 |
|---|---|
| 1. 메뉴 이름 | 영어. Jukebox 소리 상자의 "원래 소리" · "Windows 신디사이저"도 **Original Sound** · **Windows Synthesizer**로 바꿨습니다 |
| 2. Help의 페이지 항목 | **View로 옮기고 Help에서 지웠습니다.** Help = Menu Guide · Supported File Types · About. 세 항목 모두 같은 창 (위: 아이콘 · 이름 · 버전 · 제작일, 아래: 스크롤 글) |
| 3. 회색 / 숨기기 | 모두 **회색 + 까닭 툴팁** (오른쪽 클릭 메뉴 포함). Jukebox 소리 상자도 지금 곡에 쓸 수 없는 스타일을 회색으로 그리고, 골라도 적용하지 않고 되돌립니다 |
| 4. MIDI → Composer/Note | v4.0.1: 노트로 바꿔 가져옴 (6.3절) |

계획과 다른 점:

- **GM FM Bank**는 `.op2` · `.bnk`만 고를 수 있습니다 (MIDI 뱅크 로더가 `.ad` · `.opl`을 읽지 않음). File → Open에서 `.op2` · `.ad` · `.opl`을 고르면 Sound → GM FM Bank로 안내합니다.
- **Tracker 페이지**: Playback (F7) 메뉴는 있지만 F7 · F8 키는 Tracker가 원래대로 씁니다 (F5 곡 재생 · F6 패턴 재생 · F8 정지). Display (F8) 메뉴는 없습니다.
- **Composer 페이지**: 원본 Edit · Playback · Display · Options (F6~F9) 그대로, 새 Playback · Display 메뉴는 숨깁니다.
- 판정은 모두 `FileCapabilities` 하나 (메뉴 · 오른쪽 클릭 · 소리 상자 · Jukebox → 페이지 곡 가져오기). 자체 시험 `--test filecap`.
- 최근 파일은 설정 `RecentFiles` (10개, zip을 푼 임시 폴더 파일은 남기지 않음).
- 제작일은 빌드할 때 어셈블리 메타데이터 `BuildDate`로 넣습니다.

코드: `MainForm.Menus.cs` (새 메뉴 · Open · 최근 파일 · 오른쪽 클릭 처리), `HelpForm.cs`, `Player/FileCapabilities.cs`, `Shell/FileBrowser.cs` (오른쪽 클릭 메뉴).

### 6.1 Jukebox 목록 탭 · Hoot 페이지 없앰 (v4.0.0)

- Jukebox 왼쪽 목록 위에 탭 **Files** · **hoot (XML)**. hoot 목록은 따로 페이지(위 페이지 줄 · View 메뉴)에 보이지 않고 Jukebox의 탭입니다. 안에서는 예전 Hoot 재생기를 그대로 써서 hoot 화면 배치(믹서 | 작은 악보)와 동작은 같습니다. Ctrl+9 = hoot 탭.
- 탭은 Jukebox에서만 보이고, 다른 페이지의 왼쪽 목록은 Files만입니다.
- **Piano**는 왼쪽 목록 · 나누는 막대를 숨기고 창 너비 전체를 씁니다.

### 6.2 Instrument Maker = Composer 안 화면 (v4.0.0)

- 위 페이지 줄에서 Instrument Maker를 지웠습니다. Composer 툴바의 설정 왼쪽 **Instrument** 단추로 들어가고, Instrument Maker에서는 같은 자리 단추가 **Composer**(돌아가기)가 됩니다. 페이지 줄은 두 화면 모두 Composer가 선택된 것으로 보입니다.
- 그 단추 왼쪽에 지금 뱅크 파일 이름 / 악기 수 (두 줄, 누르면 뱅크 브라우저).
- 뱅크 브라우저 단추는 Composer 툴바에서 빼고 Instrument Maker 위 **BANK** 옆으로 옮겼습니다 (File → Instrument Bank File · Ctrl+B는 그대로).
- View 메뉴: Composer 아래 `└ Instrument Maker` (Ctrl+3).
- Instrument Maker의 BANK 줄 (BANK · Bank Browser · 파일 · 경로 · 악기 수 · Name)은 화면 안이 아니라 **툴바 줄 왼쪽**에 놓여 Composer · 설정 단추와 한 줄입니다 (`InstrumentView.InfoBar`를 툴바에 끼움, 남은 폭을 채움). 이 줄에 뱅크 · 악기 수가 있으므로 Instrument Maker에서는 두 줄 뱅크 정보 칸을 숨깁니다.

### 6.3 MIDI → Composer · Note · Orgel Note (v4.0.1)

- `Formats/MidiToSong.cs`: MIDI (.mid · .wrk · .xmi · .mdi) → 작업 곡. 박당 48틱, 템포 지도 → 템포 이벤트 (기본 = 처음 템포).
- 화음은 채널마다 줄(lane)로 나눠 보이스 하나씩 (같은 틱은 높은 음이 앞). 멜로디 줄 ≤ 9 → ROL 멜로딕, 넘으면 SOP 20. 드럼 채널이 있으면 리듬 모드 (ROL 멜로디 6 / SOP 15 + BD · SD · TOM · CY · HH). 그래도 넘치면 노트가 많은 줄부터 남김.
- 악기 = `GmBank.FromBank(작업 뱅크)`의 GM 번호별 이름 (뱅크는 바꾸지 않음), 세기 × CC7 × CC11 → 보이스 볼륨, 피치 벤드 (RPN 0 범위) → 피치 이벤트 (넘으면 곡 벤드 범위를 넓힘), 서스테인 → 노트 길이, CC10 → SOP 팬.
- 제목 = 파일 이름. 빠진 음은 로그 경고 · 상태 줄에.
- 같이 고침: `MidiSong.Finish` 템포 지도가 느린 템포 × 긴 구간에서 int로 넘쳐 Jukebox 길이 · 위치가 틀리던 것 (예: 바흐 토카타 2:43 → 실제 7:30).
- 자체 시험 `--test midi2song`.
