using System;

namespace AdlibComposer.Formats;

// AdPlug a2m-v2.cpp (Dmitry Smagin, Stanislav Baranec — AdLib Tracker II 원본 FreePascal에서) — LGPL 2.1을 옮긴 것 (이 파일들도 LGPL 2.1).
// 원본 C 구조체 (FreePascal 배치)는 바이트 배열 + 접근 함수로 옮겼다. 이 파일 = 자료 구조 · 칩 쓰기 · 음량 · 악기 · 음 내기.

/// <summary>A2M 판 9~14 · A2T (AdLib Tracker II, OPL3 · 4op · 매크로 표). AdPlug a2m-v2.cpp.</summary>
public sealed partial class A2mV2Player : OplPlayer
{
    private const byte BYTE_NULL = 0xFF;
    private const int keyoff_flag = 0x80, fixed_note_flag = 0x90, pattern_loop_flag = 0xe0, pattern_break_flag = 0xf0;
    private const int MIN_IRQ_FREQ = 50, MAX_IRQ_FREQ = 1000;
    private const int FreqStart = 0x156, FreqEnd = 0x2ae, FreqRange = FreqEnd - FreqStart;

    private const int ef_Arpeggio = 0, ef_FSlideUp = 1, ef_FSlideDown = 2, ef_TonePortamento = 3, ef_Vibrato = 4, ef_TPortamVolSlide = 5,
        ef_VibratoVolSlide = 6, ef_FSlideUpFine = 7, ef_FSlideDownFine = 8, ef_SetModulatorVol = 9, ef_VolSlide = 10, ef_PositionJump = 11,
        ef_SetInsVolume = 12, ef_PatternBreak = 13, ef_SetTempo = 14, ef_SetSpeed = 15, ef_TPortamVSlideFine = 16, ef_VibratoVSlideFine = 17,
        ef_SetCarrierVol = 18, ef_SetWaveform = 19, ef_VolSlideFine = 20, ef_RetrigNote = 21, ef_Tremolo = 22, ef_Tremor = 23,
        ef_ArpggVSlide = 24, ef_ArpggVSlideFine = 25, ef_MultiRetrigNote = 26, ef_FSlideUpVSlide = 27, ef_FSlideDownVSlide = 28,
        ef_FSlUpFineVSlide = 29, ef_FSlDownFineVSlide = 30, ef_FSlUpVSlF = 31, ef_FSlDownVSlF = 32, ef_FSlUpFineVSlF = 33,
        ef_FSlDownFineVSlF = 34, ef_Extended = 35, ef_Extended2 = 36, ef_SetGlobalVolume = 37, ef_SwapArpeggio = 38, ef_SwapVibrato = 39,
        ef_ForceInsVolume = 40, ef_Extended3 = 41, ef_ExtraFineArpeggio = 42, ef_ExtraFineVibrato = 43, ef_ExtraFineTremolo = 44,
        ef_SetCustomSpeedTab = 45, ef_GlobalFSlideUp = 46, ef_GlobalFSlideDown = 47, ef_GlobalFreqSlideUpXF = 48, ef_GlobalFreqSlideDnXF = 49;
    private const int ef_ex_SetTremDepth = 0, ef_ex_SetVibDepth = 1, ef_ex_SetAttckRateM = 2, ef_ex_SetDecayRateM = 3, ef_ex_SetSustnLevelM = 4,
        ef_ex_SetRelRateM = 5, ef_ex_SetAttckRateC = 6, ef_ex_SetDecayRateC = 7, ef_ex_SetSustnLevelC = 8, ef_ex_SetRelRateC = 9,
        ef_ex_SetFeedback = 10, ef_ex_SetPanningPos = 11, ef_ex_PatternLoop = 12, ef_ex_PatternLoopRec = 13, ef_ex_ExtendedCmd = 14,
        ef_ex_cmd_MKOffLoopDi = 0, ef_ex_cmd_MKOffLoopEn = 1, ef_ex_cmd_TPortaFKdis = 2, ef_ex_cmd_TPortaFKenb = 3, ef_ex_cmd_RestartEnv = 4,
        ef_ex_cmd_4opVlockOff = 5, ef_ex_cmd_4opVlockOn = 6, ef_ex_cmd_ForceBpmSld = 7, ef_ex_ExtendedCmd2 = 15,
        ef_ex_cmd2_RSS = 0, ef_ex_cmd2_ResetVol = 1, ef_ex_cmd2_LockVol = 2, ef_ex_cmd2_UnlockVol = 3, ef_ex_cmd2_LockVP = 4,
        ef_ex_cmd2_UnlockVP = 5, ef_ex_cmd2_VSlide_mod = 6, ef_ex_cmd2_VSlide_car = 7, ef_ex_cmd2_VSlide_def = 8, ef_ex_cmd2_LockPan = 9,
        ef_ex_cmd2_UnlockPan = 10, ef_ex_cmd2_VibrOff = 11, ef_ex_cmd2_TremOff = 12, ef_ex_cmd2_FVib_FGFS = 13, ef_ex_cmd2_FTrm_XFGFS = 14,
        ef_ex_cmd2_NoRestart = 15,
        ef_ex2_PatDelayFrame = 0, ef_ex2_PatDelayRow = 1, ef_ex2_NoteDelay = 2, ef_ex2_NoteCut = 3, ef_ex2_FineTuneUp = 4,
        ef_ex2_FineTuneDown = 5, ef_ex2_GlVolSlideUp = 6, ef_ex2_GlVolSlideDn = 7, ef_ex2_GlVolSlideUpF = 8, ef_ex2_GlVolSlideDnF = 9,
        ef_ex2_GlVolSldUpXF = 10, ef_ex2_GlVolSldDnXF = 11, ef_ex2_VolSlideUpXF = 12, ef_ex2_VolSlideDnXF = 13, ef_ex2_FreqSlideUpXF = 14,
        ef_ex2_FreqSlideDnXF = 15,
        ef_ex3_SetConnection = 0, ef_ex3_SetMultipM = 1, ef_ex3_SetKslM = 2, ef_ex3_SetTremoloM = 3, ef_ex3_SetVibratoM = 4,
        ef_ex3_SetKsrM = 5, ef_ex3_SetSustainM = 6, ef_ex3_SetMultipC = 7, ef_ex3_SetKslC = 8, ef_ex3_SetTremoloC = 9,
        ef_ex3_SetVibratoC = 10, ef_ex3_SetKsrC = 11, ef_ex3_SetSustainC = 12;
    private const int EFGR_ARPVOLSLIDE = 1, EFGR_FSLIDEVOLSLIDE = 2, EFGR_TONEPORTAMENTO = 3, EFGR_VIBRATO = 4, EFGR_TREMOLO = 5,
        EFGR_VIBRATOVOLSLIDE = 6, EFGR_PORTAVOLSLIDE = 7, EFGR_RETRIGNOTE = 8;

