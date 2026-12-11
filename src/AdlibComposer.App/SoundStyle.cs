using System;
using System.Drawing;
using System.Windows.Forms;
using AdlibComposer.Audio;

namespace AdlibComposer.App;

/// <summary>
/// 소리 스타일 하나 (v2.5: 예전 'MIDI 신디' · 'MIDI 모듈' · '원래 소리 / 8-bit'를 합침).
/// 0 원래 소리 · 1 Windows 신디사이저 · 2 Roland MT-32 · 3~ 8-bit (<see cref="Chips"/>).
/// 설정 칸 (MidiWindowsSynth · MidiMt32 · MidiChipSynth + MidiChipSound)은 그대로 두고 하나만 켠다.
/// 곡이 GM용인지 MT-32용인지 (예전 '모듈')는 고르지 않는다 — <see cref="AdlibComposer.Formats.MidiSong.Standard"/> (SysEx로 알아봄).
/// </summary>
internal static class SoundStyle
{
    public const int Original = 0, Windows = 1, Mt32 = 2, Chip0 = 3;
    /// <summary>8-bit 칸 (C11 v4.0.10: 묶음 순서 — 설정은 칸 번호가 아니라 풍 이름으로 남으므로 순서를 바꿔도 된다).</summary>
    public static readonly ChipSound[] Chips = AdlibComposer.Player.JukeboxSession.ChipStylesGrouped;

    /// <summary>칸 i 위에 그릴 묶음 머리글 (8-bit 묶음의 첫 칸만, 아니면 null).</summary>
    public static string GroupHeader(int i)
    {
        int g = AdlibComposer.Player.JukeboxSession.GroupStartAt(i - Chip0);
        return g < 0 ? null : ChipMidiSynth.GroupName(g, true);
    }

    /// <summary>
    /// 소리 상자 (Jukebox · Preferences) 칸 그리기 (C11): 8-bit 묶음의 첫 칸 위에 머리글 줄 (펼친 목록에서만), 쓸 수 없는 칸은 회색.
    /// <paramref name="name"/> = 칸 이름, <paramref name="usable"/> = 고를 수 있는가 (null = 모두).
    /// </summary>
    public static void AttachGroupedDraw(ComboBox box, Func<int, string> name, Func<int, bool> usable)
    {
        box.DrawMode = DrawMode.OwnerDrawVariable;
        box.MaxDropDownItems = 30;
        box.MeasureItem += (s, e) =>
        {
            int h = box.ItemHeight;
            e.ItemHeight = GroupHeader(e.Index) != null ? h * 2 : h;
        };
        box.DrawItem += (s, e) =>
        {
            if (e.Index < 0) { e.DrawBackground(); return; }
            bool edit = (e.State & DrawItemState.ComboBoxEdit) != 0;
            string head = edit ? null : GroupHeader(e.Index);
            var r = e.Bounds;
            if (head != null)
            {
                int hh = r.Height / 2;
                var hr = new Rectangle(r.X, r.Y, r.Width, hh);
                using (var b = new SolidBrush(SystemColors.Control)) e.Graphics.FillRectangle(b, hr);
                using (var f = new Font(e.Font, FontStyle.Bold))
                    TextRenderer.DrawText(e.Graphics, head, f, new Rectangle(hr.X + 2, hr.Y, hr.Width - 2, hr.Height), SystemColors.GrayText, TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis);
                r = new Rectangle(r.X, r.Y + hh, r.Width, r.Height - hh);
            }
            bool ok = usable == null || usable(e.Index);
            bool selected = (e.State & DrawItemState.Selected) != 0 && !edit;
            using (var b = new SolidBrush(selected ? SystemColors.Highlight : box.BackColor)) e.Graphics.FillRectangle(b, r);
            var color = !ok ? SystemColors.GrayText : selected ? SystemColors.HighlightText : box.ForeColor;
            int indent = !edit && e.Index >= Chip0 ? 12 : 0;   // 묶음 안 칸은 조금 들여 씀
            TextRenderer.DrawText(e.Graphics, name(e.Index), e.Font, new Rectangle(r.X + indent, r.Y, r.Width - indent, r.Height), color, TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis);
        };
    }

    /// <summary>칸 이름 (영어, v4.0: 소리 상자 · Sound 메뉴 공용).</summary>
    public static string Name(int i)
    {
        if (i == Original) return "Original Sound";
        if (i == Windows) return "Windows Synthesizer";
        if (i == Mt32) return "Roland MT-32";
        int c = i - Chip0;
        return c >= 0 && c < Chips.Length ? ChipMidiSynth.EnglishLabel(Chips[c]) : "";
    }

    /// <summary>칸 개수 (원래 소리 · Windows · MT-32 + 8-bit).</summary>
    public static int Count { get { return Chip0 + Chips.Length; } }

    /// <summary>칸 → 소리 갈래 (<see cref="AdlibComposer.Player.FileCapabilities.SupportsSound"/>).</summary>
    public static AdlibComposer.Player.SoundKind KindOf(int i)
    {
        return i == Windows ? AdlibComposer.Player.SoundKind.Windows : i == Mt32 ? AdlibComposer.Player.SoundKind.Mt32
            : i >= Chip0 ? AdlibComposer.Player.SoundKind.Chip : AdlibComposer.Player.SoundKind.Original;
    }

    /// <summary>이 곡에 이 칸을 쓸 수 있는가 (곡이 없으면 모두).</summary>
    public static bool Supports(string songPath, int i) { return AdlibComposer.Player.FileCapabilities.SupportsSound(songPath, KindOf(i)); }

    /// <summary>설정 → 칸. 옛 설정에 여럿 켜져 있으면 8-bit → MT-32 → Windows 순으로 하나.</summary>
    public static int Index(AppSettings s)
    {
        if (s.MidiChipSynth) return Chip0 + Math.Max(0, Array.IndexOf(Chips, s.MidiChipSound));
        if (s.MidiMt32) return Mt32;
        if (s.MidiWindowsSynth) return Windows;
        return Original;
    }

    /// <summary>칸 → 설정 (하나만 켬).</summary>
    public static void Apply(AppSettings s, int i)
    {
        s.MidiWindowsSynth = i == Windows;
        s.MidiMt32 = i == Mt32;
        s.MidiChipSynth = i >= Chip0 && i < Chip0 + Chips.Length;
        if (s.MidiChipSynth) s.MidiChipSound = Chips[i - Chip0];
    }

    /// <summary>설정 파일의 MidiSynth 값.</summary>
    public static string Key(AppSettings s)
    {
        int i = Index(s);
        return i >= Chip0 ? ChipMidiSynth.Key(s.MidiChipSound) : i == Mt32 ? "mt32" : i == Windows ? "windows" : "fm";
    }
}
