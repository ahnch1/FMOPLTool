using System;
using System.Drawing;
using System.Windows.Forms;
using AdlibComposer.Formats;
using AdlibComposer.App.Jukebox;
using AdlibComposer.App.Shell;

namespace AdlibComposer.App.Views;

/// <summary>
/// v4.0.4: 노래방 화면 (페이지 메뉴 Jukebox · Piano 사이 "노래방"). Jukebox와 같은 재생기라 오가도 곡이 멈추지 않는다.
/// 배치 (위 → 아래): [탭: 노래방 | 노래방 (Cyberpunk)] [그림 + 가사 (KaraokeView) 또는 네온 화면 + 가사 (CyberView)]
/// [진행 막대 · 상태] [재생 상자] — 진행 막대와 재생 상자는 데크의 것을 이 화면으로 옮겨 쓴다.
/// </summary>
internal sealed partial class JukeboxView
{
    private Panel deckPanel;
    private TableLayoutPanel deckRoot;
    private Panel deckLeftCol, timeRowPanel;
    private readonly Panel stagePanel = new Panel { Dock = DockStyle.Fill, BackColor = DeckTheme.Back, Visible = false, Padding = new Padding(12, 0, 12, 0) };
    private readonly Panel stageBottom = new Panel { Dock = DockStyle.Bottom, BackColor = DeckTheme.Back, Padding = new Padding(0, 8, 0, 0) };
    private readonly ListTabs stageTabs = new ListTabs(new[] { "노래방", "노래방 (Cyberpunk)" },
        new[] { "곡 폴더의 그림 위에 가사 (그림이 없으면 Preferences의 노래방 그림 폴더 또는 그림 zip)", "네온 픽셀 화면 (별 · 우주 유영 · 튕기는 도형) 위에 가사 — 오른쪽 위 체크박스로 층을 켜고 끈다" });
    private readonly KaraokeView karaoke = new KaraokeView { Dock = DockStyle.Fill };
    private readonly CyberView cyber = new CyberView { Dock = DockStyle.Fill, Visible = false };
    private readonly Timer stageTimer = new Timer { Interval = 250 };
    private bool karaokeMode;
    private string stageSong;
    private IssLyrics stageLyrics;

    private void BuildStage()
    {
        karaoke.FallbackFolder = delegate { return settings().KaraokeFolderPath; };
        karaoke.ChooseFolderRequested += ChooseKaraokeFolder;
        cyber.LayerText = settings().CyberLayers;
        cyber.LayersChanged += delegate { settings().CyberLayers = cyber.LayerText; SaveSettings(); };
        stageTabs.Dock = DockStyle.Top;
        stageTabs.TabSelected += i => { karaoke.Visible = i == 0; cyber.Visible = i == 1; };
        var view = new Panel { Dock = DockStyle.Fill, BackColor = DeckTheme.Back, Padding = new Padding(0, 10, 0, 0) };
        view.Controls.Add(karaoke);
        view.Controls.Add(cyber);
        // 독은 나중에 넣은 것부터: 탭 (맨 위) · 아래 막대 · 화면 (나머지)
        stagePanel.Controls.Add(view);
        stagePanel.Controls.Add(stageBottom);
        stagePanel.Controls.Add(stageTabs);
        stageBottom.SizeChanged += delegate { if (karaokeMode) FitTransport(); };
        Controls.Add(stagePanel);
        stagePanel.BringToFront();
        stageTimer.Tick += delegate { SyncStage(); };
        VisibleChanged += delegate { stageTimer.Enabled = karaokeMode && Visible; };
    }

    /// <summary>노래방 화면인가 (false = 데크). 바꾸면 진행 막대 · 재생 상자를 그 화면으로 옮긴다.</summary>
    public bool KaraokeMode
    {
        get { return karaokeMode; }
        set
        {
            if (karaokeMode == value) return;
            karaokeMode = value;
            SuspendLayout();
            if (value)
            {
                deckRoot.Controls.Remove(timeRowPanel);
                deckLeftCol.Controls.Remove(transport);
                timeRowPanel.Dock = DockStyle.Top;
                timeRowPanel.Height = TimeRowHeight;
                transport.Dock = DockStyle.Bottom;
                // 독은 나중에 넣은 것부터: 진행 막대 (위) · 틈 · 재생 상자
                stageBottom.Controls.Add(transport);
                stageBottom.Controls.Add(new Panel { Dock = DockStyle.Top, Height = 8, BackColor = DeckTheme.Back });
                stageBottom.Controls.Add(timeRowPanel);
            }
            else
            {
                stageBottom.Controls.Clear();
                timeRowPanel.Dock = DockStyle.Fill;
                deckRoot.Controls.Add(timeRowPanel, 0, 2);
                transport.Dock = DockStyle.Bottom;
                deckLeftCol.Controls.Add(transport);   // 처음처럼 맨 바깥 (아래)
            }
            stagePanel.Visible = value;
            deckPanel.Visible = !value;
            ResumeLayout(true);
            FitTransport();
            stageTimer.Enabled = value && Visible;
            SyncStage();
        }
    }

