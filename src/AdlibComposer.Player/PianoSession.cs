using System;
using System.Collections.Generic;
using System.Diagnostics;
using AdlibComposer.Audio;
using AdlibComposer.Core;
using AdlibComposer.Formats;

namespace AdlibComposer.Player;

/// <summary>Piano 페이지의 악기 묶음: GM 128 · MT-32 프리셋 128 · 지금 BNK의 악기.</summary>
public enum PianoMode { Gm, Mt32, Bnk }

/// <summary>
/// 화면 없는 Piano (Windows Piano 페이지 · 안드로이드 터치 건반이 같이 쓴다).
/// <see cref="AudioEngine"/>에 끝나지 않는 빈 MIDI 곡(<see cref="MidiSong.PrepareLive"/>)을 걸어 두고, 건반 · 컴퓨터 키 · 터치를
/// MIDI 메시지(<see cref="AudioEngine.MidiLive"/>)로 보낸다 — 소리는 Jukebox MIDI와 같은 길 (OPL3 FM · Windows · MT-32 · 8-bit).
/// <list type="bullet">
/// <item>모드 GM / MT-32: 악기 목록 = <see cref="MidiInstrumentTables.Gm"/> / <see cref="MidiInstrumentTables.Mt32"/>. 악기를 바꾸면 Program Change 한 번.
/// MT-32 모드는 Munt 에뮬레이터(ROM이 있을 때)로, 없으면 음색 번호를 GM에 맞춰(<see cref="GeneralMidi.Mt32ToGm"/>) 낸다. 채널: GM = 1, MT-32 = 2 (파트 1).</item>
/// <item>모드 BNK: <see cref="Bank"/>의 악기 하나를 곡 전용 FM 뱅크(<see cref="MidiSong.CustomBank"/>)의 0번에 끼워 OPL3 FM으로.</item>
/// <item>드럼: 채널 10. 건반 = GM 드럼 배치 그대로 (C2 옥타브 = 킥 · 스네어 · 탐 + 검은 건반 하이햇, 위 옥타브 = 탐 · 심벌 · 라틴 타악기).</item>
/// <item>컴퓨터 키: Z S X D C V G B H N J M = 한 옥타브 (흰 · 검은 건반), , L . ; / = 다음 옥타브 C~E,
/// Q 2 W 3 E R 5 T 6 Y 7 U = 한 옥타브 위, I 9 O 0 P = 그 다음 C~E. 옥타브는 [ ].
/// 눌린 키는 집합으로 기억해 자동 반복 키가 Note On을 다시 보내지 않는다. 키를 누른 채 옥타브를 바꿔도 Note Off는 누른 음으로.</item>
/// </list>
/// 친 음은 <see cref="History"/>(최근 몇십 초)에 남아 악보 칸이 그린다.
/// </summary>
public sealed class PianoSession
{
    public const int MinOctave = 0, MaxOctave = 8;
    /// <summary>아래 줄 (Z = 지금 옥타브의 C). 13번째부터 = 다음 옥타브.</summary>
    public const string LowerRow = "ZSXDCVGBHNJM,L.;/";
    /// <summary>위 줄 (Q = 한 옥타브 위 C).</summary>
    public const string UpperRow = "Q2W3ER5T6Y7UI9O0P";

    /// <summary>GS 드럼 세트 (드럼 채널 프로그램 번호). Windows GS 신디가 알아듣는다 — OPL FM은 GM 뱅크의 드럼 한 벌.</summary>
    public static readonly int[] DrumKits = { 0, 8, 16, 24, 25, 32, 40, 48, 56 };

