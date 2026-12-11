using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AdlibComposer.Audio;
using Android.Content;

namespace AdlibComposer.Droid;

/// <summary>
/// Jukebox 설정 (앱 설정 파일에 남김): 모노 / 스테레오 · 거친 음색 · 그 시절 스피커 · 소리 스타일 · 표시 방식 · 노래방 그림 폴더 · Cyberfunk 층 · resource 폴더 · hoot 목록 폴더들.
/// 바꾸면 <see cref="Changed"/> (가로 데크의 상자들이 맞춘다).
/// </summary>
internal static class JukeboxPrefs
{
    /// <summary>표시 방식 (Windows와 같은 순서): Implay = 가사 + 믹서, Ocplay = 가사 + 작은 악보, 노래방 = 그림 + 가사, Cyberfunk = 별 · 도형 + 가사.</summary>
    public static readonly string[] ViewModeNames = { "Implay", "Ocplay", "노래방", "노래방 (Cyberpunk)" };
    public const int Implay = 0, Ocplay = 1, Karaoke = 2, Cyber = 3;

    /// <summary>resource 폴더에서 쓰는 파일 (없는 파일은 APK에 든 것).</summary>
    public static readonly string[] ResourceFiles = { "STANDARD.BNK", "GENMIDI.OP2", "systems.json" };

    private static ISharedPreferences prefs;

    public static bool RawTone { get; private set; }
    public static bool VintageSpeaker { get; private set; }
    /// <summary>true = 모노 (왼쪽 · 오른쪽을 섞음), false = 스테레오.</summary>
    public static bool Mono { get; private set; }
    /// <summary>
    /// 소리 스타일 하나 (Windows v2.5와 같이 예전 '원래 소리 / 8-bit' · 'MIDI 신디' · '모듈'을 합침): 0 원래 소리 · 1 Roland MT-32 · 2~ 8-bit (<see cref="Player.JukeboxSession.ChipStyles"/>).
    /// 안드로이드에는 Windows 신디사이저가 없다. 곡이 GM용인지 MT-32용인지는 고르지 않고 곡에서 알아본다 (SysEx).
    /// </summary>
    public static int Style { get; private set; }
    public const int StyleOriginal = 0, StyleMt32 = 1, StyleChip0 = 2;
    /// <summary>소리 상자 칸 이름 (<see cref="Style"/> 순서).</summary>
    public static readonly string[] StyleNames = new[] { "원래 소리", "Roland MT-32" }.Concat(Player.JukeboxSession.ChipStyles.Select(ChipMidiSynth.Label)).ToArray();
    /// <summary>
    /// C11 (v4.0.10): 소리 상자에 보일 줄 — 원래 소리 · MT-32, 그다음 8-bit를 묶음 (가정용 게임기 · MSX / 컴퓨터 / 아케이드)별 머리글 줄과 함께.
    /// Style = 그 줄의 <see cref="Style"/> 값, 머리글 줄은 -1 (고를 수 없음). 저장 값 (<see cref="Style"/>)은 그대로 <see cref="Player.JukeboxSession.ChipStyles"/> 번호.
    /// </summary>
    public static readonly (string Text, int Style)[] StyleMenu = BuildStyleMenu();

    private static (string, int)[] BuildStyleMenu()
    {
        var list = new List<(string, int)> { (StyleNames[StyleOriginal], StyleOriginal), (StyleNames[StyleMt32], StyleMt32) };
        var grouped = Player.JukeboxSession.ChipStylesGrouped;
        for (int i = 0; i < grouped.Length; i++)
        {
            int g = Player.JukeboxSession.GroupStartAt(i);
            if (g >= 0) list.Add(("— " + ChipMidiSynth.GroupName(g, false) + " —", -1));
            list.Add(("   " + ChipMidiSynth.Label(grouped[i]), StyleChip0 + Array.IndexOf(Player.JukeboxSession.ChipStyles, grouped[i])));
        }
        return list.ToArray();
    }

    /// <summary>-1 = 8-bit 아님, 0~ = <see cref="Player.JukeboxSession.ChipStyles"/> 번호.</summary>
    public static int Chip { get { return Style >= StyleChip0 ? Style - StyleChip0 : -1; } }
    /// <summary>소리 스타일 "Roland MT-32": MIDI를 모두 MT-32 에뮬레이터로.</summary>
    public static bool Mt32 { get { return Style == StyleMt32; } }
    public static int ViewMode { get; private set; }
    /// <summary>곡 폴더에 그림이 없을 때 쓸 노래방 그림 폴더 (null = 없음).</summary>
    public static string KaraokeFolder { get; private set; }
    /// <summary>사용자 resource 폴더 (null = APK에 든 것만).</summary>
    public static string ResourceFolder { get; private set; }
    public static string CyberLayers { get; private set; } = "1111";
    /// <summary>등록한 hoot 목록들: 폴더 (xml · xml_new …, Windows 설정의 Game list folders) 또는 .xml 파일 하나 (이름은 무엇이든). 아카이브 zip은 <see cref="Player.HootCatalog.DefaultDataRoot"/> 아래에서 찾는다.</summary>
    public static List<string> HootFolders { get; private set; } = new List<string>();
    /// <summary>[hoot]에서 마지막에 고른 목록 폴더 (<see cref="HootFolders"/> 중 하나, 없으면 첫 폴더, 등록이 없으면 null).</summary>
    public static string HootFolder
    {
        get
        {
            string last = hootLast != null ? HootFolders.FirstOrDefault(f => f == hootLast) : null;
            return last ?? HootFolders.FirstOrDefault();
        }
    }
    private static string hootLast;

