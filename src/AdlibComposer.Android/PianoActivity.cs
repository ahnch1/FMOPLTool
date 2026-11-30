using System;
using System.Collections.Generic;
using System.Linq;
using AdlibComposer.Audio;
using AdlibComposer.Core;
using AdlibComposer.Player;
using Android.App;
using Android.Content.PM;
using Android.Graphics;
using Android.OS;
using Android.Views;
using Android.Widget;

namespace AdlibComposer.Droid;

/// <summary>
/// Piano (터치 건반): Windows Piano 페이지와 같은 <see cref="PianoSession"/>.
/// 위 1/3 = 모드 (GM · MT-32 · BNK) · 드럼 · 악기 · 옥타브 · 볼륨 · 세기 + 정보, 가운데 1/3 = 친 음 악보, 아래 1/3 = 터치 건반 (여러 손가락 · 미끄러지기).
/// 소리 = Jukebox 소리 설정 (원래 소리 = OPL3 FM, 8-bit 칩), MT-32 모드는 MT-32 에뮬레이터 (ROM이 없으면 GM 대응). 블루투스 · USB 키보드도 Windows와 같은 키.
/// </summary>
[Activity(Label = "Piano", Theme = "@android:style/Theme.Material.NoActionBar", ScreenOrientation = ScreenOrientation.SensorLandscape,
    ConfigurationChanges = ConfigChanges.Orientation | ConfigChanges.ScreenSize | ConfigChanges.ScreenLayout | ConfigChanges.KeyboardHidden | ConfigChanges.Keyboard)]
public class PianoActivity : Activity
{
    private static readonly string[] ModeNames = { "GM", "MT-32", "BNK (STANDARD.BNK)" };

    private PianoSession piano;
    private Spinner modeSpin, instSpin;
    private CheckBox drumBox, sustainBox;
    private TextView octText, volText, velText, bigText, instText, soundText;
    private SeekBar volBar, velBar;
    private PianoStaffView staff;
    private PianoKeysView keys;
    private List<string> shownNames = new List<string>();
    private readonly Handler handler = new Handler(Looper.MainLooper);
    private Java.Lang.Runnable tick;
    private bool syncing, resumed;
    private int lastNote = -1;

