using System;
using AdlibComposer.Audio.Chips;

namespace AdlibComposer.Audio;

/// <summary>"8-bit" 신디가 쓰는 칩 (소리 풍).</summary>
public enum ChipSound
{
    /// <summary>MSX: 멜로디 = SCC+ 15음 (파형 메모리), 드럼 = PSG.</summary>
    PsgScc,
    /// <summary>MSX PSG만: 멜로디 = PSG 2개 6음 (사각파), 드럼 = PSG 1개.</summary>
    Psg,
    /// <summary>MSX FM-PAC: 멜로디 = YM2413 (OPLL) 내장 악기 15음, 드럼 = OPLL 리듬 모드.</summary>
    FmPac,
    /// <summary>PC엔진 (HES 풍): 멜로디 = HuC6280 파형 메모리 12음, 드럼 = HuC6280 (톤 2 · 노이즈 2).</summary>
    Pce,
    /// <summary>패미컴 / NES: 멜로디 = 2A03 사각파 4 + 삼각파 2 (베이스), 드럼 = 노이즈 2.</summary>
    Nes,
    /// <summary>메가드라이브: 멜로디 = YM2612 FM 12음 (갈래마다 4연산자 음색), 드럼 = SN76489 (톤 2 · 노이즈).</summary>
    MegaDrive,
    /// <summary>게임보이: 멜로디 = DMG 사각파 4 + 파형 2 (베이스), 드럼 = 노이즈 2.</summary>
    GameBoy,
    /// <summary>슈퍼패미컴: S-DSP 둘 — 멜로디 13음 (갈래 파형을 BRR 샘플로, 칩 ADSR, 에코), 드럼 3 (킥 · 스네어 샘플 + 노이즈).</summary>
    Snes,
    /// <summary>X68000 (v3.0.2~): 멜로디 = YM2151 (OPM) 4MHz FM 8음 (갈래마다 4연산자 음색), 드럼 = PCM8 (OKI ADPCM 15.6kHz, 만든 드럼 샘플) 4음.</summary>
    X68000,
    /// <summary>PC-98 (v3.0.3~): YM2608 (OPNA) — 멜로디 = FM 6음 (먼저) + SSG 3음, 드럼 = 칩 리듬 음원.</summary>
    Pc98,
    /// <summary>네오지오 (v3.0.4~): YM2610 (OPNB) — 멜로디 = FM 4음 (먼저) + SSG 3음, 드럼 = ADPCM-A 6채널 (만든 드럼 샘플).</summary>
    NeoGeo,
    /// <summary>캡콤 CPS-1 (v3.0.5~): YM2151 3.58MHz FM 8음 + OKIM6295 드럼 4음 (7.6kHz ADPCM).</summary>
    Cps1,
    /// <summary>세가 System 16 · Out Run (v3.0.6~): YM2151 4MHz FM 8음 + 세가 PCM 16채널 (8비트, 31.25kHz) — 멜로디 7음 (갈래 파형 되풀이) + 드럼 6음.</summary>
    Sys16,
    /// <summary>코나미 Xexex · GX 계열 (v3.0.7~): YM2151 4MHz FM 8음 + K054539 8채널 (16비트, 48kHz) — 멜로디 4음 (갈래 파형 되풀이) + 드럼 4음.</summary>
    Konami,
    /// <summary>남코 System 1 · 2 (v3.0.8~): YM2151 3.58MHz FM 8음 + CUS30 파형 8음 (멜로디) + C140 PCM 드럼 6음.</summary>
    Namco,
    /// <summary>Game Blaster (v3.0.9~): SAA1099 둘 — 사각파 멜로디 9음 + 드럼 3음 (톤 · 노이즈).</summary>
    Saa,
    /// <summary>아타리 8비트 스테레오 (v3.0.9~): POKEY 둘 — 16비트 순음 멜로디 3음 + 8비트 드럼 2음.</summary>
    Pokey,
    /// <summary>타이토 (v3.0.9~): MSM5232 8음 (오르간 발, 칩 엔벨로프) + AY 드럼 3음.</summary>
    Taito,
    /// <summary>캡콤 CPS-2 (v3.0.10~): QSound 16채널 (8비트 PCM) — 멜로디 12음 (갈래 파형 되풀이) + 드럼 4음. FM 없음.</summary>
    Cps2,
    /// <summary>야마하 OPL4 웨이브테이블 (v3.0.10~, MSX MoonSound 등): YMF278B PCM 24채널 (16비트) — 멜로디 18음 + 드럼 6음.</summary>
    Opl4,
}

