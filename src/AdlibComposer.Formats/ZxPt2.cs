// PT2 (ZX 스펙트럼 Pro Tracker 2.x): zxtune formats/chiptune/aym/protracker2.cpp (읽기) + core/plugins/players/ay/pt2_supp.cpp (재생)를 옮김.
using System;
using System.Collections.Generic;
using System.Linq;

namespace AdlibComposer.Formats.Zx;

public static class Pt2
{
    private const int MaxSize = 0x3800, MinSize = 100, HeaderSize = 132, MaxPositions = 255, MinPatternSize = 5, MaxPatternSize = 64, MaxPatterns = 32;
    private const int Empty = 0, Envelope = 1, NoEnvelope = 2, Gliss = 3, GlissNote = 4, NoGliss = 5, NoiseAdd = 6;
    private const int Limiter = -1;

    private sealed class SampleLine { public int Level, Noise, Vibrato; public bool ToneMask = true, NoiseMask = true; }
    private sealed class Sample { public int Loop; public List<SampleLine> Lines = new List<SampleLine>(); public SampleLine Get(int i) { return i < Lines.Count ? Lines[i] : Stub; } private static readonly SampleLine Stub = new SampleLine(); }
    private sealed class Ornament { public int Loop; public List<int> Lines = new List<int>(); public int Get(int i) { return i < Lines.Count ? Lines[i] : 0; } }

    private sealed class Model : TrackModel
    {
        public readonly Dictionary<int, Sample> Samples = new Dictionary<int, Sample>();
        public readonly Dictionary<int, Ornament> Ornaments = new Dictionary<int, Ornament>();
        public Sample GetSample(int i) { return Samples.TryGetValue(i, out var s) ? s : new Sample(); }
        public Ornament GetOrnament(int i) { return Ornaments.TryGetValue(i, out var o) ? o : new Ornament(); }
    }

    public static ZxTune Parse(byte[] raw)
    {
        int size = Math.Min(raw.Length, MaxSize);
        if (size < HeaderSize + 1) return null;
        var d = raw;
        int B(int o) { return o >= 0 && o < size ? d[o] : -1; }
        int W(int o) { return B(o) < 0 || B(o + 1) < 0 ? -1 : d[o] | d[o + 1] << 8; }
        // 머리 크기: 위치 목록이 FFh로 끝나고 그 앞 값이 모두 32 미만
        int hdr = 0;
        {
            int p = HeaderSize - 1;
            while (p < size && d[p] != 0xff) p++;
            if (p < size)
            {
                bool ok = true;
                for (int i = HeaderSize - 1; i < p; i++) if (d[i] >= MaxPatterns) { ok = false; break; }
                if (ok) hdr = p + 1;
            }
        }
        if (hdr < HeaderSize + 1 || hdr > HeaderSize + MaxPositions) return null;
        int patternsOffset = W(99);
        if (patternsOffset != hdr) return null;   // 원본 Areas: 패턴 표가 머리 바로 뒤
        int tempo = d[0];
        if (tempo < 2) return null;
        try
        {
            var m = new Model { InitialTempo = tempo };
            // 위치
            var pos = new List<int>();
            for (int i = 0; i <= MaxPositions && HeaderSize - 1 + i < size; i++) { int v = d[HeaderSize - 1 + i]; if (v == 0xff) break; pos.Add(v); }
            if (pos.Count < 1 || pos.Count > MaxPositions) return null;
            m.Order = pos; m.Loop = d[2];
            var usedPatterns = new SortedSet<int>(pos);
            var usedSamples = new SortedSet<int> { 0 };
            var usedOrnaments = new SortedSet<int> { 0 };
            // 패턴
            int minOffset = patternsOffset + usedPatterns.Max * 6;
            bool anyValid = false;
            foreach (int pi in usedPatterns)
            {
                int po = patternsOffset + pi * 6;
                var starts = new int[3];
                for (int c = 0; c < 3; c++) { starts[c] = W(po + 2 * c); if (starts[c] < minOffset || starts[c] > size - 1) return null; }
                var pat = new Pattern();
                m.Patterns[pi] = pat;
                var off = (int[])starts.Clone();
                var period = new int[3];
                var counter = new int[3];
                int lineIdx = 0;
                for (; lineIdx < MaxPatternSize; ++lineIdx)
                {
                    int skip = counter.Min();
                    if (skip != 0) { for (int c = 0; c < 3; c++) counter[c] -= skip; lineIdx += skip; }
                    if (!HasLine(d, size, off, counter)) { pat.Size = Math.Max(lineIdx, MinPatternSize); break; }
                    var line = pat.Add(lineIdx, 3);
                    for (int c = 0; c < 3; c++)
                    {
                        if (counter[c]-- != 0) continue;
                        ParseChannel(d, size, ref off[c], ref period[c], line, line.Channels[c], usedSamples, usedOrnaments);
                        counter[c] = period[c];
                    }
                }
                if (lineIdx >= MinPatternSize) anyValid = true;
            }
            if (!anyValid) return null;
            // 표본
            bool anySample = false;
            foreach (int si in usedSamples)
            {
                var s = new Sample();
                int so = W(3 + 2 * si);
                if (so > 0)
                {
                    if (so + 2 <= size)
                    {
                        int count = d[so], used = 2 + Math.Min(count * 3, 256), avail = size - so;
                        int lines = used <= avail ? count : (avail - 2) / 3;
                        s.Lines = Enumerable.Range(0, count).Select(_ => new SampleLine()).ToList();
                        for (int i = 0; i < lines; i++)
                        {
                            int o = so + 2 + (byte)(i * 3);
                            s.Lines[i] = SampleLineOf(B(o), B(o + 1), B(o + 2));
                        }
                        s.Loop = Math.Min(d[so + 1], s.Lines.Count);
                        anySample = true;
                    }
                }
                else s.Lines.Add(SampleLineOf(d[0], d[1], d[2]));   // 원본: 자리 0이면 파일 처음 3바이트를 한 줄로
                m.Samples[si] = s;
            }
            if (!anySample) return null;
            foreach (int oi in usedOrnaments)
            {
                var o = new Ornament();
                int oo = W(67 + 2 * oi);
                if (oo > 0)
                {
                    if (oo + 2 <= size)
                    {
                        int count = d[oo], used = 2 + count, avail = size - oo;
                        int lines = used <= avail ? count : avail - 2;
                        o.Lines = Enumerable.Repeat(0, count).ToList();
                        for (int i = 0; i < lines; i++) o.Lines[i] = (sbyte)d[oo + 2 + (byte)i];
                        o.Loop = Math.Min(d[oo + 1], o.Lines.Count);
                    }
                }
                else o.Lines.Add((sbyte)d[0]);
                m.Ornaments[oi] = o;
            }
            return new ZxTune { Format = "PT2", Program = "Pro Tracker v2.x", Title = ZxTrackers.Text(d, 101, 30), Model = m, Table = FreqTables.ProTracker2, Renderer = () => new Renderer(m) };
        }
        catch (IndexOutOfRangeException) { return null; }
    }

