using System;
using System.Collections.Generic;
using System.Linq;
using AdlibComposer.Audio;
using AdlibComposer.Core;
using AdlibComposer.Player;
using Android.Content;
using Android.Graphics;
using Android.Views;
using Android.Widget;

namespace AdlibComposer.Droid;

/// <summary>
/// 가로 화면 재생 데크 = Windows Jukebox 배치 · 모양 (밝은 바탕 · 흰 상자 · 테두리 버튼, 안드로이드 기본 뷰 + 직접 그리기, 외부 라이브러리 없음).
/// v4.0.5: Windows v4.0.2 데크 배치를 따른다:
/// <code>
///   [소리 막대 · 🎤 노래방 · 🎹 Piano · ⚙ 설정]
///   [1. 곡 정보: 제목 · 형식 · 게임 정보 | 상태 · 가사 파일 · 알림]
///   [2. 피아노롤 · 세로 음량 막대 / 4. 재생 상자 | 3. 채널 믹서]
///      4. 재생 상자 = Windows와 같은 두 줄 (v4.0.6, 버튼은 아이콘만 크게):
///         ⏮ ⏪ ▶ ■ ⏩ ⏭ | → 다음 곡 자동 · 🔁 반복
///         속도 − 값 + · 키 ♭ 값 ♯ · 볼륨 − 값 + · ↺ 초기화
///   [5. 지금 시간 · 진행 막대 · 곡 전체 | 6. 템포 · 속도 · 키 · 볼륨]
///   [7. 가사]
///   [8. 건반 C0 ~ B8: 채널마다 울리는 음을 채널 색으로]
/// </code>
/// [🎤 노래방] (Windows v4.0.4 노래방 페이지): 곡 정보 · 가운데 · 가사 · 건반 대신 탭 [노래방 | 노래방 (Cyberpunk)] + 그림 · 네온 화면,
/// 그 아래 진행 막대 · 재생 상자 (같은 재생기라 오가도 곡이 이어진다).
/// 표시 방식 단추 (Implay · Ocplay · 노래방 · 노래방 (Cyberpunk))는 세로 화면에만 있다.
/// 세로 화면은 MainActivity의 기존 데크를 그대로 쓴다.
/// </summary>
internal sealed class WideDeck : LinearLayout
{
    // 색 = Windows 프로그램의 밝은 모양 (회색 바탕 · 흰 상자 · 진한 글자 · 청록 강조)
    internal static readonly Color Back = Color.ParseColor("#F0F0F0");
    internal static readonly Color Panel = Color.ParseColor("#FFFFFF");
    internal static readonly Color Inset = Color.ParseColor("#FFFFFF");
    internal static readonly Color Text = Color.ParseColor("#1B1B1B");
    internal static readonly Color Muted = Color.ParseColor("#6E6E6E");
    internal static readonly Color Lcd = Color.ParseColor("#12857A");
    internal static readonly Color Accent = Color.ParseColor("#26A69A");
    internal static readonly Color Warn = Color.ParseColor("#D14B3D");
    internal static readonly Color MeterOff = Color.ParseColor("#E1E1E1");

    /// <summary>채널 색 = Windows 보이스 색 기본값 (11색, 넘으면 돌려 씀).</summary>
    internal static readonly Color[] VoiceColors =
    {
        Color.Rgb(38, 166, 154), Color.Rgb(66, 133, 244), Color.Rgb(234, 88, 76), Color.Rgb(244, 180, 0),
        Color.Rgb(142, 106, 216), Color.Rgb(246, 128, 38), Color.Rgb(52, 168, 83), Color.Rgb(222, 84, 148),
        Color.Rgb(0, 151, 199), Color.Rgb(141, 110, 99), Color.Rgb(120, 132, 148),
    };
    internal static Color VoiceColor(int v) { return VoiceColors[((v % VoiceColors.Length) + VoiceColors.Length) % VoiceColors.Length]; }

    /// <summary>재생 묶음 (곡 열기 중이면 busy → 조작하지 않음).</summary>
    private readonly Func<bool> busy;
    private JukeboxSession S { get { return AppEnv.Session; } }

    public event Action PrevSong, NextSong, PlayPause, StopPressed;

    public readonly ToggleButton AutoNext, Repeat;
    private readonly TextView statusLine, statusRow, titleText, infoText, detailText, posText, lenText, speedValue, keyValue, volValue, noteText, readoutText;
    private readonly LinearLayout info, middle, leftCol, ctl, karaokeArea;
    private readonly FrameLayout karaokeCtlSlot;
    private readonly Button karaokeButton;
    private readonly Button[] karaokeTabs = new Button[2];
    private int karaokeTab;
    private readonly Button playButton;
    private readonly SeekBar seek;
    private readonly KeyboardView keys;
    public bool SeekDragging { get; private set; }

