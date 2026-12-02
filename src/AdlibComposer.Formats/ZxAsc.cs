// ASC (ZX 스펙트럼 ASC Sound Master v1.x · v0): zxtune formats/chiptune/aym/ascsoundmaster.cpp (읽기) + core/plugins/players/ay/asc_supp.cpp (재생)를 옮김.
using System;
using System.Collections.Generic;
using System.Linq;

namespace AdlibComposer.Formats.Zx;

public static class Asc
{
    private const int MaxSampleSize = 150, MaxOrnamentSize = 30, MinPatternSize = 1, MaxPatternSize = 64;
    private const int Envelope = 1, EnvelopeOn = 2, EnvelopeOff = 3, Noise = 4, ContSample = 5, ContOrnament = 6, Gliss = 7, Slide = 8, SlideNote = 9, AmplitudeSlide = 10, BreakSample = 11;
    private const uint Limiter = uint.MaxValue;

    private sealed class SampleLine { public int Level, ToneDeviation, Adding, VolSlide; public bool ToneMask = true, NoiseMask = true, EnableEnvelope; }
    private sealed class OrnLine { public int NoteAddon, NoiseAddon; }
    private sealed class Sample { public int Loop, LoopLimit; public List<SampleLine> Lines = new List<SampleLine>(); public SampleLine Get(int i) { return i < Lines.Count ? Lines[i] : StubS; } }
    private sealed class Ornament { public int Loop, LoopLimit; public List<OrnLine> Lines = new List<OrnLine>(); public OrnLine Get(int i) { return i < Lines.Count ? Lines[i] : StubO; } }
    private static readonly SampleLine StubS = new SampleLine();
    private static readonly OrnLine StubO = new OrnLine();

    private sealed class Model : TrackModel
    {
        public readonly Dictionary<int, Sample> Samples = new Dictionary<int, Sample>();
        public readonly Dictionary<int, Ornament> Ornaments = new Dictionary<int, Ornament>();
        public Sample GetSample(int i) { return Samples.TryGetValue(i, out var s) ? s : new Sample(); }
        public Ornament GetOrnament(int i) { return Ornaments.TryGetValue(i, out var o) ? o : new Ornament(); }
    }

