using System;
using System.Linq;
using AdlibComposer.Audio;
using AdlibComposer.Formats;

namespace AdlibComposer.SelfTest;

/// <summary>GXSCC 방식 "8-bit" MIDI 신디 (<see cref="ChipMidiSynth"/>: SCC+ 15음 + PSG 드럼) · MidiPlayer · 엔진 연결.</summary>
public static class ChipMidiTests
{
    private const int Rate = ChipMidiSynth.Rate;

    private static MidiEvent Ev(int tick, int status, int d1, int d2 = 0) { return new MidiEvent { Tick = tick, Status = (byte)status, Data1 = (byte)d1, Data2 = (byte)d2 }; }

    private static MidiSong Song(params MidiEvent[] events)
    {
        var s = new MidiSong { Division = 96 };
        s.Events.AddRange(events);
        s.Events.Add(Ev(96 * 8, 0x80, 0));
        s.Finish();
        return s;
    }

    private static MidiPlayer Player(MidiSong s, PlaybackOptions o = null)
    {
        var p = new MidiPlayer(new OplChip(true)) { Synth = MidiSynth.Chip };
        p.Start(s, 0, o);
        return p;
    }

    /// <summary>n개 샘플: RMS와 0 교차 수 (앞 skip개는 버림).</summary>
    private static void Measure(MidiPlayer p, int skip, int n, out double rms, out int crossings)
    {
        for (int i = 0; i < skip; i++) { p.Step(); p.GenerateChip(out _, out _); }
        double sq = 0; crossings = 0; int prev = 0;
        for (int i = 0; i < n; i++)
        {
            p.Step();
            p.GenerateChip(out double l, out _);
            sq += l * l;
            int sign = l > 1 ? 1 : l < -1 ? -1 : 0;
            if (sign != 0 && prev != 0 && sign != prev) crossings++;
            if (sign != 0) prev = sign;
        }
        rms = Math.Sqrt(sq / n);
    }