    public WideDeck(Context c, Func<bool> busy) : base(c)
    {
        this.busy = busy;
        Orientation = Orientation.Vertical;
        SetBackgroundColor(Back);
        SetPadding(Dp(8), Dp(4), Dp(8), Dp(6));

        // ---------------------------------------------------------------- 맨 위 막대: 모노 · 음색 · 스피커 | 소리 | 노래방 · Piano · 설정 (Windows ControlBar)
        var bar = new FlowRow(c, Dp(12), Dp(0));
        syncSound = SoundControls.Add(c, bar);
        karaokeButton = Win.Button(c, "🎤 노래방", delegate { SetKaraoke(!KaraokeOn); });   // Windows 페이지 메뉴의 노래방 (Jukebox와 같은 재생기)
        bar.AddView(karaokeButton);
        bar.AddView(Win.Button(c, "🎹 Piano", delegate { PianoRequested?.Invoke(); }));   // 터치 건반 (PianoActivity)
        bar.AddView(Win.Button(c, "⚙ 설정", delegate { SettingsRequested?.Invoke(); }));
        AddView(bar, new LayoutParams(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.WrapContent) { BottomMargin = Dp(4) });

        // ---------------------------------------------------------------- 1. 곡 정보 (가로 전체): 제목 · 형식 · 게임 정보 | 상태 · 가사 파일 · 알림
        info = Win.Box(c, Orientation.Horizontal);
        var infoL = new LinearLayout(c) { Orientation = Orientation.Vertical };
        var infoR = new LinearLayout(c) { Orientation = Orientation.Vertical };
        statusRow = Mono(c, 12, Text);
        statusRow.SetSingleLine(true);
        statusRow.Ellipsize = Android.Text.TextUtils.TruncateAt.End;
        titleText = Label(c, 18, Accent, true);
        titleText.SetSingleLine(true);
        titleText.Ellipsize = Android.Text.TextUtils.TruncateAt.End;
        titleText.Gravity = GravityFlags.Center;
        infoText = Mono(c, 12, Text);
        infoText.Gravity = GravityFlags.Center;
        detailText = Mono(c, 12, Muted);
        detailText.Gravity = GravityFlags.Center;
        statusLine = Label(c, 12, Color.ParseColor("#B26A00"), false);
        statusLine.Visibility = ViewStates.Gone;
        noteText = Label(c, 11, Muted, false);
        noteText.Text = "믹서: 왼쪽 칸 = 켜기/끄기 · 길게 = 그 채널만 · − + = 채널 음높이";
        lyricsFileText = Label(c, 12, Muted, false);
        AddRow(infoL, Win.Field(titleText));
        AddRow(infoL, Win.Field(infoText));
        AddRow(infoL, Win.Field(detailText));
        AddRow(infoR, Win.Field(statusRow));
        AddRow(infoR, lyricsFileText);
        AddRow(infoR, statusLine);
        AddRow(infoR, noteText);
        info.AddView(infoL, new LayoutParams(0, ViewGroup.LayoutParams.WrapContent, 1.6f) { RightMargin = Dp(8) });
        info.AddView(infoR, new LayoutParams(0, ViewGroup.LayoutParams.WrapContent, 1));
        AddView(info, new LayoutParams(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.WrapContent) { BottomMargin = Dp(6) });

        // ---------------------------------------------------------------- 2 · 4. 악보 + 음량 / 재생 상자 (왼쪽) | 3. 채널 믹서 (오른쪽)
        stage = new JukeboxStage(c, busy, 0, true);
        middle = new LinearLayout(c) { Orientation = Orientation.Horizontal };
        leftCol = new LinearLayout(c) { Orientation = Orientation.Vertical };
        leftCol.AddView(stage.ScoreBox, new LayoutParams(ViewGroup.LayoutParams.MatchParent, 0, 1) { BottomMargin = Dp(6) });

        // 4. 재생 상자 = Windows 재생 상자와 같은 두 줄 (v4.0.6: 버튼은 글자 없이 아이콘만 크게, 이름 = 길게 누르면 풍선 도움말)
        ctl = Win.Box(c);
        // 1줄: 이전 곡 · 뒤로 5초 · 재생/일시정지 · 정지 · 앞으로 5초 · 다음 곡 | 다음 곡 자동 · 반복
        playButton = Win.IconButton(c, "▶", "재생 / 일시정지", delegate { PlayPause?.Invoke(); }, true);
        AutoNext = Win.IconToggle(c, "→", "다음 곡 자동", false);
        Repeat = Win.IconToggle(c, "🔁", "반복 재생", false);
        ctl.AddView(Win.IconRow(c, true,
            Win.IconButton(c, "⏮", "이전 곡", delegate { PrevSong?.Invoke(); }),
            Win.IconButton(c, "⏪", "뒤로 5초", delegate { if (!busy()) S.SeekBy(-5); }),
            playButton,
            Win.IconButton(c, "■", "정지", delegate { StopPressed?.Invoke(); }),
            Win.IconButton(c, "⏩", "앞으로 5초", delegate { if (!busy()) S.SeekBy(5); }),
            Win.IconButton(c, "⏭", "다음 곡", delegate { NextSong?.Invoke(); }),
            Win.Separator(c), AutoNext, Repeat));
        // 2줄: 속도 · 키 · 볼륨 · 초기화
        var row2 = new List<View>();
        row2.AddRange(Stepper(c, "속도", "−", "+", "재생 속도 50% ~ 200%", out speedValue, d => { if (!busy()) S.SetSpeed(Math.Round(S.Options.Speed * 100 + d * 5) / 100.0); }));
        row2.AddRange(Stepper(c, "키", "♭", "♯", "키: ♭ 낮게 (남성) / ♯ 높게 (여성), 반음 단위", out keyValue, d => { if (!busy()) S.SetKey(S.Options.Transpose + d); }));
        row2.AddRange(Stepper(c, "볼륨", "−", "+", "볼륨", out volValue, d => { if (!busy()) S.SetGain(Math.Round(S.Options.Gain * 10 + d) / 10.0); }));
        row2.Add(Win.IconButton(c, "↺", "초기화: 속도 · 키 · 볼륨", delegate { if (!busy()) S.ResetAdjustments(); }));
        var adjust = Win.IconRow(c, true, row2.ToArray());
        adjust.SetPadding(0, Dp(4), 0, 0);
        ctl.AddView(adjust);
        leftCol.AddView(ctl, new LayoutParams(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.WrapContent));

        middle.AddView(leftCol, new LayoutParams(0, ViewGroup.LayoutParams.MatchParent, 46) { RightMargin = Dp(6) });
        middle.AddView(stage.MixerBox, new LayoutParams(0, ViewGroup.LayoutParams.MatchParent, 54));
        AddView(middle, new LayoutParams(ViewGroup.LayoutParams.MatchParent, 0, 1) { BottomMargin = Dp(6) });

        // ---------------------------------------------------------------- 노래방 화면 (Windows v4.0.4): 탭 [노래방 | 노래방 (Cyberpunk)] + 그림 · 네온 화면 (곡 정보 · 가운데 대신)
        karaokeArea = new LinearLayout(c) { Orientation = Orientation.Vertical, Visibility = ViewStates.Gone };
        var tabs = new LinearLayout(c) { Orientation = Orientation.Horizontal };
        for (int i = 0; i < karaokeTabs.Length; i++)
        {
            int t = i;
            karaokeTabs[i] = Win.Button(c, JukeboxPrefs.ViewModeNames[JukeboxPrefs.Karaoke + i], delegate { SetKaraokeTab(t); }, false, 15);
            tabs.AddView(karaokeTabs[i], new LayoutParams(0, ViewGroup.LayoutParams.WrapContent, 1) { RightMargin = i == 0 ? Dp(4) : 0 });
        }
        karaokeArea.AddView(tabs, new LayoutParams(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.WrapContent) { BottomMargin = Dp(6) });
        var screen = new FrameLayout(c);
        screen.AddView(stage.KaraokeBox, new FrameLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.MatchParent));
        screen.AddView(stage.CyberBox, new FrameLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.MatchParent));
        karaokeArea.AddView(screen, new LayoutParams(ViewGroup.LayoutParams.MatchParent, 0, 1));
        AddView(karaokeArea, new LayoutParams(ViewGroup.LayoutParams.MatchParent, 0, 1) { BottomMargin = Dp(6) });

        // ---------------------------------------------------------------- 5 · 6. 지금 시간 · 진행 막대 · 곡 전체 | 템포 · 속도 · 키 · 볼륨
        var seekRow = Win.Box(c, Orientation.Horizontal);
        seekRow.SetGravity(GravityFlags.CenterVertical);
        posText = Mono(c, 13, Lcd);
        lenText = Mono(c, 13, Lcd);
        posText.Text = lenText.Text = "00:00";
        readoutText = Mono(c, 13, Lcd);
        seek = new SeekBar(c) { Max = 1000 };
        seek.StartTrackingTouch += delegate { SeekDragging = true; };
        seek.StopTrackingTouch += delegate
        {
            SeekDragging = false;
            if (!busy() && S.HasSong) S.Seek(seek.Progress / 1000.0 * S.LengthSeconds);
        };
        seek.ProgressChanged += (o, e) => { if (e.FromUser) posText.Text = Clock(e.Progress / 1000.0 * S.LengthSeconds); };
        seekRow.AddView(Win.Field(posText));
        seekRow.AddView(seek, new LayoutParams(0, ViewGroup.LayoutParams.WrapContent, 1));
        seekRow.AddView(Win.Field(lenText));
        seekRow.AddView(Win.Field(readoutText), new LayoutParams(ViewGroup.LayoutParams.WrapContent, ViewGroup.LayoutParams.WrapContent) { LeftMargin = Dp(10) });
        AddView(seekRow, new LayoutParams(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.WrapContent) { BottomMargin = Dp(6) });
        // 노래방 화면에서는 재생 상자를 진행 막대 아래로 옮긴다
        karaokeCtlSlot = new FrameLayout(c) { Visibility = ViewStates.Gone };
        AddView(karaokeCtlSlot, new LayoutParams(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.WrapContent));

        // ---------------------------------------------------------------- 7. 가사 · 8. 건반
        AddView(stage.LyricsBox, new LayoutParams(ViewGroup.LayoutParams.MatchParent, Dp(68)) { BottomMargin = Dp(6) });
        keys = new KeyboardView(c);
        AddView(keys, new LayoutParams(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.WrapContent));

        JukeboxPrefs.Changed += () => syncSound();
    }

    private void AddRow(LinearLayout box, View v)
    {
        box.AddView(v, new LayoutParams(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.WrapContent) { BottomMargin = Dp(3) });
    }

    public event Action SettingsRequested;
    /// <summary>[🎹 Piano]: 터치 건반 화면.</summary>
    public event Action PianoRequested;
    private readonly Action syncSound;
    private readonly TextView lyricsFileText;
    private readonly JukeboxStage stage;

    /// <summary>노래방 그림 폴더 설정이 바뀐 뒤.</summary>
    public void ReloadKaraoke() { stage.ReloadKaraoke(); }

    /// <summary>노래방 화면인가 (false = 데크).</summary>
    public bool KaraokeOn { get { return stage.WideKaraoke >= 0; } }

    /// <summary>데크 ↔ 노래방: 재생 상자를 그 화면으로 옮기고 나머지 칸을 바꿔 보인다 (재생은 그대로).</summary>
    public void SetKaraoke(bool on)
    {
        if (on == KaraokeOn) return;
        var deckRows = on ? ViewStates.Gone : ViewStates.Visible;
        info.Visibility = middle.Visibility = keys.Visibility = deckRows;
        if (on) { leftCol.RemoveView(ctl); karaokeCtlSlot.AddView(ctl); }
        else { karaokeCtlSlot.RemoveView(ctl); leftCol.AddView(ctl, new LayoutParams(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.WrapContent)); }
        karaokeArea.Visibility = karaokeCtlSlot.Visibility = on ? ViewStates.Visible : ViewStates.Gone;
        stage.WideKaraoke = on ? karaokeTab : -1;   // 가사 칸도 여기서 (노래방은 화면 안에 가사)
        Win.SetAccent(karaokeButton, on);
        for (int i = 0; i < karaokeTabs.Length; i++) Win.SetAccent(karaokeTabs[i], i == karaokeTab);
    }

    /// <summary>노래방 화면 탭: 0 = 노래방 (그림 + 가사), 1 = 노래방 (Cyberpunk).</summary>
    private void SetKaraokeTab(int t)
    {
        karaokeTab = t;
        for (int i = 0; i < karaokeTabs.Length; i++) Win.SetAccent(karaokeTabs[i], i == t);
        if (KaraokeOn) stage.WideKaraoke = t;
    }

    // ================================================================ 갱신 (MainActivity.Refresh가 부른다)

    /// <summary>상태 글 (여는 중 · zip 푸는 중 · 오류). 빈 글이면 숨김.</summary>
    public void SetStatus(string text)
    {
        statusLine.Text = text ?? "";
        statusLine.Visibility = string.IsNullOrEmpty(text) ? ViewStates.Gone : ViewStates.Visible;
    }

    /// <param name="load">렌더 부하 글 (재생 중일 때), 상태 줄 끝에.</param>
    public void Update(string load)
    {
        var s = S;
        bool playing = s.State == PlayState.Playing;

        titleText.Text = s.HasSong ? s.Title : "곡을 고르세요";
        string sound = s.SoundText;
        infoText.Text = s.HasSong ? s.Info + (sound.Length > 0 && (s.ChipSynth || s.Kind == SongKind.Midi) ? " → " + sound : "") : "☰ 목록에서 곡을 누르면 재생합니다";
        detailText.Text = s.Detail;
        detailText.Visibility = s.Detail.Length > 0 ? ViewStates.Visible : ViewStates.Gone;
        bool lyricKind = s.Kind == SongKind.Adlib || s.Kind == SongKind.Sop;
        lyricsFileText.Text = "가사  " + (s.LyricsText ?? "없음");
        lyricsFileText.Visibility = lyricKind ? ViewStates.Visible : ViewStates.Gone;

        double len = s.LengthSeconds, pos = s.PositionSeconds;
        string state = playing ? "▶ 재생 중" : s.State == PlayState.Paused ? "❚❚ 일시정지" : s.State == PlayState.Stopped ? "■ 정지" : "";
        double bpm = s.Bpm;
        statusRow.Text = (state.Length > 0 ? state + "    " : "") + Clock(pos) + " / " + Clock(len) + (string.IsNullOrEmpty(load) ? "" : "    " + load);
        readoutText.Text = (bpm > 0 ? "♩=" + Math.Round(bpm) : "♩=—") + "  속도 " + Percent(s.Options.Speed) + "  키 " + KeyText(s.Options.Transpose) + "  볼륨 " + Percent(s.Options.Gain);
        lenText.Text = Clock(len);
        if (!SeekDragging)
        {
            seek.Progress = len > 0 ? (int)(pos / len * 1000) : 0;
            posText.Text = Clock(pos);
        }
        seek.Enabled = s.HasSong;
        playButton.Text = playing ? "❚❚" : "▶";
        speedValue.Text = Percent(s.Options.Speed);
        keyValue.Text = KeyText(s.Options.Transpose);
        volValue.Text = Percent(s.Options.Gain);

        // 표시 묶음 (가사 · 믹서 · 표시 방식) + 건반
        stage.Update();
        keys.Lit.Clear();
        foreach (var kv in stage.Lit) keys.Lit[kv.Key] = kv.Value;
        keys.Invalidate();
    }

    // ================================================================ 작은 도우미

    private static string Percent(double x) { return (int)Math.Round(x * 100) + "%"; }
    internal static string KeyText(int semis) { return semis == 0 ? "±0" : semis > 0 ? "+" + semis : "−" + (-semis); }

    internal static string Clock(double sec)
    {
        int t = (int)Math.Max(0, sec);
        return (t / 60).ToString("00") + ":" + (t % 60).ToString("00");
    }

    private int Dp(int v) { return (int)(v * Resources.DisplayMetrics.Density + 0.5f); }

    private static TextView Label(Context c, float size, Color color, bool bold)
    {
        var t = new TextView(c) { TextSize = size };
        t.SetTextColor(color);
        if (bold) t.SetTypeface(Typeface.Default, TypefaceStyle.Bold);
        return t;
    }

    /// <summary>고정폭 글자 (Windows Jukebox의 상태 · 정보 칸처럼).</summary>
    private static TextView Mono(Context c, float size, Color color)
    {
        var t = new TextView(c) { TextSize = size };
        t.SetTextColor(color);
        t.SetTypeface(Typeface.Monospace, TypefaceStyle.Normal);
        return t;
    }

    /// <summary>이름 [−] 값 [+] (Windows 재생 상자의 속도 · 키 · 볼륨): 한 줄에 펼쳐 넣을 칸들 (<see cref="Win.IconRow"/>). 세로 데크도 쓴다.</summary>
    internal static View[] Stepper(Context c, string caption, string minus, string plus, string tip, out TextView value, Action<int> step)
    {
        value = Win.ValueField(c);
        if (OperatingSystem.IsAndroidVersionAtLeast(26)) value.TooltipText = tip;
        return new View[]
        {
            Win.Caption(c, caption),
            Win.IconButton(c, minus, tip, delegate { step(-1); }),
            value,
            Win.IconButton(c, plus, tip, delegate { step(1); }),
        };
    }
}