/// <summary>
/// GXSCC 방식 "8-bit" MIDI 신디: MIDI 곡을 MSX 칩 소리로 낸다. <see cref="Sound"/>로 PSG + SCC 또는 PSG만.
/// <para>멜로디 = SCC+ (<see cref="SccEmulator"/>) 세 개 = 15음. 음마다 32칸 파형 메모리 · 4비트 볼륨 · 12비트 분주
/// (높은 음일수록 음높이가 조금씩 어긋나는 칩 그대로). GM 프로그램 16 갈래(8개씩)마다 파형 · 엔벨로프 · 비브라토를 정해 둔다.</para>
/// <para>PSG만 (<see cref="ChipSound.Psg"/>): 멜로디 = AY-3-8910 두 개 = 6음, 모두 사각파 (갈래의 파형은 쓰지 않고 엔벨로프 · 비브라토만).
/// PSG 볼륨은 한 단계 약 3dB라 크기를 dB로 바꿔 고른다.</para>
/// <para>드럼 = PSG (<see cref="PsgEmulator"/>) 3채널: 킥 · 탐은 톤을 아래로 쓸어내리고, 스네어는 톤 + 노이즈, 하이햇 · 심벌은 노이즈.
/// 노이즈 주기는 칩에 하나뿐이라 마지막에 친 드럼 것을 쓴다.</para>
/// <para>엔벨로프 · 비브라토 · 드럼은 옛 MSX 드라이버처럼 1/60초(프레임)마다 레지스터를 고친다. 노트온 · 벤드는 바로 쓴다.
/// 음이 모자라면 가장 오래된 음을 뺏는다 (드럼 채널은 드럼 칩만 쓴다). 출력은 모노.</para>
/// <para>다른 풍 (<see cref="ChipSound"/>): FM-PAC = YM2413 둘 (하나는 리듬 모드: 멜로디 6 + BD · SD · TOM · CYM · HH, 하나는 멜로디 9) — 갈래마다 내장 악기를 고르고
/// 엔벨로프는 칩이 낸다. PC엔진 = HuC6280 셋 (멜로디 6 × 2, 드럼 칩: 채널 1 · 2 사인파 톤 드럼 · 채널 5 · 6 노이즈), 갈래의 파형을 5비트로.
/// NES = 2A03 둘 (사각파 4음: 갈래 파형 → 듀티 12.5 · 25 · 50%, 삼각파 2음 = 베이스 갈래 먼저, 드럼 = 노이즈 둘).
/// 메가드라이브 = YM2612 둘 (FM 12음, 갈래마다 4연산자 음색, 엔벨로프는 칩이) + SN76489 드럼. 게임보이 = DMG 둘 (NES와 같은 배치: 사각파 4 + 파형 채널 2 + 노이즈 2).
/// 슈퍼패미컴 = S-DSP 둘 (SPC700 없이 레지스터를 바로): 갈래 파형 한 주기를 BRR로 바꾼 반복 샘플, 칩 ADSR · 가우스 보간 · 에코, 드럼 = 만든 킥 · 스네어 샘플 + DSP 노이즈.</para>
/// </summary>
public sealed partial class ChipMidiSynth
{
    public const int Rate = 44100;
    public const int SccCount = 3;
    public const int ToneVoices = SccCount * SccEmulator.Channels;
    /// <summary>PSG만일 때 멜로디 PSG 수 (3음씩).</summary>
    public const int PsgToneChips = 2;
    public const int PsgToneVoices = PsgToneChips * PsgEmulator.Channels;
    public const int DrumVoices = PsgEmulator.Channels;
    /// <summary>풍마다 멜로디 음 수 중 가장 큰 것 (음 표 크기).</summary>
    public const int MaxTones = 24;
    public const int FmPacVoices = 15, PceVoices = 12, NesVoices = 6, MegaDriveVoices = 12, GameBoyVoices = 6, SnesVoices = 13, X68000Voices = 8;
    /// <summary>드럼 음 수 표 크기 (PC엔진 · X68000 4, 네오지오 ADPCM-A 6을 위해 넉넉히).</summary>
    private const int MaxDrums = 8;
    private const int FrameSamples = Rate / 60;

    // ------------------------------------------------------------ 파형 · 악기

    private static readonly sbyte[][] Waves = BuildWaves();

    private enum Wave { Square, Pulse25, Pulse12, Saw, Triangle, Sine, Organ, Brass, Bass }

    private static sbyte[][] BuildWaves()
    {
        var w = new sbyte[9][];
        for (int k = 0; k < w.Length; k++) w[k] = new sbyte[32];
        for (int i = 0; i < 32; i++)
        {
            double x = i / 32.0, s = Math.Sin(2 * Math.PI * x);
            double tri = x < 0.5 ? 4 * x - 1 : 3 - 4 * x;
            double saw = 1 - 2 * x;
            w[(int)Wave.Square][i] = Q(i < 16 ? 1 : -1);
            w[(int)Wave.Pulse25][i] = Q(i < 8 ? 1 : -0.6);
            w[(int)Wave.Pulse12][i] = Q(i < 4 ? 1 : -0.4);
            w[(int)Wave.Saw][i] = Q(saw);
            w[(int)Wave.Triangle][i] = Q(tri);
            w[(int)Wave.Sine][i] = Q(s);
            w[(int)Wave.Organ][i] = Q((s + 0.5 * Math.Sin(4 * Math.PI * x) + 0.3 * Math.Sin(6 * Math.PI * x)) / 1.45);
            w[(int)Wave.Brass][i] = Q(0.7 * saw + 0.3 * (i < 16 ? 1 : -1));
            w[(int)Wave.Bass][i] = Q(0.6 * tri + 0.4 * (i < 16 ? 1 : -1));
        }
        return w;
    }

    private static sbyte Q(double v) { return (sbyte)Math.Max(-120, Math.Min(120, Math.Round(v * 120))); }

    /// <summary>한 갈래의 소리: 파형, 어택(프레임), 감쇠(프레임마다 곱, 서스테인까지), 서스테인, 릴리스(프레임마다 곱), 비브라토(반음 · 시작 프레임).</summary>
    private struct Patch
    {
        public Wave Wave;
        public int Attack;
        public double Decay, Sustain, Release;
        public double VibDepth;
        public int VibDelay;
        public Patch(Wave w, int a, double d, double s, double r, double vib = 0, int vibDelay = 0)
        { Wave = w; Attack = a; Decay = d; Sustain = s; Release = r; VibDepth = vib; VibDelay = vibDelay; }
    }

    /// <summary>GM 프로그램 갈래 16개 (프로그램 / 8).</summary>
    private static readonly Patch[] Families =
    {
        new Patch(Wave.Pulse25, 0, 0.965, 0.25, 0.80),             // 피아노
        new Patch(Wave.Sine, 0, 0.92, 0.0, 0.75),                  // 크로매틱 타악기
        new Patch(Wave.Organ, 0, 1.0, 1.0, 0.60),                  // 오르간
        new Patch(Wave.Pulse25, 0, 0.955, 0.30, 0.75),             // 기타
        new Patch(Wave.Bass, 0, 0.98, 0.60, 0.70),                 // 베이스
        new Patch(Wave.Saw, 6, 1.0, 0.90, 0.90, 0.15, 20),         // 현악기
        new Patch(Wave.Saw, 8, 1.0, 0.85, 0.90, 0.10, 24),         // 앙상블
        new Patch(Wave.Brass, 3, 0.99, 0.85, 0.80, 0.10, 24),      // 금관
        new Patch(Wave.Square, 2, 1.0, 0.90, 0.80, 0.12, 25),      // 리드(목관)
        new Patch(Wave.Sine, 3, 1.0, 0.90, 0.80, 0.10, 25),        // 파이프
        new Patch(Wave.Square, 0, 1.0, 1.00, 0.75, 0.15, 20),      // 신스 리드
        new Patch(Wave.Triangle, 15, 1.0, 0.90, 0.95),             // 신스 패드
        new Patch(Wave.Saw, 10, 0.995, 0.80, 0.92),                // 신스 효과
        new Patch(Wave.Pulse12, 0, 0.95, 0.30, 0.75),              // 민속 악기
        new Patch(Wave.Sine, 0, 0.88, 0.0, 0.70),                  // 타악기
        new Patch(Wave.Saw, 0, 0.97, 0.20, 0.80),                  // 효과음
    };


