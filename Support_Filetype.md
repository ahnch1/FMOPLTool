# 지원 파일 형식 (v3.0.19)

코드에 등록된 확장자 목록 (`FormatRegistry`, `ChipSongs`, `MidiFiles`, `TrackerFiles`, `ExtModules` 등) 기준으로 정리했습니다.
확장자는 대소문자를 가리지 않습니다.

- **종류**: 편집 곡 · MIDI · 트래커 모듈 · OPL 곡 · 칩 기록 · 칩 곡(에뮬레이션) · 일본 PC 음원 드라이버 · 아케이드(hoot) · 악기/뱅크 · 곁 파일 · 오디오 · 디스크 이미지/압축 · 내보내기
- 칩 기록 · 칩 곡 · OPL 곡은 모두 내부에서 VGM 형태로 바꿔 VGM 재생기로 재생합니다.

## 편집 곡 (Composer에서 열고 저장)

| 확장자 | 종류 | 설명 |
|---|---|---|
| `.rol` | 편집 곡 | AdLib Visual Composer 곡 (읽기 · 쓰기) |
| `.ims` | 편집 곡 | IMS (Interactive Music System) 곡, `.iss` 가사 파일과 함께 |
| `.mus` | 편집 곡 | AdLib MUS 곡 (`.snd` 뱅크와 함께) |
| `.sop` | 편집 곡 | Note Sequencer SOP (OPL3, 곡 안에 악기 포함) |

## MIDI

| 확장자 | 종류 | 설명 |
|---|---|---|
| `.mid` · `.midi` | MIDI | Standard MIDI File |
| `.wrk` | MIDI | Cakewalk WRK |
| `.xmi` | MIDI | Miles XMIDI (곡이 여럿이면 목록으로 펼침) |
| `.mdi` | MIDI | MDI (MIDI 계열) |

## 트래커 모듈

| 확장자 | 종류 | 설명 |
|---|---|---|
| `.mod` · `.nst` | 트래커 모듈 | ProTracker / NoiseTracker (읽기 · 쓰기) |
| `.s3m` | 트래커 모듈 | Scream Tracker 3 (읽기 · 쓰기) |
| `.stm` | 트래커 모듈 | Scream Tracker 2 (읽기 · 쓰기) |
| `.xm` | 트래커 모듈 | FastTracker 2 |
| `.it` | 트래커 모듈 | Impulse Tracker |
| `.mtm` | 트래커 모듈 | MultiTracker |
| `.669` | 트래커 모듈 | Composer 669 |
| `.ult` | 트래커 모듈 | UltraTracker |
| `.far` | 트래커 모듈 | Farandole Composer |
| `.ptm` | 트래커 모듈 | PolyTracker |
| `.okt` | 트래커 모듈 | Oktalyzer |
| `.amf` | 트래커 모듈 | DSMI AMF |
| `.dbm` | 트래커 모듈 | DigiBooster Pro |
| `.gdm` | 트래커 모듈 | General DigiMusic |
| `.med` · `.mmd0` ~ `.mmd3` | 트래커 모듈 | OctaMED |
| `.ahx` · `.thx` · `.hvl` | 트래커 모듈 | AHX / HivelyTracker (Amiga 합성음) |

## OPL(AdLib) 곡

