using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using AdlibComposer.App.Controls;
using AdlibComposer.App.Shell;
using AdlibComposer.App.Views;
using AdlibComposer.Audio;
using AdlibComposer.Core;
using AdlibComposer.Formats;
using AdlibComposer.Notation;

namespace AdlibComposer.App;

/// <summary>
/// 메인 창: 메뉴 + 가로 페이지 메뉴(Jukebox / Composer / Instrument Maker / Tracker / Note …) + 툴바 + 왼쪽 공용 폴더/파일 목록 + 페이지 머리글 + 페이지 + 진행 로그 + 상태 표시줄.
/// Composer와 Instrument Maker 페이지 안은 원본 화면 재현, 바깥 틀은 현대식.
/// </summary>
[System.ComponentModel.DesignerCategory("Code")]   // 코드로 만든 화면: 디자이너 대신 코드로 연다
internal sealed partial class MainForm : Form
{
    private readonly Workspace ws = new Workspace();
    private AppSettings settings = AppSettings.Load();
    private readonly ComposerView composer;
    private readonly InstrumentView instrument;
    private readonly MenuStrip menu = new MenuStrip();
    private readonly StatusStrip status = new StatusStrip();
    private readonly ToolStripStatusLabel statusMain = new ToolStripStatusLabel();
    private readonly ToolStripStatusLabel statusSong = new ToolStripStatusLabel();
    private readonly ToolStripStatusLabel statusBank = new ToolStripStatusLabel();
    private readonly Timer timer = new Timer();
    private readonly ToolStripStatusLabel linkCfg = new ToolStripStatusLabel();
    private readonly ToolStripStatusLabel linkFolder = new ToolStripStatusLabel();

    // 셸 (현대식 틀)
    private readonly NavBar navBar = new NavBar();
    private readonly FileBrowser browser;
    /// <summary>
    /// 페이지 안 도구 막대 (머리글 아래): Composer = 새 곡 · 저장 · 뱅크 브라우저 · 재생 · 현재 위치부터 재생 · 정지,
    /// Note · Orgel Note · Transcribe = 재생 버튼만. 다른 페이지에서는 숨김. 메뉴 아래(예전 툴바 자리)는 Jukebox 막대.
    /// </summary>
    private readonly ToolStrip toolbar = new ToolStrip();
    /// <summary>Composer에서만 보이는 막대 항목 (새 곡 · 저장 · 뱅크 브라우저와 구분선).</summary>
    private readonly List<ToolStripItem> composerTools = new List<ToolStripItem>();
    private readonly Panel header = new Panel();
    private readonly Label headerTitle = new Label();
    private readonly Panel pageHost = new Panel();
    private readonly LogPanel logPanel = new LogPanel();
    private readonly Splitter logSplitter = new Splitter();
    private readonly JukeboxView jukebox;
    /// <summary>Hoot 페이지: Jukebox와 같은 JukeboxView (왼쪽 = hoot 목록). hoot 목록은 처음 이 페이지를 열 때 읽는다.</summary>
    private readonly JukeboxView hootJukebox;
    private readonly HootBrowser hootBrowser;
    /// <summary>Piano 페이지 (Jukebox와 Hoot 사이): GM · MT-32 · BNK 악기로 건반 연주.</summary>
    private readonly PianoView pianoView;
    /// <summary>왼쪽 목록 자리: Jukebox · 나머지 페이지 = 공용 폴더 / 파일 목록, Hoot = hoot 목록.</summary>
    private readonly Panel leftHost = new Panel();
    /// <summary>Jukebox 왼쪽 목록 위 탭 (v4.0): Files = 폴더 / 파일 목록 (AppPage.Jukebox), hoot (XML) = hoot 게임 목록 (AppPage.Hoot — 따로 페이지로 보이지 않는다).</summary>
    private readonly ListTabs listTabs = new ListTabs(new[] { "Files", "hoot (XML)" }, new[] { "폴더 · 파일 목록에서 곡 고르기", "hoot 게임 목록 (제작사 → 장비 → 게임 → 곡)에서 고른 곡을 기계 흉내로 재생 — 목록 · 데이터 폴더 = Preferences → Hoot" });
    /// <summary>
    /// 마지막에 쓴 재생기 (Jukebox 또는 Hoot): Composer · Note · Orgel Note · Tracker가 이 재생기에 올린 곡을 불러온다.
    /// </summary>
    private JukeboxView player;
    private readonly OrgelView orgel;
    private readonly TrackerView trackerView;
    private readonly OrganizerView organizer;
    private readonly TranscribeView transcribe;
    private readonly NoteView note;
    private ToolStripButton tbPlay, tbPlayCursor, tbStop;

    private ToolStripMenuItem fileMenu, editMenu, playMenu, displayMenu, optionsMenu, instOptionMenu, helpMenu;
    private ToolStripMenuItem additiveItem, instMidiItem;
    private ToolStripMenuItem loopItem, showAllItem;
    private ToolStripMenuItem revertItem, editModeItem, basicTempoItem, ticksBeatItem, beatsMeasureItem;
    private ToolStripMenuItem percOnItem, percOffItem, percSopItem, feedbackItem, midiItem;
    private readonly List<ToolStripMenuItem> snapItems = new List<ToolStripMenuItem>();
    private readonly List<ToolStripMenuItem> bandItems = new List<ToolStripMenuItem>();
    private readonly List<ToolStripMenuItem> gridItems = new List<ToolStripMenuItem>();
    private static readonly System.Globalization.CultureInfo Inv = System.Globalization.CultureInfo.InvariantCulture;
    private readonly List<ToolStripMenuItem> previewItems = new List<ToolStripMenuItem>();
    private AppPage page = AppPage.Jukebox;
    private bool composerMode { get { return page == AppPage.Composer; } }
    private bool instrumentMode { get { return page == AppPage.Instrument; } }

    public static string VersionText
    {
        get
        {
            var v = typeof(MainForm).Assembly.GetName().Version;
            return v == null ? "" : v.Major + "." + v.Minor + "." + v.Build;
        }
    }
    /// <summary>제목 표시줄 앞머리: 프로그램 이름 + 버전 (v3.0.0~).</summary>
    public static string AppTitle { get { return "FMOPL Tool v" + VersionText; } }
    private bool wasPlaying;

    public MainForm()
    {
        ApplyOplCore();
        ApplyGameVoices(false);
        VoiceColors.Set(settings.VoiceColors);
        Text = AppTitle;
        AppIcon.Apply(this);
        ClientSize = new Size(1280, 820);
        MinimumSize = new Size(1000, 640);
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = ShellTheme.ContentBack;
        Font = ShellTheme.Ui;
        KeyPreview = true;

        composer = new ComposerView(ws) { Dock = DockStyle.Fill, Visible = false };
        instrument = new InstrumentView(ws) { Dock = DockStyle.Fill, Visible = false };
        browser = new FileBrowser(ws, delegate { return settings; }) { Dock = DockStyle.Fill };
        browser.FileActivated += OpenFromBrowser;
        browser.ActionRequested += OnFileAction;   // v4.0: 오른쪽 클릭 메뉴
        jukebox = new JukeboxView(ws, delegate { return settings; }, TryOpenAudio, browser) { Dock = DockStyle.Fill };
        jukebox.PreferencesRequested += ShowPreferences;
        player = jukebox;
        pianoView = new PianoView(ws, delegate { return settings; }, TryOpenAudio, jukebox.MidiGmBank) { Dock = DockStyle.Fill, Visible = false };
        hootBrowser = new HootBrowser(delegate { return settings; }) { Dock = DockStyle.Fill, Visible = false };
        hootJukebox = new JukeboxView(ws, delegate { return settings; }, TryOpenAudio, hootBrowser) { Dock = DockStyle.Fill, Visible = false };
        hootJukebox.PreferencesRequested += ShowPreferences;
        hootBrowser.PreferencesRequested += ShowPreferences;
        hootBrowser.SongActivated += p => { if (page == AppPage.Hoot) hootJukebox.Play(p); };
        hootBrowser.ZipRequested += z => { ShowPage(AppPage.Jukebox); browser.OpenZip(z); OpenList(); };   // 아직 재생 못 하는 기종: zip 안의 KSS · NSF · SPC … 는 Jukebox가
        note = new NoteView(ws, TryOpenAudio, delegate { return SongFolder(); }) { Dock = DockStyle.Fill, Visible = false };
        trackerView = new TrackerView(ws, delegate { return settings; }, TryOpenAudio) { Dock = DockStyle.Fill, Visible = false };
        organizer = new OrganizerView(delegate { return settings; }) { Dock = DockStyle.Fill, Visible = false };
        transcribe = new TranscribeView(ws, TryOpenAudio, SendTranscribedSong) { Dock = DockStyle.Fill, Visible = false };
        orgel = new OrgelView(ws, TryOpenAudio, delegate { return SongFolder(); }) { Dock = DockStyle.Fill, Visible = false };
        note.NoteActivated += delegate (int voice, int tick, int pitch) { ShowPage(AppPage.Composer); composer.GoTo(voice, tick, pitch); };

        BuildMenu();
        BuildToolbar();
        BuildStatus();
        BuildShell();
        MainMenuStrip = menu;

        ws.SongReplaced += delegate { composer.BindSong(); SyncMenus(); UpdateStatus(); };
        ws.BankReplaced += delegate { UpdateStatus(); };
        ws.CurrentInstrumentChanged += delegate { UpdateStatus(); };
        composer.SongModified += delegate { UpdateStatus(); };
        composer.Message += delegate (string m) { statusMain.Text = m; };
        Deactivate += delegate { composer.ReleaseKeys(); pianoView.ReleaseKeys(); };
        composer.HoverNoteChanged += delegate (int n) { statusMain.Text = n >= 0 ? "Note " + NoteHelper.Name(n) + " (" + n + ")" : ""; };
        composer.Roll.EditCursorChanged += UpdateStatus;
        instrument.InstrumentEdited += UpdateStatus;
        instrument.BankBrowserRequested += OpenBankBrowser;   // v4.0: BANK 옆 단추
        instrument.ModeChanged += delegate { if (menu.Items.Count > 0) SyncMenus(); };

        timer.Interval = 30;
        timer.Tick += OnTimer;
        timer.Start();

        Shown += delegate { CreateListHandles(); browser.RestoreLastFolder(); TryOpenAudio(); jukebox.OnShown(); };   // 첫 페이지 = Jukebox
        EnableDrop(this);
        FormClosing += OnClosing;
        FormClosed += delegate { timer.Stop(); ws.Dispose(); };

        AppLog.Info("FMOPL Tool", "v" + VersionText + " 시작 — 설정 파일 " + AppSettings.FilePath);
        if (settings.LoadWarning != null) AppLog.Warn("설정", settings.LoadWarning);
        SyncMenus();
        LoadStartupBank();
        UpdatePageBars();
        UpdateHeader();
        UpdateStatus();
        if (settings.LoadWarning != null) statusMain.Text = settings.LoadWarning;
    }

    // ================================================================ 셸 (현대식 틀)

