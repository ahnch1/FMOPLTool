// ZX 스펙트럼 AY 트래커 곡 (PT2 · STC · ASC · SQT) 공통 틀: zxtune (vitamin.caig, modizer libs/libzxtune) core/plugins/players/tracking.cpp ·
// track_model.h · ay/aym_base_track.cpp · ay/freq_tables.cpp를 옮김. 형식마다 읽기 (formats/chiptune/aym) + 재생 (core/plugins/players/ay/*_supp.cpp)은 따로.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace AdlibComposer.Formats.Zx;

/// <summary>원본 Devices::AYM::Registers: 이 프레임에 쓴 레지스터 (마스크) + 값.</summary>
public struct AyFrame
{
    public int Mask;
    public byte[] Data;
    public static AyFrame New() { var f = new AyFrame { Data = new byte[14] }; f.Set(7, 0); return f; }   // 원본 TrackBuilder: 믹서 = 0으로 시작
    public void Set(int r, int v) { Mask |= 1 << r; Data[r] = (byte)v; }
    public void Or(int r, int v) { Mask |= 1 << r; Data[r] = (byte)(Data[r] | v); }
    public bool Has(int r) { return (Mask & (1 << r)) != 0; }
}

/// <summary>원본 Command (형식마다 종류 번호).</summary>
public sealed class Command
{
    public int Type, Param1, Param2, Param3;
    public Command(int type, int p1 = 0, int p2 = 0, int p3 = 0) { Type = type; Param1 = p1; Param2 = p2; Param3 = p3; }
}

/// <summary>원본 MutableCell: 깃발로 있는 값만.</summary>
public sealed class Cell
{
    public bool? Enabled;
    public int? Note, Sample, Ornament, Volume;
    public readonly List<Command> Commands = new List<Command>();
    public bool HasData { get { return Enabled != null || Note != null || Sample != null || Ornament != null || Volume != null || Commands.Count > 0; } }
    public Command Find(int type) { return Commands.FirstOrDefault(c => c.Type == type); }
}

public sealed class Line
{
    public readonly Cell[] Channels;
    public int Tempo;
    public Line(int channels) { Channels = new Cell[channels]; for (int i = 0; i < channels; i++) Channels[i] = new Cell(); }
    /// <summary>원본 GetChannel: 자료가 없으면 null.</summary>
    public Cell Get(int i) { return Channels[i].HasData ? Channels[i] : null; }
}

/// <summary>원본 SparsedMutablePattern: 줄은 띄엄띄엄, 크기 = 마지막 줄 + 1 또는 Finish 값.</summary>
public sealed class Pattern
{
    public readonly Dictionary<int, Line> Lines = new Dictionary<int, Line>();
    public int Size;
    public Line Get(int row) { return row < Size && Lines.TryGetValue(row, out var l) ? l : null; }
    public Line Add(int row, int channels) { var l = new Line(channels); Lines[row] = l; if (row >= Size) Size = row + 1; return l; }
}

/// <summary>원본 TrackModel (첫 템포 · 위치 목록 · 패턴들).</summary>
public class TrackModel
{
    public int InitialTempo, Loop;
    public List<int> Order = new List<int>();
    public readonly Dictionary<int, Pattern> Patterns = new Dictionary<int, Pattern>();
    public Pattern GetPattern(int i) { return Patterns.TryGetValue(i, out var p) ? p : new Pattern(); }
}

/// <summary>원본 TrackStateCursor + TrackStateIteratorImpl (되돌아가면 원본처럼 루프 자리 상태로 — 템포는 처음부터 걸어 잰 값).</summary>
public sealed class TrackCursor
{
    private readonly TrackModel m;
    public int Frame, Position, PatternIndex, LineIndex, Quirk, Tempo;
    public Pattern Pat;
    public Line LineObj;
    private (int frame, int pos, int pat, int line, int quirk, int tempo)? loopState;

    public TrackCursor(TrackModel model) { m = model; Reset(); }

    public bool IsValid { get { return Position < m.Order.Count; } }

    public void Reset() { Frame = 0; Tempo = m.InitialTempo; SetPosition(0); }

    private void SetPosition(int pos)
    {
        Position = pos;
        if (IsValid) SetPattern(m.Order[Position]);
        else { PatternIndex = 0; Pat = new Pattern(); SetLine(0); }
    }

    private void SetPattern(int p) { PatternIndex = p; Pat = m.GetPattern(p); SetLine(0); }

    private void SetLine(int line)
    {
        Quirk = 0;
        LineIndex = line;
        LineObj = Pat.Get(LineIndex);
        if (LineObj != null && LineObj.Tempo != 0) Tempo = LineObj.Tempo;
    }