    /// <summary>GM 드럼 짧은 이름 (건반 표시), 35 ~ 81.</summary>
    private static readonly string[] DrumShort =
    {
        "Kick 2", "Kick", "Stick", "Snare", "Clap", "E.Snr", "Tom L2", "HH Cl", "Tom L1", "HH Pd", "Tom M2", "HH Op",
        "Tom M1", "Tom H2", "Crash", "Tom H1", "Ride", "China", "Bell", "Tamb", "Splash", "Cowbl", "Crash2", "Vibra",
        "Ride2", "Bongo H", "Bongo L", "Conga M", "Conga H", "Conga L", "Timb H", "Timb L", "Agogo H", "Agogo L", "Cabasa", "Maraca",
        "Whis S", "Whis L", "Guiro S", "Guiro L", "Claves", "Wood H", "Wood L", "Cuica M", "Cuica O", "Tri M", "Tri O",
    };

    private readonly AudioEngine engine;
    private readonly Stopwatch clock = Stopwatch.StartNew();
    private MidiSong live;
    /// <summary>BNK 모드: 곡 전용 FM 뱅크 (0번 = 고른 BNK 악기).</summary>
    private readonly GmBank bnkBank = new GmBank();
    private readonly List<AdlibInstrument> bnkList = new List<AdlibInstrument>();
    private readonly Dictionary<int, int> keyNote = new Dictionary<int, int>();
    private readonly Dictionary<int, int> pointerNote = new Dictionary<int, int>();
    private readonly int[] noteCount = new int[128];
    private readonly List<PlayedNote> history = new List<PlayedNote>();
    private readonly PlayedNote[] open = new PlayedNote[128];
    private int melodicOctave = 4, drumOctave = 2;
    private int gmProgram, mt32Program, bnkProgram, drumKit;
    private int sentChannel = -1;

    public PianoSession(AudioEngine engine)
    {
        this.engine = engine ?? throw new ArgumentNullException(nameof(engine));
        bnkBank.SetSource("Piano · BNK");
    }

    // ---------------------------------------------------------------- 소리 (앱이 정함)

    /// <summary>GM · MT-32(대응) 모드의 FM용 GM 뱅크 (GENMIDI.OP2 …). BNK 모드 드럼도 이것.</summary>
    public GmBank GmBank { get; set; }
    /// <summary>GM 모드의 신디: FM / Windows / Chip (MT-32을 주면 FM). MT-32 모드는 에뮬레이터가 없을 때 이것으로 (음색 번호 → GM).</summary>
    public MidiSynth Synth { get; set; } = MidiSynth.Fm;
    public ChipSound ChipSound { get; set; } = ChipSound.PsgScc;
    /// <summary>MT-32 ROM 폴더 (비우면 MT-32 모드도 GM 대응).</summary>
    public string Mt32RomFolder { get; set; }
    /// <summary>BNK 모드 악기 (Windows = 작업 뱅크, 안드로이드 = STANDARD.BNK). 바꾸면 <see cref="RefreshBank"/>.</summary>
    public InstrumentBank Bank { get; set; }

    // ---------------------------------------------------------------- 상태

    public PianoMode Mode { get; private set; } = PianoMode.Gm;
    public bool Drums { get; private set; }
    public bool Running { get; private set; }
    public bool Sustain { get; private set; }
    /// <summary>CC7 (0~127).</summary>
    public int Volume { get; private set; } = 100;
    /// <summary>Note On 세기 (1~127).</summary>
    public int Velocity { get; private set; } = 100;
    /// <summary>지금 옥타브: 아래 줄 Z = C(옥타브) = 12 × (옥타브 + 1) (4 → C4 = 60). 드럼과 멜로디는 따로 기억.</summary>
    public int Octave { get { return Drums ? drumOctave : melodicOctave; } }
    /// <summary>Z 키의 음.</summary>
    public int BaseNote { get { return 12 * (Octave + 1); } }
    /// <summary>지금 보내는 MIDI 채널 (0부터): 드럼 = 9, MT-32 = 1 (파트 1), 나머지 = 0.</summary>
    public int Channel { get { return Drums ? MidiInstrumentTables.GmDrumChannel : Mode == PianoMode.Mt32 ? MidiInstrumentTables.Mt32FirstMelodicChannel : 0; } }
    /// <summary>MT-32 에뮬레이터로 내는 중.</summary>
    public bool UsingMt32Emu { get; private set; }
    /// <summary>MT-32 에뮬레이터를 못 연 까닭 (MT-32 모드에서), 없으면 null.</summary>
    public string Mt32Error { get; private set; }
    /// <summary>지금 소리 설명 (화면 정보 줄).</summary>
    public string SoundText { get; private set; } = "";