    /// <summary>
    /// 배치: 메뉴(위) · 페이지 메뉴(위, 가로) · 툴바(위) · 상태 표시줄(아래) · 공용 폴더/파일 목록(왼쪽) · [머리글 / 페이지 / 로그].
    /// WinForms 도킹은 나중에 추가한 컨트롤이 바깥쪽에 붙으므로 안쪽부터 추가한다.
    /// </summary>
    private void BuildShell()
    {
        navBar.Dock = DockStyle.Top;
        navBar.Selected = page;
        navBar.PageSelected += GoPage;

        // 왼쪽 목록 = 떠 있는 패널 (v4.0.3: 평소 숨김, 페이지 메뉴 맨 왼쪽 단추 · F11로 밀어 연다 — MainForm.ListPanel.cs)
        leftHost.Controls.Add(browser);
        leftHost.Controls.Add(hootBrowser);
        listTabs.Dock = DockStyle.Top;   // 목록 위 (나중에 넣어 바깥 = 위)
        listTabs.TabSelected += i => ShowPage(i == 1 ? AppPage.Hoot : AppPage.Jukebox);
        leftHost.Controls.Add(listTabs);

        pageHost.Dock = DockStyle.Fill;
        pageHost.Controls.AddRange(new Control[] { composer, instrument, jukebox, pianoView, hootJukebox, note, orgel, trackerView, organizer, transcribe });

        logPanel.Dock = DockStyle.Bottom;
        logPanel.Height = 140;
        logSplitter.Dock = DockStyle.Bottom;
        logSplitter.Height = 4;
        logSplitter.BackColor = ShellTheme.SideLine;
        logSplitter.MinExtra = 300;
        logSplitter.MinSize = 60;

        header.Dock = DockStyle.Top;
        header.Height = 46;
        header.BackColor = ShellTheme.ContentBack;
        header.Paint += delegate (object o, PaintEventArgs e) { using (var pen = new Pen(ShellTheme.HeaderLine)) e.Graphics.DrawLine(pen, 0, header.Height - 1, header.Width, header.Height - 1); };
        headerTitle.Dock = DockStyle.Fill;
        headerTitle.Font = ShellTheme.PageTitle;
        headerTitle.ForeColor = Color.FromArgb(32, 34, 38);
        headerTitle.TextAlign = ContentAlignment.MiddleLeft;
        headerTitle.Padding = new Padding(18, 0, 0, 0);
        header.Controls.Add(headerTitle);

        var content = new Panel { Dock = DockStyle.Fill, BackColor = ShellTheme.ContentBack };
        content.Controls.Add(pageHost);
        content.Controls.Add(logSplitter);
        content.Controls.Add(logPanel);
        content.Controls.Add(toolbar);   // 머리글 아래
        content.Controls.Add(header);

        Controls.Add(content);
        Controls.Add(leftHost);   // 도킹 없음: content 위에 덮인다
        BuildListPanel(content);
        Controls.Add(status);
        Controls.Add(jukebox.ControlBar);   // 메뉴 아래 (예전 툴바 자리): Jukebox 재생 · 속도 · 키 · 볼륨 · 음색 · MIDI
        Controls.Add(hootJukebox.ControlBar);   // Hoot 페이지의 같은 막대
        Controls.Add(navBar);
        Controls.Add(menu);
    }

    private ToolStripButton ToolButton(string text, char glyph, string tip, EventHandler click)
    {
        var b = new ToolStripButton(text, GlyphImages.Get(glyph, ToolIcon, Color.FromArgb(50, 54, 62)), click)
        {
            DisplayStyle = ToolStripItemDisplayStyle.ImageAndText,
            ToolTipText = tip,
            Padding = new Padding(8, 2, 8, 2),
        };
        return b;
    }

    /// <summary>툴바 아이콘 크기 (예전 16의 2배).</summary>
    private const int ToolIcon = 32;
    private static readonly Font ToolFont = new Font("Segoe UI", 12f);

    private void BuildToolbar()
    {
        toolbar.GripStyle = ToolStripGripStyle.Hidden;
        toolbar.RenderMode = ToolStripRenderMode.System;
        toolbar.BackColor = Color.FromArgb(248, 249, 250);
        toolbar.Padding = new Padding(12, 4, 12, 4);
        toolbar.Font = ToolFont;
        toolbar.ImageScalingSize = new Size(ToolIcon, ToolIcon);
        // 공통 재생 버튼: Composer · Note · Orgel Note · Transcribe가 같이 쓴다 (지금 페이지에 보낸다)
        tbPlay = ToolButton("재생", Glyphs.Play, "처음부터 재생 (Composer · Note · Orgel Note · Transcribe)", delegate { PagePlay(false); });
        tbPlayCursor = ToolButton("현재 위치부터 재생", Glyphs.Play, "현재 위치(커서 · 클릭한 곳 · 멈춘 곳)부터 재생 (Space)", delegate { PagePlay(true); });
        tbStop = ToolButton("정지", Glyphs.Stop, "정지 (Esc)", delegate { PageStop(); });
        var settingsButton = ToolButton("설정", Glyphs.Settings, "Preferences (Ctrl+,)", delegate { ShowPreferences(); });
        settingsButton.Alignment = ToolStripItemAlignment.Right;
        composerTools.AddRange(new ToolStripItem[]
        {
            ToolButton("새 곡", Glyphs.NewFile, "새 곡 (Ctrl+N)", delegate { NewSong(); ShowPage(AppPage.Composer); }),
            ToolButton("저장", Glyphs.Save, "곡 저장 (Ctrl+S)", delegate { SaveSong(false); }),
            new ToolStripSeparator(),
        });
        // v4.0: Instrument Maker = Composer 안의 화면. 설정 왼쪽 단추로 오가고, 그 옆에 지금 뱅크 · 악기 수
        tbInstrument = ToolButton("Instrument", Glyphs.Instrument, "Instrument Maker로 전환 — FM 악기 편집 · 시음 (BNK / INS, Ctrl+3)", delegate { ShowPage(instrumentMode ? AppPage.Composer : AppPage.Instrument); });
        tbInstrument.Alignment = ToolStripItemAlignment.Right;
        tbBankInfo = new ToolStripLabel { Alignment = ToolStripItemAlignment.Right, ForeColor = ShellTheme.Muted, Font = new Font("Segoe UI", 8.5f), Margin = new Padding(8, 1, 2, 2), TextAlign = ContentAlignment.MiddleRight };
        tbInstrument.Overflow = tbBankInfo.Overflow = ToolStripItemOverflow.Never;   // 창이 좁으면 재생 단추가 먼저 » 로
        tbBankInfo.Click += delegate { OpenBankBrowser(); };
        tbBankInfo.ToolTipText = "지금 뱅크 (누르면 뱅크 브라우저, Ctrl+B)";
        toolbar.Items.AddRange(composerTools.ToArray());
        // 오른쪽 정렬은 넣은 순서대로 오른쪽부터: 설정 · Instrument · 뱅크 정보
        // Instrument Maker의 BANK 줄 (BANK · Bank Browser · 파일 · 악기 수 · Name)을 같은 줄 왼쪽에: 남은 폭을 채운다
        instInfoHost = new ToolStripControlHost(instrument.InfoBar) { AutoSize = false, Margin = new Padding(0, 0, 8, 0), Overflow = ToolStripItemOverflow.Never };
        toolbar.Items.Add(instInfoHost);
        toolbar.Items.AddRange(new ToolStripItem[] { tbPlay, tbPlayCursor, tbStop, settingsButton, tbInstrument, tbBankInfo });
        toolbar.SizeChanged += delegate { FitInstrumentBar(); };
    }

    private ToolStripButton tbInstrument;
    private ToolStripLabel tbBankInfo;
    private ToolStripControlHost instInfoHost;

    /// <summary>Instrument Maker의 BANK 줄 폭 = 툴바 폭 − 오른쪽 단추들 (Composer · 설정).</summary>
    private void FitInstrumentBar()
    {
        if (instInfoHost == null || !instInfoHost.Available) return;
        int right = 0;
        foreach (ToolStripItem it in toolbar.Items)
            if (it.Available && it.Alignment == ToolStripItemAlignment.Right) right += it.Width + it.Margin.Horizontal;
        int w = Math.Max(320, toolbar.DisplayRectangle.Width - right - instInfoHost.Margin.Horizontal - 12);
        if (instInfoHost.Width != w || instInfoHost.Height != instrument.InfoBar.Height) instInfoHost.Size = new Size(w, instrument.InfoBar.Height);
    }

    /// <summary>
    /// 페이지에 맞춰 막대를 보이고 숨긴다: 메뉴 아래 Jukebox 막대 = Jukebox에서만,
    /// 페이지 안 막대 = Composer(전부) · Note · Orgel Note · Transcribe(재생 버튼만).
    /// </summary>
    private void UpdatePageBars()
    {
        jukebox.ControlBar.Visible = page == AppPage.Jukebox;
        hootJukebox.ControlBar.Visible = page == AppPage.Hoot;
        toolbar.Visible = composerMode || instrumentMode || page == AppPage.Note || page == AppPage.Orgel || page == AppPage.Transcribe;
        foreach (var it in composerTools) it.Available = composerMode;
        // Composer · Instrument Maker: Instrument 전환 단추 + 뱅크 정보. Instrument Maker에서는 재생 단추를 숨기고 단추 = "Composer"로 돌아가기
        tbInstrument.Available = composerMode || instrumentMode;
        tbBankInfo.Available = composerMode;   // Instrument Maker는 BANK 줄이 같은 줄에 (뱅크 · 악기 수가 거기)
        instInfoHost.Available = instrumentMode;
        FitInstrumentBar();
        tbInstrument.Checked = instrumentMode;
        tbInstrument.Text = instrumentMode ? "Composer" : "Instrument";
        tbInstrument.Image = GlyphImages.Get(instrumentMode ? Glyphs.Composer : Glyphs.Instrument, ToolIcon, Color.FromArgb(50, 54, 62));
        tbInstrument.ToolTipText = instrumentMode ? "Composer로 돌아가기 (Ctrl+2)" : "Instrument Maker로 전환 — FM 악기 편집 · 시음 (BNK / INS, Ctrl+3)";
        tbPlay.Available = tbPlayCursor.Available = tbStop.Available = !instrumentMode;
    }

    /// <summary>페이지 메뉴 / Ctrl+1~9: 페이지 바꾸기 (Ctrl+1 Jukebox, 2 Composer, 3 Instrument Maker, 4 Note … 9 Hoot).</summary>
    private void ShowPage(AppPage target)
    {
        // 노래방 = Jukebox 페이지의 다른 화면 (같은 재생기: 오가도 곡이 멈추지 않는다)
        bool karaokeWanted = target == AppPage.Karaoke;
        if (karaokeWanted) target = AppPage.Jukebox;
        if (page == AppPage.Jukebox && target == AppPage.Jukebox)
        {
            if (karaokeWanted && !jukebox.KaraokeMode) SetKaraoke(true);
            return;   // ShowPage(Jukebox)는 노래방 화면을 그대로 둔다 (목록에서 곡을 고를 때 등) — 데크로는 GoPage
        }
        if (page == target) return;
        var old = PageControl(page) as IShellPage;
        if (old != null) old.OnHidden();   // 먼저: Jukebox가 멈춘 위치를 기억하도록
        StopPlayback();
        ws.Audio.PreviewAllOff();
        composer.ReleaseKeys();

        page = target;
        if (target == AppPage.Jukebox) jukebox.KaraokeMode = karaokeWanted;
        navBar.Selected = target == AppPage.Jukebox && karaokeWanted ? AppPage.Karaoke : target == AppPage.Hoot ? AppPage.Jukebox : target == AppPage.Instrument ? AppPage.Composer : target;   // hoot 목록 = Jukebox의 탭, Instrument Maker = Composer 안 화면
        if (target == AppPage.Jukebox) player = jukebox;
        else if (target == AppPage.Hoot) player = hootJukebox;
        PullFromJukebox(target);
        composer.Visible = target == AppPage.Composer;
        instrument.Visible = target == AppPage.Instrument;
        jukebox.Visible = target == AppPage.Jukebox;
        hootJukebox.Visible = target == AppPage.Hoot;
        pianoView.Visible = target == AppPage.Piano;
        // 왼쪽: Hoot = hoot 목록 (처음 열 때 읽음), 나머지 = 공용 폴더 / 파일 목록
        hootBrowser.Visible = target == AppPage.Hoot;
        browser.Visible = target != AppPage.Hoot;
        if (target == AppPage.Hoot) hootBrowser.EnsureLoaded();
        // 탭 (Files · hoot)은 Jukebox에서만. 목록은 평소 숨김 (단추로 밀어 연다), Piano에서는 목록 없음
        listTabs.Visible = (target == AppPage.Jukebox && !karaokeWanted) || target == AppPage.Hoot;   // 노래방은 Files 목록만
        listTabs.Selected = target == AppPage.Hoot ? 1 : 0;
        navBar.ListAvailable = target != AppPage.Piano;
        if (target == AppPage.Piano) CloseList(true);
        note.Visible = target == AppPage.Note;
        orgel.Visible = target == AppPage.Orgel;
        trackerView.Visible = target == AppPage.Tracker;
        organizer.Visible = target == AppPage.Organizer;
        transcribe.Visible = target == AppPage.Transcribe;
        if (target == AppPage.Instrument) instrument.ApplyPreview();
        var shown = PageControl(target) as IShellPage;
        if (shown != null) shown.OnShown();

        UpdatePageBars();
        UpdateHeader();
        SyncMenus();
        UpdateStatus();
        PageControl(target).Focus();
    }

