using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using AdlibComposer.App.Jukebox;
using AdlibComposer.App.Shell;
using AdlibComposer.App.Views;
using AdlibComposer.Audio;
using AdlibComposer.Formats;
using AdlibComposer.Player;

namespace AdlibComposer.App;

/// <summary>
/// v4.0 메뉴 (docs/menu-plan.md): 페이지 F7 Playback / F8 Display (Composer 밖) · Sound · Export · View · Tools · Help, File → Open / Open Recent,
/// 왼쪽 파일 목록 오른쪽 클릭 메뉴. 메뉴 글자는 영어, 설명(툴팁 · 로그)은 한국어.
/// 할 수 없는 항목은 숨기지 않고 회색 + 까닭 툴팁 — 판정은 <see cref="FileCapabilities"/> 표 하나 (Support_Filetype.md).
/// </summary>
internal sealed partial class MainForm
{
    private ToolStripMenuItem recentMenu, pagePlayMenu, pageDisplayMenu, soundMenu, exportMenu, viewMenu, toolsMenu;
    private const int MaxRecent = 10;

    private static ToolStripMenuItem Disabled(ToolStripMenuItem it, bool enabled, string why)
    {
        it.Enabled = enabled;
        if (!enabled && why != null) it.ToolTipText = why;
        return it;
    }

    private static ToolStripLabel GroupLabel(string text)
    {
        return new ToolStripLabel(text) { ForeColor = ShellTheme.Muted, Font = new Font(ShellTheme.Ui.FontFamily, 7.5f, FontStyle.Bold), Margin = new Padding(6, 4, 0, 0) };
    }

    /// <summary>AppPage → 곡을 보낼 곳 (보낼 수 없는 페이지면 null).</summary>
    private static SongTarget? TargetOf(AppPage p)
    {
        switch (p)
        {
            case AppPage.Jukebox: return SongTarget.Jukebox;
            case AppPage.Composer: return SongTarget.Composer;
            case AppPage.Note: return SongTarget.Note;
            case AppPage.Orgel: return SongTarget.Orgel;
            case AppPage.Tracker: return SongTarget.Tracker;
            case AppPage.Transcribe: return SongTarget.Transcribe;
        }
        return null;
    }

    private static string PageName(AppPage p)
    {
        return p == AppPage.Instrument ? "Instrument Maker" : p == AppPage.Orgel ? "Orgel Note" : p.ToString();
    }

    // ================================================================ 페이지 F7 Playback · F8 Display (Composer 밖)

    private void BuildPageMenus()
    {
        pagePlayMenu = new ToolStripMenuItem("Playback (F7)");
        pagePlayMenu.DropDownItems.Add(new ToolStripMenuItem("(none)"));   // 열 때 페이지에 맞춰 채운다
        pagePlayMenu.DropDown.ShowItemToolTips = true;
        pagePlayMenu.DropDownOpening += delegate { FillPagePlayMenu(); };
        pageDisplayMenu = new ToolStripMenuItem("Display (F8)");
        pageDisplayMenu.DropDownItems.Add(new ToolStripMenuItem("(none)"));
        pageDisplayMenu.DropDownOpening += delegate { FillPageDisplayMenu(); };
    }

    private bool HasPagePlayMenu { get { return page == AppPage.Jukebox || page == AppPage.Hoot || page == AppPage.Note || page == AppPage.Orgel || page == AppPage.Transcribe || page == AppPage.Tracker; } }
    private bool HasPageDisplayMenu { get { return page == AppPage.Jukebox || page == AppPage.Hoot || page == AppPage.Note || page == AppPage.Orgel; } }

