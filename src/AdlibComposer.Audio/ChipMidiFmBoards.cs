using System;
using AdlibComposer.Audio.Chips;
using AdlibComposer.Formats;

namespace AdlibComposer.Audio;

/// <summary>
/// <see cref="ChipMidiSynth"/>의 hoot 기종 백엔드 (v3.0.2~): FM 컴퓨터 · 아케이드 보드 — X68000 (YM2151 + PCM8 ADPCM).
/// 음색은 메가드라이브와 같은 GM 16갈래 4연산자 표 (<see cref="MdVoices"/>, OPN · OPM 공용), 드럼은 만든 샘플을 칩 형식으로 인코딩해 넣는다.
/// </summary>
public sealed partial class ChipMidiSynth
{
    // ================================================================ OPM (YM2151) 도우미

    /// <summary>논리 연산자 1~4 (알고리즘 순서 M1 · C1 · M2 · C2) → OPM 레지스터 칸 (M1 +0, M2 +8, C1 +16, C2 +24).</summary>
    private static readonly int[] OpmSlotOffset = { 0, 16, 8, 24 };

    /// <summary>OPM 음 번호 (C# D D# E F F# G G# A A# B C) → KC 아래 4비트.</summary>
    private static readonly int[] OpmNoteCode = { 0, 1, 2, 4, 5, 6, 8, 9, 10, 12, 13, 14 };

    /// <summary>OPM 채널 하나에 음색 (좌우 켬, LFO 감도 0).</summary>
    private static void OpmLoadVoice(ISoundChip chip, int ch, FmVoice fv)
    {
        for (int o = 0; o < 4; o++)
        {
            var op = fv.Ops[o];
            int r = OpmSlotOffset[o] + ch;
            chip.Write(0, 0x40 + r, op.Dt << 4 | op.Mul);
            chip.Write(0, 0x60 + r, op.Tl);
            chip.Write(0, 0x80 + r, op.Ks << 6 | op.Ar);
            chip.Write(0, 0xA0 + r, op.D1r);
            chip.Write(0, 0xC0 + r, op.D2r);
            chip.Write(0, 0xE0 + r, op.Sl << 4 | op.Rr);
        }
        chip.Write(0, 0x20 + ch, 0xC0 | fv.Fb << 3 | fv.Alg);
        chip.Write(0, 0x38 + ch, 0);
    }

    /// <summary>Hz → OPM KC (옥타브 · 음 번호) · KF (1/64 반음). clock = 칩 클럭 (KC 0x4A = 440Hz는 3.579545MHz 기준).</summary>
    public static void OpmKeyCode(double hz, double clock, out int kc, out int kf)
    {
        double m = 69 + 12 * Math.Log(hz * Ym2151.DefaultClock / clock / 440.0, 2);
        double x = m - 13;   // C#0 = 0 (옥타브는 C#에서 시작)
        int oct = (int)Math.Floor(x / 12);
        double semi = x - oct * 12;
        if (oct < 0) { oct = 0; semi = 0; }
        if (oct > 7) { oct = 7; semi = 11 + 63 / 64.0; }
        int idx = Math.Min(11, (int)Math.Floor(semi));
        kf = Math.Max(0, Math.Min(63, (int)Math.Floor((semi - idx) * 64)));
        kc = oct << 4 | OpmNoteCode[idx];
    }

    /// <summary>OPM 음 노트온: 키를 놓고, 갈래가 바뀌었으면 음색을 넣는다.</summary>
    private static void OpmNoteOn(Ym2151 opm, int ch, ref Tone t, int family)
    {
        opm.Write(0, 0x08, ch);
        if (t.LastDiv >= 0) t.LastDiv &= 0x3FFF;
        if (t.WaveId != family) { OpmLoadVoice(opm, ch, MdVoices[family]); t.WaveId = family; }
    }