    /// <summary>페이지 메뉴 · Ctrl+1 · View 메뉴: 노래방 화면에서 Jukebox를 누르면 데크로 돌아간다.</summary>
    private void GoPage(AppPage target)
    {
        if (target == AppPage.Jukebox && page == AppPage.Jukebox && jukebox.KaraokeMode) { SetKaraoke(false); return; }
        ShowPage(target);
    }

    /// <summary>Jukebox 페이지 안에서 데크 ↔ 노래방 (재생은 그대로).</summary>
    private void SetKaraoke(bool on)
    {
        jukebox.KaraokeMode = on;
        navBar.Selected = on ? AppPage.Karaoke : AppPage.Jukebox;
        listTabs.Visible = !on;
        listTabs.Selected = 0;
        UpdateHeader();
        SyncMenus();
    }

    private Control PageControl(AppPage p)
    {
        switch (p)
        {
            case AppPage.Instrument: return instrument;
            case AppPage.Jukebox: return jukebox;
            case AppPage.Hoot: return hootJukebox;
            case AppPage.Piano: return pianoView;
            case AppPage.Note: return note;
            case AppPage.Orgel: return orgel;
            case AppPage.Tracker: return trackerView;
            case AppPage.Organizer: return organizer;
            case AppPage.Transcribe: return transcribe;
        }
        return composer;
    }

    private void UpdateHeader()
    {
        if (page == AppPage.Jukebox && jukebox.KaraokeMode) { headerTitle.Text = "노래방  —  " + navBar.HintFor(AppPage.Karaoke); return; }
        if (page == AppPage.Hoot) { headerTitle.Text = "Jukebox  —  hoot (XML): 게임 목록 (제작사 → 장비 → 게임 → 곡)에서 고른 곡을 기계 흉내로 재생"; return; }
        string name = page == AppPage.Instrument ? "Instrument Maker" : page == AppPage.Orgel ? "Orgel Note" : page.ToString();
        if (page == AppPage.Instrument) { headerTitle.Text = "Composer  ›  Instrument Maker  —  FM 악기 편집 · 시음 (BNK / INS)"; return; }
        headerTitle.Text = name + "  —  " + navBar.HintFor(page);
    }

    private static void OpenInExplorer(string path, bool select)
    {
        if (ZipPath.TrySplit(path, out string zipFile, out _)) { path = zipFile; select = true; }   // zip 안 파일 = 그 zip을 고른다
        try
        {
            if (select && File.Exists(path)) System.Diagnostics.Process.Start("explorer.exe", "/select,\"" + path + "\"");
            else System.Diagnostics.Process.Start("explorer.exe", "\"" + (Directory.Exists(path) ? path : Path.GetDirectoryName(path)) + "\"");
        }
        catch (Exception ex) { AppLog.Error("셸", "탐색기를 열 수 없습니다", ex); }
    }

    /// <summary>설정의 기본 뱅크(기본: 실행 폴더\resource\STANDARD.BNK)를 불러온다. 없으면 내장 새 뱅크 그대로.</summary>
    private void LoadStartupBank()
    {
        string path = settings.DefaultBankPath;
        if (!settings.LoadDefaultBank || path == null) return;
        if (!File.Exists(path))
        {
            statusMain.Text = "기본 뱅크를 찾을 수 없습니다: " + path + "  (File → Preferences)";
            AppLog.Warn("뱅크", "기본 뱅크를 찾을 수 없습니다: " + path);
            return;
        }
        try { ws.OpenBank(path); LogBank("기본 뱅크"); }
        catch (Exception ex) { statusMain.Text = "기본 뱅크를 열 수 없습니다: " + ex.Message; AppLog.Error("뱅크", "기본 뱅크를 열 수 없습니다", ex); }
    }

    /// <summary>채보한 멜로디(새 곡)를 작업 곡으로 바꾸고 그 페이지(Note / Composer)로 간다. 지금 곡을 버릴지 먼저 묻는다.</summary>
    private bool SendTranscribedSong(Song song, AppPage target)
    {
        if (!ConfirmDiscardSong()) return false;
        StopPlayback();
        ws.ReplaceSong(song);
        pulledSong = player.CurrentPath;   // 채보한 곡을 Jukebox 곡으로 덮지 않도록
        LogSong("채보");
        ShowPage(target);
        return true;
    }

    private void LogBank(string what)
    {
        AppLog.Info("뱅크", what + ": " + (ws.Bank.FilePath ?? "(new bank)") + " (" + ws.Bank.UsedCount + "개)");
    }

    private void LogSong(string what)
    {
        var s = ws.Song;
        int notes = 0;
        foreach (var v in s.Voices) notes += v.Notes.Count;
        string mode = s.IsSop ? (s.IsMelodic ? "SOP 멜로딕 20" : "SOP 리듬 20") : s.IsMelodic ? "멜로딕 9" : "리듬 11";
        AppLog.Info("곡", what + ": " + (s.FilePath ?? s.Title) + " — " + mode + " 보이스, 노트 " + notes + "개, " + s.BasicTempo + " BPM, 박당 " + s.TickBeat + "틱");
    }

    /// <summary>설정의 OPL 에뮬레이터를 프로그램 전체(모든 OplChip)에 적용한다.</summary>
    private void ApplyOplCore()
    {
        var want = settings.UseNukedOpl ? OplCore.Nuked : OplCore.Builtin;
        if (OplChip.GlobalCore == want) return;
        OplChip.GlobalCore = want;
        AppLog.Info("설정", "OPL 에뮬레이터: " + (want == OplCore.Nuked ? "Nuked OPL3" : "내장"));
    }

    /// <summary>File → Preferences: 폴더 / 기본 뱅크 설정 (FMOPLTool.cfg).</summary>
    private void ShowPreferences()
    {
        using (var f = new PreferencesForm(settings))
        {
            if (f.ShowDialog(this) != DialogResult.OK || f.Result == null) return;
            settings = f.Result;
            ApplyOplCore();
            ApplyGameVoices(false);
            VoiceColors.Set(settings.VoiceColors);   // Composer · Note · Jukebox가 Changed로 다시 그린다
            jukebox.SettingsChanged();
            hootJukebox.SettingsChanged();
            pianoView.SettingsChanged();
            if (page == AppPage.Hoot || hootBrowser.Loaded) hootBrowser.EnsureLoaded();   // 목록 · 데이터 폴더가 바뀌었으면 다시 읽음 (Hoot을 연 적이 없으면 읽지 않음)
            if (f.LoadBankNow && settings.DefaultBankPath != null && File.Exists(settings.DefaultBankPath) && ConfirmDiscardBank())
            {
                try { StopPlayback(); ws.OpenBank(settings.DefaultBankPath); LogBank("기본 뱅크"); }
                catch (Exception ex) { Fail("뱅크를 열 수 없습니다.", ex); }
            }
            statusMain.Text = "Preferences saved: " + AppSettings.FilePath;
            AppLog.Info("설정", "저장: " + AppSettings.FilePath);
            UpdateStatus();
        }
    }

    /// <summary>곡 대화상자 왼쪽 목록에 왼쪽 목록에서 연 폴더 바로가기를 넣는다.</summary>
    private void AddSongPlaces(FileDialog dlg)
    {
        string dir = browser.CurrentFolder ?? settings.BrowserFolderPath;
        if (dir != null && Directory.Exists(dir)) dlg.CustomPlaces.Add(dir);
    }

    /// <summary>내보내기 · 저장 시작 폴더: 지금 곡이 있는 폴더, 없으면 왼쪽 목록의 폴더.</summary>
    private string SongFolder()
    {
        string f = ws.Song.FilePath;
        if (!string.IsNullOrEmpty(f))
        {
            string d = Path.GetDirectoryName(f);
            if (Directory.Exists(d)) return d;
        }
        return browser.CurrentFolder ?? settings.BrowserFolderPath;
    }

    /// <summary>파일 대화상자 시작 폴더: 지금 파일이 있는 폴더, 없으면 왼쪽 목록의 폴더.</summary>
    private string StartDir(string currentFile)
    {
        return StartDir(currentFile, browser.CurrentFolder ?? settings.BrowserFolderPath);
    }

    /// <summary>지금 파일이 있는 폴더, 없으면 fallback 폴더 (뱅크 대화상자 = 뱅크 폴더).</summary>
    private static string StartDir(string currentFile, string fallback)
    {
        if (ZipFolder.IsCachePath(currentFile)) currentFile = null;   // zip을 푼 임시 폴더 대신 zip이 있는 폴더 (fallback)
        if (!string.IsNullOrEmpty(currentFile))
        {
            string d = Path.GetDirectoryName(currentFile);
            if (Directory.Exists(d)) return d;
        }
        return AppSettings.ExistingOrNull(fallback);
    }

    // ---------------------------------------------------------------- 끌어다 놓기 (왼쪽 목록 · Jukebox)

    /// <summary>창과 안의 모든 컨트롤에 끌어다 놓기를 켠다.</summary>
    private void EnableDrop(Control c)
    {
        c.AllowDrop = true;
        c.DragEnter += OnDragEnter;
        c.DragDrop += OnDragDrop;
        foreach (Control child in c.Controls) EnableDrop(child);
        c.ControlAdded += (s, e) => EnableDrop(e.Control);
    }

    private static string[] DroppedItems(IDataObject data)
    {
        if (data == null || !data.GetDataPresent(DataFormats.FileDrop)) return new string[0];
        return data.GetData(DataFormats.FileDrop) as string[] ?? new string[0];
    }

    /// <summary>끌어다 놓기는 왼쪽 폴더/파일 목록과 Jukebox 페이지에만 (파일을 여는 곳은 이 둘뿐).</summary>
    private bool IsDropZone(object sender)
    {
        for (var c = sender as Control; c != null; c = c.Parent)
            if (c == browser || (c == jukebox && page == AppPage.Jukebox)) return true;
        return false;
    }

    private void OnDragEnter(object sender, DragEventArgs e)
    {
        bool ok = false;
        if (!IsDropZone(sender)) { e.Effect = DragDropEffects.None; return; }
        foreach (var item in DroppedItems(e.Data))
            if (Directory.Exists(item) || (File.Exists(item) && (FileBrowser.KindOf(item) != MusicFileKind.None || ZipFolder.IsArchive(item)))) { ok = true; break; }
        e.Effect = ok ? DragDropEffects.Copy : DragDropEffects.None;
    }

    /// <summary>
    /// 왼쪽 목록이나 Jukebox 페이지에 놓을 때만. 폴더를 놓으면 = [폴더 열기]와 같다 (왼쪽 목록). zip을 놓으면 = 왼쪽 목록에서 그 zip 안으로.
    /// 곡 파일을 놓으면 = Jukebox가 그 곡만 재생 (여러 곡이면 그것들이 다음 곡 목록). Composer · Note · Orgel Note · Tracker에서 왼쪽 목록에 놓으면 왼쪽 목록에서 고른 것과 같다.
    /// </summary>
    private void OnDragDrop(object sender, DragEventArgs e)
    {
        if (!IsDropZone(sender)) return;
        var items = DroppedItems(e.Data);
        string dir = items.FirstOrDefault(Directory.Exists);
        if (dir != null) { browser.OpenFolder(dir); OpenList(); return; }
        string zip = items.FirstOrDefault(f => File.Exists(f) && ZipFolder.IsArchive(f));
        if (zip != null) { BeginInvoke((Action)(() => OpenDroppedZip(zip))); return; }
        var files = items.Where(f => File.Exists(f) && FileBrowser.KindOf(f) != MusicFileKind.None).Select(Path.GetFullPath).ToList();
        if (files.Count == 0) return;
        AppLog.Info("파일", "끌어다 놓기: " + Path.GetFileName(files[0]) + (files.Count > 1 ? " 외 " + (files.Count - 1) + "개" : ""));
        BeginInvoke((Action)(() => OpenDropped(files)));   // 끌기 작업이 끝난 뒤 (대화상자를 띄울 수 있게)
    }

    /// <summary>zip을 놓으면: 왼쪽 목록에서 그 zip 안으로 (폴더처럼). Jukebox면 안의 첫 곡부터 재생.</summary>
    private void OpenDroppedZip(string zip)
    {
        Activate();
        AppLog.Info("파일", "끌어다 놓기: " + Path.GetFileName(zip));
        browser.OpenZip(zip);
        OpenList();
        if (page == AppPage.Jukebox)
        {
            string first = browser.Paths.FirstOrDefault(JukeboxView.CanPlay);
            if (first != null) jukebox.Play(first);
        }
    }