/// <summary>줄 바꿈 배치: 자식을 가로로 놓다가 넓이가 모자라면 다음 줄로 (Windows FlowLayoutPanel처럼).</summary>
internal sealed class FlowRow : ViewGroup
{
    private readonly int hGap, vGap;

    public FlowRow(Context c, int hGap, int vGap) : base(c) { this.hGap = hGap; this.vGap = vGap; }

    protected override void OnMeasure(int widthMeasureSpec, int heightMeasureSpec)
    {
        int maxW = MeasureSpec.GetSize(widthMeasureSpec) - PaddingLeft - PaddingRight;
        int x = 0, y = 0, lineH = 0, usedW = 0;
        for (int i = 0; i < ChildCount; i++)
        {
            var ch = GetChildAt(i);
            if (ch.Visibility == ViewStates.Gone) continue;
            ch.Measure(MeasureSpec.MakeMeasureSpec(maxW, MeasureSpecMode.AtMost), MeasureSpec.MakeMeasureSpec(0, MeasureSpecMode.Unspecified));
            int cw = ch.MeasuredWidth, chh = ch.MeasuredHeight;
            if (x > 0 && x + cw > maxW) { y += lineH + vGap; x = 0; lineH = 0; }
            x += cw + hGap;
            usedW = Math.Max(usedW, x - hGap);
            lineH = Math.Max(lineH, chh);
        }
        int w = MeasureSpec.GetMode(widthMeasureSpec) == MeasureSpecMode.Exactly ? MeasureSpec.GetSize(widthMeasureSpec) : usedW + PaddingLeft + PaddingRight;
        SetMeasuredDimension(w, y + lineH + PaddingTop + PaddingBottom);
    }