    private void FillPagePlayMenu()
    {
        var d = pagePlayMenu.DropDownItems;
        d.Clear();
        if (page == AppPage.Jukebox || page == AppPage.Hoot)
        {
            var p = player;
            bool has = p.CurrentPath != null;
            d.Add(Disabled(Item(p.IsPlaying ? "Pause" : "Play", delegate { p.TogglePlay(); }, Keys.None, "Space"), has, "재생할 곡이 없습니다 (왼쪽 목록에서 고르세요)."));
            d.Add(Disabled(Item("Stop", delegate { p.StopPlay(); }, Keys.None, "Esc"), has, null));
            d.Add(new ToolStripSeparator());
            d.Add(Item("Previous Song", delegate { p.PlayNeighbor(-1); }, Keys.None, "Ctrl+PgUp"));
            d.Add(Item("Next Song", delegate { p.PlayNeighbor(1); }, Keys.None, "Ctrl+PgDn"));
            d.Add(new ToolStripSeparator());
            var auto = Item("Auto Next", delegate { p.AutoNext = !p.AutoNext; });
            auto.Checked = p.AutoNext;
            var rep = Item("Repeat", delegate { p.Repeat = !p.Repeat; });
            rep.Checked = p.Repeat;
            d.Add(auto);
            d.Add(rep);
            return;
        }
        if (page == AppPage.Tracker)
        {
            d.Add(Item("Play Song", delegate { trackerView.PlayFromStart(); }, Keys.None, "F5"));
            d.Add(Item("Play Pattern", delegate { trackerView.PlayCurrentPattern(); }, Keys.None, "F6"));
            d.Add(Item("Stop", delegate { trackerView.StopPlay(); }, Keys.None, "F8"));
            return;
        }
        var pp = PageControl(page) as IPlaybackPage;
        bool can = pp != null && pp.CanPlay;
        d.Add(Disabled(Item("Play", delegate { PagePlay(false); }), can, "재생할 노트가 없습니다."));
        d.Add(Disabled(Item("Play from Cursor", delegate { PagePlay(true); }, Keys.None, "Space"), can, null));
        d.Add(Disabled(Item("Stop", delegate { PageStop(); }, Keys.None, "Esc"), can && pp.IsPlaying, null));
    }

    private void FillPageDisplayMenu()
    {
        var d = pageDisplayMenu.DropDownItems;
        d.Clear();
        if (page == AppPage.Jukebox || page == AppPage.Hoot)
        {
            var p = player;
            var modes = new[] { (JukeboxViewMode.Implay, "Implay"), (JukeboxViewMode.Ocplay, "Ocplay"), (JukeboxViewMode.Karaoke, "Karaoke"), (JukeboxViewMode.Cyber, "Karaoke (Cyberfunk)") };
            foreach (var (m, name) in modes)
            {
                var it = Item(name, delegate { p.SetViewMode(m); });
                it.Checked = p.ViewMode == m;
                if (m == JukeboxViewMode.Karaoke || m == JukeboxViewMode.Cyber) it.ToolTipText = "가사는 ROL · IMS · MUS · SOP 옆 같은 이름 .ISS 파일이 있을 때만 나옵니다.";
                d.Add(it);
            }
            return;
        }
        if (page == AppPage.Orgel)
        {
            d.Add(Item("Transpose Up", delegate { orgel.TransposeStep(1); }));
            d.Add(Item("Transpose Down", delegate { orgel.TransposeStep(-1); }));
            d.Add(Item("Auto Transpose", delegate { orgel.AutoTranspose(); }));
            d.Add(new ToolStripSeparator());
            d.Add(Item("Zoom In", delegate { orgel.ZoomStep(1); }));
            d.Add(Item("Zoom Out", delegate { orgel.ZoomStep(-1); }));
            return;
        }
        if (page == AppPage.Note)
        {
            d.Add(Item("Zoom In", delegate { note.ZoomStep(1); }));
            d.Add(Item("Zoom Out", delegate { note.ZoomStep(-1); }));
        }
    }

    // ================================================================ Sound

    private void BuildSoundMenu()
    {
        soundMenu = new ToolStripMenuItem("Sound");
        soundMenu.DropDown.ShowItemToolTips = true;
        soundMenu.DropDownItems.Add(new ToolStripMenuItem("(none)"));
        soundMenu.DropDownOpening += delegate { FillSoundMenu(); };
    }