    protected override void OnCreate(Bundle savedInstanceState)
    {
        base.OnCreate(savedInstanceState);
        AppEnv.Init(this);
        piano = new PianoSession(AppEnv.Engine);
        if (JukeboxPrefs.Mt32) piano.SetMode(PianoMode.Mt32);

        var root = new LinearLayout(this) { Orientation = Orientation.Vertical };
        root.SetBackgroundColor(WideDeck.Back);
        root.AddView(BuildTop(), new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, 0, 1));
        staff = new PianoStaffView(this, piano);
        root.AddView(staff, new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, 0, 1));
        keys = new PianoKeysView(this, piano);
        root.AddView(keys, new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, 0, 1));
        if (OperatingSystem.IsAndroidVersionAtLeast(35)) root.SetOnApplyWindowInsetsListener(new BarPadding());
        SetContentView(root);

        piano.Changed += () => RunOnUiThread(SyncControls);
        piano.NoteChanged += (n, on) => { if (on) lastNote = n; keys.Invalidate(); UpdateInfo(); };
        tick = new Java.Lang.Runnable(() =>
        {
            staff.Invalidate();
            if (resumed) handler.PostDelayed(tick, 33);
        });
        SyncControls();
    }

    private View BuildTop()
    {
        var top = new LinearLayout(this) { Orientation = Orientation.Horizontal };
        top.SetPadding(Dp(10), Dp(6), Dp(10), Dp(4));

        var scroll = new ScrollView(this);
        var rows = new FlowRow(this, Dp(12), Dp(2));
        modeSpin = NewSpinner(ModeNames.ToList());
        modeSpin.ItemSelected += (s, e) => { if (!syncing && e.Position != (int)piano.Mode) piano.SetMode((PianoMode)e.Position); };
        rows.AddView(Labeled("모드", modeSpin));
        drumBox = new CheckBox(this) { Text = "드럼 (채널 10)" };
        drumBox.SetTextColor(WideDeck.Text);
        drumBox.CheckedChange += (s, e) => { if (!syncing) piano.SetDrums(e.IsChecked); };
        rows.AddView(drumBox);
        sustainBox = new CheckBox(this) { Text = "서스테인" };
        sustainBox.SetTextColor(WideDeck.Text);
        sustainBox.CheckedChange += (s, e) => { if (!syncing) piano.SetSustain(e.IsChecked); };
        rows.AddView(sustainBox);
        instSpin = NewSpinner(new List<string> { "" });
        instSpin.ItemSelected += (s, e) => { if (!syncing) piano.SetInstrument(e.Position); };
        rows.AddView(Labeled("악기", instSpin));
        var oct = new LinearLayout(this) { Orientation = Orientation.Horizontal };
        oct.SetGravity(GravityFlags.CenterVertical);
        oct.AddView(Caption("옥타브"));
        oct.AddView(SmallButton("◀", delegate { piano.ShiftOctave(-1); }));
        octText = Caption("C4");
        octText.SetTextColor(WideDeck.Lcd);
        octText.SetTypeface(Typeface.Monospace, TypefaceStyle.Bold);
        octText.Gravity = GravityFlags.Center;
        octText.SetMinWidth(Dp(44));
        oct.AddView(octText);
        oct.AddView(SmallButton("▶", delegate { piano.ShiftOctave(1); }));
        rows.AddView(oct);
        volBar = NewSeek(127, piano.Volume, out volText);
        volBar.ProgressChanged += (o, e) => { piano.SetVolume(e.Progress); volText.Text = e.Progress.ToString(); UpdateInfo(); };
        rows.AddView(Labeled("볼륨", volBar, volText));
        velBar = NewSeek(126, piano.Velocity - 1, out velText);
        velText.Text = piano.Velocity.ToString();
        velBar.ProgressChanged += (o, e) => { piano.SetVelocity(e.Progress + 1); velText.Text = (e.Progress + 1).ToString(); UpdateInfo(); };
        rows.AddView(Labeled("세기", velBar, velText));
        rows.AddView(SmallButton("✕ 닫기", delegate { Finish(); }));
        scroll.AddView(rows);
        top.AddView(scroll, new LinearLayout.LayoutParams(0, ViewGroup.LayoutParams.MatchParent, 62));

        var info = new LinearLayout(this) { Orientation = Orientation.Vertical };
        info.SetBackgroundColor(WideDeck.Panel);
        info.SetPadding(Dp(12), Dp(6), Dp(12), Dp(6));
        bigText = Caption("—");
        bigText.TextSize = 30;
        bigText.SetTypeface(Typeface.DefaultBold, TypefaceStyle.Bold);
        bigText.SetTextColor(WideDeck.Lcd);
        bigText.SetSingleLine(true);
        info.AddView(bigText);
        instText = Caption("");
        instText.TextSize = 15;
        instText.SetTextColor(Color.White);
        instText.SetSingleLine(true);
        info.AddView(instText);
        soundText = Caption("");
        soundText.TextSize = 12;
        info.AddView(soundText);
        top.AddView(info, new LinearLayout.LayoutParams(0, ViewGroup.LayoutParams.MatchParent, 38) { LeftMargin = Dp(8) });
        return top;
    }

    // ---------------------------------------------------------------- 화면 맞춤

    private void SyncControls()
    {
        syncing = true;
        if (modeSpin.SelectedItemPosition != (int)piano.Mode) modeSpin.SetSelection((int)piano.Mode);
        drumBox.Checked = piano.Drums;
        sustainBox.Checked = piano.Sustain;
        var names = piano.InstrumentNames.ToList();
        if (!names.SequenceEqual(shownNames))
        {
            shownNames = names;
            var ad = new ArrayAdapter<string>(this, Android.Resource.Layout.SimpleSpinnerItem, names);
            ad.SetDropDownViewResource(Android.Resource.Layout.SimpleSpinnerDropDownItem);
            instSpin.Adapter = ad;
        }
        int sel = piano.InstrumentIndex;
        if (sel >= 0 && sel < names.Count && instSpin.SelectedItemPosition != sel) instSpin.SetSelection(sel);
        instSpin.Enabled = names.Count > 1;
        octText.Text = "C" + piano.Octave;
        // Spinner의 ItemSelected는 나중에 (배치 뒤) 오므로 그때도 syncing이 켜져 있도록 한 번 미룬다
        handler.Post(() => syncing = false);
        keys.Invalidate();
        UpdateInfo();
    }

    private void UpdateInfo()
    {
        var held = new List<int>();
        for (int n = 0; n < 128; n++) if (piano.IsDown(n)) held.Add(n);
        Func<int, string> name = n => piano.Drums ? PianoSession.DrumShortName(n) ?? n.ToString() : PianoSession.NoteName(n);
        bigText.Text = held.Count > 0 ? string.Join("  ", held.Select(name)) : lastNote >= 0 ? name(lastNote) : "—";
        bigText.SetTextColor(held.Count > 0 ? WideDeck.Lcd : WideDeck.Muted);
        instText.Text = piano.InstrumentName.Trim();
        soundText.Text = piano.SoundText + "\nMIDI 채널 " + (piano.Channel + 1) + " · 옥타브 C" + piano.Octave + " · 볼륨 " + piano.Volume + " · 세기 " + piano.Velocity
            + (lastNote >= 0 ? "\n" + piano.Describe(lastNote) : "");
    }

    // ---------------------------------------------------------------- 시작 / 멈춤

    protected override void OnResume()
    {
        base.OnResume();
        resumed = true;
        var s = AppEnv.Session;
        if (s.State == PlayState.Playing || s.State == PlayState.Paused) s.Stop();   // Jukebox 곡을 멈추고 건반으로
        piano.GmBank = s.PianoGmBank();
        piano.Bank = s.PianoBank();
        piano.RefreshBank();
        piano.Mt32RomFolder = s.Mt32RomFolder;
        int chip = JukeboxPrefs.Chip;
        piano.Synth = chip >= 0 ? MidiSynth.Chip : MidiSynth.Fm;
        if (chip >= 0) piano.ChipSound = JukeboxSession.ChipStyles[chip];
        string err = AppEnv.OpenAudio();
        if (err != null) Toast.MakeText(this, "오디오 장치를 열 수 없습니다: " + err, ToastLength.Long).Show();
        else piano.Start();
        handler.Post(tick);
    }

    protected override void OnPause()
    {
        resumed = false;
        handler.RemoveCallbacks(tick);
        piano.Stop();
        base.OnPause();
    }

    // ---------------------------------------------------------------- 하드웨어 키보드 (Windows와 같은 키)

    public override bool OnKeyDown(Keycode keyCode, KeyEvent e)
    {
        if (keyCode == Keycode.Space) { if (!piano.Sustain) piano.SetSustain(true); return true; }
        char ch = KeyChar(keyCode);
        if (ch != '\0' && piano.KeyDown((int)keyCode, ch)) return true;   // 자동 반복은 PianoSession이 거른다
        return base.OnKeyDown(keyCode, e);
    }

    public override bool OnKeyUp(Keycode keyCode, KeyEvent e)
    {
        if (keyCode == Keycode.Space) { piano.SetSustain(false); return true; }
        if (piano.KeyUp((int)keyCode)) return true;
        return base.OnKeyUp(keyCode, e);
    }

    private static char KeyChar(Keycode k)
    {
        int v = (int)k;
        if (v >= (int)Keycode.A && v <= (int)Keycode.Z) return (char)('A' + v - (int)Keycode.A);
        if (v >= (int)Keycode.Num0 && v <= (int)Keycode.Num9) return (char)('0' + v - (int)Keycode.Num0);
        switch (k)
        {
            case Keycode.LeftBracket: return '[';
            case Keycode.RightBracket: return ']';
            case Keycode.Comma: return ',';
            case Keycode.Period: return '.';
            case Keycode.Semicolon: return ';';
            case Keycode.Slash: return '/';
        }
        return '\0';
    }

    // ---------------------------------------------------------------- 작은 부품

    private int Dp(int v) { return (int)(v * Resources.DisplayMetrics.Density + 0.5f); }

    private TextView Caption(string text)
    {
        var t = new TextView(this) { Text = text, TextSize = 13 };
        t.SetTextColor(WideDeck.Muted);
        t.SetPadding(0, 0, Dp(6), 0);
        return t;
    }

    private View Labeled(string caption, params View[] views)
    {
        var row = new LinearLayout(this) { Orientation = Orientation.Horizontal };
        row.SetGravity(GravityFlags.CenterVertical);
        row.AddView(Caption(caption));
        foreach (var v in views)
        {
            if (v is SeekBar) row.AddView(v, new LinearLayout.LayoutParams(Dp(150), ViewGroup.LayoutParams.WrapContent));
            else row.AddView(v);
        }
        return row;
    }

    private Button SmallButton(string text, EventHandler click)
    {
        var b = new Button(this) { Text = text, TextSize = 14 };
        b.SetAllCaps(false);
        b.SetMinWidth(0);
        b.SetMinimumWidth(Dp(44));
        b.SetMinHeight(0);
        b.SetMinimumHeight(Dp(40));
        b.SetPadding(Dp(10), 0, Dp(10), 0);
        b.Click += click;
        return b;
    }

    private Spinner NewSpinner(List<string> items)
    {
        var sp = new Spinner(this);
        var ad = new ArrayAdapter<string>(this, Android.Resource.Layout.SimpleSpinnerItem, items);
        ad.SetDropDownViewResource(Android.Resource.Layout.SimpleSpinnerDropDownItem);
        sp.Adapter = ad;
        return sp;
    }

    private SeekBar NewSeek(int max, int value, out TextView label)
    {
        var sb = new SeekBar(this) { Max = max, Progress = value };
        label = Caption(value.ToString());
        label.SetTextColor(WideDeck.Text);
        label.SetMinWidth(Dp(32));
        return sb;
    }

    /// <summary>안드로이드 15+ edge-to-edge: 상태 · 내비게이션 막대만큼 안쪽 여백 (MainActivity와 같음).</summary>
    private sealed class BarPadding : Java.Lang.Object, View.IOnApplyWindowInsetsListener
    {
        public WindowInsets OnApplyWindowInsets(View v, WindowInsets insets)
        {
            if (OperatingSystem.IsAndroidVersionAtLeast(30))
            {
                var i = insets.GetInsets(WindowInsets.Type.SystemBars() | WindowInsets.Type.DisplayCutout());
                v.SetPadding(i.Left, i.Top, i.Right, i.Bottom);
            }
            return insets;
        }
    }
}