    private static readonly byte[] _panning = { 0x30, 0x10, 0x20 };
    private static readonly byte[] def_vibtrem_table = BuildDefVibtrem();
    private static byte[] BuildDefVibtrem()
    {
        byte[] one = { 0, 24, 49, 74, 97, 120, 141, 161, 180, 197, 212, 224, 235, 244, 250, 253, 255, 253, 250, 244, 235, 224, 212, 197, 180, 161, 141, 120, 97, 74, 49, 24 };
        var t = new byte[256];
        for (int i = 0; i < 256; i++) t[i] = one[i % 32];
        return t;
    }

    // ------------------------------------------------------------ 자료 구조

    /// <summary>tFM_INST_DATA (11바이트, 비트필드는 접근 함수로).</summary>
    private static class Fm
    {
        public static int MultipM(byte[] d) => d[0] & 15;
        public static int VolM(byte[] d) => d[2] & 0x3f;
        public static int KslM(byte[] d) => d[2] >> 6;
        public static int VolC(byte[] d) => d[3] & 0x3f;
        public static int KslC(byte[] d) => d[3] >> 6;
        public static int Connect(byte[] d) => d[10] & 1;
        public static void SetVolM(byte[] d, int v) { d[2] = (byte)((d[2] & 0xc0) | (v & 0x3f)); }
        public static void SetVolC(byte[] d, int v) { d[3] = (byte)((d[3] & 0xc0) | (v & 0x3f)); }
    }

    /// <summary>tINSTR_DATA_EXT: data = tINSTR_DATA 14바이트 (fm 11 · panning · fine_tune · perc_voice).</summary>
    private sealed class InstrExt
    {
        public readonly byte[] data = new byte[14];
        public byte vibrato, arpeggio;
        public byte[] fmreg;          // tFMREG_TABLE 3831바이트 또는 null
        public uint dis_fmreg_cols;
        public byte[] Fmd { get { return data; } }
        public byte Panning { get { return data[11]; } }
        public sbyte FineTune { get { return (sbyte)data[12]; } }
    }

    // tFMREG_TABLE: length 0 · loop_begin 1 · loop_length 2 · keyoff_pos 3 · arpeggio_table 4 · vibrato_table 5 · data[255] × 15 (fm 11 · freq_slide 2 · panning · duration)
    private const int FmregSize = 3831, FmregDefSize = 15;
    // tARPEGGIO_TABLE: length 0 · speed 1 · loop_begin 2 · loop_length 3 · keyoff_pos 4 · data[255] (5~)
    // tVIBRATO_TABLE: length 0 · speed 1 · delay 2 · loop_begin 3 · loop_length 4 · keyoff_pos 5 · data[255] (6~, sbyte)
    private const int ArpSize = 260, VibSize = 261;

    /// <summary>tADTRACK2_EVENT (6바이트). 패턴 자료에서 꺼낼 때는 복사본.</summary>
    private sealed class Ev
    {
        public byte note, instr_def;
        public readonly byte[] def = new byte[2], val = new byte[2];
        public void CopyFrom(Ev e) { note = e.note; instr_def = e.instr_def; def[0] = e.def[0]; def[1] = e.def[1]; val[0] = e.val[0]; val[1] = e.val[1]; }
        public void Clear() { note = instr_def = 0; def[0] = def[1] = val[0] = val[1] = 0; }
    }

    private sealed class Macro
    {
        public ushort fmreg_pos, arpg_pos, vib_pos;
        public byte fmreg_duration, arpg_count, vib_count, vib_delay, fmreg_ins, arpg_table, vib_table, arpg_note;
        public bool vib_paused;
        public ushort vib_freq;
    }