    /// <summary>
    /// 소리 스타일 (Jukebox 소리 상자와 같은 칸 · 같은 설정) + 모노 · 음색 · 스피커 + GM FM 뱅크.
    /// 지금 Jukebox 곡에 쓸 수 없는 소리는 회색 (곡이 없으면 모두 — 다음 곡부터).
    /// </summary>
    private void FillSoundMenu()
    {
        var d = soundMenu.DropDownItems;
        d.Clear();
        var p = player;
        string song = p.CurrentPath;
        int cur = p.SoundStyleIndex;
        d.Add(GroupLabel(song != null ? "NOW: " + Path.GetFileName(ChipSongs.FilePart(song)) + " · " + FileCapabilities.CategoryName(FileCapabilities.CategoryOf(song)) : "NO SONG (applies to the next song)"));
        for (int i = 0; i < SoundStyle.Chip0; i++) d.Add(SoundItem(i, song, cur));
        var chips = new ToolStripMenuItem("8-bit Style");
        chips.DropDown.ShowItemToolTips = true;
        bool anyChip = false;
        for (int i = SoundStyle.Chip0; i < SoundStyle.Count; i++)
        {
            var it = SoundItem(i, song, cur);
            anyChip |= it.Enabled;
            if (it.Checked) chips.Checked = true;
            chips.DropDownItems.Add(it);
        }
        if (!anyChip) chips.ToolTipText = FileCapabilities.SoundNote(song, SoundKind.Chip);
        chips.ForeColor = anyChip ? SystemColors.ControlText : SystemColors.GrayText;   // 하위 메뉴는 열어서 보이도록 켜 두고 글자만 회색
        d.Add(chips);
        d.Add(new ToolStripSeparator());
        var mono = Item("Mono", delegate { p.Mono = !p.Mono; });
        mono.Checked = p.Mono;
        var raw = Item("Rough Timbre", delegate { p.RawTone = !p.RawTone; });
        raw.Checked = p.RawTone;
        raw.ToolTipText = "칩이 낸 소리 그대로 (ROL · IMS · SOP에만)";
        var vintage = Item("Vintage Speaker", delegate { p.VintageSpeaker = !p.VintageSpeaker; });
        vintage.Checked = p.VintageSpeaker;
        d.Add(mono);
        d.Add(raw);
        d.Add(vintage);
        d.Add(new ToolStripSeparator());
        d.Add(Item("GM FM Bank (.op2 · .bnk)...", delegate { PickGmBank(); }));
    }

    private ToolStripMenuItem SoundItem(int i, string song, int current)
    {
        var it = Item(SoundStyle.Name(i), null);
        it.Checked = i == current;
        bool ok = SoundStyle.Supports(song, i);
        it.Enabled = ok;
        if (!ok) it.ToolTipText = FileCapabilities.SoundNote(song, SoundStyle.KindOf(i));
        else if (i >= SoundStyle.Chip0) it.ToolTipText = ChipMidiSynth.Description(SoundStyle.Chips[i - SoundStyle.Chip0]);
        int idx = i;
        it.Click += delegate
        {
            player.SetSoundStyle(idx);
            (player == jukebox ? hootJukebox : jukebox).SyncMidiSynthCheck();   // Jukebox · Hoot는 같은 설정을 쓴다
        };
        return it;
    }

    /// <summary>Sound → GM FM Bank: MIDI "Original Sound"의 FM 뱅크 (Preferences의 MIDI FM 뱅크와 같은 설정).</summary>
    private void PickGmBank()
    {
        using (var dlg = new OpenFileDialog { Filter = "GM FM bank (*.op2;*.bnk)|*.op2;*.bnk|All files (*.*)|*.*", Title = "GM FM Bank", InitialDirectory = AppSettings.ExistingOrNull(settings.BankFolderPath) })
        {
            if (dlg.ShowDialog(this) != DialogResult.OK) return;
            settings.MidiBank = AppSettings.ToStored(dlg.FileName);
            try { settings.Save(); } catch (Exception ex) { AppLog.Warn("설정", "설정을 저장하지 못했습니다: " + ex.Message); }
            jukebox.SettingsChanged();
            hootJukebox.SettingsChanged();
            pianoView.SettingsChanged();
            AppLog.Info("설정", "GM FM 뱅크: " + dlg.FileName + " (다음 MIDI 곡부터)");
        }
    }

    // ================================================================ Export

    private void BuildExportMenu()
    {
        exportMenu = new ToolStripMenuItem("Export");
        exportMenu.DropDown.ShowItemToolTips = true;
        exportMenu.DropDownItems.Add(new ToolStripMenuItem("(none)"));
        exportMenu.DropDownOpening += delegate { FillExportMenu(); };
    }

