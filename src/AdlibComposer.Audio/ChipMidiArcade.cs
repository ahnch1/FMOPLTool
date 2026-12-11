using System;
using AdlibComposer.Audio.Chips;

namespace AdlibComposer.Audio;

/// <summary>
/// <see cref="ChipMidiSynth"/>의 아케이드 보드 백엔드 (v3.0.5~): YM2151 FM 8음 + PCM 칩 한 종류.
/// PCM 칩은 <see cref="PcmVoices"/>로 감싸 "음 칸" 여럿으로 쓴다: 음높이를 바꿀 수 있는 칩은 앞 칸을 멜로디 (갈래 파형 한 주기를 되풀이하는 샘플),
/// 뒤 칸을 드럼 (<see cref="SynthDrumKit"/>을 칩 형식으로 인코딩한 가짜 ROM). 음높이를 못 바꾸는 칩 (OKIM6295)은 드럼만.
/// </summary>
public sealed partial class ChipMidiSynth
{
    // ================================================================ PCM 칩 → 음 칸

    /// <summary>PCM 칩 하나를 음 칸으로: 샘플 번호 0~8 = 드럼 키트, 9~17 = 갈래 파형 (되풀이, <see cref="WaveSample"/>).</summary>
    private abstract class PcmVoices
    {
        /// <summary>칩 채널 수.</summary>
        public abstract int Channels { get; }
        /// <summary>음높이를 바꿀 수 있는가 (멜로디로 쓸 수 있는가).</summary>
        public abstract bool Pitched { get; }
        public abstract void Reset();
        /// <summary>채널 ch에서 샘플을 처음부터. hz = 파형 샘플이면 낼 음 (Hz), 드럼이면 0 (샘플 그대로). level = 크기 0~1.</summary>
        public abstract void Play(int ch, int sample, double hz, double level);
        /// <summary>울리는 파형 샘플의 음높이 · 크기를 바꿈.</summary>
        public virtual void Update(int ch, double hz, double level) { }
        public abstract void Stop(int ch);
        /// <summary>44.1kHz 모노 샘플 하나.</summary>
        public abstract double Generate();
    }

    /// <summary>갈래 파형 번호 → 샘플 번호.</summary>
    private static int WaveSample(Wave w) { return DrumSamples + (int)w; }

    /// <summary>갈래 파형 한 주기를 len칸 16비트로 (크기 ≈ 0.75).</summary>
    private static short[] WaveCycle(int wave, int len)
    {
        var s = new short[len];
        for (int i = 0; i < len; i++)
        {
            double x = i * 32.0 / len;
            int a = (int)x, b = (a + 1) & 31;
            double v = Waves[wave][a] + (Waves[wave][b] - Waves[wave][a]) * (x - a);   // 32칸 표를 늘림
            s[i] = (short)Math.Round(v / 120.0 * 24000);
        }
        return s;
    }

    /// <summary>크기 0~1 → 감쇠 (dB, 0 이상).</summary>
    private static double AttDb(double level) { return level <= 0.00001 ? 100 : -20 * Math.Log10(Math.Min(1, level)); }

    // ================================================================ OKI MSM6295 (드럼만)

    private static readonly int[] Oki6295Steps = BuildOki6295Steps();
    private static int[] BuildOki6295Steps()
    {
        var t = new int[49];
        for (int i = 0; i < 49; i++) t[i] = (int)Math.Floor(16.0 * Math.Pow(11.0 / 10.0, i));
        return t;
    }
    private static readonly int[] Oki6295Shift = { -1, -1, -1, -1, 2, 4, 6, 8 };

    /// <summary>16비트 PCM → OKI MSM6295 ADPCM (바이트마다 위 니블 먼저, 12비트 신호). 니블마다 풀었을 때 가장 가까운 값.</summary>
    public static byte[] EncodeOki6295(short[] pcm)
    {
        var o = new byte[(pcm.Length + 1) / 2];
        int signal = 0, step = 0;
        for (int i = 0; i < pcm.Length; i++)
        {
            int target = pcm[i] >> 4;
            int bestN = 0, bestErr = int.MaxValue, bestSig = signal;
            for (int n = 0; n < 16; n++)
            {
                int ss = Oki6295Steps[step];
                int diff = ss >> 3;
                if ((n & 1) != 0) diff += ss >> 2;
                if ((n & 2) != 0) diff += ss >> 1;
                if ((n & 4) != 0) diff += ss;
                int s = Math.Max(-2048, Math.Min(2047, signal + ((n & 8) != 0 ? -diff : diff)));
                int err = Math.Abs(s - target);
                if (err < bestErr) { bestErr = err; bestN = n; bestSig = s; }
            }
            signal = bestSig;
            step = Math.Max(0, Math.Min(48, step + Oki6295Shift[bestN & 7]));
            if ((i & 1) == 0) o[i / 2] = (byte)(bestN << 4); else o[i / 2] |= (byte)bestN;
        }
        return o;
    }