    /// <summary>모드 · 드럼 · 악기 목록이 바뀜 (화면이 상자를 다시 채운다).</summary>
    public event Action Changed;
    /// <summary>음이 켜지고 꺼짐 (음, 켜짐). 부른 스레드에서 (화면 스레드).</summary>
    public event Action<int, bool> NoteChanged;

    // ---------------------------------------------------------------- 악기 목록

    /// <summary>지금 모드 · 드럼의 악기 이름 목록 (상자에 그대로).</summary>
    public IReadOnlyList<string> InstrumentNames
    {
        get
        {
            var l = new List<string>();
            if (Drums)
            {
                if (KitSelectable) foreach (int k in DrumKits) l.Add((k + 1).ToString("000") + "  " + MidiSysEx.GsDrumKitName(k));
                else if (Mode == PianoMode.Mt32 && UsingMt32Emu) l.Add("MT-32 Rhythm");
                else if (ActiveSynth == MidiSynth.Fm) l.Add("GM 드럼 · " + (GmBank != null ? GmBank.Source : "FM"));
                else l.Add("GM 드럼");
                return l;
            }
            switch (Mode)
            {
                case PianoMode.Gm:
                    for (int p = 0; p < 128; p++) l.Add((p + 1).ToString("000") + "  " + MidiInstrumentTables.Gm[p] + "  · " + MidiInstrumentTables.GmFamilies[p / 8]);
                    break;
                case PianoMode.Mt32:
                    for (int p = 0; p < 128; p++) l.Add(MidiInstrumentTables.Mt32Label(p) + "  " + (p + 1).ToString("000") + "  " + MidiInstrumentTables.Mt32[p]);
                    break;
                default:
                    for (int i = 0; i < bnkList.Count; i++) l.Add((i + 1).ToString("000") + "  " + bnkList[i].Name);
                    if (l.Count == 0) l.Add("(뱅크에 악기 없음)");
                    break;
            }
            return l;
        }
    }

    /// <summary>목록에서 지금 고른 칸.</summary>
    public int InstrumentIndex
    {
        get
        {
            if (Drums) return DrumListIndex();
            return Mode == PianoMode.Gm ? gmProgram : Mode == PianoMode.Mt32 ? mt32Program : Math.Min(bnkProgram, Math.Max(0, bnkList.Count - 1));
        }
    }

    /// <summary>지금 악기 이름 (정보 줄).</summary>
    public string InstrumentName
    {
        get
        {
            var names = InstrumentNames;
            int i = InstrumentIndex;
            return i >= 0 && i < names.Count ? names[i] : "";
        }
    }

    /// <summary>드럼 세트를 고를 수 있나: Windows GS 신디만 (FM · 8-bit = GM 뱅크 드럼 한 벌, MT-32 = 리듬 파트 하나).</summary>
    private bool KitSelectable { get { return Mode != PianoMode.Bnk && !UsingMt32Emu && ActiveSynth == MidiSynth.Windows; } }

    private int DrumListIndex() { return KitSelectable ? Math.Max(0, Array.IndexOf(DrumKits, drumKit)) : 0; }

    /// <summary>BNK 모드 목록을 <see cref="Bank"/>에서 다시 (쓰는 악기만). BNK 모드면 고른 악기를 다시 끼운다.</summary>
    public void RefreshBank()
    {
        bnkList.Clear();
        if (Bank != null) foreach (var ins in Bank.Instruments) if (ins.IsUsed) bnkList.Add(ins);
        if (bnkProgram >= bnkList.Count) bnkProgram = 0;
        if (Mode == PianoMode.Bnk && Running && !Drums) SendProgram();
        Changed?.Invoke();
    }