| 확장자 | 종류 | 설명 |
|---|---|---|
| `.imf` | OPL 곡 | id Software IMF (560Hz) |
| `.wlf` | OPL 곡 | Wolfenstein 3D IMF (700Hz) |
| `.dro` | OPL 곡 | DOSBox Raw OPL 기록 |
| `.raw` | OPL 곡 | Rdos RAW OPL 기록 |
| `.cmf` | OPL 곡 | Creative Music File |
| `.hsc` | OPL 곡 | HSC-Tracker |
| `.rad` | OPL 곡 | Reality AdLib Tracker |
| `.d00` | OPL 곡 | EdLib D00 (부곡 지원) |
| `.adl` | OPL 곡 | Westwood ADL (부곡 지원) |
| `.a2m` · `.a2t` | OPL 곡 | AdLib Tracker 2 곡 / 악기 |
| `.hsp` | OPL 곡 | HSC Packed |
| `.sng` | OPL 곡 | SNGPlay · Adlib Tracker · Faust Music Creator (순서대로 시도) |
| `.mad` | OPL 곡 | Mlat AdLib Tracker |
| `.got` | OPL 곡 | God of Thunder |
| `.mtk` | OPL 곡 | MPU-401 Trakker |
| `.mkj` | OPL 곡 | MKJamz |
| `.bam` | OPL 곡 | Bob's AdLib Music |
| `.amd` | OPL 곡 | AMUSIC |
| `.sa2` | OPL 곡 | Surprise! AdLib Tracker 2 |
| `.jbm` | OPL 곡 | JBM AdLib Music |
| `.dtm` | OPL 곡 | DeFy AdLib Tracker |
| `.ksm` | OPL 곡 | Ken Silverman 곡 (`insts.dat` 필요) |
| `.lds` · `.ld0` | OPL 곡 | LOUDNESS Sound System |
| `.rix` | OPL 곡 | Softstar RIX |
| `.cff` | OPL 곡 | BoomTracker 4 CFF |
| `.dmo` | OPL 곡 | Twin TrackPlayer DMO |
| `.xad` | OPL 곡 | XAD (BMF · Flash · Hybrid · Hyp · PSI · RAT, 순서대로 시도) |
| `.bmf` | OPL 곡 | Easy AdLib BMF |

## 칩 기록 (레지스터 덤프)

| 확장자 | 종류 | 설명 |
|---|---|---|
| `.vgm` · `.vgz` | 칩 기록 | Video Game Music (gzip 압축 포함) |
| `.s98` | 칩 기록 | S98 (일본 PC 음원 기록) |
| `.gym` | 칩 기록 | Genesis YM2612 기록 |
| `.ym` | 칩 기록 | Atari ST / AY YM 기록 |
| `.vtx` | 칩 기록 | Vortex AY 기록 |
| `.psg` | 칩 기록 | AY PSG 기록 |

## 칩 곡 (CPU · 음원 에뮬레이션)

| 확장자 | 종류 | 설명 |
|---|---|---|
| `.nsf` | 칩 곡 | NES Sound Format (확장 음원 포함, 부곡) |
| `.nsfe` | 칩 곡 | NSF Extended (부곡) |
| `.spc` | 칩 곡 | SNES SPC700 |
| `.gbs` · `.gbr` | 칩 곡 | Game Boy Sound (부곡) |
| `.hes` | 칩 곡 | PC Engine HuC6280 (부곡) |
| `.sap` | 칩 곡 | Atari 8비트 POKEY (부곡) |
| `.sgc` | 칩 곡 | SMS · Game Gear · ColecoVision (부곡) |
| `.kss` | 칩 곡 | MSX KSS (부곡) |
| `.qsf` · `.miniqsf` | 칩 곡 | Capcom QSound (PSF 계열) |
| `.ay` | 칩 곡 | ZX Spectrum AY (부곡) |
| `.pt3` | 칩 곡 | ZX ProTracker 3 |
| `.pt2` · `.stc` · `.asc` · `.sqt` | 칩 곡 | ZX ProTracker 2 · Sound Tracker · ASC Sound Master · SQ-Tracker |
| `.org` | 칩 곡 | Organya (동굴이야기 형식) |
| `.mgs` | 칩 곡 | MSX MGSDRV 곡 (드라이버 바이너리 필요) |
| `.bgm` | 칩 곡 | MSX 勤労5号 (Kinrou5) 곡 (드라이버 필요) |
| `.mpk` | 칩 곡 | MSX MPK 1.03 / 1.06 곡 (드라이버 필요) |
| `.opx` | 칩 곡 | MSX OPX4KSS 곡 (드라이버 필요) |
| `.mbm` | 칩 곡 | MSX MoonBlaster 1.4 곡 (드라이버 필요) |

## 일본 PC 음원 드라이버