    /// <summary>OPM FM 음 하나: 크기 = 캐리어 TL (0.75dB 칸), 엔벨로프는 칩이. LastDiv = KC &lt;&lt; 6 | KF (13비트) | 0x4000 키 눌림.</summary>
    private void OpmWriteTone(Ym2151 opm, int ch, double clock, ref Tone t, bool force)
    {
        if (!t.Active)
        {
            if (t.LastDiv < 0 || (t.LastDiv & 0x4000) != 0 || force) opm.Write(0, 0x08, ch);
            if (t.LastDiv >= 0) t.LastDiv &= 0x3FFF;
            return;
        }
        bool key = t.KeyOn || t.Sustained;
        int att = FmAtt(Math.Pow(t.Velocity / 127.0, 1.5) * gain[t.Channel]);
        if (force || att != t.LastVol)
        {
            var fv = MdVoices[Math.Max(0, t.WaveId)];
            for (int o = 0; o < 4; o++)
                if (Carrier(fv.Alg, o)) opm.Write(0, 0x60 + OpmSlotOffset[o] + ch, Math.Min(127, fv.Ops[o].Tl + att));
            t.LastVol = att;
        }
        OpmKeyCode(Hz(SoundingPitch(ref t)), clock, out int kc, out int kf);
        int freq = kc << 6 | kf;
        int div = freq | (key ? 0x4000 : 0);
        if (force || div != t.LastDiv)
        {
            if (force || t.LastDiv < 0 || (t.LastDiv & 0x3FFF) != freq)
            {
                opm.Write(0, 0x28 + ch, kc);
                opm.Write(0, 0x30 + ch, kf << 2);
            }
            if (force || t.LastDiv < 0 || ((t.LastDiv & 0x4000) != 0) != key) opm.Write(0, 0x08, (key ? 0x78 : 0) | ch);
            t.LastDiv = div;
        }
    }

    /// <summary>OPM 8채널을 처음 상태로: 키 모두 놓음, 좌우 켬, LFO 감도 0.</summary>
    private static void OpmInit(Ym2151 opm)
    {
        for (int ch = 0; ch < 8; ch++) { opm.Write(0, 0x08, ch); opm.Write(0, 0x20 + ch, 0xC0); opm.Write(0, 0x38 + ch, 0); }
    }

    /// <summary>크기 → FM 캐리어 TL에 더할 감쇠 (0.75dB 칸).</summary>
    private static int FmAtt(double level)
    {
        return level <= 0.0001 ? 127 : Math.Min(127, (int)Math.Round(-20 * Math.Log10(Math.Min(1, level)) / 0.75));
    }

    // ================================================================ OPN (YM2612 · YM2608 · YM2610) FM 음 — 메가드라이브 · PC-98 · 네오지오 공용

    /// <summary>OPN 음 노트온: 키를 놓고, 갈래가 바뀌었으면 음색을 넣는다.</summary>
    private static void OpnNoteOn(OpnChip chip, int port, int ch, int keyCh, ref Tone t, int family)
    {
        chip.Write(0, 0x28, keyCh);
        if (t.LastDiv >= 0) t.LastDiv &= 0x3FFF;
        if (t.WaveId != family) { OpnLoadVoice(chip, port, ch, MdVoices[family]); t.WaveId = family; }
    }