    // ---------------------------------------------------------------- 시작 / 정지

    /// <summary>지금 모드에 실제로 쓰는 신디.</summary>
    private MidiSynth ActiveSynth { get { return Mode == PianoMode.Bnk ? MidiSynth.Fm : Synth == MidiSynth.Mt32 ? MidiSynth.Fm : Synth; } }

    /// <summary>엔진에 살아 있는 빈 곡을 건다 (모드 · 신디가 바뀔 때마다 다시). 장치는 앱이 먼저 연다.</summary>
    public void Start()
    {
        ReleaseAll();
        if (bnkList.Count == 0 && Bank != null) RefreshBankSilently();
        UsingMt32Emu = false;
        Mt32Error = null;
        string rom = null;
        if (Mode == PianoMode.Mt32)
        {
            if (string.IsNullOrEmpty(Mt32RomFolder)) Mt32Error = "ROM 폴더 없음";
            else
            {
                rom = engine.OpenMt32(Mt32RomFolder, out string err);
                Mt32Error = rom == null ? err : null;
            }
            UsingMt32Emu = rom != null;
        }
        live = new MidiSong { Title = "Piano", FormatName = "Piano" };
        live.PrepareLive(int.MaxValue, Mode == PianoMode.Mt32 ? MidiStandard.Mt32 : MidiStandard.Gm);
        if (Mode == PianoMode.Bnk) { live.CustomBank = bnkBank; PutBnkPatch(); }
        engine.MidiBank = GmBank;
        engine.MidiChipSound = ChipSound;
        engine.MidiSynth = UsingMt32Emu ? MidiSynth.Mt32 : ActiveSynth;
        engine.MidiModule = Mode == PianoMode.Mt32 ? MidiModule.Mt32 : MidiModule.Gm;
        engine.PlayMidi(live, 0);
        Running = true;
        sentChannel = -1;
        SendProgram();
        SoundText = UsingMt32Emu ? "MT-32 에뮬레이터 · " + rom
            : Mode == PianoMode.Bnk ? "OPL3 FM · " + (Bank != null && Bank.FilePath != null ? System.IO.Path.GetFileName(Bank.FilePath) : "작업 뱅크")
            : (ActiveSynth == MidiSynth.Windows ? "Windows MIDI 신디사이저" : ActiveSynth == MidiSynth.Chip ? ChipMidiSynth.Label(ChipSound) : "OPL3 FM · " + (GmBank != null ? GmBank.Source : "기본 악기"))
              + (Mode == PianoMode.Mt32 ? " · MT-32 → GM" + (Mt32Error != null ? " (" + Mt32Error + ")" : "") : "");
        Changed?.Invoke();
    }

    /// <summary>모든 음을 끄고 엔진을 멈춘다 (페이지를 떠날 때).</summary>
    public void Stop()
    {
        ReleaseAll();
        if (Running) engine.Stop();
        Running = false;
    }

    private void RefreshBankSilently()
    {
        bnkList.Clear();
        if (Bank != null) foreach (var ins in Bank.Instruments) if (ins.IsUsed) bnkList.Add(ins);
    }

    private void PutBnkPatch()
    {
        var ins = bnkProgram < bnkList.Count ? bnkList[bnkProgram] : null;
        bnkBank.Melodic[0] = ins == null ? null : new GmPatch { Name = ins.Name, Voice1 = ins };
    }

    /// <summary>지금 채널에 프로그램 체인지 한 번 (+ 볼륨 · 서스테인을 그 채널에).</summary>
    private void SendProgram()
    {
        if (!Running) return;
        int ch = Channel;
        int program;
        if (Drums) program = KitSelectable ? drumKit : 0;
        else if (Mode == PianoMode.Bnk) { PutBnkPatch(); program = 0; }
        else program = Mode == PianoMode.Gm ? gmProgram : mt32Program;
        if (sentChannel >= 0 && sentChannel != ch) { Send(0xB0 | sentChannel, 64, 0); Send(0xB0 | sentChannel, 123, 0); }
        var pc = MidiInstrumentTables.ProgramChange(ch, program);
        Send(pc[0], pc[1], 0);
        Send(0xB0 | ch, 7, Volume);
        Send(0xB0 | ch, 64, Sustain ? 127 : 0);
        sentChannel = ch;
    }

