// SQT (ZX 스펙트럼 SQ-Tracker, 컴파일한 곡): zxtune formats/chiptune/aym/sqtracker_compiled.cpp (읽기) + core/plugins/players/ay/sqt_supp.cpp (재생)를 옮김.
// 원본처럼 위치마다 채널 셋이 따로 패턴을 고르므로 같은 위치끼리 묶어 위치마다 3채널 패턴을 새로 만든다 (CreateFlatOrderlist · CreateFlatPatterns).
using System;
using System.Collections.Generic;
using System.Linq;

namespace AdlibComposer.Formats.Zx;

public static class Sqt
{
    private const int MaxSize = 0x3600, MinPatternSize = 11, MaxPatternSize = 64, SampleSize = 32, OrnamentSize = 32;
    private const int TempoAddon = 1, Envelope = 2, Gliss = 3, Attenuation = 4, AttenuationAddon = 5;

    private sealed class SampleLine { public int Level, Noise, ToneDeviation; public bool EnableNoise, EnableTone; }
    private sealed class Sample { public int Loop, LoopSize; public List<SampleLine> Lines = new List<SampleLine>(); public SampleLine Get(uint i) { return i < (uint)Lines.Count ? Lines[(int)i] : Stub; } private static readonly SampleLine Stub = new SampleLine(); }
    private sealed class Ornament { public int Loop, LoopSize; public List<int> Lines = new List<int>(); public int Get(uint i) { return i < (uint)Lines.Count ? Lines[(int)i] : 0; } }

    private sealed class PosChannel { public int Pattern, Transposition, Attenuation; public bool EnabledEffects = true; }
    private sealed class Position
    {
        public int Tempo;
        public readonly PosChannel[] Channels = { new PosChannel(), new PosChannel(), new PosChannel() };
        public string Key { get { return Tempo + ":" + string.Join(",", Channels.Select(c => c.Pattern + "/" + c.Transposition + "/" + c.Attenuation + "/" + c.EnabledEffects)); } }
    }

    private sealed class Model : TrackModel
    {
        public readonly List<Position> Positions = new List<Position>();
        public readonly Dictionary<int, Sample> Samples = new Dictionary<int, Sample>();
        public readonly Dictionary<int, Ornament> Ornaments = new Dictionary<int, Ornament>();
    }