    /// <summary>
    /// OPN FM 음 하나: 크기 = 캐리어 TL (0.75dB 칸), 엔벨로프는 칩이. 블록 · F번호는 clock / 144 기준 (OPN2 · OPNA · OPNB).
    /// LastDiv = 블록 · F번호 (14비트) | 0x4000 키 눌림. keyCh = 레지스터 28h 채널 번호 (0~2, 4~6).
    /// </summary>
    private void OpnWriteTone(OpnChip chip, int port, int ch, int keyCh, double clock, ref Tone t, bool force)
    {
        if (!t.Active)
        {
            if (t.LastDiv < 0 || (t.LastDiv & 0x4000) != 0 || force) chip.Write(0, 0x28, keyCh);
            if (t.LastDiv >= 0) t.LastDiv &= 0x3FFF;
            return;
        }
        bool key = t.KeyOn || t.Sustained;
        int att = FmAtt(Math.Pow(t.Velocity / 127.0, 1.5) * gain[t.Channel]);
        if (force || att != t.LastVol)
        {
            var fv = MdVoices[Math.Max(0, t.WaveId)];
            for (int o = 0; o < 4; o++)
                if (Carrier(fv.Alg, o)) chip.Write(port, 0x40 + SlotOffset[o] + ch, Math.Min(127, fv.Ops[o].Tl + att));
            t.LastVol = att;
        }
        double f = Hz(SoundingPitch(ref t));
        double fs = clock / 144;
        int block, fnum = 0;
        for (block = 0; block < 8; block++)
        {
            fnum = (int)Math.Round(f * (1 << 20) / (fs * Math.Pow(2, block - 1)));
            if (fnum < 2048) break;
        }
        block = Math.Min(7, block);
        fnum = Math.Max(1, Math.Min(2047, fnum));
        int freq = block << 11 | fnum;
        int div = freq | (key ? 0x4000 : 0);
        if (force || div != t.LastDiv)
        {
            if (force || (t.LastDiv & 0x3FFF) != freq || t.LastDiv < 0)
            {
                chip.Write(port, 0xA4 + ch, freq >> 8);
                chip.Write(port, 0xA0 + ch, freq & 0xFF);
            }
            if (force || t.LastDiv < 0 || ((t.LastDiv & 0x4000) != 0) != key) chip.Write(0, 0x28, (key ? 0xF0 : 0) | keyCh);
            t.LastDiv = div;
        }
    }

    /// <summary>OPN 칩 FM을 처음 상태로: LFO · 타이머 끔, 키 모두 놓음, 좌우 켬 (fmChannels = 3 또는 6).</summary>
    private static void OpnFmInit(OpnChip o, int fmChannels)
    {
        o.Write(0, 0x22, 0); o.Write(0, 0x27, 0);
        for (int c = 0; c < 7; c++) if (c != 3 && (c < 3 || fmChannels > 3)) o.Write(0, 0x28, c);
        for (int port = 0; port < (fmChannels > 3 ? 2 : 1); port++) for (int c = 0; c < 3; c++) o.Write(port, 0xB4 + c, 0xC0);
    }

    /// <summary>
    /// OPN 계열 SSG 채널 하나를 멜로디 음으로 (사각파, 크기 = 코어 엔벨로프 · 3dB 칸 볼륨). ssgClock = SSG 클럭 (분주 = 클럭 / 16f).
    /// LastDiv = 분주, LastVol = 볼륨.
    /// </summary>
    private void SsgWriteTone(ISoundChip chip, int sch, double ssgClock, ref Tone t, bool force)
    {
        int vol = 0, div = t.LastDiv;
        if (t.Active)
        {
            vol = PsgVolume(t.Env * Math.Pow(t.Velocity / 127.0, 1.5) * gain[t.Channel]);
            div = Math.Max(1, Math.Min(4095, (int)Math.Round(ssgClock / (16.0 * Hz(SoundingPitch(ref t))))));
        }
        if ((force || div != t.LastDiv) && div >= 0) { chip.Write(0, sch * 2, div & 0xFF); chip.Write(0, sch * 2 + 1, div >> 8); }
        t.LastDiv = div;
        if (force || vol != t.LastVol) chip.Write(0, 8 + sch, vol);
        t.LastVol = vol;
    }

    // ================================================================ PC-98 (YM2608 OPNA: FM 6 + SSG 3 + 리듬)

    /// <summary>PC-98 멜로디 음 수: FM 6 (0~5) + SSG 3 (6~8).</summary>
    public const int Pc98Voices = 9;

    /// <summary>
    /// PC-98 (PC-9801-86 · 스피크 보드 풍): YM2608 하나 — 멜로디 = FM 6채널 (메가드라이브 음색 표) 먼저, 모자라면 SSG 3채널 (사각파),
    /// 드럼 = 칩 리듬 음원 (BD · SD · CY · HH · TOM · RIM, PMD처럼 키 비트로 친다).
    /// </summary>
    private sealed class Pc98Backend : Backend
    {
        private readonly OpnChip opna = new OpnChip(OpnChip.Variant.Ym2608);
        private readonly Resampler rs;

