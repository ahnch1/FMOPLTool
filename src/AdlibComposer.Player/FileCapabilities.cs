using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AdlibComposer.Audio;
using AdlibComposer.Formats;
using AdlibComposer.Formats.Eup;
using AdlibComposer.Formats.Fmp;
using AdlibComposer.Formats.Pmd;

namespace AdlibComposer.Player;

/// <summary>파일 분류 (Support_Filetype.md와 같은 갈래).</summary>
public enum FileCategory
{
    None,
    /// <summary>ROL · IMS · MUS · SOP: Composer 작업 곡.</summary>
    EditableSong,
    /// <summary>MID · MIDI · WRK · XMI · MDI.</summary>
    Midi,
    /// <summary>S3M · STM · MOD · NST: Tracker 편집기가 여는 곡.</summary>
    TrackerModule,
    /// <summary>XM · IT · MTM … : 재생만.</summary>
    ExtModule,
    /// <summary>칩 곡 전부 (OPL 곡 · 칩 기록 · 칩 에뮬 · 일본 PC 드라이버 · hoot): VGM 재생기.</summary>
    ChipSong,
    /// <summary>WAV · MP3 …: Transcribe.</summary>
    Audio,
    /// <summary>BNK · SND (Instrument Maker 작업 뱅크).</summary>
    Bank,
    /// <summary>OP2 · AD · OPL (MIDI GM FM 뱅크).</summary>
    GmBank,
    /// <summary>INS.</summary>
    Instrument,
    /// <summary>D88 · FDI · HDM …: 파일 꺼내기.</summary>
    DiskImage,
    /// <summary>ZIP · LZH · LHA.</summary>
    Archive,
}

/// <summary>곡을 보낼 수 있는 곳 (Windows 페이지 · 안드로이드 화면 공용).</summary>
public enum SongTarget { Jukebox, Composer, Note, Orgel, Tracker, Transcribe }

/// <summary>소리 스타일 (Windows 소리 상자 칸 순서: 0 원래 소리 · 1 Windows · 2 MT-32 · 3~ 8-bit).</summary>
public enum SoundKind { Original, Windows, Mt32, Chip }

/// <summary>
/// 확장자 → 분류 · 쓸 수 있는 소리 · 보낼 수 있는 페이지. 메뉴 · 파일 목록 · Jukebox가 이 표 하나만 본다 (Support_Filetype.md 기능 표).
/// </summary>
public static class FileCapabilities
{
    public static readonly string[] EditableExtensions = { ".rol", ".ims", ".mus", ".sop" };
    public static readonly string[] AudioExtensions = AudioFileReader.Extensions;
    public static readonly string[] BankExtensions = { ".bnk", ".snd" };
    public static readonly string[] GmBankExtensions = { ".op2", ".ad", ".opl" };
    public static readonly string[] InstrumentExtensions = { ".ins" };
    public static readonly string[] ArchiveExtensions = new[] { ".zip" }.Concat(Lha.Extensions).ToArray();

    /// <summary>OPL(AdLib) 곡 (AdPlug 계열).</summary>
    public static readonly string[] OplExtensions = AdlibStreamFormats.ImfExtensions.Concat(AdlibStreamFormats.DroExtensions).Concat(AdlibStreamFormats.RawExtensions)
        .Concat(AdlibStreamFormats.CmfExtensions).Concat(AdlibStreamFormats.HscExtensions).Concat(RadPlayer.Extensions).Concat(D00Player.Extensions)
        .Concat(AdlPlayer.Extensions).Concat(AdPlugFormats.Extensions).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();

    /// <summary>칩 기록 (레지스터 덤프).</summary>
    public static readonly string[] ChipLogExtensions = VgmFormat.Extensions.Concat(S98Format.Extensions).Concat(GymFormat.Extensions)
        .Concat(AyDumpFormats.YmExtensions).Concat(AyDumpFormats.VtxExtensions).Concat(AyDumpFormats.PsgExtensions).ToArray();

    /// <summary>일본 PC 음원 드라이버.</summary>
    public static readonly string[] DriverExtensions = Mdx.Extensions.Concat(PmdFormat.Extensions).Concat(FmpFormat.Extensions).Concat(EupFormat.Extensions).ToArray();

    public static readonly string[] HootExtensions = HootSongs.Extensions;

    /// <summary>칩 곡 (CPU + 음원 에뮬레이션): 칩 곡 전체에서 위 갈래를 뺀 나머지.</summary>
    public static string[] ChipEmuExtensions
    {
        get
        {
            var other = new HashSet<string>(OplExtensions.Concat(ChipLogExtensions).Concat(DriverExtensions).Concat(HootExtensions), StringComparer.OrdinalIgnoreCase);
            return ChipSongs.Extensions.Where(e => !other.Contains(e)).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        }
    }

