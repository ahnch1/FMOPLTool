using System;
using Android.Content;
using Android.Graphics;
using Android.Graphics.Drawables;
using Android.Views;
using Android.Widget;

namespace AdlibComposer.Droid;

/// <summary>
/// Windows 프로그램(FMOPLTools.exe)과 같은 밝은 모양: 회색 바탕 · 흰 상자 + 회색 테두리 · 테두리 있는 작은 버튼 · 어두운 위 탭 줄.
/// 색 값은 <see cref="WideDeck"/>의 색 (Back · Panel · Text …)을 쓴다.
/// </summary>
internal static class Win
{
    internal static readonly Color Border = Color.ParseColor("#C6C6C6");
    internal static readonly Color FieldFace = Color.ParseColor("#FFFFFF");
    internal static readonly Color NavBack = Color.ParseColor("#2B2D31");
    internal static readonly Color NavText = Color.ParseColor("#E8E8E8");
    internal static readonly Color NavMuted = Color.ParseColor("#9EA3AA");
    internal static readonly Color ButtonFace = Color.ParseColor("#FDFDFD");
    internal static readonly Color ButtonBorder = Color.ParseColor("#ADADAD");
    internal static readonly Color PressFace = Color.ParseColor("#CCE4F7");
    internal static readonly Color PressBorder = Color.ParseColor("#005499");

    private static float D(Context c) { return c.Resources.DisplayMetrics.Density; }
    private static int Dp(Context c, float v) { return (int)(v * D(c) + 0.5f); }

    internal static GradientDrawable Rect(Context c, Color fill, Color border, float radiusDp = 0)
    {
        var g = new GradientDrawable();
        g.SetColor(fill);
        g.SetStroke(Math.Max(1, Dp(c, 1)), border);
        if (radiusDp > 0) g.SetCornerRadius(radiusDp * D(c));
        return g;
    }

    private static StateListDrawable States(Drawable normal, Drawable pressed, Drawable disabled)
    {
        var s = new StateListDrawable();
        s.AddState(new[] { -Android.Resource.Attribute.StateEnabled }, disabled);
        s.AddState(new[] { Android.Resource.Attribute.StatePressed }, pressed);
        s.AddState(new int[0], normal);
        return s;
    }

    /// <summary>Windows 버튼: 흰 면 + 회색 테두리, 누르면 파란 테두리. accent = 청록 면 + 흰 글자 (재생 버튼).</summary>
    internal static Button Button(Context c, string text, EventHandler click, bool accent = false, float textSize = 13)
    {
        var b = new Button(c) { Text = text, TextSize = textSize };
        b.SetAllCaps(false);
        b.StateListAnimator = null;   // Material 그림자 없앰
        b.SetMinWidth(0);
        b.SetMinimumWidth(Dp(c, 40));
        b.SetMinHeight(0);
        b.SetMinimumHeight(Dp(c, 34));
        b.SetPadding(Dp(c, 10), Dp(c, 4), Dp(c, 10), Dp(c, 4));
        SetAccent(b, accent);
        if (click != null) b.Click += click;
        return b;
    }

    internal static void SetAccent(Button b, bool accent)
    {
        var c = b.Context;
        if (accent)
        {
            var dark = Color.ParseColor("#1E7F76");
            b.Background = States(Rect(c, WideDeck.Accent, dark), Rect(c, dark, dark), Rect(c, Color.ParseColor("#9FD3CE"), Color.ParseColor("#9FD3CE")));
            b.SetTextColor(Color.White);
        }
        else
        {
            b.Background = States(Rect(c, ButtonFace, ButtonBorder), Rect(c, PressFace, PressBorder), Rect(c, Color.ParseColor("#F4F4F4"), Color.ParseColor("#D6D6D6")));
            b.SetTextColor(WideDeck.Text);
        }
    }

    /// <summary>위 탭 줄 (어두운 띠) 버튼: 바탕 없음, 누르면 조금 밝게, 흰 글자.</summary>
    internal static Button NavButton(Context c, string text, EventHandler click)
    {
        var b = new Button(c) { Text = text, TextSize = 14 };
        b.SetAllCaps(false);
        b.StateListAnimator = null;
        b.SetMinWidth(0);
        b.SetMinimumWidth(Dp(c, 44));
        b.SetMinHeight(0);
        b.SetMinimumHeight(Dp(c, 38));
        b.SetPadding(Dp(c, 14), 0, Dp(c, 14), 0);
        var pressed = new ColorDrawable(Color.ParseColor("#44484F"));
        b.Background = States(new ColorDrawable(Color.Transparent), pressed, new ColorDrawable(Color.Transparent));
        b.SetTextColor(NavText);
        b.Click += click;
        return b;
    }

    /// <summary>묶음 상자 (Windows GroupBox 느낌): 흰 바탕 + 회색 테두리.</summary>
    internal static LinearLayout Box(Context c, Orientation o = Orientation.Vertical)
    {
        var b = new LinearLayout(c) { Orientation = o };
        b.Background = Rect(c, WideDeck.Panel, Border);
        b.SetPadding(Dp(c, 8), Dp(c, 6), Dp(c, 8), Dp(c, 6));
        return b;
    }

    /// <summary>글 칸 (Windows TextBox · 읽기 전용 칸): 흰 바탕 + 테두리.</summary>
    internal static T Field<T>(T v) where T : View
    {
        var c = v.Context;
        v.Background = Rect(c, FieldFace, Border);
        v.SetPadding(Dp(c, 6), Dp(c, 3), Dp(c, 6), Dp(c, 3));
        return v;
    }

