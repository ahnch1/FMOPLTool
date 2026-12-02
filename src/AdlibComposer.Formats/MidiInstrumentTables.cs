// GM / MT-32 악기 테이블 — 피아노 프로그램용
// 모두 0부터 시작하는 Program Change 번호 기준 (화면 표시는 +1)
// (원본: _incoming/MidiInstrumentTables.cs — Piano 페이지 · PianoSession이 쓴다)
using System;

namespace AdlibComposer.Formats;

public static class MidiInstrumentTables
{
    // ───────── General MIDI (Program 0~127) ─────────
    public static readonly string[] GmFamilies =
    {
        "Piano", "Chromatic Percussion", "Organ", "Guitar",
        "Bass", "Strings", "Ensemble", "Brass",
        "Reed", "Pipe", "Synth Lead", "Synth Pad",
        "Synth Effects", "Ethnic", "Percussive", "Sound Effects"
    };  // 가족 번호 = program / 8

    public static readonly string[] Gm =
    {
        // 0-7 Piano
        "Acoustic Grand Piano", "Bright Acoustic Piano", "Electric Grand Piano", "Honky-tonk Piano",
        "Electric Piano 1", "Electric Piano 2", "Harpsichord", "Clavinet",
        // 8-15 Chromatic Percussion
        "Celesta", "Glockenspiel", "Music Box", "Vibraphone",
        "Marimba", "Xylophone", "Tubular Bells", "Dulcimer",
        // 16-23 Organ
        "Drawbar Organ", "Percussive Organ", "Rock Organ", "Church Organ",
        "Reed Organ", "Accordion", "Harmonica", "Tango Accordion",
        // 24-31 Guitar
        "Acoustic Guitar (nylon)", "Acoustic Guitar (steel)", "Electric Guitar (jazz)", "Electric Guitar (clean)",
        "Electric Guitar (muted)", "Overdriven Guitar", "Distortion Guitar", "Guitar Harmonics",
        // 32-39 Bass
        "Acoustic Bass", "Electric Bass (finger)", "Electric Bass (pick)", "Fretless Bass",
        "Slap Bass 1", "Slap Bass 2", "Synth Bass 1", "Synth Bass 2",
        // 40-47 Strings
        "Violin", "Viola", "Cello", "Contrabass",
        "Tremolo Strings", "Pizzicato Strings", "Orchestral Harp", "Timpani",
        // 48-55 Ensemble
        "String Ensemble 1", "String Ensemble 2", "Synth Strings 1", "Synth Strings 2",
        "Choir Aahs", "Voice Oohs", "Synth Voice", "Orchestra Hit",
        // 56-63 Brass
        "Trumpet", "Trombone", "Tuba", "Muted Trumpet",
        "French Horn", "Brass Section", "Synth Brass 1", "Synth Brass 2",
        // 64-71 Reed
        "Soprano Sax", "Alto Sax", "Tenor Sax", "Baritone Sax",
        "Oboe", "English Horn", "Bassoon", "Clarinet",
        // 72-79 Pipe
        "Piccolo", "Flute", "Recorder", "Pan Flute",
        "Blown Bottle", "Shakuhachi", "Whistle", "Ocarina",
        // 80-87 Synth Lead
        "Lead 1 (square)", "Lead 2 (sawtooth)", "Lead 3 (calliope)", "Lead 4 (chiff)",
        "Lead 5 (charang)", "Lead 6 (voice)", "Lead 7 (fifths)", "Lead 8 (bass + lead)",
        // 88-95 Synth Pad
        "Pad 1 (new age)", "Pad 2 (warm)", "Pad 3 (polysynth)", "Pad 4 (choir)",
        "Pad 5 (bowed)", "Pad 6 (metallic)", "Pad 7 (halo)", "Pad 8 (sweep)",
        // 96-103 Synth Effects
        "FX 1 (rain)", "FX 2 (soundtrack)", "FX 3 (crystal)", "FX 4 (atmosphere)",
        "FX 5 (brightness)", "FX 6 (goblins)", "FX 7 (echoes)", "FX 8 (sci-fi)",
        // 104-111 Ethnic
        "Sitar", "Banjo", "Shamisen", "Koto",
        "Kalimba", "Bagpipe", "Fiddle", "Shanai",
        // 112-119 Percussive
        "Tinkle Bell", "Agogo", "Steel Drums", "Woodblock",
        "Taiko Drum", "Melodic Tom", "Synth Drum", "Reverse Cymbal",
        // 120-127 Sound Effects
        "Guitar Fret Noise", "Breath Noise", "Seashore", "Bird Tweet",
        "Telephone Ring", "Helicopter", "Applause", "Gunshot"
    };