    // ------------------------------------------------------------ 상태

    private struct Tone
    {
        public bool Active, KeyOn, Sustained;
        public int Channel, Note, Velocity;
        public double Pitch;        // 낸 음 (반음, 조옮김 포함, 벤드 제외)
        public Patch Patch;
        public int Frame;
        public double Env;
        public long Age;
        public int LastVol, LastDiv;
        public int WaveId;
        public int Program;
    }

    private enum DrumKind { Kick, Snare, ClosedHat, OpenHat, Cymbal, Tom, Click }

    private struct DrumVoice
    {
        public bool Active;
        public int Channel;
        public DrumKind Kind;
        public int Frame;
        public double Level;        // 처음 크기 0~1 (벨로시티 · 채널)
        public double Pitch;        // 톤 드럼의 처음 음 (반음)
        public long Age;
    }

    private ChipSound sound = ChipSound.PsgScc;
    /// <summary>지금 풍의 칩 쪽. 풍마다 처음 쓸 때 만들어 둔다.</summary>
    private Backend backend;
    private readonly System.Collections.Generic.Dictionary<ChipSound, Backend> backends = new System.Collections.Generic.Dictionary<ChipSound, Backend>();
    private readonly Tone[] tones = new Tone[MaxTones];
    private readonly DrumVoice[] drums = new DrumVoice[MaxDrums];
    private readonly double[] gain = new double[16];
    private readonly double[] bend = new double[16];
    private readonly bool[] sustain = new bool[16];
    private readonly int[] program = new int[16];
    private long clock;
    private int frameCount;

    public ChipMidiSynth()
    {
        backend = BackendFor(sound);
        Reset();
    }

    private Backend BackendFor(ChipSound s)
    {
        if (!backends.TryGetValue(s, out var b))
        {
            b = CreateBackend(s);
            if (b.ToneCount > MaxTones || b.DrumCount > MaxDrums) throw new InvalidOperationException("ChipMidiSynth: " + s + " 음 수가 표보다 큼");
            backends[s] = b;
        }
        return b;
    }

    /// <summary>쓰는 칩 (다음 <see cref="Reset"/>부터).</summary>
    public ChipSound Sound { get { return sound; } set { sound = value; backend = BackendFor(value); } }

    /// <summary>풍 s의 멜로디 음 수 (시험 · 표시용).</summary>
    public static int VoicesOf(ChipSound s) { var c = new ChipMidiSynth { Sound = s }; return c.ToneCount; }

    /// <summary>지금 소리의 멜로디 음 수 (PSG + SCC = 15, PSG = 6, FM-PAC = 15, PC엔진 = 12, NES = 6 …).</summary>
    public int ToneCount { get { return backend.ToneCount; } }

    /// <summary>지금 소리의 드럼 음 수 (FM-PAC는 리듬 모드라 0).</summary>
    public int DrumCount { get { return backend.DrumCount; } }

    /// <summary>풍마다 출력 크기 (같은 화음이 PSG + SCC와 비슷한 크기로 들리게 맞춘 값).</summary>
    public double FmPacGain { get; set; } = 1.15;
    public double PceGain { get; set; } = 0.85;
    public double NesGain { get; set; } = 0.65;
    public double MegaDriveGain { get; set; } = 0.33;
    public double GameBoyGain { get; set; } = 1.2;
    public double SnesGain { get; set; } = 0.7;
    public double X68000Gain { get; set; } = 0.42;
    /// <summary>X68000 PCM8 드럼 크기 (FM에 대해).</summary>
    public double X68000DrumGain { get; set; } = 0.6;
    public double Pc98Gain { get; set; } = 0.42;
    public double NeoGeoGain { get; set; } = 0.42;
    public double Cps1Gain { get; set; } = 0.42;
    public double Cps1PcmGain { get; set; } = 0.8;
    public double Sys16Gain { get; set; } = 0.42;
    public double Sys16PcmGain { get; set; } = 1.0;
    public double KonamiGain { get; set; } = 0.42;
    public double KonamiPcmGain { get; set; } = 1.4;
    public double NamcoGain { get; set; } = 0.42;
    public double NamcoPcmGain { get; set; } = 2.4;
    public double NamcoDrumGain { get; set; } = 0.65;
    public double SaaGain { get; set; } = 3.1;
    public double PokeyGain { get; set; } = 1.9;
    public double TaitoGain { get; set; } = 0.96;
    public double Cps2Gain { get; set; } = 0.5;
    public double Opl4Gain { get; set; } = 0.83;

    /// <summary>시험용: FM-PAC 리듬을 친 수.</summary>
    public int FmDrumHits { get; private set; }

    /// <summary>풍 하나의 이름 · 설명 · 설정 값.</summary>
    private readonly struct StyleInfo
    {
        public readonly ChipSound Sound;
        public readonly string Key, Label, Description, English;
        public StyleInfo(ChipSound s, string key, string label, string description, string english) { Sound = s; Key = key; Label = label; Description = description; English = english; }
    }

