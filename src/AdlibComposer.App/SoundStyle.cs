using System;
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
    public static readonly ChipSound[] Chips = AdlibComposer.Player.JukeboxSession.ChipStyles;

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