    protected override void OnLayout(bool changed, int l, int t, int r, int b)
    {
        int maxW = r - l - PaddingLeft - PaddingRight;
        int x = 0, y = 0, lineH = 0;
        for (int i = 0; i < ChildCount; i++)
        {
            var ch = GetChildAt(i);
            if (ch.Visibility == ViewStates.Gone) continue;
            int cw = ch.MeasuredWidth, chh = ch.MeasuredHeight;
            if (x > 0 && x + cw > maxW) { y += lineH + vGap; x = 0; lineH = 0; }
            ch.Layout(PaddingLeft + x, PaddingTop + y, PaddingLeft + x + cw, PaddingTop + y + chh);
            x += cw + hGap;
            lineH = Math.Max(lineH, chh);
        }
    }
}

/// <summary>믹서 한 줄의 표시값.</summary>
internal sealed class MixerRow
{
    public string Label = "", Instrument;
    public bool Used, Found = true, Muted;
    public int Note = -1, Pitch;
    public float Level;
    public Color Color;
}

/// <summary>
/// 채널 믹서 (Windows ChannelMixer 배치): 채널마다 한 줄 [켜기/끄기 칸] [번호] [악기 + 울리는 음] [음량 막대 40칸] [− 음높이 +].
/// 칸 누르기 = 켜기/끄기, 길게 누르기 = 그 채널만 (솔로), − + = 채널 음높이. 줄이 넘치면 위아래로 끌어 넘긴다.
/// </summary>
internal sealed class MixerView : View
{
    public readonly List<MixerRow> Rows = new List<MixerRow>();
    private readonly JukeboxStage deck;
    private readonly GestureDetector gestures;
    private readonly Paint paint = new Paint(PaintFlags.AntiAlias);
    private readonly float d;
    private float scroll;
    private const int Segments = 40;