    private void OpenDropped(List<string> files)
    {
        Activate();
        var firstKind = FileBrowser.KindOf(files[0]);
        if (page != AppPage.Jukebox && (firstKind == MusicFileKind.Audio || PullsFromJukebox(page, firstKind, files[0]))) { OpenFromBrowser(files[0], true); return; }
        if (files.Any(JukeboxView.CanPlay)) { ShowPage(AppPage.Jukebox); jukebox.PlayFiles(files); return; }
        OpenFromBrowser(files[0], true);
    }

    // ================================================================ 메뉴

    private static ToolStripMenuItem Item(string text, EventHandler click, Keys keys = Keys.None, string display = null)
    {
        var it = new ToolStripMenuItem(text);
        if (click != null) it.Click += click;
        if (keys != Keys.None) it.ShortcutKeys = keys;
        if (display != null) it.ShortcutKeyDisplayString = display;
        return it;
    }

    /// <summary>
    /// 원본 Visual Composer 메뉴 구성을 그대로 따른다 (F5 File, F6 Edit, F7 Playback, F8 Display, F9 Options).
    /// 원본에 없는 이 프로그램의 추가 기능은 각 메뉴의 구분선 아래에 둔다.
    /// </summary>
    private void BuildMenu()
    {
        // ---------------------------------------------------------------- F5 File (v4.0: 곡 · 뱅크만 — 내보내기는 Export, 도구는 Tools)
        revertItem = Item("Revert", delegate { RevertSong(); });
        recentMenu = new ToolStripMenuItem("Open Recent");
        recentMenu.DropDownOpening += delegate { FillRecentMenu(); };
        recentMenu.DropDownItems.Add(new ToolStripMenuItem("(empty)") { Enabled = false });
        fileMenu = new ToolStripMenuItem("File (F5)");
        fileMenu.DropDownItems.AddRange(new ToolStripItem[]
        {
            Item("New", delegate { NewSong(); }, Keys.Control | Keys.N),
            Item("Open...", delegate { OpenFileDialogAny(); }, Keys.Control | Keys.O),
            recentMenu,
            Item("Save", delegate { SaveSong(false); }, Keys.Control | Keys.S),
            Item("Save As...", delegate { SaveSong(true); }),
            revertItem,
            new ToolStripSeparator(),
            Item("Instrument Bank File...", delegate { OpenBankBrowser(); }, Keys.Control | Keys.B),
            new ToolStripSeparator(),
            Item("New Bank", delegate { NewBank(); }),
            Item("Save Bank", delegate { SaveBank(false); }, Keys.Control | Keys.Shift | Keys.S),
            Item("Save Bank As...", delegate { SaveBank(true); }),
            Item("Import Instrument (.INS)...", delegate { ImportInstrument(); }),
            Item("Export Instrument (.INS)...", delegate { ExportInstrument(); }),
            new ToolStripSeparator(),
            Item("Preferences...", delegate { ShowPreferences(); }, Keys.Control | Keys.Oemcomma),
            new ToolStripSeparator(),
            Item("Exit", delegate { Close(); }, Keys.None, "Alt+F4"),
        });

        // ---------------------------------------------------------------- F6 Edit
        editModeItem = Item("Edit", delegate
        {
            ComposerOnly(delegate { composer.Tool = composer.Tool == RollTool.Select ? RollTool.Pencil : RollTool.Select; });
            SyncMenus();
        }, Keys.None, "I tool");
        editMenu = new ToolStripMenuItem("Edit (F6)");
        editMenu.DropDownItems.AddRange(new ToolStripItem[]
        {
            editModeItem,
            Item("Copy", delegate { ComposerOnly(delegate { composer.Roll.CopySelection(); }); }, Keys.Control | Keys.C),
            Item("Cut", delegate { ComposerOnly(delegate { composer.Roll.CutSelection(); }); }, Keys.Control | Keys.X),
            Item("Paste", delegate { ComposerOnly(delegate { composer.Roll.Paste(); }); }, Keys.Control | Keys.V),
            Item("Clear", delegate { ComposerOnly(delegate { composer.Roll.DeleteSelection(); }); }, Keys.Delete),
            new ToolStripSeparator(),
            Item("Semitone Up", delegate { ComposerOnly(delegate { composer.Roll.Transpose(1); }); }, Keys.Control | Keys.Up),
            Item("Semitone Down", delegate { ComposerOnly(delegate { composer.Roll.Transpose(-1); }); }, Keys.Control | Keys.Down),
            Item("Octave Up", delegate { ComposerOnly(delegate { composer.Roll.Transpose(12); }); }, Keys.Control | Keys.Shift | Keys.Up),
            Item("Octave Down", delegate { ComposerOnly(delegate { composer.Roll.Transpose(-12); }); }, Keys.Control | Keys.Shift | Keys.Down),
            new ToolStripSeparator(),
            Item("Undo", delegate { ComposerOnly(delegate { ws.Undo(); }); }, Keys.Control | Keys.Z),
            Item("Redo", delegate { ComposerOnly(delegate { ws.Redo(); }); }, Keys.Control | Keys.Y),
            Item("Select All", delegate { ComposerOnly(delegate { composer.Roll.SelectAll(); }); }, Keys.Control | Keys.A),
            Item("Insert Event at Cursor", delegate { ComposerOnly(delegate { composer.EditBandAt(composer.Roll.CursorTick); }); }, Keys.Insert),
            Item("Tempo Events...", delegate { ComposerOnly(delegate { composer.EditTempoEvents(); }); }),
            Item("Volume Events (current voice)...", delegate { ComposerOnly(delegate { composer.EditVolumeEvents(); }); }),
            Item("Pitch Events (current voice)...", delegate { ComposerOnly(delegate { composer.EditPitchEvents(); }); }),
        });

        // ---------------------------------------------------------------- F7 Playback
        loopItem = Item("Loop Playback", null);
        loopItem.CheckOnClick = true;
        basicTempoItem = Item("Basic Tempo...", delegate { ComposerOnly(PromptBasicTempo); });
        playMenu = new ToolStripMenuItem("Playback (F7)");
        playMenu.DropDownItems.AddRange(new ToolStripItem[]
        {
            Item("Play", delegate { PlayFrom(composer.Roll.CursorTick); }, Keys.None, "Space"),
            Item("Play Voice", delegate { PlayFrom(composer.Roll.CursorTick, composer.ShowAllVoices ? -1 : composer.Roll.CurrentVoice); }, Keys.None, "Shift+Space"),
            Item("Interrupt", delegate { StopPlayback(); }, Keys.None, "Esc"),
            new ToolStripSeparator(),
            basicTempoItem,
            new ToolStripSeparator(),
            Item("Play from Start", delegate { PlayFrom(0); }, Keys.None, "Home"),
            loopItem,
        });

        // ---------------------------------------------------------------- F8 Display
        displayMenu = new ToolStripMenuItem("Display (F8)");
        var bands = new[] { BandTrack.Tempo, BandTrack.Instrument, BandTrack.Volume, BandTrack.Pitch, BandTrack.Pan };
        string[] bandNames = { "Tempo...", "Instrument", "Volume...", "Pitch...", "Pan (SOP)..." };
        for (int i = 0; i < bands.Length; i++)
        {
            var band = bands[i];
            var it = Item(bandNames[i], null);
            it.Tag = band;
            it.Click += delegate { ComposerOnly(delegate { ChooseBand(band); }); };
            bandItems.Add(it);
            displayMenu.DropDownItems.Add(it);
        }
        displayMenu.DropDownItems.Add(new ToolStripSeparator());
        string[] gridNames = { "Large Grid", "Medium Grid", "Small Grid" };
        for (int i = 0; i < gridNames.Length; i++)
        {
            int size = i;
            var it = Item(gridNames[i], null);
            it.Tag = size;
            it.Click += delegate { composer.GridSize = size; SyncMenus(); };
            gridItems.Add(it);
            displayMenu.DropDownItems.Add(it);
        }
        displayMenu.DropDownItems.Add(new ToolStripSeparator());
        ticksBeatItem = Item("Ticks per Beat...", delegate { ComposerOnly(PromptTicksPerBeat); });
        beatsMeasureItem = Item("Beats per Measure...", delegate { ComposerOnly(PromptBeatsPerMeasure); });
        displayMenu.DropDownItems.Add(ticksBeatItem);
        displayMenu.DropDownItems.Add(beatsMeasureItem);
        displayMenu.DropDownItems.Add(new ToolStripSeparator());
        showAllItem = Item("Show All Voices", delegate { composer.ShowAllVoices = showAllItem.Checked; });
        showAllItem.CheckOnClick = true;
        displayMenu.DropDownItems.Add(showAllItem);
        var snapMenu = new ToolStripMenuItem("Note Length / Snap");
        for (int i = 0; i < ComposerView.LengthNames.Length; i++)
        {
            int idx = i;
            var it = Item(ComposerView.LengthNames[i] == "tick" ? "1 tick" : ComposerView.LengthNames[i] + " note", null);
            it.Tag = idx;
            it.Click += delegate { composer.LengthIndex = idx; SyncMenus(); };
            snapItems.Add(it);
            snapMenu.DropDownItems.Add(it);
        }
        snapMenu.DropDownItems.Add(new ToolStripSeparator());
        snapMenu.DropDownItems.Add(Item("Shorter", delegate { composer.LengthIndex = composer.LengthIndex + 1; SyncMenus(); }, Keys.None, "["));
        snapMenu.DropDownItems.Add(Item("Longer", delegate { composer.LengthIndex = composer.LengthIndex - 1; SyncMenus(); }, Keys.None, "]"));
        displayMenu.DropDownItems.Add(snapMenu);
        displayMenu.DropDownItems.Add(Item("Zoom In", delegate { composer.ZoomIn(); SyncMenus(); }, Keys.Control | Keys.Oemplus));
        displayMenu.DropDownItems.Add(Item("Zoom Out", delegate { composer.ZoomOut(); SyncMenus(); }, Keys.Control | Keys.OemMinus));

        // ---------------------------------------------------------------- F9 Options
        percOnItem = Item("With Percussion", delegate { ComposerOnly(delegate { composer.SetRhythmMode(true); }); SyncMenus(); });
        percOffItem = Item("Without Percussion", delegate { ComposerOnly(delegate { composer.SetRhythmMode(false); }); SyncMenus(); });
        // 이 프로그램의 추가 기능: SOP(OPL3) 작곡 — 보이스 20개 (1~6, BD SD TO CY HH, 12~20), 팬, 4-op 악기, .sop로 저장
        percSopItem = Item("With Percussion (SOP)", delegate { ComposerOnly(delegate { composer.SetMode(true, true); }); SyncMenus(); });
        feedbackItem = Item("Audio Feedback", delegate { composer.Roll.AudioFeedback = feedbackItem.Checked; });
        feedbackItem.CheckOnClick = true;
        feedbackItem.Checked = composer.Roll.AudioFeedback;
        midiItem = Item("MIDI Input", null, Keys.None, "not yet");
        midiItem.Enabled = false;

        optionsMenu = new ToolStripMenuItem("Options (F9)");
        optionsMenu.DropDownItems.AddRange(new ToolStripItem[]
        {
            percOnItem,
            percOffItem,
            percSopItem,
            new ToolStripSeparator(),
            feedbackItem,
            new ToolStripSeparator(),
            midiItem,
            new ToolStripSeparator(),
            Item("Pitch Bend Range...", delegate { PromptPitchBend(); }),
            Item("Master Volume...", delegate { PromptVolume(); }),
            new ToolStripSeparator(),
            Item("Preferences...", delegate { ShowPreferences(); }, Keys.None, "Ctrl+,"),
        });

        // ---------------------------------------------------------------- Instrument Maker: F6 Option (원본 구성)
        additiveItem = Item("Additive Synthesis", delegate { instrument.Additive = !instrument.Additive; SyncMenus(); });
        instMidiItem = Item("MIDI Input", null, Keys.None, "not yet");
        instMidiItem.Enabled = false;
        instOptionMenu = new ToolStripMenuItem("Option (F6)");
        instOptionMenu.DropDownItems.Add(Item("Transpose Keyboard Up", delegate { instrument.TransposeKeyboard(1); }, Keys.None, "PgUp"));
        instOptionMenu.DropDownItems.Add(Item("Transpose Keyboard Down", delegate { instrument.TransposeKeyboard(-1); }, Keys.None, "PgDn"));
        instOptionMenu.DropDownItems.Add(new ToolStripSeparator());
        instOptionMenu.DropDownItems.Add(additiveItem);
        instOptionMenu.DropDownItems.Add(new ToolStripSeparator());
        string[] modes = { "Melodic Mode", "Bass Drum Mode", "Snare Drum Mode", "Tom Mode", "Cymbal Mode", "Hi-hat Mode" };
        int[] modeVoice = { 0, 6, 7, 8, 9, 10 };
        for (int i = 0; i < modes.Length; i++)
        {
            int voice = modeVoice[i];
            var it = Item(modes[i], null);
            it.Tag = voice;
            it.Click += delegate { SetPreviewVoice(voice); };
            previewItems.Add(it);
            instOptionMenu.DropDownItems.Add(it);
        }
        instOptionMenu.DropDownItems.Add(new ToolStripSeparator());
        instOptionMenu.DropDownItems.Add(instMidiItem);
        instOptionMenu.DropDownItems.Add(new ToolStripSeparator());
        instOptionMenu.DropDownItems.Add(Item("Master Volume...", delegate { PromptVolume(); }));

        // ---------------------------------------------------------------- v4.0: 페이지 F7 / F8 · Sound · Export · View · Tools · Help (MainForm.Menus.cs)
        BuildPageMenus();
        BuildSoundMenu();
        BuildExportMenu();
        BuildViewMenu();
        BuildToolsMenu();
        BuildHelpMenu();

        menu.Items.AddRange(new ToolStripItem[] { fileMenu, editMenu, instOptionMenu, playMenu, displayMenu, optionsMenu, pagePlayMenu, pageDisplayMenu, soundMenu, exportMenu, viewMenu, toolsMenu, helpMenu });
        menu.MenuActivate += delegate { SyncMenus(); };
    }

