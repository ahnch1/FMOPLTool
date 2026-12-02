// STC (ZX 스펙트럼 Sound Tracker, 컴파일한 곡): zxtune formats/chiptune/aym/soundtracker_compiled.cpp (읽기) + core/plugins/players/ay/soundtracker.cpp (재생)를 옮김.
using System;
using System.Collections.Generic;
using System.Linq;

namespace AdlibComposer.Formats.Zx;

public static class Stc
{
    private const int MaxSize = 0x2600, HeaderSize = 27, SampleSize = 32, OrnamentSize = 32, MinPatternSize = 5, MaxPatternSize = 64, MaxPatterns = 32, MaxSamples = 16, MaxOrnaments = 16;
    private const int Envelope = 1, NoEnvelope = 2;

    private static readonly string[] Programs =
    {
        "SONG BY ST COMPIL\x01", "SONG BY ST COMPILE", "SONG BY MB COMPILE", "SONG BY ST-COMPILE",
        "SONG ST BY COMPILESOUND TRACKER v1.1",   // 원본 배열의 쉼표 빠짐 그대로 (두 문자열이 붙음)
        "SOUND TRACKER v1.3", "SOUND TRACKER v3.0", "S.T.FULL EDITION  ", "S.T.FULL EDITION \x7f", "S.W.COMPILE V2.0  ", "STU SONG COMPILER ",
    };

    private sealed class SampleLine { public int Level, Noise, Effect; public bool NoiseMask = true, EnvelopeMask = true; }
    private sealed class Sample
    {
        public int Loop, LoopLimit;
        public List<SampleLine> Lines = new List<SampleLine>();
        public SampleLine Get(int i) { return i >= 0 && i < Lines.Count ? Lines[i] : Stub; }
        private static readonly SampleLine Stub = new SampleLine();
    }
    private sealed class Ornament { public List<int> Lines = new List<int>(); public int Get(int i) { return i >= 0 && i < Lines.Count ? Lines[i] : 0; } }

    private sealed class Model : TrackModel
    {
        public readonly List<int> Transposition = new List<int>();
        public readonly Dictionary<int, Sample> Samples = new Dictionary<int, Sample>();
        public readonly Dictionary<int, Ornament> Ornaments = new Dictionary<int, Ornament>();
    }