    /// <summary>OKIM6295 ROM: 구절 표 (구절 n = n × 8: 시작 · 끝 3바이트씩) + 드럼 9개 (칩 속도로 만든 샘플).</summary>
    internal static byte[] BuildOki6295Rom(double chipRate)
    {
        var kit = SynthDrumKit((int)Math.Round(chipRate));
        var data = new byte[kit.Length][];
        int total = 0x400;
        for (int i = 0; i < kit.Length; i++) { data[i] = EncodeOki6295(kit[i]); total += data[i].Length; }
        var rom = new byte[total];
        int at = 0x400;
        for (int i = 0; i < kit.Length; i++)
        {
            int end = at + data[i].Length - 1;
            rom[i * 8] = (byte)(at >> 16); rom[i * 8 + 1] = (byte)(at >> 8); rom[i * 8 + 2] = (byte)at;
            rom[i * 8 + 3] = (byte)(end >> 16); rom[i * 8 + 4] = (byte)(end >> 8); rom[i * 8 + 5] = (byte)end;
            Array.Copy(data[i], 0, rom, at, data[i].Length);
            at += data[i].Length;
        }
        return rom;
    }

    private static byte[] okiRom;

    /// <summary>OKIM6295 1MHz · 핀7 높음 (7.58kHz): 4채널, 음높이 없음 (드럼만). 크기 = 감쇠 3dB 칸 (0~8).</summary>
    private sealed class OkiVoices : PcmVoices
    {
        private readonly Okim6295 oki = new Okim6295(Okim6295.DefaultClock, true, Rate);

        public OkiVoices()
        {
            if (okiRom == null) okiRom = BuildOki6295Rom(Okim6295.DefaultClock / 132.0);
            oki.LoadRom(okiRom, 0);
        }

        public override int Channels { get { return 4; } }
        public override bool Pitched { get { return false; } }
        public override void Reset() { oki.Reset(); }

        public override void Play(int ch, int sample, double hz, double level)
        {
            if (sample >= DrumSamples) return;
            int att = Math.Max(0, Math.Min(8, (int)Math.Round(AttDb(level) / 3)));
            oki.Write(0, 0, 0x08 << ch);
            oki.Write(0, 0, 0x80 | sample);
            oki.Write(0, 0, (0x10 << ch) | att);
        }

        public override void Stop(int ch) { oki.Write(0, 0, 0x08 << ch); }

        public override double Generate() { oki.Generate(out int l, out int r); return (l + r) * 0.5; }
    }

    // ================================================================ 음높이 있는 8 · 16비트 PCM 칩 공용: 샘플 은행

    /// <summary>
    /// 칩 ROM에 넣을 샘플들: 드럼 9개 (칩 속도로 만든 것) + 갈래 파형 9개 × 한 주기 길이 여럿 (되풀이용).
    /// 파형 한 주기 길이 L을 음마다 골라 (속도 = f × L이 칩 한계 안에서 가장 크게) 음높이 오차를 줄인다.
    /// </summary>
    private sealed class SampleBank
    {
        /// <summary>파형 한 주기 길이 (큰 것부터).</summary>
        public static readonly int[] CycleLengths = { 512, 256, 128, 64, 32, 16, 8, 4 };
        public readonly short[][] Drums;
        public readonly double Rate;

        public SampleBank(double chipRate) { Rate = chipRate; Drums = SynthDrumKit((int)Math.Round(chipRate)); }

        /// <summary>파형 w의 한 주기 L칸을 rep번 되풀이 (칩이 정한 최소 길이를 채우려고).</summary>
        public static short[] Cycle(int w, int len, int rep)
        {
            var one = WaveCycle(w, len);
            var s = new short[len * rep];
            for (int i = 0; i < s.Length; i++) s[i] = one[i % len];
            return s;
        }

        /// <summary>
        /// f Hz를 낼 주기 길이 번호: 칩 샘플마다 읽는 칸 (f × L / 칩 속도)이 maxStep 이하인 가장 긴 L.
        /// </summary>
        public static int PickLength(double hz, double chipRate, double maxStep)
        {
            for (int i = 0; i < CycleLengths.Length; i++) if (hz * CycleLengths[i] / chipRate <= maxStep) return i;
            return CycleLengths.Length - 1;
        }

        /// <summary>칩 ROM에 넣을 샘플 목록: 드럼 9개 (칩 속도) 다음에 파형 w마다 길이 표 순서로 (한 주기를 minLen칸 이상이 되게 되풀이).</summary>
        public static System.Collections.Generic.List<short[]> Parts(double chipRate, int minLen)
        {
            var parts = new System.Collections.Generic.List<short[]>(new SampleBank(chipRate).Drums);
            for (int w = 0; w < Waves.Length; w++)
                foreach (int len in CycleLengths) parts.Add(Cycle(w, len, Math.Max(1, minLen / len)));
            return parts;
        }

