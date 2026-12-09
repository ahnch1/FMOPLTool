using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using AdlibComposer.App.Jukebox;
using AdlibComposer.App.Shell;
using AdlibComposer.Audio;
using AdlibComposer.Core;
using AdlibComposer.Formats;

namespace AdlibComposer.App.Views;

/// <summary>
/// Jukebox 페이지: 플레이어 데크. 곡은 창 왼쪽의 공용 폴더 / 파일 목록(<see cref="FileBrowser"/>)에서 고른다.
/// SOP(OPL3, 최대 20트랙 · 4-op · 스테레오)는 곡 안의 악기로 AudioEngine.PlaySop이 재생한다 (뱅크 필요 없음).
/// 데크: 곡 정보(곡 파일 · 불러온 악기 수/전체, 뱅크 · 악기 수, 가사 파일), 가사(같은 이름 ISS, 조합형 → 유니코드),
/// 진행 막대(끌어서 이동), 재생 · 정지 · ±5초 · 이전/다음 곡, 속도 · 키(남성/여성) · 볼륨, 채널 믹서(악기 유무 · 연주 표시 · 음량 · 켜기/끄기 · 음높이).
/// 같은 이름의 BNK가 곡 옆에 있으면 그 뱅크를 먼저 쓰고, 없으면 설정의 기본 뱅크(STANDARD.BNK)를 쓴다.
/// 재생은 공유 오디오 엔진(Workspace.Audio)을 쓰고 Composer의 곡/뱅크는 건드리지 않는다.
/// </summary>
[System.ComponentModel.DesignerCategory("Code")]   // 코드로 만든 화면: 디자이너 대신 코드로 연다
internal sealed class JukeboxView : UserControl, IShellPage
{
    private static readonly string[] SongExtensions = AdlibComposer.Player.FileCapabilities.PlayableExtensions;

    private readonly Workspace ws;
    private readonly Func<AppSettings> settings;
    private readonly Func<bool> openAudio;

    // 왼쪽 목록 (MainForm): Jukebox = 공용 폴더 / 파일 목록, Hoot = hoot 목록
    private readonly ISongList browser;

    // 오른쪽 데크
    private readonly PlayerDisplay display = new PlayerDisplay();
    private readonly LyricsPanel lyrics = new LyricsPanel();
    private readonly SeekBar seek = new SeekBar();
    private readonly Label posLabel = new Label(), lenLabel = new Label();
    private readonly ChannelMixer mixer = new ChannelMixer();
    private readonly Controls.PianoKeyboardControl keys = new Controls.PianoKeyboardControl { Interactive = false, FocusNote = 60 };
    private readonly Stepper speedStep = new Stepper(), keyStep = new Stepper(), volStep = new Stepper();
    private readonly CheckBox autoNext = new CheckBox();
    private readonly CheckBox repeat = new CheckBox();
    private readonly CheckBox rawTone = new CheckBox(), vintageSpeaker = new CheckBox();
    /// <summary>모노 / 스테레오 (소리 막대 맨 왼쪽). 0 = 스테레오, 1 = 모노.</summary>
    private readonly ComboBox channelBox = new ComboBox();
    /// <summary>8-bit 칩 소리 (소리 상자의 넷째 칸부터).</summary>
    private static readonly ChipSound[] ChipStyles = SoundStyle.Chips;
    /// <summary>
    /// 소리 스타일 하나 (예전 '원래 소리 / 8-bit' · 'MIDI 신디' · '모듈' 세 상자를 합침): 0 원래 소리 · 1 Windows 신디사이저 · 2 Roland MT-32 · 3~ 8-bit.
    /// 곡이 GM용인지 MT-32용인지는 고르지 않고 곡에서 알아본다 (<see cref="MidiSong.Standard"/>).
    /// </summary>
    private readonly ComboBox chipBox = new ComboBox();
    private const int StyleOriginal = 0, StyleWindows = 1, StyleMt32 = 2, StyleChip0 = 3;
    private bool syncingChip;
    /// <summary>
    /// 위 막대 (MainForm이 메뉴 아래 툴바 자리에 놓는다, Jukebox 페이지에서만 보임):
    /// 재생 버튼 · 다음 곡 자동 · 반복 | 속도 · 키 · 볼륨 · 초기화 | 거친 음색 · 그 시절 스피커 · 소리 스타일 | 설정. 넓이가 모자라면 묶음째 다음 줄로.
    /// </summary>
    public FlowLayoutPanel ControlBar { get; } = new FlowLayoutPanel();
    /// <summary>막대의 [설정] 버튼.</summary>
    public event Action PreferencesRequested;
    private Button playButton;
    private readonly Timer timer = new Timer { Interval = 33 };
    private readonly ToolTip tips = new ToolTip();

    // 재생 상태
    private enum PlayState { Empty, Stopped, Playing, Paused }
    private PlayState state = PlayState.Empty;
    private readonly PlaybackOptions options = new PlaybackOptions();
    private int volumePercent = 100;
    private Song song;
    /// <summary>SOP 곡이면 이것 (song은 null).</summary>
    private SopSong sopSong;
    /// <summary>Scream Tracker 곡(STM/S3M)이면 이것. 위치 = ms.</summary>
    private TrackerModule trackerSong;
    /// <summary>XM · IT 곡이면 이것. 위치 = ms.</summary>
    private ExtModule extSong;
    /// <summary>MIDI 곡(.mid / .wrk)이면 이것. 위치 = MIDI 틱.</summary>
    private MidiSong midiSong;
    /// <summary>지금 MIDI 곡이 MT-32용인가 (SysEx로 알아봄 · hoot MT-32 판 · 소리 스타일 MT-32): MT-32 에뮬레이터 또는 음색 번호를 GM에 맞춤.</summary>
    private bool midiForceMt32;
    /// <summary>VGM 곡(.vgm / .vgz)이면 이것. 위치 = ms.</summary>
    private VgmSong vgmSong;
    private List<VgmPlayer.Channel> vgmChannels = new List<VgmPlayer.Channel>();
    /// <summary>ROL · IMS를 8-bit으로 낼 때 바꾼 MIDI 곡 (곡 · 뱅크가 같으면 다시 쓰고, 다르면 새로 바꾼다).</summary>
    private MidiSong chipSong;
    private Song chipSongSource;
    private InstrumentBank chipSongBank;
    /// <summary>지금 ROL · IMS 재생이 8-bit인가 (믹서 악기 이름을 곡의 악기 이벤트로 보인다).</summary>
    private bool songChip;
    private GmBank gmBank;
    private string gmBankKey;
    private InstrumentBank bank;
    private IssLyrics iss;
    private TempoMap tempoMap;
    private double totalSeconds;
    private double pausedTick;
    private string currentPath;
    private List<string> playlist = new List<string>();
    private readonly VoiceState[] voiceStates = new VoiceState[PlaybackOptions.Voices];
    private readonly float[] levels = new float[PlaybackOptions.Voices];
    private readonly int[] lastCounts = new int[PlaybackOptions.Voices];
    private readonly bool[] voiceUsed = new bool[PlaybackOptions.Voices];
    private InstrumentBank defaultBank;
    private string defaultBankPath;

    /// <param name="hootLayout">Hoot 페이지: 가사가 없으므로 표시 방식 단추 · 가사 상자를 빼고, 믹서 (Implay)와 작은 악보 (Ocplay)를 좌우로 함께 보인다.</param>
    public JukeboxView(Workspace ws, Func<AppSettings> settings, Func<bool> openAudio, ISongList browser, bool hootLayout = false)
    {
        this.hootLayout = hootLayout;
        this.ws = ws;
        this.browser = browser;
        this.settings = settings;
        this.openAudio = openAudio;
        BackColor = DeckTheme.Back;
        DoubleBuffered = true;

        var deck = new Panel { Dock = DockStyle.Fill, BackColor = DeckTheme.Back };
        Controls.Add(deck);
        BuildDeck(deck);

        timer.Tick += delegate { Tick(); };
        VoiceColors.Changed += delegate
        {
            for (int i = 0; i < mixer.Rows.Count; i++) mixer.Rows[i].Color = ChannelColor(i);
            mixer.Invalidate();
            RefreshKeys(state == PlayState.Playing);
        };
        RebuildMixerRows();
        UpdateStepperTexts();
    }

    /// <summary>Jukebox가 재생하는 형식인가 (MP3 · WAV는 Transcribe).</summary>
    public static bool CanPlay(string path)
    {
        return Array.IndexOf(SongExtensions, (Path.GetExtension(ChipSongs.FilePart(path)) ?? "").ToLowerInvariant()) >= 0;
    }

    /// <summary>공용 파일 목록에서 재생할 수 있는 곡만 (보이는 순서).</summary>
    private List<string> CurrentListPaths()
    {
        // 곡이 여럿 든 파일 (KSS · NSF · HES)은 곡마다 한 줄 ("경로::번호")
        var l = new List<string>();
        foreach (var p in browser.Paths.Where(CanPlay))
        {
            if (ChipSongs.HasTracks(p)) l.AddRange(ChipSongs.Tracks(p).Select(t => t.path));
            else l.Add(p);
        }
        return l;
    }

    private void MarkPlaying()
    {
        // 표시 방식: 노래방은 새 곡 폴더의 그림 · 가사, Ocplay는 흐름을 비운다
        karaoke.Lyrics = lyrics.Lyrics;
        karaoke.State = null;
        karaoke.Title = display.Title ?? "";
        cyber.Lyrics = lyrics.Lyrics;
        cyber.State = null;
        cyber.Title = display.Title ?? "";
        if (karaoke.Visible && currentPath != null) karaoke.SetSong(ChipSongs.FilePart(currentPath));
        ocView.Clear();
        browser.MarkCurrent(currentPath);   // "파일::n"이면 파일 목록이 그 파일을 펼쳐 곡 줄을 고른다
    }

    /// <summary>끌어다 놓은 곡 파일만 재생한다 (다음 곡 목록 = 놓은 곡들, 하나면 그 곡만).</summary>
    public void PlayFiles(List<string> files)
    {
        var songs = files.Where(CanPlay).ToList();
        if (songs.Count == 0) return;
        PlayFile(songs[0], false);
        if (string.Equals(currentPath, Path.GetFullPath(songs[0]), StringComparison.OrdinalIgnoreCase)) playlist = songs;
    }

    /// <summary>지금 Jukebox에 올린 곡 파일 (없으면 null). Composer · Note · Orgel Note · Tracker가 이 곡을 불러온다.</summary>
    public string CurrentPath { get { return currentPath; } }

    /// <summary>지금 올린 곡이 칩 기록 곡(VGM · NSF · KSS …)이면 그 곡 (Composer · Note · Orgel Note가 노트로 바꿔 불러온다), 아니면 null.</summary>
    public VgmSong CurrentVgm { get { return vgmSong; } }

    /// <summary>재생하지 않고 곡만 올린다 (정지 상태, 다음 곡 목록 = 그 폴더): 다른 페이지에서 왼쪽 목록의 곡을 고를 때.</summary>
    public void Cue(string path)
    {
        cueOnly = true;
        try { PlayFile(path, true); }
        finally { cueOnly = false; }
    }

    private bool cueOnly;

    // 파일 안 곡 줄
    private RowStyle topRowStyle;
    /// <summary>조작 상자 (재생 버튼 · 속도/키/볼륨 · 파일 안 곡 · 진행 막대)와 그 안 흰 상자들.</summary>
    private readonly Panel controlBox = new Panel();
    private FlowLayoutPanel[] controlBoxes;
    /// <summary>표시 묶음: 표시 방식(Implay · Ocplay · 노래방)에 따라 가사 + 믹서 / 가사 + 작은 악보 / 그림 + 가사.</summary>
    private readonly Panel stage = new Panel();
    private readonly Panel lyricGap = new Panel { Dock = DockStyle.Top, Height = 8, BackColor = DeckTheme.Back };
    private readonly OcplayView ocView = new OcplayView { Dock = DockStyle.Fill, Visible = false };
    private readonly KaraokeView karaoke = new KaraokeView { Dock = DockStyle.Fill, Visible = false };
    private readonly CyberView cyber = new CyberView { Dock = DockStyle.Fill, Visible = false };
    private JukeboxViewMode viewMode = JukeboxViewMode.Implay;
    /// <summary>Hoot 페이지 배치 (생성자 hootLayout): 믹서 | 작은 악보 좌우, 가사 · 표시 방식 없음.</summary>
    private readonly bool hootLayout;
    /// <summary>Hoot 배치에서 믹서와 작은 악보 사이 틈.</summary>
    private readonly Panel sideGap = new Panel { Dock = DockStyle.Left, Width = 8, BackColor = DeckTheme.Back, Visible = false };
    private readonly FlowLayoutPanel trackRow = new FlowLayoutPanel();
    private readonly Label trackLabel = new Label();
    /// <summary>지금 곡이 든 파일의 곡 목록 (곡이 하나뿐인 파일이면 null).</summary>
    private List<(string path, string title)> fileTracks;
    private string fileTracksOf;