| 확장자 | 종류 | 설명 |
|---|---|---|
| `.mdx` | 음원 드라이버 | X68000 MXDRV (`.pdx` ADPCM과 함께) |
| `.m` · `.m2` · `.mz` | 음원 드라이버 | PC-98 PMD (`.p86` · `.ppc` · `.pps` · `.pvi` · `.pzi` PCM과 함께) |
| `.opi` · `.ovi` · `.ozi` | 음원 드라이버 | PC-98 FMP (`.pvi` · `.pzi` PCM과 함께) |
| `.eup` | 음원 드라이버 | FM TOWNS EUPHONY |

## 아케이드 · 레트로 기종 (hoot)

| 확장자 | 종류 | 설명 |
|---|---|---|
| `.hoot` | 아케이드(hoot) | hoot 항목 파일. 롬 zip + hoot XML로 아케이드 · PC-88/98 · X68000 · MSX 등 사운드 보드 흉내 재생 (부곡) |

## 악기 · 뱅크

| 확장자 | 종류 | 설명 |
|---|---|---|
| `.bnk` | 악기 뱅크 | AdLib 악기 뱅크 (읽기 · 쓰기, GM FM 뱅크로도 사용) |
| `.snd` | 악기 뱅크 | AdLib MUS용 뱅크 |
| `.ins` | 악기 | AdLib 악기 1개 (가져오기 · 내보내기) |
| `.op2` | 악기 뱅크 | DMX GENMIDI OP2 (MIDI FM 뱅크) |
| `.ad` · `.opl` | 악기 뱅크 | Miles AIL Global Timbre Library |

## 곁 파일 (곡과 함께 읽음)

| 확장자 | 종류 | 설명 |
|---|---|---|
| `.iss` | 곁 파일 | IMS 가사 · 강조 기록 |
| `.pdx` | 곁 파일 | MDX용 ADPCM 샘플 |
| `.p86` · `.ppc` · `.pps` · `.pvi` · `.pzi` | 곁 파일 | PMD / FMP용 PCM · 효과음 |
| `.ibk` · `.sbi` | 곁 파일 | zip 안 곡을 열 때 함께 풀리는 악기 파일 (단독으로 열지는 않음) |

## 오디오 · 이미지

| 확장자 | 종류 | 설명 |
|---|---|---|
| `.wav` · `.mp3` · `.wma` · `.m4a` · `.aac` · `.flac` | 오디오 | 오디오 파일 재생 (트래커 샘플은 `.wav` 읽기 · 쓰기) |
| `.jpg` · `.jpeg` · `.png` · `.bmp` · `.gif` | 이미지 | Jukebox 앨범 그림 표시 |

## 디스크 이미지 · 압축

| 확장자 | 종류 | 설명 |
|---|---|---|
| `.d88` · `.d98` · `.88d` · `.98d` | 디스크 이미지 | PC-88 / PC-98 D88 이미지 (파일 꺼내기) |
| `.fdi` | 디스크 이미지 | Anex86 FDI |
| `.hdm` · `.tfd` · `.xdf` · `.2hd` · `.dup` | 디스크 이미지 | 날(raw) 플로피 이미지 |
| `.zip` | 압축 | zip 안의 곡을 바로 열기 (곁 파일 함께) |
| `.lzh` · `.lha` | 압축 | LHA 압축 풀기 |

## 내보내기 전용

| 확장자 | 종류 | 설명 |
|---|---|---|
| `.vgm` · `.vgz` | 내보내기 | 곡을 VGM으로 내보내기 |
| `.mid` | 내보내기 | 악보 → Standard MIDI |
| `.musicxml` · `.xml` | 내보내기 | 악보 → MusicXML |
| `.png` | 내보내기 | 악보 / 오르골 띠 그림 |
| `.txt` | 내보내기 | 텍스트 악보 |
| `.csv` | 내보내기 | hoot 목록 |

---

# 확장자별 기능 지원 표

`JukeboxView` · `JukeboxSession` · `MainForm.OpenFromBrowser / PullsFromJukebox` · 각 페이지(View) 코드 기준입니다.
표시: ✅ 가능 · ⚠️ 조건부 (아래 비고) · ❌ 불가