    public MixerView(Context c, JukeboxStage deck) : base(c)
    {
        this.deck = deck;
        d = c.Resources.DisplayMetrics.Density;
        gestures = new GestureDetector(c, new Listener(this));
        Background = Win.Rect(c, WideDeck.Panel, Win.Border);
    }

    private float RowH { get { return 36 * d; } }
    private float Gap { get { return 3 * d; } }
    private float Pad { get { return 6 * d; } }
    private float ContentH { get { return Pad * 2 + Rows.Count * (RowH + Gap); } }

    private struct Cols { public RectF Box, Select, Label, Inst, Meter, Minus, Pitch, Plus; }

    private Cols RowCols(int i)
    {
        var c = new Cols();
        float top = Pad + i * (RowH + Gap) - scroll;
        c.Box = new RectF(Pad, top, Width - Pad, top + RowH);
        float y = top + 4 * d, h = RowH - 8 * d, bottom = y + h;
        float right = c.Box.Right - 5 * d;
        float bw = 34 * d;
        c.Plus = new RectF(right - bw, y, right, bottom); right -= bw + 2 * d;
        c.Pitch = new RectF(right - 48 * d, y, right, bottom); right -= 48 * d + 2 * d;
        c.Minus = new RectF(right - bw, y, right, bottom); right -= bw + 8 * d;
        float x = c.Box.Left + 5 * d;
        c.Select = new RectF(x, y, x + h, bottom); x += h + 6 * d;
        c.Label = new RectF(x, y, x + 36 * d, bottom); x += 38 * d;
        float instW = Math.Max(90 * d, Math.Min(260 * d, right - x - 100 * d));
        c.Inst = new RectF(x, y, x + instW, bottom); x += instW + 8 * d;
        c.Meter = right - x >= 60 * d ? new RectF(x, y, right, bottom) : new RectF(x, y, x, bottom);
        return c;
    }

