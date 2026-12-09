using System;
using System.Collections.Generic;
using System.Linq;
using AdlibComposer.Core;
using AdlibComposer.Formats;

namespace AdlibComposer.SelfTest;

/// <summary>MIDI → 작업 곡 (MidiToSong, v4.0.1): 틱 맞춤 · 템포 · 화음 나누기 · SOP · 드럼 · 서스테인 · 악기 · 벤드.</summary>
public static class MidiToSongTests
{
    private static MidiEvent On(int tick, int ch, int note, int vel = 100) { return new MidiEvent { Tick = tick, Status = (byte)(0x90 | ch), Data1 = (byte)note, Data2 = (byte)vel }; }
    private static MidiEvent Off(int tick, int ch, int note) { return new MidiEvent { Tick = tick, Status = (byte)(0x80 | ch), Data1 = (byte)note }; }
    private static MidiEvent Cc(int tick, int ch, int cc, int v) { return new MidiEvent { Tick = tick, Status = (byte)(0xB0 | ch), Data1 = (byte)cc, Data2 = (byte)v }; }
    private static MidiEvent Prog(int tick, int ch, int p) { return new MidiEvent { Tick = tick, Status = (byte)(0xC0 | ch), Data1 = (byte)p }; }
    private static MidiEvent Bend(int tick, int ch, int value) { return new MidiEvent { Tick = tick, Status = (byte)(0xE0 | ch), Data1 = (byte)(value & 0x7F), Data2 = (byte)(value >> 7) }; }
    private static MidiEvent Tempo(int tick, double bpm) { return new MidiEvent { Tick = tick, Status = 0xFF, Tempo = (int)Math.Round(60000000 / bpm) }; }

    private static MidiSong Song(int division, params MidiEvent[] ev)
    {
        var m = new MidiSong { Division = division, Title = "test" };
        m.Events.AddRange(ev);
        m.Finish();
        return m;
    }

    private static int Voiced(Song s) { return s.Voices.Count(v => v.Notes.Count > 0); }