    /// <summary>ver1 = .asc (머리 10바이트, 루프 있음), ver0 = .as0 (머리 9바이트, 루프 0).</summary>
    public static ZxTune Parse(byte[] raw, bool ver1 = true)
    {
        int size = Math.Min(raw.Length, ver1 ? 0x3a00 : 0x2400);
        var d = raw;
        int B(int o) { if (o < 0 || o >= size) throw new IndexOutOfRangeException(); return d[o]; }
        int W(int o) { return B(o) | B(o + 1) << 8; }
        try
        {
            int h = ver1 ? 1 : 0;
            int tempo = B(0), loop = ver1 ? B(1) : 0;
            int patOfs = W(1 + h), smpOfs = W(3 + h), ornOfs = W(5 + h), length = B(7 + h);
            int hdrSize = 8 + h + length;
            if (size < hdrSize) return null;
            var m = new Model { InitialTempo = tempo, Loop = loop };
            for (int i = 0; i < length; i++) m.Order.Add(d[8 + h + i]);
            if (m.Order.Count == 0) return null;
            // 이름 (머리 뒤 63바이트, 없으면 원본은 실패)
            B(hdrSize + 62);
            string title = "", author = "";
            if (System.Text.Encoding.ASCII.GetString(d, hdrSize, 19) == "ASM COMPILATION OF ")
            {
                string by = System.Text.Encoding.Latin1.GetString(d, hdrSize + 39, 4).Trim(' ');
                if (string.Equals(by, "BY", StringComparison.OrdinalIgnoreCase)) { title = ZxTrackers.Text(d, hdrSize + 19, 20).Trim(); author = ZxTrackers.Text(d, hdrSize + 43, 20).Trim(); }
                else title = ZxTrackers.Text(d, hdrSize + 19, 44).Trim();
            }
            var usedPatterns = new SortedSet<int>(m.Order);
            var usedSamples = new SortedSet<int> { 0 };
            var usedOrnaments = new SortedSet<int> { 0 };
            bool anyValid = false;
            foreach (int pi in usedPatterns)
            {
                int pt = patOfs + pi * 6;
                var starts = new[] { W(pt) + patOfs, W(pt + 2) + patOfs, W(pt + 4) + patOfs };
                if (ParsePattern(d, size, pi, starts, m, usedSamples, usedOrnaments)) anyValid = true;
            }
            if (!anyValid) return null;
            // 표본 · 꾸밈 (목록 = 자리 32개, 앞 것보다 뒤여야 · 줄 크기의 배수)
            {
                W(smpOfs + 62);
                int prev = W(smpOfs) - 3;
                foreach (int si in usedSamples)
                {
                    int cur = W(smpOfs + 2 * si);
                    if (cur <= prev || (cur - prev) % 3 != 0) return null;
                    int at = smpOfs + cur;
                    B(at + 2);
                    var s = new Sample();
                    int avail = (size - at) / 3;
                    for (int i = 0, lim = Math.Min(avail, MaxSampleSize); i != lim; ++i)
                    {
                        int a = d[at + 3 * i], tone = (sbyte)d[at + 3 * i + 1], c = d[at + 3 * i + 2];
                        var l = new SampleLine { Level = c >> 4, ToneDeviation = tone, ToneMask = (c & 1) != 0, NoiseMask = (c & 8) != 0, Adding = (sbyte)(byte)(a * 8) / 8 };
                        int cmd = (c & 6) >> 1;
                        if (cmd == 1) l.EnableEnvelope = true; else if (cmd == 2) l.VolSlide = -1; else if (cmd == 3) l.VolSlide = 1;
                        s.Lines.Add(l);
                        if ((a & 128) != 0) s.Loop = i;
                        if ((a & 64) != 0) s.LoopLimit = i;
                        if ((a & 32) != 0) break;
                    }
                    m.Samples[si] = s;
                    prev = cur;
                }
            }
            {
                W(ornOfs + 62);
                int prev = W(ornOfs) - 2;
                foreach (int oi in usedOrnaments)
                {
                    int cur = W(ornOfs + 2 * oi);
                    if (cur <= prev || (cur - prev) % 2 != 0) return null;
                    int at = ornOfs + cur;
                    var o = new Ornament();
                    if (at + 2 <= size)
                    {
                        int avail = (size - at) / 2;
                        for (int i = 0, lim = Math.Min(avail, MaxOrnamentSize); i != lim; ++i)
                        {
                            int a = d[at + 2 * i];
                            o.Lines.Add(new OrnLine { NoteAddon = (sbyte)d[at + 2 * i + 1], NoiseAddon = (sbyte)(byte)(a * 8) / 8 });
                            if ((a & 128) != 0) o.Loop = i;
                            if ((a & 64) != 0) o.LoopLimit = i;
                            if ((a & 32) != 0) break;
                        }
                    }
                    m.Ornaments[oi] = o;
                    prev = cur;
                }
            }
            return new ZxTune { Format = ver1 ? "ASC" : "AS0", Program = ver1 ? "ASC Sound Master v1.x" : "ASC Sound Master v0.x", Title = title, Author = author, Model = m, Table = FreqTables.Asm, Renderer = () => new Renderer(m) };
        }
        catch (IndexOutOfRangeException) { return null; }
    }

    private static bool ParsePattern(byte[] d, int size, int pi, int[] starts, Model m, SortedSet<int> samples, SortedSet<int> ornaments)
    {
        var pat = new Pattern();
        m.Patterns[pi] = pat;
        var off = (int[])starts.Clone();
        var period = new int[3];
        var counter = new int[3];
        var env = new bool[3];
        int lineIdx = 0;
        for (; lineIdx < MaxPatternSize; ++lineIdx)
        {
            int skip = counter.Min();
            if (skip != 0) { for (int c = 0; c < 3; c++) counter[c] -= skip; lineIdx += skip; }
            bool has = true;
            for (int c = 0; c < 3; c++)
            {
                if (counter[c] != 0) continue;
                if (off[c] >= size) { has = false; break; }
                if (c == 0 && d[off[c]] == 0xff) { has = false; break; }
            }
            if (!has) { pat.Size = Math.Max(lineIdx, MinPatternSize); break; }
            var line = pat.Add(lineIdx, 3);
            for (int c = 0; c < 3; c++)
            {
                if (counter[c]-- != 0) continue;
                Channel(d, size, ref off[c], ref period[c], ref env[c], line, line.Channels[c], samples, ornaments);
                counter[c] = period[c];
            }
        }
        return lineIdx >= MinPatternSize;
    }

    private static void SetEnvelope(Cell cell, int type, int tone)
    {
        var e = cell.Find(Envelope);
        if (e != null) { if (type != -1) e.Param1 = type; if (tone != -1) e.Param2 = tone; }
        else cell.Commands.Add(new Command(Envelope, type, tone));
    }