        /// <summary>
        /// 음 칸이 칠 샘플 → <see cref="Parts"/> 목록 번호. 파형이면 f Hz에 맞는 길이를 골라 len에 (드럼이면 0).
        /// </summary>
        public static int Index(int sample, double hz, double chipRate, double maxStep, out int len)
        {
            len = 0;
            if (sample < DrumSamples) return sample;
            int li = PickLength(hz, chipRate, maxStep);
            len = CycleLengths[li];
            return DrumSamples + (sample - DrumSamples) * CycleLengths.Length + li;
        }

        /// <summary><see cref="Parts"/> 목록 번호 → 파형 한 주기 길이 (드럼이면 0).</summary>
        public static int LengthOf(int index) { return index < DrumSamples ? 0 : CycleLengths[(index - DrumSamples) % CycleLengths.Length]; }
    }

    // ================================================================ 세가 PCM (315-5218, System 16 · Out Run)

    private static byte[] segaRom;
    /// <summary>샘플마다 [뱅크, 시작 쪽 (256바이트), 끝 쪽]: 드럼 0~8, 파형 = 9 + w × 길이 수 + 길이 번호.</summary>
    private static int[][] segaMap;

    /// <summary>세가 PCM ROM: 8비트 부호 없는 PCM, 샘플은 256바이트 쪽 단위 · 64KB 뱅크를 넘지 않게.</summary>
    private static void BuildSegaRom(double chipRate)
    {
        var parts = SampleBank.Parts(chipRate, 256);
        var rom = new System.Collections.Generic.List<byte>();
        var map = new int[parts.Count][];
        for (int i = 0; i < parts.Count; i++)
        {
            int size = (parts[i].Length + 255) / 256 * 256;
            int inBank = rom.Count & 0xFFFF;
            if (inBank + size > 0x10000) while ((rom.Count & 0xFFFF) != 0) rom.Add(0x80);   // 다음 뱅크로
            int at = rom.Count;
            for (int j = 0; j < size; j++) rom.Add((byte)(j < parts[i].Length ? (parts[i][j] >> 8) + 0x80 : 0x80));
            map[i] = new[] { at >> 16, (at & 0xFFFF) >> 8, ((at & 0xFFFF) + size - 1) >> 8 };
        }
        segaRom = rom.ToArray();
        segaMap = map;
    }

    /// <summary>세가 PCM 4MHz (31.25kHz): 16채널, 음높이 = 8비트 속도 (칩 샘플마다 1/256바이트 단위).</summary>
    private sealed class SegaPcmVoices : PcmVoices
    {
        private const double Clock = SegaPcm.StandardClock;
        private readonly SegaPcm chip = new SegaPcm(Clock, SegaPcm.Bank512, Rate);
        private readonly int[] cur = new int[16];

        public SegaPcmVoices()
        {
            if (segaRom == null) BuildSegaRom(Clock / 128);
            chip.LoadRom(segaRom, 0);
        }

        public override int Channels { get { return 16; } }
        public override bool Pitched { get { return true; } }

        public override void Reset()
        {
            chip.Reset();
            for (int ch = 0; ch < 16; ch++) cur[ch] = -1;
        }

        private static int Step(double hz, int len) { return Math.Max(1, Math.Min(255, (int)Math.Round(hz * len / (Clock / 128) * 256))); }

        public override void Play(int ch, int sample, double hz, double level)
        {
            int b = ch * 8;
            int n = SampleBank.Index(sample, hz, Clock / 128, 255 / 256.0, out int len);
            bool loop = len > 0;
            int step = loop ? Step(hz, len) : 256;
            var m = segaMap[n];
            chip.Write(0, 0x86 + b, 1);
            chip.Write(0, 0x84 + b, 0); chip.Write(0, 0x85 + b, m[1]);
            chip.Write(0, 0x04 + b, 0); chip.Write(0, 0x05 + b, m[1]);
            chip.Write(0, 0x06 + b, m[2]);
            chip.Write(0, 0x07 + b, Math.Min(255, step));
            Volume(b, level);
            chip.Write(0, 0x86 + b, (m[0] << 4) | (loop ? 0 : 2));
            cur[ch] = n;
        }

        private void Volume(int b, double level)
        {
            int v = Math.Max(0, Math.Min(127, (int)Math.Round(level * 127)));
            chip.Write(0, 0x02 + b, v); chip.Write(0, 0x03 + b, v);
        }

        public override void Update(int ch, double hz, double level)
        {
            int b = ch * 8;
            int len = cur[ch] < 0 ? 0 : SampleBank.LengthOf(cur[ch]);
            if (len > 0) chip.Write(0, 0x07 + b, Step(hz, len));
            Volume(b, level);
        }

        public override void Stop(int ch) { chip.Write(0, 0x86 + ch * 8, chip.Ram[0x86 + ch * 8] | 1); cur[ch] = -1; }

        public override double Generate() { chip.Generate(out int l, out int r); return (l + r) * 0.5; }
    }