    private void Send(int status, int d1, int d2) { if (Running) engine.MidiLive(status, d1, d2); }

    // ---------------------------------------------------------------- 고르기

    public void SetMode(PianoMode mode)
    {
        if (mode == Mode) return;
        ReleaseAll();
        Mode = mode;
        if (Running) Start(); else Changed?.Invoke();
    }

    public void SetDrums(bool drums)
    {
        if (drums == Drums) return;
        ReleaseAll();
        Drums = drums;
        if (Running) SendProgram();
        Changed?.Invoke();
    }

    /// <summary>목록 칸 i를 고른다 → 프로그램 체인지 한 번.</summary>
    public void SetInstrument(int i)
    {
        if (i < 0) return;
        if (Drums)
        {
            if (!KitSelectable || i >= DrumKits.Length || DrumKits[i] == drumKit) return;
            drumKit = DrumKits[i];
        }
        else if (Mode == PianoMode.Gm) { if (i > 127 || i == gmProgram) return; gmProgram = i; }
        else if (Mode == PianoMode.Mt32) { if (i > 127 || i == mt32Program) return; mt32Program = i; }
        else { if (i >= bnkList.Count || i == bnkProgram) return; bnkProgram = i; }
        SendProgram();
    }

    public void SetOctave(int octave)
    {
        octave = Math.Max(MinOctave, Math.Min(MaxOctave, octave));
        if (Drums) drumOctave = octave; else melodicOctave = octave;
        Changed?.Invoke();
    }

    public void ShiftOctave(int d) { SetOctave(Octave + d); }

    public void SetVolume(int v)
    {
        Volume = Math.Max(0, Math.Min(127, v));
        Send(0xB0 | Channel, 7, Volume);
    }

    public void SetVelocity(int v) { Velocity = Math.Max(1, Math.Min(127, v)); }

    /// <summary>서스테인 페달 (CC64).</summary>
    public void SetSustain(bool on)
    {
        if (on == Sustain) return;
        Sustain = on;
        Send(0xB0 | Channel, 64, on ? 127 : 0);
        Changed?.Invoke();
    }

    // ---------------------------------------------------------------- 컴퓨터 키

    /// <summary>키 글자 → 지금 옥타브의 음 (없으면 -1). 글자는 대문자 · 숫자 · , . ; /.</summary>
    public int NoteForKey(char ch)
    {
        ch = char.ToUpperInvariant(ch);
        int i = LowerRow.IndexOf(ch);
        if (i >= 0) return Clamp(BaseNote + i);
        i = UpperRow.IndexOf(ch);
        if (i >= 0) return Clamp(BaseNote + 12 + i);
        return -1;
    }

    private static int Clamp(int n) { return n < 0 || n > 127 ? -1 : n; }

    /// <summary>음 → 그 음을 내는 컴퓨터 키 글자 (건반 표시), 없으면 null.</summary>
    public string KeyLabel(int note)
    {
        int i = note - BaseNote;
        if (i >= 0 && i < 12) return LowerRow[i].ToString();
        if (i >= 12 && i < 12 + UpperRow.Length) return UpperRow[i - 12].ToString();
        if (i >= 12 && i < LowerRow.Length) return LowerRow[i].ToString();
        return null;
    }

    /// <summary>
    /// 키 누름. keyId = 플랫폼 키 코드 (같은 키의 자동 반복을 알아보는 데), ch = 그 키 글자.
    /// 피아노 키면 true (자동 반복도 true — 앱이 그 키를 삼키도록). [ ] = 옥타브.
    /// </summary>
    public bool KeyDown(int keyId, char ch)
    {
        if (keyNote.ContainsKey(keyId)) return true;   // 자동 반복: 다시 보내지 않음
        if (ch == '[') { ShiftOctave(-1); return true; }
        if (ch == ']') { ShiftOctave(1); return true; }
        int n = NoteForKey(ch);
        if (n < 0) return false;
        keyNote[keyId] = n;
        Press(n);
        return true;
    }