    /// <summary>곡이 여럿 든 파일이면 그 목록, 아니면 null (같은 파일이면 다시 읽지 않는다).</summary>
    private List<(string path, string title)> TracksOfCurrent()
    {
        string file = currentPath == null ? null : ChipSongs.FilePart(currentPath);
        if (file == null) return null;
        if (!string.Equals(file, fileTracksOf, StringComparison.OrdinalIgnoreCase))
        {
            fileTracksOf = file;
            fileTracks = null;
            try { if (ChipSongs.HasTracks(file)) { var t = ChipSongs.Tracks(file); if (t.Count > 1) fileTracks = t; } }
            catch (Exception ex) { AppLog.Warn("Jukebox", "곡 목록을 읽지 못했습니다: " + Path.GetFileName(file) + " — " + ex.Message); }
        }
        return fileTracks;
    }

    private int TrackIndex(List<(string path, string title)> t)
    {
        int i = t.FindIndex(x => string.Equals(x.path, currentPath, StringComparison.OrdinalIgnoreCase));
        return Math.Max(0, i);
    }

    /// <summary>파일 안 곡 줄: 곡이 여럿 든 파일이면 "곡 n / m · 제목"과 이전 / 다음 버튼, 아니면 숨김.</summary>
    private void UpdateTrackRow()
    {
        var t = TracksOfCurrent();
        bool show = t != null;
        if (trackRow.Visible != show)
        {
            trackRow.Visible = show;
            trackRow.Height = show ? 38 : 0;
            FitTopRow();
        }
        if (!show) return;
        int i = TrackIndex(t);
        string title = t[i].title;
        trackLabel.Text = "파일 안 곡 " + (i + 1) + " / " + t.Count + (string.IsNullOrEmpty(title) ? "" : "  ·  " + title);
    }

    /// <summary>곡이 여럿 든 파일에서 이전(-1) / 다음(+1) 곡 (다음 곡 목록은 그대로).</summary>
    private void PlayTrackInFile(int dir)
    {
        var t = TracksOfCurrent();
        if (t == null) return;
        int next = TrackIndex(t) + dir;
        if (next < 0 || next >= t.Count) return;
        PlayFile(t[next].path, false);
    }

    /// <summary>곡을 올린 뒤: 보통은 처음부터 재생, Cue면 정지 상태로 둔다.</summary>
    private void Begin()
    {
        UpdateTrackRow();
        if (!cueOnly) { StartAt(0); return; }
        pausedTick = 0;
        state = PlayState.Stopped;
        SyncPlayButton();
        Tick();
    }

    /// <summary>공용 파일 목록에서 고른 곡을 재생한다 (다음 곡 목록 = 그 폴더).</summary>
    public void Play(string path)
    {
        PlayFile(path, true);
    }

    // ================================================================ 오른쪽: 데크