    // ================================================================ 코나미 K054539 (Xexex · GX)

    private static byte[] k054539Rom;
    /// <summary>샘플마다 [시작 자리, 반복 자리] (바이트). 시작 = 빈 샘플 하나 앞 (칩이 걸음을 먼저 하고 읽으므로).</summary>
    private static int[][] k054539Map;

    /// <summary>K054539 ROM: 16비트 (작은 끝), 샘플마다 [0, 데이터…, 8000h 끝 표시].</summary>
    private static void BuildK054539Rom(double chipRate)
    {
        var parts = SampleBank.Parts(chipRate, 64);
        var rom = new System.Collections.Generic.List<byte>();
        var map = new int[parts.Count][];
        void Put(int v) { rom.Add((byte)v); rom.Add((byte)(v >> 8)); }
        for (int i = 0; i < parts.Count; i++)
        {
            int start = rom.Count;
            Put(0);
            foreach (short v in parts[i]) Put(Math.Max(-32767, (int)v));
            Put(0x8000);
            map[i] = new[] { start, start + 2 };
        }
        k054539Rom = rom.ToArray();
        k054539Map = map;
    }

    /// <summary>K054539 18.432MHz (48kHz): 8채널 16비트, 음높이 = 24비트 걸음 (16.16), 감쇠 0.5625dB 칸.</summary>
    private sealed class K054539Voices : PcmVoices
    {
        private readonly K054539 chip = new K054539();
        private readonly Resampler rs;
        private readonly int[] cur = new int[8];
        private readonly double rate;

        public K054539Voices()
        {
            rate = chip.NativeRate;
            if (k054539Rom == null) BuildK054539Rom(rate);
            chip.LoadRom(k054539Rom, 0);
            rs = new Resampler(chip, chip.NativeRate);
        }

        public override int Channels { get { return 8; } }
        public override bool Pitched { get { return true; } }

        public override void Reset()
        {
            chip.Reset();
            rs.Clear();
            chip.Write(0, 0x22F, 1);
            for (int ch = 0; ch < 8; ch++) cur[ch] = -1;
        }

        private void Pitch(int b, double step)
        {
            int d = Math.Max(1, Math.Min(0xFFFFFF, (int)Math.Round(step * 65536)));
            chip.Write(0, b, d); chip.Write(0, b + 1, d >> 8); chip.Write(0, b + 2, d >> 16);
        }

        private void Volume(int b, double level) { chip.Write(0, b + 3, Math.Max(0, Math.Min(255, (int)Math.Round(AttDb(level) / 0.5625)))); }

        public override void Play(int ch, int sample, double hz, double level)
        {
            int b = ch * 0x20;
            int n = SampleBank.Index(sample, hz, rate, 1.0, out int len);
            var m = k054539Map[n];
            chip.Write(0, 0x215, 1 << ch);
            Pitch(b, len > 0 ? hz * len / rate : 1.0);
            Volume(b, level);
            chip.Write(0, b + 5, 0);
            for (int k = 0; k < 3; k++) { chip.Write(0, b + 0x0C + k, m[0] >> (8 * k)); chip.Write(0, b + 0x08 + k, m[1] >> (8 * k)); }
            chip.Write(0, 0x200 + ch * 2, 0x04);
            chip.Write(0, 0x201 + ch * 2, len > 0 ? 1 : 0);
            chip.Write(0, 0x214, 1 << ch);
            cur[ch] = n;
        }

        public override void Update(int ch, double hz, double level)
        {
            int b = ch * 0x20;
            int len = cur[ch] < 0 ? 0 : SampleBank.LengthOf(cur[ch]);
            if (len > 0) Pitch(b, hz * len / rate);
            Volume(b, level);
        }

        public override void Stop(int ch) { chip.Write(0, 0x215, 1 << ch); cur[ch] = -1; }

        public override double Generate() { return rs.Next(); }
    }

    // ================================================================ 남코 CUS30 (파형 RAM 8음) · C140 (PCM 24)

    /// <summary>남코 CUS30 24kHz: 파형 RAM 16칸 중 0~8에 갈래 파형 (32칸 4비트), 음높이 = 20비트 주파수, 음량 4비트. 드럼은 못 침.</summary>
    private sealed class Cus30Voices : PcmVoices
    {
        private readonly NamcoCus30 chip = new NamcoCus30(NamcoCus30.DefaultClock, Rate);

        public override int Channels { get { return NamcoCus30.Voices; } }
        public override bool Pitched { get { return true; } }

        public override void Reset()
        {
            chip.Reset();
            for (int w = 0; w < Waves.Length; w++)
                for (int i = 0; i < 16; i++)
                {
                    int hi = Math.Max(0, Math.Min(15, (Waves[w][i * 2] + 128) * 15 / 255));
                    int lo = Math.Max(0, Math.Min(15, (Waves[w][i * 2 + 1] + 128) * 15 / 255));
                    chip.Write(0, w * 16 + i, (hi << 4) | lo);
                }
        }