    private bool NextQuirk() { ++Frame; return ++Quirk < Tempo; }
    private bool NextLine() { SetLine(LineIndex + 1); return LineIndex < Pat.Size; }
    private bool NextPosition() { SetPosition(Position + 1); return IsValid; }
    private bool NextFrameRaw() { return NextQuirk() || NextLine() || NextPosition(); }

    public void Seek(int position)
    {
        if (Position > position || (Position == position && (LineIndex != 0 || Quirk != 0))) Reset();
        int guard = 0;
        while (IsValid && Position != position && guard++ < 1000000)
        {
            Frame += Tempo;
            if (!NextLine()) NextPosition();
        }
    }

    /// <summary>원본 NextFrame(looped = true).</summary>
    public void NextFrame()
    {
        if (!IsValid) return;
        if (!NextFrameRaw())
        {
            if (loopState is var s && s != null)
            {
                var v = s.Value;
                SetPosition(v.pos);
                SetLine(v.line);
                Quirk = v.quirk; Tempo = v.tempo; Frame = v.frame;
            }
            else
            {
                Seek(m.Loop);
                loopState = (Frame, Position, PatternIndex, LineIndex, Quirk, Tempo);
            }
        }
    }

    /// <summary>원본 InformationImpl: (전체 프레임 수, 루프 프레임).</summary>
    public static (int frames, int loop) Info(TrackModel model)
    {
        var c = new TrackCursor(model);
        c.Seek(model.Loop);
        int loop = c.Frame;
        c.Seek(model.Order.Count);
        return (c.Frame, loop);
    }
}

/// <summary>원본 ChannelBuilder · TrackBuilder (프레임 하나의 레지스터 만들기).</summary>
public sealed class TrackBuilder
{
    public AyFrame Data = AyFrame.New();
    public readonly ushort[] Table;
    public TrackBuilder(ushort[] table) { Table = table; }

    public void SetTone(int ch, int halfTones, int offset)
    {
        int h = Math.Max(0, Math.Min(Table.Length - 1, halfTones));
        SetTone(ch, (Table[h] + offset) & 0xfff);
    }
    public void SetTone(int ch, int tone) { Data.Set(2 * ch, tone & 0xff); Data.Set(2 * ch + 1, (tone >> 8) & 0xff); }
    public void SetLevel(int ch, int level) { Data.Set(8 + ch, Math.Max(0, Math.Min(15, level))); }
    public void DisableTone(int ch) { Data.Or(7, 1 << ch); }
    public void EnableEnvelope(int ch) { Data.Or(8 + ch, 0x10); }
    public void DisableNoise(int ch) { Data.Or(7, 8 << ch); }
    public void SetNoise(int level) { Data.Set(6, level & 31); }
    public void SetEnvelopeType(int type) { Data.Set(13, type); }
    public void SetEnvelopeTone(int tone) { Data.Set(11, tone & 0xff); Data.Set(12, (tone >> 8) & 0xff); }
    public int GetFrequency(int halfTone) { return Table[halfTone]; }
    public int GetSlidingDifference(int from, int to)
    {
        int f = Math.Max(0, Math.Min(Table.Length - 1, from)), t = Math.Max(0, Math.Min(Table.Length - 1, to));
        return Table[t] - Table[f];
    }
}

/// <summary>형식마다의 재생기 (원본 DataRenderer).</summary>
public interface IZxRenderer
{
    void Synthesize(TrackCursor state, TrackBuilder track);
}

/// <summary>읽은 곡 하나: 모델 + 재생기 + 음 표 + 제목.</summary>
public sealed class ZxTune
{
    public string Format = "", Title = "", Author = "", Program = "";
    public TrackModel Model;
    public Func<IZxRenderer> Renderer;
    public ushort[] Table;

    /// <summary>원본 DataIterator: 프레임마다 GetData → NextFrame(되돌아감 포함).</summary>
    public IEnumerable<AyFrame> Frames()
    {
        var c = new TrackCursor(Model);
        var r = Renderer();
        while (c.IsValid)
        {
            var b = new TrackBuilder(Table);
            r.Synthesize(c, b);
            yield return b.Data;
            c.NextFrame();
        }
    }
}

