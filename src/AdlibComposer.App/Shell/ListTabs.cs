using System;
using System.Drawing;
using System.Windows.Forms;

namespace AdlibComposer.App.Shell;

/// <summary>
/// Jukebox 왼쪽 목록 위 탭: Files (폴더 / 파일 목록) · hoot (XML) (hoot 게임 목록). 탭을 누르면 TabSelected(번호).
/// 위쪽에 붙는 얇은 막대 — 고른 탭은 흰 바탕 + 아래 강조선, 나머지는 회색 글자.
/// </summary>
[System.ComponentModel.DesignerCategory("Code")]
internal sealed class ListTabs : Control
{
    private readonly string[] titles;
    private readonly string[] tips;
    private readonly ToolTip tip = new ToolTip();
    private int selected, hover = -1, tipShown = -1;

    public event Action<int> TabSelected;

    public ListTabs(string[] titles, string[] tips)
    {
        this.titles = titles;
        this.tips = tips;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
        Height = 34;
        BackColor = Color.FromArgb(236, 238, 241);
        Font = ShellTheme.UiSemibold;
        Cursor = Cursors.Hand;
    }

    public int Selected
    {
        get { return selected; }
        set { if (selected != value) { selected = value; Invalidate(); } }
    }

    private Rectangle TabRect(int i)
    {
        int w = Width / titles.Length;
        return new Rectangle(i * w, 0, i == titles.Length - 1 ? Width - i * w : w, Height);
    }

    private int HitTest(Point p)
    {
        for (int i = 0; i < titles.Length; i++) if (TabRect(i).Contains(p)) return i;
        return -1;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(BackColor);
        using (var line = new Pen(Color.FromArgb(218, 221, 226)))
            g.DrawLine(line, 0, Height - 1, Width, Height - 1);
        for (int i = 0; i < titles.Length; i++)
        {
            var r = TabRect(i);
            bool sel = i == selected;
            if (sel)
            {
                using (var b = new SolidBrush(Color.White)) g.FillRectangle(b, r.X, r.Y, r.Width, r.Height);
                using (var line = new Pen(Color.FromArgb(218, 221, 226)))
                {
                    if (i > 0) g.DrawLine(line, r.X, 0, r.X, r.Bottom);
                    if (i < titles.Length - 1) g.DrawLine(line, r.Right - 1, 0, r.Right - 1, r.Bottom);
                }
                using (var acc = new SolidBrush(ShellTheme.Accent)) g.FillRectangle(acc, r.X, r.Bottom - 3, r.Width, 3);
            }
            else if (i == hover)
                using (var b = new SolidBrush(Color.FromArgb(226, 229, 233))) g.FillRectangle(b, r);
            TextRenderer.DrawText(g, titles[i], Font, r, sel ? Color.FromArgb(32, 34, 38) : ShellTheme.Muted,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        }
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        int h = HitTest(e.Location);
        if (h != hover) { hover = h; Invalidate(); }
        if (h != tipShown)
        {
            tipShown = h;
            if (h >= 0 && tips != null && h < tips.Length) tip.SetToolTip(this, tips[h]); else tip.SetToolTip(this, null);
        }
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        hover = -1;
        tipShown = -1;
        Invalidate();
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button != MouseButtons.Left) return;
        int h = HitTest(e.Location);
        if (h < 0) return;
        Selected = h;
        TabSelected?.Invoke(h);
    }
}