    /// <summary>재생 아이콘 버튼 글자 크기 (sp) · 최소 높이 (dp).</summary>
    internal const float IconTextSp = 22;
    internal const int IconMinDp = 50;

    /// <summary>
    /// 아이콘만 있는 재생 버튼 (v4.0.6, Windows 재생 상자의 아이콘 버튼): 글자 없이 크게, 이름은 길게 누르면 보이는 풍선 도움말 (안드로이드 8+).
    /// 줄에 놓는 것은 <see cref="IconRow"/>.
    /// </summary>
    internal static Button IconButton(Context c, string icon, string tip, EventHandler click, bool accent = false)
    {
        var b = Button(c, icon, click, accent, IconTextSp);
        ShapeIcon(c, b, tip);
        return b;
    }

    /// <summary>켜고 끄는 아이콘 버튼 (다음 곡 자동 · 반복): 켜짐 = 청록 바탕.</summary>
    internal static ToggleButton IconToggle(Context c, string icon, string tip, bool on)
    {
        var t = new ToggleButton(c) { TextOn = icon, TextOff = icon, TextSize = IconTextSp };
        t.SetAllCaps(false);
        t.StateListAnimator = null;
        t.Checked = on;
        t.Text = icon;
        ShapeIcon(c, t, tip);
        SetAccent(t, on);
        t.CheckedChange += (s, e) => SetAccent(t, e.IsChecked);
        return t;
    }

    private static void ShapeIcon(Context c, Button b, string tip)
    {
        b.SetMinWidth(0);
        b.SetMinimumWidth(Dp(c, 36));   // 줄 넓이를 나눠 가지므로 좁은 칸에서도 두 줄에 든다
        b.SetMinHeight(0);
        b.SetMinimumHeight(Dp(c, IconMinDp));
        b.SetPadding(Dp(c, 2), 0, Dp(c, 2), 0);
        b.SetSingleLine(true);
        b.Gravity = GravityFlags.Center;
        b.ContentDescription = tip;
        if (OperatingSystem.IsAndroidVersionAtLeast(26)) b.TooltipText = tip;
    }

    /// <summary>
    /// 한 줄 (가로). stretch = 아이콘 버튼이 줄 넓이를 고루 나눠 갖는다 (세로 화면, 폰 넓이에 맞춤),
    /// 아니면 Windows 재생 상자처럼 버튼마다 제 넓이로 왼쪽부터 (가로 데크). 값 칸 · 글자 · 틈은 늘 제 넓이.
    /// </summary>
    internal static LinearLayout IconRow(Context c, bool stretch, params View[] items)
    {
        var row = new LinearLayout(c) { Orientation = Orientation.Horizontal };
        row.SetGravity(GravityFlags.CenterVertical);
        foreach (var v in items)
        {
            bool share = stretch && v is Button;
            int w = share ? 0 : v.LayoutParameters != null && !(v is TextView) ? v.LayoutParameters.Width : ViewGroup.LayoutParams.WrapContent;   // 틈 · 구분선 = 정한 넓이
            var lp = new LinearLayout.LayoutParams(w, ViewGroup.LayoutParams.WrapContent, share ? 1 : 0)
            { LeftMargin = Dp(c, 2), RightMargin = Dp(c, 2) };
            if (!(v is Button) && !(v is TextView) && v.LayoutParameters != null) lp.Height = v.LayoutParameters.Height;
            row.AddView(v, lp);
        }
        return row;
    }

    /// <summary>재생 상자 글자 (속도 · 키 · 볼륨, 버튼 아님 — Windows 재생 상자와 같은 글).</summary>
    internal static TextView Caption(Context c, string text)
    {
        var t = new TextView(c) { Text = text, TextSize = 15, Gravity = GravityFlags.Center };
        t.SetTextColor(WideDeck.Text);
        t.SetPadding(Dp(c, 6), 0, Dp(c, 2), 0);
        return t;
    }

    /// <summary>재생 버튼 · 다음 곡 자동 사이의 세로 구분선 (Windows 재생 상자처럼).</summary>
    internal static View Separator(Context c)
    {
        var v = new View(c) { LayoutParameters = new ViewGroup.LayoutParams(Dp(c, 2), Dp(c, 34)) };
        v.SetBackgroundColor(Color.ParseColor("#A0A0A0"));
        return v;
    }

    /// <summary>값 칸 (100% · ±0): 고정폭 청록 글자, 테두리 칸.</summary>
    internal static TextView ValueField(Context c)
    {
        var v = new TextView(c) { TextSize = 15, Gravity = GravityFlags.Center };
        v.SetTextColor(WideDeck.Lcd);
        v.SetTypeface(Typeface.Monospace, TypefaceStyle.Bold);
        v.SetMinWidth(Dp(c, 54));
        v.SetSingleLine(true);
        return Field(v);
    }

    /// <summary>캔버스에 테두리 있는 칸.</summary>
    internal static void DrawField(Canvas canvas, Paint paint, RectF r, Color fill, Color border)
    {
        paint.SetStyle(Paint.Style.Fill);
        paint.Color = fill;
        canvas.DrawRect(r, paint);
        paint.SetStyle(Paint.Style.Stroke);
        paint.StrokeWidth = 1;
        paint.Color = border;
        canvas.DrawRect(r.Left + 0.5f, r.Top + 0.5f, r.Right - 0.5f, r.Bottom - 0.5f, paint);
        paint.SetStyle(Paint.Style.Fill);
    }
}