    private static readonly StyleInfo[] Styles =
    {
        new StyleInfo(ChipSound.PsgScc, "chip", "8-bit PSG + SCC", "8-bit PSG + SCC · SCC+ 15음 + PSG 드럼", "8-bit PSG + SCC (GXSCC style)"),
        new StyleInfo(ChipSound.Psg, "psg", "8-bit PSG", "8-bit PSG · 사각파 6음 + PSG 드럼", "8-bit PSG (GXSCC style)"),
        new StyleInfo(ChipSound.FmPac, "fmpac", "MSX FM-PAC", "MSX FM-PAC · YM2413 내장 악기 15음 + 리듬 모드", "8-bit MSX FM-PAC"),
        new StyleInfo(ChipSound.Pce, "pce", "PC엔진 (HES)", "PC엔진 · HuC6280 파형 12음 + 톤 · 노이즈 드럼", "8-bit PC Engine (HES)"),
        new StyleInfo(ChipSound.Nes, "nes", "NES (패미컴)", "NES · 2A03 사각파 4 + 삼각파 2 + 노이즈 드럼", "8-bit NES"),
        new StyleInfo(ChipSound.MegaDrive, "md", "메가드라이브", "메가드라이브 · YM2612 FM 12음 + SN76489 드럼", "8-bit Mega Drive"),
        new StyleInfo(ChipSound.GameBoy, "gb", "게임보이", "게임보이 · 사각파 4 + 파형 2 + 노이즈 드럼", "8-bit Game Boy"),
        new StyleInfo(ChipSound.Snes, "snes", "슈퍼패미컴", "슈퍼패미컴 · S-DSP BRR 샘플 13음 + 에코 + 샘플 · 노이즈 드럼", "8-bit Super Famicom"),
        new StyleInfo(ChipSound.X68000, "x68k", "X68000", "X68000 · YM2151 (OPM) FM 8음 + PCM8 ADPCM 드럼", "X68000 (YM2151 + ADPCM)"),
        new StyleInfo(ChipSound.Pc98, "pc98", "PC-98", "PC-98 · YM2608 (OPNA) FM 6음 + SSG 3음 + 리듬 음원", "PC-98 (YM2608 OPNA)"),
        new StyleInfo(ChipSound.NeoGeo, "neogeo", "네오지오", "네오지오 · YM2610 (OPNB) FM 4음 + SSG 3음 + ADPCM-A 드럼", "Neo Geo (YM2610 + ADPCM-A)"),
        new StyleInfo(ChipSound.Cps1, "cps1", "캡콤 CPS-1", "CPS-1 · YM2151 (OPM) FM 8음 + OKIM6295 ADPCM 드럼", "Capcom CPS-1 (YM2151 + OKIM6295)"),
        new StyleInfo(ChipSound.Sys16, "sys16", "세가 System 16", "System 16 · Out Run · YM2151 (OPM) FM 8음 + 세가 PCM 멜로디 7음 · 드럼", "Sega System 16 (YM2151 + SegaPCM)"),
        new StyleInfo(ChipSound.Konami, "konami", "코나미 GX", "Xexex · GX 계열 · YM2151 (OPM) FM 8음 + K054539 PCM 멜로디 4음 · 드럼 4음", "Konami GX (YM2151 + K054539)"),
        new StyleInfo(ChipSound.Namco, "namco", "남코 System 1 · 2", "System 1 · 2 · YM2151 (OPM) FM 8음 + CUS30 파형 메모리 8음 + C140 PCM 드럼", "Namco System 1/2 (YM2151 + CUS30 + C140)"),
        new StyleInfo(ChipSound.Saa, "saa", "게임 블래스터", "Game Blaster · SAA1099 둘: 사각파 9음 + 노이즈 드럼", "Game Blaster (SAA1099 x2)"),
        new StyleInfo(ChipSound.Pokey, "pokey", "아타리 POKEY", "아타리 8비트 스테레오 · POKEY 둘: 16비트 순음 3음 + 드럼 2음", "Atari POKEY (stereo)"),
        new StyleInfo(ChipSound.Taito, "taito", "타이토 MSM5232", "타이토 보드 · MSM5232 오르간 8음 + AY 드럼", "Taito (MSM5232 + AY)"),
        new StyleInfo(ChipSound.Cps2, "cps2", "캡콤 CPS-2", "CPS-2 · QSound PCM 16채널: 멜로디 12음 + 드럼 4음", "Capcom CPS-2 (QSound)"),
        new StyleInfo(ChipSound.Opl4, "opl4", "야마하 OPL4", "OPL4 (MoonSound) · YMF278B 웨이브테이블 PCM 24채널: 멜로디 18음 + 드럼 6음", "Yamaha OPL4 wavetable (YMF278B)"),
    };

    private static StyleInfo Info(ChipSound s)
    {
        foreach (var i in Styles) if (i.Sound == s) return i;
        return Styles[0];
    }

    /// <summary>Jukebox · 설정에 보일 이름.</summary>
    public static string Label(ChipSound s) { return Info(s).Label; }

    /// <summary>풍 묶음 (C11, v4.0.10): 목록이 20칸을 넘어 "기종 갈래"로 나눠 보인다.</summary>
    public const int GroupHome = 0, GroupComputer = 1, GroupArcade = 2, GroupCount = 3;

    /// <summary>풍 → 묶음 (가정용 게임기 · MSX / 컴퓨터 · 사운드 카드 / 아케이드 보드).</summary>
    public static int GroupOf(ChipSound s)
    {
        switch (s)
        {
            case ChipSound.X68000: case ChipSound.Pc98: case ChipSound.Saa: case ChipSound.Pokey: case ChipSound.Opl4: return GroupComputer;
            case ChipSound.NeoGeo: case ChipSound.Cps1: case ChipSound.Cps2: case ChipSound.Sys16: case ChipSound.Konami: case ChipSound.Namco: case ChipSound.Taito: return GroupArcade;
            default: return GroupHome;
        }
    }

    /// <summary>묶음 이름 (english = 설정 창 · Windows 소리 상자).</summary>
    public static string GroupName(int group, bool english)
    {
        switch (group)
        {
            case GroupComputer: return english ? "Computers · sound cards" : "컴퓨터 · 사운드 카드";
            case GroupArcade: return english ? "Arcade boards" : "아케이드 보드";
            default: return english ? "Game consoles · MSX" : "가정용 게임기 · MSX";
        }
    }