## 기능 이름

| 구분 | 기능 이름 | 내용 |
|---|---|---|
| 소리 | **Original Sound** (원래 소리) | 곡 형식 본래 음원 (OPL2 · OPL3 · 칩 에뮬레이션 · 트래커 샘플). MIDI는 OPL FM(GM FM 뱅크) |
| 소리 | **Windows Synthesizer** | Windows MIDI 신디사이저로 출력 |
| 소리 | **Roland MT-32** | MT-32 에뮬레이터 (mt32emu, ROM 폴더 필요) |
| 소리 | **8-bit 풍** | 칩 신디 20종: PSG · PSG+SCC · FM-PAC · PC Engine · NES · MegaDrive · GameBoy · SNES · X68000 · PC-98 · NeoGeo · CPS1 · System16 · Konami · Namco · SAA · POKEY · Taito · CPS2 · OPL4 |
| 재생 | **재생 방법** | 곡을 소리로 내는 재생기 (아래 표의 "재생기" 열) |
| 재생 | **노래방** | Jukebox 표시 방식 *노래방* · *노래방(Cyberfunk)* (곡 폴더 그림 + 가사). 가사는 같은 이름 `.ISS` 파일에서만 읽음 |
| 편집 | **Composer** | ROL 형식 피아노롤 작곡 (저장 ROL · IMS · SOP) |
| 편집 | **Instrument Maker** | OPL 악기(2-op · 4-op) 편집, 작업 뱅크 단위 |
| 편집 | **Tracker** | S3M 모델 트래커 편집기 (저장 S3M · STM · MOD · NST) |
| 변환 | **Note** | 현재 곡 → 오선 악보 (MusicXML · MIDI · PNG 내보내기, 인쇄) |
| 변환 | **Orgel Note** | 현재 곡 → 30음 오르골 종이 띠 (PNG, 실제 크기 인쇄) |
| 변환 | **Transcribe** | 오디오 파일 멜로디 채보 → Note / Composer 곡 |

## 곡 파일