    private static void Channel(byte[] d, int size, ref int off, ref int period, ref bool envelope, Line line, Cell cell, SortedSet<int> samples, SortedSet<int> ornaments)
    {
        int Peek(int o) { if (o >= size) throw new IndexOutOfRangeException(); return d[o]; }
        while (off < size)
        {
            int cmd = Peek(off++);
            if (cmd <= 0x55)
            {
                if (cell.Find(BreakSample) == null) cell.Enabled = true;
                var sl = cell.Find(Slide);
                if (sl != null) { sl.Type = SlideNote; sl.Param3 = sl.Param2; sl.Param2 = cmd; }
                else cell.Note = cmd;
                if (envelope) SetEnvelope(cell, -1, Peek(off++));
                break;
            }
            else if (cmd <= 0x5d) break;
            else if (cmd == 0x5e) { cell.Commands.Add(new Command(BreakSample)); break; }
            else if (cmd == 0x5f) { cell.Enabled = false; break; }
            else if (cmd <= 0x9f) period = cmd - 0x60;
            else if (cmd <= 0xbf) { samples.Add(cmd - 0xa0); cell.Sample = cmd - 0xa0; }
            else if (cmd <= 0xdf) { ornaments.Add(cmd - 0xc0); cell.Ornament = cmd - 0xc0; }
            else if (cmd == 0xe0) { cell.Volume = 15; cell.Commands.Add(new Command(EnvelopeOn)); envelope = true; }
            else if (cmd <= 0xef) { cell.Volume = cmd - 0xe0; cell.Commands.Add(new Command(EnvelopeOff)); envelope = false; }
            else if (cmd == 0xf0) cell.Commands.Add(new Command(Noise, Peek(off++)));
            else if ((cmd & 0xfc) == 0xf0)
            {
                if ((cmd & 1) != 0) cell.Commands.Add(new Command(ContSample));
                if ((cmd & 2) != 0) cell.Commands.Add(new Command(ContOrnament));
            }
            else if (cmd == 0xf4) line.Tempo = Peek(off++);
            else if (cmd <= 0xf6) cell.Commands.Add(new Command(Gliss, (cmd == 0xf5 ? -16 : 16) * Peek(off++)));
            else if (cmd == 0xf7 || cmd == 0xf9)
            {
                if (cmd == 0xf7) cell.Commands.Add(new Command(ContSample));
                cell.Commands.Add(new Command(Slide, (sbyte)Peek(off++), cmd == 0xf7 ? 1 : 0));
            }
            else if ((cmd & 0xf9) == 0xf8) SetEnvelope(cell, cmd & 0xf, -1);
            else if (cmd == 0xfb) { int step = Peek(off++); cell.Commands.Add(new Command(AmplitudeSlide, step & 31, (step & 32) != 0 ? -1 : 1)); }
        }
    }

    private sealed class Chan
    {
        public bool Enabled, Envelope, BreakSample;
        public int Volume = 15, VolumeAddon, VolSlideAddon, BaseNoise, CurrentNoise, ToneDeviation, SlidingSteps, Sliding, Glissade;
        public uint VolSlideDelay, VolSlideCounter, Note, SampleNum, CurrentSampleNum, PosInSample, OrnamentNum, CurrentOrnamentNum, PosInOrnament, SlidingTargetNote = Limiter;
        public sbyte NoteAddon;
    }

    private sealed class Renderer : IZxRenderer
    {
        private readonly Model m;
        private readonly Chan[] ch = { new Chan(), new Chan(), new Chan() };
        private uint envelopeTone;
        public Renderer(Model m) { this.m = m; }

        public void Synthesize(TrackCursor state, TrackBuilder track)
        {
            if (state.Quirk == 0)
            {
                if (state.LineIndex == 0) foreach (var x in ch) x.BaseNoise = 0;
                if (state.LineObj != null)
                    for (int c = 0; c < 3; c++) { var src = state.LineObj.Get(c); if (src != null) NewState(src, ch[c], track); }
            }
            for (int c = 0; c < 3; c++) Channel(c, ch[c], track);
        }