    /// <summary>tCHDATA (채널 20개).</summary>
    private sealed class ChData
    {
        public readonly byte[][] fmpar_table = New2(20, 11);
        public readonly bool[] volume_lock = new bool[20], vol4op_lock = new bool[20], peak_lock = new bool[20], pan_lock = new bool[20];
        public readonly byte[] modulator_vol = new byte[20], carrier_vol = new byte[20];
        public readonly Ev[] event_table = NewEv(20);
        public readonly byte[] voice_table = new byte[20];
        public readonly ushort[] freq_table = new ushort[20], zero_fq_table = new ushort[20];
        public readonly byte[,] effDef = new byte[2, 20], effVal = new byte[2, 20];
        public readonly byte[,] fslide_table = new byte[2, 20];
        public readonly byte[,] glfsldDef = new byte[2, 20], glfsldVal = new byte[2, 20];
        public readonly ushort[,] portaFreq = new ushort[2, 20];
        public readonly byte[,] portaSpeed = new byte[2, 20];
        public readonly bool[] portaFK_table = new bool[20];
        public readonly byte[,] arpState = new byte[2, 20], arpNote = new byte[2, 20], arpAdd1 = new byte[2, 20], arpAdd2 = new byte[2, 20];
        public readonly byte[,] vibPos = new byte[2, 20], vibDir = new byte[2, 20], vibSpeed = new byte[2, 20], vibDepth = new byte[2, 20];
        public readonly bool[,] vibFine = new bool[2, 20];
        public readonly byte[,] tremPos = new byte[2, 20], tremDir = new byte[2, 20], tremSpeed = new byte[2, 20], tremDepth = new byte[2, 20];
        public readonly bool[,] tremFine = new bool[2, 20];
        public readonly byte[,] retrig_table = new byte[2, 20];
        public readonly sbyte[,] tremorPos = new sbyte[2, 20];
        public readonly byte[,] tremorVolM = new byte[2, 20], tremorVolC = new byte[2, 20];
        public readonly byte[] panning_table = new byte[20];
        public readonly byte[,] lastDef = new byte[2, 20], lastVal = new byte[2, 20];
        public readonly byte[] volslide_type = new byte[20], notedel_table = new byte[20], notecut_table = new byte[20];
        public readonly sbyte[] ftune_table = new sbyte[20];
        public readonly bool[] keyoff_loop = new bool[20];
        public readonly byte[] loopbck_table = new byte[20];
        public readonly byte[,] loop_table = new byte[20, 256];
        public readonly bool[] reset_chan = new bool[20];
        public readonly Macro[] macro_table = NewMacro(20);

        private static byte[][] New2(int n, int m) { var a = new byte[n][]; for (int i = 0; i < n; i++) a[i] = new byte[m]; return a; }
        private static Ev[] NewEv(int n) { var a = new Ev[n]; for (int i = 0; i < n; i++) a[i] = new Ev(); return a; }
        private static Macro[] NewMacro(int n) { var a = new Macro[n]; for (int i = 0; i < n; i++) a[i] = new Macro(); return a; }
    }

    /// <summary>tSONGINFO.</summary>
    private sealed class SongInfo
    {
        public string songname = "", composer = "";
        public readonly byte[] pattern_order = new byte[0x80];
        public byte tempo, speed, common_flag;
        public ushort patt_len;
        public byte nm_tracks;
        public ushort macro_speedup;
        public byte flag_4op;
        public readonly byte[] lock_flags = new byte[20];
    }

    private struct Op4 { public bool mode; public int conn, ch1, ch2, ins1, ins2; }

    // ------------------------------------------------------------ 상태

    private byte current_order, current_pattern, current_line;
    private byte tempo = 50, speed = 6;
    private ushort macro_speedup = 1;
    private bool irq_mode;
    private short IRQ_freq = 50;
    private int IRQ_freq_shift;
    private const bool timer_fix = true;
    private bool pattern_break, pattern_delay;
    private byte next_line;
    private int playback_speed_shift;
    private byte overall_volume = 63, global_volume = 63;
    private const byte def_vibtrem_speed_factor = 1, def_vibtrem_table_size = 32;
    private byte vibtrem_speed_factor = def_vibtrem_speed_factor, vibtrem_table_size = def_vibtrem_table_size;
    private readonly byte[] vibtrem_table = new byte[256];
    private byte misc_register;
    private byte current_tremolo_depth, current_vibrato_depth;
    private bool speed_update, lockvol, panlock, lockVP;
    private byte tremolo_depth, vibrato_depth;
    private bool volume_scaling, percussion_mode;

    private SongInfo songinfo = new SongInfo();
    private InstrExt[] instruments = new InstrExt[0];
    private byte[][] vibrato_table = new byte[0][], arpeggio_table = new byte[0][];
    private int evPatterns, evRows, evChannels;
    private byte[] events = new byte[0];        // 6바이트씩, pattern × (channels × rows) + ch × rows + row
    private ChData ch = new ChData();

    private int ticks, tickD, tickXF, ticklooper, macro_ticklooper;
    private int type, ffver = 1;
    private readonly uint[] len = new uint[21];
    private readonly bool[] adsr_carrier = new bool[9];
    private bool songend;
    private int chip;

    public override string TypeName { get { return "Adlib Tracker 2 (" + (type == 1 ? "tiny module " : "") + "version " + ffver + ")"; } }
    public override string Title { get { return songinfo.songname; } }
    public override string Author { get { return songinfo.composer; } }
    public override float Refresh { get { return (float)tempo * _macro_speedup(); } }
    public int FileVersion { get { return ffver; } }

    public override bool Update()
    {
        newtimer();
        return !songend;
    }

    public override void Rewind(int subsong)
    {
        chip = 0;
        Opl.Init();
        Opl.SetChip(0);
        init_player();
        songend = false;
        set_current_order(0);
        if (songinfo.pattern_order[current_order] > 0x7f) return;
        current_pattern = songinfo.pattern_order[current_order];
        current_line = 0;
        pattern_break = false;
        pattern_delay = false;
        tickXF = 0;
        ticks = 0;
        next_line = 0;
        irq_mode = true;
        ticklooper = 0;
        macro_ticklooper = 0;
        speed = songinfo.speed;
        macro_speedup = songinfo.macro_speedup;
        update_timer(songinfo.tempo);
    }