| 확장자 | 원래 소리 | Windows 신디 | MT-32 | 8-bit 풍 | 재생기 | 노래방 화면 | 노래방 가사 | Composer | Instrument Maker | Tracker | Note | Orgel Note |
|---|---|---|---|---|---|---|---|---|---|---|---|---|
| `.rol` · `.ims` | ✅ OPL2 | ❌ | ❌ | ✅ | OPL2 (`.bnk` 뱅크) | ✅ | ⚠️ `.ISS` | ✅ 열기·저장 | ⚠️ 뱅크 | ❌ | ✅ | ✅ |
| `.mus` | ✅ OPL2 | ❌ | ❌ | ✅ | OPL2 (`.snd` 뱅크) | ✅ | ⚠️ `.ISS` | ⚠️ 열기만 (ROL·IMS로 저장) | ⚠️ 뱅크 | ❌ | ✅ | ✅ |
| `.sop` | ✅ OPL3 | ❌ | ❌ | ❌ | OPL3 (곡 안 악기) | ✅ | ⚠️ `.ISS` | ✅ 열기·저장 (SOP 모드) | ✅ 곡 안 4-op 악기 | ❌ | ✅ | ✅ |
| `.mid` · `.midi` · `.wrk` · `.xmi` · `.mdi` | ✅ OPL FM | ✅ | ✅ | ✅ | MIDI 신디 (SysEx로 MT-32 곡 자동 인식) | ✅ | ❌ | ⚠️ 노트로 변환 | ❌ | ❌ | ⚠️ 노트로 변환 | ⚠️ 노트로 변환 |
| `.s3m` · `.stm` · `.mod` · `.nst` | ✅ 샘플 | ❌ | ❌ | ❌ | 트래커 재생기 | ✅ | ❌ | ❌ | ❌ | ✅ 열기·저장 | ❌ | ❌ |
| `.xm` · `.it` · `.mtm` · `.669` · `.ult` · `.far` · `.ptm` · `.okt` · `.amf` · `.dbm` · `.gdm` · `.med` · `.mmd0~3` | ✅ 샘플 | ❌ | ❌ | ❌ | 확장 모듈 재생기 | ✅ | ❌ | ❌ | ❌ | ❌ 재생만 | ❌ | ❌ |
| `.ahx` · `.thx` · `.hvl` | ✅ | ❌ | ❌ | ❌ | VGM 재생기 (칩 곡) | ✅ | ❌ | ⚠️ 노트 변환 | ❌ | ❌ | ⚠️ 노트 변환 | ⚠️ 노트 변환 |
| OPL 곡 (`.imf` `.wlf` `.dro` `.raw` `.cmf` `.hsc` `.rad` `.d00` `.adl` `.a2m` `.a2t` `.hsp` `.sng` `.mad` `.got` `.mtk` `.mkj` `.bam` `.amd` `.sa2` `.jbm` `.dtm` `.ksm` `.lds` `.ld0` `.rix` `.cff` `.dmo` `.xad` `.bmf`) | ✅ OPL | ❌ | ❌ | ❌ | VGM 재생기 (OPL 에뮬) | ✅ | ❌ | ⚠️ 노트 변환 | ❌ | ❌ | ⚠️ 노트 변환 | ⚠️ 노트 변환 |
| 칩 기록 (`.vgm` `.vgz` `.s98` `.gym` `.ym` `.vtx` `.psg`) | ✅ | ❌ | ❌ | ❌ | VGM 재생기 | ✅ | ❌ | ⚠️ 노트 변환 | ❌ | ❌ | ⚠️ 노트 변환 | ⚠️ 노트 변환 |
| 칩 곡 (`.nsf` `.nsfe` `.spc` `.gbs` `.gbr` `.hes` `.sap` `.sgc` `.kss` `.qsf` `.miniqsf` `.ay` `.pt3` `.pt2` `.stc` `.asc` `.sqt` `.org`) | ✅ | ❌ | ❌ | ❌ | VGM 재생기 (CPU + 음원 에뮬) | ✅ | ❌ | ⚠️ 노트 변환 | ❌ | ❌ | ⚠️ 노트 변환 | ⚠️ 노트 변환 |
| MSX 드라이버 곡 (`.mgs` `.bgm` `.mpk` `.opx` `.mbm`) | ⚠️ 드라이버 필요 | ❌ | ❌ | ❌ | KSS로 바꿔 VGM 재생기 | ✅ | ❌ | ⚠️ 노트 변환 | ❌ | ❌ | ⚠️ 노트 변환 | ⚠️ 노트 변환 |
| 일본 PC 드라이버 (`.mdx` `.m` `.m2` `.mz` `.opi` `.ovi` `.ozi` `.eup`) | ✅ | ❌ | ❌ | ❌ | 드라이버 이식 → VGM 재생기 | ✅ | ❌ | ⚠️ 노트 변환 | ❌ | ❌ | ⚠️ 노트 변환 | ⚠️ 노트 변환 |
| `.hoot` (칩 음원 항목) | ✅ | ❌ | ❌ | ❌ | 기종 흉내 → VGM 재생기 | ✅ | ❌ | ⚠️ 노트 변환 | ❌ | ❌ | ⚠️ 노트 변환 | ⚠️ 노트 변환 |
| `.hoot` (X68000 · PC-98 MIDI 항목) | ✅ OPL FM | ✅ | ✅ | ✅ | MIDI 신디 | ✅ | ❌ | ❌ | ❌ | ❌ | ❌ | ❌ |
| 오디오 (`.wav` `.mp3` `.wma` `.m4a` `.aac` `.flac`) | ✅ | ❌ | ❌ | ❌ | Transcribe 화면에서 재생 (Jukebox ❌) | ❌ | ❌ | ⚠️ Transcribe 경유 | ❌ | ⚠️ `.wav` 샘플 | ⚠️ Transcribe 경유 | ⚠️ Transcribe 경유 |

## 악기 · 뱅크 파일