    /// <summary>
    /// 배치 (UUI, 위 → 아래):
    ///   [곡 정보 (상태 줄 · 제목 · 파일 · 악기 · 가사) | 조작 상자: 재생 버튼 + 다음 곡 자동 · 반복 / 속도 · 키 · 볼륨 · 초기화 / (파일 안 곡) / 진행 막대]
    ///   [표시 묶음 (stage): 가사 176px + 채널 믹서 (가로 전체, 채널마다 한 줄, 넘치면 스크롤) — 표시 방식을 바꿔 넣을 자리]
    ///   [건반: 채널마다 울리는 음을 채널 색으로]
    /// 음색 · 스피커 · 소리 스타일은 메뉴 아래 막대 (ControlBar).
    /// </summary>
    private void BuildDeck(Control host)
    {
        var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, Padding = new Padding(12, 10, 12, 0), BackColor = DeckTheme.Back, Margin = new Padding(0) };
        topRowStyle = new RowStyle(SizeType.Absolute, 200);             // 곡 정보 | 조작 (조작 상자 높이에 맞춤)
        root.RowStyles.Add(topRowStyle);
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));       // 가사 + 믹서
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 90));       // 건반 (넓이에 맞춰 SizeChanged에서)
        host.Controls.Add(root);

        // ---------------------------------------------------------------- 위: 곡 정보 | 조작
        var top = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Margin = new Padding(0, 0, 0, 8), Padding = new Padding(0), BackColor = DeckTheme.Back };
        top.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        top.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        top.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.Controls.Add(top, 0, 0);
        display.Dock = DockStyle.Fill;
        display.Margin = new Padding(0, 0, 5, 0);
        top.Controls.Add(display, 0, 0);

        controlBox.Dock = DockStyle.Fill;
        controlBox.Margin = new Padding(5, 0, 0, 0);
        controlBox.Padding = new Padding(9);
        controlBox.BackColor = DeckTheme.Panel;
        controlBox.Paint += delegate (object o, PaintEventArgs e) { DeckTheme.Bevel(e.Graphics, new Rectangle(0, 0, controlBox.Width, controlBox.Height), true, DeckTheme.Panel, 2); };
        top.Controls.Add(controlBox, 1, 0);

        // 재생 버튼 + 다음 곡 자동 · 반복 (흰 상자, 좁으면 다음 줄로)
        var transport = WhiteBox();
        foreach (var b in new[]
        {
            DeckButton('', "", "이전 곡 (PageUp)", delegate { PlayNeighbor(-1); }),
            DeckButton('', "5초", "뒤로 5초 (←)", delegate { SeekSeconds(-5); }),
            playButton = DeckButton('', "재생", "재생 / 일시정지 (Space)", delegate { TogglePlay(); }, true),
            DeckButton('', "정지", "정지 (Esc)", delegate { StopPlay(); }),
            DeckButton('', "5초", "앞으로 5초 (→)", delegate { SeekSeconds(5); }),
            DeckButton('', "", "다음 곡 (PageDown)", delegate { PlayNeighbor(1); }),
        })
        {
            b.Height = 32;
            b.Margin = new Padding(0, 0, 4, 2);
            transport.Controls.Add(b);
        }
        autoNext.Text = "다음 곡 자동 재생";
        autoNext.Checked = true;
        repeat.Text = "반복 재생";
        tips.SetToolTip(repeat, "곡이 끝나면 같은 곡을 처음부터 다시 (다음 곡 자동 재생보다 먼저)");
        foreach (var cb in new[] { autoNext, repeat })
        {
            cb.ForeColor = DeckTheme.TextDark;
            cb.BackColor = DeckTheme.Inset;
            cb.Font = ShellTheme.Ui;
            cb.AutoSize = true;
            cb.Margin = new Padding(cb == autoNext ? 10 : 6, 7, 0, 2);
            transport.Controls.Add(cb);
        }

        // 속도 / 키 / 볼륨 / 초기화 (흰 상자)
        var adjust = WhiteBox();
        speedStep.Caption = "속도";
        speedStep.MinusText = "느리게";
        speedStep.PlusText = "빠르게";
        speedStep.Width = 210;
        speedStep.ValueText = () => Math.Round(options.Speed * 100) + "%";
        speedStep.Step += d => SetSpeed(Math.Round(options.Speed * 100) + d * 5);
        keyStep.Caption = "키";
        keyStep.MinusText = "♂ 남성";
        keyStep.PlusText = "여성 ♀";
        keyStep.Width = 172;
        keyStep.ValueText = () => DeckTheme.KeyText(options.Transpose);
        keyStep.Step += d => SetKey(options.Transpose + d);
        volStep.Caption = "볼륨";
        volStep.Width = 144;
        volStep.ValueText = () => volumePercent + "%";
        volStep.Step += d => SetVolume(volumePercent + d * 10);
        tips.SetToolTip(speedStep, "재생 속도 50% ~ 200% (휠로도 조절) · 초기화 = 오른쪽 '초기화'");
        tips.SetToolTip(keyStep, "키(피치): 남성(낮게) / 여성(높게), 반음 단위 · 드럼은 그대로");
        tips.SetToolTip(volStep, "볼륨 0% ~ 150%");
        foreach (var st in new[] { speedStep, keyStep, volStep }) { st.BackColor = DeckTheme.Inset; st.Margin = new Padding(0, 0, 8, 2); adjust.Controls.Add(st); }
        var reset = DeckButton('', "초기화", "속도 · 키 · 채널 켜기/음높이를 처음 상태로 (볼륨은 그대로)", delegate { ResetAdjustments(); });
        reset.Height = 30;
        reset.Width = 84;
        reset.Margin = new Padding(0, 2, 0, 2);
        adjust.Controls.Add(reset);

        // 파일 안 곡: 곡이 여럿 든 파일(NSF · KSS · HES · GBS · hoot · XMI …)의 이전 / 다음 곡 (그런 파일일 때만)
        trackRow.Dock = DockStyle.Top;
        trackRow.Height = 0;
        trackRow.Margin = new Padding(0);
        trackRow.BackColor = DeckTheme.Panel;
        trackRow.WrapContents = false;
        trackRow.Padding = new Padding(0, 6, 0, 0);
        trackRow.Visible = false;
        foreach (var b in new[] { DeckButton('', "이전", "파일 안 이전 곡 (Shift+PageUp)", delegate { PlayTrackInFile(-1); }),
                                  DeckButton('', "다음", "파일 안 다음 곡 (Shift+PageDown)", delegate { PlayTrackInFile(1); }) })
        {
            b.Height = 28;
            trackRow.Controls.Add(b);
        }
        trackLabel.AutoSize = true;
        trackLabel.Font = DeckTheme.Info;
        trackLabel.ForeColor = DeckTheme.TextDark;
        trackLabel.Margin = new Padding(6, 6, 0, 0);
        trackRow.Controls.Add(trackLabel);

        // 진행 막대 + 시간 (지금 / 곡 전체)
        var seekRow = new Panel { Dock = DockStyle.Top, Height = SeekRowHeight, Margin = new Padding(0), Padding = new Padding(0, 6, 0, 0), BackColor = DeckTheme.Panel };
        foreach (var l in new[] { posLabel, lenLabel })
        {
            l.Dock = l == posLabel ? DockStyle.Left : DockStyle.Right;
            l.Width = 54;
            l.Font = DeckTheme.Mono;
            l.ForeColor = DeckTheme.Lcd;
            l.BackColor = DeckTheme.Inset;
            l.BorderStyle = BorderStyle.Fixed3D;
            l.TextAlign = ContentAlignment.MiddleCenter;
            l.Text = "00:00";
        }
        seek.Dock = DockStyle.Fill;
        seek.Enabled = false;
        seek.SeekRequested += f => SeekToFraction(f);
        seek.Scrubbing += f => posLabel.Text = DeckTheme.Clock(f * totalSeconds);
        seekRow.Controls.Add(seek);
        seekRow.Controls.Add(posLabel);
        seekRow.Controls.Add(lenLabel);
        tips.SetToolTip(lenLabel, "곡 전체 시간");

        // Dock Top은 나중에 넣은 것이 위: 아래 것부터
        controlBox.Controls.Add(seekRow);
        controlBox.Controls.Add(trackRow);
        controlBox.Controls.Add(Spacer());
        controlBox.Controls.Add(adjust);
        controlBox.Controls.Add(Spacer());
        controlBox.Controls.Add(transport);
        controlBoxes = new[] { transport, adjust };
        controlBox.SizeChanged += delegate { FitTopRow(); };

        // 메뉴 아래 막대 (ControlBar): 음색 · 스피커 · 소리 스타일 · 설정
        ControlBar.Dock = DockStyle.Top;
        ControlBar.AutoSize = true;
        ControlBar.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        ControlBar.WrapContents = true;
        ControlBar.BackColor = DeckTheme.Back;
        ControlBar.Padding = new Padding(12, 0, 12, 4);
        ControlBar.Paint += delegate (object o, PaintEventArgs e) { using (var pen = new Pen(DeckTheme.PanelDark)) e.Graphics.DrawLine(pen, 0, ControlBar.Height - 1, ControlBar.Width, ControlBar.Height - 1); };

        // 음색 / 스피커
        var sound = BarGroup();
        channelBox.DropDownStyle = ComboBoxStyle.DropDownList;
        channelBox.Items.Add("스테레오");
        channelBox.Items.Add("모노");
        channelBox.Font = ShellTheme.Ui;
        channelBox.Width = 84;
        channelBox.Margin = new Padding(0, 10, 0, 0);
        channelBox.SelectedIndex = settings().JukeboxMono ? 1 : 0;
        tips.SetToolTip(channelBox, "스테레오 = 곡의 왼쪽 · 오른쪽 그대로\n모노 = 왼쪽 · 오른쪽을 섞어 두 쪽에 같은 소리 (스피커 하나로 듣던 그 시절처럼) · 모든 곡 · 재생 중에도 바로");
        channelBox.SelectedIndexChanged += delegate { settings().JukeboxMono = channelBox.SelectedIndex == 1; ApplySound(); SaveSettings(); };
        sound.Controls.Add(channelBox);
        rawTone.Text = "거친 음색";
        vintageSpeaker.Text = "그 시절 스피커";
        foreach (var cb in new[] { rawTone, vintageSpeaker })
        {
            cb.ForeColor = DeckTheme.TextDark;
            cb.Font = ShellTheme.Ui;
            cb.AutoSize = true;
            cb.Margin = new Padding(12, 13, 0, 0);
            sound.Controls.Add(cb);
        }
        var styleLabel = BarLabel("소리");
        styleLabel.Margin = new Padding(14, 13, 0, 0);
        sound.Controls.Add(styleLabel);
        chipBox.DropDownStyle = ComboBoxStyle.DropDownList;
        // v4.0: 칸 이름은 영어 (Sound 메뉴와 같다). 지금 곡에 쓸 수 없는 칸은 회색 (FileCapabilities 표)
        for (int i = 0; i < SoundStyle.Count; i++) chipBox.Items.Add(SoundStyle.Name(i));
        chipBox.DrawMode = DrawMode.OwnerDrawFixed;
        chipBox.DrawItem += DrawStyleItem;
        chipBox.Font = ShellTheme.Ui;
        chipBox.Width = 230;
        chipBox.Margin = new Padding(4, 10, 0, 0);
        sound.Controls.Add(chipBox);
        rawTone.Checked = settings().JukeboxRawTone;
        chipBox.SelectedIndex = StyleIndex();
        tips.SetToolTip(chipBox, "소리 스타일: 곡을 어떤 소리로 낼지 하나만 고른다 (MIDI · ROL · IMS — 칩 기록 곡 · 모듈은 늘 Original Sound)\n지금 곡에 쓸 수 없는 칸은 회색 (Sound 메뉴와 같음)\n"
            + "Original Sound = 곡이 만들어진 소리: ROL · IMS · SOP는 OPL, MIDI는 OPL FM (GM 뱅크) — MT-32용 MIDI (SysEx로 알아봄)는 MT-32 에뮬레이터 (ROM이 없으면 음색 번호를 GM에 맞춰 FM)\n"
            + "Windows Synthesizer = MIDI를 Windows MIDI 장치로 (MT-32 곡은 GM 번호로)\n"
            + "Roland MT-32 = MIDI를 모두 MT-32 에뮬레이터로 (그 시절 MT-32에 꽂아 듣듯 — GM 곡은 악기가 달라짐, 설정의 MT-32 ROM 폴더)\n"
            + "아래는 GXSCC처럼 옛 게임기 칩 소리 (MT-32 곡은 음색 번호를 GM에 맞춤):\n8-bit PSG = PSG만: 사각파 6음 + PSG 드럼\n8-bit PSG + SCC = SCC+ 파형 15음 + PSG 드럼\nMSX FM-PAC = YM2413 내장 악기 15음 + 리듬 모드\nPC엔진 (HES) = HuC6280 파형 12음 + 톤 · 노이즈 드럼\nNES (패미컴) = 사각파 4 + 삼각파 2 (베이스) + 노이즈 드럼\n메가드라이브 = YM2612 FM 12음 + SN76489 드럼\n게임보이 = 사각파 4 + 파형 2 (베이스) + 노이즈 드럼\n슈퍼패미컴 = S-DSP BRR 샘플 13음 + 에코 + 샘플 · 노이즈 드럼\nROL · IMS는 BNK 악기 이름으로 GM 악기 갈래를 골라 엔벨로프 · 파형을 정한다 · 바꾸면 그 자리에서 새 소리로");
        chipBox.SelectedIndexChanged += delegate
        {
            if (syncingChip) return;
            if (!SoundStyle.Supports(currentPath, chipBox.SelectedIndex))
            {
                // 회색 칸: 고르지 않고 설정 칸으로 되돌린다 (까닭은 로그 · 상태 줄)
                AppLog.Info("Jukebox", SoundStyle.Name(chipBox.SelectedIndex) + ": " + AdlibComposer.Player.FileCapabilities.SoundNote(currentPath, SoundStyle.KindOf(chipBox.SelectedIndex)));
                SyncSoundBoxes();
                return;
            }
            ApplyStyle(chipBox.SelectedIndex);
            SaveSettings();
            SyncSoundBoxes();
            ReloadMidiSynth();
        };
        vintageSpeaker.Checked = settings().JukeboxVintageSpeaker;
        tips.SetToolTip(rawTone, "끔 = 표준: 오늘 FM 카드를 새로 설계했다면 냈을 소리 (되먹임을 조금 줄이고 12kHz 위를 살짝 깎음)\n켬 = 거칠게: 칩이 낸 소리 그대로 · ROL / IMS / SOP에만");
        tips.SetToolTip(vintageSpeaker, "모니터 옆에 놓던 작은 PC 스피커로 듣는 소리 흉내 (저음이 빠지고 중고음이 튐)");
        rawTone.CheckedChanged += delegate { settings().JukeboxRawTone = rawTone.Checked; ApplySound(); SaveSettings(); };
        vintageSpeaker.CheckedChanged += delegate { settings().JukeboxVintageSpeaker = vintageSpeaker.Checked; ApplySound(); SaveSettings(); };
        ControlBar.Controls.Add(sound);

        // 설정 (MIDI 신디 · 모듈은 '소리' 상자 하나로 합침 — 곡이 GM용인지 MT-32용인지는 곡에서 알아본다)
        var midi = BarGroup();
        var prefs = DeckButton(Glyphs.Settings, "설정", "Preferences (Ctrl+,)", delegate { PreferencesRequested?.Invoke(); });
        prefs.Margin = new Padding(14, 0, 0, 0);
        midi.Controls.Add(prefs);
        ControlBar.Controls.Add(midi);
        SyncSoundBoxes();

        // ---------------------------------------------------------------- 가운데: 표시 묶음 (가사 + 믹서)
        // 표시 방식(배리에이션)을 바꿔 넣을 자리: 지금은 위 가사 176px, 아래 채널 믹서 (가로 전체)
        stage.Dock = DockStyle.Fill;
        stage.Margin = new Padding(0, 0, 0, 8);
        stage.BackColor = DeckTheme.Back;
        lyrics.Dock = DockStyle.Top;
        lyrics.Height = 88;
        mixer.Dock = DockStyle.Fill;
        mixer.MuteToggled += v => SetMute(v, !options.VoiceMute[v]);
        mixer.SoloRequested += Solo;
        mixer.PitchStep += (v, d) => SetVoicePitch(v, options.VoiceTranspose[v] + d);
        stage.Controls.Add(ocView);
        if (hootLayout) { stage.Controls.Add(sideGap); stage.Controls.Add(mixer); }   // 독은 뒤에 넣은 것부터: 믹서 (왼쪽) · 틈 · 악보 (나머지)
        else stage.Controls.Add(mixer);
        stage.Controls.Add(karaoke);
        stage.Controls.Add(cyber);
        stage.Controls.Add(lyricGap);
        stage.Controls.Add(lyrics);
        root.Controls.Add(stage, 0, 1);
        display.ViewModeRequested += m => { SetViewMode(m); };
        display.BankPickRequested += PickBank;
        display.BankForceToggled += ToggleForceBank;
        tips.SetToolTip(ocView, "Ocplay: 채널 색 막대가 흐르는 작은 악보 (오른쪽 끝 = 지금) · 아래 = 채널마다 음량");
        tips.SetToolTip(karaoke, "노래방: 곡 폴더(없으면 설정의 그림 폴더)의 그림을 10초마다 바꿔 보이고 가사를 겹쳐 그린다\n클릭 = 다음 그림 · 그림이 없을 때 두 번 클릭 = 그림 폴더 고르기");
        karaoke.Click += delegate { if (karaoke.HasImages) karaoke.NextImage(); };
        karaoke.FallbackFolder = () => settings().KaraokeFolderPath;
        karaoke.ChooseFolderRequested += ChooseKaraokeFolder;
        cyber.LayerText = settings().CyberLayers;
        cyber.LayersChanged += delegate { settings().CyberLayers = cyber.LayerText; SaveSettings(); };
        string saved = hootLayout ? "implay" : settings().JukeboxView ?? "";
        display.ShowModes = !hootLayout;
        ApplyViewMode(saved == "ocplay" ? JukeboxViewMode.Ocplay : saved == "karaoke" ? JukeboxViewMode.Karaoke : saved == "cyber" ? JukeboxViewMode.Cyber : JukeboxViewMode.Implay);
        // 가사는 176px까지, 자리가 모자라면 믹서(4줄 이상)를 먼저 두고 줄인다
        stage.SizeChanged += delegate
        {
            if (hootLayout) { int mw = Math.Max(120, (stage.ClientSize.Width - sideGap.Width) / 2); if (mixer.Width != mw) mixer.Width = mw; return; }
            int h = Math.Max(56, Math.Min(88, stage.Height - lyricGap.Height - 4 * 35 - 16));   // 가사는 88px까지 (아래 믹서 · 악보를 크게)
            if (lyrics.Height != h) lyrics.Height = h;
        };

        // ---------------------------------------------------------------- 아래: 건반
        // 옛 DOS 플레이어처럼: 오목한 상자 안에 회색 흰 건반 · 검은 건반, 울리는 건반은 채널 색으로 꽉 칠한다
        var keyBox = new Panel { Dock = DockStyle.Fill, Margin = new Padding(0, 0, 0, 8), Padding = new Padding(8, 6, 8, 6), BackColor = DeckTheme.Panel };
        keyBox.Paint += delegate (object o, PaintEventArgs e) { DeckTheme.Bevel(e.Graphics, new Rectangle(0, 0, keyBox.Width, keyBox.Height), false, keyBox.BackColor, 2); };
        keys.Dock = DockStyle.Fill;
        // Instrument Maker 건반 색, 울리는 건반은 채널 색으로 꽉 칠한다. C0 ~ B8 (9옥타브) 전체를 넓이에 맞추고 높이는 흰 건반 1:5 비율로
        keys.SolidLit = true;
        keys.FitLow = KeysLow;
        keys.FitHigh = KeysHigh;
        root.SizeChanged += delegate
        {
            int w = root.ClientSize.Width - 24 - 16;   // 상자 여백 · 안쪽 여백
            if (w <= 0) return;
            int h = keys.PreferredHeight(w) + 12 + 8;  // + 안쪽 위아래 · 아래 여백
            if (Math.Abs(root.RowStyles[2].Height - h) > 0.5f) root.RowStyles[2].Height = h;
        };
        tips.SetToolTip(keys, "채널마다 지금 울리는 음 (색 = 믹서의 보이스 선택 칸 색, 키 · 채널 음높이 반영)");
        keyBox.Controls.Add(keys);
        root.Controls.Add(keyBox, 0, 2);
    }

    /// <summary>Jukebox 건반 음역: C0 ~ B8 (9옥타브, OPL · MIDI 곡이 쓰는 음 거의 전부).</summary>
    private const int KeysLow = 12, KeysHigh = 119;

    /// <summary>조작 상자 안 흰 상자 (버튼 줄): 좁으면 다음 줄로 넘긴다 (높이는 FitTopRow가 맞춘다).</summary>
    private static FlowLayoutPanel WhiteBox()
    {
        var b = new FlowLayoutPanel { Dock = DockStyle.Top, WrapContents = true, Margin = new Padding(0), Padding = new Padding(6, 6, 6, 4), BackColor = DeckTheme.Inset };
        b.Paint += delegate (object o, PaintEventArgs e) { DeckTheme.Bevel(e.Graphics, new Rectangle(0, 0, b.Width, b.Height), false, DeckTheme.Inset, 1); };
        return b;
    }

    private static Panel Spacer() { return new Panel { Dock = DockStyle.Top, Height = 6, BackColor = DeckTheme.Panel }; }

    private const int SeekRowHeight = 36;

    /// <summary>흰 상자 높이를 넓이에 맞춰 (줄 바꿈) 다시 잡고, 위 줄 높이 = 조작 상자 높이 (곡 정보 상자가 같이 맞춘다).</summary>
    /// <summary>노래방 그림 폴더를 고르고 설정(KaraokeFolder)에 남긴 뒤 그림을 다시 읽는다.</summary>
    private void ChooseKaraokeFolder()
    {
        using (var dlg = new FolderBrowserDialog { Description = "노래방 그림 폴더 (JPG · PNG · BMP · GIF): 곡 폴더에 그림이 없을 때 쓴다", UseDescriptionForTitle = true, ShowNewFolderButton = false })
        {
            string start = settings().KaraokeFolderPath;
            if (start != null && Directory.Exists(start)) dlg.SelectedPath = start;
            if (dlg.ShowDialog(FindForm()) != DialogResult.OK) return;
            settings().KaraokeFolder = AppSettings.ToStored(dlg.SelectedPath);
            SaveSettings();
        }
        karaoke.Reload(currentPath != null ? ChipSongs.FilePart(currentPath) : null);
        AppLog.Info("Jukebox", "노래방 그림 폴더: " + settings().KaraokeFolderPath + (karaoke.HasImages ? "" : " (그림 없음)"));
    }

    /// <summary>곡 정보 상자의 단추로 표시 방식을 바꾸고 설정에 남긴다.</summary>
    public void SetViewMode(JukeboxViewMode m)
    {
        if (m == viewMode || hootLayout) return;
        ApplyViewMode(m);
        settings().JukeboxView = m == JukeboxViewMode.Ocplay ? "ocplay" : m == JukeboxViewMode.Karaoke ? "karaoke" : m == JukeboxViewMode.Cyber ? "cyber" : "implay";
        SaveSettings();
    }

    private void ApplyViewMode(JukeboxViewMode m)
    {
        viewMode = m;
        stage.SuspendLayout();
        if (hootLayout)
        {
            // Hoot: 믹서 (왼쪽 절반) | 작은 악보 (오른쪽), 가사 · 노래방 없음
            mixer.Dock = DockStyle.Left;
            mixer.Width = Math.Max(120, (stage.ClientSize.Width - sideGap.Width) / 2);
            mixer.Visible = ocView.Visible = sideGap.Visible = true;
            karaoke.Visible = cyber.Visible = lyrics.Visible = lyricGap.Visible = false;
            stage.ResumeLayout();
            display.ViewMode = m;
            display.Invalidate();
            ocView.Clear();
            RefreshMixer();
            return;
        }
        mixer.Visible = m == JukeboxViewMode.Implay;
        ocView.Visible = m == JukeboxViewMode.Ocplay;
        karaoke.Visible = m == JukeboxViewMode.Karaoke;
        cyber.Visible = m == JukeboxViewMode.Cyber;
        lyrics.Visible = lyricGap.Visible = m != JukeboxViewMode.Karaoke && m != JukeboxViewMode.Cyber;
        stage.ResumeLayout();
        display.ViewMode = m;
        display.Invalidate();
        if (m == JukeboxViewMode.Karaoke) karaoke.SetSong(currentPath != null ? ChipSongs.FilePart(currentPath) : null);
        if (m == JukeboxViewMode.Ocplay) ocView.Clear();
        RefreshMixer();
    }

    private void FitTopRow()
    {
        if (controlBoxes == null || topRowStyle == null) return;
        int h = controlBox.Padding.Vertical + SeekRowHeight + 6 * 2 + (trackRow.Visible ? trackRow.Height : 0);
        foreach (var b in controlBoxes)
        {
            int ph = b.GetPreferredSize(new Size(Math.Max(1, b.Width), 0)).Height;
            if (b.Height != ph) b.Height = ph;
            h += ph;
        }
        h = Math.Max(176, h) + 8;   // + 아래 여백
        if (Math.Abs(topRowStyle.Height - h) > 0.5f) topRowStyle.Height = h;
    }

    /// <summary>돋움 버튼 (누르면 오목, 선 모양은 옛 DOS 버튼). primary(재생) = 청록 바탕 흰 글자.</summary>
    private Button DeckButton(char glyph, string text, string tip, EventHandler click, bool primary = false)
    {
        Color fore = primary ? Color.White : DeckTheme.TextDark;
        var b = new Button
        {
            FlatStyle = FlatStyle.Flat, Height = 38, Width = string.IsNullOrEmpty(text) ? 42 : primary ? 96 : 68,
            BackColor = primary ? InstTheme.Accent : DeckTheme.Panel, ForeColor = fore,
            Font = DeckTheme.Info, Text = string.IsNullOrEmpty(text) ? "" : " " + text, Image = GlyphImages.Get(glyph, 16, fore),
            ImageAlign = string.IsNullOrEmpty(text) ? ContentAlignment.MiddleCenter : ContentAlignment.MiddleLeft,
            TextImageRelation = TextImageRelation.ImageBeforeText, Margin = new Padding(0, 0, 6, 0), TabStop = false, Cursor = Cursors.Hand,
        };
        b.FlatAppearance.BorderSize = 0;
        b.FlatAppearance.MouseOverBackColor = primary ? InstTheme.AccentDark : DeckTheme.Hover;
        b.FlatAppearance.MouseDownBackColor = b.FlatAppearance.MouseOverBackColor;
        bool down = false;
        b.MouseDown += delegate { down = true; b.Invalidate(); };
        b.MouseUp += delegate { down = false; b.Invalidate(); };
        b.MouseLeave += delegate { if (down) { down = false; b.Invalidate(); } };
        b.Paint += delegate (object o, PaintEventArgs e) { BevelEdge(e.Graphics, b.ClientRectangle, !down, primary); };
        b.Click += click;
        tips.SetToolTip(b, tip);
        return b;
    }

    /// <summary>버튼 둘레에 돋움/오목 테두리만 (안쪽은 버튼이 그린 그대로). primary는 초록 테두리.</summary>
    private static void BevelEdge(Graphics g, Rectangle r, bool raised, bool primary)
    {
        Color lt = primary ? (raised ? Color.FromArgb(124, 208, 199) : InstTheme.AccentDark) : raised ? DeckTheme.PanelLight : DeckTheme.PanelDark;
        Color dk = primary ? (raised ? InstTheme.AccentDark : Color.FromArgb(124, 208, 199)) : raised ? DeckTheme.PanelDark : DeckTheme.PanelLight;
        using (var pl = new Pen(lt))
        using (var pd = new Pen(dk))
            for (int i = 0; i < 2; i++)
            {
                g.DrawLine(pl, r.Left + i, r.Top + i, r.Right - 1 - i, r.Top + i);
                g.DrawLine(pl, r.Left + i, r.Top + i, r.Left + i, r.Bottom - 1 - i);
                g.DrawLine(pd, r.Left + i, r.Bottom - 1 - i, r.Right - 1 - i, r.Bottom - 1 - i);
                g.DrawLine(pd, r.Right - 1 - i, r.Top + i, r.Right - 1 - i, r.Bottom - 1 - i);
            }
    }

    // ================================================================ 곡 불러오기

    private void PlayFile(string path, bool fromList)
    {
        if (path == null) return;
        try { path = Path.GetFullPath(path); } catch (Exception) { }
        // 새 곡을 읽기 전에 지금 곡부터 멈춤 (멈춤 단추와 같게) — hoot 항목 · PMD 등은 읽기 (기계 세우기 · 렌더)가 길어 그동안 앞 곡이 계속 들렸다
        StopPlay();
        if (SopFormat.IsSop(path)) { PlaySopFile(path, fromList); return; }
        if (ExtModule.IsExtModule(path)) { PlayExtFile(path, fromList); return; }
        if (TrackerFiles.IsTracker(path)) { PlayTrackerFile(path, fromList); return; }
        if (MidiFiles.IsMidi(path) || HootSongs.IsMidi(path)) { PlayMidiFile(path, fromList); return; }
        if (ChipSongs.IsChipSong(path)) { PlayVgmFile(path, fromList); return; }
        Song s;
        try
        {
            var fmt = ws.Formats.FindSong(path);
            if (fmt == null || !fmt.CanRead) throw new InvalidDataException("읽을 수 없는 곡 형식입니다.");
            using (var fs = ZipPath.OpenRead(path)) s = fmt.Read(fs);
            s.FilePath = path;
            s.Title = System.Text.RegularExpressions.Regex.Replace(s.Title ?? "", @"\s{2,}", " ").Trim();   // IMS 제목은 칸을 맞추느라 공백이 많다
            if (s.Title.Length == 0 || s.Title == "Untitled") s.Title = Path.GetFileNameWithoutExtension(path);
        }
        catch (Exception ex)
        {
            AppLog.Error("Jukebox", "곡을 열 수 없습니다: " + Path.GetFileName(path), ex);
            return;
        }

        StopEngine();
        song = s;
        sopSong = null;
        trackerSong = null; extSong = null;
        midiSong = null;
        vgmSong = null;
        currentPath = path;
        if (fromList) playlist = CurrentListPaths();
        bool sameName;
        bank = FindBank(path, out sameName);
        iss = FindLyrics(path);
        tempoMap = new TempoMap(song);
        totalSeconds = tempoMap.SecondsAt(song.LengthTicks);
        pausedTick = 0;

        // 곡마다 채널 조절은 처음 상태로 (속도 / 키 / 볼륨은 유지)
        for (int v = 0; v < PlaybackOptions.Voices; v++) { options.VoiceMute[v] = false; options.VoiceTranspose[v] = 0; levels[v] = 0; }

        for (int v = 0; v < song.VoiceCount; v++) voiceUsed[v] = song.Voices[v].Notes.Count > 0;

        display.Title = song.Title;
        display.SongFile = Path.GetFileName(path);
        display.SongTag = null;
        display.InfoLine = null;
        var used = ShowBank(sameName);
        display.LyricFile = iss != null ? Path.GetFileNameWithoutExtension(path) + ".ISS" + (iss.Encoding == KoreanText.Kind.Wansung ? " · 완성형" : " · 조합형") : null;
        display.TotalSeconds = totalSeconds;
        display.Mode = SongModeText();
        lyrics.Lyrics = iss;
        lyrics.State = null;
        lenLabel.Text = DeckTheme.Clock(totalSeconds);
        seek.Enabled = true;
        RebuildMixerRows();
        MarkPlaying();

        string missing = string.Join(", ", used.Where(n => bank == null || bank.Find(n) == null));
        AppLog.Info("Jukebox", "재생: " + Path.GetFileName(path) + " — 악기 " + display.Loaded + "/" + used.Count + ", 뱅크 " + display.BankFile + (display.BankForced ? " (강제)" : sameName ? " (같은 이름)" : "")
            + (iss != null ? ", 가사 " + iss.Lines.Count + "줄" : ""), missing.Length > 0 ? "뱅크에 없는 악기: " + missing : null);

        Begin();
    }

    /// <summary>SOP 곡: 악기가 곡 안에 들어 있어 뱅크를 찾지 않는다. 가사는 ROL/IMS처럼 같은 이름의 ISS.</summary>
    private void PlaySopFile(string path, bool fromList)
    {
        SopSong s;
        try { s = SopFormat.Load(path); }
        catch (Exception ex)
        {
            AppLog.Error("Jukebox", "곡을 열 수 없습니다: " + Path.GetFileName(path), ex);
            return;
        }
        string title = System.Text.RegularExpressions.Regex.Replace(s.Title ?? "", @"\s{2,}", " ").Trim();
        if (title.Length == 0) title = Path.GetFileNameWithoutExtension(path);

        StopEngine();
        song = null;
        sopSong = s;
        trackerSong = null; extSong = null;
        midiSong = null;
        vgmSong = null;
        currentPath = path;
        if (fromList) playlist = CurrentListPaths();
        bank = null;
        iss = FindLyrics(path);
        tempoMap = null;
        totalSeconds = s.SecondsAt(s.LengthTicks);
        pausedTick = 0;
        for (int v = 0; v < PlaybackOptions.Voices; v++) { options.VoiceMute[v] = false; options.VoiceTranspose[v] = 0; levels[v] = 0; voiceUsed[v] = false; }

        var used = new HashSet<int>();
        int fourOp = 0;
        for (int t = 0; t < s.TrackCount; t++)
        {
            voiceUsed[t] = s.Tracks[t].NoteCount > 0;
            foreach (var e in s.Tracks[t].Events)
                if (e.Type == SopEventType.Instrument && e.Value < s.Instruments.Count && !s.Instruments[e.Value].IsEmpty && used.Add(e.Value) && s.Instruments[e.Value].Is4Op) fourOp++;
        }
        int active = voiceUsed.Count(u => u);

        display.Title = title;
        display.SongFile = Path.GetFileName(path);
        display.SongTag = null;
        display.BankButtons = false;
        display.InfoLine = null;
        display.Loaded = used.Count;
        display.Total = used.Count;
        display.BankFile = "곡 안 악기 " + s.Instruments.Count(i => !i.IsEmpty) + "개" + (fourOp > 0 ? " (4-op " + fourOp + ")" : "");
        display.BankCount = used.Count;
        display.BankSameName = false;
        display.LyricFile = iss != null ? Path.GetFileNameWithoutExtension(path) + ".ISS" + (iss.Encoding == KoreanText.Kind.Wansung ? " · 완성형" : " · 조합형") : null;
        display.TotalSeconds = totalSeconds;
        display.Mode = "SOP · OPL3 " + active + "/" + s.TrackCount + "트랙" + (s.Percussive ? " · 리듬" : "") + " · " + s.BeatsPerMeasure + "/4 · 박당 " + s.TickBeat + "틱";
        lyrics.Lyrics = iss;
        lyrics.State = null;
        lenLabel.Text = DeckTheme.Clock(totalSeconds);
        seek.Enabled = true;
        RebuildMixerRows();
        MarkPlaying();

        AppLog.Info("Jukebox", "재생: " + Path.GetFileName(path) + " — SOP " + active + "트랙, 악기 " + used.Count + "개" + (fourOp > 0 ? " (4-op " + fourOp + ")" : "")
            + (iss != null ? ", 가사 " + iss.Lines.Count + "줄" : ""));
        Begin();
    }

    /// <summary>
    /// XM (FastTracker 2) · IT (Impulse Tracker) 곡: 악기 · 샘플은 곡 안, 가사 없음. 길이는 끝(또는 되돌아가는 곳)까지 빨리 돌려 잰다.
    /// 위치 단위는 ms. 채널 믹서 = 패턴 채널 (32개까지).
    /// </summary>
    private void PlayExtFile(string path, bool fromList)
    {
        ExtModule m;
        double seconds;
        try { m = ExtModule.Load(path); seconds = ExtModulePlayer.MeasureSeconds(m); }
        catch (Exception ex)
        {
            AppLog.Error("Jukebox", "곡을 열 수 없습니다: " + Path.GetFileName(path), ex);
            return;
        }
        StopEngine();
        song = null; sopSong = null; midiSong = null; vgmSong = null; trackerSong = null;
        extSong = m;
        currentPath = path;
        if (fromList) playlist = CurrentListPaths();
        bank = null;
        iss = null;
        tempoMap = null;
        totalSeconds = seconds;
        pausedTick = 0;
        int channels = Math.Min(PlaybackOptions.Voices, m.Channels);
        for (int v = 0; v < PlaybackOptions.Voices; v++) { options.VoiceMute[v] = false; options.VoiceTranspose[v] = 0; levels[v] = 0; voiceUsed[v] = false; }
        foreach (int o in m.PlayOrders())
        {
            var p = m.Patterns[o];
            for (int r = 0; r < p.Rows; r++)
                for (int c = 0; c < Math.Min(channels, p.Channels); c++)
                {
                    var cell = p[r, c];
                    if (cell.Note >= 1 && cell.Note <= 120 && !m.ChannelMuted[c]) voiceUsed[c] = true;
                }
        }
        int samples = m.Samples.Count(s => s.Length > 0);
        int instruments = m.IsIt && !m.UseInstruments ? 0 : m.Instruments.Count;
        string title = (m.Title ?? "").Trim();
        if (title.Length == 0) title = Path.GetFileNameWithoutExtension(path);

        display.Title = title;
        display.SongFile = Path.GetFileName(path);
        display.SongTag = null;
        display.BankButtons = false;
        display.InfoLine = null;
        display.Loaded = samples;
        display.Total = samples;
        display.BankFile = (instruments > 0 ? "곡 안 악기 " + instruments + "개 · " : "곡 안 ") + "샘플 " + samples + "개";
        display.BankCount = samples;
        display.BankSameName = false;
        display.LyricFile = null;
        display.TotalSeconds = totalSeconds;
        display.Mode = (m.IsIt ? "IT · Impulse Tracker" : "XM · FastTracker 2") + " · " + voiceUsed.Count(u => u) + "/" + m.Channels + "채널"
            + " · 패턴 " + m.Patterns.Count + " · 주문 " + m.PlayOrders().Count + (m.LinearSlides ? "" : " · 아미가 주기");
        lyrics.Lyrics = null;
        lyrics.State = null;
        lenLabel.Text = DeckTheme.Clock(totalSeconds);
        seek.Enabled = true;
        RebuildMixerRows();
        MarkPlaying();
        AppLog.Info("Jukebox", "재생: " + Path.GetFileName(path) + " — " + (m.IsIt ? "IT" : "XM") + " " + m.Channels + "채널, " + (instruments > 0 ? "악기 " + instruments + ", " : "") + "샘플 " + samples + ", " + DeckTheme.Clock(totalSeconds),
            (m.Tracker.Length > 0 ? m.Tracker : null) + (m.Channels > PlaybackOptions.Voices ? " · 믹서에는 " + PlaybackOptions.Voices + "채널까지" : ""));
        Begin();
    }

    /// <summary>
    /// Scream Tracker 곡: 악기는 곡 안에 있고(샘플 · AdLib), 가사 없음. 길이는 끝(또는 되돌아가는 곳)까지 빨리 돌려 잰다.
    /// 위치 단위는 ms (SecondsAt / TickAt이 1000으로 나누고 곱한다).
    /// </summary>
    private void PlayTrackerFile(string path, bool fromList)
    {
        TrackerModule m;
        try { m = TrackerFiles.Load(path); }
        catch (Exception ex)
        {
            AppLog.Error("Jukebox", "곡을 열 수 없습니다: " + Path.GetFileName(path), ex);
            return;
        }
        StopEngine();
        song = null; sopSong = null; midiSong = null; vgmSong = null;
        trackerSong = m;
        extSong = null;
        currentPath = path;
        if (fromList) playlist = CurrentListPaths();
        bank = null;
        iss = null;
        tempoMap = null;
        totalSeconds = TrackerPlayer.MeasureSeconds(m);
        pausedTick = 0;
        int channels = m.UsedChannelCount;
        for (int v = 0; v < PlaybackOptions.Voices; v++) { options.VoiceMute[v] = false; options.VoiceTranspose[v] = 0; levels[v] = 0; voiceUsed[v] = false; }
        foreach (var p in m.Patterns)
            for (int r = 0; r < TrackerPattern.Rows; r++)
                for (int c = 0; c < Math.Min(channels, PlaybackOptions.Voices); c++)
                    if (p[r, c].HasNote && m.IsChannelUsed(c)) voiceUsed[c] = true;
        int samples = 0, adlib = 0;
        foreach (var s in m.Samples) { if (s.IsSample) samples++; else if (s.IsAdlib) adlib++; }
        string title = (m.Title ?? "").Trim();
        if (title.Length == 0) title = Path.GetFileNameWithoutExtension(path);
        bool stm = m.Kind == TrackerKind.Stm;

        display.Title = title;
        display.SongFile = Path.GetFileName(path);
        display.SongTag = null;
        display.BankButtons = false;
        display.InfoLine = null;
        display.Loaded = samples + adlib;
        display.Total = samples + adlib;
        display.BankFile = "곡 안 샘플 " + samples + "개" + (adlib > 0 ? " · AdLib " + adlib + "개" : "");
        display.BankCount = samples + adlib;
        display.BankSameName = false;
        display.LyricFile = null;
        display.TotalSeconds = totalSeconds;
        bool modFile = TrackerFiles.IsMod(path);
        display.Mode = (stm ? "STM · Scream Tracker 2 · 4채널" : modFile ? "MOD · ProTracker · " + channels + "채널" : "S3M · Scream Tracker 3 · " + voiceUsed.Count(u => u) + "/" + channels + "채널")
            + " · 패턴 " + m.Patterns.Count + " · 주문 " + m.PlayOrders().Count;
        lyrics.Lyrics = null;
        lyrics.State = null;
        lenLabel.Text = DeckTheme.Clock(totalSeconds);
        seek.Enabled = true;
        RebuildMixerRows();
        MarkPlaying();
        AppLog.Info("Jukebox", "재생: " + Path.GetFileName(path) + " — " + (stm ? "STM" : modFile ? "MOD" : "S3M") + " " + channels + "채널, 샘플 " + samples + (adlib > 0 ? ", AdLib " + adlib : "") + ", " + DeckTheme.Clock(totalSeconds));
        Begin();
    }

    /// <summary>
    /// MIDI 곡 (.mid / .wrk): 악기는 GM 번호. FM이면 GM 뱅크(설정의 MIDI 뱅크 → 뱅크 폴더의 GENMIDI.OP2 → 기본 뱅크 이름 맞춤),
    /// Windows 신디사이저면 장치로 보낸다. 채널 믹서 = MIDI 채널 16개 (10 = 드럼).
    /// </summary>
    private void PlayMidiFile(string path, bool fromList)
    {
        MidiSong m;
        try { m = HootSongs.IsMidi(path) ? HootSongs.LoadMidi(path) : MidiFiles.Load(path); }
        catch (Exception ex)
        {
            AppLog.Error("Jukebox", "곡을 열 수 없습니다: " + Path.GetFileName(path), ex);
            return;
        }
        StopEngine();
        song = null; sopSong = null; trackerSong = null; extSong = null; vgmSong = null;
        midiSong = m;
        currentPath = path;
        if (fromList) playlist = CurrentListPaths();
        bank = null;
        iss = null;
        tempoMap = null;
        totalSeconds = m.LengthSeconds;
        pausedTick = 0;
        for (int v = 0; v < PlaybackOptions.Voices; v++) { options.VoiceMute[v] = false; options.VoiceTranspose[v] = 0; levels[v] = 0; voiceUsed[v] = v < MidiSong.Channels && m.ChannelUsed[v]; }
        // 소리 스타일 하나 + 곡이 MT-32용인지 (SysEx · hoot MT-32 판)는 곡에서
        int style = StyleIndex();
        bool chip = style >= SoundStyle.Chip0;
        bool windows = style == SoundStyle.Windows;
        bool styleMt32 = style == SoundStyle.Mt32;
        midiForceMt32 = m.Standard == MidiStandard.Mt32 || styleMt32;
        bool mt32 = midiForceMt32;
        string mt32Rom = null;
        if (styleMt32 || (style == SoundStyle.Original && mt32))
        {
            mt32Rom = ws.Audio.OpenMt32(settings().Mt32RomFolderPath, out string err);
            if (mt32Rom == null) AppLog.Warn("Jukebox", "MT-32 에뮬레이터를 쓸 수 없어 OPL FM으로 냅니다" + (mt32 ? " (MT-32 음색 → GM 번호)" : ""), err);
        }
        if (!windows && !chip && mt32Rom == null) gmBank = LoadGmBank();
        int channels = m.ChannelUsed.Count(u => u);
        var programs = new HashSet<int>(m.Events.Where(e => e.Kind == 0xC0 && e.Channel != GeneralMidi.DrumChannel).Select(e => (int)e.Data1));

        display.Title = m.Title;
        display.SongFile = Path.GetFileName(path);
        display.SongTag = null;
        display.BankButtons = false;
        display.InfoLine = null;
        display.Loaded = programs.Count;
        display.Total = programs.Count;
        display.BankFile = mt32Rom != null ? "MT-32 에뮬레이터 · " + mt32Rom
            : (chip ? ChipMidiSynth.Description(settings().MidiChipSound) : windows ? "Windows MIDI 신디사이저"
                : m.CustomBank != null ? "곡 FM 악기 · " + (m.CustomBank.Source.Length > 0 ? m.CustomBank.Source : "곡 안") + (gmBank != null ? " + " + gmBank.Source : "")
                : "GM FM · " + (gmBank != null ? gmBank.Source : "(뱅크 없음)")) + (mt32 ? " (MT-32 → GM)" : "");
        display.BankCount = programs.Count;
        display.BankSameName = false;
        display.LyricFile = null;
        display.TotalSeconds = totalSeconds;
        display.Mode = m.FormatName + (m.Standard != MidiStandard.None ? " · " + MidiSysEx.Name(m.Standard) : "") + " · " + channels + "채널 · 박당 " + m.Division + "틱" + (mt32Rom != null ? " · MT-32" : chip ? " · " + ChipText() : windows ? "" : " · OPL3 18음");
        lyrics.Lyrics = null;
        lyrics.State = null;
        lenLabel.Text = DeckTheme.Clock(totalSeconds);
        seek.Enabled = true;
        RebuildMixerRows();
        MarkPlaying();
        AppLog.Info("Jukebox", "재생: " + Path.GetFileName(path) + " — " + m.FormatName + (m.Standard != MidiStandard.None ? " (" + MidiSysEx.Name(m.Standard) + ")" : "") + (m.UsesBankSelect ? " · 뱅크 셀렉트" : "") + " " + channels + "채널, 프로그램 " + programs.Count + "개, " + DeckTheme.Clock(totalSeconds)
            + ", " + (mt32Rom != null ? "MT-32 에뮬레이터 (" + mt32Rom + ")" : windows ? "Windows 신디사이저" : "FM 뱅크 " + (gmBank != null ? gmBank.Source : "없음")) + (mt32 && mt32Rom == null ? ", MT-32 → GM" : ""),
            m.Comment.Length > 0 ? m.Comment : null);
        Begin();
    }

    /// <summary>
    /// VGM 곡 (.vgm / .vgz): 칩 레지스터 기록. PSG(AY-3-8910 / YM2149) · SCC · OPL(OPL / OPL2 / Y8950 FM / OPL3)을 소리 낸다.
    /// 채널 믹서 = 칩 채널 (A B C · S1~S5 · F1~F9/18). 위치 단위는 ms. 루프 곡은 한 번 더 돌고 끝을 줄여 끝낸다.
    /// </summary>
    private void PlayVgmFile(string path, bool fromList)
    {
        // 곡이 여럿 든 파일을 그냥 열면 첫 곡 ("경로::0") — 다음 곡 = 그 파일의 다음 곡
        if (path.IndexOf("::", 2, StringComparison.Ordinal) < 0)
        {
            var tracks = ChipSongs.Tracks(path);
            if (tracks.Count > 1) path = tracks[0].path;
        }
        VgmSong v;
        try { v = ChipSongs.Load(path); }
        catch (Exception ex)
        {
            AppLog.Error("Jukebox", "곡을 열 수 없습니다: " + Path.GetFileName(path), ex);
            return;
        }
        if (!v.IsPlayable)
        {
            AppLog.Warn("Jukebox", "소리 낼 수 있는 칩이 없는 VGM입니다: " + Path.GetFileName(path),
                "이 곡의 칩: " + (v.UnsupportedChips.Count > 0 ? string.Join(", ", v.UnsupportedChips) : "알 수 없음") + " · 재생하는 칩: AY-3-8910 / YM2149, SCC, OPL / OPL2 / Y8950 / OPL3, SN76489, YM2413, YM2151, YM2203, YM2608, YM2612, OKIM6295");
            return;
        }
        StopEngine();
        song = null; sopSong = null; trackerSong = null; extSong = null; midiSong = null;
        vgmSong = v;
        vgmChannels = VgmPlayer.ChannelsOf(v);
        currentPath = path;
        if (fromList) playlist = CurrentListPaths();
        bank = null;
        iss = null;
        tempoMap = null;
        totalSeconds = VgmPlayer.PlaySeconds(v);
        pausedTick = 0;
        var used = VgmPlayer.ScanUsed(v);
        for (int c = 0; c < PlaybackOptions.Voices; c++) { options.VoiceMute[c] = false; options.VoiceTranspose[c] = 0; levels[c] = 0; voiceUsed[c] = c < vgmChannels.Count && used[c]; }
        int active = voiceUsed.Count(u => u);

        display.Title = v.Title;
        display.SongFile = Path.GetFileName(path);
        display.SongTag = "채널 " + active + "/" + vgmChannels.Count;
        display.BankButtons = false;
        display.Loaded = display.Total = 0;
        display.BankFile = v.ChipSummary + (v.UnsupportedChips.Count > 0 ? " (소리 없음: " + string.Join(", ", v.UnsupportedChips) + ")" : "");
        display.BankCount = vgmChannels.Count;
        display.BankSameName = false;
        display.LyricFile = null;
        var info = new List<string>();
        foreach (var t in new[] { v.Game, v.SystemName, v.Author, v.ReleaseDate }) if (!string.IsNullOrEmpty(t)) info.Add(t);
        string fmtName = v.SourceFormat == "VGM" ? "VGM " + v.VersionText : v.SourceFormat;
        display.InfoLine = info.Count > 0 ? string.Join(" · ", info) : fmtName;
        display.TotalSeconds = totalSeconds;
        display.Mode = fmtName + " · " + v.ChipSummary + (v.LoopOffset > 0 ? " · 루프" : "");
        lyrics.Lyrics = null;
        lyrics.State = null;
        lenLabel.Text = DeckTheme.Clock(totalSeconds);
        seek.Enabled = true;
        RebuildMixerRows();
        MarkPlaying();
        AppLog.Info("Jukebox", "재생: " + Path.GetFileName(path) + " — " + fmtName + ", " + v.ChipSummary + ", 채널 " + active + "/" + vgmChannels.Count + ", " + DeckTheme.Clock(totalSeconds)
            + (v.LoopOffset > 0 ? " (루프 " + DeckTheme.Clock(v.LoopSamples / (double)VgmSong.Rate) + ")" : ""),
            v.UnsupportedChips.Count > 0 ? "소리 내지 않는 칩: " + string.Join(", ", v.UnsupportedChips) : null);
        Begin();
    }

    /// <summary>"8-bit MIDI"를 바꾸면: MIDI 곡이 열려 있으면 그 곡을 다시 읽어 같은 자리부터 (재생 중이었을 때만 이어서 재생).</summary>
    private void ReloadMidiSynth()
    {
        if (song != null)
        {
            // ROL · IMS: 같은 자리에서 새 소리로 (멈춰 있으면 다음 재생부터)
            display.Mode = SongModeText();
            display.Invalidate();
            if (state == PlayState.Playing) StartAt(CurrentTick);
            return;
        }
        if (midiSong == null || currentPath == null) return;
        bool wasPlaying = state == PlayState.Playing;
        double at = CurrentTick;
        PlayMidiFile(currentPath, false);
        if (midiSong == null) return;
        if (wasPlaying) { if (at > 0) SeekToTick(at); }
        else { StopEngine(); state = PlayState.Paused; pausedTick = at; SyncPlayButton(); Tick(); }
    }

    /// <summary>ROL · IMS 곡 정보의 형식 줄.</summary>
    private string SongModeText()
    {
        if (song == null) return "";
        return (song.IsMelodic ? "멜로디 9채널" : "리듬 11채널") + " · " + song.BeatsPerMeasure + "/4 · 박당 " + song.TickBeat + "틱"
            + (settings().MidiChipSynth ? " · " + ChipText() : "");
    }

    /// <summary>보이스 v의 그 틱 악기 (곡의 악기 이벤트).</summary>
    private string TimbreAt(int v, double tick)
    {
        if (song == null) return null;
        string name = null;
        foreach (var t in song.Voices[v].Timbres) { if (t.Tick > tick) break; name = t.InstrumentName; }
        return name ?? FirstTimbre(v);
    }

    /// <summary>Preferences에서 소리 스타일을 바꿨을 때 Jukebox 소리 상자도 맞춘다.</summary>
    public void SyncMidiSynthCheck()
    {
        bool changed = chipBox.SelectedIndex != StyleIndex();
        SyncSoundBoxes();
        if (changed) ReloadMidiSynth();
    }

    /// <summary>소리 상자를 설정에 맞춘다 (이벤트는 일으키지 않음).</summary>
    private void SyncSoundBoxes()
    {
        syncingChip = true;
        try { if (chipBox.Items.Count > 0 && chipBox.SelectedIndex != StyleIndex()) chipBox.SelectedIndex = StyleIndex(); }
        finally { syncingChip = false; }
    }

    /// <summary>소리 상자 칸 그리기: 지금 곡에 쓸 수 없는 칸은 회색 (고르면 되돌린다).</summary>
    private void DrawStyleItem(object sender, DrawItemEventArgs e)
    {
        e.DrawBackground();
        if (e.Index < 0) return;
        bool ok = SoundStyle.Supports(currentPath, e.Index);
        bool selected = (e.State & DrawItemState.Selected) != 0 && (e.State & DrawItemState.ComboBoxEdit) == 0;
        var color = !ok ? SystemColors.GrayText : selected ? SystemColors.HighlightText : chipBox.ForeColor;
        TextRenderer.DrawText(e.Graphics, SoundStyle.Name(e.Index), e.Font, e.Bounds, color, TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis);
    }

    /// <summary>소리 상자 칸을 지금 곡에 맞춰 다시 그린다 (곡이 바뀌면).</summary>
    private string styleDrawnFor;

    private void RefreshStyleBox()
    {
        if (string.Equals(styleDrawnFor, currentPath, StringComparison.OrdinalIgnoreCase)) return;
        styleDrawnFor = currentPath;
        chipBox.Invalidate();
    }

    // ---------------------------------------------------------------- 메뉴 (MainForm: Sound · Playback · Display)

    /// <summary>소리 스타일 칸 (<see cref="SoundStyle"/> 순서).</summary>
    public int SoundStyleIndex { get { return StyleIndex(); } }

    /// <summary>메뉴에서 소리 스타일 고르기 (소리 상자와 같다: 지금 곡에 쓸 수 없으면 무시).</summary>
    public void SetSoundStyle(int i)
    {
        if (i < 0 || i >= chipBox.Items.Count) return;
        chipBox.SelectedIndex = i;
    }

    public bool Mono { get { return channelBox.SelectedIndex == 1; } set { channelBox.SelectedIndex = value ? 1 : 0; } }
    public bool RawTone { get { return rawTone.Checked; } set { rawTone.Checked = value; } }
    public bool VintageSpeaker { get { return vintageSpeaker.Checked; } set { vintageSpeaker.Checked = value; } }
    public bool Repeat { get { return repeat.Checked; } set { repeat.Checked = value; } }
    public bool AutoNext { get { return autoNext.Checked; } set { autoNext.Checked = value; } }
    public JukeboxViewMode ViewMode { get { return viewMode; } }
    public bool IsPlaying { get { return state == PlayState.Playing; } }

    /// <summary>설정 → 소리 상자 칸. 옛 설정에 여럿이 켜져 있으면 8-bit → MT-32 → Windows 순으로 하나.</summary>
    private int StyleIndex() { return SoundStyle.Index(settings()); }

    /// <summary>소리 상자 칸 → 설정 (하나만 켬).</summary>
    private void ApplyStyle(int i) { SoundStyle.Apply(settings(), i); }

    /// <summary>위 막대의 한 묶음 (안에서는 줄을 바꾸지 않고, 막대가 좁으면 묶음째 다음 줄로).</summary>
    private static FlowLayoutPanel BarGroup()
    {
        return new FlowLayoutPanel { AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, WrapContents = false, Margin = new Padding(0, 0, 22, 4), Padding = new Padding(0), BackColor = DeckTheme.Back };
    }

    private static Label BarLabel(string text)
    {
        return new Label { Text = text, AutoSize = true, Font = ShellTheme.Ui, ForeColor = DeckTheme.TextDark, Margin = new Padding(0, 13, 0, 0) };
    }

    private ChipSound ChipSoundSetting { get { return settings().MidiChipSound; } }
    private string ChipText() { return ChipMidiSynth.Label(settings().MidiChipSound); }

    /// <summary>GM FM 뱅크: 설정의 MIDI 뱅크(OP2 / BNK) → 뱅크 폴더 · resource 폴더의 GENMIDI.OP2 → 기본 뱅크(이름 맞춤). 같은 것이면 다시 읽지 않는다.</summary>
    /// <summary>Piano 페이지도 같은 GM FM 뱅크를 쓴다.</summary>
    public GmBank MidiGmBank() { return LoadGmBank(); }

    private GmBank LoadGmBank()
    {
        var s = settings();
        string path = s.MidiBankPath;
        if (path == null || !File.Exists(path))
        {
            path = null;
            foreach (var dir in new[] { s.BankFolderPath, AppSettings.ResourcePath })
            {
                try
                {
                    if (path == null && Directory.Exists(dir))
                        path = Directory.GetFiles(dir).FirstOrDefault(f => string.Equals(Path.GetFileName(f), "GENMIDI.OP2", StringComparison.OrdinalIgnoreCase));
                }
                catch (Exception) { }
            }
        }
        string key = path ?? ("BNK:" + s.DefaultBankPath);
        if (gmBank != null && key == gmBankKey) return gmBank;
        GmBank b = null;
        try
        {
            if (path != null && path.EndsWith(".op2", StringComparison.OrdinalIgnoreCase)) b = GmBank.LoadOp2(path);
            else if (path != null) b = GmBank.FromBank(ReadBank(path));
        }
        catch (Exception ex) { AppLog.Warn("Jukebox", "MIDI 뱅크를 읽을 수 없습니다: " + Path.GetFileName(path), ex.Message); }
        if (b == null)
        {
            string def = s.DefaultBankPath;
            b = GmBank.FromBank(def != null && File.Exists(def) ? ReadBank(def) : ws.Bank);
        }
        gmBank = b;
        gmBankKey = key;
        return b;
    }

    private bool HasSong { get { return song != null || sopSong != null || trackerSong != null || extSong != null || midiSong != null || vgmSong != null; } }
    private int LengthTicks { get { return midiSong != null ? midiSong.LengthTicks : trackerSong != null || extSong != null || vgmSong != null ? (int)(totalSeconds * 1000) : sopSong != null ? sopSong.LengthTicks : song != null ? song.LengthTicks : 0; } }
    private int TrackCount { get { return vgmSong != null ? vgmChannels.Count : midiSong != null ? MidiSong.Channels : trackerSong != null ? Math.Min(PlaybackOptions.Voices, trackerSong.UsedChannelCount) : extSong != null ? Math.Min(PlaybackOptions.Voices, extSong.Channels) : sopSong != null ? sopSong.TrackCount : song != null ? song.VoiceCount : PlaybackOptions.Voices; } }

    private double SecondsAt(double tick)
    {
        if (trackerSong != null || extSong != null || vgmSong != null) return tick / 1000.0;
        if (sopSong != null) return sopSong.SecondsAt(tick);
        if (midiSong != null) return midiSong.TickToSeconds(tick);
        return tempoMap != null ? tempoMap.SecondsAt((int)tick) : 0;
    }

    private double TickAt(double seconds)
    {
        if (trackerSong != null || extSong != null || vgmSong != null) return seconds * 1000.0;
        if (sopSong != null) return sopSong.TickAt(seconds);
        if (midiSong != null) return midiSong.SecondsToTick(seconds);
        return tempoMap != null ? tempoMap.TickAt(seconds) : 0;
    }

    /// <summary>
    /// 같은 이름의 BNK가 곡 옆에 있으면 그것, 아니면 기본 뱅크, 그것도 없으면 지금 작업 뱅크.
    /// Ad Lib MUS는 음색 뱅크(.snd): 같은 이름 → 같은 폴더의 아무 .snd (악기를 번호로 고른다).
    /// </summary>
    private InstrumentBank FindBank(string songPath, out bool sameName)
    {
        sameName = false;
        var forced = ForcedBank();
        if (forced != null) return forced;
        if (string.Equals(Path.GetExtension(songPath), ".mus", StringComparison.OrdinalIgnoreCase))
        {
            string snd = SideFile(songPath, ".snd");
            if (snd != null) { var sb = ReadBank(snd); if (sb != null) { sameName = true; return sb; } }
            try
            {
                foreach (var f in ZipPath.GetFiles(Path.GetDirectoryName(songPath), ".snd").OrderBy(x => x, StringComparer.OrdinalIgnoreCase))
                {
                    var sb = ReadBank(f);
                    if (sb != null) return sb;
                }
            }
            catch (Exception) { }
        }
        string side = SideFile(songPath, ".bnk");
        if (side != null)
        {
            var b = ReadBank(side);
            if (b != null) { sameName = true; return b; }
        }
        string def = settings().DefaultBankPath;
        if (def != null && File.Exists(def))
        {
            if (defaultBank == null || !string.Equals(defaultBankPath, def, StringComparison.OrdinalIgnoreCase))
            {
                defaultBank = ReadBank(def);
                defaultBankPath = def;
            }
            if (defaultBank != null) return defaultBank;
        }
        return ws.Bank;
    }

    // ---------------------------------------------------------------- 뱅크 선택 · 강제 사용 (곡 정보 상자의 뱅크 줄)

    private InstrumentBank forcedBank;
    private string forcedBankPath;

    /// <summary>설정의 강제 뱅크 (없거나 못 읽으면 null). 같은 파일이면 한 번만 읽는다.</summary>
    private InstrumentBank ForcedBank()
    {
        string p = settings().JukeboxForcedBankPath;
        if (p == null) return null;
        if (forcedBank == null || !string.Equals(forcedBankPath, p, StringComparison.OrdinalIgnoreCase))
        {
            forcedBank = ReadBank(p);
            forcedBankPath = p;
        }
        return forcedBank;
    }

    /// <summary>ROL · IMS 뱅크 줄: 뱅크 이름 · 악기 수 · 같은 이름 / 강제, 곡 악기 중 뱅크에 있는 수. 곡이 쓰는 악기 이름을 돌려준다.</summary>
    private HashSet<string> ShowBank(bool sameName)
    {
        var used = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        for (int v = 0; v < song.VoiceCount; v++)
            foreach (var t in song.Voices[v].Timbres)
                if (!string.IsNullOrWhiteSpace(t.InstrumentName)) used.Add(t.InstrumentName.Trim());
        display.Loaded = used.Count(n => bank != null && bank.Find(n) != null);
        display.Total = used.Count;
        display.BankFile = bank != null && bank.FilePath != null ? Path.GetFileName(bank.FilePath) : "(뱅크 없음)";
        display.BankCount = bank != null ? bank.UsedCount : 0;   // BNK의 빈 예약 칸은 빼고
        display.BankSameName = sameName;
        display.BankButtons = true;
        display.BankForced = settings().JukeboxForcedBankPath != null;
        return used;
    }

    /// <summary>지금 ROL · IMS 곡의 뱅크를 바꾼다: 표시를 맞추고, 재생 중이면 같은 자리에서 새 뱅크로 (8-bit이면 바뀐 뱅크로 다시 만든다).</summary>
    private void UseBank(InstrumentBank b, bool sameName)
    {
        bank = b;
        if (song == null) return;
        ShowBank(sameName);
        display.Invalidate();
        if (state == PlayState.Playing) StartAt(CurrentTick);
    }

    /// <summary>[뱅크 선택…]: BNK를 골라 지금 곡에. 강제 사용 중이면 강제 뱅크도 그것으로.</summary>
    private void PickBank()
    {
        if (song == null) return;
        string start = bank != null && bank.FilePath != null && File.Exists(bank.FilePath) ? Path.GetDirectoryName(bank.FilePath) : settings().BankFolderPath;
        using (var dlg = new OpenFileDialog { Filter = "AdLib instrument bank (*.bnk)|*.bnk|All files (*.*)|*.*", Title = "Jukebox 뱅크" })
        {
            try { if (start != null && Directory.Exists(start)) dlg.InitialDirectory = start; } catch (Exception) { }
            if (dlg.ShowDialog(FindForm()) != DialogResult.OK) return;
            var b = ReadBank(dlg.FileName);
            if (b == null) { MessageBox.Show(FindForm(), "뱅크를 읽을 수 없습니다: " + Path.GetFileName(dlg.FileName), "Jukebox", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
            if (settings().JukeboxForcedBankPath != null)
            {
                settings().JukeboxForcedBank = AppSettings.ToStored(dlg.FileName);
                forcedBank = b;
                forcedBankPath = settings().JukeboxForcedBankPath;
                SaveSettings();
            }
            AppLog.Info("Jukebox", "뱅크 선택: " + Path.GetFileName(dlg.FileName) + " (" + b.UsedCount + "개)");
            UseBank(b, false);
        }
    }

    /// <summary>[강제 사용]: 켜면 지금 뱅크를 모든 ROL · IMS에 (저장), 끄면 같은 이름 BNK → 기본 뱅크 순서로 되돌린다.</summary>
    private void ToggleForceBank()
    {
        if (song == null) return;
        if (settings().JukeboxForcedBankPath == null)
        {
            if (bank == null || bank.FilePath == null) return;
            settings().JukeboxForcedBank = AppSettings.ToStored(bank.FilePath);
            forcedBank = bank;
            forcedBankPath = settings().JukeboxForcedBankPath;
            SaveSettings();
            AppLog.Info("Jukebox", "뱅크 강제 사용: " + Path.GetFileName(bank.FilePath));
            UseBank(bank, false);
        }
        else
        {
            settings().JukeboxForcedBank = "";
            forcedBank = null;
            forcedBankPath = null;
            SaveSettings();
            bool same;
            var b = FindBank(currentPath, out same);
            AppLog.Info("Jukebox", "뱅크 강제 사용 끔 → " + (b != null && b.FilePath != null ? Path.GetFileName(b.FilePath) : "(뱅크 없음)") + (same ? " (같은 이름)" : ""));
            UseBank(b, same);
        }
    }

    private InstrumentBank ReadBank(string path)
    {
        try
        {
            var fmt = ws.Formats.FindBank(path);
            if (fmt == null) return null;
            InstrumentBank b;
            using (var fs = ZipPath.OpenRead(path)) b = fmt.Read(fs);
            b.FilePath = path;
            return b;
        }
        catch (Exception ex)
        {
            AppLog.Warn("Jukebox", "뱅크를 읽을 수 없습니다: " + Path.GetFileName(path), ex.Message);
            return null;
        }
    }

    private IssLyrics FindLyrics(string songPath)
    {
        string side = SideFile(songPath, ".iss");
        if (side == null) return null;
        try { return IssLyrics.Load(side); }
        catch (Exception ex)
        {
            AppLog.Warn("Jukebox", "가사 파일을 읽을 수 없습니다: " + Path.GetFileName(side), ex.Message);
            return null;
        }
    }

    /// <summary>곡과 같은 폴더의 같은 이름 다른 확장자 파일 (대소문자 무시).</summary>
    private static string SideFile(string songPath, string ext)
    {
        try
        {
            string dir = Path.GetDirectoryName(songPath), stem = Path.GetFileNameWithoutExtension(songPath);
            foreach (var f in ZipPath.GetFiles(dir))
                if (string.Equals(Path.GetFileNameWithoutExtension(f), stem, StringComparison.OrdinalIgnoreCase)
                    && string.Equals(Path.GetExtension(f), ext, StringComparison.OrdinalIgnoreCase))
                    return f;
        }
        catch (Exception) { }
        return null;
    }

    // ================================================================ 재생 제어

    private void StartAt(double tick)
    {
        if (!HasSong || !openAudio()) return;
        if (vgmSong != null) ws.Audio.PlayVgm(vgmSong, Math.Max(0, tick), options);
        else if (trackerSong != null) ws.Audio.PlayTracker(trackerSong, 0, 0, -1, false, options, Math.Max(0, tick));
        else if (extSong != null) ws.Audio.PlayExtModule(extSong, options, Math.Max(0, tick));
        else if (sopSong != null) ws.Audio.PlaySop(sopSong, (int)Math.Max(0, tick), options);
        else if (midiSong != null)
        {
            ws.Audio.MidiBank = gmBank;
            int style = StyleIndex();
            ws.Audio.MidiSynth = style >= SoundStyle.Chip0 ? MidiSynth.Chip : style == SoundStyle.Windows ? MidiSynth.Windows : style == SoundStyle.Mt32 ? MidiSynth.Mt32 : MidiSynth.Fm;
            ws.Audio.MidiChipSound = ChipSoundSetting;
            // 모듈 = 곡이 기대하는 것: MT-32 곡은 에뮬레이터 (원래 소리 · MT-32), 아니면 음색 번호를 GM에 맞춤 (Windows · 8-bit · ROM 없음)
            ws.Audio.MidiModule = midiForceMt32 ? MidiModule.Mt32 : MidiModule.Gm;
            ws.Audio.PlayMidi(midiSong, Math.Max(0, tick), options);
        }
        else if (settings().MidiChipSynth)
        {
            // ROL · IMS → 8-bit: 같은 틱의 MIDI 곡으로 바꿔 칩 신디로 (위치 · 가사 · 채널은 그대로)
            if (chipSong == null || chipSongSource != song || chipSongBank != bank)
            {
                var b = bank;
                chipSong = SongToMidi.Convert(song, name => b != null ? b.Find(name) : null);
                chipSongSource = song;
                chipSongBank = bank;
            }
            ws.Audio.MidiSynth = MidiSynth.Chip;
            ws.Audio.MidiChipSound = ChipSoundSetting;
            ws.Audio.MidiModule = MidiModule.Gm;
            ws.Audio.PlayMidi(chipSong, Math.Max(0, tick), options);
            songChip = true;
        }
        else { ws.Audio.Play(song, bank, (int)Math.Max(0, tick), -1, -1, -1, options); songChip = false; }
        state = PlayState.Playing;
        timer.Start();
        SyncPlayButton();
    }

    private void StopEngine()
    {
        if (state == PlayState.Playing) ws.Audio.Stop();
    }

    public void TogglePlay()
    {
        switch (state)
        {
            case PlayState.Playing:
                pausedTick = ws.Audio.PositionTick;
                ws.Audio.Stop();
                state = PlayState.Paused;
                break;
            case PlayState.Paused:
            case PlayState.Stopped:
                StartAt(pausedTick);
                break;
            case PlayState.Empty:
                {
                    string sel = browser.SelectedPath;
                    if (sel != null && CanPlay(sel)) PlayFile(sel, true);
                    else { var all = CurrentListPaths(); if (all.Count > 0) PlayFile(all[0], true); }
                }
                return;
        }
        SyncPlayButton();
        Tick();
    }

    public void StopPlay()
    {
        if (!HasSong) return;
        StopEngine();
        state = PlayState.Stopped;
        pausedTick = 0;
        SyncPlayButton();
        Tick();
    }

    private double CurrentTick { get { return state == PlayState.Playing ? ws.Audio.PositionTick : pausedTick; } }

    private void SeekToTick(double tick)
    {
        if (!HasSong) return;
        tick = Math.Max(0, Math.Min(LengthTicks, tick));
        if (state == PlayState.Playing) StartAt(tick);
        else { pausedTick = tick; if (state == PlayState.Empty) state = PlayState.Stopped; }
        Tick();
    }

    private void SeekToFraction(double f)
    {
        if (!HasSong) return;
        SeekToTick(TickAt(f * totalSeconds));
    }

    /// <summary>곡 시간(원래 속도)으로 ±초. 화면의 시간도 원래 속도 기준.</summary>
    private void SeekSeconds(double delta)
    {
        if (!HasSong) return;
        double now = SecondsAt(CurrentTick);
        SeekToTick(TickAt(Math.Max(0, now + delta)));
    }

    public void PlayNeighbor(int dir)
    {
        var pl = playlist.Count > 0 ? playlist : CurrentListPaths();
        if (pl.Count == 0) return;
        int i = currentPath == null ? -1 : pl.FindIndex(p => string.Equals(p, currentPath, StringComparison.OrdinalIgnoreCase));
        int next = i < 0 ? 0 : i + dir;
        if (next < 0 || next >= pl.Count) return;
        PlayFile(pl[next], false);
    }

    private void SetSpeed(double percent)
    {
        percent = Math.Max(50, Math.Min(200, percent));
        options.Speed = percent / 100.0;
        if (state == PlayState.Playing) ws.Audio.SetSpeed(options.Speed);   // 재생 중이 아니면 다음 재생에 options로 들어간다
        UpdateStepperTexts();
    }

    private void SetKey(int semis)
    {
        options.Transpose = Math.Max(-12, Math.Min(12, semis));
        UpdateStepperTexts();
    }

    private void SetVolume(int percent)
    {
        volumePercent = Math.Max(0, Math.Min(150, percent));
        options.Gain = volumePercent / 100.0;
        if (state == PlayState.Playing) ws.Audio.SetGain(options.Gain);
        UpdateStepperTexts();
    }

    private void SetMute(int v, bool mute)
    {
        options.VoiceMute[v] = mute;
        if (state == PlayState.Playing) ws.Audio.SetVoiceMute(v, mute);
        RefreshMixer();
    }

    /// <summary>이 채널만 켠다. 이미 혼자 켜져 있으면 모두 켠다.</summary>
    private void Solo(int voice)
    {
        int count = TrackCount;
        bool alreadySolo = !options.VoiceMute[voice];
        for (int v = 0; v < count; v++) if (v != voice && !options.VoiceMute[v]) alreadySolo = false;
        for (int v = 0; v < count; v++) SetMute(v, alreadySolo ? false : v != voice);
    }

    private void SetVoicePitch(int v, int semis)
    {
        options.VoiceTranspose[v] = Math.Max(-24, Math.Min(24, semis));
        RefreshMixer();
    }

    private void ResetAdjustments()
    {
        for (int v = 0; v < PlaybackOptions.Voices; v++) { SetMute(v, false); options.VoiceTranspose[v] = 0; }
        SetSpeed(100);
        SetKey(0);
        RefreshMixer();
    }

    private void UpdateStepperTexts()
    {
        speedStep.Invalidate();
        keyStep.Invalidate();
        volStep.Invalidate();
        display.SpeedPercent = (int)Math.Round(options.Speed * 100);
        display.Key = options.Transpose;
        display.VolumePercent = volumePercent;
        display.Invalidate();
    }

    private void SyncPlayButton()
    {
        bool playing = state == PlayState.Playing;
        playButton.Text = playing ? " 일시정지" : " 재생";
        playButton.Image = GlyphImages.Get(playing ? '' : '', 16, Color.White);
        display.State = state == PlayState.Playing ? "▶ 재생 중" : state == PlayState.Paused ? "❚❚ 일시정지" : state == PlayState.Stopped ? "■ 정지" : "";
        display.Invalidate();
        RefreshStyleBox();   // 곡이 바뀌었으면 소리 상자 회색 칸도 다시
    }

    // ================================================================ 화면 갱신

    private void Tick()
    {
        if (!HasSong) return;
        if (state == PlayState.Playing && !ws.Audio.IsPlaying)
        {
            // 곡이 끝났다
            state = PlayState.Stopped;
            pausedTick = 0;
            SyncPlayButton();
            if (repeat.Checked && Visible)
            {
                StartAt(0);
                SyncPlayButton();
                RefreshMixer();
                return;
            }
            if (autoNext.Checked && Visible)
            {
                var pl = playlist.Count > 0 ? playlist : CurrentListPaths();
                int i = pl.FindIndex(p => string.Equals(p, currentPath, StringComparison.OrdinalIgnoreCase));
                if (i >= 0 && i + 1 < pl.Count) { PlayFile(pl[i + 1], false); return; }
            }
        }
        double tick = CurrentTick;
        double sec = SecondsAt(Math.Min(tick, LengthTicks));
        display.Seconds = sec;
        double basic = vgmSong != null ? 0 : midiSong != null ? midiSong.InitialBpm : extSong != null ? extSong.Tempo : trackerSong != null ? (trackerSong.Kind == TrackerKind.S3m ? trackerSong.Tempo : 125.0 * 6 / Math.Max(1, trackerSong.Tempo >> 4))
            : sopSong != null ? sopSong.BasicTempo : song.BasicTempo;
        double mult = state == PlayState.Playing ? ws.Audio.TempoMultiplier : midiSong != null ? 1.0 : sopSong != null ? sopSong.TempoAt(tick) / (double)sopSong.BasicTempo : 1.0;
        display.Bpm = basic * mult * options.Speed;
        display.Invalidate();
        if (!seek.IsDragging)
        {
            seek.Value = totalSeconds > 0 ? sec / totalSeconds : 0;
            posLabel.Text = DeckTheme.Clock(sec);
        }
        if (iss != null)
        {
            // SOP의 ISS도 240/박 기준 (SV6-GOSV.ISS 마지막 기록 = 곡 끝과 같음)
            var st = sopSong != null ? iss.StateAt(tick, sopSong.TickBeat, 0) : iss.StateAt(tick, song.TickBeat, song.FileTickBeat);
            if (lyrics.State == null || st.Line != lyrics.State.Line || st.NextLine != lyrics.State.NextLine || !SameLit(st.Lit, lyrics.State.Lit))
            {
                lyrics.State = st;
                lyrics.Invalidate();
                karaoke.State = st;
                cyber.State = st;
            }
        }
        RefreshMixer();
        if (state != PlayState.Playing) timer.Stop();
    }

    private static bool SameLit(bool[] a, bool[] b)
    {
        if (a.Length != b.Length) return false;
        for (int i = 0; i < a.Length; i++) if (a[i] != b[i]) return false;
        return true;
    }

    private void RebuildMixerRows()
    {
        mixer.Rows.Clear();
        if (vgmSong != null)
        {
            for (int c = 0; c < vgmChannels.Count; c++) mixer.Rows.Add(new ChannelRow { Label = vgmChannels[c].Label, Color = ChannelColor(c) });
            RefreshMixer();
            return;
        }
        if (extSong != null)
        {
            for (int c = 0; c < TrackCount; c++) mixer.Rows.Add(new ChannelRow { Label = extSong.ChannelLabel(c), Color = ChannelColor(c) });
            RefreshMixer();
            return;
        }
        if (trackerSong != null)
        {
            for (int c = 0; c < TrackCount; c++) mixer.Rows.Add(new ChannelRow { Label = trackerSong.ChannelLabel(c), Color = ChannelColor(c) });
            RefreshMixer();
            return;
        }
        if (sopSong != null)
        {
            for (int t = 0; t < sopSong.TrackCount; t++) mixer.Rows.Add(new ChannelRow { Label = sopSong.TrackLabel(t), Color = ChannelColor(t) });
            RefreshMixer();
            return;
        }
        if (midiSong != null)
        {
            for (int c = 0; c < MidiSong.Channels; c++) mixer.Rows.Add(new ChannelRow { Label = c == GeneralMidi.DrumChannel ? "D10" : (c + 1).ToString(), Color = ChannelColor(c) });
            RefreshMixer();
            return;
        }
        bool melodic = song == null || song.IsMelodic;
        var labels = Song.VoiceLabels(melodic);
        for (int v = 0; v < labels.Length; v++) mixer.Rows.Add(new ChannelRow { Label = labels[v], Color = ChannelColor(v) });
        RefreshMixer();
    }

    /// <summary>채널 색 = 설정의 보이스 색 (Composer · Note와 같다).</summary>
    private static Color ChannelColor(int c) { return VoiceColors.Get(c); }

    /// <summary>엔진의 보이스 상태로 채널 줄을 채운다. 음량 막대는 노트온에 볼륨만큼 올라가고 천천히 내려온다.</summary>
    private void RefreshMixer()
    {
        bool playing = state == PlayState.Playing;
        if (playing) ws.Audio.GetVoiceStates(voiceStates);
        for (int v = 0; v < mixer.Rows.Count; v++)
        {
            var row = mixer.Rows[v];
            var vs = voiceStates[v];
            row.Muted = options.VoiceMute[v];
            row.Pitch = options.VoiceTranspose[v];
            row.Used = HasSong && voiceUsed[v];
            if (vgmSong != null)
            {
                var ch = vgmChannels[v];
                row.Instrument = playing && vs.Instrument != null ? vs.Instrument : ch.Chip == VgmPlayer.ChipKind.Psg ? "PSG" : ch.Chip == VgmPlayer.ChipKind.Scc ? "SCC" : "FM";
                row.Found = true;
            }
            else if (extSong != null)
            {
                row.Instrument = playing && vs.Instrument != null ? vs.Instrument : FirstExtInstrument(v);
                row.Found = true;
            }
            else if (trackerSong != null)
            {
                row.Instrument = playing && vs.Instrument != null ? vs.Instrument : FirstTrackerSample(v);
                row.Found = true;
            }
            else if (sopSong != null)
            {
                row.Instrument = playing && vs.Instrument != null ? vs.Instrument : FirstSopInstrument(v);
                row.Found = true;   // 악기는 곡 안에 있다
            }
            else if (midiSong != null)
            {
                row.Instrument = playing && vs.Instrument != null ? vs.Instrument : MidiInstrument(v);
                row.Found = true;
            }
            else if (song != null)
            {
                string name = playing && songChip ? TimbreAt(v, ws.Audio.PositionTick) : playing && vs.Instrument != null ? vs.Instrument : FirstTimbre(v);
                row.Instrument = name;
                row.Found = bank != null && name != null && bank.Find(name) != null;
            }
            row.Note = playing ? vs.Note : -1;
            float target = row.Note >= 0 ? Math.Max(0.15f, vs.Volume) : 0f;
            if (playing && vs.NoteOnCount != lastCounts[v]) { levels[v] = Math.Max(levels[v], Math.Max(0.15f, vs.Volume)); lastCounts[v] = vs.NoteOnCount; }
            else levels[v] = row.Note >= 0 ? Math.Max(target * 0.75f, levels[v] * 0.97f) : levels[v] * 0.82f;
            if (!playing) levels[v] *= 0.5f;
            row.Level = levels[v];
        }
        mixer.Invalidate();
        if (ocView.Visible) ocView.Sample(mixer.Rows, playing);
        RefreshKeys(playing);
    }

    /// <summary>아래 건반: 채널마다 울리는 음을 채널 색으로 (끈 채널은 빼고, 키 · 채널 음높이를 더한 실제 음). 같은 음이면 앞 채널 색.</summary>
    private void RefreshKeys(bool playing)
    {
        keys.Lit.Clear();
        if (playing)
            for (int v = mixer.Rows.Count - 1; v >= 0; v--)
            {
                var row = mixer.Rows[v];
                if (row.Note < 0 || row.Muted) continue;
                bool drum = midiSong != null && voiceStates[v].Drum;
                int note = row.Note + (drum ? 0 : options.Transpose + options.VoiceTranspose[v]);
                keys.Lit[note] = row.Color;
            }
        keys.Invalidate();
    }

    /// <summary>XM · IT 채널이 처음 쓰는 악기 이름.</summary>
    private string FirstExtInstrument(int c)
    {
        if (extSong == null) return null;
        foreach (int o in extSong.PlayOrders())
        {
            var p = extSong.Patterns[o];
            if (c >= p.Channels) return null;
            for (int r = 0; r < p.Rows; r++)
            {
                int i = p[r, c].Instrument;
                if (i > 0) return extSong.InstrumentName(i);
            }
        }
        return null;
    }

    private string FirstTrackerSample(int c)
    {
        if (trackerSong == null) return null;
        foreach (var p in trackerSong.Patterns)
            for (int r = 0; r < TrackerPattern.Rows; r++)
            {
                if (c >= p.Channels) return null;
                int i = p[r, c].Instrument;
                if (i > 0 && i <= trackerSong.Samples.Count)
                {
                    var s = trackerSong.Samples[i - 1];
                    return s.Name.Trim().Length > 0 ? s.Name.Trim() : s.FileName;
                }
            }
        return null;
    }

    private string MidiInstrument(int c)
    {
        if (midiSong == null || c >= MidiSong.Channels) return null;
        if (c == GeneralMidi.DrumChannel) return "Drums";
        int p = midiSong.FirstProgram[c];
        return GeneralMidi.ProgramNames[p < 0 ? 0 : p];
    }

    private string FirstSopInstrument(int t)
    {
        if (sopSong == null || t >= sopSong.TrackCount) return null;
        foreach (var e in sopSong.Tracks[t].Events)
            if (e.Type == SopEventType.Instrument && e.Value < sopSong.Instruments.Count && !sopSong.Instruments[e.Value].IsEmpty)
                return sopSong.Instruments[e.Value].Name;
        return null;
    }

    private string FirstTimbre(int v)
    {
        if (song == null) return null;
        var t = song.Voices[v].Timbres;
        return t.Count > 0 ? t[0].InstrumentName : null;
    }

    // ================================================================ 셸 / 키

    public void OnShown()
    {
        ApplySound();
        browser.FocusList();
    }

    /// <summary>다른 페이지로 가면 멈춘다 (오디오 엔진을 Composer와 같이 쓰므로). 위치는 남겨 둔다.</summary>
    public void OnHidden()
    {
        if (state == PlayState.Playing)
        {
            pausedTick = ws.Audio.PositionTick;
            ws.Audio.Stop();
            state = PlayState.Paused;
            SyncPlayButton();
        }
        timer.Stop();
        RefreshKeys(false);
        // 음색 · 스피커는 Jukebox에서만: 다른 페이지(Composer 재생 · 시음)는 칩 소리 그대로
        ws.Audio.ToneStandard = false;
        ws.Audio.VintageSpeaker = false;
        ws.Audio.Mono = false;
    }

    /// <summary>모노 · 음색 · 스피커 선택을 오디오 엔진에 (재생 중에도 바로 바뀐다).</summary>
    private void ApplySound()
    {
        ws.Audio.Mono = channelBox.SelectedIndex == 1;
        ws.Audio.ToneStandard = !rawTone.Checked;
        ws.Audio.VintageSpeaker = vintageSpeaker.Checked;
    }

    private void SaveSettings()
    {
        try { settings().Save(); }
        catch (Exception ex) { AppLog.Warn("Jukebox", "설정을 저장하지 못했습니다: " + ex.Message); }
    }

    /// <summary>설정(기본 뱅크)이 바뀌면 다시 읽도록.</summary>
    public void SettingsChanged()
    {
        defaultBank = null;
        if (karaoke.Visible) karaoke.Reload(currentPath != null ? ChipSongs.FilePart(currentPath) : null);   // 그림 폴더가 바뀌었을 수 있다
        SyncMidiSynthCheck();
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        return HandleKey(keyData) || base.ProcessCmdKey(ref msg, keyData);
    }

    /// <summary>Jukebox 키 (이 페이지 안 또는 왼쪽 공용 파일 목록에 포커스가 있을 때). 처리했으면 true.</summary>
    public bool HandleKey(Keys keyData)
    {
        bool inTree = false;
        switch (keyData)
        {
            case Keys.Space: TogglePlay(); return true;
            case Keys.Escape: StopPlay(); return true;
            case Keys.Left: if (!inTree) { SeekSeconds(-5); return true; } break;
            case Keys.Right: if (!inTree) { SeekSeconds(5); return true; } break;
            case Keys.PageUp: if (!browser.ListFocused) { PlayNeighbor(-1); return true; } break;
            case Keys.PageDown: if (!browser.ListFocused) { PlayNeighbor(1); return true; } break;
            case Keys.Control | Keys.Left: SeekSeconds(-5); return true;
            case Keys.Control | Keys.Right: SeekSeconds(5); return true;
            case Keys.Control | Keys.PageUp: PlayNeighbor(-1); return true;
            case Keys.Control | Keys.PageDown: PlayNeighbor(1); return true;
            case Keys.Shift | Keys.PageUp: PlayTrackInFile(-1); return true;
            case Keys.Shift | Keys.PageDown: PlayTrackInFile(1); return true;
            case Keys.Add: case Keys.Oemplus: SetVolume(volumePercent + 10); return true;
            case Keys.Subtract: case Keys.OemMinus: SetVolume(volumePercent - 10); return true;
        }
        return false;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) { timer.Dispose(); tips.Dispose(); }
        base.Dispose(disposing);
    }
}