    /// <summary>Jukebox가 재생하는 확장자 (편집 곡 · 트래커 · 확장 모듈 · MIDI · 칩 곡).</summary>
    public static string[] PlayableExtensions
    {
        get
        {
            return EditableExtensions.Concat(TrackerFiles.Extensions).Concat(ExtModule.Extensions).Concat(MidiFiles.Extensions)
                .Concat(ChipSongs.Extensions).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        }
    }

    /// <summary>열기 대화상자 갈래 (Support_Filetype.md 순서, 영어 이름).</summary>
    public static IReadOnlyList<(string Name, string[] Extensions)> OpenGroups
    {
        get
        {
            var groups = new List<(string, string[])>
            {
                ("Editable Songs", EditableExtensions),
                ("MIDI", MidiFiles.Extensions),
                ("Tracker Modules", TrackerFiles.Extensions.Concat(ExtModule.Extensions).Distinct(StringComparer.OrdinalIgnoreCase).ToArray()),
                ("OPL Songs", OplExtensions),
                ("Chip Logs", ChipLogExtensions),
                ("Chip Songs", ChipEmuExtensions),
                ("Japanese PC Drivers", DriverExtensions),
                ("hoot", HootExtensions),
                ("Audio (Transcribe)", AudioExtensions),
                ("Instrument Banks", BankExtensions),
                ("Disk Images", DiskImage.Extensions),
                ("Archives", ArchiveExtensions),
            };
            var all = PlayableExtensions.Concat(AudioExtensions).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
            groups.Insert(0, ("All Supported Songs", all));
            return groups;
        }
    }

    private static string Ext(string path)
    {
        return (Path.GetExtension(ChipSongs.FilePart(path ?? "") ?? "") ?? "").ToLowerInvariant();   // "파일::n" = 파일 안 곡
    }

    private static bool In(string[] list, string ext) { return list.Any(e => string.Equals(e, ext, StringComparison.OrdinalIgnoreCase)); }

    public static FileCategory CategoryOf(string path)
    {
        string ext = Ext(path);
        if (ext.Length == 0) return FileCategory.None;
        if (In(EditableExtensions, ext)) return FileCategory.EditableSong;
        if (In(TrackerFiles.Extensions, ext)) return FileCategory.TrackerModule;
        if (In(ExtModule.Extensions, ext)) return FileCategory.ExtModule;
        if (In(MidiFiles.Extensions, ext)) return FileCategory.Midi;
        if (ChipSongs.Extensions.Any(e => string.Equals(e, ext, StringComparison.OrdinalIgnoreCase))) return FileCategory.ChipSong;
        if (In(AudioExtensions, ext)) return FileCategory.Audio;
        if (In(BankExtensions, ext)) return FileCategory.Bank;
        if (In(GmBankExtensions, ext)) return FileCategory.GmBank;
        if (In(InstrumentExtensions, ext)) return FileCategory.Instrument;
        if (In(DiskImage.Extensions, ext)) return FileCategory.DiskImage;
        if (In(ArchiveExtensions, ext)) return FileCategory.Archive;
        return FileCategory.None;
    }

    /// <summary>분류의 영어 이름 (툴팁 · 메뉴).</summary>
    public static string CategoryName(FileCategory c)
    {
        switch (c)
        {
            case FileCategory.EditableSong: return "Editable Song";
            case FileCategory.Midi: return "MIDI";
            case FileCategory.TrackerModule: return "Tracker Module";
            case FileCategory.ExtModule: return "Tracker Module (play only)";
            case FileCategory.ChipSong: return "Chip Song";
            case FileCategory.Audio: return "Audio";
            case FileCategory.Bank: return "Instrument Bank";
            case FileCategory.GmBank: return "GM FM Bank";
            case FileCategory.Instrument: return "Instrument";
            case FileCategory.DiskImage: return "Disk Image";
            case FileCategory.Archive: return "Archive";
        }
        return "Unknown";
    }

    private static string lastHootPath;
    private static bool lastHootMidi;

    /// <summary>hoot 항목이 MIDI로 내는 것인가 (X68000 · PC-98 MIDI). 같은 경로는 다시 읽지 않는다.</summary>
    public static bool IsHootMidi(string path)
    {
        if (path == null || !In(HootExtensions, Ext(path))) return false;
        if (string.Equals(path, lastHootPath, StringComparison.OrdinalIgnoreCase)) return lastHootMidi;
        bool midi;
        try { midi = HootSongs.IsMidi(path); } catch (Exception) { midi = false; }
        lastHootPath = path;
        lastHootMidi = midi;
        return midi;
    }