    // ------------------------------------------------------------ 도우미

    private InstrExt get_instr(int ins) { return ins == 0 || ins > instruments.Length ? null : instruments[ins - 1]; }
    private sbyte get_instr_fine_tune(int ins) { var i = get_instr(ins); return i != null ? i.FineTune : (sbyte)0; }
    private static readonly byte[] zeroInstr = new byte[14];
    /// <summary>tINSTR_DATA (14바이트) 또는 null.</summary>
    private byte[] get_instr_data(int ins) { var i = get_instr(ins); return i?.data; }
    private byte[] get_instr_data_by_ch(int chan) { return get_instr_data(ch.voice_table[chan]); }
    /// <summary>원본은 null을 그대로 따라가 죽던 곳 — 0 악기로.</summary>
    private byte[] instr_or_zero(byte[] d) { return d ?? zeroInstr; }

    private byte[] get_arpeggio_table(int t) { return t != 0 && t - 1 < arpeggio_table.Length ? arpeggio_table[t - 1] : null; }
    private byte[] get_vibrato_table(int t) { return t != 0 && t - 1 < vibrato_table.Length ? vibrato_table[t - 1] : null; }
    private byte[] get_fmreg_table(int ins) { var i = get_instr(ins); return i?.fmreg; }

    /// <summary>원본 get_event_p의 static null_event — 패턴 밖에 쓴 것이 남는다.</summary>
    private readonly byte[] nullEventData = new byte[6];
    /// <summary>패턴 자료 안 사건의 위치 (-1 = 빈 사건).</summary>
    private int get_event_p(int pattern, int channel, int row)
    {
        return pattern < evPatterns ? (pattern * evChannels * evRows + channel * evRows + row) * 6 : -1;
    }
    private void ReadEvent(int at, Ev e)
    {
        var t = events;
        if (at < 0 || at + 6 > events.Length) { t = nullEventData; at = 0; }
        e.note = t[at]; e.instr_def = t[at + 1]; e.def[0] = t[at + 2]; e.val[0] = t[at + 3]; e.def[1] = t[at + 4]; e.val[1] = t[at + 5];
    }

    private void patterns_allocate(int patterns, int channels, int rows)
    {
        events = new byte[patterns * channels * rows * 6];
        evPatterns = patterns; evChannels = channels; evRows = rows;
    }

    private static bool note_in_range(int note) { return (note & 0x7f) > 0 && (note & 0x7f) < 12 * 8 + 1; }

    private static readonly ushort[,] _ch_n =
    {
        { 0x003,0x000,0x004,0x001,0x005,0x002,0x006,0x007,0x008,0x103,0x100,0x104,0x101,0x105,0x102,0x106,0x107,0x108,BYTE_NULL,BYTE_NULL },
        { 0x003,0x000,0x004,0x001,0x005,0x002,0x106,0x107,0x108,0x103,0x100,0x104,0x101,0x105,0x102,0x006,0x007,0x008,0x008,0x007 }
    };
    private static readonly ushort[,] _ch_m =
    {
        { 0x008,0x000,0x009,0x001,0x00a,0x002,0x010,0x011,0x012,0x108,0x100,0x109,0x101,0x10a,0x102,0x110,0x111,0x112,BYTE_NULL,BYTE_NULL },
        { 0x008,0x000,0x009,0x001,0x00a,0x002,0x110,0x111,0x112,0x108,0x100,0x109,0x101,0x10a,0x102,0x010,0x014,0x012,0x015,0x011 }
    };
    private static readonly ushort[,] _ch_c =
    {
        { 0x00b,0x003,0x00c,0x004,0x00d,0x005,0x013,0x014,0x015,0x10b,0x103,0x10c,0x104,0x10d,0x105,0x113,0x114,0x115,BYTE_NULL,BYTE_NULL },
        { 0x00b,0x003,0x00c,0x004,0x00d,0x005,0x113,0x114,0x115,0x10b,0x103,0x10c,0x104,0x10d,0x105,0x013,BYTE_NULL,BYTE_NULL,BYTE_NULL,BYTE_NULL }
    };
    private ushort regoffs_n(int chan) { return _ch_n[percussion_mode ? 1 : 0, chan]; }
    private ushort regoffs_m(int chan) { return _ch_m[percussion_mode ? 1 : 0, chan]; }
    private ushort regoffs_c(int chan) { return _ch_c[percussion_mode ? 1 : 0, chan]; }

    private void opl2out(int reg, int data)
    {
        if (chip != 0) { chip = 0; Opl.SetChip(chip); }
        Opl.Write(reg, data);
    }

    private void opl3out(int reg, int data)
    {
        reg &= 0xffff;
        int c = reg < 0x100 ? 0 : 1;
        if (chip != c) { chip = c; Opl.SetChip(chip); }
        Opl.Write(reg & 0xff, data & 0xff);
    }

    private void opl3exp(int data)
    {
        if (chip != 1) { chip = 1; Opl.SetChip(chip); }
        Opl.Write(data & 0xff, (data >> 8) & 0xff);
    }

    private static readonly ushort[] Fnum = { 0x156, 0x16b, 0x181, 0x198, 0x1b0, 0x1ca, 0x1e5, 0x202, 0x220, 0x241, 0x263, 0x287, 0x2ae };
    private static ushort nFreq(int note)
    {
        note &= 0xff;
        if (note >= 12 * 8) return (7 << 10) | FreqEnd;
        return (ushort)((note / 12 << 10) | Fnum[note % 12]);
    }