/// <summary>
/// 터치 건반: 지금 옥타브부터 2옥타브 + C (흰 건반 15개). 손가락마다 따로 (여러 음 동시), 누른 채 미끄러지면 옆 건반으로.
/// 드럼 모드면 건반마다 GM 드럼 이름 (세로 글씨).
/// </summary>
internal sealed class PianoKeysView : View
{
    private readonly PianoSession piano;
    private readonly Paint paint = new Paint(PaintFlags.AntiAlias);

    public PianoKeysView(Android.Content.Context c, PianoSession piano) : base(c)
    {
        this.piano = piano;
        SetBackgroundColor(WideDeck.Back);
    }

    private int Low { get { return piano.BaseNote; } }
    private int High { get { return Math.Min(127, piano.BaseNote + 24); } }

    private void KeyRects(Dictionary<int, RectF> white, Dictionary<int, RectF> black)
    {
        float d = Resources.DisplayMetrics.Density;
        float top = 4 * d, bottom = Height - 4 * d, left = 4 * d;
        int whites = 0;
        for (int n = Low; n <= High; n++) if (!NoteHelper.IsBlack(n)) whites++;
        float w = (Width - 8 * d) / Math.Max(1, whites);
        float x = left;
        for (int n = Low; n <= High; n++)
        {
            if (NoteHelper.IsBlack(n)) continue;
            white[n] = new RectF(x, top, x + w, bottom);
            x += w;
        }
        float bw = w * 0.6f, bh = (bottom - top) * 0.6f;
        for (int n = Low; n <= High; n++)
            if (NoteHelper.IsBlack(n) && white.TryGetValue(n - 1, out var r))
                black[n] = new RectF(r.Right - bw / 2, top, r.Right + bw / 2, top + bh);
    }

