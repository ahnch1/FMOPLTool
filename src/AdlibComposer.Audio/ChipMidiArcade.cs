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
        private readonly Func<double> fmGain, pcmGain;

        /// <param name="melodyVoices">PCM 칩에서 멜로디로 쓸 채널 수 (앞쪽).</param>
        /// <param name="drumVoices">드럼으로 쓸 채널 수 (멜로디 뒤).</param>
        public OpmPcmBackend(ChipMidiSynth s, double opmClock, PcmVoices pcm, int melodyVoices, int drumVoices, Func<double> fmGain, Func<double> pcmGain) : base(s)
        {
            clock = opmClock;
            opm = new Ym2151(opmClock);
            rs = new Resampler(opm, opm.NativeRate);
            this.pcm = pcm;
            melody = pcm.Pitched ? melodyVoices : 0;
            drumCount = drumVoices;
            this.fmGain = fmGain; this.pcmGain = pcmGain;
            if (melody + drumCount > pcm.Channels) throw new ArgumentException("PCM 채널이 모자람");
        }

        public override int ToneCount { get { return 8 + melody; } }
        public override int DrumCount { get { return drumCount; } }
        public override bool Preferred(int v, int family) { return v < 8; }

        public override void Reset()
        {
            opm.Reset();
            rs.Clear();
            OpmInit(opm);
            pcm.Reset();
        }

        public override void NoteOn(int v, int wave, int family)
        {
            if (v < 8) OpmNoteOn(opm, v, ref Tones[v], family);
        }

        public override void WriteTone(int v, bool force)
        {
            if (v < 8) { S.OpmWriteTone(opm, v, clock, ref Tones[v], force); return; }
            ref var t = ref Tones[v];
            int ch = v - 8;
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
            pcm.Play(melody + v, DrumSample(k, basePitch), 0, level);
        }

        public override void DrumSilence(int v) { pcm.Stop(melody + v); }
        public override void DrumEnded(int v) { }

        public override double Generate()
        {
            double s = rs.Next() * fmGain();
            s += pcm.Generate() * fmGain() * pcmGain();
            return s;
        }
    }
}