        private void Set(int ch, int wave, double hz, double level)
        {
            int r = 0x100 + ch * 8;
            int f = Math.Max(1, Math.Min(0xFFFFF, (int)Math.Round(hz * 1048576 / NamcoCus30.DefaultClock)));
            int vol = Math.Max(0, Math.Min(15, (int)Math.Round(level * 15)));
            if (vol == 0 && level > 0.02) vol = 1;
            chip.Write(0, r + 2, f >> 8); chip.Write(0, r + 3, f);
            chip.Write(0, r + 1, (wave << 4) | (f >> 16));
            chip.Write(0, r, vol); chip.Write(0, r + 4, vol);
        }

        private readonly int[] wave = new int[NamcoCus30.Voices];

        public override void Play(int ch, int sample, double hz, double level)
        {
            if (sample < DrumSamples) return;
            wave[ch] = sample - DrumSamples;
            Set(ch, wave[ch], hz, level);
        }

        public override void Update(int ch, double hz, double level) { Set(ch, wave[ch], hz, level); }

        public override void Stop(int ch) { chip.Write(0, 0x100 + ch * 8, 0); chip.Write(0, 0x104 + ch * 8, 0); }

        public override double Generate() { chip.Generate(out int l, out int r); return (l + r) * 0.5; }
    }

    private static byte[] c140Rom;
    /// <summary>샘플마다 [뱅크, 시작, 끝, 반복] (뱅크 안 16비트 자리).</summary>
    private static int[][] c140Map;

    /// <summary>C140 ROM: 8비트 선형 PCM, 샘플이 64KB 뱅크를 넘지 않게.</summary>
    private static void BuildC140Rom(double chipRate)
    {
        var parts = SampleBank.Parts(chipRate, 64);
        var rom = new System.Collections.Generic.List<byte>();
        var map = new int[parts.Count][];
        for (int i = 0; i < parts.Count; i++)
        {
            int size = parts[i].Length + 1;
            if ((rom.Count & 0xFFFF) + size > 0x10000) while ((rom.Count & 0xFFFF) != 0) rom.Add(0);
            int at = rom.Count;
            foreach (short v in parts[i]) rom.Add((byte)(sbyte)(v >> 8));
            rom.Add(0);
            map[i] = new[] { at >> 16, at & 0xFFFF, (at & 0xFFFF) + parts[i].Length, at & 0xFFFF };
        }
        c140Rom = rom.ToArray();
        c140Map = map;
    }

    /// <summary>남코 C140 (System 2, 21.3kHz): 24채널 8비트, 음높이 = 16비트 주파수 (샘플마다 주파수 × 2 × 클럭 / 2^16칸).</summary>
    private sealed class C140Voices : PcmVoices
    {
        private const double Clock = NamcoC140.DefaultClock;
        private readonly NamcoC140 chip = new NamcoC140(Clock, Rate);
        private readonly int[] cur = new int[NamcoC140.Voices];

        public C140Voices()
        {
            if (c140Rom == null) BuildC140Rom(Clock);
            chip.LoadRom(c140Rom, 0);
        }

        public override int Channels { get { return NamcoC140.Voices; } }
        public override bool Pitched { get { return true; } }
        public override void Reset() { chip.Reset(); for (int i = 0; i < cur.Length; i++) cur[i] = -1; }

        /// <summary>칩 샘플 속도 (초당 ROM 바이트) → 주파수 레지스터.</summary>
        private void Freq(int b, double bytesPerSecond)
        {
            int f = Math.Max(1, Math.Min(0xFFFF, (int)Math.Round(bytesPerSecond * 65536 / (2 * Clock))));
            chip.Write(0, b + 2, f >> 8); chip.Write(0, b + 3, f);
        }

        private void Volume(int b, double level)
        {
            int v = Math.Max(0, Math.Min(255, (int)Math.Round(level * 255)));
            chip.Write(0, b, v); chip.Write(0, b + 1, v);
        }

        public override void Play(int ch, int sample, double hz, double level)
        {
            int b = ch * 16;
            int n = SampleBank.Index(sample, hz, Clock, 65535 * 2 / 65536.0, out int len);
            var m = c140Map[n];
            chip.Write(0, b + 5, 0);
            Freq(b, len > 0 ? hz * len : Clock);
            Volume(b, level);
            chip.Write(0, b + 4, m[0]);
            chip.Write(0, b + 6, m[1] >> 8); chip.Write(0, b + 7, m[1]);
            chip.Write(0, b + 8, m[2] >> 8); chip.Write(0, b + 9, m[2]);
            chip.Write(0, b + 10, m[3] >> 8); chip.Write(0, b + 11, m[3]);
            chip.Write(0, b + 5, 0x80 | (len > 0 ? 0x10 : 0));
            cur[ch] = n;
        }