    public static ZxTune Parse(byte[] raw)
    {
        int size = Math.Min(raw.Length, MaxSize);
        var d = raw;
        int B(long o) { if (o < 0 || o >= size) throw new IndexOutOfRangeException(); return d[o]; }
        int W(long o) { return B(o) | B(o + 1) << 8; }
        try
        {
            if (size < 12) return null;
            int samplesOfs = W(2), ornamentsOfs = W(4), patternsOfs = W(6), positionsOfs = W(8), loopOfs = W(10);
            if (samplesOfs < 10) return null;
            int delta = samplesOfs - 10;
            var m = new Model();
            // 위치 (7바이트: C · B · A 채널 (패턴 · 조옮김/감쇠) + 템포, 패턴 0이면 끝)
            long posOffset = positionsOfs - delta, loopOffset = loopOfs - delta;
            int loopPos = 0;
            for (int pos = 0; ; ++pos)
            {
                if (posOffset == loopOffset) loopPos = pos;
                if (posOffset >= 0 && posOffset + 7 <= size)
                {
                    int cP = d[posOffset], bP = d[posOffset + 2], aP = d[posOffset + 4];
                    if ((cP & 127) == 0 || (bP & 127) == 0 || (aP & 127) == 0) break;
                    var p = new Position { Tempo = d[posOffset + 6] };
                    PosCh(d[posOffset], d[posOffset + 1], p.Channels[2]);
                    PosCh(d[posOffset + 2], d[posOffset + 3], p.Channels[1]);
                    PosCh(d[posOffset + 4], d[posOffset + 5], p.Channels[0]);
                    m.Positions.Add(p);
                    posOffset += 7;
                }
                else
                {
                    if ((B(posOffset) & 127) != 0) return null;
                    break;
                }
            }
            if (m.Positions.Count == 0) return null;
            var usedPatterns = new SortedSet<int>(m.Positions.SelectMany(p => p.Channels.Select(c => c.Pattern)));
            var usedSamples = new SortedSet<int>();
            var usedOrnaments = new SortedSet<int>();
            // 원 패턴 (채널 하나짜리)
            var raw1 = new Dictionary<int, Pattern>();
            foreach (int pi in usedPatterns)
            {
                long entry = patternsOfs + pi * 2L;
                if (entry < delta) return null;
                int addr = W(entry - delta);
                if (addr < delta) return null;
                raw1[pi] = ParsePattern(d, size, addr - delta, usedSamples, usedOrnaments);
            }
            if (usedSamples.Count == 0) return null;
            foreach (int si in usedSamples)
            {
                long entry = samplesOfs + si * 2L;
                if (entry < delta) return null;
                int addr = W(entry - delta);
                if (addr < delta) return null;
                long at = addr - delta;
                B(at + 2 + 3 * SampleSize - 1);
                var s = new Sample();
                for (int i = 0; i < SampleSize; i++)
                {
                    int vn = d[at + 2 + 3 * i], fl = d[at + 3 + 3 * i], dl = d[at + 4 + 3 * i];
                    int dev = dl | ((fl & 15) << 8);
                    s.Lines.Add(new SampleLine { Level = vn & 15, Noise = ((vn & 240) >> 3) | ((fl & 128) >> 7), EnableNoise = (fl & 32) != 0, EnableTone = (fl & 64) != 0, ToneDeviation = (fl & 16) != 0 ? dev : -dev });
                }
                s.Loop = Math.Min((int)d[at], SampleSize);
                s.LoopSize = Math.Min((int)d[at + 1], SampleSize - s.Loop);
                m.Samples[si] = s;
            }
            foreach (int oi in usedOrnaments)
            {
                long entry = ornamentsOfs + oi * 2L;
                if (entry < delta) return null;
                int addr = W(entry - delta);
                if (addr < delta) return null;
                long at = addr - delta;
                B(at + 2 + OrnamentSize - 1);
                var o = new Ornament();
                for (int i = 0; i < OrnamentSize; i++) o.Lines.Add((sbyte)d[at + 2 + i]);
                o.Loop = Math.Min((int)d[at], OrnamentSize);
                o.LoopSize = Math.Min((int)d[at + 1], OrnamentSize - o.Loop);
                m.Ornaments[oi] = o;
            }
            Flatten(m, raw1, loopPos);
            return new ZxTune { Format = "SQT", Program = "SQ-Tracker", Model = m, Table = FreqTables.SqTracker, Renderer = () => new Renderer(m) };
        }
        catch (IndexOutOfRangeException) { return null; }
        catch (KeyNotFoundException) { return null; }
    }

    private static void PosCh(int pattern, int ta, PosChannel dst)
    {
        dst.Pattern = pattern & 127;
        int tr = ta >> 4;
        dst.Transposition = tr < 9 ? tr : -(tr - 9) - 1;
        dst.Attenuation = ta & 15;
        dst.EnabledEffects = (pattern & 128) != 0;
    }

    // ------------------------------------------------------------ 원 패턴 읽기

    private sealed class State { public int Counter; public long Cursor; public uint LastNote; public long LastNoteStart; public bool RepeatLastNote; }

    private static Pattern ParsePattern(byte[] d, int size, long at, SortedSet<int> samples, SortedSet<int> ornaments)
    {
        int Peek(long o) { if (o < 0 || o >= size) throw new IndexOutOfRangeException(); return d[o]; }
        int patSize = Peek(at);
        if (patSize < MinPatternSize || patSize > MaxPatternSize) throw new IndexOutOfRangeException();
        var pat = new Pattern();
        var st = new State { Cursor = at + 1 };
        int lineIdx = 0;
        for (; lineIdx < patSize; ++lineIdx)
        {
            if (st.Counter != 0)
            {
                --st.Counter;
                if (st.RepeatLastNote) { var l = pat.Add(lineIdx, 1); Note(d, size, st.LastNoteStart, l, samples, ornaments); }
            }
            else
            {
                var l = pat.Add(lineIdx, 1);
                LineCmd(d, size, st, l, samples, ornaments);
            }
        }
        pat.Size = lineIdx;
        return pat;
    }