    protected override void OnDraw(Canvas canvas)
    {
        base.OnDraw(canvas);
        scroll = Math.Max(0, Math.Min(Math.Max(0, ContentH - Height), scroll));
        paint.TextSize = 14 * d;
        paint.SetTypeface(Typeface.Create(Typeface.Monospace, TypefaceStyle.Bold));
        if (Rows.Count == 0)
        {
            paint.Color = WideDeck.Muted;
            paint.TextAlign = Paint.Align.Center;
            canvas.DrawText("채널 믹서 — 곡을 재생하면 채널마다 악기 · 음 · 음량이 보입니다", Width / 2f, Height / 2f, paint);
            paint.TextAlign = Paint.Align.Left;
            return;
        }
        for (int i = 0; i < Rows.Count; i++)
        {
            var c = RowCols(i);
            if (c.Box.Bottom < 0 || c.Box.Top > Height) continue;
            var row = Rows[i];
            bool playing = row.Note >= 0 && !row.Muted;
            Win.DrawField(canvas, paint, c.Box, row.Muted ? Color.ParseColor("#F6F6F6") : WideDeck.Panel, Win.Border);

            // 켜기/끄기 칸: 켜짐 = 채널 색 (울리면 밝게, 쉬면 옅게), 끔 = 회색 + OFF
            Color sel = row.Muted ? WideDeck.MeterOff : playing ? row.Color : Blend(row.Color, Color.White, row.Used ? 0.35f : 0.7f);
            Fill(canvas, c.Select, sel);
            if (row.Muted) CenterText(canvas, c.Select, "OFF", WideDeck.Warn, 10 * d);
            CenterText(canvas, c.Label, row.Label, row.Used ? WideDeck.Text : WideDeck.Muted, 14 * d);

            // 악기 (찾지 못한 악기는 빨강 + 취소선, 안 쓰는 채널은 흐리게) + 오른쪽에 울리는 음
            Win.DrawField(canvas, paint, c.Inst, Win.FieldFace, Win.Border);
            string inst = string.IsNullOrEmpty(row.Instrument) ? "—" : row.Instrument.ToUpperInvariant();
            string note = row.Note >= 0 ? NoteHelper.Name(row.Note) : "";
            paint.TextSize = 13 * d;
            float noteW = note.Length > 0 ? paint.MeasureText(note) + 6 * d : 0;
            float nameW = c.Inst.Width() - 10 * d - noteW;
            string shown = Ellipsize(inst, nameW);
            paint.Color = !row.Used ? WideDeck.Muted : row.Found ? WideDeck.Text : WideDeck.Warn;
            float baseY = c.Inst.CenterY() - (paint.Ascent() + paint.Descent()) / 2;
            canvas.DrawText(shown, c.Inst.Left + 5 * d, baseY, paint);
            if (row.Used && !row.Found && !string.IsNullOrEmpty(row.Instrument))
                canvas.DrawLine(c.Inst.Left + 5 * d, c.Inst.CenterY(), c.Inst.Left + 5 * d + paint.MeasureText(shown), c.Inst.CenterY(), paint);
            if (noteW > 0)
            {
                paint.Color = WideDeck.Lcd;
                canvas.DrawText(note, c.Inst.Right - noteW, baseY, paint);
            }

            if (c.Meter.Width() > 0) DrawMeter(canvas, c.Meter, row.Muted ? 0 : row.Level);

            // 음높이 [−] +00 [+]
            Win.DrawField(canvas, paint, c.Minus, Win.ButtonFace, Win.ButtonBorder);
            Win.DrawField(canvas, paint, c.Plus, Win.ButtonFace, Win.ButtonBorder);
            Win.DrawField(canvas, paint, c.Pitch, Win.FieldFace, Win.Border);
            CenterText(canvas, c.Minus, "−", WideDeck.Text, 16 * d);
            CenterText(canvas, c.Plus, "+", WideDeck.Text, 16 * d);
            string pt = (row.Pitch < 0 ? "−" : "+") + Math.Abs(row.Pitch).ToString("00");
            CenterText(canvas, c.Pitch, pt, row.Pitch != 0 ? WideDeck.Warn : WideDeck.Lcd, 13 * d);
        }
    }

    /// <summary>40칸 막대: 켜진 칸 = 청록 (끝 20%는 짙게), 꺼진 칸 = 어두운 회색.</summary>
    private void DrawMeter(Canvas canvas, RectF r, float level)
    {
        Win.DrawField(canvas, paint, r, Win.FieldFace, Win.Border);
        float gap = 2 * d;
        float inX = r.Left + 3 * d, inW = r.Width() - 6 * d;
        float seg = (inW - gap * (Segments - 1)) / Segments;
        int lit = (int)Math.Round(Math.Max(0, Math.Min(1, level)) * Segments);
        for (int s = 0; s < Segments; s++)
        {
            float x = inX + s * (seg + gap);
            paint.Color = s < lit ? (s >= Segments * 8 / 10 ? Color.ParseColor("#1E7F76") : WideDeck.Accent) : WideDeck.MeterOff;
            canvas.DrawRect(x, r.Top + 4 * d, x + seg, r.Bottom - 4 * d, paint);
        }
    }

    private void Fill(Canvas canvas, RectF r, Color color)
    {
        paint.Color = color;
        canvas.DrawRect(r, paint);
    }

    private void CenterText(Canvas canvas, RectF r, string text, Color color, float size)
    {
        paint.TextSize = size;
        paint.Color = color;
        paint.TextAlign = Paint.Align.Center;
        canvas.DrawText(text, r.CenterX(), r.CenterY() - (paint.Ascent() + paint.Descent()) / 2, paint);
        paint.TextAlign = Paint.Align.Left;
    }

    private string Ellipsize(string s, float width)
    {
        if (paint.MeasureText(s) <= width) return s;
        while (s.Length > 1 && paint.MeasureText(s + "…") > width) s = s.Substring(0, s.Length - 1);
        return s + "…";
    }

    private static Color Blend(Color a, Color b, float t)
    {
        return Color.Rgb((int)(a.R + (b.R - a.R) * t), (int)(a.G + (b.G - a.G) * t), (int)(a.B + (b.B - a.B) * t));
    }

    public override bool OnTouchEvent(MotionEvent e)
    {
        gestures.OnTouchEvent(e);
        return true;
    }