    public static void Run(Action<string, bool, string> check)
    {
        // 베이스(프로그램 32) A3 = 220Hz, 0.5초 재기
        var bass = Song(Ev(0, 0xC0, 32), Ev(0, 0x90, 57, 120), Ev(96 * 4, 0x80, 57));
        var p = Player(bass);
        check("8-bit: player uses chip synth at 44100 Hz", p.ActiveSynth == MidiSynth.Chip && p.Rate == Rate, p.ActiveSynth + " " + p.Rate);
        Measure(p, Rate / 20, Rate / 2, out double rms, out int cross);
        check("8-bit bass A3 ≈ 220 Hz (SCC divider)", Math.Abs(cross - 220) < 4, cross.ToString());
        check("8-bit note is audible", rms > 500, rms.ToString("0"));
        check("8-bit uses one SCC voice", p.ChipActiveTones == 1, p.ChipActiveTones.ToString());

        // 키 +12 · 벤드 +2반음
        p = Player(bass, new PlaybackOptions { Transpose = 12 });
        Measure(p, Rate / 20, Rate / 2, out _, out int crossUp);
        check("8-bit transpose +12 → ≈ 440 Hz", Math.Abs(crossUp - 440) < 6, crossUp.ToString());
        var bent = Song(Ev(0, 0xC0, 32), Ev(0, 0xE0, 0x7F, 0x7F), Ev(0, 0x90, 57, 120));
        p = Player(bent);
        Measure(p, Rate / 20, Rate / 2, out _, out int crossBend);
        check("8-bit pitch bend +2 → ≈ 247 Hz", Math.Abs(crossBend - 246.9) < 5, crossBend.ToString());

        // 볼륨 CC7 64 → 작아진다 (GM 곡선, 4비트)
        var quiet = Song(Ev(0, 0xC0, 32), Ev(0, 0xB0, 7, 64), Ev(0, 0x90, 57, 120));
        p = Player(quiet);
        Measure(p, Rate / 20, Rate / 2, out double rmsQuiet, out _);
        check("8-bit CC7 64 is quieter", rmsQuiet < rms * 0.6 && rmsQuiet > 0, (rmsQuiet / rms).ToString("0.00"));

        // 채널 끄기
        var o = new PlaybackOptions();
        o.VoiceMute[0] = true;
        p = Player(bass, o);
        Measure(p, Rate / 20, Rate / 4, out double rmsMuted, out _);
        check("8-bit muted channel is silent", rmsMuted < 20, rmsMuted.ToString("0"));

        // 노트 오프 → 릴리스 뒤 조용
        var shortNote = Song(Ev(0, 0xC0, 32), Ev(0, 0x90, 57, 120), Ev(24, 0x80, 57));   // 0.125초
        p = Player(shortNote);
        Measure(p, Rate / 2, Rate / 4, out double rmsAfter, out _);
        check("8-bit note off releases to silence", rmsAfter < 50 && p.ChipActiveTones == 0, rmsAfter.ToString("0"));

        // 서스테인 페달: 노트 오프 뒤에도 울린다
        var held = Song(Ev(0, 0xC0, 32), Ev(0, 0xB0, 64, 127), Ev(0, 0x90, 57, 120), Ev(24, 0x80, 57));
        p = Player(held);
        Measure(p, Rate / 2, Rate / 4, out double rmsHeld, out _);
        check("8-bit sustain pedal holds the note", rmsHeld > 300 && p.ChipActiveTones == 1, rmsHeld.ToString("0"));

        // 동시에 20음 → SCC+ 세 개 = 15음까지
        var chord = new MidiEvent[21];
        chord[0] = Ev(0, 0xC0, 16);
        for (int i = 0; i < 20; i++) chord[i + 1] = Ev(0, 0x90, 40 + i * 2, 100);
        p = Player(Song(chord));
        Measure(p, 100, 100, out _, out _);
        check("8-bit polyphony capped at 15 SCC voices", p.ChipActiveTones == ChipMidiSynth.ToneVoices, p.ChipActiveTones.ToString());

        // 드럼 (채널 10): 킥 · 스네어 · 하이햇 → PSG 3채널, 곧 사라진다
        var kit = Song(Ev(0, 0x99, 36, 120), Ev(0, 0x99, 38, 120), Ev(0, 0x99, 42, 120));
        p = Player(kit);
        Measure(p, 0, Rate / 20, out double rmsDrum, out _);
        check("8-bit drums play on PSG (3 voices)", p.ChipActiveDrums == 3 && rmsDrum > 300 && p.ChipActiveTones == 0, p.ChipActiveDrums + " " + rmsDrum.ToString("0"));
        Measure(p, Rate / 2, 100, out _, out _);
        check("8-bit drums decay and free their voices", p.ChipActiveDrums == 0, p.ChipActiveDrums.ToString());

        // GS 드럼 파트로 바뀐 채널 2도 PSG 드럼
        var part = Song(new MidiEvent { Tick = 0, Status = 0xF0, SysEx = MidiSysEx.GsReset },
            new MidiEvent { Tick = 0, Status = 0xF0, SysEx = MidiSysEx.GsData(0x40, 0x12, 0x15, 1) }, Ev(1, 0x91, 38, 120));
        p = Player(part);
        Measure(p, Rate / 50, 10, out _, out _);
        check("8-bit GS rhythm part channel uses PSG drums", p.ChipActiveDrums == 1 && p.ChipActiveTones == 0, p.ChipActiveDrums + " / " + p.ChipActiveTones);

        // 엔진 연결
        using (var engine = new AudioEngine { MidiSynth = MidiSynth.Chip })
        {
            engine.PlayMidi(bass);
            var buf = new short[Rate / 2];
            engine.Render(buf, buf.Length);
            double sq = 0;
            for (int i = Rate / 10; i < buf.Length; i++) sq += (double)buf[i] * buf[i];
            double er = Math.Sqrt(sq / (buf.Length - Rate / 10));
            check("AudioEngine plays MIDI with 8-bit chip synth", engine.ActiveMidiSynth == MidiSynth.Chip && er > 500, er.ToString("0"));
            engine.Stop();
        }
        PsgOnly(check, bass);
        Styles(check);
        Brr(check);
        Encoders(check);
        RealLoudness(check);
        GameVoices(check);
    }

