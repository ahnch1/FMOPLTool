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