    // ---------------------------------------------------------------- 원본 메뉴 동작

    private double? AskNumber(string title, string label, double current, double min, double max)
    {
        string v = Prompt.Show(this, title, label + " (" + min.ToString(Inv) + " ~ " + max.ToString(Inv) + "):", current.ToString("0.###", Inv));
        double d;
        if (v == null || !double.TryParse(v, System.Globalization.NumberStyles.Float, Inv, out d)) return null;
        if (d < min || d > max) { MessageBox.Show(this, "범위를 벗어난 값입니다.", title); return null; }
        return d;
    }

    /// <summary>Display → Tempo / Instrument / Volume / Pitch: 위쪽 행을 그 트랙으로 바꾸고, 넣을 값을 정한다.</summary>
    private void ChooseBand(BandTrack band)
    {
        composer.Band = band;
        double? d;
        switch (band)
        {
            case BandTrack.Tempo:
                d = AskNumber("Tempo", "Tempo multiplier to insert", composer.TempoValue, 0.01, 10.0);
                if (d.HasValue) composer.TempoValue = d.Value;
                break;
            case BandTrack.Volume:
                d = AskNumber("Volume", "Volume to insert", composer.VolumeValue, 0.0, 1.0);
                if (d.HasValue) composer.VolumeValue = d.Value;
                break;
            case BandTrack.Pitch:
                d = AskNumber("Pitch", "Pitch to insert (1.0 = accurate)", composer.PitchValue, 0.0, 2.0);
                if (d.HasValue) composer.PitchValue = d.Value;
                break;
            case BandTrack.Pan:
            {
                string v = Prompt.Show(this, "Pan", "Pan to insert: L (left), C (center), R (right) — SOP only", PanEvent.Label(composer.PanValue));
                if (v == null) break;
                v = v.Trim().ToUpperInvariant();
                if (v.StartsWith("L")) composer.PanValue = PanEvent.Left;
                else if (v.StartsWith("R")) composer.PanValue = PanEvent.Right;
                else if (v.StartsWith("C")) composer.PanValue = PanEvent.Center;
                break;
            }
        }
        SyncMenus();
    }

    private void PromptBasicTempo()
    {
        var d = AskNumber("Basic tempo", "Beats per minute", ws.Song.BasicTempo, 1, 1000);
        if (!d.HasValue) return;
        ws.PushUndo();
        ws.Song.BasicTempo = (float)d.Value;
        ws.SongDirty = true;
        SyncMenus();
        UpdateStatus();
    }

    private void PromptTicksPerBeat()
    {
        var d = AskNumber("Ticks per beat", "Ticks per beat", ws.Song.TickBeat, 1, 240);
        if (!d.HasValue) return;
        ws.PushUndo();
        ws.Song.TickBeat = (int)Math.Round(d.Value);
        ws.SongDirty = true;
        composer.BindSong();
        SyncMenus();
        UpdateStatus();
    }

    private void PromptBeatsPerMeasure()
    {
        var d = AskNumber("Beats per measure", "Beats per measure", ws.Song.BeatsPerMeasure, 1, 32);
        if (!d.HasValue) return;
        ws.PushUndo();
        ws.Song.BeatsPerMeasure = (int)Math.Round(d.Value);
        ws.SongDirty = true;
        composer.BindSong();
        SyncMenus();
        UpdateStatus();
    }

    /// <summary>File → Revert: 저장된 파일 내용으로 되돌린다.</summary>
    private void RevertSong()
    {
        string path = ws.Song.FilePath;
        if (string.IsNullOrEmpty(path) || !ZipPath.FileExists(path)) return;
        if (ws.SongDirty && MessageBox.Show(this, "저장하지 않은 변경 내용을 버리고 파일에서 다시 읽을까요?", "Revert",
                MessageBoxButtons.OKCancel, MessageBoxIcon.Question) != DialogResult.OK) return;
        if (SopFormat.IsSop(path) && !ConfirmDiscardBank()) return;   // SOP는 곡 안 악기로 작업 뱅크도 다시 읽는다
        try { StopPlayback(); ws.OpenSong(path); LogSong("되돌리기"); }
        catch (Exception ex) { Fail("곡을 다시 읽을 수 없습니다.", ex); }
    }

    private void BuildStatus()
    {
        statusMain.Spring = true;
        statusMain.TextAlign = ContentAlignment.MiddleLeft;
        linkCfg.Text = "FMOPLTool.cfg";
        linkCfg.IsLink = true;
        linkCfg.ToolTipText = AppSettings.FilePath;
        linkCfg.Click += delegate { OpenInExplorer(AppSettings.FilePath, true); };
        linkFolder.Text = "실행 폴더";
        linkFolder.IsLink = true;
        linkFolder.ToolTipText = AppSettings.BaseDirectory;
        linkFolder.Click += delegate { OpenInExplorer(AppSettings.BaseDirectory, false); };
        status.Items.AddRange(new ToolStripItem[] { statusMain, statusSong, statusBank, linkCfg, linkFolder });
    }

    private void ComposerOnly(Action a) { if (composerMode) a(); }

    private void SyncMenus()
    {
        var song = ws.Song;
        percOnItem.Checked = !song.IsSop && !song.IsMelodic;
        percOffItem.Checked = !song.IsSop && song.IsMelodic;
        percSopItem.Checked = song.IsSop;
        percSopItem.Text = song.IsSop && song.IsMelodic ? "SOP (without percussion)" : "With Percussion (SOP)";
        foreach (var it in snapItems) it.Checked = (int)it.Tag == composer.LengthIndex;
        foreach (var it in gridItems) it.Checked = (int)it.Tag == composer.GridSize;
        foreach (var it in bandItems) it.Checked = (BandTrack)it.Tag == composer.Band;
        bandItems[0].ShortcutKeyDisplayString = composer.TempoValue.ToString("0.00", Inv);
        bandItems[2].ShortcutKeyDisplayString = composer.VolumeValue.ToString("0.00", Inv);
        bandItems[3].ShortcutKeyDisplayString = composer.PitchValue.ToString("0.00", Inv);
        bandItems[4].ShortcutKeyDisplayString = PanEvent.Label(composer.PanValue);
        bandItems[4].Enabled = song.IsSop;
        int cv = Math.Min(composer.Roll.CurrentVoice, Song.TotalVoices - 1);
        bandItems[1].ShortcutKeyDisplayString = "default " + Workspace.DefaultInstrumentFor(cv, song.IsMelodic);
        basicTempoItem.ShortcutKeyDisplayString = song.BasicTempo.ToString("0.0", Inv);
        ticksBeatItem.ShortcutKeyDisplayString = song.TickBeat.ToString();
        beatsMeasureItem.ShortcutKeyDisplayString = song.BeatsPerMeasure.ToString();
        revertItem.Enabled = !string.IsNullOrEmpty(song.FilePath);
        editModeItem.Checked = composer.Tool == RollTool.Select;
        showAllItem.Checked = composer.ShowAllVoices;
        editMenu.Visible = playMenu.Visible = displayMenu.Visible = composerMode;
        optionsMenu.Visible = composerMode;
        instOptionMenu.Visible = instrumentMode;
        // v4.0: Composer 밖 페이지의 F7 Playback · F8 Display (Jukebox · Hoot · Note · Orgel Note · Transcribe · Tracker)
        pagePlayMenu.Visible = !composerMode && HasPagePlayMenu;
        pageDisplayMenu.Visible = !composerMode && HasPageDisplayMenu;
        SyncPlayButtons();
        foreach (var it in previewItems) it.Checked = (int)it.Tag == instrument.PreviewVoice;
        additiveItem.Checked = instrument.Additive;
        additiveItem.Enabled = instrument.AdditiveAvailable;
    }

    // ================================================================ 모드 / 상태

    private void UpdateStatus()
    {
        var s = ws.Song;
        string songName = (s.FilePath != null ? Path.GetFileName(s.FilePath) : s.Title) + (ws.SongDirty ? " *" : "");
        string bankName = (string.IsNullOrEmpty(ws.Bank.FilePath) ? "(new bank)" : Path.GetFileName(ws.Bank.FilePath)) + (ws.BankDirty ? " *" : "");
        statusSong.Text = songName + "  " + s.BasicTempo + " BPM  " + (s.IsSop ? (s.IsMelodic ? "SOP 20" : "SOP rhythm 20") : s.IsMelodic ? "9 voices" : "rhythm 11");
        statusBank.Text = "Bank: " + bankName + " (" + ws.Bank.UsedCount + ")";
        if (tbBankInfo != null) tbBankInfo.Text = bankName + "\n악기 " + ws.Bank.UsedCount + "개";   // 두 줄: 뱅크 파일 / 악기 수
        if (composerMode)
        {
            int c = composer.Roll.CursorTick;
            int m = c / Math.Max(1, s.MeasureTicks) + 1;
            int b = (c % Math.Max(1, s.MeasureTicks)) / Math.Max(1, s.TickBeat) + 1;
            int t = c % Math.Max(1, s.TickBeat);
            statusSong.Text += "   cursor " + m + ":" + b + ":" + t;
            Text = AppTitle + " - Composer - " + songName;
        }
        else if (instrumentMode)
        {
            Text = AppTitle + " - Instrument Maker - " + bankName + (instrument.Current != null ? " [" + instrument.Current.Name + "]" : "");
        }
        else Text = AppTitle + " - " + (page == AppPage.Orgel ? "Orgel Note" : page == AppPage.Hoot ? "Jukebox (hoot)" : page.ToString());
        composer.RefreshLabels();
    }

    /// <summary>Instrument Maker Option → ... Mode: 악기 모드(시음 보이스)를 바꾸고 악기에 기록한다.</summary>
    private void SetPreviewVoice(int voice)
    {
        instrument.SetMode(voice);
        SyncMenus();
    }

    private void PromptPitchBend()
    {
        string v = Prompt.Show(this, "Pitch bend range", "Semitones for pitch 0.0 / 2.0 (default 1):", ws.Audio.Mapping.PitchBendSemitones.ToString(System.Globalization.CultureInfo.InvariantCulture));
        double d;
        if (v != null && double.TryParse(v, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out d) && d >= 0 && d <= 24)
            ws.Audio.Mapping.PitchBendSemitones = d;
    }