    public static ZxTune Parse(byte[] raw)
    {
        int size = Math.Min(raw.Length, MaxSize);
        var d = raw;
        if (size < HeaderSize) return null;
        int W(int o) { if (o < 0 || o + 1 >= size) throw new IndexOutOfRangeException(); return d[o] | d[o + 1] << 8; }
        int B(int o) { if (o < 0 || o >= size) throw new IndexOutOfRangeException(); return d[o]; }
        try
        {
            int posOfs = W(1), ornOfs = W(3), patOfs = W(5);
            if (posOfs + 3 > size || ornOfs + 33 > size || patOfs + 7 > size) return null;   // 원본 FastCheck의 일부 (자리가 파일 안)
            string id = ZxTrackers.Text(d, 7, 18);
            string idRaw = System.Text.Encoding.Latin1.GetString(d, 7, 18);
            var m = new Model { InitialTempo = d[0], Loop = 0 };
            // 위치
            int length = B(posOfs) + 1;
            var usedPatterns = new SortedSet<int>();
            for (int i = 0; i < length; i++)
            {
                int pn = B(posOfs + 1 + 2 * i), tr = (sbyte)B(posOfs + 2 + 2 * i);
                if (pn < 1 || pn > MaxPatterns) return null;
                m.Order.Add(pn - 1); m.Transposition.Add(tr);
                usedPatterns.Add(pn - 1);
            }
            if (m.Order.Count == 0) return null;
            var usedSamples = new SortedSet<int>();
            var usedOrnaments = new SortedSet<int> { 0 };
            bool nonEmpty = false;
            // 패턴 (표에 적힌 차례로, 쓰는 것만)
            var done = new SortedSet<int>();
            for (int e = 0; e < MaxPatterns; e++)
            {
                int at = patOfs + e * 7;
                int num = B(at);
                W(at + 5);   // 원본 GetObject: 7바이트가 다 있어야
                if (num < 1 || num > MaxPatterns) break;
                int pi = num - 1;
                if (!usedPatterns.Contains(pi) || done.Contains(pi)) continue;
                done.Add(pi);
                ParsePattern(d, size, pi, new[] { W(at + 1), W(at + 3), W(at + 5) }, m, usedSamples, usedOrnaments, ref nonEmpty);
                if (done.Count == usedPatterns.Count) break;
            }
            if (done.Count == 0) return null;
            foreach (int pi in usedPatterns) if (!done.Contains(pi)) m.Patterns[pi] = new Pattern();
            if (!nonEmpty || usedSamples.Count == 0) return null;
            // 표본 (머리 뒤, 99바이트씩)
            var doneS = new SortedSet<int>();
            for (int e = 0; e < MaxSamples; e++)
            {
                int at = HeaderSize + e * 99;
                B(at + 98);
                int num = d[at];
                if (!usedSamples.Contains(num) || doneS.Contains(num)) continue;
                doneS.Add(num);
                var s = new Sample();
                for (int i = 0; i < SampleSize; i++)
                {
                    int a = d[at + 1 + 3 * i], b = d[at + 2 + 3 * i], c = d[at + 3 + 3 * i];
                    int val = (a & 240) * 16 + c;
                    s.Lines.Add(new SampleLine { Level = a & 15, Noise = b & 31, NoiseMask = (b & 128) != 0, EnvelopeMask = (b & 64) != 0, Effect = (b & 32) != 0 ? val : -val });
                }
                int loop = d[at + 97], loopSize = d[at + 98];
                s.Loop = Math.Min(loop, SampleSize);
                s.LoopLimit = Math.Min(loop + loopSize + 1, SampleSize);
                m.Samples[num] = s;
                if (doneS.Count == usedSamples.Count) break;
            }
            foreach (int si in usedSamples) if (!m.Samples.ContainsKey(si)) m.Samples[si] = new Sample();
            // 원본 IsSampleSounds: 소리 나는 표본이 하나는 있어야 (아래 Sounds)
            if (!m.Samples.Values.Any(Sounds)) return null;
            // 꾸밈
            var doneO = new SortedSet<int>();
            for (int e = 0; e < MaxOrnaments; e++)
            {
                int at = ornOfs + e * 33;
                B(at + 32);
                int num = d[at];
                if (!usedOrnaments.Contains(num) || doneO.Contains(num)) continue;
                doneO.Add(num);
                var o = new Ornament();
                for (int i = 0; i < OrnamentSize; i++) o.Lines.Add((sbyte)d[at + 1 + i]);
                m.Ornaments[num] = o;
                if (doneO.Count == usedOrnaments.Count) break;
            }
            foreach (int oi in usedOrnaments) if (!m.Ornaments.ContainsKey(oi)) m.Ornaments[oi] = new Ornament();
            bool isProgram = Programs.Contains(idRaw);
            return new ZxTune { Format = "STC", Program = isProgram ? id : "Sound Tracker v1.x", Title = isProgram ? "" : id, Model = m, Table = FreqTables.SoundTracker, Renderer = () => new Renderer(m) };
        }
        catch (IndexOutOfRangeException) { return null; }
    }

    /// <summary>원본 IsSampleSounds (soundtracker_detail.h): 엔벨로프 깃발이나 소리 크기가 있는 줄이 하나라도.</summary>
    private static bool Sounds(Sample s)
    {
        foreach (var l in s.Lines) if (l.EnvelopeMask || l.Level != 0) return true;
        return false;
    }