        public Pc98Backend(ChipMidiSynth s) : base(s) { rs = new Resampler(opna, opna.NativeRate); }

        public override int ToneCount { get { return Pc98Voices; } }
        public override int DrumCount { get { return 0; } }
        /// <summary>FM 먼저 (SSG는 FM이 다 찼을 때).</summary>
        public override bool Preferred(int v, int family) { return v < 6; }

        public override void Reset()
        {
            opna.Reset();
            rs.Clear();
            opna.Write(0, 0x29, 0x80);   // FM 6채널 모드
            OpnFmInit(opna, 6);
            opna.Write(0, 0x07, 0x38);   // SSG: 톤만
            for (int i = 0; i < 3; i++) opna.Write(0, 0x08 + i, 0);
            opna.Write(0, 0x10, 0xBF);   // 리듬 모두 멈춤
            opna.Write(0, 0x11, 0x3F);   // 리듬 전체 크기 최대
            for (int i = 0; i < 6; i++) opna.Write(0, 0x18 + i, 0xC0 | 0x1C);
        }

        private static void Fm(int v, out int port, out int ch, out int keyCh) { port = v / 3; ch = v % 3; keyCh = v < 3 ? v : v + 1; }

        public override void NoteOn(int v, int wave, int family)
        {
            if (v >= 6) return;
            Fm(v, out int port, out int ch, out int keyCh);
            OpnNoteOn(opna, port, ch, keyCh, ref Tones[v], family);
        }

        public override void WriteTone(int v, bool force)
        {
            if (v >= 6) { S.SsgWriteTone(opna, v - 6, OpnChip.Ym2608Clock / 4, ref Tones[v], force); return; }
            Fm(v, out int port, out int ch, out int keyCh);
            S.OpnWriteTone(opna, port, ch, keyCh, OpnChip.Ym2608Clock, ref Tones[v], force);
        }

        /// <summary>리듬: 종류 → BD · SD · CY · HH · TOM · RIM, 크기 = 악기 레벨 (0.75dB 칸, 5비트).</summary>
        public override bool DirectDrum(DrumKind k, double level)
        {
            int i;
            switch (k)
            {
                case DrumKind.Kick: i = 0; break;
                case DrumKind.Snare: i = 1; break;
                case DrumKind.Cymbal: i = 2; break;
                case DrumKind.ClosedHat: case DrumKind.OpenHat: i = 3; break;
                case DrumKind.Tom: i = 4; break;
                default: i = 5; break;
            }
            if (level <= 0.0005) return true;
            int lv = Math.Max(0, 31 - FmAtt(level));
            opna.Write(0, 0x18 + i, 0xC0 | lv);
            opna.Write(0, 0x10, 1 << i);
            S.FmDrumHits++;
            return true;
        }

        public override void Drum(int v, DrumKind k, double env, double level, double basePitch, double tonePitch, int noise, int frame) { }
        public override void DrumSilence(int v) { }

        public override void AllOff(int c)
        {
            if (c < 0) opna.Write(0, 0x10, 0xBF);
        }

        public override double Generate() { return rs.Next() * S.Pc98Gain; }
    }

    // ================================================================ OKI ADPCM (X68000 MSM6258 · PCM8 · PDX) 인코더

    private static readonly int[] OkiScale =
    {
        16, 17, 19, 21, 23, 25, 28, 31, 34, 37, 41, 45, 50, 55, 60, 66, 73, 80, 88, 97, 107, 118, 130, 143, 157, 173, 190, 209,
        230, 253, 279, 307, 337, 371, 408, 449, 494, 544, 598, 658, 724, 796, 876, 963, 1060, 1166, 1282, 1411, 1552,
    };
    private static readonly int[] OkiLevelChange = { -1, -1, -1, -1, 2, 4, 6, 8 };