    /// <summary>지금 작업 곡 · 트래커 곡 내보내기를 한 곳에. Note · Orgel 항목은 그 페이지로 가서 (작업 곡이 같다).</summary>
    private void FillExportMenu()
    {
        var d = exportMenu.DropDownItems;
        d.Clear();
        bool notes = ws.Song.LengthTicks > 0;
        string none = "작업 곡에 노트가 없습니다 (Composer · Jukebox 곡 · Transcribe에서 가져오세요).";

        var song = new ToolStripMenuItem("Song (Composer)");
        song.DropDown.ShowItemToolTips = true;
        song.DropDownItems.Add(Disabled(Item("VGM / VGZ (chip log)...", delegate { ExportVgm(); }), notes, none));
        song.DropDownItems.Add(Disabled(Item("Score (text)...", delegate { ExportScoreText(); }), notes, none));

        var score = new ToolStripMenuItem("Score (Note)");
        score.DropDown.ShowItemToolTips = true;
        score.DropDownItems.Add(Disabled(Item("MusicXML...", delegate { ShowPage(AppPage.Note); note.ExportMusicXml(); }), notes, none));
        score.DropDownItems.Add(Disabled(Item("MIDI...", delegate { ShowPage(AppPage.Note); note.ExportMidi(); }), notes, none));
        score.DropDownItems.Add(Disabled(Item("PNG...", delegate { ShowPage(AppPage.Note); note.ExportPng(); }), notes, none));
        score.DropDownItems.Add(Disabled(Item("Print...", delegate { ShowPage(AppPage.Note); note.PrintPreview(); }), notes, none));

        var strip = new ToolStripMenuItem("Orgel Strip (Orgel Note)");
        strip.DropDown.ShowItemToolTips = true;
        strip.DropDownItems.Add(Disabled(Item("PNG...", delegate { ShowPage(AppPage.Orgel); orgel.ExportPng(); }), notes, none));
        strip.DropDownItems.Add(Disabled(Item("Print (Actual Size)...", delegate { ShowPage(AppPage.Orgel); orgel.PrintPreview(); }), notes, none));

        var tracker = new ToolStripMenuItem("Tracker Module (Tracker)");
        tracker.DropDownItems.Add(Item("Save As S3M / STM / MOD / NST...", delegate { ShowPage(AppPage.Tracker); trackerView.SaveAs(); }));
        tracker.DropDownItems.Add(Item("Sample WAV...", delegate { ShowPage(AppPage.Tracker); trackerView.ExportSampleWav(); }));

        d.Add(song);
        d.Add(score);
        d.Add(strip);
        d.Add(tracker);
    }

    // ================================================================ View (페이지 이동 · 곡 보내기 · 로그)

    private void BuildViewMenu()
    {
        viewMenu = new ToolStripMenuItem("View");
        viewMenu.DropDown.ShowItemToolTips = true;
        viewMenu.DropDownItems.Add(new ToolStripMenuItem("(none)"));
        viewMenu.DropDownOpening += delegate { FillViewMenu(); };
    }

    private void FillViewMenu()
    {
        var d = viewMenu.DropDownItems;
        d.Clear();
        // NavBar와 같은 묶음 · 순서 (단축키 Ctrl+0~9는 그대로: ProcessCmdKey)
        var groups = new[]
        {
            ("PLAY", new[] { (AppPage.Jukebox, "Ctrl+1"), (AppPage.Piano, "Ctrl+0") }),
            ("CREATE", new[] { (AppPage.Composer, "Ctrl+2"), (AppPage.Instrument, "Ctrl+3"), (AppPage.Tracker, "Ctrl+6") }),
            ("SCORE", new[] { (AppPage.Note, "Ctrl+4"), (AppPage.Orgel, "Ctrl+5"), (AppPage.Transcribe, "Ctrl+8") }),
            ("TOOLS", new[] { (AppPage.Organizer, "Ctrl+7") }),
        };
        foreach (var (title, pages) in groups)
        {
            d.Add(GroupLabel(title));
            foreach (var (p, key) in pages)
            {
                var target = p;
                // Instrument Maker = Composer의 하위 화면 (위 페이지 줄에는 없음)
                var it = Item(p == AppPage.Instrument ? "    └  Instrument Maker" : PageName(p), delegate { ShowPage(target); }, Keys.None, key);
                it.Checked = page == p || (p == AppPage.Jukebox && page == AppPage.Hoot);   // hoot 탭도 Jukebox
                d.Add(it);
            }
        }
        d.Add(new ToolStripSeparator());

        // 지금 Jukebox 곡을 다른 페이지로 (Support_Filetype.md: 보낼 수 없으면 회색 + 까닭)
        string song = player.CurrentPath;
        var send = new ToolStripMenuItem("Send Current Song To");
        send.DropDown.ShowItemToolTips = true;
        foreach (var (p, t) in new[] { (AppPage.Composer, SongTarget.Composer), (AppPage.Note, SongTarget.Note), (AppPage.Orgel, SongTarget.Orgel), (AppPage.Tracker, SongTarget.Tracker) })
        {
            var target = p;
            var it = Item(PageName(p), delegate { SendSongTo(null, target); });
            if (song == null) Disabled(it, false, "Jukebox에 올린 곡이 없습니다.");
            else
            {
                bool ok = FileCapabilities.CanSendTo(song, t);
                it.Enabled = ok;
                it.ToolTipText = FileCapabilities.SendNote(song, t);
            }
            send.DropDownItems.Add(it);
        }
        if (song == null) send.ToolTipText = "Jukebox에 올린 곡이 없습니다.";
        d.Add(send);
        d.Add(new ToolStripSeparator());
        var log = Item("Log Panel", delegate { logPanel.Visible = logSplitter.Visible = !logPanel.Visible; });
        log.Checked = logPanel.Visible;
        d.Add(log);
    }