    /// <summary>누른 곳: 줄 번호와 칸 (0 = 켜기/끄기, -1 = −, +1 = +, 2 = 그 밖).</summary>
    private int Hit(float x, float y, out int part)
    {
        part = 2;
        for (int i = 0; i < Rows.Count; i++)
        {
            var c = RowCols(i);
            if (!c.Box.Contains(x, y)) continue;
            if (c.Select.Contains(x, y) || c.Label.Contains(x, y)) part = 0;
            else if (c.Minus.Contains(x, y)) part = -1;
            else if (c.Plus.Contains(x, y)) part = 1;
            return i;
        }
        return -1;
    }

    private sealed class Listener : GestureDetector.SimpleOnGestureListener
    {
        private readonly MixerView v;
        public Listener(MixerView v) { this.v = v; }

        public override bool OnDown(MotionEvent e) { return true; }

        public override bool OnSingleTapUp(MotionEvent e)
        {
            int i = v.Hit(e.GetX(), e.GetY(), out int part);
            if (i < 0) return false;
            if (part == 0) v.deck.ToggleMute(i);
            else if (part == -1 || part == 1) v.deck.Pitch(i, part);
            v.Invalidate();
            return true;
        }

        public override void OnLongPress(MotionEvent e)
        {
            int i = v.Hit(e.GetX(), e.GetY(), out int part);
            if (i >= 0 && part == 0) { v.deck.Solo(i); v.PerformHapticFeedback(FeedbackConstants.LongPress); v.Invalidate(); }
        }

        public override bool OnScroll(MotionEvent e1, MotionEvent e2, float distanceX, float distanceY)
        {
            v.scroll = Math.Max(0, Math.Min(Math.Max(0, v.ContentH - v.Height), v.scroll + distanceY));
            v.Invalidate();
            return true;
        }
    }
}

/// <summary>건반 C0 ~ B8 (9옥타브): 울리는 건반은 채널 색으로 꽉 칠한다. 높이 = 흰 건반 넓이의 5배.</summary>
internal sealed class KeyboardView : View
{
    public readonly Dictionary<int, Color> Lit = new Dictionary<int, Color>();
    private const int Low = 12, High = 119, WhiteKeys = 63;
    private static readonly bool[] Black = { false, true, false, true, false, false, true, false, true, false, true, false };
    private readonly Paint paint = new Paint();

    public KeyboardView(Context c) : base(c) { Background = Win.Rect(c, WideDeck.Panel, Win.Border); }

    protected override void OnMeasure(int widthMeasureSpec, int heightMeasureSpec)
    {
        int w = MeasureSpec.GetSize(widthMeasureSpec);
        float d = Resources.DisplayMetrics.Density;
        int h = (int)Math.Max(48 * d, Math.Min(110 * d, w / (float)WhiteKeys * 5));
        SetMeasuredDimension(w, h + (int)(12 * d));
    }

    protected override void OnDraw(Canvas canvas)
    {
        base.OnDraw(canvas);
        float d = Resources.DisplayMetrics.Density;
        float pad = 6 * d;
        float left = pad, top = pad, width = Width - pad * 2, height = Height - pad * 2;
        float kw = width / WhiteKeys;
        // 건반 사이 줄 (Windows 건반처럼 흰 건반 + 회색 경계)
        paint.Color = Color.ParseColor("#9A9A9A");
        canvas.DrawRect(left - 1, top - 1, left + width, top + height + 1, paint);
        // 흰 건반
        int wi = 0;
        for (int n = Low; n <= High; n++)
        {
            if (Black[n % 12]) continue;
            float x = left + wi * kw;
            paint.Color = Lit.TryGetValue(n, out var col) ? col : Color.White;
            canvas.DrawRect(x, top, x + kw - 1, top + height, paint);
            if (n % 12 == 0 && !Lit.ContainsKey(n))
            {
                paint.Color = Color.ParseColor("#808080");
                paint.TextSize = Math.Min(11 * d, kw * 0.8f);
                paint.TextAlign = Paint.Align.Center;
                canvas.DrawText("C" + (n / 12 - 1), x + kw / 2, top + height - 3 * d, paint);
                paint.TextAlign = Paint.Align.Left;
            }
            wi++;
        }
        // 검은 건반 (흰 건반 경계 위에)
        wi = 0;
        for (int n = Low; n <= High; n++)
        {
            if (!Black[n % 12]) { wi++; continue; }
            float x = left + wi * kw - kw * 0.32f;
            paint.Color = Lit.TryGetValue(n, out var col) ? col : Color.ParseColor("#1A1A1A");
            canvas.DrawRect(x, top, x + kw * 0.64f, top + height * 0.6f, paint);
        }
    }
}

