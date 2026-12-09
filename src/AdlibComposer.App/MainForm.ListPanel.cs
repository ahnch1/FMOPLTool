using System;
using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;
using AdlibComposer.App.Shell;

namespace AdlibComposer.App;

/// <summary>
/// v4.0.3: 왼쪽 목록 (Files · hoot (XML))을 화면 왼쪽에 숨겨 두고, 페이지 메뉴 맨 왼쪽 단추 · F11로 밀어 연다.
/// 열린 목록은 페이지 위에 덮인다 (페이지 넓이는 그대로 = Piano처럼 창 전체). 닫기 = 단추 · F11 · 목록 바깥 클릭 (Esc는 목록 안에서 원래 뜻: 정지 · 찾기 지우기).
/// 오른쪽 가장자리를 끌면 폭이 바뀐다.
/// </summary>
internal sealed partial class MainForm
{
    private const int ListMinWidth = 180;
    private const int ListSlideMs = 160;

    private readonly Timer listTimer = new Timer { Interval = 10 };
    private readonly Stopwatch listClock = new Stopwatch();
    private Control listArea;          // 목록이 덮는 자리 (머리글 · 페이지 · 로그)
    private int listWidth = 320;
    private bool listOpen;             // 열려 있거나 열리는 중
    private int listFrom, listTo;      // 미끄러지는 Left 시작 · 끝
    private ListClickCloser listCloser;

    /// <summary>BuildShell에서: 목록 자리를 떠 있는 패널로 꾸민다 (area = 덮을 자리).</summary>
    private void BuildListPanel(Control area)
    {
        listArea = area;
        leftHost.Visible = false;
        leftHost.Width = listWidth;

        var grip = new Panel { Dock = DockStyle.Right, Width = 6, Cursor = Cursors.SizeWE, BackColor = Color.FromArgb(236, 238, 241) };
        grip.Paint += delegate (object o, PaintEventArgs e)
        {
            using (var pen = new Pen(Color.FromArgb(200, 204, 210))) e.Graphics.DrawLine(pen, grip.Width - 1, 0, grip.Width - 1, grip.Height);
        };
        grip.MouseMove += delegate (object o, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) return;
            int x = PointToClient(Cursor.Position).X - leftHost.Left;
            listWidth = Math.Max(ListMinWidth, Math.Min(x, ClientSize.Width - 200));
            PlaceList();
        };
        leftHost.Controls.Add(grip);   // 나중에 넣어 바깥 = 오른쪽 끝 전체 높이

        area.SizeChanged += delegate { PlaceList(); };
        area.LocationChanged += delegate { PlaceList(); };
        listTimer.Tick += OnListTick;
        listCloser = new ListClickCloser(this);
        Application.AddMessageFilter(listCloser);
        FormClosed += delegate { Application.RemoveMessageFilter(listCloser); listTimer.Stop(); };
        navBar.ListToggled += ToggleList;
    }

    /// <summary>
    /// 숨긴 목록에도 창 핸들을 만들어 둔다: 목록은 처음부터 숨어 있어 핸들이 없으면
    /// 파일 목록 · hoot 트리의 BeginInvoke (제목 읽기 · 찾기 · 목록 읽기)가 소리 없이 실패한다.
    /// </summary>
    private void CreateListHandles() { CreateHandles(leftHost); }

    private static void CreateHandles(Control c)
    {
        var _ = c.Handle;
        foreach (Control child in c.Controls) CreateHandles(child);
    }

    private void ToggleList() { if (listOpen) CloseList(); else OpenList(); }

    /// <summary>목록을 연다 (Piano에서는 열지 않는다).</summary>
    private void OpenList()
    {
        if (listOpen || page == AppPage.Piano || listArea == null) return;
        listOpen = true;
        navBar.ListOpen = true;
        PlaceList();
        if (!leftHost.Visible) leftHost.Left = listArea.Left - listWidth;
        leftHost.Visible = true;
        leftHost.BringToFront();
        Slide(listArea.Left);
        (page == AppPage.Hoot ? (Control)hootBrowser : browser).Focus();
    }

    /// <summary>목록을 닫는다 (instant = 미끄러지지 않고 바로).</summary>
    private void CloseList(bool instant = false)
    {
        if (!listOpen && !leftHost.Visible) return;
        listOpen = false;
        navBar.ListOpen = false;
        bool hadFocus = leftHost.ContainsFocus;
        if (instant || listArea == null) { listTimer.Stop(); leftHost.Visible = false; }
        else Slide(listArea.Left - leftHost.Width);
        if (hadFocus) PageControl(page).Focus();
    }

    private void Slide(int to)
    {
        listFrom = leftHost.Left;
        listTo = to;
        listClock.Restart();
        listTimer.Start();
    }

    private void OnListTick(object sender, EventArgs e)
    {
        double t = Math.Min(1.0, listClock.ElapsedMilliseconds / (double)ListSlideMs);
        double ease = 1 - Math.Pow(1 - t, 3);   // 빨리 나와 천천히 멈춘다
        leftHost.Left = listFrom + (int)Math.Round((listTo - listFrom) * ease);
        if (t < 1) return;
        listTimer.Stop();
        if (!listOpen) leftHost.Visible = false;
    }

    /// <summary>덮을 자리(머리글 ~ 로그)에 맞춰 위치 · 크기.</summary>
    private void PlaceList()
    {
        if (listArea == null) return;
        int w = Math.Max(ListMinWidth, Math.Min(listWidth, Math.Max(ListMinWidth, ClientSize.Width - 200)));
        int left = listTimer.Enabled ? leftHost.Left : listOpen ? listArea.Left : listArea.Left - w;
        leftHost.SetBounds(left, listArea.Top, w, listArea.Height);
    }

    /// <summary>열린 목록 바깥(이 창 안)을 누르면 닫는다. 누른 것은 그대로 전달 (페이지가 클릭을 받는다).</summary>
    private sealed class ListClickCloser : IMessageFilter
    {
        private const int WM_LBUTTONDOWN = 0x201, WM_RBUTTONDOWN = 0x204, WM_MBUTTONDOWN = 0x207;
        private readonly MainForm form;

        public ListClickCloser(MainForm form) { this.form = form; }

        public bool PreFilterMessage(ref Message m)
        {
            if (m.Msg != WM_LBUTTONDOWN && m.Msg != WM_RBUTTONDOWN && m.Msg != WM_MBUTTONDOWN) return false;
            if (!form.listOpen || form.listTimer.Enabled) return false;
            var c = Control.FromChildHandle(m.HWnd);
            if (c == null || c.FindForm() != form) return false;   // 다른 창 · 오른쪽 클릭 메뉴 · 대화 상자는 그대로
            var p = Cursor.Position;
            if (form.leftHost.RectangleToScreen(form.leftHost.ClientRectangle).Contains(p)) return false;
            if (form.navBar.ListButtonScreenBounds.Contains(p)) return false;   // 단추가 닫는다
            form.CloseList();
            return false;
        }
    }
}