    /// <summary>
    /// 곡을 그 페이지로 보낸다 (Jukebox에 재생 없이 올리고 그 페이지가 불러온다 — 왼쪽 목록에서 고른 것과 같은 길).
    /// path = null이면 지금 Jukebox 곡.
    /// </summary>
    private void SendSongTo(string path, AppPage target)
    {
        if (path != null && !SamePath(player.CurrentPath, path))
        {
            jukebox.Cue(path);
            player = jukebox;
        }
        if (player.CurrentPath == null) return;
        if (page != target) { ShowPage(target); return; }
        PullFromJukebox(target);
        if (target != AppPage.Tracker) (PageControl(page) as IShellPage)?.OnShown();   // Note / Orgel: 새 곡으로 다시 그리기
    }

    // ================================================================ Tools

    private void BuildToolsMenu()
    {
        toolsMenu = new ToolStripMenuItem("Tools");
        toolsMenu.DropDownItems.AddRange(new ToolStripItem[]
        {
            Item("Organizer (Find Duplicates)", delegate { ShowPage(AppPage.Organizer); }, Keys.None, "Ctrl+7"),
            Item("Extract Disk Image (D88 · FDI · HDM …)...", delegate { ExtractDiskImage(null); }),
            Item("Compare Hoot Game Lists...", delegate { new HootCompareForm(HootStartFolder()).Show(this); }),
            new ToolStripSeparator(),
            Item("Open Folder in File List...", delegate { if (page == AppPage.Hoot) ShowPage(AppPage.Jukebox); browser.BrowseFolder(); }),
        });
    }

    // ================================================================ Help

    private void BuildHelpMenu()
    {
        helpMenu = new ToolStripMenuItem("Help (F10)");
        helpMenu.DropDownItems.AddRange(new ToolStripItem[]
        {
            Item("Menu Guide...", delegate { HelpForm.ShowMenuGuide(this); }),
            Item("Supported File Types...", delegate { HelpForm.ShowFileTypes(this); }),
            new ToolStripSeparator(),
            Item("About FMOPL Tool...", delegate { HelpForm.ShowAbout(this); }),
        });
    }

    // ================================================================ File → Open · Open Recent

    /// <summary>File → Open: 분류별 필터 (Support_Filetype.md 순서). 고른 파일은 그 종류에 맞는 곳으로.</summary>
    private void OpenFileDialogAny()
    {
        var groups = FileCapabilities.OpenGroups;
        string filter = string.Join("|", groups.Select(g => g.Name + "|" + string.Join(";", g.Extensions.Select(e => "*" + e)))) + "|All files (*.*)|*.*";
        using (var dlg = new OpenFileDialog { Filter = filter, Title = "Open", InitialDirectory = StartDir(ws.Song.FilePath) })
        {
            AddSongPlaces(dlg);
            if (dlg.ShowDialog(this) != DialogResult.OK) return;
            OpenAnyFile(dlg.FileName);
        }
    }