        public override void Update(int ch, double hz, double level)
        {
            int b = ch * 16;
            int len = cur[ch] < 0 ? 0 : SampleBank.LengthOf(cur[ch]);
            if (len > 0) Freq(b, hz * len);
            Volume(b, level);
        }

        public override void Stop(int ch) { chip.Write(0, ch * 16 + 5, 0); cur[ch] = -1; }

        public override double Generate() { chip.Generate(out int l, out int r); return (l + r) * 0.5; }
    }

    /// <summary>두 칩을 한 줄 음 칸으로: 앞 count칸 = 첫 칩 (멜로디), 뒤 = 둘째 칩 (드럼). 둘째 칩 크기 = gain2배.</summary>
    private sealed class SplitVoices : PcmVoices
    {
        private readonly PcmVoices a, b;
        private readonly int count;
        private readonly double gain2;

        public SplitVoices(PcmVoices first, int count, PcmVoices second, double gain2) { a = first; b = second; this.count = count; this.gain2 = gain2; }

        public override int Channels { get { return count + b.Channels; } }
        public override bool Pitched { get { return a.Pitched; } }
        public override void Reset() { a.Reset(); b.Reset(); }
        public override void Play(int ch, int sample, double hz, double level) { if (ch < count) a.Play(ch, sample, hz, level); else b.Play(ch - count, sample, hz, level); }
        public override void Update(int ch, double hz, double level) { if (ch < count) a.Update(ch, hz, level); else b.Update(ch - count, hz, level); }
        public override void Stop(int ch) { if (ch < count) a.Stop(ch); else b.Stop(ch - count); }
        public override double Generate() { return a.Generate() + b.Generate() * gain2; }
    }

    // ================================================================ 캡콤 QSound (CPS-2)

    private static byte[] qsoundRom;
    /// <summary>샘플마다 [뱅크, 시작, 끝 (마지막 다음), 되풀이 길이 (0 = 한 번)].</summary>
    private static int[][] qsoundMap;

    /// <summary>QSound ROM: 8비트 부호 있는 PCM, 샘플이 64KB 뱅크를 넘지 않게.</summary>
    private static void BuildQSoundRom(double chipRate)
    {
        var parts = SampleBank.Parts(chipRate, 64);
        var rom = new System.Collections.Generic.List<byte>();
        var map = new int[parts.Count][];
        for (int i = 0; i < parts.Count; i++)
        {
            int size = parts[i].Length + 1;
            if ((rom.Count & 0xFFFF) + size > 0x10000) while ((rom.Count & 0xFFFF) != 0) rom.Add(0);
            int at = rom.Count;
            foreach (short v in parts[i]) rom.Add((byte)(sbyte)(v >> 8));
            rom.Add(0);
            map[i] = new[] { at >> 16, at & 0xFFFF, (at & 0xFFFF) + parts[i].Length, i < DrumSamples ? 0 : parts[i].Length };
        }
        qsoundRom = rom.ToArray();
        qsoundMap = map;
    }

    /// <summary>QSound 4MHz (HLE, 24.1kHz): 16채널 8비트, 음높이 = 16비트 속도 (1000h = 칩 샘플마다 한 칸), 크기 = 16비트 음량.</summary>
    private sealed class QSoundVoices : PcmVoices
    {
        private const double Clock = QSound.StandardClock;
        private const double ChipRate = Clock / 166;
        private readonly QSound chip = new QSound(Clock, Rate);
        private readonly int[] cur = new int[16];

        public QSoundVoices()
        {
            if (qsoundRom == null) BuildQSoundRom(ChipRate);
            chip.LoadRom(qsoundRom, 0);
        }

        public override int Channels { get { return 16; } }
        public override bool Pitched { get { return true; } }

        public override void Reset()
        {
            chip.Reset();
            for (int ch = 0; ch < 16; ch++) { chip.Write(0, ch * 8 + 6, 0); chip.Write(0, 0x80 + ch, 0x20); cur[ch] = -1; }
        }

        private void Freq(int ch, double ratio) { chip.Write(0, ch * 8 + 2, Math.Max(1, Math.Min(0xFFFF, (int)Math.Round(ratio * 0x1000)))); }
        private static int Vol(double level) { return Math.Max(1, Math.Min(0x2000, (int)Math.Round(level * 0x2000))); }

        public override void Play(int ch, int sample, double hz, double level)
        {
            int n = SampleBank.Index(sample, hz, ChipRate, 1.0, out int len);
            var m = qsoundMap[n];
            int r = ch * 8;
            chip.Write(0, r + 6, 0);
            chip.Write(0, ((ch + 15) & 15) * 8, m[0]);   // 뱅크는 앞 채널 레지스터 0에 (칩 버릇)
            chip.Write(0, r + 1, m[1]);
            chip.Write(0, r + 5, m[2]);
            chip.Write(0, r + 4, m[3]);
            Freq(ch, len > 0 ? hz * len / ChipRate : 1.0);
            chip.Write(0, r + 6, Vol(level));
            cur[ch] = n;
        }