    /// <summary>
    /// 16비트 PCM → OKI ADPCM (바이트마다 아래 니블 먼저, X68000 PDX와 같은 순서). 풀이는 <see cref="MdxPdx"/>와 같은 10비트 누적
    /// (단계 표 49칸): 니블마다 풀었을 때 가장 가까운 값을 고른다.
    /// </summary>
    public static byte[] EncodeOkiAdpcm(short[] pcm)
    {
        var o = new byte[(pcm.Length + 1) / 2];
        int slevel = 0, last = 0;
        for (int i = 0; i < pcm.Length; i++)
        {
            int target = pcm[i] / 32;
            int bestN = 0, bestErr = int.MaxValue, bestLast = last;
            for (int n = 0; n < 16; n++)
            {
                int d = ((n & 7) * 2 + 1) * OkiScale[slevel] >> 3;
                if (n > 7) d = -d;
                int v = Math.Max(-1024, Math.Min(1023, last + d));
                int err = Math.Abs(v - target);
                if (err < bestErr) { bestErr = err; bestN = n; bestLast = v; }
            }
            last = bestLast;
            slevel = Math.Max(0, Math.Min(48, slevel + OkiLevelChange[bestN & 7]));
            if ((i & 1) == 0) o[i / 2] = (byte)bestN; else o[i / 2] |= (byte)(bestN << 4);
        }
        return o;
    }

    // ================================================================ 만든 드럼 샘플

    /// <summary>드럼 샘플 번호: 킥 · 스네어 · 닫힌 하이햇 · 열린 하이햇 · 심벌 · 탐 낮음 · 가운데 · 높음 · 클릭.</summary>
    private const int DrumKick = 0, DrumSnare = 1, DrumClosedHat = 2, DrumOpenHat = 3, DrumCymbal = 4, DrumTomLow = 5, DrumClick = 8, DrumSamples = 9;

    /// <summary>드럼 샘플 9개를 rate Hz로 만든다 (모든 PCM 칩 풍이 같이 쓴다).</summary>
    internal static short[][] SynthDrumKit(int rate)
    {
        var rnd = new Random(1234);
        var kit = new short[DrumSamples][];
        kit[DrumKick] = SynthKick(rate);
        kit[DrumSnare] = SynthSnare(rate, rnd);
        kit[DrumClosedHat] = SynthNoise(rate, 0.06, 60, 0.55, rnd);
        kit[DrumOpenHat] = SynthNoise(rate, 0.35, 9, 0.5, rnd);
        kit[DrumCymbal] = SynthNoise(rate, 0.9, 4, 0.45, rnd);
        for (int i = 0; i < 3; i++) kit[DrumTomLow + i] = SynthTom(rate, 95 * Math.Pow(1.4, i));
        kit[DrumClick] = SynthTom(rate, 900, 0.03);
        return kit;
    }

    /// <summary>쇳소리 노이즈 (고역만 남김): 길이 초 · 줄어드는 빠르기 · 크기.</summary>
    private static short[] SynthNoise(int rate, double seconds, double decay, double amp, Random rnd)
    {
        var s = new short[(int)(rate * seconds)];
        double prev = 0;
        for (int i = 0; i < s.Length; i++)
        {
            double t = i / (double)rate;
            double n = rnd.NextDouble() * 2 - 1;
            double hp = n - prev;   // 1차 고역 통과
            prev = n;
            s[i] = (short)Math.Max(-32000, Math.Min(32000, hp * 0.5 * amp * 32000 * Math.Exp(-t * decay)));
        }
        return s;
    }

    /// <summary>탐: 사인을 조금 쓸어내림 (hz에서 0.7배까지).</summary>
    private static short[] SynthTom(int rate, double hz, double seconds = 0.35)
    {
        var s = new short[(int)(rate * seconds)];
        double ph = 0;
        for (int i = 0; i < s.Length; i++)
        {
            double t = i / (double)rate;
            ph += 2 * Math.PI * hz * (0.7 + 0.3 * Math.Exp(-t * 12)) / rate;
            s[i] = (short)(Math.Sin(ph) * 24000 * Math.Exp(-t * 9));
        }
        return s;
    }