    private static void SetSample(Cell c, int s, SortedSet<int> samples) { samples.Add(s); c.Enabled = true; c.Sample = s; }

    private static void LineCmd(byte[] d, int size, State st, Line line, SortedSet<int> samples, SortedSet<int> ornaments)
    {
        int Peek(long o) { if (o < 0 || o >= size) throw new IndexOutOfRangeException(); return d[o]; }
        var cell = line.Channels[0];
        st.RepeatLastNote = false;
        int cmd = Peek(st.Cursor++);
        if (cmd <= 0x5f)
        {
            st.LastNote = (uint)cmd;
            st.LastNoteStart = st.Cursor - 1;
            cell.Note = cmd;
            st.Cursor = NoteParameters(d, size, st.Cursor, line, samples, ornaments);
        }
        else if (cmd <= 0x6e) Effect(cmd - 0x60, Peek(st.Cursor++), line, cell);
        else if (cmd == 0x6f) cell.Enabled = false;
        else if (cmd <= 0x7f) { cell.Enabled = false; Effect(cmd - 0x6f, Peek(st.Cursor++), line, cell); }
        else if (cmd <= 0x9f)
        {
            if (st.LastNoteStart == 0) throw new IndexOutOfRangeException();
            uint addon = (uint)(cmd & 15);
            if ((cmd & 16) != 0) st.LastNote -= addon; else st.LastNote += addon;
            cell.Note = unchecked((int)st.LastNote);
            Note(d, size, st.LastNoteStart, line, samples, ornaments);
        }
        else if (cmd <= 0xbf)
        {
            st.Counter = cmd & 15;
            if ((cmd & 16) != 0)
            {
                st.RepeatLastNote |= st.Counter != 0;
                Note(d, size, st.LastNoteStart, line, samples, ornaments);
            }
        }
        else
        {
            st.LastNoteStart = st.Cursor - 1;
            SetSample(cell, cmd & 31, samples);
        }
    }

    private static void Note(byte[] d, int size, long cursor, Line line, SortedSet<int> samples, SortedSet<int> ornaments)
    {
        if (cursor < 0 || cursor >= size) throw new IndexOutOfRangeException();
        int cmd = d[cursor];
        if (cmd < 0x80) NoteParameters(d, size, cursor + 1, line, samples, ornaments);
        else SetSample(line.Channels[0], cmd & 31, samples);
    }

    private static long NoteParameters(byte[] d, int size, long start, Line line, SortedSet<int> samples, SortedSet<int> ornaments)
    {
        int Peek(long o) { if (o < 0 || o >= size) throw new IndexOutOfRangeException(); return d[o]; }
        var cell = line.Channels[0];
        long cursor = start;
        int cmd = Peek(cursor++);
        if ((cmd & 128) != 0)
        {
            int sample = (cmd >> 1) & 31;
            if (sample != 0) SetSample(cell, sample, samples);
            if ((cmd & 64) != 0)
            {
                int param = Peek(cursor++);
                int orn = (param >> 4) | ((cmd & 1) << 4);
                if (orn != 0) { ornaments.Add(orn); cell.Ornament = orn; }
                int eff = param & 15;
                if (eff != 0) Effect(eff, Peek(cursor++), line, cell);
            }
        }
        else Effect(cmd, Peek(cursor++), line, cell);
        return cursor;
    }