    /// <summary>파일 하나를 그 분류에 맞게 연다 (Open · Open Recent).</summary>
    private void OpenAnyFile(string path)
    {
        if (!File.Exists(path)) { AppLog.Warn("파일", "파일이 없습니다: " + path); RemoveRecent(path); return; }
        switch (FileCapabilities.CategoryOf(path))
        {
            case FileCategory.Bank: OpenBankFile(path); AddRecent(path); return;
            case FileCategory.DiskImage: ExtractDiskImage(path); return;
            case FileCategory.Archive: if (page == AppPage.Hoot) ShowPage(AppPage.Jukebox); browser.OpenZip(path); return;
            case FileCategory.None:
            case FileCategory.GmBank:
            case FileCategory.Instrument:
                MessageBox.Show(this, Path.GetFileName(path) + ": 여기서 열 수 없는 파일입니다.\n(GM FM 뱅크 = Sound → GM FM Bank, 악기 = File → Import Instrument)", "Open", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
        }
        OpenFromBrowser(path, true);
    }

    private void OpenBankFile(string path)
    {
        if (!ConfirmDiscardBank()) return;
        try { StopPlayback(); ws.OpenBank(path); LogBank("열기"); UpdateStatus(); if (instrumentMode) instrument.ApplyPreview(); }
        catch (Exception ex) { Fail("뱅크를 열 수 없습니다.", ex); }
    }

    /// <summary>최근 파일 (곡 · 뱅크, 설정 RecentFiles에 남김). 맨 앞 = 가장 최근.</summary>
    private void AddRecent(string path)
    {
        if (string.IsNullOrEmpty(path)) return;
        path = ChipSongs.FilePart(path);
        if (ZipFolder.IsCachePath(path)) return;   // zip을 푼 임시 폴더는 남기지 않는다
        var l = settings.RecentFiles ?? new List<string>();
        l.RemoveAll(x => string.Equals(x, path, StringComparison.OrdinalIgnoreCase));
        l.Insert(0, path);
        if (l.Count > MaxRecent) l.RemoveRange(MaxRecent, l.Count - MaxRecent);
        settings.RecentFiles = l;
        try { settings.Save(); } catch (Exception) { }
    }

    private void RemoveRecent(string path)
    {
        if (settings.RecentFiles == null) return;
        settings.RecentFiles.RemoveAll(x => string.Equals(x, path, StringComparison.OrdinalIgnoreCase));
        try { settings.Save(); } catch (Exception) { }
    }

    private void FillRecentMenu()
    {
        var d = recentMenu.DropDownItems;
        d.Clear();
        var l = settings.RecentFiles ?? new List<string>();
        if (l.Count == 0) { d.Add(new ToolStripMenuItem("(empty)") { Enabled = false }); return; }
        int n = 0;
        foreach (var p in l.ToList())
        {
            string path = p;
            var it = Item((++n % 10) + "  " + Path.GetFileName(path), delegate { OpenAnyFile(path); });
            it.ToolTipText = path;
            it.Enabled = File.Exists(path);
            d.Add(it);
        }
        d.Add(new ToolStripSeparator());
        d.Add(Item("Clear List", delegate { settings.RecentFiles = new List<string>(); try { settings.Save(); } catch (Exception) { } }));
    }

    // ================================================================ 파일 목록 오른쪽 클릭

    private void OnFileAction(string path, FileAction action)
    {
        switch (action)
        {
            case FileAction.Play:
                ShowPage(AppPage.Jukebox);
                jukebox.PlayFiles(new List<string> { path });
                break;
            case FileAction.Composer: SendSongTo(path, AppPage.Composer); break;
            case FileAction.Note: SendSongTo(path, AppPage.Note); break;
            case FileAction.Orgel: SendSongTo(path, AppPage.Orgel); break;
            case FileAction.Tracker: SendSongTo(path, AppPage.Tracker); break;
            case FileAction.Transcribe:
                ShowPage(AppPage.Transcribe);
                transcribe.Open(path);
                browser.MarkCurrent(path);
                break;
            case FileAction.OpenBank: OpenBankFile(path); break;
            case FileAction.ExtractDisk: ExtractDiskImage(path); break;
            case FileAction.ShowInExplorer: OpenInExplorer(path, true); break;
        }
    }
}