    /// <summary>설정 창 (영어)에 보일 이름.</summary>
    public static string EnglishLabel(ChipSound s) { return Info(s).English; }

    /// <summary>한 줄 설명 (상태 줄).</summary>
    public static string Description(ChipSound s) { return Info(s).Description; }

    /// <summary>설정 파일 값 (MidiSynth=psg · chip · fmpac · pce · nes · md · gb · snes …).</summary>
    public static string Key(ChipSound s) { return Info(s).Key; }

    /// <summary>설정 파일 값 → 풍. 칩 신디 값이 아니면 false.</summary>
    public static bool TryParse(string key, out ChipSound s)
    {
        s = ChipSound.PsgScc;
        foreach (var i in Styles)
            if (string.Equals(i.Key, (key ?? "").Trim(), StringComparison.OrdinalIgnoreCase)) { s = i.Sound; return true; }
        return false;
    }

    /// <summary>PSG만일 때 멜로디 PSG 출력에 곱하는 값 (사각파는 같은 볼륨에서 SCC 파형보다 크다).</summary>
    public double PsgToneGain { get; set; } = 0.6;

    /// <summary>전체 출력 크기 (칩 출력 합에 곱한다).</summary>
    public double MasterGain { get; set; } = 0.55;

    /// <summary>지금 울리는 멜로디 음 수 (시험용).</summary>
    public int ActiveTones { get { int n = 0; foreach (var t in tones) if (t.Active) n++; return n; } }
    public int ActiveDrums { get { int n = 0; foreach (var d in drums) if (d.Active) n++; return n; } }

    public void Reset()
    {
        backend.Reset();
        for (int v = 0; v < MaxTones; v++) tones[v] = new Tone { WaveId = -1, LastDiv = -1, LastVol = -1 };
        for (int v = 0; v < MaxDrums; v++) drums[v] = new DrumVoice();
        for (int c = 0; c < 16; c++) { gain[c] = ChannelGain(100, 127); bend[c] = 0; sustain[c] = false; program[c] = 0; }
        clock = 0;
        frameCount = 0;
        backend.Mixer();
    }

    // ------------------------------------------------------------ MIDI 쪽 (MidiPlayer가 부른다)

    /// <summary>채널 크기: GM 곡선 (볼륨 · 익스프레션 각각 제곱).</summary>
    public static double ChannelGain(int volume, int expression)
    {
        double v = volume / 127.0, e = expression / 127.0;
        return v * v * e * e;
    }

    public void SetChannelGain(int c, double g)
    {
        gain[c] = g;
        for (int v = 0; v < ToneCount; v++) if (tones[v].Active && tones[v].Channel == c) backend.WriteTone(v, true);
    }

    public void SetProgram(int c, int p) { program[c] = p & 127; }

    /// <param name="semis">벤드 (반음).</param>
    public void SetBend(int c, double semis)
    {
        bend[c] = semis;
        for (int v = 0; v < ToneCount; v++) if (tones[v].Active && tones[v].Channel == c) backend.WriteTone(v, true);
    }

    public void SetSustain(int c, bool on)
    {
        sustain[c] = on;
        if (on) return;
        for (int v = 0; v < ToneCount; v++)
            if (tones[v].Active && tones[v].Channel == c && tones[v].Sustained) { tones[v].Sustained = false; tones[v].KeyOn = false; tones[v].Frame = 0; }
    }

    /// <param name="note">원래 MIDI 음 (키오프 짝).</param>
    /// <param name="pitch">낼 음 (조옮김 포함).</param>
    public void NoteOn(int c, int note, double pitch, int velocity, bool drum)
    {
        if (drum) { DrumOn(c, (int)Math.Round(pitch), velocity); return; }
        // 같은 채널 · 같은 음이 울리면 그 음을 다시 친다
        int v = -1;
        for (int i = 0; i < ToneCount; i++) if (tones[i].Active && tones[i].Channel == c && tones[i].Note == note) { v = i; break; }
        int family = (program[c] & 127) >> 3;
        if (v < 0) v = AllocateTone(family);
        var patch = Families[family];
        int wave = (int)patch.Wave;
        tones[v] = new Tone
        {
            Active = true, KeyOn = true, Channel = c, Note = note, Velocity = velocity, Pitch = pitch, Patch = patch,
            Frame = 0, Env = patch.Attack > 0 ? 1.0 / (patch.Attack + 1) : 1.0, Age = clock,
            LastDiv = -1, LastVol = -1, WaveId = tones[v].WaveId, Program = program[c] & 127,
        };
        backend.NoteOn(v, wave, family);
        backend.WriteTone(v, true);
    }

    public void NoteOff(int c, int note)
    {
        for (int v = 0; v < ToneCount; v++)
        {
            if (!tones[v].Active || !tones[v].KeyOn || tones[v].Channel != c || tones[v].Note != note || tones[v].Sustained) continue;
            if (sustain[c]) { tones[v].Sustained = true; continue; }
            tones[v].KeyOn = false;
            tones[v].Frame = 0;
        }
    }

    /// <summary>채널 c(−1 = 모두)의 소리를 바로 끈다.</summary>
    public void AllOff(int c)
    {
        for (int v = 0; v < ToneCount; v++)
            if (tones[v].Active && (c < 0 || tones[v].Channel == c)) { tones[v].Active = false; backend.WriteTone(v, true); }
        for (int v = 0; v < DrumCount; v++)
            if (drums[v].Active && (c < 0 || drums[v].Channel == c)) { drums[v].Active = false; backend.DrumSilence(v); }
        backend.AllOff(c);
        backend.Mixer();
    }

    private int AllocateTone(int family)
    {
        int n = ToneCount;
        for (int v = 0; v < n; v++) if (!tones[v].Active && backend.Preferred(v, family)) return v;
        for (int v = 0; v < n; v++) if (!tones[v].Active) return v;
        // 놓은 음(릴리스 중)을 먼저, 그다음 가장 오래된 음 (NES는 같은 칸 안에서)
        int best = -1;
        long bestAge = long.MaxValue;
        for (int v = 0; v < n; v++)
        {
            if (!backend.Preferred(v, family)) continue;
            long age = tones[v].Age - (tones[v].KeyOn ? 0 : 1L << 40);
            if (age < bestAge) { best = v; bestAge = age; }
        }
        return best;
    }