    public static event Action Changed;

    public static void Load(Context ctx)
    {
        if (prefs != null) return;
        prefs = ctx.GetSharedPreferences("jukebox", FileCreationMode.Private);
        RawTone = prefs.GetBoolean("rawTone", false);
        VintageSpeaker = prefs.GetBoolean("vintageSpeaker", false);
        Mono = prefs.GetBoolean("mono", false);
        if (prefs.Contains("soundStyle")) Style = prefs.GetInt("soundStyle", 0);
        else
        {
            // 옛 설정 (원래 소리 / 8-bit + 모듈): 여럿이면 8-bit → MT-32 순으로 하나 (Windows SoundStyle.Index와 같이)
            int chip = prefs.GetInt("chip", -1);
            Style = chip >= 0 ? StyleChip0 + chip : prefs.GetBoolean("mt32", false) ? StyleMt32 : StyleOriginal;
        }
        Style = Math.Max(0, Math.Min(StyleNames.Length - 1, Style));
        ViewMode = Math.Max(0, Math.Min(ViewModeNames.Length - 1, prefs.GetInt("viewMode", 0)));
        KaraokeFolder = prefs.GetString("karaokeFolder", null);
        ResourceFolder = prefs.GetString("resourceFolder", null);
        CyberLayers = prefs.GetString("cyberLayers", "1111");
        hootLast = prefs.GetString("hootFolder", null);
        string list = prefs.GetString("hootFolders", null);
        if (list != null) HootFolders = list.Split(new[] { '|' }, StringSplitOptions.RemoveEmptyEntries).ToList();
        else if (hootLast != null) HootFolders = new List<string> { hootLast };   // 옛 설정 (목록 폴더 하나)
    }

    /// <summary>소리 설정을 엔진 · 재생 판에 (재생 중이면 같은 자리에서 새 소리로).</summary>
    public static void ApplySound()
    {
        var s = AppEnv.Session;
        s.RawTone = RawTone;
        s.VintageSpeaker = VintageSpeaker;
        s.Mono = Mono;
        s.SetSound(Chip >= 0 ? Player.JukeboxSession.ChipStyles[Chip] : (ChipSound?)null, Mt32);
    }

    public static void SetRawTone(bool v) { RawTone = v; Save(e => e.PutBoolean("rawTone", v)); ApplySound(); }
    public static void SetVintageSpeaker(bool v) { VintageSpeaker = v; Save(e => e.PutBoolean("vintageSpeaker", v)); ApplySound(); }
    public static void SetMono(bool v) { Mono = v; Save(e => e.PutBoolean("mono", v)); ApplySound(); }
    public static void SetStyle(int style) { Style = style; Save(e => e.PutInt("soundStyle", style)); ApplySound(); }
    public static void SetViewMode(int m) { ViewMode = m; Save(e => e.PutInt("viewMode", m)); }
    public static void SetCyberLayers(string l) { CyberLayers = l; Save(e => e.PutString("cyberLayers", l)); }
    public static void SetKaraokeFolder(string dir) { KaraokeFolder = dir; Save(e => e.PutString("karaokeFolder", dir)); }
    /// <summary>[hoot]에서 목록 폴더를 고름 (다음에 [hoot]를 누르면 이것부터).</summary>
    public static void PickHootFolder(string dir) { hootLast = dir; Save(e => e.PutString("hootFolder", dir)); }

    /// <summary>목록 폴더 더하기 (이미 있으면 그대로). 더한 개수.</summary>
    public static int AddHootFolders(IEnumerable<string> dirs)
    {
        int n = 0;
        foreach (var d in dirs) if (!HootFolders.Contains(d)) { HootFolders.Add(d); n++; }
        if (n > 0) SaveHootFolders();
        return n;
    }

    public static void RemoveHootFolder(string dir) { if (HootFolders.Remove(dir)) SaveHootFolders(); }

    /// <summary>목록 폴더 순서 바꾸기 (-1 = 위로, 1 = 아래로).</summary>
    public static void MoveHootFolder(string dir, int delta)
    {
        int i = HootFolders.IndexOf(dir), j = i + delta;
        if (i < 0 || j < 0 || j >= HootFolders.Count) return;
        HootFolders.RemoveAt(i);
        HootFolders.Insert(j, dir);
        SaveHootFolders();
    }

    private static void SaveHootFolders() { string v = string.Join("|", HootFolders); Save(e => e.PutString("hootFolders", v)); }

    public static void SetResourceFolder(string dir)
    {
        ResourceFolder = dir;
        Save(e => e.PutString("resourceFolder", dir));
        AppEnv.ApplyResourceFolder();
    }

    /// <summary>resource 파일 하나의 실제 경로: 사용자 폴더에 있으면 그것 (대소문자 무시), 없으면 APK에 든 것.</summary>
    public static string ResourceFile(string name, out bool user)
    {
        user = false;
        string dir = ResourceFolder;
        try
        {
            if (!string.IsNullOrEmpty(dir) && Directory.Exists(dir))
            {
                var f = Directory.GetFiles(dir).FirstOrDefault(x => string.Equals(Path.GetFileName(x), name, StringComparison.OrdinalIgnoreCase));
                if (f != null) { user = true; return f; }
            }
        }
        catch (Exception) { }
        return Path.Combine(AppEnv.ResourceDir, name);
    }

    private static void Save(Action<ISharedPreferencesEditor> set)
    {
        if (prefs != null)
        {
            var e = prefs.Edit();
            set(e);
            e.Apply();
        }
        Changed?.Invoke();
    }
}