    private static SampleLine SampleLineOf(int a, int b, int c)
    {
        int v = ((b & 0x0f) << 8) | c;
        return new SampleLine { Level = b >> 4, Noise = a >> 3, ToneMask = (a & 2) != 0, NoiseMask = (a & 1) != 0, Vibrato = (a & 4) != 0 ? v : -v };
    }

    private static bool HasLine(byte[] d, int size, int[] off, int[] counter)
    {
        for (int c = 0; c < 3; c++)
        {
            if (counter[c] != 0) continue;
            if (off[c] >= size) return false;
            if (c == 0 && d[off[c]] == 0x00) return false;
        }
        return true;
    }

    private static void ParseChannel(byte[] d, int size, ref int off, ref int period, Line line, Cell cell, SortedSet<int> samples, SortedSet<int> ornaments)
    {
        int Peek(int o) { if (o >= size) throw new IndexOutOfRangeException(); return d[o]; }
        while (off < size)
        {
            int cmd = Peek(off++);
            if (cmd == 0) continue;
            else if (cmd >= 0xe1) { cell.Sample = cmd - 0xe0; samples.Add(cmd - 0xe0); }
            else if (cmd == 0xe0) { cell.Enabled = false; break; }
            else if (cmd >= 0x80)
            {
                cell.Enabled = true;
                var g = cell.Find(GlissNote);
                if (g != null) g.Param2 = cmd - 0x80; else cell.Note = cmd - 0x80;
                break;
            }
            else if (cmd == 0x7f) cell.Commands.Add(new Command(NoEnvelope));
            else if (cmd >= 0x71) { int tone = Peek(off) | Peek(off + 1) << 8; off += 2; cell.Commands.Add(new Command(Envelope, cmd - 0x70, tone)); }
            else if (cmd == 0x70) break;
            else if (cmd >= 0x60) { cell.Ornament = cmd - 0x60; ornaments.Add(cmd - 0x60); }
            else if (cmd >= 0x20) period = cmd - 0x20;
            else if (cmd >= 0x10) cell.Volume = cmd - 0x10;
            else if (cmd == 0x0f) line.Tempo = Peek(off++);
            else if (cmd == 0x0e) cell.Commands.Add(new Command(Gliss, (sbyte)Peek(off++)));
            else if (cmd == 0x0d)
            {
                int step = (sbyte)Peek(off++);
                int limit = Peek(off) | Peek(off + 1) << 8; off += 2;
                cell.Commands.Add(new Command(GlissNote, step, limit));
            }
            else if (cmd == 0x0c) cell.Commands.Add(new Command(NoGliss));
            else cell.Commands.Add(new Command(NoiseAdd, (sbyte)Peek(off++)));
        }
    }