    /// <summary>노래방 아래 막대 높이 = 위 틈 + 진행 막대 + 틈 + 재생 상자 + 아래 틈.</summary>
    private void FitStageBottom()
    {
        int h = stageBottom.Padding.Vertical + TimeRowHeight + 8 + transport.Height + 10;
        if (stageBottom.Height != h) stageBottom.Height = h;
    }

    /// <summary>노래방 화면에 지금 곡 (제목 · 그림 폴더 · 가사 · 가사 위치)을 맞춘다.</summary>
    private void SyncStage()
    {
        if (!karaokeMode) return;
        if (!string.Equals(stageSong, currentPath, StringComparison.OrdinalIgnoreCase) || !ReferenceEquals(stageLyrics, iss))
        {
            stageSong = currentPath;
            stageLyrics = iss;
            string title = currentPath == null ? "" : display.Title ?? "";
            karaoke.Title = cyber.Title = title;
            karaoke.Lyrics = iss;
            cyber.Lyrics = iss;
            karaoke.State = cyber.State = lyrics.State;
            karaoke.SetSong(currentPath);
            karaoke.Invalidate();
        }
    }

    /// <summary>그림이 없을 때 노래방 칸을 두 번 클릭: 그림 폴더 또는 그림 zip 파일을 골라 설정에 남긴다.</summary>
    private void ChooseKaraokeFolder()
    {
        var menu = new ContextMenuStrip();
        menu.Items.Add("그림 폴더 고르기...", null, delegate { ChooseKaraokeSource(false); });
        menu.Items.Add("그림 zip 파일 고르기...", null, delegate { ChooseKaraokeSource(true); });
        menu.Show(Cursor.Position);
    }

    private void ChooseKaraokeSource(bool zip)
    {
        string now = settings().KaraokeFolderPath;
        string picked = zip ? PickKaraokeZip(FindForm(), now) : PickKaraokeFolder(FindForm(), now);
        if (picked == null) return;
        settings().KaraokeFolder = AppSettings.ToStored(picked);
        SaveSettings();
        karaoke.Reload(currentPath);
    }

    /// <summary>노래방 그림 폴더 고르기 (취소 = null). Preferences도 쓴다.</summary>
    internal static string PickKaraokeFolder(IWin32Window owner, string now)
    {
        using (var dlg = new FolderBrowserDialog { Description = "노래방 그림 폴더 (JPG · PNG · BMP · GIF)", UseDescriptionForTitle = true, ShowNewFolderButton = false })
        {
            if (now != null && System.IO.Directory.Exists(now)) dlg.SelectedPath = now;
            else if (now != null && KaraokeView.IsZipFile(now)) dlg.SelectedPath = System.IO.Path.GetDirectoryName(now);
            return dlg.ShowDialog(owner) == DialogResult.OK ? dlg.SelectedPath : null;
        }
    }

    /// <summary>노래방 그림 zip 파일 고르기 (zip 안 하위 폴더의 그림까지 씀, 취소 = null).</summary>
    internal static string PickKaraokeZip(IWin32Window owner, string now)
    {
        using (var dlg = new OpenFileDialog { Filter = "그림 zip (*.zip)|*.zip|All files (*.*)|*.*", Title = "노래방 그림 zip (JPG · PNG · BMP · GIF)" })
        {
            if (now != null && KaraokeView.IsZipFile(now)) { dlg.InitialDirectory = System.IO.Path.GetDirectoryName(now); dlg.FileName = System.IO.Path.GetFileName(now); }
            else if (now != null && System.IO.Directory.Exists(now)) dlg.InitialDirectory = now;
            return dlg.ShowDialog(owner) == DialogResult.OK ? dlg.FileName : null;
        }
    }
}