    private void PromptVolume()
    {
        string v = Prompt.Show(this, "Master volume", "0 ~ 200 (%):", ((int)Math.Round(ws.Audio.MasterVolume * 100)).ToString());
        double d;
        if (v != null && double.TryParse(v, out d) && d >= 0 && d <= 200) ws.Audio.MasterVolume = d / 100.0;
    }

    // ================================================================ 오디오 / 재생

    private bool TryOpenAudio()
    {
        if (ws.Audio.IsDeviceOpen) return true;
        try { ws.Audio.OpenDevice(); return true; }
        catch (Exception ex) { statusMain.Text = "오디오 장치를 열 수 없습니다: " + ex.Message; AppLog.Error("오디오", "오디오 장치를 열 수 없습니다", ex); return false; }
    }

    /// <summary>툴바 재생 · 현재 위치부터 재생: 지금 페이지에.</summary>
    private void PagePlay(bool fromCursor)
    {
        if (composerMode) { PlayFrom(fromCursor ? composer.Roll.CursorTick : 0); return; }
        var p = PageControl(page) as IPlaybackPage;
        if (p == null || !p.CanPlay) return;
        if (fromCursor) p.PlayFromCursor(); else p.PlayFromStart();
        SyncPlayButtons();
    }

    private void PageStop()
    {
        if (composerMode) { StopPlayback(); return; }
        var p = PageControl(page) as IPlaybackPage;
        if (p != null) p.StopPlay();
        SyncPlayButtons();
    }

    /// <summary>공통 재생 버튼 켜기/끄기: Composer · 재생할 것이 있는 Note / Orgel Note / Transcribe만. Jukebox · Tracker는 자기 버튼.</summary>
    private void SyncPlayButtons()
    {
        if (tbPlay == null) return;
        var p = PageControl(page) as IPlaybackPage;
        bool can = composerMode || (p != null && p.CanPlay);
        bool playing = composerMode ? ws.Audio.IsPlaying : p != null && p.IsPlaying;
        if (tbPlay.Enabled != can) tbPlay.Enabled = tbPlayCursor.Enabled = can;
        if (tbStop.Enabled != (can && playing)) tbStop.Enabled = can && playing;
    }

    private void TogglePlay()
    {
        if (!composerMode) return;
        if (ws.Audio.IsPlaying) StopPlayback(); else PlayFrom(composer.Roll.CursorTick);
    }

    private void PlayFrom(int tick, int onlyVoice = -1)
    {
        if (!composerMode || !TryOpenAudio()) return;
        ws.Audio.Stop();
        int ls = -1, le = -1;
        if (loopItem.Checked) { ls = 0; le = Math.Max(1, ws.Song.LengthTicks); }
        if (ws.Song.IsSop)
        {
            // SOP 모드: 곡 + 뱅크 → SOP로 바꿔 OPL3로 재생 (Jukebox와 같은 재생기). 보이스 하나만 = 나머지 끄기
            SopSong sop;
            try { sop = ws.BuildSop(); }
            catch (Exception ex) { Fail("SOP로 재생할 수 없습니다.", ex); return; }
            var opts = new PlaybackOptions();
            if (onlyVoice >= 0) for (int v = 0; v < PlaybackOptions.Voices; v++) opts.VoiceMute[v] = v != onlyVoice;
            sopLoop = loopItem.Checked;
            sopOnlyVoice = onlyVoice;
            ws.Audio.PlaySop(sop, tick, opts);
            return;
        }
        ws.Audio.Play(ws.Song, ws.Bank, tick, ls, le, onlyVoice);
    }

    /// <summary>SOP 재생기에는 되풀이가 없어 끝나면 처음부터 다시 튼다 (Loop Playback).</summary>
    private bool sopLoop;
    private int sopOnlyVoice = -1;

    private void StopPlayback()
    {
        sopLoop = false;
        ws.Audio.Stop();
        composer.UpdatePlayback(-1, false);
        wasPlaying = false;
    }

    private void OnTimer(object sender, EventArgs e)
    {
        SyncPlayButtons();
        if (!composerMode) return;
        bool playing = ws.Audio.IsPlaying;
        if (!playing && wasPlaying && sopLoop && ws.Song.IsSop) { PlayFrom(0, sopOnlyVoice); playing = ws.Audio.IsPlaying; }
        if (playing || wasPlaying) composer.UpdatePlayback(ws.Audio.PositionTick, playing);
        wasPlaying = playing;
    }

    // ================================================================ 키 처리

    private Control FocusedControl()
    {
        Control c = this;
        while (true)
        {
            var cc = c as ContainerControl;
            if (cc == null || cc.ActiveControl == null) return c;
            c = cc.ActiveControl;
        }
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (keyData == Keys.F11) { ToggleList(); return true; }   // 왼쪽 목록 열기 / 닫기
        bool inBrowser = browser.ContainsFocus;
        bool typing = FocusedControl() is TextBoxBase;   // 찾기 칸 등: 글자 · 공백 · 화살표는 칸이 쓴다
        bool text = typing || inBrowser;   // 왼쪽 파일 목록: 화살표 · Enter는 목록이 쓴다
        if (inBrowser && !typing && page == AppPage.Jukebox && jukebox.HandleKey(keyData)) return true;
        if (page == AppPage.Hoot && hootBrowser.ListFocused && hootJukebox.HandleKey(keyData)) return true;   // hoot 트리에서도 Space · Esc · ← → …
        switch (keyData)
        {
            case Keys.F5: fileMenu.ShowDropDown(); return true;
            case Keys.F6:
                if (composerMode) editMenu.ShowDropDown(); else if (instrumentMode) instOptionMenu.ShowDropDown();
                return true;
            case Keys.F7:
                if (composerMode) { playMenu.ShowDropDown(); return true; }
                if (page != AppPage.Tracker && pagePlayMenu.Visible) { pagePlayMenu.ShowDropDown(); return true; }   // Tracker는 F5~F8이 원래 재생 키
                break;
            case Keys.F8:
                if (composerMode) { displayMenu.ShowDropDown(); return true; }
                if (page != AppPage.Tracker && pageDisplayMenu.Visible) { pageDisplayMenu.ShowDropDown(); return true; }
                break;
            case Keys.F9: if (composerMode) { optionsMenu.ShowDropDown(); return true; } break;
            case Keys.F10: helpMenu.ShowDropDown(); return true;
            case Keys.F1: if (instrumentMode) { instrument.FocusColumn(true); return true; } break;
            case Keys.F2: if (instrumentMode) { instrument.FocusColumn(false); return true; } break;
            case Keys.F3: if (instrumentMode) { instrument.ShowPair(false); return true; } break;   // 4-op: 오퍼레이터 1·2
            case Keys.F4: if (instrumentMode) { instrument.ShowPair(true); return true; } break;    // 4-op: 오퍼레이터 3·4
            case Keys.Control | Keys.D1: GoPage(AppPage.Jukebox); return true;
            case Keys.Control | Keys.D2: ShowPage(AppPage.Composer); return true;
            case Keys.Control | Keys.D3: ShowPage(AppPage.Instrument); return true;
            case Keys.Control | Keys.D4: ShowPage(AppPage.Note); return true;
            case Keys.Control | Keys.D5: ShowPage(AppPage.Orgel); return true;
            case Keys.Control | Keys.D6: ShowPage(AppPage.Tracker); return true;
            case Keys.Control | Keys.D7: ShowPage(AppPage.Organizer); return true;
            case Keys.Control | Keys.D8: ShowPage(AppPage.Transcribe); return true;
            case Keys.Control | Keys.D9: ShowPage(AppPage.Hoot); return true;   // Jukebox의 hoot (XML) 탭
            case Keys.Control | Keys.D0: ShowPage(AppPage.Piano); return true;
            case Keys.Space: if (composerMode && !text) { TogglePlay(); return true; } break;
            case Keys.Shift | Keys.Space:
                if (composerMode && !text)
                {
                    if (ws.Audio.IsPlaying) StopPlayback();
                    else PlayFrom(composer.Roll.CursorTick, composer.ShowAllVoices ? -1 : composer.Roll.CurrentVoice);
                    return true;
                }
                break;
            case Keys.Home: if (composerMode && !text) { PlayFrom(0); return true; } break;
            case Keys.Escape: if (composerMode && ws.Audio.IsPlaying) { StopPlayback(); return true; } break;   // 재생 중이 아니면 아래에서 선택 해제
        }
        // Composer 키보드 조작: 화살표/Tab/Enter 등은 포커스된 버튼·스크롤바가 먼저 가져가지 않도록 여기서 처리
        if (composerMode && !text && !menu.IsDropDownOpen() && composer.HandleKeyDown(keyData)) return true;
        return base.ProcessCmdKey(ref msg, keyData);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        // Piano: 피아노 키는 콤보 · 버튼 · 막대에 초점이 있어도 건반으로 (자동 반복은 PianoSession이 거른다)
        if (page == AppPage.Piano && !(FocusedControl() is TextBoxBase) && !menu.IsDropDownOpen() && pianoView.HandleKeyDown(e))
        {
            e.Handled = true;
            e.SuppressKeyPress = true;
            return;
        }
        if (instrumentMode && !instrument.IsEditingText && !e.Control && !e.Alt && instrument.HandleKeyDown(e.KeyCode))
        {
            e.Handled = true;
            e.SuppressKeyPress = true;
        }
    }

    protected override void OnKeyUp(KeyEventArgs e)
    {
        base.OnKeyUp(e);
        if (page == AppPage.Piano && pianoView.HandleKeyUp(e)) { e.Handled = true; return; }
        if (instrumentMode && instrument.HandleKeyUp(e.KeyCode)) e.Handled = true;
        if (composerMode && composer.HandleKeyUp(e.KeyCode)) e.Handled = true;
    }

    // ================================================================ 파일

    private bool ConfirmDiscardSong()
    {
        if (!ws.SongDirty) return true;
        var r = MessageBox.Show(this, "곡의 변경 내용을 저장할까요?", "AdLib Composer", MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question);
        if (r == DialogResult.Cancel) return false;
        if (r == DialogResult.Yes) return SaveSong(false);
        return true;
    }

    private bool ConfirmDiscardBank()
    {
        if (!ws.BankDirty) return true;
        var r = MessageBox.Show(this, "악기 뱅크의 변경 내용을 저장할까요?", "AdLib Composer", MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question);
        if (r == DialogResult.Cancel) return false;
        if (r == DialogResult.Yes) return SaveBank(false);
        return true;
    }

    private void OnClosing(object sender, FormClosingEventArgs e)
    {
        if (!ConfirmDiscardSong() || !ConfirmDiscardBank() || !trackerView.ConfirmDiscard()) e.Cancel = true;
    }

    private void Fail(string what, Exception ex)
    {
        AppLog.Error("오류", what.TrimEnd('.'), ex);
        MessageBox.Show(this, what + "\n\n" + ex.Message, "AdLib Composer", MessageBoxButtons.OK, MessageBoxIcon.Error);
    }

    private void NewSong()
    {
        if (!ConfirmDiscardSong()) return;
        StopPlayback();
        ws.NewSong();
        LogSong("새 곡");
    }

    /// <summary>
    /// 왼쪽 공용 파일 목록에서 고른 파일. 곡 파일은 모두 Jukebox를 거친다:
    /// Jukebox 페이지면 재생, Composer · Note · Orgel Note(ROL · IMS · SOP)나 Tracker(S3M · STM · MOD · NST)면 Jukebox에 재생 없이 올리고 그 페이지가 불러온다,
    /// 다른 페이지면 Jukebox로 가서 재생. MP3 · WAV …(Jukebox가 재생하지 않음) = Transcribe.
    /// </summary>
    private void OpenFromBrowser(string path) { OpenFromBrowser(path, false); }