    /// <summary>
    /// C12 (v4.0.11): 칩 기록 곡의 FM 음색을 뽑아 GM 16갈래로 (<see cref="FmVoiceHarvest"/>), 파일 왕복, FM 풍이 그 음색을 쓰는지.
    /// 만든 VGM: YM2151 채널 0 = 낮은 음 (베이스, 사라지는 음색), 채널 1 = 오르간 (알고리즘 7, 머무는 음색), 둘 다 여러 번 누름.
    /// </summary>
    private static void GameVoices(Action<string, bool, string> check)
    {
        var w = new VgmWriter();
        w.SetClock(VgmWriter.ClockYm2151, 3579545);
        void Voice(int ch, int con, int mul, int tl0, int ar, int d1r, int d2r, int sl)
        {
            w.Write(0x54, 0x20 + ch, 0xC0 | con);
            for (int sl8 = 0; sl8 < 4; sl8++)
            {
                int r = sl8 * 8 + ch;
                w.Write(0x54, 0x40 + r, mul);
                w.Write(0x54, 0x60 + r, sl8 == 3 || con == 7 ? tl0 : 30);
                w.Write(0x54, 0x80 + r, ar);
                w.Write(0x54, 0xA0 + r, d1r);
                w.Write(0x54, 0xC0 + r, d2r);
                w.Write(0x54, 0xE0 + r, sl << 4 | 7);
            }
        }
        Voice(0, 0x28 | 4, 1, 10, 31, 12, 6, 5);   // FB 5 · 알고리즘 4: 사라지는 베이스
        Voice(1, 7, 2, 12, 31, 0, 0, 0);           // 알고리즘 7: 오르간
        for (int i = 0; i < 8; i++)
        {
            w.Write(0x54, 0x28, 0x1A); w.Write(0x54, 0x28 + 1, 0x4A);   // ch0 KC 1A (낮음), ch1 KC 4A (A4)
            w.Write(0x54, 0x08, 0x78); w.Write(0x54, 0x08, 0x79);
            w.Wait(VgmSong.Rate / 4);
            w.Write(0x54, 0x08, 0x00); w.Write(0x54, 0x08, 0x01);
            w.Wait(VgmSong.Rate / 20);
        }
        var v = VgmFormat.Read(w.ToArray());
        var found = FmVoiceHarvest.Collect(v);
        var bank = FmVoiceHarvest.FromVgm(v, "test");
        check("C12: harvest finds the 2 distinct YM2151 voices, 8 notes each", found != null && found.Count == 2 && found.All(f => f.Notes == 8),
            found == null ? "null" : string.Join(", ", found.Select(f => f.Patch.Alg + ":" + f.Notes + "@" + f.MeanNote.ToString("0"))));
        bool bassOk = bank != null && bank.Patches[4] != null && bank.Patches[4].Alg == 4 && bank.Patches[4].MeanNote < 50;
        bool organOk = bank != null && bank.Patches[2] != null && bank.Patches[2].Alg == 7;
        check("C12: all 16 GM families filled, bass = low decaying voice, organ = algorithm 7", bank != null && bank.Count == 16 && bassOk && organOk,
            bank == null ? "null" : "count " + bank.Count + " bass alg " + bank.Patches[4]?.Alg + " note " + bank.Patches[4]?.MeanNote.ToString("0") + " organ alg " + bank.Patches[2]?.Alg);
        check("C12: carrier TL normalized (loudest carrier = 0)", bank != null && bank.Patches[2].Ops.All(o => o.Tl == 0), bank == null ? "" : string.Join(",", bank.Patches[2].Ops.Select(o => o.Tl)));

        // 파일 왕복
        string path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "fmopl-c12-" + Guid.NewGuid().ToString("N") + FmVoiceBank.Extension);
        try
        {
            bank.Save(path);
            var back = FmVoiceBank.Load(path);
            bool same = back.Name == "test" && Enumerable.Range(0, 16).All(f => back.Patches[f].Key() == bank.Patches[f].Key()) && back.Distinct == 2;
            check("C12: .fmv save → load keeps every family voice", same, back.Name + " " + back.Count);
        }
        finally { try { System.IO.File.Delete(path); } catch (Exception) { } }

        // 음색 없는 곡 (PSG만) → null
        var w2 = new VgmWriter();
        w2.SetClock(VgmWriter.ClockSn76489, 3579545);
        w2.Write(0x50, 0x90); w2.Wait(1000);
        check("C12: song without FM voices → no bank", FmVoiceHarvest.FromVgm(VgmFormat.Read(w2.ToArray())) == null, "");