    private static ushort calc_freq_shift_up(ushort freq, ushort shift)
    {
        int oc = (freq >> 10) & 7;
        short fr = (short)((freq & 0x3ff) + shift);
        if (fr > FreqEnd)
        {
            if (oc == 7) fr = FreqEnd;
            else { oc++; fr = (short)(fr - FreqRange); }
        }
        return (ushort)((oc << 10) | (ushort)fr);
    }

    private static ushort calc_freq_shift_down(ushort freq, ushort shift)
    {
        int oc = (freq >> 10) & 7;
        short fr = (short)((freq & 0x3ff) - shift);
        if (fr < FreqStart)
        {
            if (oc == 0) fr = FreqStart;
            else { oc--; fr = (short)(fr + FreqRange); }
        }
        return (ushort)((oc << 10) | (ushort)fr);
    }

    private static readonly byte[] vibr32 = { 0, 24, 49, 74, 97, 120, 141, 161, 180, 197, 212, 224, 235, 244, 250, 253, 255, 253, 250, 244, 235, 224, 212, 197, 180, 161, 141, 120, 97, 74, 49, 24 };
    private static ushort calc_vibrato_shift(int depth, int position) { return (ushort)((vibr32[position & 0x1f] * (depth & 0xff)) >> 6); }

    private void change_freq(int chan, ushort freq)
    {
        if (is_4op_chan(chan) && is_4op_chan_hi(chan))
        {
            ch.freq_table[chan + 1] = ch.freq_table[chan];
            chan++;
        }
        ch.freq_table[chan] = (ushort)((ch.freq_table[chan] & ~0x1fff) | (freq & 0x1fff));
        int n = regoffs_n(chan);
        opl3out(0xa0 + n, ch.freq_table[chan] & 0xFF);
        opl3out(0xb0 + n, (ch.freq_table[chan] >> 8) & 0xFF);
        if (is_4op_chan(chan) && is_4op_chan_lo(chan)) ch.freq_table[chan - 1] = ch.freq_table[chan];
    }

    private bool is_chan_adsr_data_empty(int chan)
    {
        var f = ch.fmpar_table[chan];
        return f[4] == 0 && f[5] == 0 && f[6] == 0 && f[7] == 0;
    }

    private bool is_ins_adsr_data_empty(int ins)
    {
        var i = instr_or_zero(get_instr_data(ins));
        return i[4] == 0 && i[5] == 0 && i[6] == 0 && i[7] == 0;
    }

    private static bool is_data_empty(byte[] d, int at, int size)
    {
        for (int i = 0; i < size; i++) if (d[at + i] != 0) return false;
        return true;
    }

    private static ushort MaxU(int value, int maximum) { ushort v = (ushort)value, m = (ushort)maximum; return v > m ? m : v; }

    private void change_frequency(int chan, ushort freq)
    {
        ch.macro_table[chan].vib_paused = true;
        change_freq(chan, freq);
        if (is_4op_chan(chan))
        {
            int i = is_4op_chan_hi(chan) ? 1 : -1;
            var m2 = ch.macro_table[chan + i];
            m2.vib_count = 1; m2.vib_pos = 0; m2.vib_freq = freq; m2.vib_paused = false;
        }
        var m = ch.macro_table[chan];
        m.vib_count = 1; m.vib_pos = 0; m.vib_freq = freq; m.vib_paused = false;
    }

    private ushort _macro_speedup() { return macro_speedup != 0 ? macro_speedup : (ushort)1; }

    private void set_clock_rate(int clock_rate) { }

    private void update_timer(int Hz)
    {
        if (Hz == 0) { set_clock_rate(0); return; }
        tempo = (byte)Hz;
        if (tempo == 18 && timer_fix) IRQ_freq = (short)(((float)tempo + 0.2) * 20.0);
        else IRQ_freq = 250;
        while (IRQ_freq % (tempo * _macro_speedup()) != 0) IRQ_freq++;
        if (IRQ_freq > MAX_IRQ_FREQ) IRQ_freq = MAX_IRQ_FREQ;
        while (IRQ_freq + IRQ_freq_shift + playback_speed_shift > MAX_IRQ_FREQ && playback_speed_shift > 0) playback_speed_shift--;
        while (IRQ_freq + IRQ_freq_shift + playback_speed_shift > MAX_IRQ_FREQ && IRQ_freq_shift > 0) IRQ_freq_shift--;
        set_clock_rate(1193180 / MaxU(IRQ_freq + IRQ_freq_shift + playback_speed_shift, MAX_IRQ_FREQ));
    }

    private void update_playback_speed(int speed_shift)
    {
        if (speed_shift == 0) return;
        if (speed_shift > 0 && IRQ_freq + playback_speed_shift + speed_shift > MAX_IRQ_FREQ)
        {
            while (IRQ_freq + IRQ_freq_shift + playback_speed_shift + speed_shift > MAX_IRQ_FREQ) speed_shift--;
        }
        else if (speed_shift < 0 && IRQ_freq + IRQ_freq_shift + playback_speed_shift + speed_shift < MIN_IRQ_FREQ)
        {
            while (IRQ_freq + IRQ_freq_shift + playback_speed_shift + speed_shift < MIN_IRQ_FREQ) speed_shift++;
        }
        playback_speed_shift += speed_shift;
        update_timer(tempo);
    }