    private static void ParsePattern(byte[] d, int size, int pi, int[] starts, Model m, SortedSet<int> samples, SortedSet<int> ornaments, ref bool nonEmpty)
    {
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
                var cell = line.Channels[c];
                while (off[c] < size)
                {
                    int cmd = d[off[c]++];
                    if (cmd <= 0x5f) { nonEmpty = true; cell.Enabled = true; cell.Note = cmd; break; }
                    else if (cmd <= 0x6f) { int s = cmd - 0x60; if (s != 0) nonEmpty = true; samples.Add(s); cell.Sample = s; }
                    else if (cmd <= 0x7f) { nonEmpty = true; cell.Commands.Add(new Command(NoEnvelope)); ornaments.Add(cmd - 0x70); cell.Ornament = cmd - 0x70; }
                    else if (cmd == 0x80) { cell.Enabled = false; break; }
                    else if (cmd == 0x81) break;
                    else if (cmd == 0x82) { ornaments.Add(0); cell.Ornament = 0; nonEmpty = true; cell.Commands.Add(new Command(NoEnvelope)); }
                    else if (cmd <= 0x8e)
                    {
                        ornaments.Add(0); cell.Ornament = 0;
                        if (off[c] >= size) throw new IndexOutOfRangeException();
                        int env = d[off[c]++];
                        nonEmpty = true;
                        cell.Commands.Add(new Command(Envelope, cmd - 0x80, env));
                    }
                    else period[c] = (cmd - 0xa1) & 0xff;
                }
                counter[c] = period[c];
            }
        }
    }

    private sealed class Cursor
    {
        public int CountDown = -1, Position;
        public Cursor Copy() { return new Cursor { CountDown = CountDown, Position = Position }; }
        public bool Valid { get { return CountDown >= 0; } }
        public void Next(Sample s)
        {
            if (!Valid) return;
            --CountDown;
            Position = (Position + 1) & 0x1f;
            if (CountDown == 0)
            {
                if (s.Loop != 0) { Position = s.Loop & 0x1f; CountDown = s.LoopLimit - s.Loop; }
                else CountDown = -1;
            }
        }
    }

    private sealed class Renderer : IZxRenderer
    {
        private readonly Model m;
        private readonly Chan[] ch;
        private int envType, envTone;
        private static readonly Sample StubSample = new Sample();
        private static readonly Ornament StubOrnament = new Ornament();

        private sealed class Chan
        {
            public int Note;
            public Cursor Cur = new Cursor();
            public Sample Smp = StubSample;
            public Ornament Orn = StubOrnament;
            public int EnvEnabled;
        }

        public Renderer(Model m) { this.m = m; ch = new[] { new Chan(), new Chan(), new Chan() }; }

        public void Synthesize(TrackCursor state, TrackBuilder track)
        {
            if (state.Quirk == 0 && state.LineObj != null)
                for (int c = 0; c < 3; c++) { var src = state.LineObj.Get(c); if (src != null) NewState(src, ch[c]); }
            int tr = m.Transposition[state.Position];
            for (int c = 0; c < 3; c++) Channel(c, ch[c], tr, track);
            if (envType != 0) { track.SetEnvelopeType(envType); track.SetEnvelopeTone(envTone); }
            foreach (var x in ch)
            {
                x.Cur.Next(x.Smp);
                if (x.Cur.Valid)
                {
                    if (x.EnvEnabled == 2) envType = 0;
                    else if (x.EnvEnabled == 1) { x.EnvEnabled = 2; envType = 0; }
                }
            }
        }

        private void NewState(Cell src, Chan dst)
        {
            if (src.Enabled is bool en) dst.Cur.CountDown = en ? 32 : -1;
            if (src.Note is int n) { dst.Note = n; dst.Cur.Position = 0; }
            if (src.Sample is int s) dst.Smp = m.Samples.TryGetValue(s, out var smp) ? smp : StubSample;
            if (src.Ornament is int o) dst.Orn = m.Ornaments.TryGetValue(o, out var orn) ? orn : StubOrnament;
            foreach (var c in src.Commands)
            {
                if (c.Type == Envelope) { envType = c.Param1; envTone = c.Param2; dst.EnvEnabled = 1; }
                else if (c.Type == NoEnvelope) dst.EnvEnabled = 0;
            }
        }

        private static void Channel(int c, Chan dst, int tr, TrackBuilder track)
        {
            var next = dst.Cur.Copy();
            next.Next(dst.Smp);
            if (!next.Valid) { track.SetLevel(c, 0); return; }
            int pos = (next.Position - 1) & 0x1f;
            var line = dst.Smp.Get(pos);
            track.SetLevel(c, line.Level);
            int halftones = dst.Note + dst.Orn.Get(pos);
            track.SetTone(c, halftones + tr, line.Effect);
            if (line.EnvelopeMask) track.DisableTone(c);
            if (!line.NoiseMask) track.SetNoise(line.Noise);
            else track.DisableNoise(c);
            if (dst.EnvEnabled != 0) track.EnableEnvelope(c);
        }
    }
}
