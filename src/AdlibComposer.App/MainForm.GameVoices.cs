using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using AdlibComposer.App.Shell;
using AdlibComposer.Audio;
using AdlibComposer.Player;

namespace AdlibComposer.App;

/// <summary>
/// chipmidi C12 (v4.0.11): Sound → Game FM Voices — 칩 기록 곡 (hoot 아케이드 보드 · VGM · GYM · S98 …)의 FM 음색을 뽑아
/// 8-bit FM 풍 (메가드라이브 · X68000 · PC-98 · 네오지오 · CPS-1 · System 16 · 코나미 GX · 남코)으로 MIDI · ROL · IMS를 "그 게임 음색"으로 낸다.
/// 뽑은 뱅크는 프로그램 옆 gamevoices 폴더의 .fmv, 고른 것은 설정 GameVoices.
/// </summary>
internal sealed partial class MainForm
{
    private FmVoiceBank gameVoices;

    /// <summary>설정의 게임 음색 파일을 읽어 엔진에 (읽을 수 없으면 기본 음색 + 로그).</summary>
    private void ApplyGameVoices(bool announce)
    {
        FmVoiceBank bank = null;
        string path = settings.GameVoicesPath;
        if (path != null)
        {
            try { bank = FmVoiceBank.Load(path); }
            catch (Exception ex) { AppLog.Warn("게임 음색", "읽을 수 없어 기본 음색으로: " + ex.Message); }
        }
        gameVoices = bank;
        ws.Audio.MidiGameVoices = bank;
        if (announce) AppLog.Info("게임 음색", bank != null ? bank.Name + " (" + bank.Distinct + "가지 음색 → GM 16갈래, 8-bit FM 풍에서)" : "끔 (기본 음색)");
    }

    private void SetGameVoices(string path)
    {
        settings.GameVoices = path == null ? "" : AppSettings.ToStored(path);
        try { settings.Save(); } catch (Exception ex) { AppLog.Warn("설정", "설정을 저장하지 못했습니다: " + ex.Message); }
        ApplyGameVoices(true);
    }

    /// <summary>Sound 메뉴의 Game FM Voices 하위 메뉴.</summary>
    private ToolStripMenuItem GameVoicesMenu(string song)
    {
        var m = new ToolStripMenuItem("Game FM Voices") { ToolTipText = "8-bit FM 풍 (메가드라이브 · X68000 · PC-98 · 네오지오 · CPS-1 · System 16 · 코나미 GX · 남코)의 GM 갈래 음색을 게임에서 뽑은 FM 음색으로" };
        m.DropDown.ShowItemToolTips = true;
        var off = Item("Off (built-in voices)", delegate { SetGameVoices(null); });
        off.Checked = gameVoices == null;
        m.DropDownItems.Add(off);
        string cur = settings.GameVoicesPath;
        string dir = AppSettings.GameVoicesFolder;
        string[] files = new string[0];
        try { if (Directory.Exists(dir)) files = Directory.GetFiles(dir, "*" + FmVoiceBank.Extension).OrderBy(f => f, StringComparer.OrdinalIgnoreCase).ToArray(); } catch (Exception) { }
        if (cur != null && File.Exists(cur) && !files.Any(f => string.Equals(f, cur, StringComparison.OrdinalIgnoreCase))) files = new[] { cur }.Concat(files).ToArray();
        if (files.Length > 0) m.DropDownItems.Add(new ToolStripSeparator());
        foreach (var f in files.Take(40))
        {
            string file = f;
            var it = Item(Path.GetFileNameWithoutExtension(f), delegate { SetGameVoices(file); });
            it.Checked = gameVoices != null && string.Equals(cur, f, StringComparison.OrdinalIgnoreCase);
            it.ToolTipText = f;
            m.DropDownItems.Add(it);
        }
        m.DropDownItems.Add(new ToolStripSeparator());
        var v = player.CurrentVgm;
        bool fm = v != null && v.SelfRunning == null && (v.Ym2151Clock > 0 || v.Ym2612Clock > 0 || v.Ym2203Clock > 0 || v.Ym2608Clock > 0 || v.Ym2610Clock > 0);
        var extract = Item("Extract from Current Song...", delegate { ExtractGameVoices(); });
        extract.Enabled = fm;
        extract.ToolTipText = fm ? "지금 곡의 FM 레지스터 쓰기에서 음색을 모아 GM 16갈래로 → gamevoices 폴더에 저장하고 바로 씀"
            : "YM2151 · YM2612 · YM2203 · YM2608 · YM2610 칩 기록 곡을 Jukebox · Hoot에서 열면 쓸 수 있음 (PC-98 DOS · X68000처럼 기종을 통째로 흉내 내는 hoot 항목은 아직 안 됨)";
        m.DropDownItems.Add(extract);
        m.DropDownItems.Add(Item("Open Folder", delegate
        {
            try { Directory.CreateDirectory(dir); Process.Start(new ProcessStartInfo(dir) { UseShellExecute = true }); }
            catch (Exception ex) { AppLog.Warn("게임 음색", "폴더를 열 수 없습니다: " + ex.Message); }
        }));
        if (gameVoices != null) m.Checked = true;
        return m;
    }

    /// <summary>지금 곡에서 음색을 뽑아 저장하고 바로 쓴다.</summary>
    private void ExtractGameVoices()
    {
        var v = player.CurrentVgm;
        string path = player.CurrentPath;
        if (v == null) return;
        string name = SongName(path);
        FmVoiceBank bank;
        bool cancelled;
        try
        {
            bank = ProgressForm.Run(this, "게임 음색 뽑기", name + " — FM 음색을 모으는 중…", (report, stop) => FmVoiceHarvest.FromVgm(v, name, FmVoiceHarvest.MaxSeconds, stop), out cancelled);
        }
        catch (Exception ex) { AppLog.Warn("게임 음색", "뽑지 못했습니다: " + ex.Message); return; }
        if (cancelled) return;
        if (bank == null) { AppLog.Warn("게임 음색", name + ": FM 음색을 찾지 못했습니다 (키를 누른 FM 채널 없음)"); return; }
        string dir = AppSettings.GameVoicesFolder;
        try
        {
            Directory.CreateDirectory(dir);
            string file = Path.Combine(dir, SafeName(name) + FmVoiceBank.Extension);
            bank.Save(file);
            SetGameVoices(file);
            AppLog.Info("게임 음색", file + " 저장 — 8-bit FM 풍 (메가드라이브 · X68000 · PC-98 · 네오지오 · OPM 아케이드)에서 씀");
        }
        catch (Exception ex) { AppLog.Warn("게임 음색", "저장하지 못했습니다: " + ex.Message); }
    }

    /// <summary>곡 이름 (hoot 항목은 경로 끝 이름, 파일은 확장자 뺀 이름).</summary>
    private static string SongName(string path)
    {
        if (string.IsNullOrEmpty(path)) return "game";
        string file = ChipSongs.FilePart(path);
        string n = Path.GetFileNameWithoutExtension(file);
        return string.IsNullOrWhiteSpace(n) ? "game" : n;
    }

    private static string SafeName(string s)
    {
        var bad = Path.GetInvalidFileNameChars();
        var t = new string(s.Select(c => bad.Contains(c) ? '_' : c).ToArray()).Trim();
        return t.Length == 0 ? "game" : t.Length > 80 ? t.Substring(0, 80) : t;
    }
}