        // FM 풍이 게임 음색을 쓰는가: 메가드라이브 · X68000 · PC-98에서 피아노 (갈래 0) 소리가 달라지고, null이면 기본과 같아진다
        var one = Song(Ev(0, 0xC0, 0), Ev(0, 0x90, 60, 110), Ev(96 * 2, 0x80, 60));
        var organBank = new FmVoiceBank { Name = "organ" };
        for (int f = 0; f < 16; f++) organBank.Patches[f] = bank.Patches[2].Clone();   // 모든 갈래 = 오르간
        var diffs = new System.Collections.Generic.List<string>();
        foreach (var cs in new[] { ChipSound.MegaDrive, ChipSound.X68000, ChipSound.Pc98, ChipSound.Cps1 })
        {
            double[] Run(FmVoiceBank b)
            {
                var pl = new MidiPlayer(new OplChip(true)) { Synth = MidiSynth.Chip, ChipSound = cs, GameVoices = b };
                pl.Start(one, 0, null);
                var outp = new double[Rate / 4];
                for (int i = 0; i < Rate / 10; i++) { pl.Step(); pl.GenerateChip(out _, out _); }
                for (int i = 0; i < outp.Length; i++) { pl.Step(); pl.GenerateChip(out outp[i], out _); }
                return outp;
            }
            var def = Run(null); var game = Run(organBank); var again = Run(null);
            double diff = 0, rmsG = 0; bool same = true;
            for (int i = 0; i < def.Length; i++) { diff += Math.Abs(def[i] - game[i]); rmsG += game[i] * game[i]; same &= def[i] == again[i]; }
            rmsG = Math.Sqrt(rmsG / def.Length);
            if (!(diff / def.Length > 50 && rmsG > 300 && same)) diffs.Add(ChipMidiSynth.Key(cs) + " diff " + (diff / def.Length).ToString("0") + " rms " + rmsG.ToString("0") + " sameNull " + same);
        }
        check("C12: FM styles play the game voices (md · x68k · pc98 · cps1), null = default again", diffs.Count == 0, string.Join("; ", diffs));