    private void key_on(int chan)
    {
        int i = is_4op_chan(chan) && is_4op_chan_hi(chan) ? 1 : 0;
        opl3out(0xb0 + regoffs_n(chan + i), 0);
    }

    private void key_off(int chan)
    {
        ch.freq_table[chan] = (ushort)(ch.freq_table[chan] & ~0x2000);
        change_frequency(chan, ch.freq_table[chan]);
        ch.event_table[chan].note |= keyoff_flag;
    }

    private void release_sustaining_sound(int chan)
    {
        int m = regoffs_m(chan), c = regoffs_c(chan);
        opl3out(0x40 + m, 63);
        opl3out(0x40 + c, 63);
        for (int i = 4; i <= 9; i++) ch.fmpar_table[chan][i] = 0;
        key_on(chan);
        opl3out(0x60 + m, BYTE_NULL);
        opl3out(0x60 + c, BYTE_NULL);
        opl3out(0x80 + m, BYTE_NULL);
        opl3out(0x80 + c, BYTE_NULL);
        key_off(chan);
        ch.event_table[chan].instr_def = 0;
        ch.reset_chan[chan] = true;
    }

    private static byte scale_volume(int volume, int scale_factor)
    {
        volume &= 0xff; scale_factor &= 0xff;
        return (byte)(63 - ((63 - volume) * (63 - scale_factor) / 63));
    }

    private Op4 get_4op_data(int chan)
    {
        var d = new Op4();
        if (!is_4op_chan(chan)) return d;
        d.mode = true;
        if (is_4op_chan_hi(chan)) { d.ch1 = chan; d.ch2 = chan + 1; }
        else { d.ch1 = chan - 1; d.ch2 = chan; }
        d.ins1 = ch.event_table[d.ch1].instr_def;
        if (d.ins1 == 0) d.ins1 = ch.voice_table[d.ch1];
        d.ins2 = ch.event_table[d.ch2].instr_def;
        if (d.ins2 == 0) d.ins2 = ch.voice_table[d.ch2];
        if (d.ins1 != 0 && d.ins2 != 0)
            d.conn = (Fm.Connect(instr_or_zero(get_instr_data(d.ins1))) << 1) | Fm.Connect(instr_or_zero(get_instr_data(d.ins2)));
        return d;
    }

    private bool _4op_vol_valid_chan(int chan)
    {
        var d = get_4op_data(chan);
        return d.mode && ch.vol4op_lock[chan] && d.ins1 != 0 && d.ins2 != 0;
    }

    private void set_ins_volume(int modulator, int carrier, int chan)
    {
        modulator &= 0xff; carrier &= 0xff;
        if (chan >= 20) return;
        var instr = instr_or_zero(get_instr_data_by_ch(chan));
        var fmreg = get_fmreg_table(ch.voice_table[chan]);
        int fmreg_length = fmreg != null ? fmreg[0] : 0;
        if (is_chan_adsr_data_empty(chan) && fmreg_length == 0) { modulator = 63; carrier = 63; }
        int m = regoffs_m(chan), c = regoffs_c(chan);
        var fp = ch.fmpar_table[chan];
        if (modulator != BYTE_NULL)
        {
            int regm;
            bool is_perc_chan = Fm.Connect(instr) != 0 || (percussion_mode && chan >= 16);
            Fm.SetVolM(fp, modulator);
            if (is_perc_chan)
            {
                if (volume_scaling) modulator = scale_volume(Fm.VolM(instr), modulator);
                modulator = scale_volume(modulator, 63 - global_volume);
                regm = (byte)(scale_volume(modulator, 63 - overall_volume) + (Fm.KslM(fp) << 6));
            }
            else regm = (byte)(modulator + (Fm.KslM(fp) << 6));
            opl3out(0x40 + m, regm);
            ch.modulator_vol[chan] = (byte)(63 - modulator);
        }
        if (carrier != BYTE_NULL)
        {
            Fm.SetVolC(fp, carrier);
            if (volume_scaling) carrier = scale_volume(Fm.VolC(instr), carrier);
            carrier = scale_volume(carrier, 63 - global_volume);
            int regc = (byte)(scale_volume(carrier, 63 - overall_volume) + (Fm.KslC(fp) << 6));
            opl3out(0x40 + c, regc);
            ch.carrier_vol[chan] = (byte)(63 - carrier);
        }
    }

    private void set_volume(int modulator, int carrier, int chan)
    {
        modulator &= 0xff; carrier &= 0xff;
        var instr = instr_or_zero(get_instr_data_by_ch(chan));
        var fmreg = get_fmreg_table(ch.voice_table[chan]);
        int fmreg_length = fmreg != null ? fmreg[0] : 0;
        if (is_chan_adsr_data_empty(chan) && fmreg_length == 0) { modulator = 63; carrier = 63; }
        int m = regoffs_m(chan), c = regoffs_c(chan);
        var fp = ch.fmpar_table[chan];
        if (modulator != BYTE_NULL)
        {
            Fm.SetVolM(fp, modulator);
            modulator = scale_volume(Fm.VolM(instr), modulator);
            modulator = scale_volume(modulator, 63 - global_volume);
            int regm = (byte)(scale_volume(modulator, 63 - overall_volume) + (Fm.KslM(fp) << 6));
            opl3out(0x40 + m, regm);
            ch.modulator_vol[chan] = (byte)(63 - modulator);
        }
        if (carrier != BYTE_NULL)
        {
            Fm.SetVolC(fp, carrier);
            carrier = scale_volume(Fm.VolC(instr), carrier);
            carrier = scale_volume(carrier, 63 - global_volume);
            int regc = (byte)(scale_volume(carrier, 63 - overall_volume) + (Fm.KslC(fp) << 6));
            opl3out(0x40 + c, regc);
            ch.carrier_vol[chan] = (byte)(63 - carrier);
        }
    }