    public static void Run(Action<string, bool, string> check)
    {
        // 박당 96틱 → 48틱, 템포 100 BPM → 150 BPM (배율 1.5)
        var m = Song(96, Tempo(0, 100), On(0, 0, 60), Off(96, 0, 60), Tempo(192, 150), On(192, 0, 62), Off(288, 0, 62));
        var r = MidiToSong.Convert(m);
        var v0 = r.Song.Voices[0].Notes;
        check("midi2song: ticks 96 → 48", v0.Count == 2 && v0[0].Duration == 48 && v0[1].StartTick == 96, string.Join(" ", v0.Select(n => n.StartTick + "+" + n.Duration)));
        check("midi2song: tempo map", Math.Abs(r.Song.BasicTempo - 100) < 0.01 && r.Song.TempoEvents.Any(t => t.Tick == 96 && Math.Abs(t.Multiplier - 1.5f) < 0.01f),
            r.Song.BasicTempo + " / " + string.Join(" ", r.Song.TempoEvents.Select(t => t.Tick + ":" + t.Multiplier)));
        check("midi2song: melodic ROL", r.Song.IsMelodic && !r.Song.IsSop, "");

        // 화음 3음 → 보이스 3개, 높은 음이 1번 보이스
        m = Song(48, On(0, 0, 60), On(0, 0, 64), On(0, 0, 67), Off(48, 0, 60), Off(48, 0, 64), Off(48, 0, 67));
        r = MidiToSong.Convert(m);
        check("midi2song: chord → 3 voices", Voiced(r.Song) == 3 && r.Song.Voices[0].Notes[0].Pitch == 67 && r.Song.Voices[2].Notes[0].Pitch == 60, "voices " + Voiced(r.Song));

        // 12음 동시 → SOP 20
        var ev = new List<MidiEvent>();
        for (int i = 0; i < 12; i++) { ev.Add(On(0, i % 8, 50 + i)); ev.Add(Off(48, i % 8, 50 + i)); }
        r = MidiToSong.Convert(Song(48, ev.ToArray()));
        check("midi2song: 12 lanes → SOP", r.Song.IsSop && r.Song.IsMelodic && Voiced(r.Song) == 12 && r.DroppedNotes == 0, "sop " + r.Song.IsSop + " voices " + Voiced(r.Song));

        // 25음 동시 → SOP 20, 5음 버림
        ev.Clear();
        for (int i = 0; i < 25; i++) { ev.Add(On(0, i % 9, 40 + i)); ev.Add(Off(48, i % 9, 40 + i)); }
        r = MidiToSong.Convert(Song(48, ev.ToArray()));
        check("midi2song: overflow dropped", Voiced(r.Song) == 20 && r.DroppedNotes == 5, "voices " + Voiced(r.Song) + " dropped " + r.DroppedNotes);

        // 드럼: 36 BD · 38 SD · 42 HH · 45 TOM · 49 CY, 대응 없는 81 (트라이앵글) 버림
        m = Song(48, On(0, 0, 60), Off(48, 0, 60), On(0, 9, 36), On(12, 9, 38), On(24, 9, 42), On(36, 9, 45), On(48, 9, 49), On(60, 9, 81),
            Off(6, 9, 36), Off(18, 9, 38), Off(30, 9, 42), Off(42, 9, 45), Off(54, 9, 49), Off(66, 9, 81));
        r = MidiToSong.Convert(m, null, null, (v, mel) => !mel && v >= 6 && v <= 10 ? "drum" + v : "piano1");
        check("midi2song: drums → rhythm", !r.Song.IsMelodic && r.HasDrums && r.Song.Voices[6].Notes.Count == 1 && r.Song.Voices[7].Notes.Count == 1
            && r.Song.Voices[8].Notes.Count == 1 && r.Song.Voices[9].Notes.Count == 1 && r.Song.Voices[10].Notes.Count == 1 && r.DroppedDrums == 1,
            string.Join(" ", Enumerable.Range(6, 5).Select(v => r.Song.Voices[v].Notes.Count)) + " dropped " + r.DroppedDrums);
        check("midi2song: drum instruments", r.Song.Voices[6].Timbres[0].InstrumentName == "drum6" && r.Song.Voices[0].Timbres[0].InstrumentName == "piano1", "");

        // 서스테인: 끄기를 페달 뗄 때까지
        m = Song(48, Cc(0, 0, 64, 127), On(0, 0, 60), Off(12, 0, 60), Cc(96, 0, 64, 0));
        r = MidiToSong.Convert(m);
        check("midi2song: sustain", r.Song.Voices[0].Notes[0].Duration == 96, "dur " + r.Song.Voices[0].Notes[0].Duration);

        // 악기: 프로그램 → 이름, 바뀌면 그 틱에
        m = Song(48, Prog(0, 0, 0), On(0, 0, 60), Off(48, 0, 60), Prog(96, 0, 40), On(96, 0, 62), Off(144, 0, 62));
        r = MidiToSong.Convert(m, null, p => "gm" + p);
        var tb = r.Song.Voices[0].Timbres;
        check("midi2song: program → timbre", tb.Any(t => t.Tick == 0 && t.InstrumentName == "gm0") && tb.Any(t => t.Tick == 96 && t.InstrumentName == "gm40"), string.Join(" ", tb.Select(t => t.Tick + ":" + t.InstrumentName)));

        // 벤드: 기본 범위 2반음, 끝까지 올리면 +2 → PitchBendRange 2, 피치 2.0
        m = Song(48, On(0, 0, 60), Bend(12, 0, 16383), Bend(24, 0, 8192), Off(48, 0, 60));
        r = MidiToSong.Convert(m);
        var pe = r.Song.Voices[0].Pitches;
        check("midi2song: pitch bend", r.Song.PitchBendRange == 2 && pe.Count == 2 && Math.Abs(pe[0].Pitch - 2f) < 0.01f && Math.Abs(pe[1].Pitch - 1f) < 0.01f,
            "range " + r.Song.PitchBendRange + " " + string.Join(" ", pe.Select(p => p.Tick + ":" + p.Pitch)));

        // 세기 → 볼륨 이벤트
        m = Song(48, On(0, 0, 60, 127), Off(24, 0, 60), On(48, 0, 60, 40), Off(72, 0, 60));
        r = MidiToSong.Convert(m);
        var vols = r.Song.Voices[0].Volumes;
        check("midi2song: velocity → volume", vols.Count == 2 && vols[0].Volume > vols[1].Volume, string.Join(" ", vols.Select(x => x.Tick + ":" + x.Volume)));

        // 느린 템포 × 긴 구간: MidiSong 템포 지도가 int로 넘치지 않는다 (11 BPM, 박당 120틱 × 3000틱 → 136초), 바꾼 곡도 같은 초
        m = Song(120, Tempo(0, 11), On(0, 0, 60), Off(30, 0, 60), Tempo(3000, 120), On(3000, 0, 62), Off(3120, 0, 62));
        double midiSec = m.TickToSeconds(3120);
        r = MidiToSong.Convert(m);
        double songSec = new TempoMap(r.Song).SecondsAt(r.Song.LengthTicks);
        check("midi2song: slow tempo no overflow", Math.Abs(midiSec - (3000 / 120.0 * 60 / 11 + 0.5)) < 0.01 && Math.Abs(songSec - midiSec) < 0.05, midiSec.ToString("0.00") + "s / " + songSec.ToString("0.00") + "s");

        // 되돌려 보기: 곡 → MIDI → 곡이면 음이 같다 (멜로딕)
        var s = new Song { TickBeat = 48 };
        s.Voices[0].Notes.Add(new Note { StartTick = 0, Duration = 24, Pitch = 60 });
        s.Voices[0].Notes.Add(new Note { StartTick = 48, Duration = 48, Pitch = 67 });
        s.Voices[1].Notes.Add(new Note { StartTick = 0, Duration = 96, Pitch = 48 });
        var back = MidiToSong.Convert(SongToMidi.Convert(s, _ => null)).Song;
        var a = s.Voices.SelectMany(v => v.Notes).Select(n => (n.StartTick, n.Duration, n.Pitch)).OrderBy(x => x).ToList();
        var b = back.Voices.SelectMany(v => v.Notes).Select(n => (n.StartTick, n.Duration, n.Pitch)).OrderBy(x => x).ToList();
        check("midi2song: round trip notes", a.SequenceEqual(b), string.Join(" ", b));
    }
}