/// <summary>
/// 소리 고르기 상자들 (Windows Jukebox 위 막대와 같은 것): 모노 / 스테레오 · 거친 음색 · 그 시절 스피커 · 소리 스타일.
/// 소리 스타일은 상자 하나 (Windows v2.5처럼 예전 '원래 소리 / 8-bit' · 'MIDI 신디' · '모듈'을 합침, <see cref="JukeboxPrefs.Style"/>).
/// 가로 데크 막대 · 세로 데크 · 설정 창이 같이 쓴다.
/// </summary>
internal static class SoundControls
{
    /// <summary>parent에 상자들을 넣고, 설정에 맞추는 동작을 돌려준다.</summary>
    /// <param name="compact">세로 데크: 소리 상자를 앞에 (묶음 순서만 다름).</param>
    public static Action Add(Context c, ViewGroup parent, bool compact = false)
    {
        float d = c.Resources.DisplayMetrics.Density;
        var channels = NewSpinner(c, new List<string> { "스테레오", "모노" });
        var raw = new CheckBox(c) { Text = "거친 음색" };
        var vintage = new CheckBox(c) { Text = "그 시절 스피커" };
        var style = new Spinner(c);
        var styleItems = new StyleAdapter(c, JukeboxPrefs.StyleMenu.Select(m => m.Text).ToList());   // C11: 묶음 머리글 줄 포함
        styleItems.SetDropDownViewResource(Android.Resource.Layout.SimpleSpinnerDropDownItem);
        style.Adapter = styleItems;

        var gs = Group(c);
        gs.AddView(Caption(c, "소리", d));
        gs.AddView(style);
        var gt = Group(c);
        gt.AddView(channels);
        gt.AddView(raw);
        gt.AddView(vintage);
        if (compact) { parent.AddView(gs); parent.AddView(gt); }
        else { parent.AddView(gt); parent.AddView(gs); }

        Action sync = () =>
        {
            int ch = JukeboxPrefs.Mono ? 1 : 0;
            if (channels.SelectedItemPosition != ch) channels.SetSelection(ch);
            if (raw.Checked != JukeboxPrefs.RawTone) raw.Checked = JukeboxPrefs.RawTone;
            if (vintage.Checked != JukeboxPrefs.VintageSpeaker) vintage.Checked = JukeboxPrefs.VintageSpeaker;
            int at = Array.FindIndex(JukeboxPrefs.StyleMenu, m => m.Style == JukeboxPrefs.Style);
            if (at >= 0 && style.SelectedItemPosition != at) style.SetSelection(at);
        };
        sync();
        // 설정과 같은 값이면 아무것도 안 함 (SetSelection이 뒤늦게 일으키는 이벤트도 걸러짐)
        channels.ItemSelected += (s, e) => { if ((e.Position == 1) != JukeboxPrefs.Mono) JukeboxPrefs.SetMono(e.Position == 1); };
        raw.CheckedChange += (s, e) => { if (e.IsChecked != JukeboxPrefs.RawTone) JukeboxPrefs.SetRawTone(e.IsChecked); };
        vintage.CheckedChange += (s, e) => { if (e.IsChecked != JukeboxPrefs.VintageSpeaker) JukeboxPrefs.SetVintageSpeaker(e.IsChecked); };
        style.ItemSelected += (s, e) =>
        {
            int v = e.Position >= 0 && e.Position < JukeboxPrefs.StyleMenu.Length ? JukeboxPrefs.StyleMenu[e.Position].Style : -1;
            if (v >= 0 && v != JukeboxPrefs.Style) JukeboxPrefs.SetStyle(v);
        };
        return sync;
    }

    /// <summary>소리 상자 칸 → 소리 갈래 (FileCapabilities 표): 0 원래 소리 · 1 MT-32 · 2~ 8-bit.</summary>
    internal static SoundKind KindOf(int style)
    {
        return style == JukeboxPrefs.StyleMt32 ? SoundKind.Mt32 : style >= JukeboxPrefs.StyleChip0 ? SoundKind.Chip : SoundKind.Original;
    }

    /// <summary>
    /// 소리 상자 목록 (Windows v4.0 소리 상자 · Sound 메뉴와 같이): 지금 곡에 쓸 수 없는 칸은 회색이고 고를 수 없다
    /// (칩 기록 곡 · 모듈은 원래 소리만 등, <see cref="FileCapabilities.SupportsSound"/>). 곡이 없으면 모두 고를 수 있다.
    /// </summary>
    private sealed class StyleAdapter : ArrayAdapter<string>
    {
        public StyleAdapter(Context c, List<string> items) : base(c, Android.Resource.Layout.SimpleSpinnerItem, items) { }

        private static bool Header(int position) { return position < 0 || position >= JukeboxPrefs.StyleMenu.Length || JukeboxPrefs.StyleMenu[position].Style < 0; }

        private static bool Usable(int position) { return !Header(position) && FileCapabilities.SupportsSound(AppEnv.Session.Path, KindOf(JukeboxPrefs.StyleMenu[position].Style)); }

        public override View GetView(int position, View convertView, ViewGroup parent)
        {
            var v = base.GetView(position, convertView, parent);
            if (v is TextView t) t.Text = (GetItem(position) ?? "").Trim();   // 닫힌 상자에는 들여 쓰기 없이
            return v;
        }

        public override bool AreAllItemsEnabled() { return false; }

        public override bool IsEnabled(int position) { return Usable(position); }

        public override View GetDropDownView(int position, View convertView, ViewGroup parent)
        {
            var v = base.GetDropDownView(position, convertView, parent);
            if (v is TextView t)
            {
                bool head = Header(position);
                t.SetTextColor(head ? WideDeck.Muted : Usable(position) ? WideDeck.Text : Color.ParseColor("#B0B0B0"));
                t.SetTypeface(null, head ? TypefaceStyle.Bold : TypefaceStyle.Normal);
            }
            return v;
        }
    }

    private static LinearLayout Group(Context c)
    {
        var g = new LinearLayout(c) { Orientation = Orientation.Horizontal };
        g.SetGravity(GravityFlags.CenterVertical);
        return g;
    }

    private static TextView Caption(Context c, string text, float d)
    {
        var t = new TextView(c) { Text = text, TextSize = 14 };
        t.SetTextColor(WideDeck.Muted);
        t.SetPadding((int)(10 * d), 0, (int)(2 * d), 0);
        return t;
    }

    private static Spinner NewSpinner(Context c, List<string> items)
    {
        var sp = new Spinner(c);
        var ad = new ArrayAdapter<string>(c, Android.Resource.Layout.SimpleSpinnerItem, items);
        ad.SetDropDownViewResource(Android.Resource.Layout.SimpleSpinnerDropDownItem);
        sp.Adapter = ad;
        return sp;
    }
}
