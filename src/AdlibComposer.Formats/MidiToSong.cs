using System;
using System.Collections.Generic;
using System.Linq;
using AdlibComposer.Core;

namespace AdlibComposer.Formats;

/// <summary>
/// MIDI 곡 (.mid · .wrk · .xmi · .mdi) → 작업 곡 (ROL처럼 보이스 · 노트): Composer · Note · Orgel Note에서 보고 고치게 (v4.0.1~).
/// <para>틱: 박당 48틱으로 맞춘다 (MIDI Division → 48). 템포 지도는 그대로 템포 이벤트로 (기본 템포 = 처음 템포, 바뀌면 배율).</para>
/// <para>보이스: 한 보이스는 한 번에 한 음이므로 채널의 화음을 줄(lane)로 나눈다 — 노트마다 그 채널에서 비어 있는 첫 줄.
/// 줄 하나 = 보이스 하나. 멜로디 줄이 9개 이하면 멜로딕 9보이스 ROL, 넘으면 SOP 20보이스.
/// 드럼 채널(10번)이 있으면 리듬 모드: GM 드럼 음 → BD · SD · TOM · CY · HH (ROL 리듬 = 멜로디 6, SOP 리듬 = 멜로디 15).
/// 그래도 넘치면 노트가 많은 줄부터 남기고 나머지 노트는 버린다 (<see cref="Result.DroppedNotes"/>).</para>
/// <para>악기: 프로그램 체인지 → <paramref name="programInstrument"/>가 돌려준 악기 이름 (작업 뱅크의 비슷한 이름, <see cref="GmBank.FromBank"/>).
/// 세기: 노트 세기 × CC7 × CC11 → 보이스 볼륨 이벤트 (노트마다가 아니라 보이스별이므로 근사).
/// 피치 벤드 (RPN 0 벤드 범위 따름) → 피치 이벤트, 팬 CC10 → SOP 팬, 서스테인 CC64 → 노트 길이.
/// 리버브 · 코러스 · SysEx (MT-32 음색 등)는 옮기지 않는다.</para>
/// </summary>
public static class MidiToSong
{
    public const int TickBeat = 48;

    public sealed class Result
    {
        public Song Song;
        /// <summary>곡에 실은 줄 이름 (보이스 순서): "Ch 1 · Piano" 처럼.</summary>
        public readonly List<string> Used = new List<string>();
        public int Notes;
        /// <summary>보이스가 모자라 버린 노트 수.</summary>
        public int DroppedNotes;
        /// <summary>리듬 보이스 5개로 묶지 못해 버린 드럼 노트 수 (GM 드럼 중 대응이 없는 것).</summary>
        public int DroppedDrums;
        /// <summary>멜로디 줄 수 (곡에 실은 것보다 많을 수 있다).</summary>
        public int Lanes;
        public bool HasDrums;
    }

    private sealed class RawNote
    {
        public int Start, End, Pitch, Velocity, Channel, Program;
        public double Expression = 1;   // CC7 × CC11 (0~1)
    }

    private sealed class Lane
    {
        public int Channel;
        public readonly List<RawNote> Notes = new List<RawNote>();
        public int End;
    }