    /// <summary>키 뗌. 누를 때 낸 음을 끈다 (그 사이 옥타브를 바꿨어도).</summary>
    public bool KeyUp(int keyId)
    {
        if (!keyNote.TryGetValue(keyId, out int n)) return false;
        keyNote.Remove(keyId);
        Release(n);
        return true;
    }

    // ---------------------------------------------------------------- 마우스 · 터치

    /// <summary>손가락(마우스) id가 음 note를 누름 / 미끄러져 옮김 (같은 음이면 그대로, -1이면 뗌).</summary>
    public void PointerAt(int pointerId, int note)
    {
        int old = pointerNote.TryGetValue(pointerId, out int held) ? held : -1;
        if (old == note) return;
        if (old >= 0) Release(old);
        if (note >= 0 && note <= 127) { pointerNote[pointerId] = note; Press(note); }
        else pointerNote.Remove(pointerId);
    }

    public void PointerUp(int pointerId) { PointerAt(pointerId, -1); }

    // ---------------------------------------------------------------- 음

    /// <summary>음이 지금 눌려 있는가 (키 · 마우스 · 터치 어느 것이든).</summary>
    public bool IsDown(int note) { return note >= 0 && note < 128 && noteCount[note] > 0; }

    private void Press(int n)
    {
        if (noteCount[n]++ > 0) return;   // 키와 마우스가 같은 음: 한 번만
        var on = MidiInstrumentTables.NoteOn(Channel, n, Velocity);
        Send(on[0], on[1], on[2]);
        var p = new PlayedNote { Note = n, Start = Now, End = double.NaN, Drum = Drums, Velocity = Velocity };
        lock (history)
        {
            history.Add(p);
            open[n] = p;
            double old = Now - HistorySeconds;
            int cut = 0;
            while (cut < history.Count && !double.IsNaN(history[cut].End) && history[cut].End < old) cut++;
            if (cut > 0) history.RemoveRange(0, cut);
        }
        NoteChanged?.Invoke(n, true);
    }

    private void Release(int n)
    {
        if (noteCount[n] <= 0) return;
        if (--noteCount[n] > 0) return;
        var off = MidiInstrumentTables.NoteOff(Channel, n);
        Send(off[0], off[1], off[2]);
        lock (history)
        {
            if (open[n] != null) open[n].End = Now;
            open[n] = null;
        }
        NoteChanged?.Invoke(n, false);
    }

    /// <summary>누른 것을 모두 뗀다 (창이 초점을 잃을 때 · 모드를 바꿀 때).</summary>
    public void ReleaseAll()
    {
        keyNote.Clear();
        pointerNote.Clear();
        for (int n = 0; n < 128; n++)
            if (noteCount[n] > 0) { noteCount[n] = 1; Release(n); }
        if (Sustain) SetSustain(false);
    }

    // ---------------------------------------------------------------- 악보 기록

    /// <summary>친 음 하나 (초 = <see cref="Now"/> 기준). End = NaN이면 아직 누르고 있음.</summary>
    public sealed class PlayedNote
    {
        public int Note;
        public double Start, End;
        public bool Drum;
        public int Velocity;
    }

    /// <summary>기록을 남기는 시간 (초).</summary>
    public const double HistorySeconds = 60;

    /// <summary>지금 시각 (초, 이 판을 만든 뒤).</summary>
    public double Now { get { return clock.Elapsed.TotalSeconds; } }