    private static void Effect(int code, int param, Line line, Cell cell)
    {
        switch (unchecked((uint)(code - 1)))
        {
            case 0: cell.Commands.Add(new Command(Attenuation, param & 15)); break;
            case 1: cell.Commands.Add(new Command(AttenuationAddon, (sbyte)param)); break;
            case 2: cell.Commands.Add(new Command(Attenuation, param, 1)); break;
            case 3: cell.Commands.Add(new Command(AttenuationAddon, (sbyte)param, 1)); break;
            case 4: line.Tempo = (param & 31) != 0 ? param & 31 : 32; break;
            case 5: cell.Commands.Add(new Command(TempoAddon, param)); break;
            case 6: cell.Commands.Add(new Command(Gliss, -param)); break;
            case 7: cell.Commands.Add(new Command(Gliss, param)); break;
            default: cell.Commands.Add(new Command(Envelope, (code - 1) & 15, param)); break;
        }
    }

    // ------------------------------------------------------------ 위치마다 3채널 패턴으로

    private static void Flatten(Model m, Dictionary<int, Pattern> raw, int loop)
    {
        var uniq = new Dictionary<string, int>();
        foreach (var p in m.Positions)
        {
            string k = p.Key;
            if (!uniq.TryGetValue(k, out int idx)) { idx = uniq.Count; uniq[k] = idx; }
            m.Order.Add(idx);
        }
        m.Loop = loop;
        m.InitialTempo = 0;
        for (int pos = 0; pos < m.Order.Count; pos++)
        {
            int pi = m.Order[pos];
            if (m.Patterns.ContainsKey(pi)) continue;
            var attrs = m.Positions[pos];
            var pat = new Pattern();
            m.Patterns[pi] = pat;
            var subs = attrs.Channels.Select(c => raw[c.Pattern]).ToArray();
            int maxLines = subs[2].Size;
            int helperTempo = 0;
            int tempo = attrs.Tempo;
            for (int row = 0; row != maxLines; ++row)
            {
                Line cur = null;
                Line Get() { return cur ??= pat.Add(row, 3); }
                var sl = subs.Select(s => s.Get(row)).ToArray();
                if (sl[0] != null || sl[1] != null || sl[2] != null)
                {
                    var outLine = Get();
                    for (int i = 0; i != 3; ++i)
                    {
                        int chan = 2 - i;
                        var line = sl[chan];
                        if (line == null) continue;
                        bool fx = attrs.Channels[chan].EnabledEffects;
                        int nt = fx ? line.Tempo : 0;
                        if (nt != 0) tempo = nt;
                        var inCell = line.Get(0);
                        if (inCell == null) continue;
                        var oc = outLine.Channels[chan];
                        int addon = 0;
                        if (inCell.Enabled != null) oc.Enabled = inCell.Enabled;
                        if (inCell.Note != null) oc.Note = inCell.Note;
                        if (inCell.Sample != null) oc.Sample = inCell.Sample;
                        if (inCell.Ornament != null) oc.Ornament = inCell.Ornament;
                        foreach (var c in inCell.Commands)
                        {
                            if (c.Type == TempoAddon) { if (fx) addon += c.Param1; continue; }
                            if ((c.Type == Attenuation || c.Type == AttenuationAddon) && !fx) continue;
                            oc.Commands.Add(new Command(c.Type, c.Param1, c.Param2, c.Param3));
                        }
                        if (addon != 0) tempo = (tempo + addon) & 31;
                    }
                }
                int real = tempo != 0 ? tempo : 32;
                if (real != helperTempo) Get().Tempo = helperTempo = real;
            }
            pat.Size = maxLines;
        }
    }

    // ------------------------------------------------------------ 재생

    private sealed class Chan
    {
        public uint Note, Attenuation, SampleTick, SamplePos, OrnamentTick, OrnamentPos;
        public int Transposition, Sliding, Glissade;
        public Sample Smp;
        public Ornament Orn;
        public bool Envelope;
        public void AddAttenuation(int delta) { Attenuation = (uint)((Attenuation + delta) & 15); }
    }

    private sealed class Renderer : IZxRenderer
    {
        private readonly Model m;
        private readonly Chan[] ch = { new Chan(), new Chan(), new Chan() };
        public Renderer(Model m) { this.m = m; }