    /// <summary>드럼 종류 · 음 → 샘플 번호 (탐은 음 높이로 낮음 · 가운데 · 높음).</summary>
    private static int DrumSample(DrumKind k, double pitch)
    {
        switch (k)
        {
            case DrumKind.Kick: return DrumKick;
            case DrumKind.Snare: return DrumSnare;
            case DrumKind.ClosedHat: return DrumClosedHat;
            case DrumKind.OpenHat: return DrumOpenHat;
            case DrumKind.Cymbal: return DrumCymbal;
            case DrumKind.Tom: return DrumTomLow + (pitch < 47 ? 0 : pitch < 53 ? 1 : 2);
            default: return DrumClick;
        }
    }

    // ================================================================ YM2610 ADPCM-A 인코더

    private static readonly int[] AdpcmASteps =
    {
        16, 17, 19, 21, 23, 25, 28, 31, 34, 37, 41, 45, 50, 55, 60, 66, 73, 80, 88, 97, 107, 118, 130, 143, 157, 173, 190, 209, 230, 253,
        279, 307, 337, 371, 408, 449, 494, 544, 598, 658, 724, 796, 876, 963, 1060, 1166, 1282, 1411, 1552,
    };
    private static readonly int[] AdpcmAStepInc = { -1, -1, -1, -1, 2, 5, 7, 9 };

    /// <summary>
    /// 16비트 PCM → YM2610 ADPCM-A (바이트마다 위 니블 먼저, 12비트 누적이 4096에서 돌아감). 니블마다 풀었을 때 가장 가까운 값을 고른다.
    /// 길이는 256바이트 단위로 채운다 (칩 주소 단위).
    /// </summary>
    public static byte[] EncodeAdpcmA(short[] pcm)
    {
        int bytes = (pcm.Length + 1) / 2;
        var o = new byte[(bytes + 255) / 256 * 256];
        int acc = 0, idx = 0;
        for (int i = 0; i < o.Length * 2; i++)
        {
            int target = i < pcm.Length ? pcm[i] >> 4 : 0;
            int bestN = 0, bestErr = int.MaxValue, bestAcc = acc;
            for (int n = 0; n < 16; n++)
            {
                int d = (2 * (n & 7) + 1) * AdpcmASteps[idx] / 8;
                if ((n & 8) != 0) d = -d;
                int a = (acc + d) & 0xFFF;
                int v = (short)(a << 4) >> 4;
                int err = Math.Abs(v - target);
                if (err < bestErr) { bestErr = err; bestN = n; bestAcc = a; }
            }
            acc = bestAcc;
            idx = Math.Max(0, Math.Min(48, idx + AdpcmAStepInc[bestN & 7]));
            if ((i & 1) == 0) o[i / 2] = (byte)(bestN << 4); else o[i / 2] |= (byte)bestN;
        }
        return o;
    }

    // ================================================================ 네오지오 (YM2610: FM 4 + SSG 3 + ADPCM-A 6)

    /// <summary>네오지오 멜로디 음 수: FM 4 (0~3) + SSG 3 (4~6).</summary>
    public const int NeoGeoVoices = 7;
    /// <summary>ADPCM-A 드럼 음 수.</summary>
    public const int NeoGeoDrums = 6;

    private static byte[] neoRom;
    private static int[] neoStart, neoEnd;

    /// <summary>드럼 9개를 ADPCM-A (8MHz / 432 ≈ 18.5kHz)로 담은 ROM과 샘플마다 시작 · 끝 (256바이트 단위).</summary>
    private static byte[] NeoGeoRom
    {
        get
        {
            if (neoRom != null) return neoRom;
            var kit = SynthDrumKit((int)Math.Round(OpnChip.Ym2610Clock / 432));
            var parts = new byte[kit.Length][];
            int total = 0;
            for (int i = 0; i < kit.Length; i++) { parts[i] = EncodeAdpcmA(kit[i]); total += parts[i].Length; }
            var rom = new byte[total];
            neoStart = new int[kit.Length]; neoEnd = new int[kit.Length];
            int at = 0;
            for (int i = 0; i < kit.Length; i++)
            {
                Array.Copy(parts[i], 0, rom, at, parts[i].Length);
                neoStart[i] = at >> 8;
                neoEnd[i] = (at + parts[i].Length - 1) >> 8;
                at += parts[i].Length;
            }
            return neoRom = rom;
        }
    }