    private int NoteAt(float x, float y)
    {
        var white = new Dictionary<int, RectF>();
        var black = new Dictionary<int, RectF>();
        KeyRects(white, black);
        foreach (var kv in black) if (kv.Value.Contains(x, y)) return kv.Key;
        foreach (var kv in white) if (kv.Value.Contains(x, y)) return kv.Key;
        return -1;
    }

    public override bool OnTouchEvent(MotionEvent e)
    {
        switch (e.ActionMasked)
        {
            case MotionEventActions.Down:
            case MotionEventActions.PointerDown:
            {
                int i = e.ActionIndex;
                piano.PointerAt(e.GetPointerId(i), NoteAt(e.GetX(i), e.GetY(i)));
                break;
            }
            case MotionEventActions.Move:
                for (int i = 0; i < e.PointerCount; i++) piano.PointerAt(e.GetPointerId(i), NoteAt(e.GetX(i), e.GetY(i)));
                break;
            case MotionEventActions.Up:
            case MotionEventActions.PointerUp:
                piano.PointerUp(e.GetPointerId(e.ActionIndex));
                break;
            case MotionEventActions.Cancel:
                for (int i = 0; i < e.PointerCount; i++) piano.PointerUp(e.GetPointerId(i));
                break;
        }
        Invalidate();
        return true;
    }