/// <summary>원본 freq_tables.cpp (쓰는 것만).</summary>
public static class FreqTables
{
    public static readonly ushort[] SoundTracker = {
        0xef8, 0xe10, 0xd60, 0xc80, 0xbd8, 0xb28, 0xa88, 0x9f0, 0x960, 0x8e0, 0x858, 0x7e0, 0x77c, 0x708, 0x6b0, 0x640, 0x5ec, 0x594, 0x544, 0x4f8, 0x4b0, 0x470, 0x42c, 0x3f0,
        0x3be, 0x384, 0x358, 0x320, 0x2f6, 0x2ca, 0x2a2, 0x27c, 0x258, 0x238, 0x216, 0x1f8, 0x1df, 0x1c2, 0x1ac, 0x190, 0x17b, 0x165, 0x151, 0x13e, 0x12c, 0x11c, 0x10b, 0x0fc,
        0x0ef, 0x0e1, 0x0d6, 0x0c8, 0x0bd, 0x0b2, 0x0a8, 0x09f, 0x096, 0x08e, 0x085, 0x07e, 0x077, 0x070, 0x06b, 0x064, 0x05e, 0x059, 0x054, 0x04f, 0x04b, 0x047, 0x042, 0x03f,
        0x03b, 0x038, 0x035, 0x032, 0x02f, 0x02c, 0x02a, 0x027, 0x025, 0x023, 0x021, 0x01f, 0x01d, 0x01c, 0x01a, 0x019, 0x017, 0x016, 0x015, 0x013, 0x012, 0x011, 0x010, 0x00f };
    public static readonly ushort[] Asm = {
        0xedc, 0xe07, 0xd3e, 0xc80, 0xbcc, 0xb22, 0xa82, 0x9ec, 0x95c, 0x8d6, 0x858, 0x7e0, 0x76e, 0x704, 0x69f, 0x640, 0x5e6, 0x591, 0x541, 0x4f6, 0x4ae, 0x46b, 0x42c, 0x3f0,
        0x3b7, 0x382, 0x34f, 0x320, 0x2f3, 0x2c8, 0x2a1, 0x27b, 0x257, 0x236, 0x216, 0x1f8, 0x1dc, 0x1c1, 0x1a8, 0x190, 0x179, 0x164, 0x150, 0x13d, 0x12c, 0x11b, 0x10b, 0x0fc,
        0x0ee, 0x0e0, 0x0d4, 0x0c8, 0x0bd, 0x0b2, 0x0a8, 0x09f, 0x096, 0x08d, 0x085, 0x07e, 0x077, 0x070, 0x06a, 0x064, 0x05e, 0x059, 0x054, 0x050, 0x04b, 0x047, 0x043, 0x03f,
        0x03c, 0x038, 0x035, 0x032, 0x02f, 0x02d, 0x02a, 0x028, 0x026, 0x024, 0x022, 0x020, 0x01e, 0x01c, 0x01a, 0x019, 0x017, 0x016, 0x015, 0x014, 0x013, 0x012, 0x011, 0x010 };
    public static readonly ushort[] SqTracker = {
        0xd5d, 0xc9c, 0xbe7, 0xb3c, 0xa9b, 0xa02, 0x973, 0x8eb, 0x86b, 0x7f2, 0x780, 0x714, 0x6ae, 0x64e, 0x5f4, 0x59e, 0x54f, 0x501, 0x4b9, 0x475, 0x435, 0x3f9, 0x3c0, 0x38a,
        0x357, 0x327, 0x2fa, 0x2cf, 0x2a7, 0x281, 0x25d, 0x23b, 0x21b, 0x1fc, 0x1e0, 0x1c5, 0x1ac, 0x194, 0x17d, 0x168, 0x153, 0x140, 0x12e, 0x11d, 0x10d, 0x0fe, 0x0f0, 0x0e2,
        0x0d6, 0x0ca, 0x0be, 0x0b4, 0x0aa, 0x0a0, 0x097, 0x08f, 0x087, 0x07f, 0x078, 0x071, 0x06b, 0x065, 0x05f, 0x05a, 0x055, 0x050, 0x04c, 0x047, 0x043, 0x040, 0x03c, 0x039,
        0x035, 0x032, 0x030, 0x02d, 0x02a, 0x028, 0x026, 0x024, 0x022, 0x020, 0x01e, 0x01c, 0x01b, 0x019, 0x018, 0x016, 0x015, 0x014, 0x013, 0x012, 0x011, 0x010, 0x00f, 0x00e };
    public static readonly ushort[] ProTracker2 = {
        0xef8, 0xe10, 0xd60, 0xc80, 0xbd8, 0xb28, 0xa88, 0x9f0, 0x960, 0x8e0, 0x858, 0x7e0, 0x77c, 0x708, 0x6b0, 0x640, 0x5ec, 0x594, 0x544, 0x4f8, 0x4b0, 0x470, 0x42c, 0x3fd,
        0x3be, 0x384, 0x358, 0x320, 0x2f6, 0x2ca, 0x2a2, 0x27c, 0x258, 0x238, 0x216, 0x1f8, 0x1df, 0x1c2, 0x1ac, 0x190, 0x17b, 0x165, 0x151, 0x13e, 0x12c, 0x11c, 0x10a, 0x0fc,
        0x0ef, 0x0e1, 0x0d6, 0x0c8, 0x0bd, 0x0b2, 0x0a8, 0x09f, 0x096, 0x08e, 0x085, 0x07e, 0x077, 0x070, 0x06b, 0x064, 0x05e, 0x059, 0x054, 0x04f, 0x04b, 0x047, 0x042, 0x03f,
        0x03b, 0x038, 0x035, 0x032, 0x02f, 0x02c, 0x02a, 0x027, 0x025, 0x023, 0x021, 0x01f, 0x01d, 0x01c, 0x01a, 0x019, 0x017, 0x016, 0x015, 0x013, 0x012, 0x011, 0x010, 0x00f };
}