    /// <summary>
    /// 네오지오 (MVS · AES): YM2610 하나 — 멜로디 = FM 4채널 (칩의 1 · 2 · 4 · 5번, 메가드라이브 음색 표) 먼저, 모자라면 SSG 3채널,
    /// 드럼 = ADPCM-A 6채널에 만든 드럼 샘플 (처음 한 번 치고 끝은 샘플이).
    /// </summary>
    private sealed class NeoGeoBackend : Backend
    {
        private readonly OpnChip opnb = new OpnChip(OpnChip.Variant.Ym2610);
        private readonly Resampler rs;

        public NeoGeoBackend(ChipMidiSynth s) : base(s)
        {
            rs = new Resampler(opnb, opnb.NativeRate);
        }

        public override int ToneCount { get { return NeoGeoVoices; } }
        public override int DrumCount { get { return NeoGeoDrums; } }
        /// <summary>FM 먼저 (SSG는 FM이 다 찼을 때).</summary>
        public override bool Preferred(int v, int family) { return v < 4; }

        public override void Reset()
        {
            opnb.Reset();
            opnb.LoadAdpcmA(NeoGeoRom, 0);
            rs.Clear();
            OpnFmInit(opnb, 6);
            opnb.Write(0, 0x07, 0x38);   // SSG: 톤만
            for (int i = 0; i < 3; i++) opnb.Write(0, 0x08 + i, 0);
            opnb.Write(1, 0x00, 0xBF);   // ADPCM-A 모두 멈춤
            opnb.Write(1, 0x01, 0x3F);   // ADPCM-A 전체 크기 최대
            for (int i = 0; i < 6; i++) opnb.Write(1, 0x08 + i, 0xC0 | 0x1F);
        }

        /// <summary>FM 음 v (0~3) → 칩 채널 1 · 2 (포트 0) · 4 · 5 (포트 1).</summary>
        private static void Fm(int v, out int port, out int ch, out int keyCh) { port = v / 2; ch = 1 + v % 2; keyCh = port * 4 + ch; }

        public override void NoteOn(int v, int wave, int family)
        {
            if (v >= 4) return;
            Fm(v, out int port, out int ch, out int keyCh);
            OpnNoteOn(opnb, port, ch, keyCh, ref Tones[v], family);
        }

        public override void WriteTone(int v, bool force)
        {
            if (v >= 4) { S.SsgWriteTone(opnb, v - 4, OpnChip.Ym2610Clock / 4, ref Tones[v], force); return; }
            Fm(v, out int port, out int ch, out int keyCh);
            S.OpnWriteTone(opnb, port, ch, keyCh, OpnChip.Ym2610Clock, ref Tones[v], force);
        }

        public override void Drum(int v, DrumKind k, double env, double level, double basePitch, double tonePitch, int noise, int frame)
        {
            if (frame != 0) return;
            int n = DrumSample(k, basePitch);
            int lv = Math.Max(0, 31 - FmAtt(level));
            opnb.Write(1, 0x00, 0x80 | 1 << v);
            opnb.Write(1, 0x08 + v, 0xC0 | lv);
            opnb.Write(1, 0x10 + v, neoStart[n] & 0xFF); opnb.Write(1, 0x18 + v, neoStart[n] >> 8);
            opnb.Write(1, 0x20 + v, neoEnd[n] & 0xFF); opnb.Write(1, 0x28 + v, neoEnd[n] >> 8);
            opnb.Write(1, 0x00, 1 << v);
        }

        public override void DrumSilence(int v) { opnb.Write(1, 0x00, 0x80 | 1 << v); }

        public override double Generate() { return rs.Next() * S.NeoGeoGain; }
    }