    protected override void OnDraw(Canvas canvas)
    {
        base.OnDraw(canvas);
        float d = Resources.DisplayMetrics.Density;
        var white = new Dictionary<int, RectF>();
        var black = new Dictionary<int, RectF>();
        KeyRects(white, black);
        var accent = WideDeck.Lcd;
        foreach (var kv in white)
        {
            var r = kv.Value;
            bool down = piano.IsDown(kv.Key);
            paint.SetStyle(Paint.Style.Fill);
            paint.Color = down ? accent : Color.White;
            canvas.DrawRect(r, paint);
            paint.SetStyle(Paint.Style.Stroke);
            paint.StrokeWidth = 1 * d;
            paint.Color = Color.ParseColor("#969CA6");
            canvas.DrawRect(r, paint);
            paint.SetStyle(Paint.Style.Fill);
            paint.TextAlign = Paint.Align.Center;
            paint.SetTypeface(Typeface.DefaultBold);
            if (kv.Key % 12 == 0 && !piano.Drums)
            {
                paint.TextSize = 13 * d;
                paint.Color = down ? Color.White : Color.ParseColor("#787E88");
                canvas.DrawText(PianoSession.NoteName(kv.Key), r.CenterX(), r.Bottom - 10 * d, paint);
            }
            if (piano.Drums) DrawDrum(canvas, kv.Key, r.CenterX(), r.Bottom - 10 * d, r.Height() * 0.36f, down ? Color.White : Color.ParseColor("#B25C28"), d);
        }
        foreach (var kv in black)
        {
            var r = kv.Value;
            bool down = piano.IsDown(kv.Key);
            paint.SetStyle(Paint.Style.Fill);
            paint.Color = down ? accent : Color.ParseColor("#22252C");
            canvas.DrawRect(r, paint);
            if (piano.Drums) DrawDrum(canvas, kv.Key, r.CenterX(), r.Bottom - 8 * d, r.Height() * 0.8f, down ? Color.White : Color.ParseColor("#F0BE96"), d);
        }
        paint.TextAlign = Paint.Align.Left;
    }