        public override void Update(int ch, double hz, double level)
        {
            int len = cur[ch] < 0 ? 0 : SampleBank.LengthOf(cur[ch]);
            if (len > 0) Freq(ch, hz * len / ChipRate);
            chip.Write(0, ch * 8 + 6, Vol(level));
        }

        public override void Stop(int ch) { chip.Write(0, ch * 8 + 6, 0); cur[ch] = -1; }

        public override double Generate() { chip.Generate(out int l, out int r); return (l + r) * 0.5; }
    }

    // ================================================================ 야마하 YMF278B (OPL4) 웨이브테이블 PCM

    private static byte[] opl4Mem;

    /// <summary>
    /// OPL4 메모리: 머리 12바이트 × 샘플 수, 다음에 16비트 (큰 끝) PCM. 드럼은 끝에 빈 64칸을 붙여 거기를 되풀이 (칩은 늘 되풀이).
    /// 엔벨로프는 머리에: AR 15 · DR 0 (그대로 유지), 키를 놓으면 RR 9.
    /// </summary>
    private static void BuildOpl4Mem(double rate)
    {
        var parts = SampleBank.Parts(rate, 64);
        int count = parts.Count;
        var mem = new System.Collections.Generic.List<byte>(new byte[count * 12]);
        while ((mem.Count & 0xFF) != 0) mem.Add(0);
        for (int i = 0; i < count; i++)
        {
            bool drum = i < DrumSamples;
            int len = parts[i].Length, start = mem.Count;
            foreach (short v in parts[i]) { mem.Add((byte)(v >> 8)); mem.Add((byte)v); }
            int loop = drum ? len : 0, end = drum ? len + 64 : len;
            if (drum) for (int k = 0; k < 64 * 2; k++) mem.Add(0);
            int h = i * 12, endField = (0x10000 - end) & 0xFFFF;
            mem[h] = (byte)(0x80 | ((start >> 16) & 0x3F));   // 형식 2 = 16비트
            mem[h + 1] = (byte)(start >> 8); mem[h + 2] = (byte)start;
            mem[h + 3] = (byte)(loop >> 8); mem[h + 4] = (byte)loop;
            mem[h + 5] = (byte)(endField >> 8); mem[h + 6] = (byte)endField;
            mem[h + 7] = 0;                // LFO · VIB 없음
            mem[h + 8] = 0xF0;             // AR 15 · DR 0
            mem[h + 9] = 0x00;             // SL 0 · SR 0
            mem[h + 10] = 0x09;            // RC 0 · RR 9
            mem[h + 11] = 0;               // AM 없음
        }
        opl4Mem = mem.ToArray();
    }

    /// <summary>
    /// OPL4 PCM 33.8688MHz (44.1kHz): 24채널 16비트, 음높이 = 옥타브 + 10비트 F-수 (비 = (1024 + F) / 2048 × 2^옥타브), 크기 = TL (0.375dB 칸).
    /// 같은 채널을 다시 칠 때 칩이 키 놓음을 본 다음 (한 샘플 뒤) 키를 누른다 — 그래야 엔벨로프 · 자리가 처음부터.
    /// </summary>
    private sealed class Opl4Voices : PcmVoices
    {
        private readonly Ymf278bPcm chip = new Ymf278bPcm(33868800);
        private readonly int[] cur = new int[Ymf278bPcm.Channels];
        private readonly bool[] pending = new bool[Ymf278bPcm.Channels];
        private readonly double rate;

        public Opl4Voices()
        {
            rate = chip.SampleRate;
            if (opl4Mem == null) BuildOpl4Mem(rate);
            var mem = opl4Mem;
            chip.ReadByte = a => a < mem.Length ? mem[a] : (byte)0;
        }

        public override int Channels { get { return Ymf278bPcm.Channels; } }
        public override bool Pitched { get { return true; } }

        public override void Reset()
        {
            for (int c = 0; c < Ymf278bPcm.Channels; c++) { chip.Write(0x68 + c, 0); cur[c] = -1; pending[c] = false; }
            chip.Write(0xF9, 0);
        }

        private void Pitch(int c, double ratio, int wave)
        {
            int oct = Math.Max(-7, Math.Min(7, (int)Math.Floor(Math.Log(ratio, 2)) + 1));
            int f = Math.Max(0, Math.Min(1023, (int)Math.Round(ratio / Math.Pow(2, oct) * 2048 - 1024)));
            chip.Write(0x20 + c, ((f & 0x7F) << 1) | ((wave >> 8) & 1));
            chip.Write(0x38 + c, ((oct & 15) << 4) | (f >> 7));
        }

        private void Volume(int c, double level)
        {
            int tl = Math.Max(0, Math.Min(127, (int)Math.Round(AttDb(level) / 0.375)));
            chip.Write(0x50 + c, tl << 1);
        }