    /// <param name="single">끌어다 놓은 파일: Jukebox 다음 곡 목록 = 그 곡만 (왼쪽 목록의 폴더가 아니라).</param>
    private void OpenFromBrowser(string path, bool single)
    {
        if (string.IsNullOrEmpty(path) || !ZipPath.FileExists(ChipSongs.FilePart(path))) return;   // "파일::n" = 파일 안 n번 곡
        var kind = FileBrowser.KindOf(path);
        AddRecent(path);   // File → Open Recent
        if (kind == MusicFileKind.Audio)
        {
            ShowPage(AppPage.Transcribe);
            transcribe.Open(path);
            browser.MarkCurrent(path);
            return;
        }
        if (!JukeboxView.CanPlay(path)) return;
        if (page != AppPage.Jukebox && PullsFromJukebox(page, kind, path))
        {
            jukebox.Cue(path);
            player = jukebox;   // 왼쪽 폴더 목록에서 고른 곡 = Jukebox 곡
            PullFromJukebox(page);
            var p = PageControl(page) as IShellPage;
            if (p != null && page != AppPage.Tracker) p.OnShown();   // Note / Orgel: 새 곡으로 다시 그리기
            return;
        }
        ShowPage(AppPage.Jukebox);
        if (single) jukebox.PlayFiles(new List<string> { path }); else jukebox.Play(path);
    }

    /// <summary>
    /// 이 페이지가 Jukebox의 이 곡을 불러오는가: ROL · IMS · MUS · SOP · 칩 곡 → Composer · Note · Orgel Note, S3M · STM · MOD · NST → Tracker.
    /// v4.0: 판정은 <see cref="AdlibComposer.Player.FileCapabilities.CanSendTo"/> 하나 (메뉴 · 오른쪽 클릭 메뉴와 같다 — hoot MIDI 항목 · XM · IT는 재생만).
    /// </summary>
    private static bool PullsFromJukebox(AppPage target, MusicFileKind kind, string path)
    {
        if (target == AppPage.Jukebox || target == AppPage.Transcribe) return false;
        var t = TargetOf(target);
        return t.HasValue && path != null && AdlibComposer.Player.FileCapabilities.CanSendTo(path, t.Value);
    }

    /// <summary>마지막으로 불러온 Jukebox 곡 (작업 곡 / 트래커 곡): 같은 곡을 페이지를 오갈 때마다 다시 읽지 않도록.</summary>
    private string pulledSong, pulledTracker;

    /// <summary>
    /// Composer · Note · Orgel Note · Tracker로 갈 때: Jukebox에 올린 곡이 새로 바뀌었으면 그 곡을 작업 곡(트래커 곡)으로 불러온다.
    /// 저장하지 않은 변경이 있으면 먼저 묻는다. Jukebox 곡이 이 페이지가 열지 못하는 형식이면 지금 곡 그대로.
    /// </summary>
    private void PullFromJukebox(AppPage target)
    {
        string path = player.CurrentPath;
        if (path == null) return;
        var kind = FileBrowser.KindOf(path);
        if (!PullsFromJukebox(target, kind, path)) return;
        if (kind == MusicFileKind.Tracker)
        {
            if (SamePath(path, pulledTracker)) return;
            pulledTracker = path;
            if (trackerView.ConfirmDiscard()) trackerView.Open(path);
            return;
        }
        if (SamePath(path, pulledSong)) return;
        pulledSong = path;
        if (kind == MusicFileKind.Vgm) { PullChipSong(path); return; }
        if (kind == MusicFileKind.Midi) { PullMidiSong(path); return; }   // v4.0.1: MIDI → 노트
        if (SamePath(path, ws.Song.FilePath)) return;
        OpenSongPath(path);
    }

    /// <summary>
    /// Jukebox의 칩 기록 곡(VGM · NSF · KSS · HES · GBS · S98 · SPC · hoot …)을 노트로 바꿔 새 작업 곡으로 (저장 안 한 새 곡, 저장 = ROL / SOP).
    /// 음높이가 있는 채널만, 채널 하나 = 보이스 하나 (9개 넘으면 SOP 20보이스). 템포는 120 BPM 고정.
    /// </summary>
    private void PullChipSong(string path)
    {
        var v = player.CurrentVgm;
        if (v == null)
        {
            AppLog.Warn("곡", "Jukebox 곡을 노트로 바꾸지 못했습니다: " + Path.GetFileName(ChipSongs.FilePart(path)) + " (칩 기록 곡이 아님 — MIDI로 내는 hoot 항목 등)");
            return;
        }
        if (!ConfirmDiscardSong()) return;
        VgmToSong.Result r;
        bool cancelled;
        var sw = System.Diagnostics.Stopwatch.StartNew();
        try
        {
            // 곡을 끝까지 돌려야 해서 길거나 기종 흉내(hoot · SPC) 곡은 몇 초 넘게 걸린다: 진행 막대 + 취소 (0.3초 안에 끝나면 창 없음)
            r = ProgressForm.Run(this, "칩 곡 → 노트", Path.GetFileName(path) + " — 곡을 돌리며 노트로 바꾸는 중…",
                (report, stop) => VgmToSong.Convert(v, Workspace.CreateEmptySong, VgmToSong.MaxSeconds, 48, 120, report, stop), out cancelled);
        }
        catch (Exception ex) { Fail("칩 곡을 노트로 바꿀 수 없습니다.", ex); return; }
        if (cancelled || r == null)
        {
            pulledSong = null;   // 다시 이 페이지로 오면 다시 바꾼다
            AppLog.Info("곡", "칩 곡 → 노트 취소: " + Path.GetFileName(path));
            statusMain.Text = "칩 곡을 노트로 바꾸기를 취소했습니다 (지금 곡 그대로)";
            return;
        }
        string title = v.Title;
        if (string.IsNullOrWhiteSpace(title)) title = Path.GetFileNameWithoutExtension(ChipSongs.FilePart(path));
        foreach (char c in Path.GetInvalidFileNameChars()) title = title.Replace(c, '_');   // 저장할 때 파일 이름 기본값
        r.Song.Title = title.Trim();
        r.Song.FilePath = null;
        StopPlayback();
        ws.ReplaceSong(r.Song);
        ws.SongDirty = false;   // 고치기 전에는 다른 곡으로 바꿀 때 묻지 않는다 (Jukebox 곡에서 언제든 다시 바꿀 수 있음)
        UpdateStatus();
        string detail = "채널 " + string.Join(" ", r.Used) + (r.ChannelsWithNotes > r.Used.Count ? " (노트가 있는 채널 " + r.ChannelsWithNotes + "개 중 많은 것)" : "")
            + " · " + r.Seconds.ToString("0") + "초까지 · 120 BPM 고정 · 음색 · 세기는 옮기지 않음 · " + sw.ElapsedMilliseconds + "ms";
        AppLog.Info("곡", "Jukebox 칩 곡 → 노트: " + Path.GetFileName(path) + " — " + (r.Song.IsSop ? "SOP " : "멜로딕 ") + r.Used.Count + "보이스, 노트 " + r.Notes + "개", detail);
        statusMain.Text = "칩 곡을 노트로 바꿨습니다 (" + r.Used.Count + "보이스, 노트 " + r.Notes + "개) — 저장하면 ROL / SOP";
    }

    /// <summary>
    /// Jukebox의 MIDI 곡 (.mid · .wrk · .xmi · .mdi)을 노트로 바꿔 새 작업 곡으로 (v4.0.1, 저장 안 한 새 곡, 저장 = ROL / SOP).
    /// 화음은 보이스로 나누고 (9보이스 넘으면 SOP 20), 드럼 채널은 리듬 모드 BD · SD · TOM · CY · HH, 악기 = 작업 뱅크에서 GM 이름이 비슷한 것.
    /// </summary>
    private void PullMidiSong(string path)
    {
        if (!ConfirmDiscardSong()) return;
        MidiToSong.Result r;
        var sw = System.Diagnostics.Stopwatch.StartNew();
        try
        {
            var m = MidiFiles.Load(path);
            var gm = GmBank.FromBank(ws.Bank);   // GM 번호 → 작업 뱅크 악기 이름 (곡을 열어도 뱅크는 바꾸지 않는다)
            r = MidiToSong.Convert(m, Workspace.CreateEmptySong, p => gm.Melodic[p & 127]?.Name, Workspace.DefaultInstrumentFor);
        }
        catch (Exception ex) { Fail("MIDI 곡을 노트로 바꿀 수 없습니다.", ex); return; }
        // 제목 = 파일 이름 (MIDI 안 제목은 첫 트랙 이름인 경우가 많다: "Bass" 등), XMI 둘째 곡부터 " #n"
        string title = Path.GetFileNameWithoutExtension(MidiFiles.FilePart(path, out int seq)) + (seq > 0 ? " #" + (seq + 1) : "");
        foreach (char c in Path.GetInvalidFileNameChars()) title = title.Replace(c, '_');   // 저장할 때 파일 이름 기본값
        r.Song.Title = title.Trim();
        r.Song.FilePath = null;
        StopPlayback();
        ws.ReplaceSong(r.Song);
        ws.SongDirty = false;   // 고치기 전에는 다른 곡으로 바꿀 때 묻지 않는다 (Jukebox 곡에서 언제든 다시 바꿀 수 있음)
        UpdateStatus();
        int voices = r.Used.Count + (r.HasDrums ? 5 : 0);
        string mode = (r.Song.IsSop ? "SOP " : "ROL ") + (r.Song.IsMelodic ? "멜로딕" : "리듬");
        var lost = new List<string>();
        if (r.DroppedNotes > 0) lost.Add("보이스가 모자라 버린 음 " + r.DroppedNotes + "개 (줄 " + r.Lanes + "개 중 " + r.Used.Count + "개)");
        if (r.DroppedDrums > 0) lost.Add("리듬 5종에 없는 드럼 " + r.DroppedDrums + "개");
        string detail = string.Join(" / ", r.Used) + (r.HasDrums ? " / 드럼 → BD SD TOM CY HH" : "")
            + " · " + r.Song.BasicTempo.ToString("0.#") + " BPM" + (r.Song.TempoEvents.Count > 0 ? " (템포 바뀜 " + (r.Song.TempoEvents.Count - 1) + "번)" : "")
            + (lost.Count > 0 ? " · " + string.Join(", ", lost) : "") + " · " + sw.ElapsedMilliseconds + "ms";
        AppLog.Info("곡", "Jukebox MIDI → 노트: " + Path.GetFileName(MidiFiles.FilePart(path, out _)) + " — " + mode + " " + voices + "보이스, 노트 " + r.Notes + "개", detail);
        if (lost.Count > 0) AppLog.Warn("곡", "MIDI → 노트에서 빠진 것: " + string.Join(", ", lost));
        statusMain.Text = "MIDI를 노트로 바꿨습니다 (" + mode + " " + voices + "보이스, 노트 " + r.Notes + "개" + (r.DroppedNotes + r.DroppedDrums > 0 ? ", 빠진 음 " + (r.DroppedNotes + r.DroppedDrums) + "개" : "") + ") — 저장하면 ROL / SOP";
    }

    private static bool SamePath(string a, string b) { return a != null && b != null && string.Equals(a, b, StringComparison.OrdinalIgnoreCase); }

    /// <summary>공용 파일 목록에서: 저장할지 묻고 작업 곡으로 연다. 뱅크에 없는 악기는 페이지를 바꾼 뒤 알린다.</summary>
    private bool OpenSongPath(string path)
    {
        if (!ConfirmDiscardSong() || !LoadSongFile(path)) return false;
        BeginInvoke((Action)WarnMissingInstruments);
        return true;
    }

    /// <summary>곡 파일을 작업 곡으로 연다 (SOP는 곡 안 악기로 작업 뱅크를 바꾸므로 뱅크도 묻는다).</summary>
    private bool LoadSongFile(string path)
    {
        bool sop = SopFormat.IsSop(path);
        if (sop && !ConfirmDiscardBank()) return false;
        try
        {
            StopPlayback();
            ws.OpenSong(path);
            LogSong("열기");
            if (sop) LogBank("SOP 곡 안 악기");
            if (ws.Bank.UsedCount <= 1) OfferBankFor(path);
            return true;
        }
        catch (Exception ex) { Fail("곡을 열 수 없습니다.", ex); return false; }
    }

    private void WarnMissingInstruments()
    {
        var missing = ws.MissingInstruments();
        if (missing.Count == 0) return;
        AppLog.Warn("곡", "뱅크에 없는 악기 " + missing.Count + "개 (기본 악기로 재생): " + string.Join(", ", missing.ToArray()));
        MessageBox.Show(this, "뱅크에 없는 악기가 " + missing.Count + "개 있습니다 (기본 악기로 재생됩니다):\n" +
            string.Join(", ", missing.GetRange(0, Math.Min(8, missing.Count)).ToArray()), "Missing instruments");
    }