        // 실제 곡 (있으면): Golden Axe GYM (YM2612)
        string inc = null;
        for (var dir = new System.IO.DirectoryInfo(System.IO.Directory.GetCurrentDirectory()); dir != null && inc == null; dir = dir.Parent)
            if (System.IO.Directory.Exists(System.IO.Path.Combine(dir.FullName, "_incoming"))) inc = System.IO.Path.Combine(dir.FullName, "_incoming");
        string gym = System.IO.Path.Combine(inc ?? "", "VGM", "Golden Axe - 1", "01 - Golden Axe 1 - Wilderness.gym");
        if (!System.IO.File.Exists(gym)) { check("SKIP real game voices (Golden Axe GYM not found)", true, ""); return; }
        var real = FmVoiceHarvest.FromVgm(ChipSongs.Load(gym), "Golden Axe");
        check("C12: real YM2612 song (Golden Axe GYM) yields a full bank", real != null && real.Count == 16 && real.Distinct >= 3, real == null ? "null" : "distinct " + real.Distinct);
    }

    /// <summary>8-bit PSG (PSG만): 사각파 6음, 드럼은 같은 PSG 방식, 볼륨은 dB 단계.</summary>
    private static void PsgOnly(Action<string, bool, string> check, MidiSong bass)
    {
        check("PSG volume: 1.0 → 15, −6 dB → 13, 0 → 0", ChipMidiSynth.PsgVolume(1) == 15 && ChipMidiSynth.PsgVolume(0.5) == 13 && ChipMidiSynth.PsgVolume(0) == 0,
            ChipMidiSynth.PsgVolume(0.5).ToString());
        MidiPlayer Psg(MidiSong s, PlaybackOptions o = null)
        {
            var p = new MidiPlayer(new OplChip(true)) { Synth = MidiSynth.Chip, ChipSound = ChipSound.Psg };
            p.Start(s, 0, o);
            return p;
        }
        var q = Psg(bass);
        Measure(q, Rate / 20, Rate / 2, out double rms, out int cross);
        check("8-bit PSG: bass A3 ≈ 220 Hz (PSG divider)", Math.Abs(cross - 220) < 4, cross.ToString());
        check("8-bit PSG: audible, one voice", rms > 500 && q.ChipActiveTones == 1, rms.ToString("0"));
        q = Psg(bass, new PlaybackOptions { Transpose = 12 });
        Measure(q, Rate / 20, Rate / 2, out _, out int up);
        check("8-bit PSG: transpose +12 → ≈ 440 Hz", Math.Abs(up - 440) < 6, up.ToString());

        var chord = new MidiEvent[11];
        chord[0] = Ev(0, 0xC0, 16);
        for (int i = 0; i < 10; i++) chord[i + 1] = Ev(0, 0x90, 48 + i * 3, 100);
        q = Psg(Song(chord));
        Measure(q, 100, 100, out _, out _);
        check("8-bit PSG: polyphony capped at 6 voices", q.ChipActiveTones == ChipMidiSynth.PsgToneVoices, q.ChipActiveTones.ToString());

        var kit = Song(Ev(0, 0x99, 36, 120), Ev(0, 0x99, 42, 120));
        q = Psg(kit);
        Measure(q, 0, Rate / 20, out double drumRms, out _);
        check("8-bit PSG: drums on PSG", q.ChipActiveDrums == 2 && drumRms > 200, q.ChipActiveDrums + " " + drumRms.ToString("0"));

        var o = new PlaybackOptions();
        o.VoiceMute[0] = true;
        q = Psg(bass, o);
        Measure(q, Rate / 20, Rate / 4, out double muted, out _);
        check("8-bit PSG: muted channel is silent", muted < 20, muted.ToString("0"));

        using (var engine = new AudioEngine { MidiSynth = MidiSynth.Chip, MidiChipSound = ChipSound.Psg })
        {
            engine.PlayMidi(bass);
            var buf = new short[Rate / 2];
            engine.Render(buf, buf.Length);
            double sq = 0;
            for (int i = Rate / 10; i < buf.Length; i++) sq += (double)buf[i] * buf[i];
            check("AudioEngine plays MIDI with 8-bit PSG", Math.Sqrt(sq / (buf.Length - Rate / 10)) > 500 && engine.MidiChipSound == ChipSound.Psg, "");
        }
    }

    /// <summary>
    /// 다른 풍 (FM-PAC · PC엔진 · NES): 음높이 (플루트 / 베이스 A3 ≈ 220Hz), 최대 음 수, 드럼, 같은 화음의 크기가 PSG + SCC와 비슷한가.
    /// </summary>
    private static void Styles(Action<string, bool, string> check)
    {
        MidiPlayer With(ChipSound sound, MidiSong s)
        {
            var p = new MidiPlayer(new OplChip(true)) { Synth = MidiSynth.Chip, ChipSound = sound };
            p.Start(s, 0, null);
            return p;
        }
        var chordEv = new System.Collections.Generic.List<MidiEvent> { Ev(0, 0xC0, 0), Ev(0, 0xC1, 32) };
        foreach (int n in new[] { 60, 64, 67, 72 }) chordEv.Add(Ev(0, 0x90, n, 100));
        chordEv.Add(Ev(0, 0x91, 36, 100));
        var chord = Song(chordEv.ToArray());
        var p0 = With(ChipSound.PsgScc, chord);
        Measure(p0, Rate / 10, Rate / 2, out double refRms, out _);
        var many = new MidiEvent[ChipMidiSynth.MaxTones + 1];   // 가장 큰 풍 (OPL4 18음)보다 많이
        many[0] = Ev(0, 0xC0, 16);
        for (int i = 0; i < ChipMidiSynth.MaxTones; i++) many[i + 1] = Ev(0, 0x90, 40 + i * 3, 100);
        var kit = Song(Ev(0, 0x99, 36, 120), Ev(0, 0x99, 38, 120), Ev(0, 0x99, 42, 120));

        var styleList = new System.Collections.Generic.List<(ChipSound, int, int)> { (ChipSound.FmPac, 73, ChipMidiSynth.FmPacVoices), (ChipSound.Pce, 32, ChipMidiSynth.PceVoices), (ChipSound.Nes, 32, ChipMidiSynth.NesVoices), (ChipSound.MegaDrive, 73, ChipMidiSynth.MegaDriveVoices), (ChipSound.GameBoy, 32, ChipMidiSynth.GameBoyVoices), (ChipSound.Snes, 73, ChipMidiSynth.SnesVoices), (ChipSound.X68000, 73, ChipMidiSynth.X68000Voices), (ChipSound.Pc98, 73, ChipMidiSynth.Pc98Voices), (ChipSound.NeoGeo, 73, ChipMidiSynth.NeoGeoVoices) };
        // v3.0.5~ 풍: 표에 없는 나머지 모두 (음 수는 신디에서)
        foreach (ChipSound s in Enum.GetValues(typeof(ChipSound)))
            if (s != ChipSound.PsgScc && s != ChipSound.Psg && !styleList.Exists(x => x.Item1 == s)) styleList.Add((s, 73, ChipMidiSynth.VoicesOf(s)));
        foreach (var (sound, prog, voices) in styleList)
        {
            string name = ChipMidiSynth.Label(sound);
            var one = Song(Ev(0, 0xC0, prog), Ev(0, 0x90, 57, 120), Ev(96 * 4, 0x80, 57));
            var p = With(sound, one);
            Measure(p, Rate / 10, Rate / 2, out double rms, out int cross);
            check(name + ": A3 (program " + prog + ") ≈ 220 Hz, audible", Math.Abs(cross - 220) < 8 && rms > 300, cross + " crossings, rms " + rms.ToString("0"));
            p = With(sound, Song(many));
            Measure(p, 100, 100, out _, out _);
            check(name + ": polyphony capped at " + voices + " voices", p.ChipActiveTones == voices, p.ChipActiveTones.ToString());
            p = With(sound, kit);
            Measure(p, 0, Rate / 10, out double drumRms, out _);
            check(name + ": drums sound", drumRms > 200 && (sound == ChipSound.FmPac || sound == ChipSound.Pc98 || p.ChipActiveDrums >= 1), "rms " + drumRms.ToString("0") + ", drums " + p.ChipActiveDrums);
            p = With(sound, chord);
            Measure(p, Rate / 10, Rate / 2, out double chordRms, out _);
            double ratio = chordRms / refRms;
            check(name + ": chord loudness ≈ PSG + SCC", ratio > 0.6 && ratio < 1.6, chordRms.ToString("0") + " / " + refRms.ToString("0") + " = " + ratio.ToString("0.00"));
        }
        check("chip style keys round-trip (psg · chip · fmpac · pce · nes · md · gb · snes · x68k · pc98 · neogeo)",
            ChipMidiSynth.TryParse("fmpac", out var a) && a == ChipSound.FmPac && ChipMidiSynth.TryParse("NES", out var b) && b == ChipSound.Nes && ChipMidiSynth.TryParse("md", out var md) && md == ChipSound.MegaDrive && ChipMidiSynth.TryParse("gb", out var gbs) && gbs == ChipSound.GameBoy && ChipMidiSynth.TryParse("snes", out var sn) && sn == ChipSound.Snes && ChipMidiSynth.TryParse("x68k", out var x68) && x68 == ChipSound.X68000 && ChipMidiSynth.TryParse("pc98", out var p98) && p98 == ChipSound.Pc98 && ChipMidiSynth.TryParse("neogeo", out var neo) && neo == ChipSound.NeoGeo && ChipMidiSynth.TryParse("chip", out var c) && c == ChipSound.PsgScc && !ChipMidiSynth.TryParse("fm", out _), "");
        bool allKeys = true;
        foreach (ChipSound s in Enum.GetValues(typeof(ChipSound))) allKeys &= ChipMidiSynth.TryParse(ChipMidiSynth.Key(s), out var back) && back == s && Array.IndexOf(AdlibComposer.Player.JukeboxSession.ChipStyles, s) >= 0;
        check("every chip style: key round-trips and is in the style list", allKeys, "");
        // C11 (v4.0.10): 묶음 순서 목록 = 같은 풍들 (빠짐 · 겹침 없음), 묶음끼리 붙어 있고 (머리글 셋), 가정용 → 컴퓨터 → 아케이드
        var grouped = AdlibComposer.Player.JukeboxSession.ChipStylesGrouped;
        var plain = AdlibComposer.Player.JukeboxSession.ChipStyles;
        bool sameSet = grouped.Length == plain.Length && grouped.Distinct().Count() == grouped.Length && plain.All(x => Array.IndexOf(grouped, x) >= 0);
        int heads = 0, lastGroup = -1; bool ordered = true;
        for (int i = 0; i < grouped.Length; i++)
        {
            int g = AdlibComposer.Player.JukeboxSession.GroupStartAt(i);
            if (g >= 0) { heads++; ordered &= g > lastGroup; lastGroup = g; }
            ordered &= ChipMidiSynth.GroupOf(grouped[i]) == lastGroup;
        }
        check("C11: grouped style list = same styles, 3 contiguous groups (consoles → computers → arcade)", sameSet && heads == ChipMidiSynth.GroupCount && ordered,
            "same " + sameSet + " heads " + heads + " ordered " + ordered);
        check("FM-PAC instruments: piano 3, e.guitar 15, synth bass 13, flute 4", ChipMidiSynth.OpllInstrument(0) == 3 && ChipMidiSynth.OpllInstrument(29) == 15 && ChipMidiSynth.OpllInstrument(38) == 13 && ChipMidiSynth.OpllInstrument(73) == 4, "");
    }

    /// <summary>OKI ADPCM (X68000 PDX) · ADPCM-A (YM2610): 사인을 인코딩해 칩과 같은 풀이로 되돌리면 거의 같은 모양.</summary>
    public static void Encoders(Action<string, bool, string> check)
    {
        var pcm = new short[2000];
        for (int i = 0; i < pcm.Length; i++) pcm[i] = (short)(Math.Sin(2 * Math.PI * i / 40.0) * 20000 * Math.Exp(-i / 1500.0));
        var pdxBytes = ChipMidiSynth.EncodeOkiAdpcm(pcm);
        var pdx = new byte[768 + pdxBytes.Length];
        pdx[3] = 0; pdx[2] = 3; pdx[7] = (byte)pdxBytes.Length; pdx[6] = (byte)(pdxBytes.Length >> 8);
        Array.Copy(pdxBytes, 0, pdx, 768, pdxBytes.Length);
        var dec = new MdxPdx(pdx).Data[0];
        double err = 0;
        for (int i = 200; i < pcm.Length; i++) err = Math.Max(err, Math.Abs(dec[i] - pcm[i]));
        check("OKI ADPCM encode → PDX decode ≈ input (after 200 samples)", dec.Length == pcm.Length && err < 2500, "max error " + err.ToString("0"));
        var a = ChipMidiSynth.EncodeAdpcmA(pcm);
        int[] steps = { 16, 17, 19, 21, 23, 25, 28, 31, 34, 37, 41, 45, 50, 55, 60, 66, 73, 80, 88, 97, 107, 118, 130, 143, 157, 173, 190, 209, 230, 253, 279, 307, 337, 371, 408, 449, 494, 544, 598, 658, 724, 796, 876, 963, 1060, 1166, 1282, 1411, 1552 };
        int[] inc = { -1, -1, -1, -1, 2, 5, 7, 9 };
        int acc = 0, idx = 0;
        err = 0;
        for (int i = 0; i < pcm.Length; i++)
        {
            int n = (i & 1) == 0 ? a[i / 2] >> 4 : a[i / 2] & 15;
            int d = (2 * (n & 7) + 1) * steps[idx] / 8;
            if ((n & 8) != 0) d = -d;
            acc = (acc + d) & 0xFFF;
            idx = Math.Max(0, Math.Min(48, idx + inc[n & 7]));
            if (i >= 200) err = Math.Max(err, Math.Abs(((short)(acc << 4)) - pcm[i]));
        }
        check("ADPCM-A encode: 256-byte blocks, decode ≈ input", a.Length % 256 == 0 && a.Length >= 1000 && err < 2500, "max error " + err.ToString("0"));
        // OKIM6295: 위 니블 먼저, 12비트 신호 (칩 ROM 구절 표 뒤)
        var okiRom = ChipMidiSynth.EncodeOki6295(pcm);
        int sig = 0, st = 0;
        err = 0;
        for (int i = 0; i < pcm.Length; i++)
        {
            int n = (i & 1) == 0 ? okiRom[i / 2] >> 4 : okiRom[i / 2] & 15;
            int ss = (int)Math.Floor(16.0 * Math.Pow(1.1, st));
            int diff = ss >> 3;
            if ((n & 1) != 0) diff += ss >> 2;
            if ((n & 2) != 0) diff += ss >> 1;
            if ((n & 4) != 0) diff += ss;
            sig = Math.Max(-2048, Math.Min(2047, sig + ((n & 8) != 0 ? -diff : diff)));
            st = Math.Max(0, Math.Min(48, st + new[] { -1, -1, -1, -1, 2, 4, 6, 8 }[n & 7]));
            if (i >= 200) err = Math.Max(err, Math.Abs(sig * 16 - pcm[i]));
        }
        check("OKIM6295 encode: decode ≈ input", okiRom.Length == pcm.Length / 2 && err < 2500, "max error " + err.ToString("0"));
    }

    /// <summary>BRR: 사인 한 주기를 바꿔 풀면 거의 같은 모양 (필터 0, 반복 표시).</summary>
    public static void Brr(Action<string, bool, string> check)
    {
        var pcm = new short[32];
        for (int i = 0; i < 32; i++) pcm[i] = (short)(Math.Sin(2 * Math.PI * i / 32) * 20000);
        var b = ChipMidiSynth.EncodeBrr(pcm, true);
        double err = 0;
        for (int blk = 0; blk < 2; blk++)
        {
            int shift = b[blk * 9] >> 4;
            for (int i = 0; i < 16; i++)
            {
                int by = b[blk * 9 + 1 + i / 2], nib = (i & 1) == 0 ? by >> 4 : by & 15;
                int s = ((((nib ^ 8) - 8) << shift) >> 1) * 2;   // DSP는 푼 값을 ×2
                err = Math.Max(err, Math.Abs(s - pcm[blk * 16 + i]));
            }
        }
        check("BRR encode: 2 blocks, END + LOOP on last, error < 1/8 of peak", b.Length == 18 && (b[9] & 3) == 3 && (b[0] & 3) == 0 && err < 2500, "max error " + err);
    }

    /// <summary>_incoming의 MIDI 곡: 8-bit와 FM의 크기가 비슷한가 (앞 20초 RMS).</summary>
    private static void RealLoudness(Action<string, bool, string> check)
    {
        string dir = SopTests.FindDir("_incoming");
        string res = SopTests.FindDir(System.IO.Path.Combine("src", "AdlibComposer.App", "Defaults", "resource"));
        if (dir == null || res == null) { Console.WriteLine("SKIP  8-bit loudness vs FM (no _incoming MIDI)"); return; }
        InstrumentBankHolder.Load(res, out var gm);
        foreach (var path in System.IO.Directory.GetFiles(dir, "*.mid"))
        {
            var song = MidiFiles.Load(path);
            double fm = Render(song, MidiSynth.Fm, gm), chip = Render(song, MidiSynth.Chip, gm), psg = Render(song, MidiSynth.Chip, gm, ChipSound.Psg);
            double ratio = fm > 0 ? chip / fm : 0, ratioPsg = fm > 0 ? psg / fm : 0;
            check("8-bit loudness ≈ FM: " + System.IO.Path.GetFileName(path), ratio > 0.5 && ratio < 2.0, "chip " + chip.ToString("0") + " / fm " + fm.ToString("0") + " = " + ratio.ToString("0.00"));
            check("8-bit PSG loudness ≈ FM: " + System.IO.Path.GetFileName(path), ratioPsg > 0.5 && ratioPsg < 2.0, "psg " + psg.ToString("0") + " / fm " + fm.ToString("0") + " = " + ratioPsg.ToString("0.00"));
            foreach (var style in new[] { ChipSound.FmPac, ChipSound.Pce, ChipSound.Nes, ChipSound.MegaDrive, ChipSound.GameBoy, ChipSound.Snes, ChipSound.X68000, ChipSound.Pc98, ChipSound.NeoGeo })
            {
                double r = fm > 0 ? Render(song, MidiSynth.Chip, gm, style) / fm : 0;
                check(ChipMidiSynth.Label(style) + " loudness ≈ FM: " + System.IO.Path.GetFileName(path), r > 0.4 && r < 2.0, r.ToString("0.00"));
            }
        }
    }

    private static double Render(MidiSong s, MidiSynth synth, GmBank bank, ChipSound sound = ChipSound.PsgScc)
    {
        using (var e = new AudioEngine { MidiBank = bank, MidiSynth = synth, MidiChipSound = sound })
        {
            e.PlayMidi(s);
            var buf = new short[Rate * 20];
            e.Render(buf, buf.Length);
            double sq = 0;
            foreach (var v in buf) sq += (double)v * v;
            return Math.Sqrt(sq / buf.Length);
        }
    }

    private static class InstrumentBankHolder
    {
        public static void Load(string resDir, out GmBank bank)
        {
            string op2 = System.IO.Path.Combine(resDir, "GENMIDI.OP2");
            if (System.IO.File.Exists(op2)) { bank = GmBank.LoadOp2(op2); return; }
            using (var fs = System.IO.File.OpenRead(System.IO.Path.Combine(resDir, "STANDARD.BNK"))) bank = GmBank.FromBank(new BnkFormat().Read(fs));
        }
    }
}