        public override void Play(int c, int sample, double hz, double level)
        {
            int n = SampleBank.Index(sample, hz, rate, 1.0, out int len);
            chip.Write(0x68 + c, 0);
            Pitch(c, len > 0 ? hz * len / rate : 1.0, n);
            chip.Write(0x08 + c, n & 0xFF);
            Volume(c, level);
            pending[c] = true;
            cur[c] = n;
        }

        public override void Update(int c, double hz, double level)
        {
            int len = cur[c] < 0 ? 0 : SampleBank.LengthOf(cur[c]);
            if (len > 0) Pitch(c, hz * len / rate, cur[c]);
            Volume(c, level);
        }

        public override void Stop(int c) { chip.Write(0x68 + c, 0); pending[c] = false; cur[c] = -1; }

        public override double Generate()
        {
            chip.Step(out int l, out int r, out _, out _);
            for (int c = 0; c < pending.Length; c++)
                if (pending[c]) { pending[c] = false; chip.Write(0x68 + c, 0x80); }
            return (l + r) * 0.5;
        }
    }

    // ================================================================ YM2151 + PCM 보드

    /// <summary>
    /// 아케이드 OPM 보드: 음 0~7 = YM2151 FM (메가드라이브 음색 표), 8~ = PCM 멜로디 (칩 채널 0~),
    /// 드럼 = PCM 칩 뒤 채널. FM을 먼저 쓰고, 다 차면 PCM 멜로디.
    /// </summary>
    private sealed class OpmPcmBackend : Backend
    {
        private readonly Ym2151 opm;
        private readonly double clock;
        private readonly Resampler rs;
        private readonly PcmVoices pcm;
        private readonly int melody, drumCount;
        /// <summary>FM 음 수: 8, OPM이 없으면 (PCM만인 보드) 0.</summary>
        private readonly int fm;
        private readonly Func<double> fmGain, pcmGain;
        private readonly double drumLevel;

        /// <param name="opmClock">YM2151 클럭, 0이면 FM 없음 (PCM만인 보드).</param>
        /// <param name="melodyVoices">PCM 칩에서 멜로디로 쓸 채널 수 (앞쪽).</param>
        /// <param name="drumVoices">드럼으로 쓸 채널 수 (멜로디 뒤).</param>
        /// <param name="drumLevel">드럼 크기 배율 (멜로디와 같은 칩이라 따로 맞출 때).</param>
        public OpmPcmBackend(ChipMidiSynth s, double opmClock, PcmVoices pcm, int melodyVoices, int drumVoices, Func<double> fmGain, Func<double> pcmGain, double drumLevel = 1.0) : base(s)
        {
            this.drumLevel = drumLevel;
            clock = opmClock;
            fm = opmClock > 0 ? 8 : 0;
            if (fm > 0) { opm = new Ym2151(opmClock); rs = new Resampler(opm, opm.NativeRate); }
            this.pcm = pcm;
            melody = pcm.Pitched ? melodyVoices : 0;
            drumCount = drumVoices;
            this.fmGain = fmGain; this.pcmGain = pcmGain;
            if (melody + drumCount > pcm.Channels) throw new ArgumentException("PCM 채널이 모자람");
        }

        public override int ToneCount { get { return fm + melody; } }
        public override int DrumCount { get { return drumCount; } }
        public override bool Preferred(int v, int family) { return fm == 0 || v < fm; }

        public override void Reset()
        {
            if (fm > 0) { opm.Reset(); rs.Clear(); OpmInit(opm); }
            pcm.Reset();
        }

        public override void NoteOn(int v, int wave, int family)
        {
            if (v < fm) S.OpmNoteOn(opm, v, ref Tones[v], family);
        }

        public override void WriteTone(int v, bool force)
        {
            if (v < fm) { S.OpmWriteTone(opm, v, clock, ref Tones[v], force); return; }
            ref var t = ref Tones[v];
            int ch = v - fm;
            if (!t.Active)
            {
                if (force || t.LastVol != 0) pcm.Stop(ch);
                t.LastVol = 0;
                return;
            }
            double level = t.Env * Math.Pow(t.Velocity / 127.0, 1.5) * Gain(t.Channel);
            double hz = Hz(S.SoundingPitch(ref t));
            if (force) { pcm.Play(ch, WaveSample(t.Patch.Wave), hz, level); t.LastVol = 1; return; }
            pcm.Update(ch, hz, level);
        }

        public override void Drum(int v, DrumKind k, double env, double level, double basePitch, double tonePitch, int noise, int frame)
        {
            if (frame != 0) return;
            pcm.Play(melody + v, DrumSample(k, basePitch), 0, level * drumLevel);
        }

        public override void DrumSilence(int v) { pcm.Stop(melody + v); }
        public override void DrumEnded(int v) { }

        public override double Generate()
        {
            double s = fm > 0 ? rs.Next() * fmGain() : 0;
            s += pcm.Generate() * fmGain() * pcmGain();
            return s;
        }
    }
}