    /// <summary>곡과 같은 폴더의 BNK 중 곡이 쓰는 악기를 가장 많이 가진 뱅크를 불러올지 묻는다.</summary>
    private void OfferBankFor(string songPath)
    {
        var needed = ws.MissingInstruments();
        if (needed.Count == 0) return;
        string dir = Path.GetDirectoryName(songPath);
        string bestPath = null; int best = 0;
        foreach (string file in ZipPath.GetFiles(dir, ".bnk"))
        {
            try
            {
                InstrumentBank b;
                using (var fs = ZipPath.OpenRead(file)) b = ws.Formats.FindBank(file).Read(fs);
                int hit = 0;
                foreach (string n in needed) if (b.Find(n) != null) hit++;
                if (hit > best) { best = hit; bestPath = file; }
            }
            catch { }
        }
        if (bestPath == null) return;
        var r = MessageBox.Show(this, "같은 폴더의 '" + Path.GetFileName(bestPath) + "'에 이 곡의 악기 " + best + "개가 있습니다. 불러올까요?",
            "Instrument bank", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
        if (r == DialogResult.Yes && ConfirmDiscardBank()) { ws.OpenBank(bestPath); LogBank("곡 폴더의 뱅크"); }
    }

    private bool SaveSong(bool saveAs)
    {
        string path = ws.Song.FilePath;
        // zip 안 곡(임시 폴더에 푼 것)은 그 자리에 저장하면 zip에 남지 않는다: 다른 이름으로 묻는다
        if (saveAs || string.IsNullOrEmpty(path) || ZipFolder.IsCachePath(path))
        {
            var writable = new List<IFileFormat>();
            foreach (var f in ws.Formats.Songs) if (f.CanWrite) writable.Add(f);
            writable.Add(SopFormat.FileInfo);
            // 지금 곡의 형식(ROL/IMS/SOP)을 기본 선택하고, 그 형식의 폴더에서 시작한다. SOP 모드 곡은 SOP만
            string ext = string.IsNullOrEmpty(path) ? ".rol" : Path.GetExtension(path).ToLowerInvariant();
            if (ws.Song.IsSop) { ext = ".sop"; writable.RemoveAll(f => f != SopFormat.FileInfo); }
            int filterIndex = Math.Max(0, writable.FindIndex(f => Array.IndexOf(f.Extensions, ext) >= 0)) + 1;
            using (var dlg = new SaveFileDialog
            {
                Filter = FormatRegistry.BuildFilter(writable), FilterIndex = filterIndex, DefaultExt = ext.TrimStart('.'), AddExtension = true,
                FileName = ws.Song.Title, Title = "Save song", InitialDirectory = StartDir(path)
            })
            {
                AddSongPlaces(dlg);
                if (dlg.ShowDialog(this) != DialogResult.OK) return false;
                path = dlg.FileName;
            }
        }
        try { ws.SaveSong(path); AppLog.Info("곡", "저장: " + path); return true; }
        catch (Exception ex) { Fail("곡을 저장할 수 없습니다.", ex); return false; }
    }

    private void ExportScoreText()
    {
        using (var dlg = new SaveFileDialog { Filter = "Text score (*.txt)|*.txt", DefaultExt = "txt", FileName = ws.Song.Title + "_score", Title = "Export score", InitialDirectory = StartDir(ws.Song.FilePath) })
        {
            if (dlg.ShowDialog(this) != DialogResult.OK) return;
            try
            {
                var score = ScoreBuilder.Build(ws.Song, new ScoreOptions { QuantizeTicks = composer.Roll.SnapTicks });
                using (var fs = File.Create(dlg.FileName)) new TextScoreExporter().Export(score, fs);
            }
            catch (Exception ex) { Fail("악보를 내보낼 수 없습니다.", ex); }
        }
    }

    /// <summary>
    /// PC-88 · PC-98 디스크 이미지의 파일을 이미지 옆 폴더 ("이름_files")에 꺼내고 왼쪽 목록에서 그 폴더를 연다.
    /// FAT12 (PC-98 MS-DOS) · N88-BASIC (PC-88 2D)을 읽는다.
    /// </summary>
    /// <param name="path">꺼낼 이미지 (null = 파일 대화상자로 고른다: Tools 메뉴).</param>
    private void ExtractDiskImage(string path)
    {
        if (path == null)
        {
            string filter = "Disk image (" + string.Join(";", DiskImage.Extensions.Select(e => "*" + e)) + ")|" + string.Join(";", DiskImage.Extensions.Select(e => "*" + e)) + "|All files (*.*)|*.*";
            using (var dlg = new OpenFileDialog { Filter = filter, Title = "Extract disk image", InitialDirectory = StartDir(null) })
            {
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                path = dlg.FileName;
            }
        }
        try
        {
            Cursor = Cursors.WaitCursor;
            var img = DiskImage.Load(path);
            string folder = Path.Combine(Path.GetDirectoryName(path), Path.GetFileNameWithoutExtension(path) + "_files");
            var files = img.ExtractAll(folder, out string fs);
            if (fs.Length == 0)
            {
                AppLog.Warn("디스크", "파일 시스템을 알 수 없습니다: " + Path.GetFileName(path),
                    img.Format + " " + img.Media + ", " + img.Cylinders + "×" + img.Heads + "×" + img.SectorsPerTrack + " × " + img.SectorSize + "바이트 · 읽는 것: FAT12 (PC-98 MS-DOS), N88-BASIC (PC-88 2D)");
                return;
            }
            AppLog.Info("디스크", "꺼내기: " + Path.GetFileName(path) + " (" + img.Format + " " + img.Media + ", " + fs + ") → " + folder + " · 파일 " + files.Count + "개",
                string.Join(Environment.NewLine, files.Select(f => f.Substring(folder.Length + 1))));
            if (page == AppPage.Hoot) ShowPage(AppPage.Jukebox);
            browser.OpenFolder(folder);
        }
        catch (Exception ex) { Fail("디스크 이미지를 읽을 수 없습니다.", ex); }
        finally { Cursor = Cursors.Default; }
    }

    /// <summary>작업 곡을 VGM으로: ROL · IMS = OPL2, SOP = OPL3 레지스터 기록 (다른 VGM 플레이어에서 재생).</summary>
    private void ExportVgm()
    {
        if (ws.Song.LengthTicks <= 0) { MessageBox.Show(this, "내보낼 노트가 없습니다.", "Export VGM"); return; }
        using (var dlg = new SaveFileDialog
        {
            Filter = "VGM (*.vgm)|*.vgm|VGM gzip (*.vgz)|*.vgz", DefaultExt = "vgm", AddExtension = true,
            FileName = ws.Song.Title, Title = "Export VGM", InitialDirectory = StartDir(ws.Song.FilePath)
        })
        {
            if (dlg.ShowDialog(this) != DialogResult.OK) return;
            try
            {
                Cursor = Cursors.WaitCursor;
                var w = VgmExport.FromSong(ws.Song, ws.Bank);
                w.Save(dlg.FileName);
                AppLog.Info("곡", "VGM 내보내기: " + dlg.FileName + " (" + (ws.Song.IsSop ? "OPL3" : "OPL2") + ", " + (w.TotalSamples / 44100.0).ToString("0.0") + "초)");
            }
            catch (Exception ex) { Fail("VGM으로 내보낼 수 없습니다.", ex); }
            finally { Cursor = Cursors.Default; }
        }
    }

    /// <summary>hoot 목록 비교 시작 폴더: 왼쪽 목록의 폴더(또는 그 위)에 xml 묶음 폴더가 있으면.</summary>
    private string HootStartFolder()
    {
        // 설정의 hoot 데이터 폴더 · 목록 폴더의 위 폴더가 먼저
        var first = settings.HootXmlFolderPaths.FirstOrDefault();
        foreach (var c in new[] { settings.HootDataFolderPath, first != null ? Path.GetDirectoryName(first.TrimEnd('\\')) : null })
            if (c != null && Directory.Exists(c)) return c;
        string d = browser.CurrentFolder;
        for (int i = 0; i < 3 && !string.IsNullOrEmpty(d); i++)
        {
            try { if (Directory.GetDirectories(d, "xml*").Any(x => Directory.GetFiles(x, "*.xml").Length > 0)) return d; } catch (Exception) { }
            d = Path.GetDirectoryName(d);
        }
        return null;
    }

    private void NewBank()
    {
        if (!ConfirmDiscardBank()) return;
        ws.NewBank();
        LogBank("새 뱅크");
    }

    /// <summary>File → Instrument Bank File: 뱅크 브라우저 (BNK 목록 → 악기 목록 → 뱅크 사용 / 악기 추가).</summary>
    private void OpenBankBrowser()
    {
        StopPlayback();
        using (var f = new BankBrowserForm(ws, ConfirmDiscardBank, settings.BankFolderPath))
        {
            f.ShowDialog(this);
            if (f.Changed) LogBank("뱅크 브라우저");
        }
        if (instrumentMode) instrument.ApplyPreview();
        UpdateStatus();
    }

    private void OpenBank()
    {
        if (!ConfirmDiscardBank()) return;
        using (var dlg = new OpenFileDialog { Filter = FormatRegistry.BuildFilter(ws.Formats.Banks), Title = "Open instrument bank", InitialDirectory = StartDir(ws.Bank.FilePath, settings.BankFolderPath) })
        {
            if (dlg.ShowDialog(this) != DialogResult.OK) return;
            try { ws.OpenBank(dlg.FileName); LogBank("열기"); }
            catch (Exception ex) { Fail("뱅크를 열 수 없습니다.", ex); }
        }
    }

    private bool SaveBank(bool saveAs)
    {
        string path = ws.Bank.FilePath;
        if (saveAs || string.IsNullOrEmpty(path) || ZipFolder.IsCachePath(path))
        {
            using (var dlg = new SaveFileDialog { Filter = FormatRegistry.BuildFilter(ws.Formats.Banks), DefaultExt = "bnk", FileName = "NEW.BNK", Title = "Save instrument bank", InitialDirectory = StartDir(ws.Bank.FilePath, settings.BankFolderPath) })
            {
                if (dlg.ShowDialog(this) != DialogResult.OK) return false;
                path = dlg.FileName;
            }
        }
        int fourOps = 0;
        foreach (var i in ws.Bank.Instruments) if (i.IsUsed && i.Is4Op) fourOps++;
        if (fourOps > 0) AppLog.Warn("뱅크", "4-op 악기 " + fourOps + "개는 BNK에 오퍼레이터 1·2만 저장됩니다 (3·4는 SOP 곡으로 저장할 때만 들어감)");
        try { ws.SaveBank(path); LogBank("저장"); UpdateStatus(); return true; }
        catch (Exception ex) { Fail("뱅크를 저장할 수 없습니다.", ex); return false; }
    }

    private void ImportInstrument()
    {
        using (var dlg = new OpenFileDialog { Filter = FormatRegistry.BuildFilter(ws.Formats.Instruments), Title = "Import instrument", InitialDirectory = StartDir(ws.Bank.FilePath, settings.BankFolderPath) })
        {
            if (dlg.ShowDialog(this) != DialogResult.OK) return;
            try { var ins = ws.ImportInstrument(dlg.FileName); AppLog.Info("악기", "가져오기: " + dlg.FileName + " → " + ins.Name); }
            catch (Exception ex) { Fail("악기를 가져올 수 없습니다.", ex); }
        }
    }

    private void ExportInstrument()
    {
        var ins = composerMode ? ws.CurrentInstrument : instrument.Current;
        if (ins == null) return;
        using (var dlg = new SaveFileDialog { Filter = FormatRegistry.BuildFilter(ws.Formats.Instruments), DefaultExt = "ins", FileName = ins.Name + ".ins", Title = "Export instrument", InitialDirectory = StartDir(ws.Bank.FilePath, settings.BankFolderPath) })
        {
            if (dlg.ShowDialog(this) != DialogResult.OK) return;
            if (ins.Is4Op) AppLog.Warn("악기", ins.Name + ": 4-op 악기는 INS에 오퍼레이터 1·2만 저장됩니다");
            try { ws.ExportInstrument(dlg.FileName, ins); AppLog.Info("악기", "내보내기: " + ins.Name + " → " + dlg.FileName); }
            catch (Exception ex) { Fail("악기를 내보낼 수 없습니다.", ex); }
        }
    }
}
