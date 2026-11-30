using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using AdlibComposer.App.Shell;
using AdlibComposer.Audio;
using AdlibComposer.Core;
using AdlibComposer.Formats;
using AdlibComposer.Player;

namespace AdlibComposer.App.Views;

/// <summary>
/// Piano 페이지: GM · MT-32 악기 또는 작업 BNK 악기로 연주하는 건반 (<see cref="PianoSession"/>).
/// 위 1/3 = 모드 · 드럼 · 악기 · 옥타브 · 볼륨 · 세기 + 정보 칸, 가운데 1/3 = 친 음이 흘러가는 큰보표, 아래 1/3 = 건반 (마우스로도).
/// 컴퓨터 키 (MainForm이 넘김): Z S X D C V G B H N J M = 한 옥타브, Q 2 W 3 E R 5 T 6 Y 7 U = 한 옥타브 위, [ ] = 옥타브, Space = 서스테인.
/// 소리 = Jukebox의 소리 스타일 (원래 소리 = OPL3 FM, Windows 신디사이저, 8-bit), MT-32 모드는 MT-32 에뮬레이터 (ROM이 없으면 GM 대응).
/// </summary>
[System.ComponentModel.DesignerCategory("Code")]   // 코드로 만든 화면: 디자이너 대신 코드로 연다
internal sealed class PianoView : UserControl, IShellPage
{
    private static readonly string[] ModeNames = { "GM", "MT-32", "BNK (작업 뱅크)" };

    private readonly Workspace ws;
    private readonly Func<AppSettings> settings;
    private readonly Func<bool> openAudio;
    private readonly Func<GmBank> gmBank;
    private readonly PianoSession piano;