    // ------------------------------------------------------------ 음높이 · 크기 도우미

    /// <summary>크기(0~1, 진폭) → PSG 볼륨 4비트: 한 단계 ≈ 3dB (15 = 0dB, 0 = 무음).</summary>
    public static int PsgVolume(double level)
    {
        if (level <= 0.0005) return 0;
        return Math.Max(0, Math.Min(15, (int)Math.Round(15 + 20 * Math.Log10(Math.Min(1, level)) / 3.0)));
    }

    private static double Hz(double semis) { return 440.0 * Math.Pow(2, (semis - 69) / 12.0); }

    /// <summary>음의 지금 높이 (반음, 벤드 · 비브라토 포함).</summary>
    private double SoundingPitch(ref Tone t)
    {
        double semis = t.Pitch + bend[t.Channel];
        if (t.Patch.VibDepth > 0 && t.Frame > t.Patch.VibDelay && t.KeyOn)
            semis += t.Patch.VibDepth * Math.Sin(2 * Math.PI * 6.0 * (t.Frame - t.Patch.VibDelay) / 60.0);
        return semis;
    }

    // ------------------------------------------------------------ 4연산자 FM 음색 (OPN · OPM 공용)

    /// <summary>FM 연산자 하나: DT · MUL · TL · KS · AR · D1R · D2R · SL · RR.</summary>
    private readonly struct FmOp
    {
        public readonly int Dt, Mul, Tl, Ks, Ar, D1r, D2r, Sl, Rr;
        public FmOp(int dt, int mul, int tl, int ks, int ar, int d1r, int d2r, int sl, int rr) { Dt = dt; Mul = mul; Tl = tl; Ks = ks; Ar = ar; D1r = d1r; D2r = d2r; Sl = sl; Rr = rr; }
    }

    /// <summary>4연산자 음색: 알고리즘 · 되먹임 · 연산자 1~4 (논리 순서).</summary>
    private sealed class FmVoice
    {
        public readonly int Alg, Fb;
        public readonly FmOp[] Ops;
        public FmVoice(int alg, int fb, params FmOp[] ops) { Alg = alg; Fb = fb; Ops = ops; }
    }

    private static FmOp O(int dt, int mul, int tl, int ks, int ar, int d1r, int d2r, int sl, int rr) { return new FmOp(dt, mul, tl, ks, ar, d1r, d2r, sl, rr); }

    /// <summary>GM 갈래 16개의 메가드라이브 FM 음색 (옛 게임 사운드 드라이버 같은 단순한 음색).</summary>
    private static readonly FmVoice[] MdVoices =
    {
        new FmVoice(4, 5, O(0, 1, 30, 1, 31, 10, 2, 3, 6), O(0, 1, 0, 1, 31, 8, 3, 4, 7), O(0, 3, 40, 1, 31, 12, 2, 3, 6), O(0, 1, 0, 1, 31, 7, 3, 5, 7)),        // 피아노
        new FmVoice(4, 0, O(0, 7, 35, 1, 31, 14, 4, 5, 6), O(0, 1, 0, 1, 31, 10, 5, 6, 6), O(0, 14, 40, 1, 31, 16, 5, 5, 6), O(0, 2, 6, 1, 31, 10, 5, 6, 6)),     // 크로매틱 타악기
        new FmVoice(7, 0, O(0, 1, 8, 0, 31, 0, 0, 0, 8), O(0, 2, 14, 0, 31, 0, 0, 0, 8), O(0, 4, 22, 0, 31, 0, 0, 0, 8), O(0, 8, 30, 0, 31, 0, 0, 0, 8)),          // 오르간
        new FmVoice(2, 6, O(0, 3, 28, 1, 31, 12, 4, 3, 6), O(0, 1, 35, 1, 31, 10, 3, 3, 6), O(0, 1, 30, 1, 31, 14, 4, 3, 6), O(0, 1, 0, 1, 31, 8, 4, 5, 7)),     // 기타
        new FmVoice(0, 6, O(0, 0, 24, 2, 31, 12, 6, 4, 8), O(0, 1, 30, 2, 31, 14, 6, 4, 8), O(0, 1, 26, 2, 31, 10, 4, 3, 8), O(0, 1, 0, 2, 31, 6, 2, 3, 8)),     // 베이스
        new FmVoice(4, 3, O(1, 1, 28, 0, 14, 3, 0, 1, 5), O(0, 1, 0, 0, 12, 2, 0, 2, 5), O(7, 1, 30, 0, 14, 3, 0, 1, 5), O(3, 1, 0, 0, 12, 2, 0, 2, 5)),          // 현악기
        new FmVoice(4, 3, O(1, 1, 30, 0, 10, 3, 0, 1, 5), O(0, 1, 0, 0, 9, 2, 0, 2, 5), O(7, 2, 34, 0, 10, 3, 0, 1, 5), O(3, 1, 2, 0, 9, 2, 0, 2, 5)),            // 앙상블
        new FmVoice(4, 6, O(0, 1, 22, 0, 18, 6, 0, 2, 6), O(0, 1, 0, 0, 20, 4, 0, 2, 6), O(0, 1, 24, 0, 18, 6, 0, 2, 6), O(0, 1, 0, 0, 20, 4, 0, 2, 6)),          // 금관
        new FmVoice(4, 4, O(0, 2, 30, 0, 22, 4, 0, 1, 7), O(0, 1, 0, 0, 22, 3, 0, 1, 7), O(0, 3, 34, 0, 22, 4, 0, 1, 7), O(0, 1, 2, 0, 22, 3, 0, 1, 7)),          // 리드(목관)
        new FmVoice(4, 0, O(0, 1, 50, 0, 20, 0, 0, 0, 7), O(0, 1, 0, 0, 20, 0, 0, 0, 7), O(0, 2, 60, 0, 20, 0, 0, 0, 7), O(0, 1, 10, 0, 20, 0, 0, 0, 7)),         // 파이프
        new FmVoice(4, 7, O(0, 1, 20, 0, 31, 2, 0, 1, 7), O(0, 1, 0, 0, 31, 2, 0, 1, 7), O(0, 2, 26, 0, 31, 2, 0, 1, 7), O(0, 1, 4, 0, 31, 2, 0, 1, 7)),          // 신스 리드
        new FmVoice(5, 3, O(0, 1, 30, 0, 10, 2, 0, 2, 4), O(1, 1, 6, 0, 10, 2, 0, 2, 4), O(7, 2, 10, 0, 10, 2, 0, 2, 4), O(3, 1, 6, 0, 10, 2, 0, 2, 4)),          // 신스 패드
        new FmVoice(5, 5, O(0, 3, 26, 0, 14, 2, 0, 2, 5), O(1, 1, 6, 0, 14, 2, 0, 2, 5), O(7, 5, 12, 0, 14, 2, 0, 2, 5), O(3, 2, 6, 0, 14, 2, 0, 2, 5)),          // 신스 효과
        new FmVoice(2, 5, O(0, 4, 30, 1, 31, 14, 4, 3, 6), O(0, 1, 36, 1, 31, 12, 3, 3, 6), O(0, 2, 32, 1, 31, 14, 4, 3, 6), O(0, 1, 0, 1, 31, 9, 4, 5, 7)),     // 민속 악기
        new FmVoice(4, 0, O(0, 5, 35, 1, 31, 16, 6, 5, 7), O(0, 1, 0, 1, 31, 12, 6, 6, 7), O(0, 9, 40, 1, 31, 18, 6, 5, 7), O(0, 1, 6, 1, 31, 12, 6, 6, 7)),     // 타악기
        new FmVoice(4, 7, O(0, 1, 20, 0, 31, 4, 0, 1, 6), O(0, 1, 0, 0, 31, 4, 0, 1, 6), O(0, 3, 24, 0, 31, 4, 0, 1, 6), O(0, 1, 4, 0, 31, 4, 0, 1, 6)),          // 효과음
    };

