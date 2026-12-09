using System;
using System.Drawing;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Windows.Forms;
using AdlibComposer.App.Shell;
using AdlibComposer.Player;

namespace AdlibComposer.App;

/// <summary>
/// Help 메뉴 창 (v4.0): 위 = 프로그램 아이콘 · 이름 · 버전 · 제작일, 아래 = 스크롤되는 설명 글.
/// Menu Guide (메뉴 설명) · Supported File Types (FileCapabilities 표에서 만든 글) · About이 같은 창을 쓴다.
/// </summary>
[System.ComponentModel.DesignerCategory("Code")]
internal sealed class HelpForm : Form
{
    private HelpForm(string title, string body)
    {
        Text = title;
        AppIcon.Apply(this);
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(720, 600);
        MinimumSize = new Size(480, 360);
        Font = ShellTheme.Ui;
        BackColor = Color.White;
        ShowInTaskbar = false;
        MinimizeBox = false;

        // 위: 아이콘 | 이름 · 버전 · 제작일
        var head = new Panel { Dock = DockStyle.Top, Height = 96, BackColor = Color.FromArgb(246, 247, 249), Padding = new Padding(16, 14, 16, 10) };
        var pic = new PictureBox { Size = new Size(64, 64), Location = new Point(18, 16), SizeMode = PictureBoxSizeMode.Zoom };
        var icon = AppIcon.Get();
        if (icon != null) { using (var big = new Icon(icon, 64, 64)) pic.Image = big.ToBitmap(); }
        var name = new Label { Text = "FMOPL Tool", AutoSize = true, Location = new Point(98, 14), Font = new Font(ShellTheme.Ui.FontFamily, 16f, FontStyle.Bold), ForeColor = Color.FromArgb(32, 34, 38) };
        var ver = new Label { Text = "Version " + MainForm.VersionText, AutoSize = true, Location = new Point(100, 50), ForeColor = Color.FromArgb(60, 64, 72) };
        var date = new Label { Text = "Build date " + BuildDate, AutoSize = true, Location = new Point(100, 70), ForeColor = ShellTheme.Muted };
        head.Controls.AddRange(new Control[] { pic, name, ver, date });
        head.Paint += (s, e) => { using (var pen = new Pen(Color.FromArgb(225, 228, 232))) e.Graphics.DrawLine(pen, 0, head.Height - 1, head.Width, head.Height - 1); };

        // 아래: 스크롤되는 글
        var text = new TextBox
        {
            Dock = DockStyle.Fill,
            Multiline = true,
            ReadOnly = true,
            ScrollBars = ScrollBars.Vertical,
            WordWrap = true,
            BorderStyle = BorderStyle.None,
            BackColor = Color.White,
            Font = new Font("Consolas", 10f),
            Text = body.Replace("\r\n", "\n").Replace("\n", "\r\n"),
        };
        var textHost = new Panel { Dock = DockStyle.Fill, Padding = new Padding(16, 10, 6, 6), BackColor = Color.White };
        textHost.Controls.Add(text);

        var bottom = new Panel { Dock = DockStyle.Bottom, Height = 46, BackColor = Color.FromArgb(246, 247, 249) };
        var ok = new Button { Text = "OK", DialogResult = DialogResult.OK, Size = new Size(90, 28), Anchor = AnchorStyles.Right | AnchorStyles.Top };
        ok.Location = new Point(bottom.Width - ok.Width - 16, 9);
        bottom.Controls.Add(ok);
        bottom.Resize += delegate { ok.Left = bottom.Width - ok.Width - 16; };
        AcceptButton = ok;
        CancelButton = ok;

        Controls.Add(textHost);
        Controls.Add(bottom);
        Controls.Add(head);
        Shown += delegate { text.SelectionStart = 0; text.SelectionLength = 0; ok.Focus(); };
    }

    /// <summary>제작일: 빌드 때 넣은 어셈블리 메타데이터 (BuildDate), 없으면 실행 파일 날짜.</summary>
    public static string BuildDate
    {
        get
        {
            var asm = typeof(HelpForm).Assembly;
            var meta = asm.GetCustomAttributes<AssemblyMetadataAttribute>().FirstOrDefault(a => a.Key == "BuildDate");
            if (meta != null && !string.IsNullOrEmpty(meta.Value)) return meta.Value;
            try { return System.IO.File.GetLastWriteTime(asm.Location).ToString("yyyy-MM-dd"); } catch (Exception) { return ""; }
        }
    }

    private static void Show(IWin32Window owner, string title, string body)
    {
        using (var f = new HelpForm(title, body)) f.ShowDialog(owner);
    }

    public static void ShowMenuGuide(IWin32Window owner) { Show(owner, "Menu Guide", MenuGuideText); }
    public static void ShowFileTypes(IWin32Window owner) { Show(owner, "Supported File Types", FileTypesText()); }
    public static void ShowAbout(IWin32Window owner) { Show(owner, "About FMOPL Tool", AboutText); }