    private readonly ComboBox modeBox = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 140 };
    private readonly ComboBox instBox = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 360, MaxDropDownItems = 24 };
    private readonly CheckBox drumBox = new CheckBox { Text = "드럼 (채널 10)", AutoSize = true };
    private readonly CheckBox sustainBox = new CheckBox { Text = "서스테인 (Space)", AutoSize = true };
    private readonly Label octLabel = new Label { AutoSize = false, Width = 64, TextAlign = ContentAlignment.MiddleCenter, Font = new Font("Segoe UI Semibold", 11f) };
    private readonly TrackBar volBar = new TrackBar { Minimum = 0, Maximum = 127, TickFrequency = 16, Width = 170, Value = 100, AutoSize = false, Height = 30 };
    private readonly TrackBar velBar = new TrackBar { Minimum = 1, Maximum = 127, TickFrequency = 16, Width = 170, Value = 100, AutoSize = false, Height = 30 };
    private readonly Label volLabel = new Label { AutoSize = false, Width = 36, TextAlign = ContentAlignment.MiddleLeft };
    private readonly Label velLabel = new Label { AutoSize = false, Width = 36, TextAlign = ContentAlignment.MiddleLeft };
    private readonly InfoCanvas info;
    private readonly StaffCanvas staff;
    private readonly KeysCanvas keys;
    private readonly Timer timer = new Timer { Interval = 33 };
    private bool syncing;
    private int lastNote = -1;

    public PianoView(Workspace ws, Func<AppSettings> settings, Func<bool> openAudio, Func<GmBank> gmBank)
    {
        this.ws = ws;
        this.settings = settings;
        this.openAudio = openAudio;
        this.gmBank = gmBank;
        piano = new PianoSession(ws.Audio);
        BackColor = ShellTheme.ContentBack;
        Font = ShellTheme.Ui;

        info = new InfoCanvas(this) { Dock = DockStyle.Fill };
        staff = new StaffCanvas(piano) { Dock = DockStyle.Fill };
        keys = new KeysCanvas(piano) { Dock = DockStyle.Fill };

        var grid = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, Padding = new Padding(0), Margin = new Padding(0) };
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        for (int i = 0; i < 3; i++) grid.RowStyles.Add(new RowStyle(SizeType.Percent, 100f / 3));
        grid.Controls.Add(BuildTop(), 0, 0);
        grid.Controls.Add(staff, 0, 1);
        grid.Controls.Add(keys, 0, 2);
        Controls.Add(grid);

        foreach (var n in ModeNames) modeBox.Items.Add(n);
        modeBox.SelectedIndex = 0;
        modeBox.SelectionChangeCommitted += delegate { if (!syncing) { piano.SetMode((PianoMode)modeBox.SelectedIndex); FocusKeys(); } };
        instBox.SelectedIndexChanged += delegate { if (!syncing) piano.SetInstrument(instBox.SelectedIndex); };
        instBox.DropDownClosed += delegate { FocusKeys(); };
        drumBox.CheckedChanged += delegate { if (!syncing) { piano.SetDrums(drumBox.Checked); FocusKeys(); } };
        sustainBox.CheckedChanged += delegate { if (!syncing) { piano.SetSustain(sustainBox.Checked); FocusKeys(); } };
        volBar.ValueChanged += delegate { piano.SetVolume(volBar.Value); volLabel.Text = volBar.Value.ToString(); };
        velBar.ValueChanged += delegate { piano.SetVelocity(velBar.Value); velLabel.Text = velBar.Value.ToString(); };
        volBar.MouseUp += delegate { FocusKeys(); };
        velBar.MouseUp += delegate { FocusKeys(); };
        volLabel.Text = "100";
        velLabel.Text = "100";

        piano.Changed += SyncControls;
        piano.NoteChanged += (n, on) => { if (on) lastNote = n; keys.Invalidate(); info.Invalidate(); };
        ws.BankReplaced += delegate { piano.Bank = ws.Bank; piano.RefreshBank(); };
        timer.Tick += delegate { staff.Invalidate(); };
        SyncControls();
    }

    private Control BuildTop()
    {
        var top = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Margin = new Padding(0), Padding = new Padding(14, 8, 14, 8), BackColor = Color.FromArgb(248, 249, 250) };
        top.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 600));
        top.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        top.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        var rows = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true, Margin = new Padding(0) };
        rows.Controls.Add(Row(Caption("모드"), modeBox, Spacer(12), drumBox, Spacer(8), sustainBox));
        rows.Controls.Add(Row(Caption("악기"), instBox));
        var octDown = new Button { Text = "◀  [", Width = 58, Height = 28 };
        var octUp = new Button { Text = "]  ▶", Width = 58, Height = 28 };
        octDown.Click += delegate { piano.ShiftOctave(-1); FocusKeys(); };
        octUp.Click += delegate { piano.ShiftOctave(1); FocusKeys(); };
        rows.Controls.Add(Row(Caption("옥타브"), octDown, octLabel, octUp));
        rows.Controls.Add(Row(Caption("볼륨"), volBar, volLabel, Spacer(8), Caption("세기", 40), velBar, velLabel));
        top.Controls.Add(rows, 0, 0);
        top.Controls.Add(info, 1, 0);
        return top;
    }

    private static Label Caption(string text, int width = 56)
    {
        return new Label { Text = text, AutoSize = false, Width = width, Height = 28, TextAlign = ContentAlignment.MiddleLeft, ForeColor = ShellTheme.Muted, Font = ShellTheme.UiSemibold };
    }

    private static Control Spacer(int w) { return new Panel { Width = w, Height = 1, Margin = new Padding(0) }; }

    private static FlowLayoutPanel Row(params Control[] items)
    {
        var r = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = new Padding(0, 1, 0, 1) };
        foreach (var c in items) { c.Margin = new Padding(c.Margin.Left, 3, 4, 3); r.Controls.Add(c); }
        return r;
    }

    private void FocusKeys() { if (keys.CanFocus) keys.Focus(); }

    /// <summary>모드 · 악기 목록 · 옥타브를 화면에 맞춘다 (PianoSession.Changed).</summary>
    private void SyncControls()
    {
        syncing = true;
        modeBox.SelectedIndex = (int)piano.Mode;
        drumBox.Checked = piano.Drums;
        sustainBox.Checked = piano.Sustain;
        var names = piano.InstrumentNames;
        bool same = instBox.Items.Count == names.Count;
        for (int i = 0; same && i < names.Count; i++) same = (string)instBox.Items[i] == names[i];
        if (!same)
        {
            instBox.BeginUpdate();
            instBox.Items.Clear();
            foreach (var n in names) instBox.Items.Add(n);
            instBox.EndUpdate();
        }
        int sel = piano.InstrumentIndex;
        if (sel < instBox.Items.Count && instBox.SelectedIndex != sel) instBox.SelectedIndex = sel;
        instBox.Enabled = names.Count > 1;
        octLabel.Text = "C" + piano.Octave;
        syncing = false;
        keys.Invalidate();
        info.Invalidate();
    }

    // ---------------------------------------------------------------- 페이지

    public void OnShown()
    {
        ApplySettings();
        piano.Bank = ws.Bank;
        piano.RefreshBank();
        if (openAudio()) piano.Start();
        timer.Start();
        FocusKeys();
    }

    public void OnHidden()
    {
        timer.Stop();
        piano.Stop();
    }

    /// <summary>Preferences가 바뀜: 소리 스타일 · MT-32 ROM 폴더를 다시 (보고 있으면 새 소리로).</summary>
    public void SettingsChanged()
    {
        if (!Visible) return;
        ApplySettings();
        if (piano.Running) piano.Start();
    }

    private void ApplySettings()
    {
        var s = settings();
        int style = SoundStyle.Index(s);
        piano.Synth = style >= SoundStyle.Chip0 ? MidiSynth.Chip : style == SoundStyle.Windows ? MidiSynth.Windows : MidiSynth.Fm;
        piano.ChipSound = s.MidiChipSound;
        piano.Mt32RomFolder = s.Mt32RomFolderPath;
        piano.GmBank = gmBank();   // OPL FM · BNK 드럼 · 8-bit 갈래 이름 (Jukebox와 같은 뱅크)
    }

    /// <summary>창이 초점을 잃음: 누른 키를 모두 뗀다 (KeyUp을 못 받으므로).</summary>
    public void ReleaseKeys() { piano.ReleaseAll(); keys.Invalidate(); }

    // ---------------------------------------------------------------- 키 (MainForm의 KeyPreview)

    /// <summary>피아노 키면 처리하고 true (자동 반복 포함). Ctrl · Alt 조합은 건드리지 않는다.</summary>
    public bool HandleKeyDown(KeyEventArgs e)
    {
        if (e.Control || e.Alt) return false;
        if (e.KeyCode == Keys.Space) { if (!piano.Sustain) piano.SetSustain(true); return true; }
        char ch = KeyChar(e.KeyCode);
        return ch != '\0' && piano.KeyDown((int)e.KeyCode, ch);
    }

    public bool HandleKeyUp(KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Space) { piano.SetSustain(false); return true; }
        return piano.KeyUp((int)e.KeyCode);
    }

    private static char KeyChar(Keys k)
    {
        if (k >= Keys.A && k <= Keys.Z) return (char)k;
        if (k >= Keys.D0 && k <= Keys.D9) return (char)('0' + (k - Keys.D0));
        switch (k)
        {
            case Keys.OemOpenBrackets: return '[';
            case Keys.OemCloseBrackets: return ']';
            case Keys.Oemcomma: return ',';
            case Keys.OemPeriod: return '.';
            case Keys.OemSemicolon: return ';';
            case Keys.OemQuestion: return '/';
        }
        return '\0';
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) { timer.Dispose(); piano.Stop(); }
        base.Dispose(disposing);
    }

    // ================================================================ 정보 칸 (위 오른쪽)

    /// <summary>지금 음 (크게) · 악기 · 소리 · 채널 · 키 안내.</summary>
    private sealed class InfoCanvas : Control
    {
        private readonly PianoView view;
        private static readonly Font Big = new Font("Segoe UI Semibold", 30f);
        private static readonly Font Mid = new Font("Segoe UI Semibold", 11f);
        private static readonly Font Small = new Font("Segoe UI", 8.5f);

        public InfoCanvas(PianoView view)
        {
            this.view = view;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Margin = new Padding(8, 0, 0, 0);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
            g.Clear(Parent != null ? Parent.BackColor : BackColor);
            var r = new Rectangle(0, 0, Width - 1, Height - 1);
            if (r.Width < 40 || r.Height < 30) return;
            using (var path = Round(r, 10))
            using (var back = new SolidBrush(ShellTheme.SideBack))
                g.FillPath(back, path);
            var p = view.piano;
            int last = view.lastNote;
            var held = new List<int>();
            for (int n = 0; n < 128; n++) if (p.IsDown(n)) held.Add(n);
            string now = held.Count > 0 ? string.Join("  ", held.ConvertAll(n => p.Drums ? (PianoSession.DrumShortName(n) ?? n.ToString()) : PianoSession.NoteName(n)))
                : last >= 0 ? (p.Drums ? PianoSession.DrumShortName(last) ?? last.ToString() : PianoSession.NoteName(last)) : "—";
            int x = 16, y = 8;
            using (var white = new SolidBrush(Color.White))
            using (var accent = new SolidBrush(held.Count > 0 ? ShellTheme.Accent : Color.FromArgb(150, 156, 166)))
            using (var muted = new SolidBrush(ShellTheme.SideMuted))
            using (var text = new SolidBrush(ShellTheme.SideText))
            using (var sf = new StringFormat { Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap })
            {
                float w = Width - x * 2;
                g.DrawString(now, Big, accent, new RectangleF(x, y, w, 56), sf);
                y += 58;
                string detail = last >= 0 ? p.Describe(last) : "건반을 치세요";
                g.DrawString(detail, Small, muted, new RectangleF(x, y, w, 18), sf);
                y += 20;
                g.DrawString(p.InstrumentName.Trim(), Mid, white, new RectangleF(x, y, w, 22), sf);
                y += 24;
                g.DrawString(p.SoundText, Small, text, new RectangleF(x, y, w, 18), sf);
                y += 18;
                g.DrawString("MIDI 채널 " + (p.Channel + 1) + " · 옥타브 C" + p.Octave + " · 볼륨 " + p.Volume + " · 세기 " + p.Velocity + (p.Sustain ? " · 서스테인" : ""), Small, text, new RectangleF(x, y, w, 18), sf);
                y += 18;
                if (y + 34 < Height)
                {
                    string hint = p.Drums
                        ? "드럼: 건반 = GM 드럼 배치 그대로 (C2 옥타브: Z 킥 · X 스네어 · S 사이드 · D 클랩 · G H J 하이햇 · V B N M 탐, 위 줄 Q~ = 탐 · 크래시 · 라이드 …)"
                        : "키: Z S X D C V G B H N J M = 한 옥타브 · Q 2 W 3 E R 5 T 6 Y 7 U = 위 옥타브";
                    g.DrawString(hint + "  ·  [ ] 옥타브  ·  Space 서스테인", Small, muted, new RectangleF(x, y, w, Height - y - 6));
                }
            }
        }
    }

    internal static GraphicsPath Round(Rectangle r, int radius)
    {
        var path = new GraphicsPath();
        int d = radius * 2;
        path.AddArc(r.X, r.Y, d, d, 180, 90);
        path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }

    // ================================================================ 악보 (가운데)

    /// <summary>
    /// 큰보표 (높은음 · 낮은음자리표) 위로 친 음이 오른쪽(지금)에서 왼쪽으로 흘러간다: 음표 머리 = 친 때, 옅은 막대 = 누른 길이.
    /// 검은 건반 = 올림표(♯), 오선 밖 = 덧줄, 드럼 = × 머리 + 이름.
    /// </summary>
    private sealed class StaffCanvas : Control
    {
        private readonly PianoSession piano;
        private const double PixelsPerSecond = 110;
        private static readonly Font LabelFont = new Font("Segoe UI", 7.5f);
        private static readonly Font TitleFont = new Font("Segoe UI Semibold", 8.5f);

        public StaffCanvas(PianoSession piano)
        {
            this.piano = piano;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Color.FromArgb(253, 252, 248);
            Margin = new Padding(0);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(BackColor);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAlias;
            if (Width < 120 || Height < 60) return;
            // 보이는 자리: −17 (A1 근처) ~ +17 → 반 칸 h
            float h = Math.Max(3f, Math.Min(12f, (Height - 16) / 36f));
            float mid = Height / 2f + 4;
            float Y(float step) => mid - step * h;
            float left = 14, clefW = h * 9 + 18, right = Width - 14;
            float nowX = right - 28;
            var ink = Color.FromArgb(40, 44, 52);

            using (var line = new Pen(Color.FromArgb(120, 124, 132), 1f))
            {
                for (int s = 2; s <= 10; s += 2) g.DrawLine(line, left, Y(s), right, Y(s));
                for (int s = -2; s >= -10; s -= 2) g.DrawLine(line, left, Y(s), right, Y(s));
                using (var bar = new Pen(ink, 1.6f)) g.DrawLine(bar, left, Y(10), left, Y(-10));
            }
            // 자리표 (Segoe UI Symbol의 음악 기호를 오선 높이에 맞춰): 높은음 = 아래 덧줄 언저리 ~ 맨 윗줄 위, 낮은음 = 윗줄 ~ 아래에서 둘째 줄
            using (var b = new SolidBrush(ink))
            {
                DrawGlyphFit(g, "\U0001D11E", new RectangleF(left + 4, Y(12.6f), clefW, Y(-1.4f) - Y(12.6f)), b);
                DrawGlyphFit(g, "\U0001D122", new RectangleF(left + 6, Y(-1.7f), clefW, Y(-8.3f) - Y(-1.7f)), b);
            }
            using (var t = new SolidBrush(Color.FromArgb(140, 146, 156)))
                g.DrawString("악보 — 친 음이 오른쪽(지금)에서 왼쪽으로 흐름 · " + (piano.Drums ? "드럼 (× = 드럼 음)" : "C4 = 가운데 도"), TitleFont, t, left, 2);
            // 지금 선
            using (var now = new Pen(Color.FromArgb(90, ShellTheme.Accent), 2f)) g.DrawLine(now, nowX, Y(13), nowX, Y(-13));

            double t0 = piano.Now;
            double seconds = (nowX - clefW) / PixelsPerSecond + 1;
            var notes = piano.History(seconds);
            var clip = g.Clip;
            g.SetClip(new RectangleF(clefW, 0, Width - clefW, Height));
            float headW = h * 2.5f, headH = h * 1.9f;
            using (var accFont = new Font("Segoe UI Symbol", h * 2.6f, GraphicsUnit.Pixel))
            using (var ledger = new Pen(ink, 1.2f))
                foreach (var n in notes)
                {
                    bool held = double.IsNaN(n.End);
                    float x0 = (float)(nowX - (t0 - n.Start) * PixelsPerSecond);
                    float x1 = held ? nowX : (float)(nowX - (t0 - n.End) * PixelsPerSecond);
                    int step = PianoSession.StaffStep(n.Note, n.Drum, out bool sharp);
                    step = Math.Max(-17, Math.Min(17, step));
                    float y = Y(step);
                    int alpha = 120 + n.Velocity;
                    var col = held ? ShellTheme.Accent : n.Drum ? Color.FromArgb(178, 92, 40) : ink;
                    // 누른 길이
                    using (var tail = new SolidBrush(Color.FromArgb(held ? 90 : 50, col)))
                        g.FillRectangle(tail, x0, y - headH * 0.22f, Math.Max(0, x1 - x0), headH * 0.44f);
                    // 덧줄
                    if (step >= 12) for (int s = 12; s <= step; s += 2) g.DrawLine(ledger, x0 - headW * 0.75f, Y(s), x0 + headW * 0.75f, Y(s));
                    if (step <= -12) for (int s = -12; s >= step; s -= 2) g.DrawLine(ledger, x0 - headW * 0.75f, Y(s), x0 + headW * 0.75f, Y(s));
                    if (step == 0) g.DrawLine(ledger, x0 - headW * 0.75f, Y(0), x0 + headW * 0.75f, Y(0));
                    using (var head = new SolidBrush(Color.FromArgb(Math.Min(255, alpha), col)))
                    using (var pen = new Pen(Color.FromArgb(Math.Min(255, alpha), col), Math.Max(1.5f, h * 0.35f)))
                    {
                        if (n.Drum)
                        {
                            g.DrawLine(pen, x0 - headW / 2, y - headH / 2, x0 + headW / 2, y + headH / 2);
                            g.DrawLine(pen, x0 - headW / 2, y + headH / 2, x0 + headW / 2, y - headH / 2);
                            string nm = PianoSession.DrumShortName(n.Note);
                            if (nm != null) g.DrawString(nm, LabelFont, head, x0 - headW / 2, y - headH / 2 - 13);
                        }
                        else
                        {
                            var st = g.Save();
                            g.TranslateTransform(x0, y);
                            g.RotateTransform(-20);
                            g.FillEllipse(head, -headW / 2, -headH / 2, headW, headH);
                            g.Restore(st);
                            if (sharp) g.DrawString("♯", accFont, head, x0 - headW / 2 - h * 2.2f, y - h * 1.7f);
                        }
                    }
                }
            g.Clip = clip;
        }
    }

    /// <summary>글자 하나(음악 기호)를 윤곽선으로 만들어 높이를 r에 맞춰 그린다 (글꼴마다 위아래 여백이 달라 DrawString으로는 맞추기 어렵다).</summary>
    private static void DrawGlyphFit(Graphics g, string glyph, RectangleF r, Brush b)
    {
        using (var path = new GraphicsPath())
        using (var family = new FontFamily("Segoe UI Symbol"))
        {
            path.AddString(glyph, family, (int)FontStyle.Regular, 100f, PointF.Empty, StringFormat.GenericTypographic);
            var bounds = path.GetBounds();
            if (bounds.Height <= 0 || r.Height <= 0) return;
            float k = r.Height / bounds.Height;
            using (var m = new Matrix())
            {
                m.Translate(r.X, r.Y);
                m.Scale(k, k);
                m.Translate(-bounds.X, -bounds.Y);
                path.Transform(m);
            }
            g.FillPath(b, path);
        }
    }

    // ================================================================ 건반 (아래)

    /// <summary>
    /// 건반: 지금 옥타브 한 옥타브 아래부터 4옥타브 (컴퓨터 키가 닿는 음은 글자 표시). 마우스로 치고 끌면 미끄러진다.
    /// 드럼 모드면 건반마다 GM 드럼 이름.
    /// </summary>
    private sealed class KeysCanvas : Control
    {
        private readonly PianoSession piano;
        private static readonly Font KeyFont = new Font("Segoe UI Semibold", 9f);
        private static readonly Font NameFont = new Font("Segoe UI", 7.5f);
        private static readonly Brush BlackDrumText = new SolidBrush(Color.FromArgb(240, 190, 150));
        private bool mouseDown;

        public KeysCanvas(PianoSession piano)
        {
            this.piano = piano;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
            BackColor = ShellTheme.SideBack;
            Margin = new Padding(0);
            TabStop = true;
        }

        private int Low { get { return Math.Max(0, piano.BaseNote - 12); } }
        private int High { get { return Math.Min(127, piano.BaseNote + 35); } }

        private int WhiteCount()
        {
            int c = 0;
            for (int n = Low; n <= High; n++) if (!NoteHelper.IsBlack(n)) c++;
            return c;
        }

        /// <summary>건반 칸들: 흰 건반 사각형 / 검은 건반 사각형.</summary>
        private void KeyRects(out Dictionary<int, RectangleF> white, out Dictionary<int, RectangleF> black)
        {
            white = new Dictionary<int, RectangleF>();
            black = new Dictionary<int, RectangleF>();
            float top = 6, bottom = Height - 6;
            float w = (Width - 16) / (float)Math.Max(1, WhiteCount());
            float x = 8;
            for (int n = Low; n <= High; n++)
            {
                if (NoteHelper.IsBlack(n)) continue;
                white[n] = new RectangleF(x, top, w, bottom - top);
                x += w;
            }
            float bw = w * 0.6f, bh = (bottom - top) * 0.6f;
            for (int n = Low; n <= High; n++)
                if (NoteHelper.IsBlack(n) && white.TryGetValue(n - 1, out var r))
                    black[n] = new RectangleF(r.Right - bw / 2, top, bw, bh);
        }

        private int NoteAt(Point p)
        {
            KeyRects(out var white, out var black);
            foreach (var kv in black) if (kv.Value.Contains(p)) return kv.Key;
            foreach (var kv in white) if (kv.Value.Contains(p)) return kv.Key;
            return -1;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(BackColor);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
            if (Width < 60 || Height < 30) return;
            KeyRects(out var white, out var black);
            var acc = ShellTheme.Accent;
            using (var line = new Pen(Color.FromArgb(150, 156, 166)))
            using (var keyText = new SolidBrush(Color.FromArgb(60, 64, 72)))
            using (var nameText = new SolidBrush(Color.FromArgb(120, 126, 136)))
            using (var drumText = new SolidBrush(Color.FromArgb(178, 92, 40)))
            using (var sfCenter = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Far })
            {
                foreach (var kv in white)
                {
                    var r = kv.Value;
                    bool down = piano.IsDown(kv.Key);
                    bool reach = piano.KeyLabel(kv.Key) != null;
                    using (var b = new SolidBrush(down ? acc : reach ? Color.White : Color.FromArgb(232, 234, 238))) g.FillRectangle(b, r);
                    g.DrawRectangle(line, r.X, r.Y, r.Width, r.Height);
                    string lab = piano.KeyLabel(kv.Key);
                    if (lab != null) g.DrawString(lab, KeyFont, down ? Brushes.White : keyText, new RectangleF(r.X, r.Bottom - 24, r.Width, 20), sfCenter);
                    if (kv.Key % 12 == 0 && !piano.Drums) g.DrawString(PianoSession.NoteName(kv.Key), NameFont, down ? Brushes.White : nameText, new RectangleF(r.X, r.Bottom - 40, r.Width, 16), sfCenter);
                    if (piano.Drums) DrawDrumName(g, kv.Key, new RectangleF(r.X, r.Y + r.Height * 0.62f, r.Width, r.Height * 0.38f - 26), down ? Brushes.White : drumText);
                }
                foreach (var kv in black)
                {
                    var r = kv.Value;
                    bool down = piano.IsDown(kv.Key);
                    using (var b = new SolidBrush(down ? acc : Color.FromArgb(34, 37, 44))) g.FillRectangle(b, r);
                    string lab = piano.KeyLabel(kv.Key);
                    if (lab != null) g.DrawString(lab, KeyFont, Brushes.White, new RectangleF(r.X - 4, r.Bottom - 22, r.Width + 8, 20), sfCenter);
                    if (piano.Drums) DrawDrumName(g, kv.Key, new RectangleF(r.X, r.Y + 4, r.Width, r.Height - 28), down ? Brushes.White : BlackDrumText);
                }
            }
        }

        /// <summary>드럼 이름을 세로로 (건반이 좁으므로).</summary>
        private static void DrawDrumName(Graphics g, int note, RectangleF r, Brush b)
        {
            string nm = PianoSession.DrumShortName(note);
            if (nm == null || r.Height < 20 || r.Width < 8) return;
            var st = g.Save();
            g.TranslateTransform(r.X + r.Width / 2, r.Bottom);
            g.RotateTransform(-90);
            using (var sf = new StringFormat { LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap })
                g.DrawString(nm, NameFont, b, new RectangleF(0, -r.Width / 2, r.Height, r.Width), sf);
            g.Restore(st);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            Focus();
            if (e.Button != MouseButtons.Left) return;
            mouseDown = true;
            Capture = true;
            piano.PointerAt(0, NoteAt(e.Location));
            Invalidate();
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (!mouseDown) return;
            piano.PointerAt(0, NoteAt(e.Location));
            Invalidate();
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (!mouseDown) return;
            mouseDown = false;
            Capture = false;
            piano.PointerUp(0);
            Invalidate();
        }

        protected override void OnMouseCaptureChanged(EventArgs e)
        {
            base.OnMouseCaptureChanged(e);
            if (mouseDown && !Capture) { mouseDown = false; piano.PointerUp(0); Invalidate(); }
        }

        protected override bool IsInputKey(Keys keyData) { return true; }
    }
}