        private void NewState(Cell src, Chan dst, TrackBuilder track)
        {
            if (src.Enabled is bool en) dst.Enabled = en;
            dst.VolSlideCounter = 0;
            dst.SlidingSteps = 0;
            bool contSample = false, contOrnament = false, reloadNote = false;
            foreach (var c in src.Commands)
            {
                switch (c.Type)
                {
                    case Envelope:
                        if (c.Param1 != -1) track.SetEnvelopeType(c.Param1);
                        if (c.Param2 != -1) { envelopeTone = (uint)c.Param2; track.SetEnvelopeTone((int)envelopeTone); }
                        break;
                    case EnvelopeOn: dst.Envelope = true; break;
                    case EnvelopeOff: dst.Envelope = false; break;
                    case Noise: dst.BaseNoise = c.Param1; break;
                    case ContSample: contSample = true; break;
                    case ContOrnament: contOrnament = true; break;
                    case Gliss: dst.Glissade = c.Param1; dst.SlidingSteps = -1; break;
                    case Slide:
                        {
                            dst.SlidingSteps = c.Param1;
                            int newSliding = (dst.Sliding | 0xf) ^ 0xf;
                            dst.Glissade = -newSliding / (dst.SlidingSteps != 0 ? dst.SlidingSteps : 1);
                            dst.Sliding = dst.Glissade * dst.SlidingSteps;
                            break;
                        }
                    case SlideNote:
                        {
                            dst.SlidingSteps = c.Param1;
                            dst.SlidingTargetNote = (uint)c.Param2;
                            bool useTone = c.Param3 != 0;
                            int abs = track.GetSlidingDifference((int)dst.Note, (int)dst.SlidingTargetNote);
                            int newSliding = abs - (useTone ? dst.Sliding / 16 : 0);
                            dst.Glissade = 16 * newSliding / (dst.SlidingSteps != 0 ? dst.SlidingSteps : 1);
                            reloadNote = true;
                            break;
                        }
                    case AmplitudeSlide: dst.VolSlideCounter = dst.VolSlideDelay = (uint)c.Param1; dst.VolSlideAddon = c.Param2; break;
                    case BreakSample: dst.BreakSample = true; break;
                }
            }
            if (src.Ornament is int o) dst.OrnamentNum = (uint)o;
            if (src.Sample is int s) dst.SampleNum = (uint)s;
            if (src.Note is int n) { dst.Note = (uint)n; reloadNote = true; }
            if (reloadNote)
            {
                dst.CurrentNoise = dst.BaseNoise;
                if (dst.SlidingSteps <= 0) dst.Sliding = 0;
                if (!contSample) { dst.CurrentSampleNum = dst.SampleNum; dst.PosInSample = 0; dst.VolumeAddon = 0; dst.ToneDeviation = 0; dst.BreakSample = false; }
                if (!contOrnament) { dst.CurrentOrnamentNum = dst.OrnamentNum; dst.PosInOrnament = 0; dst.NoteAddon = 0; }
            }
            if (src.Volume is int v) dst.Volume = v;
        }

        private void Channel(int c, Chan dst, TrackBuilder track)
        {
            if (!dst.Enabled) { track.SetLevel(c, 0); return; }
            var smp = m.GetSample((int)dst.CurrentSampleNum);
            var sl = smp.Get((int)Math.Min(dst.PosInSample, int.MaxValue));
            var orn = m.GetOrnament((int)dst.CurrentOrnamentNum);
            var ol = orn.Get((int)Math.Min(dst.PosInOrnament, int.MaxValue));
            if (dst.VolSlideCounter >= 2) dst.VolSlideCounter--;
            else if (dst.VolSlideCounter != 0) { dst.VolumeAddon += dst.VolSlideAddon; dst.VolSlideCounter = dst.VolSlideDelay; }
            dst.VolumeAddon += sl.VolSlide;
            dst.VolumeAddon = Math.Max(-15, Math.Min(15, dst.VolumeAddon));
            dst.ToneDeviation += sl.ToneDeviation;
            dst.NoteAddon = unchecked((sbyte)(dst.NoteAddon + ol.NoteAddon));
            sbyte ht = unchecked((sbyte)((sbyte)(byte)dst.Note + dst.NoteAddon));
            int halfTone = Math.Max(0, Math.Min(0x55, (int)ht));
            int toneAddon = dst.ToneDeviation + dst.Sliding / 16;
            track.SetTone(c, halfTone, toneAddon);
            track.SetLevel(c, (int)((dst.Volume + 1) * Math.Max(0, Math.Min(15, dst.VolumeAddon + sl.Level)) / 16));
            if (dst.Envelope && sl.EnableEnvelope) track.EnableEnvelope(c);
            dst.CurrentNoise += ol.NoiseAddon;
            if (sl.ToneMask) track.DisableTone(c);
            if (sl.NoiseMask && sl.EnableEnvelope)
            {
                envelopeTone = unchecked((uint)(envelopeTone + sl.Adding));
                track.SetEnvelopeTone((int)(envelopeTone & 0xffff));
            }
            else dst.CurrentNoise += sl.Adding;
            if (!sl.NoiseMask) track.SetNoise((dst.CurrentNoise + dst.Sliding / 256) & 0x1f);
            else track.DisableNoise(c);
            if (dst.SlidingSteps != 0)
            {
                if (dst.SlidingSteps > 0)
                {
                    if (--dst.SlidingSteps == 0 && dst.SlidingTargetNote != Limiter)
                    {
                        dst.Note = dst.SlidingTargetNote;
                        dst.SlidingTargetNote = Limiter;
                        dst.Sliding = dst.Glissade = 0;
                    }
                }
                dst.Sliding += dst.Glissade;
            }
            if (dst.PosInSample++ >= (uint)smp.LoopLimit)
            {
                if (!dst.BreakSample) dst.PosInSample = (uint)smp.Loop;
                else if (dst.PosInSample >= (uint)smp.Lines.Count) dst.Enabled = false;
            }
            if (dst.PosInOrnament++ >= (uint)orn.LoopLimit) dst.PosInOrnament = (uint)orn.Loop;
        }
    }
}