    /// <summary>최근 seconds초 안에 울린 음 (복사본, 오래된 것부터).</summary>
    public List<PlayedNote> History(double seconds)
    {
        double from = Now - seconds;
        var l = new List<PlayedNote>();
        lock (history)
            foreach (var p in history)
                if (double.IsNaN(p.End) || p.End >= from) l.Add(new PlayedNote { Note = p.Note, Start = p.Start, End = p.End, Drum = p.Drum, Velocity = p.Velocity });
        return l;
    }

    public void ClearHistory() { lock (history) { history.Clear(); Array.Clear(open, 0, open.Length); } }

    // ---------------------------------------------------------------- 이름

    /// <summary>"C4" · "F#3" (60 = C4).</summary>
    public static string NoteName(int n) { return NoteHelper.Name(n); }

    /// <summary>건반 표시용 드럼 짧은 이름 (GM 35~81), 없으면 null.</summary>
    public static string DrumShortName(int note) { return note >= 35 && note < 35 + DrumShort.Length ? DrumShort[note - 35] : null; }

    /// <summary>GM 드럼 이름 (MidiInstrumentTables.GmDrums), 없으면 "".</summary>
    public static string DrumName(int note) { return MidiInstrumentTables.GmDrumName(note); }

    /// <summary>지금 들리는 음 이름 (정보 줄): 드럼이면 드럼 이름.</summary>
    public string Describe(int note) { return Drums ? (DrumName(note).Length > 0 ? DrumName(note) : "Key " + note) + " (" + note + ")" : NoteName(note) + " (" + note + ")"; }

    // ---------------------------------------------------------------- 오선 위치 (화면 공용)

    private static readonly int[] StepOf = { 0, 0, 1, 1, 2, 3, 3, 4, 4, 5, 5, 6 };

    /// <summary>
    /// 오선 자리: 가운데 도(C4 = 60) = 0, 한 칸(줄 · 사이) 위로 +1. 검은 건반은 아래 흰 음 자리 + 올림표(sharp).
    /// 높은음자리표 줄 = 2 4 6 8 10 (E4 G4 B4 D5 F5), 낮은음자리표 줄 = −2 −4 −6 −8 −10 (A3 F3 D3 B2 G2).
    /// </summary>
    public static int StaffStep(int note, bool drum, out bool sharp)
    {
        if (drum) { sharp = false; return DrumStaffStep(note); }
        return StaffStep(note, out sharp);
    }

    /// <summary>
    /// 드럼 악보 자리 (높은음자리표 오선, 흔한 드럼 기보): 킥 = F4, 스네어 = C5, 탐 = E5 · D5 · A4 · G4, 하이햇 = G5 위,
    /// 페달 하이햇 = D4 아래, 라이드 = F5, 크래시 = A5, 나머지 타악기 = 가운데 줄(B4) 언저리.
    /// </summary>
    public static int DrumStaffStep(int note)
    {
        switch (note)
        {
            case 35: case 36: return 3;            // 킥 F4
            case 37: return 7;                      // 사이드 스틱 (스네어 자리)
            case 38: case 40: case 39: return 7;    // 스네어 · 클랩 C5
            case 41: return 4;                      // 낮은 플로어 탐 G4
            case 43: return 5;                      // 높은 플로어 탐 A4
            case 45: case 47: return 8;             // 로우 · 로우미드 탐 D5
            case 48: case 50: return 9;             // 하이미드 · 하이 탐 E5
            case 42: case 46: return 11;            // 하이햇 G5
            case 44: return 1;                      // 페달 하이햇 D4
            case 49: case 57: case 52: case 55: return 12;   // 크래시 · 차이나 · 스플래시 A5
            case 51: case 59: case 53: return 10;   // 라이드 F5
        }
        return 5 + note % 3;   // 라틴 · 효과 타악기: 가운데 줄 언저리 (A4 · B4 · C5)
    }

    public static int StaffStep(int note, out bool sharp)
    {
        int pc = ((note % 12) + 12) % 12;
        sharp = NoteHelper.IsBlack(note);
        int octave = (int)Math.Floor(note / 12.0) - 5;   // 60 → 0
        return octave * 7 + StepOf[pc];
    }
}