    private void set_ins_volume_4op(int volume, int chan)
    {
        volume &= 0xff;
        var d = get_4op_data(chan);
        if (!_4op_vol_valid_chan(chan)) return;
        int volM1 = BYTE_NULL, volC1, volM2 = BYTE_NULL, volC2 = BYTE_NULL;
        volC1 = volume == BYTE_NULL ? Fm.VolC(ch.fmpar_table[d.ch1]) : volume;
        switch (d.conn)
        {
            case 0: break;
            case 1: volM2 = volume == BYTE_NULL ? Fm.VolM(ch.fmpar_table[d.ch2]) : volume; break;
            case 2: volC2 = volume == BYTE_NULL ? Fm.VolC(ch.fmpar_table[d.ch2]) : volume; break;
            case 3:
                volM1 = volume == BYTE_NULL ? Fm.VolM(ch.fmpar_table[d.ch1]) : volume;
                volM2 = volume == BYTE_NULL ? Fm.VolM(ch.fmpar_table[d.ch2]) : volume;
                break;
        }
        set_volume(volM1, volC1, d.ch1);
        set_volume(volM2, volC2, d.ch2);
    }

    private void reset_ins_volume(int chan)
    {
        var instr = get_instr_data_by_ch(chan);
        if (instr == null) return;
        int vol_mod = Fm.VolM(instr), vol_car = Fm.VolC(instr), conn = Fm.Connect(instr);
        if (volume_scaling) { vol_mod = conn == 0 ? vol_mod : 0; vol_car = 0; }
        set_ins_volume(vol_mod, vol_car, chan);
    }

    private void set_global_volume()
    {
        for (int chan = 0; chan < songinfo.nm_tracks; chan++)
        {
            if (_4op_vol_valid_chan(chan)) set_ins_volume_4op(BYTE_NULL, chan);
            else if (ch.carrier_vol[chan] != 0 || ch.modulator_vol[chan] != 0)
            {
                var instr = instr_or_zero(get_instr_data_by_ch(chan));
                set_ins_volume(Fm.Connect(instr) != 0 ? Fm.VolM(ch.fmpar_table[chan]) : BYTE_NULL, Fm.VolC(ch.fmpar_table[chan]), chan);
            }
        }
    }

    private void set_overall_volume(int level)
    {
        overall_volume = (byte)MaxU(level, 63);
        set_global_volume();
    }

    private void init_macro_table(int chan, int note, int ins, ushort freq)
    {
        var instrument = get_instr(ins);
        byte arp_table = instrument != null ? instrument.arpeggio : (byte)0;
        var mt = ch.macro_table[chan];
        mt.fmreg_pos = 0;
        mt.fmreg_duration = 0;
        mt.fmreg_ins = (byte)ins;
        mt.arpg_count = 1;
        mt.arpg_pos = 0;
        mt.arpg_table = arp_table;
        mt.arpg_note = (byte)note;
        byte vib_table = instrument != null ? instrument.vibrato : (byte)0;
        var vib = get_vibrato_table(vib_table);
        byte vib_delay = vib != null ? vib[2] : (byte)0;
        mt.vib_count = 1;
        mt.vib_paused = false;
        mt.vib_pos = 0;
        mt.vib_table = vib_table;
        mt.vib_freq = freq;
        mt.vib_delay = vib_delay;
        ch.zero_fq_table[chan] = 0;
    }

    private void set_ins_data(int ins, int chan)
    {
        if (ins == 0) return;
        var i = instr_or_zero(get_instr_data(ins));
        if (is_data_empty(i, 0, 14)) release_sustaining_sound(chan);
        if (ins != ch.event_table[chan].instr_def || ch.reset_chan[chan])
        {
            ch.panning_table[chan] = !ch.pan_lock[chan] ? i[11] : (byte)(songinfo.lock_flags[chan] & 3);
            if (ch.panning_table[chan] >= _panning.Length) ch.panning_table[chan] = 0;
            int m = regoffs_m(chan), c = regoffs_c(chan), n = regoffs_n(chan);
            opl3out(0x20 + m, i[0]);
            opl3out(0x20 + c, i[1]);
            opl3out(0x40 + m, (i[2] & 0xc0) + 63);
            opl3out(0x40 + c, (i[3] & 0xc0) + 63);
            opl3out(0x60 + m, i[4]);
            opl3out(0x60 + c, i[5]);
            opl3out(0x80 + m, i[6]);
            opl3out(0x80 + c, i[7]);
            opl3out(0xe0 + m, i[8]);
            opl3out(0xe0 + c, i[9]);
            opl3out(0xc0 + n, i[10] | _panning[ch.panning_table[chan]]);
            for (int r = 0; r < 11; r++) ch.fmpar_table[chan][r] = i[r];
            if (!ch.reset_chan[chan]) ch.keyoff_loop[chan] = false;
            if (ch.reset_chan[chan])
            {
                ch.voice_table[chan] = (byte)ins;
                reset_ins_volume(chan);
                ch.reset_chan[chan] = false;
            }
            int note = ch.event_table[chan].note & 0x7f;
            note = note_in_range(note) ? note : 0;
            init_macro_table(chan, note, ins, ch.freq_table[chan]);
        }
        ch.voice_table[chan] = (byte)ins;
        byte old_ins = ch.event_table[chan].instr_def;
        ch.event_table[chan].instr_def = (byte)ins;
        if (!ch.volume_lock[chan] || ins != old_ins) reset_ins_volume(chan);
    }