    /// <summary>드럼 이름을 세로로 (아래에서 위로).</summary>
    private void DrawDrum(Canvas canvas, int note, float cx, float bottom, float maxLen, Color color, float d)
    {
        string nm = PianoSession.DrumShortName(note);
        if (nm == null) return;
        paint.TextSize = 12 * d;
        paint.Color = color;
        paint.TextAlign = Paint.Align.Left;
        while (nm.Length > 2 && paint.MeasureText(nm) > maxLen) nm = nm.Substring(0, nm.Length - 1);
        canvas.Save();
        canvas.Rotate(-90, cx, bottom);
        canvas.DrawText(nm, cx, bottom + paint.TextSize / 3, paint);
        canvas.Restore();
        paint.TextAlign = Paint.Align.Center;
    }
}

/// <summary>
/// 악보 칸: 큰보표 위로 친 음이 오른쪽(지금)에서 왼쪽으로 흘러간다 (Windows Piano와 같은 그림).
/// 음표 머리 = 친 때, 옅은 막대 = 누른 길이, 검은 건반 = ♯, 오선 밖 = 덧줄, 드럼 = × 머리 (드럼 기보 자리) + 이름.
/// </summary>
internal sealed class PianoStaffView : View
{
    private readonly PianoSession piano;
    private readonly Paint paint = new Paint(PaintFlags.AntiAlias);
    private static readonly Color Paper = Color.ParseColor("#FDFCF8");
    private static readonly Color Ink = Color.ParseColor("#282C34");
    private static readonly Color DrumInk = Color.ParseColor("#B25C28");

    public PianoStaffView(Android.Content.Context c, PianoSession piano) : base(c)
    {
        this.piano = piano;
        SetBackgroundColor(Paper);
    }