    /// <param name="newSong">빈 곡 (보이스 기본 악기가 든 것). null이면 악기 없는 빈 곡.</param>
    /// <param name="programInstrument">GM 프로그램 (0~127) → 작업 뱅크 악기 이름 (null이면 보이스 기본 악기 그대로).</param>
    /// <param name="defaultInstrument">(보이스, 멜로딕?) → 기본 악기 이름: 리듬 모드 드럼 보이스 악기 (null이면 바꾸지 않음).</param>
    public static Result Convert(MidiSong m, Func<Song> newSong = null, Func<int, string> programInstrument = null, Func<int, bool, string> defaultInstrument = null)
    {
        if (m == null) throw new ArgumentNullException(nameof(m));
        double scale = TickBeat / (double)Math.Max(1, m.Division);
        int T(int tick) { return (int)Math.Round(tick * scale); }

        // ---------------------------------------------------------------- 노트 모으기 (채널별 상태: 프로그램 · 볼륨 · 서스테인 · 벤드 범위)
        var program = new int[MidiSong.Channels];
        var cc7 = Enumerable.Repeat(100, MidiSong.Channels).ToArray();
        var cc11 = Enumerable.Repeat(127, MidiSong.Channels).ToArray();
        var sustain = new bool[MidiSong.Channels];
        var rpn = Enumerable.Repeat(0x3FFF, MidiSong.Channels).ToArray();
        var bendRange = Enumerable.Repeat(2.0, MidiSong.Channels).ToArray();
        var open = new Dictionary<(int ch, int pitch), RawNote>();
        var held = new List<RawNote>[MidiSong.Channels];   // 서스테인으로 끄기를 미룬 노트
        for (int c = 0; c < MidiSong.Channels; c++) { held[c] = new List<RawNote>(); program[c] = Math.Max(0, m.FirstProgram[c]); }
        var notes = new List<RawNote>();
        var bends = new List<(int tick, int ch, double semis)>();
        var pans = new List<(int tick, int ch, int pan)>();
        double maxBend = 0;

        void Close(RawNote n, int tick) { n.End = Math.Max(n.Start + 1, tick); }

        foreach (var e in m.Events)
        {
            if (e.IsTempo || e.IsSysEx) continue;
            int ch = e.Channel, tick = T(e.Tick);
            switch (e.Kind)
            {
                case 0x90 when e.Data2 > 0:
                {
                    if (open.TryGetValue((ch, e.Data1), out var prev)) { Close(prev, tick); open.Remove((ch, e.Data1)); }
                    foreach (var h in held[ch].Where(h => h.Pitch == e.Data1)) Close(h, tick);   // 페달 중 같은 음을 다시 치면 앞 음은 여기서 끝
                    held[ch].RemoveAll(h => h.Pitch == e.Data1);
                    var n = new RawNote { Start = tick, Pitch = e.Data1, Velocity = e.Data2, Channel = ch, Program = program[ch], Expression = cc7[ch] / 127.0 * (cc11[ch] / 127.0) };
                    notes.Add(n);
                    open[(ch, e.Data1)] = n;
                    break;
                }
                case 0x80:
                case 0x90:
                    if (open.TryGetValue((ch, e.Data1), out var on))
                    {
                        open.Remove((ch, e.Data1));
                        if (sustain[ch] && ch != GeneralMidi.DrumChannel) held[ch].Add(on);   // 페달을 뗄 때 끝
                        else Close(on, tick);
                    }
                    break;
                case 0xC0:
                    program[ch] = e.Data1;
                    break;
                case 0xE0:
                {
                    double semis = ((e.Data1 | (e.Data2 << 7)) - 8192) / 8192.0 * bendRange[ch];
                    bends.Add((tick, ch, semis));
                    maxBend = Math.Max(maxBend, Math.Abs(semis));
                    break;
                }
                case 0xB0:
                    switch (e.Data1)
                    {
                        case 7: cc7[ch] = e.Data2; break;
                        case 11: cc11[ch] = e.Data2; break;
                        case 10: pans.Add((tick, ch, e.Data2 < 43 ? PanEvent.Left : e.Data2 > 85 ? PanEvent.Right : PanEvent.Center)); break;
                        case 64:
                            sustain[ch] = e.Data2 >= 64;
                            if (!sustain[ch]) { foreach (var h in held[ch]) Close(h, tick); held[ch].Clear(); }
                            break;
                        case 101: rpn[ch] = (rpn[ch] & 0x7F) | (e.Data2 << 7); break;
                        case 100: rpn[ch] = (rpn[ch] & 0x3F80) | e.Data2; break;
                        case 6: if (rpn[ch] == 0) bendRange[ch] = Math.Max(1, (int)e.Data2); break;
                        case 120: case 123:   // 모든 소리 끄기 · 모든 노트 끄기
                            foreach (var k in open.Keys.Where(k => k.ch == ch).ToList()) { Close(open[k], tick); open.Remove(k); }
                            foreach (var h in held[ch]) Close(h, tick);
                            held[ch].Clear();
                            break;
                    }
                    break;
            }
        }
        int endTick = T(m.LengthTicks);
        foreach (var n in open.Values) Close(n, Math.Max(endTick, n.Start + TickBeat));
        for (int c = 0; c < MidiSong.Channels; c++) foreach (var h in held[c]) Close(h, Math.Max(endTick, h.Start + 1));
        notes.Sort((a, b) => a.Start != b.Start ? a.Start.CompareTo(b.Start) : b.Pitch.CompareTo(a.Pitch));   // 같은 틱: 높은 음이 앞 줄 (멜로디가 1번 줄)

        // ---------------------------------------------------------------- 줄 나누기 (멜로디) · 드럼 묶기
        var lanes = new List<Lane>();
        var drums = new List<RawNote>[5];   // BD SD TOM CY HH
        for (int i = 0; i < 5; i++) drums[i] = new List<RawNote>();
        var r = new Result();
        foreach (var n in notes)
        {
            if (n.Channel == GeneralMidi.DrumChannel)
            {
                int d = DrumVoice(n.Pitch);
                if (d < 0) { r.DroppedDrums++; continue; }
                drums[d].Add(n);
                continue;
            }
            var lane = lanes.FirstOrDefault(l => l.Channel == n.Channel && l.End <= n.Start);
            if (lane == null) { lane = new Lane { Channel = n.Channel }; lanes.Add(lane); }
            lane.Notes.Add(n);
            lane.End = n.End;
        }
        r.Lanes = lanes.Count;
        r.HasDrums = drums.Any(l => l.Count > 0);

        // 모드: 드럼 없음 → 멜로딕 9 (넘치면 SOP 20) / 드럼 있음 → 리듬 ROL 멜로디 6 (넘치면 SOP 리듬 멜로디 15)
        bool rhythm = r.HasDrums;
        int romRoom = rhythm ? 6 : Song.MelodicVoices;
        bool sop = lanes.Count > romRoom;
        int[] slots = rhythm
            ? (sop ? Enumerable.Range(0, 6).Concat(Enumerable.Range(11, 9)).ToArray() : Enumerable.Range(0, 6).ToArray())
            : Enumerable.Range(0, sop ? Song.TotalVoices : Song.MelodicVoices).ToArray();
        // 넘치면 노트가 많은 줄을 남긴다 (채널 · 줄 순서는 유지)
        var keep = lanes.Select((l, i) => (l, i)).OrderByDescending(x => x.l.Notes.Count).Take(slots.Length).OrderBy(x => x.i).Select(x => x.l).ToList();
        r.DroppedNotes = lanes.Where(l => !keep.Contains(l)).Sum(l => l.Notes.Count);

        var song = newSong != null ? newSong() : new Song();
        song.TickBeat = TickBeat;
        song.IsMelodic = !rhythm;
        song.IsSop = sop;
        song.Title = string.IsNullOrWhiteSpace(m.Title) ? "Untitled" : m.Title.Trim();
        song.PitchBendRange = maxBend > 1.01 ? (int)Math.Min(12, Math.Ceiling(maxBend)) : 1;
        foreach (var vt in song.Voices) { vt.Notes.Clear(); vt.Volumes.Clear(); vt.Pitches.Clear(); vt.Pans.Clear(); }
        if (defaultInstrument != null)
            for (int v = 0; v < Song.TotalVoices; v++)
            {
                song.Voices[v].Timbres.Clear();
                song.Voices[v].Timbres.Add(new TimbreEvent { Tick = 0, InstrumentName = defaultInstrument(v, song.IsMelodic) });
            }

        // 템포: 기본 = 처음 템포, 바뀌면 배율
        double basic = Math.Round(m.InitialBpm, 2);
        song.BasicTempo = (float)basic;
        song.TempoEvents.Clear();
        int lastTempoTick = -1;
        foreach (var e in m.Events.Where(x => x.IsTempo && x.Tempo > 0))
        {
            int tick = T(e.Tick);
            if (tick == 0) continue;
            float mul = (float)(60000000.0 / e.Tempo / basic);
            if (tick == lastTempoTick) { song.TempoEvents[song.TempoEvents.Count - 1].Multiplier = mul; continue; }
            song.TempoEvents.Add(new TempoEvent { Tick = tick, Multiplier = mul });
            lastTempoTick = tick;
        }
        if (song.TempoEvents.Count > 0) song.TempoEvents.Insert(0, new TempoEvent { Tick = 0, Multiplier = 1f });

        // ---------------------------------------------------------------- 멜로디 줄 → 보이스
        for (int i = 0; i < keep.Count; i++)
        {
            var lane = keep[i];
            var vt = song.Voices[slots[i]];
            int lastProgram = -1;
            float lastVolume = -1;
            foreach (var n in lane.Notes)
            {
                if (n.Program != lastProgram && programInstrument != null)
                {
                    string name = programInstrument(n.Program);
                    if (!string.IsNullOrEmpty(name)) vt.SetTimbre(vt.Notes.Count == 0 ? 0 : n.Start, name);
                    lastProgram = n.Program;
                }
                float vol = (float)Math.Round(Math.Max(0.05, Math.Min(1, n.Velocity / 127.0 * n.Expression)), 2);
                if (Math.Abs(vol - lastVolume) >= 0.03f)
                {
                    vt.Volumes.Add(new VolumeEvent { Tick = vt.Volumes.Count == 0 ? 0 : n.Start, Volume = vol });
                    lastVolume = vol;
                }
                vt.Notes.Add(new Note { StartTick = n.Start, Duration = Math.Max(1, n.End - n.Start), Pitch = Fold(n.Pitch) });
            }
            // 같은 채널의 벤드 · 팬 (모든 줄에)
            double lastP = 1;
            foreach (var b in bends.Where(x => x.ch == lane.Channel))
            {
                float p = (float)Math.Max(0, Math.Min(2, 1 + b.semis / song.PitchBendRange));
                if (Math.Abs(p - lastP) < 0.005) continue;
                vt.Pitches.Add(new PitchEvent { Tick = b.tick, Pitch = p });
                lastP = p;
            }
            if (sop)
            {
                int lastPan = PanEvent.Center;
                foreach (var p in pans.Where(x => x.ch == lane.Channel))
                    if (p.pan != lastPan) { vt.Pans.Add(new PanEvent { Tick = p.tick, Pan = p.pan }); lastPan = p.pan; }
            }
            r.Notes += lane.Notes.Count;
            string prog = lane.Notes.Count > 0 ? GeneralMidi.ProgramNames[lane.Notes[0].Program & 127] : "";
            r.Used.Add("Ch " + (lane.Channel + 1) + " · " + prog);
        }

        // ---------------------------------------------------------------- 드럼 → BD SD TOM CY HH (보이스 6~10)
        if (rhythm)
            for (int d = 0; d < 5; d++)
            {
                var vt = song.Voices[6 + d];
                float lastVolume = -1;
                foreach (var n in drums[d])
                {
                    float vol = (float)Math.Round(Math.Max(0.05, Math.Min(1, n.Velocity / 127.0 * n.Expression)), 2);
                    if (Math.Abs(vol - lastVolume) >= 0.05f) { vt.Volumes.Add(new VolumeEvent { Tick = vt.Volumes.Count == 0 ? 0 : n.Start, Volume = vol }); lastVolume = vol; }
                    var last = vt.Notes.Count > 0 ? vt.Notes[vt.Notes.Count - 1] : null;
                    if (last != null && last.StartTick == n.Start) continue;            // 같은 틱 두 번 (예: 스네어 둘) = 한 번
                    if (last != null && last.EndTick > n.Start) last.Duration = n.Start - last.StartTick;   // 한 보이스 = 한 음
                    int pitch = d == 2 ? TomPitch(n.Pitch) : d == 0 ? 48 : 60;          // TOM은 높낮이 (낮은 · 가운데 · 높은 탐), 나머지는 고정
                    vt.Notes.Add(new Note { StartTick = n.Start, Duration = Math.Max(1, Math.Min(n.End - n.Start, TickBeat / 2)), Pitch = pitch });
                }
                r.Notes += vt.Notes.Count;
            }
        r.Song = song;
        return r;
    }