    private void update_modulator_adsrw(int chan)
    {
        var f = ch.fmpar_table[chan];
        int m = regoffs_m(chan);
        opl3out(0x60 + m, f[4]);
        opl3out(0x80 + m, f[6]);
        opl3out(0xe0 + m, f[8]);
    }

    private void update_carrier_adsrw(int chan)
    {
        var f = ch.fmpar_table[chan];
        int c = regoffs_c(chan);
        opl3out(0x60 + c, f[5]);
        opl3out(0x80 + c, f[7]);
        opl3out(0xe0 + c, f[9]);
    }

    private void update_fmpar(int chan)
    {
        var f = ch.fmpar_table[chan];
        opl3out(0x20 + regoffs_m(chan), f[0]);
        opl3out(0x20 + regoffs_c(chan), f[1]);
        opl3out(0xc0 + regoffs_n(chan), f[10] | _panning[ch.panning_table[chan]]);
        set_ins_volume(Fm.VolM(f), Fm.VolC(f), chan);
    }

    private static readonly byte[] mask4op = { 1, 1, 2, 2, 4, 4, 0, 0, 0, 8, 8, 16, 16, 32, 32, 0, 0, 0, 0, 0 };
    private static readonly bool[] _4op_hi = { true, false, true, false, true, false, false, false, false, true, false, true, false, true, false, false, false, false, false, false };
    private static readonly bool[] _4op_lo = { false, true, false, true, false, true, false, false, false, false, true, false, true, false, true, false, false, false, false, false };
    private bool is_4op_chan(int chan) { return chan > 14 ? false : (songinfo.flag_4op & mask4op[chan]) != 0; }
    private static bool is_4op_chan_hi(int chan) { return _4op_hi[chan]; }
    private static bool is_4op_chan_lo(int chan) { return _4op_lo[chan]; }

    private void output_note(int note, int ins, int chan, bool restart_macro, bool restart_adsr)
    {
        note &= 0xff;
        ushort freq;
        if (note == 0 && ch.ftune_table[chan] == 0) return;
        if ((note & 0x80) != 0 || !note_in_range(note)) freq = ch.freq_table[chan];
        else
        {
            freq = (ushort)(nFreq(note - 1) + get_instr_fine_tune(ins));
            if (restart_adsr) key_on(chan);
            ch.freq_table[chan] |= 0x2000;
        }
        if (ch.ftune_table[chan] == -127) ch.ftune_table[chan] = 0;
        freq = (ushort)(freq + ch.ftune_table[chan]);
        change_frequency(chan, freq);
        if (note != 0)
        {
            ch.event_table[chan].note = (byte)note;
            if (is_4op_chan(chan) && is_4op_chan_lo(chan)) ch.event_table[chan - 1].note = (byte)note;
            if (restart_macro)
            {
                var e = ch.event_table[chan];
                bool force_no_restart =
                    (e.def[0] == ef_Extended && e.val[0] == ef_ex_ExtendedCmd2 * 16 + ef_ex_cmd2_NoRestart) ||
                    (e.def[1] == ef_Extended && e.val[1] == ef_ex_ExtendedCmd2 * 16 + ef_ex_cmd2_NoRestart);
                if (!force_no_restart) init_macro_table(chan, note, ins, freq);
                else ch.macro_table[chan].arpg_note = (byte)note;
            }
        }
    }

    private bool no_loop(int current_chan, int line)
    {
        for (int chan = 0; chan < current_chan; chan++)
            if (ch.loop_table[chan, line] != 0 && ch.loop_table[chan, line] != BYTE_NULL) return false;
        return true;
    }

    private static int get_effect_group(int def)
    {
        switch (def)
        {
            case ef_ArpggVSlide: case ef_ArpggVSlideFine: return EFGR_ARPVOLSLIDE;
            case ef_FSlideUpVSlide: case ef_FSlUpVSlF: case ef_FSlideDownVSlide: case ef_FSlDownVSlF:
            case ef_FSlUpFineVSlide: case ef_FSlUpFineVSlF: case ef_FSlDownFineVSlide: case ef_FSlDownFineVSlF: return EFGR_FSLIDEVOLSLIDE;
            case ef_TonePortamento: return EFGR_TONEPORTAMENTO;
            case ef_Vibrato: case ef_ExtraFineVibrato: return EFGR_VIBRATO;
            case ef_Tremolo: case ef_ExtraFineTremolo: return EFGR_TREMOLO;
            case ef_VibratoVolSlide: case ef_VibratoVSlideFine: return EFGR_VIBRATOVOLSLIDE;
            case ef_TPortamVolSlide: case ef_TPortamVSlideFine: return EFGR_PORTAVOLSLIDE;
            case ef_RetrigNote: case ef_MultiRetrigNote: return EFGR_RETRIGNOTE;
            default: return -1;
        }
    }

    private void update_effect_table(int slot, int chan, int eff_group, int def, int val)
    {
        byte lval = ch.lastVal[slot, chan];
        ch.effDef[slot, chan] = (byte)def;
        if (val != 0) ch.effVal[slot, chan] = (byte)val;
        else if (get_effect_group(ch.lastDef[slot, chan]) == eff_group && lval != 0) ch.effVal[slot, chan] = lval;
        else { ch.effDef[slot, chan] = 0; ch.effVal[slot, chan] = 0; }
    }
}