    protected override void OnDraw(Canvas canvas)
    {
        base.OnDraw(canvas);
        float d = Resources.DisplayMetrics.Density;
        if (Width < 60 * d || Height < 40 * d) return;
        float h = Math.Max(2.5f * d, (Height - 8 * d) / 34f);
        float mid = Height / 2f;
        float Y(float step) => mid - step * h;
        float left = 8 * d, right = Width - 8 * d, clefW = h * 9 + 12 * d;
        float nowX = right - 20 * d;
        double pps = 70 * d;   // 초당 픽셀

        paint.SetStyle(Paint.Style.Stroke);
        paint.StrokeWidth = 1 * d;
        paint.Color = Color.ParseColor("#787C84");
        for (int s = 2; s <= 10; s += 2) canvas.DrawLine(left, Y(s), right, Y(s), paint);
        for (int s = -2; s >= -10; s -= 2) canvas.DrawLine(left, Y(s), right, Y(s), paint);
        paint.Color = Ink;
        paint.StrokeWidth = 1.6f * d;
        canvas.DrawLine(left, Y(10), left, Y(-10), paint);
        paint.SetStyle(Paint.Style.Fill);
        DrawGlyphFit(canvas, "\U0001D11E", left + 3 * d, Y(12.6f), Y(-1.4f) - Y(12.6f));
        DrawGlyphFit(canvas, "\U0001D122", left + 5 * d, Y(-1.7f), Y(-8.3f) - Y(-1.7f));
        paint.Color = Color.Argb(90, 38, 166, 154);
        paint.StrokeWidth = 2 * d;
        canvas.DrawLine(nowX, Y(13), nowX, Y(-13), paint);

        double t0 = piano.Now;
        var notes = piano.History((nowX - clefW) / pps + 1);
        canvas.Save();
        canvas.ClipRect(clefW, 0, Width, Height);
        float headW = h * 2.5f, headH = h * 1.9f;
        foreach (var n in notes)
        {
            bool held = double.IsNaN(n.End);
            float x0 = (float)(nowX - (t0 - n.Start) * pps);
            float x1 = held ? nowX : (float)(nowX - (t0 - n.End) * pps);
            int step = Math.Max(-17, Math.Min(17, PianoSession.StaffStep(n.Note, n.Drum, out bool sharp)));
            float y = Y(step);
            var col = held ? WideDeck.Lcd : n.Drum ? DrumInk : Ink;
            paint.SetStyle(Paint.Style.Fill);
            paint.Color = Color.Argb(held ? 90 : 50, col.R, col.G, col.B);
            canvas.DrawRect(x0, y - headH * 0.22f, Math.Max(x0, x1), y + headH * 0.22f, paint);
            paint.Color = Ink;
            paint.StrokeWidth = 1.2f * d;
            if (step >= 12) for (int s = 12; s <= step; s += 2) canvas.DrawLine(x0 - headW * 0.75f, Y(s), x0 + headW * 0.75f, Y(s), paint);
            if (step <= -12) for (int s = -12; s >= step; s -= 2) canvas.DrawLine(x0 - headW * 0.75f, Y(s), x0 + headW * 0.75f, Y(s), paint);
            if (step == 0 && !n.Drum) canvas.DrawLine(x0 - headW * 0.75f, Y(0), x0 + headW * 0.75f, Y(0), paint);
            paint.Color = Color.Argb(Math.Min(255, 120 + n.Velocity), col.R, col.G, col.B);
            if (n.Drum)
            {
                paint.StrokeWidth = Math.Max(1.5f * d, h * 0.35f);
                canvas.DrawLine(x0 - headW / 2, y - headH / 2, x0 + headW / 2, y + headH / 2, paint);
                canvas.DrawLine(x0 - headW / 2, y + headH / 2, x0 + headW / 2, y - headH / 2, paint);
                string nm = PianoSession.DrumShortName(n.Note);
                if (nm != null) { paint.TextSize = 10 * d; canvas.DrawText(nm, x0 - headW / 2, y - headH / 2 - 3 * d, paint); }
            }
            else
            {
                canvas.Save();
                canvas.Rotate(-20, x0, y);
                canvas.DrawOval(new RectF(x0 - headW / 2, y - headH / 2, x0 + headW / 2, y + headH / 2), paint);
                canvas.Restore();
                if (sharp) { paint.TextSize = h * 2.8f; canvas.DrawText("♯", x0 - headW / 2 - h * 2.2f, y + h, paint); }
            }
        }
        canvas.Restore();
        paint.Color = Color.ParseColor("#8C929C");
        paint.TextSize = 11 * d;
        canvas.DrawText("친 음 → 오른쪽(지금)에서 왼쪽으로" + (piano.Drums ? " · 드럼 (×)" : " · C4 = 가운데 도"), left + clefW, 13 * d, paint);
    }

    /// <summary>음악 기호 글자를 높이 height에 맞춰 (top, x)에 그린다 (글꼴마다 여백이 달라 크기를 재서 맞춤).</summary>
    private void DrawGlyphFit(Canvas canvas, string glyph, float x, float top, float height)
    {
        paint.Color = Ink;
        paint.TextSize = 100;
        var b = new Rect();
        paint.GetTextBounds(glyph, 0, glyph.Length, b);
        if (b.Height() <= 0) return;
        float k = height / b.Height();
        paint.TextSize = 100 * k;
        canvas.DrawText(glyph, x - b.Left * k, top - b.Top * k, paint);
    }
}