| 확장자 | 소리 | Instrument Maker | 비고 |
|---|---|---|---|
| `.bnk` | — | ✅ 열기 · 저장 | ROL · IMS 곡의 악기, GM FM 뱅크로도 사용 |
| `.ins` | — | ✅ 가져오기 · 내보내기 | 악기 1개 |
| `.snd` | — | ⚠️ 열기만 | MUS 곡 뱅크 (저장 불가) |
| `.op2` · `.ad` · `.opl` | MIDI "원래 소리"의 GM FM 뱅크 | ❌ | Sound → GM FM Bank 또는 Preferences → MIDI FM 뱅크로 지정 (`.op2` · `.bnk`만, `.ad` · `.opl`은 아직 못 읽음) |

## 비고

- **8-bit 풍 (ROL · IMS · MUS)**: 같은 틱의 MIDI 곡으로 바꿔 칩 신디로 냅니다. Windows 신디 · MT-32를 골라도 이 형식은 원래 소리(OPL2)로 납니다.
- **MIDI 원래 소리**: OPL FM + GM FM 뱅크. MT-32용 곡(SysEx 인식)은 "원래 소리"에서도 MT-32 에뮬레이터를 쓰고, ROM이 없으면 음색 번호를 GM으로 맞춰 OPL FM으로 냅니다.
- **노래방**: 표시 방식(노래방 · 노래방 Cyberfunk)은 Jukebox에서 재생되는 모든 곡에서 고를 수 있습니다. 가사 동기는 ROL · IMS · MUS · SOP + 같은 이름 `.ISS` 파일일 때만 됩니다.
- **노트 변환 (⚠️)**: Jukebox 칩 곡을 Composer · Note · Orgel Note로 가져오면 곡을 끝까지 돌려 음높이 있는 채널을 노트로 바꿉니다 (`VgmToSong`). 템포 120 BPM 고정, 음색 · 세기는 옮기지 않고, 9채널이 넘으면 SOP 20보이스가 됩니다. 저장하면 ROL / SOP입니다.
- **MIDI → Composer · Note · Orgel** (v4.0.1~): 노트로 바꿔 가져옵니다. 박당 48틱 · 템포 지도 그대로, 채널 화음은 보이스로 나눔 (멜로디 9개 넘으면 SOP 20), 드럼 채널 = 리듬 모드 BD · SD · TOM · CY · HH, 악기 = 작업 뱅크에서 GM 이름이 비슷한 것, 세기 → 보이스 볼륨, 벤드 · 서스테인 · 팬(SOP) 반영. 보이스가 모자라 넘치는 음, 리듬 5종에 없는 드럼, 리버브 · 코러스 · SysEx는 버립니다. MIDI로 재생하는 hoot 항목은 아직 재생만.
- **XM · IT 등 확장 모듈**: 재생만 됩니다. Tracker 편집기는 S3M 모델이라 S3M · STM · MOD · NST만 엽니다.
- **Instrument Maker**: 곡 파일을 직접 열지 않고 작업 뱅크를 편집합니다. ROL · IMS는 같은 이름 `.bnk`(MUS는 `.snd`)를 작업 뱅크로 씁니다. SOP는 열 때 곡 안 악기가 작업 뱅크가 됩니다.

## Transcribe (들은 음악 → 곡 파일)

| 입력 확장자 | 거치는 곳 | 출력 확장자 |
|---|---|---|
| `.wav` · `.mp3` · `.wma` · `.m4a` · `.aac` · `.flac` | Transcribe → **Note**로 보내기 | `.musicxml` · `.xml` · `.mid` · `.png` |
| (같음) | Transcribe → **Composer**로 보내기 → 저장 | `.rol` · `.ims` · `.sop` |
| (같음) | Transcribe → Composer → **Orgel Note** | `.png` (오르골 띠) |
| (같음) | Transcribe → Composer → 곡 VGM 내보내기 | `.vgm` · `.vgz` |

- 멜로디 한 줄(단선율)만 채보합니다. BPM · 격자 · 음역 · 최소 음 길이는 화면에서 정합니다.