    /// <summary>GM 탐 음 → TOM 보이스 음높이 (SongToMidi.DrumNote와 짝: 48 아래 = 낮은 탐 41, 48~54 = 45, 55~ = 48).</summary>
    private static int TomPitch(int note)
    {
        if (note == 41 || note == 43 || note == 64 || note == 66) return 43;   // 낮은 탐 · 낮은 콩가 · 낮은 팀발레스
        if (note == 45 || note == 47 || note == 61 || note == 63 || note == 65) return 50;
        return 57;                                                                // 높은 탐 · 봉고 · 높은 콩가
    }

    /// <summary>음 범위 밖은 옥타브로 접는다 (12~107).</summary>
    private static int Fold(int p)
    {
        while (p < Song.MinNote) p += 12;
        while (p > Song.MaxNote) p -= 12;
        return p;
    }

    /// <summary>GM 드럼 음 → 리듬 보이스 (0 BD · 1 SD · 2 TOM · 3 CY · 4 HH, 대응 없음 -1). <see cref="SongToMidi.DrumNote"/>의 거꾸로.</summary>
    public static int DrumVoice(int note)
    {
        switch (note)
        {
            case 35: case 36: return 0;                                                        // 베이스 드럼
            case 37: case 38: case 39: case 40: return 1;                                     // 사이드 스틱 · 스네어 · 박수
            case 41: case 43: case 45: case 47: case 48: case 50: return 2;                   // 탐 6개
            case 49: case 51: case 52: case 53: case 55: case 57: case 59: return 3;          // 심벌 · 라이드
            case 42: case 44: case 46: return 4;                                              // 하이햇
            case 54: case 69: case 70: case 82: return 4;                                     // 탬버린 · 카바사 · 마라카스 · 셰이커 → 하이햇
            case 60: case 61: case 62: case 63: case 64: case 65: case 66: return 2;          // 봉고 · 콩가 · 팀발레스 → 탐
            case 76: case 77: return 1;                                                       // 우드블록 → 스네어
            default: return -1;
        }
    }
}