    // ================================================================ X68000 (YM2151 4MHz + PCM8)

    /// <summary>X68000 YM2151 클럭 (4MHz).</summary>
    public const double X68000OpmClock = 4000000;
    /// <summary>PCM8 드럼 음 수 (채널 0~3).</summary>
    public const int X68000Drums = 4;

    private static MdxPdx x68Kit;

    /// <summary>드럼 9개를 15.6kHz OKI ADPCM으로 담은 PDX (뱅크 하나: 96음 머리 768바이트 + 데이터) — X68000 PCM8에 그대로.</summary>
    private static MdxPdx X68000Kit
    {
        get
        {
            if (x68Kit != null) return x68Kit;
            var kit = SynthDrumKit(15600);
            var data = new byte[kit.Length][];
            int total = 768;
            for (int i = 0; i < kit.Length; i++) { data[i] = EncodeOkiAdpcm(kit[i]); if ((data[i].Length & 1) != 0) Array.Resize(ref data[i], data[i].Length + 1); total += data[i].Length; }
            var pdx = new byte[total];
            int at = 768;
            for (int i = 0; i < kit.Length; i++)
            {
                int h = i * 8, size = data[i].Length;
                pdx[h] = (byte)(at >> 24); pdx[h + 1] = (byte)(at >> 16); pdx[h + 2] = (byte)(at >> 8); pdx[h + 3] = (byte)at;
                pdx[h + 4] = (byte)(size >> 24); pdx[h + 5] = (byte)(size >> 16); pdx[h + 6] = (byte)(size >> 8); pdx[h + 7] = (byte)size;
                Array.Copy(data[i], 0, pdx, at, size);
                at += size;
            }
            return x68Kit = new MdxPdx(pdx);
        }
    }

    /// <summary>X68000: 멜로디 = YM2151 8채널 (메가드라이브 음색 표), 드럼 = PCM8 채널 0~3 (15.6kHz ADPCM 샘플, 처음 한 번 치고 끝은 샘플이).</summary>
    private sealed class X68000Backend : Backend
    {
        private readonly Ym2151 opm = new Ym2151(X68000OpmClock);
        private readonly Resampler rs;
        private readonly Pcm8Chip pcm8 = new Pcm8Chip(X68000Kit);

        public X68000Backend(ChipMidiSynth s) : base(s) { rs = new Resampler(opm, opm.NativeRate); }

        public override int ToneCount { get { return X68000Voices; } }
        public override int DrumCount { get { return X68000Drums; } }

        public override void Reset()
        {
            opm.Reset();
            rs.Clear();
            OpmInit(opm);
            pcm8.Reset();
        }

        public override void NoteOn(int v, int wave, int family) { OpmNoteOn(opm, v, ref Tones[v], family); }

        public override void WriteTone(int v, bool force) { S.OpmWriteTone(opm, v, X68000OpmClock, ref Tones[v], force); }

        public override void Drum(int v, DrumKind k, double env, double level, double basePitch, double tonePitch, int noise, int frame)
        {
            if (frame != 0) return;
            pcm8.Write(0, Pcm8Chip.Op.NoteOff << 3 | v, 0);
            pcm8.Write(0, Pcm8Chip.Op.Freq << 3 | v, 4);   // 15.6kHz ADPCM
            pcm8.Write(0, Pcm8Chip.Op.Volume << 3 | v, Math.Max(0, Math.Min(Pcm8Chip.MaxVolume, (int)Math.Round(level * Pcm8Chip.MaxVolume))));
            pcm8.Write(0, Pcm8Chip.Op.NoteOn << 3 | v, DrumSample(k, basePitch));
        }

        public override void DrumSilence(int v) { pcm8.Write(0, Pcm8Chip.Op.NoteOff << 3 | v, 0); }

        public override double Generate()
        {
            double s = rs.Next() * S.X68000Gain;
            pcm8.Generate(out int l, out int r);
            s += (l + r) * 0.5 * S.X68000Gain * S.X68000DrumGain;
            return s;
        }
    }
}