/// <summary>PT2 · STC · ASC · SQT 불러오기: 형식마다 읽고 프레임 → VGM (AY 1.75MHz, 50Hz, 원본 루프 프레임에서 루프).</summary>
public static class ZxTrackers
{
    public static readonly string[] Extensions = { ".pt2", ".stc", ".asc", ".sqt" };
    public const double Clock = 1750000;

    public static ZxTune Parse(byte[] data, string ext)
    {
        switch (ext.ToLowerInvariant())
        {
            case ".pt2": return Pt2.Parse(data);
            case ".stc": return Stc.Parse(data);
            case ".asc": return Asc.Parse(data);
            case ".sqt": return Sqt.Parse(data);
            default: return null;
        }
    }

    public static VgmSong Load(string path)
    {
        var data = File.ReadAllBytes(path);
        var t = Parse(data, Path.GetExtension(path)) ?? throw new InvalidDataException(Path.GetExtension(path).TrimStart('.').ToUpperInvariant() + " 곡이 아닙니다.");
        var v = Render(t, Path.GetFileNameWithoutExtension(path));
        v.FilePath = path;
        return v;
    }

    public static VgmSong Render(ZxTune t, string name)
    {
        var (frames, loop) = TrackCursor.Info(t.Model);
        var w = new VgmWriter { System = "ZX Spectrum (" + t.Format + ")", Title = t.Title.Length > 0 ? t.Title : name, Author = t.Author, Notes = t.Program };
        w.SetClock(VgmWriter.ClockAy8910, Clock);
        w.SetHeaderByte(0x78, 0x00);
        w.SetHeaderByte(0x79, 0x01);
        var last = Enumerable.Repeat(-1, 14).ToArray();
        int f = 0;
        foreach (var fr in t.Frames())
        {
            if (f >= frames) break;
            if (f == loop && frames > 0) { w.MarkLoop(); for (int r = 0; r < 14; r++) last[r] = -1; }
            for (int r = 0; r < 14; r++)
            {
                if (!fr.Has(r)) continue;
                int v = fr.Data[r];
                if (r != 13 && v == last[r]) continue;   // R13은 쓸 때마다 엔벨로프를 다시 시작
                last[r] = v;
                w.Write(0xA0, r, v);
            }
            w.Wait(882);
            f++;
        }
        var song = VgmFormat.Read(w.ToArray());
        song.TitleEn = w.Title;
        song.AuthorEn = t.Author;
        song.SourceFormat = t.Format + (t.Program.Length > 0 ? " (" + t.Program + ")" : "") + " · " + frames + " 프레임" + (loop > 0 ? " · 루프 " + loop : "");
        return song;
    }

    /// <summary>시험용: 기준 프로그램 (tests/refharness/zxay_harness.cpp)과 같은 기록 — 프레임마다 "f 마스크 r0 … r13" (안 쓴 레지스터는 00).</summary>
    public static string Trace(ZxTune t, int frames)
    {
        var sb = new StringBuilder();
        int f = 0;
        foreach (var fr in t.Frames())
        {
            if (f >= frames) break;
            sb.Append(f).Append(' ').Append(fr.Mask.ToString("x4"));
            for (int r = 0; r < 14; r++) sb.Append(' ').Append((fr.Has(r) ? fr.Data[r] : 0).ToString("x2"));
            sb.Append('\n');
            f++;
        }
        return sb.ToString();
    }

    public static string Text(byte[] d, int at, int len)
    {
        if (at >= d.Length) return "";
        len = Math.Min(len, d.Length - at);
        return Encoding.Latin1.GetString(d, at, len).TrimEnd(' ', '\0');
    }
}