        public void Synthesize(TrackCursor state, TrackBuilder track)
        {
            if (state.Quirk == 0)
            {
                if (state.LineIndex == 0)
                {
                    var a = m.Positions[state.Position];
                    for (int c = 0; c < 3; c++) { ch[c].Attenuation = (uint)a.Channels[c].Attenuation; ch[c].Transposition = a.Channels[c].Transposition; }
                }
                if (state.LineObj != null)
                    for (int i = 0; i < 3; i++) { int c = 2 - i; var src = state.LineObj.Get(c); if (src != null) NewState(src, ch[c], track); }
            }
            for (int i = 0; i < 3; i++) { int c = 2 - i; Channel(c, ch[c], track); }
        }

        private void NewState(Cell src, Chan dst, TrackBuilder track)
        {
            if (src.Enabled is bool en && !en) { dst.Smp = null; dst.Orn = null; }
            if (src.Note is int n) dst.Note = unchecked((uint)n);
            if (src.Sample is int s)
            {
                dst.Smp = m.Samples.TryGetValue(s, out var smp) ? smp : null;
                dst.SampleTick = 32; dst.SamplePos = 0; dst.Orn = null; dst.Envelope = false; dst.Glissade = 0;
            }
            if (src.Ornament is int o) { dst.Orn = m.Ornaments.TryGetValue(o, out var orn) ? orn : null; dst.OrnamentTick = 32; dst.OrnamentPos = 0; }
            foreach (var c in src.Commands)
            {
                switch (c.Type)
                {
                    case Envelope: track.SetEnvelopeType(c.Param1); track.SetEnvelopeTone(c.Param2); dst.Envelope = true; break;
                    case Gliss: dst.Glissade = c.Param1; dst.Sliding = 0; break;
                    case Attenuation:
                        if (c.Param2 != 0) foreach (var x in ch) x.Attenuation = (uint)c.Param1;
                        else dst.Attenuation = (uint)c.Param1;
                        break;
                    case AttenuationAddon:
                        if (c.Param2 != 0) foreach (var x in ch) x.AddAttenuation(c.Param1);
                        else dst.AddAttenuation(c.Param1);
                        break;
                }
            }
        }

        private static void Channel(int c, Chan dst, TrackBuilder track)
        {
            if (dst.Smp == null) { track.SetLevel(c, 0); track.DisableNoise(c); track.DisableTone(c); return; }
            var line = dst.Smp.Get(dst.SamplePos++);
            track.SetLevel(c, unchecked((int)((uint)line.Level - dst.Attenuation)));
            if (line.Level == 0 && dst.Envelope) track.EnableEnvelope(c);
            if (line.EnableNoise) track.SetNoise(line.Noise);
            else track.DisableNoise(c);
            if (!line.EnableTone) track.DisableTone(c);
            int note = unchecked((int)dst.Note);
            if (dst.Orn != null)
            {
                note += dst.Orn.Get(dst.OrnamentPos++);
                if (--dst.OrnamentTick == 0)
                {
                    if (dst.Orn.Loop != 32) { dst.OrnamentPos = (uint)dst.Orn.Loop; dst.OrnamentTick = (uint)dst.Orn.LoopSize; }
                    else { dst.OrnamentPos = (uint)dst.Smp.Loop; dst.OrnamentTick = (uint)dst.Smp.LoopSize; }
                }
            }
            note += dst.Transposition;
            int offset = line.ToneDeviation + (dst.Glissade != 0 ? dst.Sliding : 0);
            track.SetTone(c, note, offset);
            if (--dst.SampleTick == 0)
            {
                dst.SampleTick = (uint)dst.Smp.LoopSize;
                dst.SamplePos = (uint)dst.Smp.Loop;
                if (dst.SamplePos == 32) { dst.Smp = null; dst.Orn = null; }
            }
            dst.Sliding += dst.Glissade;
        }
    }
}