    // ------------------------------------------------------------ C12 (v4.0.11): 게임 음색 (hoot · VGM 곡에서 뽑은 FM 음색으로 갈래 바꾸기)

    private FmVoice[] gameVoices;

    /// <summary>지금 쓰는 게임 음색 뱅크 (null = 기본 메가드라이브 음색 <see cref="MdVoices"/>).</summary>
    public FmVoiceBank GameVoices { get; private set; }

    /// <summary>
    /// FM 풍 (메가드라이브 · X68000 · PC-98 · 네오지오 · CPS-1 · System 16 · 코나미 · 남코)의 GM 16갈래 음색을 게임 음색으로 (null = 기본).
    /// 뱅크에 비어 있는 갈래는 기본 음색. 다음 노트온부터 (울리는 음은 그대로).
    /// </summary>
    public void SetGameVoices(FmVoiceBank bank)
    {
        GameVoices = bank;
        if (bank == null) gameVoices = null;
        else
        {
            gameVoices = new FmVoice[MdVoices.Length];
            for (int f = 0; f < gameVoices.Length && f < FmVoiceBank.Families; f++)
            {
                var p = bank.Patches[f];
                if (p == null) continue;
                var ops = new FmOp[4];
                for (int o = 0; o < 4; o++)
                {
                    var q = p.Ops[o];
                    ops[o] = new FmOp(q.Dt & 7, q.Mul & 15, Math.Min(127, Math.Max(0, q.Tl)), q.Ks & 3, q.Ar & 31, q.D1r & 31, q.D2r & 31, q.Sl & 15, q.Rr & 15);
                }
                gameVoices[f] = new FmVoice(p.Alg & 7, p.Fb & 7, ops);
            }
        }
        for (int v = 0; v < MaxTones; v++) tones[v].WaveId = -1;   // 다음 노트온에 음색을 다시 넣는다
    }

    /// <summary>갈래 하나의 FM 음색: 게임 음색이 있으면 그것, 없으면 기본.</summary>
    private FmVoice Voice(int family)
    {
        var g = gameVoices;
        return g != null && family < g.Length && g[family] != null ? g[family] : MdVoices[family];
    }

    /// <summary>기본 음색 (시험 · 비교용, 갈래 0~15): 알고리즘 · 되먹임 · 연산자 9칸씩 (DT MUL TL KS AR D1R D2R SL RR).</summary>
    public static FmVoiceBank.Patch DefaultVoice(int family)
    {
        var v = MdVoices[family];
        var p = new FmVoiceBank.Patch { Alg = v.Alg, Fb = v.Fb };
        for (int o = 0; o < 4; o++) { var q = v.Ops[o]; p.Ops[o] = new FmVoiceBank.Op { Dt = q.Dt, Mul = q.Mul, Tl = q.Tl, Ks = q.Ks, Ar = q.Ar, D1r = q.D1r, D2r = q.D2r, Sl = q.Sl, Rr = q.Rr }; }
        return p;
    }

    /// <summary>알고리즘마다 캐리어 (논리 연산자 0~3).</summary>
    internal static bool Carrier(int alg, int op)
    {
        switch (alg)
        {
            case 7: return true;
            case 5: case 6: return op > 0;
            case 4: return op == 1 || op == 3;
            default: return op == 3;
        }
    }

    /// <summary>논리 연산자 1~4 → 레지스터 칸 (S1 +0, S2 +8, S3 +4, S4 +12).</summary>
    private static readonly int[] SlotOffset = { 0, 8, 4, 12 };

    /// <summary>OPN 계열 (YM2612 · YM2203 · YM2608 · YM2610) 채널 하나에 음색 (port = 뒤 3채널 쪽).</summary>
    private static void OpnLoadVoice(ISoundChip chip, int port, int ch, FmVoice fv)
    {
        for (int o = 0; o < 4; o++)
        {
            var op = fv.Ops[o];
            int r = SlotOffset[o] + ch;
            chip.Write(port, 0x30 + r, op.Dt << 4 | op.Mul);
            chip.Write(port, 0x40 + r, op.Tl);
            chip.Write(port, 0x50 + r, op.Ks << 6 | op.Ar);
            chip.Write(port, 0x60 + r, op.D1r);
            chip.Write(port, 0x70 + r, op.D2r);
            chip.Write(port, 0x80 + r, op.Sl << 4 | op.Rr);
            chip.Write(port, 0x90 + r, 0);
        }
        chip.Write(port, 0xB0 + ch, fv.Fb << 3 | fv.Alg);
        chip.Write(port, 0xB4 + ch, 0xC0);
    }