    private sealed class Chan
    {
        public bool Enabled, Envelope;
        public int Note, SampleNum, PosInSample, OrnamentNum, PosInOrnament, Volume = 15, NoiseAdd, Sliding, SlidingTargetNote = Limiter, Glissade;
    }

    private static int GetVolume(int volume, int level) { return (volume * 17 + (volume > 7 ? 1 : 0)) * level / 256; }

    private sealed class Renderer : IZxRenderer
    {
        private readonly Model m;
        private readonly Chan[] ch = { new Chan(), new Chan(), new Chan() };
        public Renderer(Model m) { this.m = m; }

        public void Synthesize(TrackCursor state, TrackBuilder track)
        {
            if (state.Quirk == 0 && state.LineObj != null)
                for (int c = 0; c < 3; c++) { var src = state.LineObj.Get(c); if (src != null) NewState(src, ch[c], track); }
            for (int c = 0; c < 3; c++) Channel(c, ch[c], track);
        }

        private static void NewState(Cell src, Chan dst, TrackBuilder track)
        {
            if (src.Enabled is bool en)
            {
                dst.Enabled = en;
                if (!en) { dst.Sliding = dst.Glissade = 0; dst.SlidingTargetNote = Limiter; }
                dst.PosInSample = dst.PosInOrnament = 0;
            }
            if (src.Note is int n) { dst.Note = n; dst.Sliding = dst.Glissade = 0; dst.SlidingTargetNote = Limiter; }
            if (src.Sample is int s) { dst.SampleNum = s; dst.PosInSample = 0; }
            if (src.Ornament is int o) { dst.OrnamentNum = o; dst.PosInOrnament = 0; }
            if (src.Volume is int v) dst.Volume = v;
            foreach (var c in src.Commands)
            {
                switch (c.Type)
                {
                    case Envelope: track.SetEnvelopeType(c.Param1); track.SetEnvelopeTone(c.Param2); dst.Envelope = true; break;
                    case NoEnvelope: dst.Envelope = false; break;
                    case NoiseAdd: dst.NoiseAdd = c.Param1; break;
                    case GlissNote: dst.Sliding = 0; dst.Glissade = c.Param1; dst.SlidingTargetNote = c.Param2; break;
                    case Gliss: dst.Glissade = c.Param1; dst.SlidingTargetNote = Limiter; break;
                    case NoGliss: dst.Glissade = 0; break;
                }
            }
        }

        private void Channel(int c, Chan dst, TrackBuilder track)
        {
            if (!dst.Enabled) { track.SetLevel(c, 0); return; }
            var smp = m.GetSample(dst.SampleNum);
            var line = smp.Get(dst.PosInSample);
            var orn = m.GetOrnament(dst.OrnamentNum);
            int halftones = dst.Note + orn.Get(dst.PosInOrnament);
            track.SetTone(c, halftones, dst.Sliding + line.Vibrato);
            if (line.ToneMask) track.DisableTone(c);
            track.SetLevel(c, GetVolume(dst.Volume, line.Level));
            if (dst.Envelope) track.EnableEnvelope(c);
            if (!line.NoiseMask) track.SetNoise(line.Noise + dst.NoiseAdd);
            else track.DisableNoise(c);
            if (dst.SlidingTargetNote != Limiter)
            {
                int abs = track.GetSlidingDifference(dst.Note, dst.SlidingTargetNote);
                int real = abs - (dst.Sliding + dst.Glissade);
                if ((dst.Glissade > 0 && real <= 0) || (dst.Glissade < 0 && real >= 0))
                {
                    dst.Note = dst.SlidingTargetNote;
                    dst.SlidingTargetNote = Limiter;
                    dst.Sliding = dst.Glissade = 0;
                }
            }
            dst.Sliding += dst.Glissade;
            if (++dst.PosInSample >= smp.Lines.Count) dst.PosInSample = smp.Loop;
            if (++dst.PosInOrnament >= orn.Lines.Count) dst.PosInOrnament = orn.Loop;
        }
    }
}