    private const string AboutText =
        "FMOPL Tool\n\n"
        + "AdLib Visual Composer + Instrument Maker를 다시 만든 작곡 · 재생 도구입니다.\n"
        + "ROL · IMS · SOP 작곡, FM 악기 편집, 트래커 · MIDI · 칩 곡 · 아케이드(hoot) 재생,\n"
        + "오선 악보 · 오르골 띠 · 채보(Transcribe)를 한 프로그램에서 합니다.\n\n"
        + "메뉴 설명: Help → Menu Guide\n"
        + "지원 형식: Help → Supported File Types\n\n"
        + "Space: 재생 / 정지   Home: 처음부터   Esc: 정지\n"
        + "Instrument Maker: F1 / F2 열 전환, Z S X D C V … 키로 시음, PageUp / PageDown 옥타브\n";

    private const string MenuGuideText =
        "메뉴 구성 (v4.0)\n"
        + "==================================================================\n"
        + "메뉴 이름은 영어, 설명(툴팁 · 로그)은 한국어입니다.\n"
        + "지금 곡이나 페이지에서 쓸 수 없는 항목은 숨기지 않고 회색으로 보입니다.\n"
        + "회색 항목에 마우스를 올리면 까닭이 나옵니다.\n\n"
        + "File (F5) — 곡 · 뱅크\n"
        + "------------------------------------------------------------------\n"
        + "  New                    Ctrl+N   새 곡 (Composer)\n"
        + "  Open...                Ctrl+O   모든 지원 파일 열기 (종류별 필터)\n"
        + "                                  곡 → Jukebox 또는 지금 페이지, 오디오 → Transcribe,\n"
        + "                                  뱅크 → 작업 뱅크, 디스크 이미지 → 파일 꺼내기, zip → 파일 목록\n"
        + "  Open Recent                     최근에 연 곡 · 뱅크 10개\n"
        + "  Save / Save As...      Ctrl+S   작업 곡 저장 (ROL · IMS · SOP)\n"
        + "  Revert                          저장한 파일로 되돌리기\n"
        + "  Instrument Bank File...Ctrl+B   뱅크 브라우저\n"
        + "  New Bank / Save Bank / Save Bank As...\n"
        + "  Import / Export Instrument (.INS)...\n"
        + "  Preferences...         Ctrl+,   설정\n\n"
        + "Edit (F6) · Playback (F7) · Display (F8) · Options (F9) — Composer\n"
        + "------------------------------------------------------------------\n"
        + "  원본 Visual Composer 메뉴 그대로입니다 (Composer 페이지에서만 보임).\n"
        + "  Instrument Maker에서는 F6 = Option (모드 · Additive · 건반 옮기기).\n\n"
        + "Playback (F7) · Display (F8) — 다른 페이지\n"
        + "------------------------------------------------------------------\n"
        + "  Jukebox          Playback: Play/Pause · Stop · Previous · Next · Auto Next · Repeat\n"
        + "                   화면: 곡 정보 · 악보 + 음량 · 재생 버튼 | 채널 믹서 · 진행 막대 · 가사 · 건반 (Hoot도 같음)\n"
        + "                   (가사는 ROL · IMS · MUS · SOP + 같은 이름 .ISS일 때만)\n"
        + "  Note             Playback: Play · Play from Cursor · Stop   Display: Zoom\n"
        + "  Orgel Note       Playback: 같음   Display: Transpose · Auto Transpose · Zoom\n"
        + "  Transcribe       Playback: 같음\n"
        + "  Tracker          Playback: Play Song · Play Pattern · Stop (키는 원래대로 F5 · F6 · F8)\n\n"
        + "Sound — 소리 스타일 (Jukebox 소리 상자와 같은 설정)\n"
        + "------------------------------------------------------------------\n"
        + "  Original Sound        곡이 만들어진 소리 (ROL · IMS = OPL2, SOP = OPL3, MIDI = OPL FM)\n"
        + "  Windows Synthesizer   MIDI만\n"
        + "  Roland MT-32          MIDI만 (MT-32 ROM 폴더 필요)\n"
        + "  8-bit Style ▶         MIDI · ROL · IMS · MUS (PSG · NES · Mega Drive … 20종)\n"
        + "  Mono · Rough Timbre · Vintage Speaker\n"
        + "  GM FM Bank...         MIDI Original Sound의 FM 뱅크 (.op2 · .bnk)\n"
        + "  칩 기록 · 칩 곡 · 트래커 곡은 Original Sound만 됩니다 (나머지는 회색).\n\n"
        + "Export — 내보내기\n"
        + "------------------------------------------------------------------\n"
        + "  Song (Composer)          VGM / VGZ · Score (text)\n"
        + "  Score (Note)             MusicXML · MIDI · PNG · Print\n"
        + "  Orgel Strip (Orgel Note) PNG · Print (Actual Size)\n"
        + "  Tracker Module (Tracker) Save As S3M / STM / MOD / NST · Sample WAV\n\n"
        + "View — 페이지 이동\n"
        + "------------------------------------------------------------------\n"
        + "  PLAY    Jukebox Ctrl+1 · 노래방 · Piano Ctrl+0\n"
        + "          노래방 = Jukebox의 다른 화면 (같은 곡이 이어짐): 탭 노래방 (그림 + 가사) · 노래방 (Cyberpunk)\n"
        + "          Jukebox 왼쪽 목록 위 탭: Files (폴더 · 파일) · hoot (XML) (게임 목록, Ctrl+9)\n"
        + "  왼쪽 목록 (Files · hoot)은 평소 숨김: 페이지 메뉴 맨 왼쪽 ☰ 단추 · F11로 밀어 열고,\n"
        + "          단추 · F11 · 목록 바깥 클릭으로 닫습니다. 오른쪽 가장자리를 끌면 폭 조절.\n"
        + "          페이지는 언제나 창 전체를 씁니다 (열린 목록은 페이지 위에 덮임). Piano는 목록 없음.\n"
        + "  CREATE  Composer Ctrl+2 (└ Instrument Maker Ctrl+3) · Tracker Ctrl+6\n"
        + "          Instrument Maker는 Composer 안 화면: 툴바의 설정 왼쪽 Instrument 단추로 오가고,\n"
        + "          그 옆에 지금 뱅크 · 악기 수. 뱅크 브라우저 = Instrument Maker 위 BANK 옆 단추 (Ctrl+B)\n"
        + "  SCORE   Note Ctrl+4 · Orgel Note Ctrl+5 · Transcribe Ctrl+8\n"
        + "  Send Current Song To ▶   지금 Jukebox 곡을 Composer · Note · Orgel Note · Tracker로\n"
        + "                           (칩 곡은 노트로 바꿔 가져옴: 120 BPM 고정, 음색 · 세기 없음)\n"
        + "  File List (F11)          왼쪽 목록 열기 / 닫기\n"
        + "  Log Panel                아래 로그 창 보이기 / 숨기기\n\n"
        + "Tools\n"
        + "------------------------------------------------------------------\n"
        + "  Extract Disk Image...         PC-88 · PC-98 디스크 이미지에서 파일 꺼내기\n"
        + "  Compare Hoot Game Lists...    hoot 목록 비교 · 합치기\n"
        + "  Open Folder in File List...   왼쪽 파일 목록에서 폴더 열기\n\n"
        + "Help (F10)\n"
        + "------------------------------------------------------------------\n"
        + "  Menu Guide · Supported File Types · About\n\n"
        + "왼쪽 파일 목록 — 오른쪽 클릭\n"
        + "------------------------------------------------------------------\n"
        + "  Play in Jukebox · Open in Composer / Note / Orgel Note / Tracker / Transcribe ·\n"
        + "  Open as Bank · Extract Disk Image · Show in Explorer\n"
        + "  고른 파일로 할 수 없는 일은 회색입니다.\n";