    /// <summary>MIDI로 재생하는 곡인가 (MIDI 파일 · hoot MIDI 항목).</summary>
    public static bool PlaysAsMidi(string path)
    {
        var c = CategoryOf(path);
        return c == FileCategory.Midi || (c == FileCategory.ChipSong && IsHootMidi(path));
    }

    /// <summary>
    /// 이 곡에 이 소리를 쓸 수 있는가. 곡이 없으면(null) 모두 된다 (다음 곡부터).
    /// ROL · IMS · MUS = 원래 소리 · 8-bit, SOP = 원래 소리, MIDI = 모두, 나머지 = 원래 소리.
    /// </summary>
    public static bool SupportsSound(string path, SoundKind kind)
    {
        if (string.IsNullOrEmpty(path)) return true;
        if (kind == SoundKind.Original) return true;
        if (PlaysAsMidi(path)) return true;
        if (CategoryOf(path) == FileCategory.EditableSong)
            return kind == SoundKind.Chip && !string.Equals(Ext(path), ".sop", StringComparison.OrdinalIgnoreCase);
        return false;
    }

    /// <summary>회색 소리 항목의 까닭 (영어 메뉴 옆 툴팁 — 설명은 한국어).</summary>
    public static string SoundNote(string path, SoundKind kind)
    {
        if (SupportsSound(path, kind)) return null;
        string ext = Ext(path).TrimStart('.').ToUpperInvariant();
        var c = CategoryOf(path);
        if (c == FileCategory.EditableSong)
            return ext == "SOP" ? "SOP는 곡 안 OPL3 악기로만 냅니다 (원래 소리)." : ext + "는 원래 소리(OPL2)와 8-bit 풍만 됩니다.";
        return ext + " (" + CategoryName(c) + ")는 원래 소리로만 냅니다.";
    }

    /// <summary>이 파일을 그 곳에 보낼 수 있는가 (Support_Filetype.md 기능 표).</summary>
    public static bool CanSendTo(string path, SongTarget target)
    {
        var c = CategoryOf(path);
        switch (target)
        {
            case SongTarget.Jukebox:
                return c == FileCategory.EditableSong || c == FileCategory.Midi || c == FileCategory.TrackerModule || c == FileCategory.ExtModule || c == FileCategory.ChipSong;
            case SongTarget.Composer:
            case SongTarget.Note:
            case SongTarget.Orgel:
                return c == FileCategory.EditableSong || c == FileCategory.Midi || (c == FileCategory.ChipSong && !IsHootMidi(path));   // MIDI: 노트로 바꿔 가져옴 (v4.0.1)
            case SongTarget.Tracker:
                return c == FileCategory.TrackerModule;
            case SongTarget.Transcribe:
                return c == FileCategory.Audio;
        }
        return false;
    }

    /// <summary>보낼 수 없을 때 까닭, 칩 곡 → 노트 변환이면 그 안내 (보낼 수 있고 그대로 열면 null).</summary>
    public static string SendNote(string path, SongTarget target)
    {
        var c = CategoryOf(path);
        if (CanSendTo(path, target))
        {
            if (target == SongTarget.Jukebox) return null;
            if (c == FileCategory.ChipSong) return "칩 곡을 노트로 바꿔 가져옵니다 (120 BPM 고정, 음색 · 세기는 옮기지 않음).";
            if (c == FileCategory.Midi) return "MIDI를 노트로 바꿔 가져옵니다 (화음은 보이스로 나눔, 9보이스 넘으면 SOP 20, 드럼 = 리듬 5종, 넘치는 음 · 효과 · SysEx는 버림).";
            return null;
        }
        if (c == FileCategory.Midi) return "MIDI는 " + target + "로 보낼 수 없습니다 (Composer · Note · Orgel Note로 가져올 수 있음).";
        if (PlaysAsMidi(path)) return "MIDI로 재생하는 hoot 항목은 " + target + "로 가져올 수 없습니다 (재생만).";
        if (c == FileCategory.ExtModule) return "XM · IT 등은 재생만 됩니다 (Tracker 편집기는 S3M · STM · MOD · NST).";
        if (c == FileCategory.None) return "지원하지 않는 파일입니다.";
        return CategoryName(c) + "는 " + target + "로 보낼 수 없습니다.";
    }
}
