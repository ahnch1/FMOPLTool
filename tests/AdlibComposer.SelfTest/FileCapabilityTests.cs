using System;
using System.Linq;
using AdlibComposer.Player;

namespace AdlibComposer.SelfTest;

/// <summary>v4.0 FileCapabilities 표: 분류 · 소리 스타일 · 보낼 수 있는 페이지 (Support_Filetype.md 기능 표와 같아야 한다).</summary>
public static class FileCapabilityTests
{
    public static void Run(Action<string, bool, string> check)
    {
        check("filecap: rol = editable", FileCapabilities.CategoryOf(@"C:\a\x.ROL") == FileCategory.EditableSong, "");
        check("filecap: mid = midi", FileCapabilities.CategoryOf("x.mid") == FileCategory.Midi, "");
        check("filecap: s3m = tracker", FileCapabilities.CategoryOf("x.s3m") == FileCategory.TrackerModule, "");
        check("filecap: xm = ext module", FileCapabilities.CategoryOf("x.xm") == FileCategory.ExtModule, "");
        check("filecap: vgm · nsf · dro · mdx = chip", new[] { "x.vgm", "x.nsf", "x.dro", "x.mdx", "x.kss::2" }.All(p => FileCapabilities.CategoryOf(p) == FileCategory.ChipSong), "");
        check("filecap: mp3 = audio", FileCapabilities.CategoryOf("x.mp3") == FileCategory.Audio, "");
        check("filecap: bnk = bank, op2 = gm bank, d88 = disk, lzh = archive",
            FileCapabilities.CategoryOf("x.bnk") == FileCategory.Bank && FileCapabilities.CategoryOf("x.op2") == FileCategory.GmBank
            && FileCapabilities.CategoryOf("x.d88") == FileCategory.DiskImage && FileCapabilities.CategoryOf("x.lzh") == FileCategory.Archive, "");

        // 소리: ROL = Original · 8-bit, SOP = Original, MIDI = 모두, VGM = Original, 곡 없음 = 모두
        check("filecap: rol sound", FileCapabilities.SupportsSound("x.rol", SoundKind.Chip) && !FileCapabilities.SupportsSound("x.rol", SoundKind.Windows) && !FileCapabilities.SupportsSound("x.rol", SoundKind.Mt32), "");
        check("filecap: sop sound", FileCapabilities.SupportsSound("x.sop", SoundKind.Original) && !FileCapabilities.SupportsSound("x.sop", SoundKind.Chip), "");
        check("filecap: midi sound", new[] { SoundKind.Original, SoundKind.Windows, SoundKind.Mt32, SoundKind.Chip }.All(k => FileCapabilities.SupportsSound("x.mid", k)), "");
        check("filecap: vgm sound", FileCapabilities.SupportsSound("x.vgm", SoundKind.Original) && !FileCapabilities.SupportsSound("x.vgm", SoundKind.Chip), "");
        check("filecap: no song = all sounds", FileCapabilities.SupportsSound(null, SoundKind.Mt32), "");
        check("filecap: grey note", FileCapabilities.SoundNote("x.vgm", SoundKind.Windows) != null && FileCapabilities.SoundNote("x.mid", SoundKind.Windows) == null, "");

        // 보내기: ROL → Composer · Note · Orgel, VGM → 노트 변환, MIDI · XM → 재생만, S3M → Tracker, MP3 → Transcribe
        check("filecap: rol targets", FileCapabilities.CanSendTo("x.rol", SongTarget.Composer) && FileCapabilities.CanSendTo("x.rol", SongTarget.Orgel) && !FileCapabilities.CanSendTo("x.rol", SongTarget.Tracker), "");
        check("filecap: vgm → note (convert)", FileCapabilities.CanSendTo("x.vgm", SongTarget.Note) && FileCapabilities.SendNote("x.vgm", SongTarget.Note) != null, "");
        check("filecap: midi → composer (convert)", FileCapabilities.CanSendTo("x.mid", SongTarget.Composer) && FileCapabilities.SendNote("x.mid", SongTarget.Note) != null && !FileCapabilities.CanSendTo("x.mid", SongTarget.Tracker), "");
        check("filecap: xm play only", FileCapabilities.CanSendTo("x.xm", SongTarget.Jukebox) && !FileCapabilities.CanSendTo("x.xm", SongTarget.Tracker), "");
        check("filecap: s3m → tracker", FileCapabilities.CanSendTo("x.s3m", SongTarget.Tracker) && !FileCapabilities.CanSendTo("x.s3m", SongTarget.Composer), "");
        check("filecap: mp3 → transcribe", FileCapabilities.CanSendTo("x.mp3", SongTarget.Transcribe) && !FileCapabilities.CanSendTo("x.mp3", SongTarget.Jukebox), "");

        // 열기 갈래: 모든 재생 확장자가 어느 갈래엔가 든다
        var groups = FileCapabilities.OpenGroups;
        var inGroups = groups.Skip(1).SelectMany(g => g.Extensions).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var missing = FileCapabilities.PlayableExtensions.Where(e => !inGroups.Contains(e)).ToList();
        check("filecap: open groups cover playable", missing.Count == 0, string.Join(" ", missing));
        check("filecap: first group = all supported", groups[0].Name == "All Supported Songs" && groups[0].Extensions.Contains(".mp3"), "");
    }
}
