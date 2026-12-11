using System;
using AdlibComposer.Audio;
using AdlibComposer.Core;
using AdlibComposer.Formats;
using AdlibComposer.Player;

namespace AdlibComposer.SelfTest;

/// <summary>Piano 페이지 (PianoSession): 컴퓨터 키 · 자동 반복 · 옥타브 · 프로그램 체인지 · MT-32 · 드럼 · BNK · 오선 자리.</summary>
public static class PianoTests
{
    public static void Run(Action<string, bool, string> report)
    {
        void check(string name, bool ok, string detail = "") { report(name, ok, detail); }
        var bank = InstrumentBank.CreateNew();
        var gm = GmBank.FromBank(bank);
        var engine = new AudioEngine();   // 장치 없음: 명령을 바로 실행
        var piano = new PianoSession(engine) { GmBank = gm, Bank = bank };
        var states = new VoiceState[PlaybackOptions.Voices];
        var buf = new short[4410];

        piano.Start();
        check("Piano starts a live MIDI song", engine.IsPlaying && piano.Channel == 0 && piano.BaseNote == 60, engine.IsPlaying + " ch " + piano.Channel + " base " + piano.BaseNote);

        // 자동 반복: 같은 키의 KeyDown이 여러 번 와도 Note On은 한 번
        piano.KeyDown(90, 'Z'); piano.KeyDown(90, 'Z'); piano.KeyDown(90, 'Z');
        engine.Render(buf, buf.Length);
        engine.GetVoiceStates(states);
        check("Key Z = C4, auto-repeat sends one Note On", states[0].Note == 60 && states[0].NoteOnCount == 1 && piano.IsDown(60), "note " + states[0].Note + " count " + states[0].NoteOnCount);
        check("Piano sounds (OPL FM)", Rms(buf) > 50, Rms(buf).ToString("0"));

        // 누른 채 옥타브를 올려도 뗄 때는 누른 음을 끈다
        piano.KeyDown(221, ']');
        piano.KeyUp(90);
        check("Octave up with ], key-up releases the held note", piano.Octave == 5 && !piano.IsDown(60), "oct " + piano.Octave);
        piano.KeyDown(83, 'S');
        engine.GetVoiceStates(states);
        check("Key S in octave 5 = C#5", states[0].Note == 73 && piano.IsDown(73), states[0].Note.ToString());
        piano.KeyUp(83);
        piano.KeyDown(81, 'Q');
        check("Upper row Q = one octave above", piano.IsDown(84));
        piano.KeyUp(81);
        piano.KeyDown(219, '['); piano.KeyUp(219); piano.KeyUp(221);
        check("Octave down with [", piano.Octave == 4);

        // 악기를 바꾸면 프로그램 체인지 한 번
        piano.SetInstrument(40);
        engine.GetVoiceStates(states);
        check("Instrument change sends Program Change (GM 41 Violin)", states[0].Instrument == GeneralMidi.ProgramNames[40] && piano.InstrumentNames.Count == 128 && piano.InstrumentName.Contains("Violin"), states[0].Instrument);

        // 마우스 · 터치: 미끄러지면 앞 음을 끄고 새 음
        piano.PointerAt(1, 64);
        piano.PointerAt(1, 65);
        check("Pointer glide: old note off, new note on", !piano.IsDown(64) && piano.IsDown(65));
        piano.PointerUp(1);
        check("Pointer up releases", !piano.IsDown(65));

        // MT-32 모드 (ROM 폴더 없음): 채널 2 (파트 1), 음색 번호는 GM으로 맞춰 냄
        piano.SetMode(PianoMode.Mt32);
        piano.SetInstrument(48);
        engine.GetVoiceStates(states);
        check("MT-32 mode without ROM: channel 2, program mapped to GM", piano.Channel == 1 && !piano.UsingMt32Emu && states[1].Instrument == GeneralMidi.ProgramNames[GeneralMidi.Mt32ToGm[48]]
            && piano.InstrumentNames[48].Contains("Str Sect 1"), states[1].Instrument + " / " + piano.SoundText);

        // 드럼: 채널 10, 옥타브 C2 → Z = 킥 36, G = 닫힌 하이햇 42
        piano.SetMode(PianoMode.Gm);
        piano.SetDrums(true);
        piano.KeyDown(90, 'Z'); piano.KeyDown(71, 'G');
        engine.Render(buf, buf.Length);
        engine.GetVoiceStates(states);
        check("Drum mode: channel 10, Z = Kick (36), G = Closed Hi-Hat (42)", piano.Channel == 9 && piano.IsDown(36) && piano.IsDown(42) && states[9].NoteOnCount >= 2
            && PianoSession.DrumName(36) == "Bass Drum 1" && PianoSession.DrumName(42) == "Closed Hi-Hat", "ch " + piano.Channel + " count " + states[9].NoteOnCount);
        check("Drum mode sounds", Rms(buf) > 20, Rms(buf).ToString("0"));
        piano.KeyUp(90); piano.KeyUp(71);
        piano.SetDrums(false);
        check("Melodic octave kept apart from drum octave", piano.Octave == 4);

        // BNK: 뱅크 악기를 곡 전용 FM 뱅크로
        piano.SetMode(PianoMode.Bnk);
        int used = bank.UsedCount;
        piano.KeyDown(90, 'Z');
        engine.Render(buf, buf.Length);
        check("BNK mode lists bank instruments and sounds", piano.InstrumentNames.Count == Math.Max(1, used) && Rms(buf) > 50, "n " + piano.InstrumentNames.Count + " rms " + Rms(buf).ToString("0"));
        piano.KeyUp(90);

        // 악보 기록
        var hist = piano.History(60);
        check("History records played notes", hist.Count >= 6 && hist.TrueForAll(h => !double.IsNaN(h.End)), hist.Count.ToString());
        piano.Stop();
        check("Stop ends the live song", !engine.IsPlaying);

        // C11 (v4.0.10): Piano 페이지에서 8-bit 풍 모두 (C2~C10 새 풍 포함) — 건반 하나 · 드럼 하나가 소리 나고, 떼면 조용해짐
        var silentStyles = new System.Collections.Generic.List<string>();
        foreach (var cs in JukeboxSession.ChipStylesGrouped)
        {
            var e2 = new AudioEngine();
            var p2 = new PianoSession(e2) { GmBank = gm, Bank = bank, Synth = MidiSynth.Chip, ChipSound = cs };
            p2.Start();
            p2.KeyDown(90, 'Z');
            e2.Render(buf, buf.Length);
            double on = Rms(buf);
            p2.KeyUp(90);
            for (int k = 0; k < 20; k++) e2.Render(buf, buf.Length);   // 2초: 놓은 음이 다 줄도록
            double off = Rms(buf);
            p2.SetDrums(true);
            p2.KeyDown(71, 'G');   // 닫힌 하이햇
            e2.Render(buf, buf.Length);
            double drum = Rms(buf);
            p2.KeyUp(71);
            p2.Stop();
            if (!(on > 30 && off < on * 0.2 && drum > 10 && p2.SoundText.Contains(ChipMidiSynth.Label(cs))))
                silentStyles.Add(ChipMidiSynth.Key(cs) + " on " + on.ToString("0") + " off " + off.ToString("0") + " drum " + drum.ToString("0") + " (" + p2.SoundText + ")");
        }
        check("Piano page: every 8-bit style sounds a key and a drum, release goes quiet (" + JukeboxSession.ChipStylesGrouped.Length + " styles)", silentStyles.Count == 0, string.Join("; ", silentStyles));

        // 오선 자리
        bool sh;
        check("Staff step: C4 = 0, E4 = 2, F5 = 10, G2 = -10, C#4 = 0 + sharp",
            PianoSession.StaffStep(60, out _) == 0 && PianoSession.StaffStep(64, out _) == 2 && PianoSession.StaffStep(77, out _) == 10
            && PianoSession.StaffStep(43, out _) == -10 && PianoSession.StaffStep(61, out sh) == 0 && sh);
        check("Drum staff: kick F4, snare C5, closed hi-hat G5, crash A5",
            PianoSession.StaffStep(36, true, out _) == 3 && PianoSession.StaffStep(38, true, out _) == 7 && PianoSession.StaffStep(42, true, out _) == 11 && PianoSession.StaffStep(49, true, out _) == 12);
    }

    private static double Rms(short[] b) { double x = 0; foreach (var v in b) x += (double)v * v; return Math.Sqrt(x / b.Length); }
}