    // ───────── Roland MT-32 프리셋 음색 (Program 0~127) ─────────
    // 전원 켠 직후 패치 메모리는 이 순서 그대로: Program n → n번째 음색.
    // 0~63 = Group A, 64~127 = Group B  (MT-32 화면의 A11~A88 / B11~B88 순서)
    public static readonly string[] Mt32 =
    {
        // Group A  (0-63)
        "AcouPiano1", "AcouPiano2", "AcouPiano3", "ElecPiano1", "ElecPiano2", "ElecPiano3", "ElecPiano4", "Honkytonk",
        "Elec Org 1", "Elec Org 2", "Elec Org 3", "Elec Org 4", "Pipe Org 1", "Pipe Org 2", "Pipe Org 3", "Accordion",
        "Harpsi 1", "Harpsi 2", "Harpsi 3", "Clavi 1", "Clavi 2", "Clavi 3", "Celesta 1", "Celesta 2",
        "Syn Brass1", "Syn Brass2", "Syn Brass3", "Syn Brass4", "Syn Bass 1", "Syn Bass 2", "Syn Bass 3", "Syn Bass 4",
        "Fantasy", "Harmo Pan", "Chorale", "Glasses", "Soundtrack", "Atmosphere", "Warm Bell", "Funny Vox",
        "Echo Bell", "Ice Rain", "Oboe 2001", "Echo Pan", "DoctorSolo", "Schooldaze", "Bellsinger", "Square Wave",
        "Str Sect 1", "Str Sect 2", "Str Sect 3", "Pizzicato", "Violin 1", "Violin 2", "Cello 1", "Cello 2",
        "Contrabass", "Harp 1", "Harp 2", "Guitar 1", "Guitar 2", "Elec Gtr 1", "Elec Gtr 2", "Sitar",
        // Group B  (64-127)
        "Acou Bass1", "Acou Bass2", "Elec Bass1", "Elec Bass2", "Slap Bass1", "Slap Bass2", "Fretless 1", "Fretless 2",
        "Flute 1", "Flute 2", "Piccolo 1", "Piccolo 2", "Recorder", "Pan Pipes", "Sax 1", "Sax 2",
        "Sax 3", "Sax 4", "Clarinet 1", "Clarinet 2", "Oboe", "Engl Horn", "Bassoon", "Harmonica",
        "Trumpet 1", "Trumpet 2", "Trombone 1", "Trombone 2", "Fr Horn 1", "Fr Horn 2", "Tuba", "Brs Sect 1",
        "Brs Sect 2", "Vibe 1", "Vibe 2", "Syn Mallet", "Windbell", "Glock", "Tube Bell", "Xylophone",
        "Marimba", "Koto", "Sho", "Shakuhachi", "Whistle 1", "Whistle 2", "BottleBlow", "BreathPipe",
        "Timpani", "MelodicTom", "Deep Snare", "Elec Perc1", "Elec Perc2", "Taiko", "Taiko Rim", "Cymbal",
        "Castanets", "Triangle", "Orche Hit", "Telephone", "Bird Tweet", "OneNoteJam", "WaterBells", "JungleTune"
    };

    public static string Mt32Group(int program) => program < 64 ? "A" : "B";

    // MT-32 표시 번호 (A11 ~ B88): 8개씩 8행
    public static string Mt32Label(int program)
    {
        int g = program / 64, i = program % 64;
        return $"{(g == 0 ? 'A' : 'B')}{i / 8 + 1}{i % 8 + 1}";
    }

    // ───────── 드럼 (채널 10) ─────────
    // GM 표준 드럼 키 35~81. MT-32 리듬 파트는 키 24~87 범위(음색 63가지)이며
    // 35~81 구간은 대체로 비슷한 배치지만 이름과 일부 음색이 다르다 (실제 기기/Munt로 확인 필요).
    public static readonly string[] GmDrums =   // index 0 = key 35
    {
        "Acoustic Bass Drum", "Bass Drum 1", "Side Stick", "Acoustic Snare", "Hand Clap", "Electric Snare",
        "Low Floor Tom", "Closed Hi-Hat", "High Floor Tom", "Pedal Hi-Hat", "Low Tom", "Open Hi-Hat",
        "Low-Mid Tom", "Hi-Mid Tom", "Crash Cymbal 1", "High Tom", "Ride Cymbal 1", "Chinese Cymbal",
        "Ride Bell", "Tambourine", "Splash Cymbal", "Cowbell", "Crash Cymbal 2", "Vibraslap",
        "Ride Cymbal 2", "Hi Bongo", "Low Bongo", "Mute Hi Conga", "Open Hi Conga", "Low Conga",
        "High Timbale", "Low Timbale", "High Agogo", "Low Agogo", "Cabasa", "Maracas",
        "Short Whistle", "Long Whistle", "Short Guiro", "Long Guiro", "Claves", "Hi Wood Block",
        "Low Wood Block", "Mute Cuica", "Open Cuica", "Mute Triangle", "Open Triangle"
    };

    public static string GmDrumName(int key) =>
        key >= 35 && key < 35 + GmDrums.Length ? GmDrums[key - 35] : "";

    // ───────── MIDI 채널 규칙 ─────────
    // GM    : 채널 1~16, 드럼은 채널 10 (index 9)
    // MT-32 : 파트 1~8 = 채널 2~9 (기본값), 리듬 = 채널 10, 채널 1은 기본 비어 있음
    //         → MT-32 모드에서 피아노 음색은 채널 2~9(index 1~8) 중 하나로 보낼 것
    public const int GmDrumChannel = 9;
    public const int Mt32RhythmChannel = 9;
    public const int Mt32FirstMelodicChannel = 1;

    // Program Change 메시지: 0xC0 | channel, program
    public static byte[] ProgramChange(int channel, int program) =>
        new byte[] { (byte)(0xC0 | (channel & 0x0F)), (byte)(program & 0x7F) };

    // Note On / Off
    public static byte[] NoteOn(int channel, int note, int velocity = 100) =>
        new byte[] { (byte)(0x90 | (channel & 0x0F)), (byte)(note & 0x7F), (byte)(velocity & 0x7F) };

    public static byte[] NoteOff(int channel, int note) =>
        new byte[] { (byte)(0x80 | (channel & 0x0F)), (byte)(note & 0x7F), 0 };
}