    /// <summary>1/60초: 엔벨로프 · 비브라토.</summary>
    private void FrameTones()
    {
        for (int v = 0; v < ToneCount; v++)
        {
            ref var t = ref tones[v];
            if (!t.Active) continue;
            t.Frame++;
            var p = t.Patch;
            if (t.KeyOn || t.Sustained)
            {
                if (t.Frame <= p.Attack) t.Env = (t.Frame + 1.0) / (p.Attack + 1);
                else if (t.Env > p.Sustain) t.Env = Math.Max(p.Sustain, t.Env * p.Decay);
                if (t.Env < 0.02 && p.Sustain <= 0) t.Active = false;   // 사라지는 소리 (피아노 · 타악기)
            }
            else
            {
                t.Env *= p.Release;
                if (t.Env < 0.02) t.Active = false;
            }
            backend.WriteTone(v, false);
        }
    }

    // ------------------------------------------------------------ 드럼

    private static DrumKind KindOf(int note, out double pitch)
    {
        pitch = note;
        switch (note)
        {
            case 35: case 36: pitch = 40; return DrumKind.Kick;
            case 38: case 40: case 39: pitch = 55; return DrumKind.Snare;
            case 37: pitch = 79; return DrumKind.Click;
            case 42: case 44: return DrumKind.ClosedHat;
            case 46: return DrumKind.OpenHat;
            case 49: case 51: case 52: case 53: case 55: case 57: case 59: return DrumKind.Cymbal;
            case 41: case 43: case 45: case 47: case 48: case 50: pitch = 43 + (note - 41) * 1.6; return DrumKind.Tom;
        }
        if (note >= 60 && note <= 68) { pitch = note; return DrumKind.Tom; }   // 봉고 · 콩가 · 팀발레스
        if (note == 54 || note == 69 || note == 70 || note == 82) return DrumKind.ClosedHat;   // 탬버린 · 카바사 · 마라카스 · 셰이커
        pitch = Math.Max(60, note + 12);
        return DrumKind.Click;
    }

    private static bool ToneKind(DrumKind k) { return k == DrumKind.Kick || k == DrumKind.Tom || k == DrumKind.Click; }

    private void DrumOn(int c, int note, int velocity)
    {
        var kind = KindOf(note, out double pitch);
        if (backend.DirectDrum(kind, Math.Pow(velocity / 127.0, 1.5) * gain[c])) return;
        // 같은 종류의 하이햇은 같은 채널을 이어 쓴다 (열린 → 닫힌 하이햇이 끊기게)
        int v = -1;
        if (kind == DrumKind.ClosedHat || kind == DrumKind.OpenHat)
            for (int i = 0; i < DrumCount; i++) if (drums[i].Active && (drums[i].Kind == DrumKind.ClosedHat || drums[i].Kind == DrumKind.OpenHat) && backend.DrumAllowed(i, kind)) { v = i; break; }
        if (v < 0)
        {
            long best = long.MaxValue;
            for (int i = 0; i < DrumCount; i++)
            {
                if (!backend.DrumAllowed(i, kind)) continue;
                long age = drums[i].Active ? drums[i].Age : long.MinValue + i;
                if (age < best) { best = age; v = i; }
            }
        }
        if (v < 0) return;
        double vel = velocity / 127.0;
        drums[v] = new DrumVoice { Active = true, Channel = c, Kind = kind, Frame = 0, Level = Math.Pow(vel, 1.5) * gain[c], Pitch = pitch, Age = clock };
        WriteDrum(v);
        backend.Mixer();
    }

    /// <summary>드럼 하나의 지금 프레임: 코어 엔벨로프 · 톤 음 (쓸어내림) · PSG 노이즈 주기를 정해 백엔드에.</summary>
    private void WriteDrum(int v)
    {
        ref var d = ref drums[v];
        int f = d.Frame;
        double env;
        double tonePitch = -1;
        int noise = -1;
        switch (d.Kind)
        {
            case DrumKind.Kick: env = 1 - f / 9.0; tonePitch = d.Pitch - f * 2.5; break;
            case DrumKind.Snare: env = 1 - f / 10.0; tonePitch = f < 3 ? d.Pitch - f * 3 : -1; noise = 7; break;
            case DrumKind.ClosedHat: env = 0.75 - f / 5.0; noise = 1; break;
            case DrumKind.OpenHat: env = 0.75 - f / 20.0; noise = 1; break;
            case DrumKind.Cymbal: env = 0.8 - f / 50.0; noise = 2; break;
            case DrumKind.Tom: env = 1 - f / 14.0; tonePitch = d.Pitch - f * 0.7; break;
            default: env = 0.8 - f / 4.0; tonePitch = d.Pitch; break;
        }
        if (env <= 0) { d.Active = false; backend.DrumEnded(v); return; }
        backend.Drum(v, d.Kind, env, d.Level, d.Pitch, tonePitch, noise, f);
    }

    private void FrameDrums()
    {
        bool any = false;
        for (int v = 0; v < DrumCount; v++)
        {
            if (!drums[v].Active) continue;
            drums[v].Frame++;
            WriteDrum(v);
            any = true;
        }
        if (any) backend.Mixer();
    }

    // ------------------------------------------------------------ 소리

    /// <summary>샘플 하나 (44100Hz, 모노를 좌우 같게).</summary>
    public void Generate(out double left, out double right)
    {
        if (++frameCount >= FrameSamples)
        {
            frameCount = 0;
            FrameTones();
            FrameDrums();
        }
        clock++;
        double s = backend.Generate();
        left = right = s * MasterGain;
    }
}