    /// <summary>지원 형식 글: <see cref="FileCapabilities"/> 표에서 만든다 (코드와 늘 같다).</summary>
    private static string FileTypesText()
    {
        var sb = new StringBuilder();
        sb.AppendLine("지원 파일 형식 (v" + MainForm.VersionText + ")");
        sb.AppendLine("==================================================================");
        sb.AppendLine("File → Open 필터와 같은 갈래입니다. 확장자는 대소문자를 가리지 않습니다.");
        sb.AppendLine();
        foreach (var g in FileCapabilities.OpenGroups.Skip(1))
        {
            sb.AppendLine(g.Name);
            sb.AppendLine("  " + Wrap(string.Join(" ", g.Extensions), 66, "  "));
            sb.AppendLine();
        }
        sb.AppendLine("기능 표");
        sb.AppendLine("------------------------------------------------------------------");
        sb.AppendLine("                 Sound            Composer/Note/Orgel   Tracker");
        sb.AppendLine("Editable Songs   Original, 8-bit  열기 (SOP = Original)  -");
        sb.AppendLine("MIDI             모두             노트로 바꿔 가져옴       -");
        sb.AppendLine("Tracker Modules  Original         -                      S3M STM MOD NST");
        sb.AppendLine("Chip / OPL /     Original         노트로 바꿔 가져옴       -");
        sb.AppendLine("Drivers / hoot                    (hoot MIDI 항목 제외)");
        sb.AppendLine("Audio            Transcribe에서   Transcribe 경유          -");
        sb.AppendLine();
        sb.AppendLine("Karaoke 가사 : ROL · IMS · MUS · SOP + 같은 이름 .ISS");
        sb.AppendLine("Transcribe   : 오디오 → Note (MusicXML · MIDI · PNG) / Composer (ROL · IMS · SOP · VGM)");
        return sb.ToString();
    }

    private static string Wrap(string s, int width, string indent)
    {
        var sb = new StringBuilder();
        int col = 0;
        foreach (var w in s.Split(' '))
        {
            if (col > 0 && col + 1 + w.Length > width) { sb.Append("\n" + indent); col = 0; }
            else if (col > 0) { sb.Append(' '); col++; }
            sb.Append(w);
            col += w.Length;
        }
        return sb.ToString();
    }
}
