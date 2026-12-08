using System;
using AdlibComposer.Audio.Chips;

namespace AdlibComposer.Audio;

/// <summary>
/// <see cref="ChipMidiSynth"/>의 PSG 갈래 백엔드 (v3.0.9~): SAA1099 둘 (Game Blaster) · POKEY 둘 (아타리 8비트 스테레오) · MSM5232 + AY (타이토).
/// 음색은 칩 그대로 (사각파 · 순음 · 오르간 발), 크기 · 음높이만 코어가 정한다.
/// </summary>
public sealed partial class ChipMidiSynth
{
    /// <summary>직류 막기 (보드의 결합 축전기, 약 7Hz 고역 통과): 한쪽으로만 흔들리는 칩 출력 (SAA1099 · POKEY)을 0 둘레로.</summary>
    private sealed class DcBlock
    {
        private double avg;
        public void Clear() { avg = 0; }
        public double Next(double x) { avg += (x - avg) * 0.001; return x - avg; }
    }

    // ================================================================ SAA1099 × 2 (Creative Game Blaster)

    /// <summary>
    /// SAA1099 둘: 칩 A 0~5 + 칩 B 0~2 = 사각파 멜로디 9음, 칩 B 3~5 = 드럼 3음 (톤 · 묶음 2의 노이즈).
    /// 음높이 = 8MHz / 512 × 2^옥타브 / (511 − 주파수), 음량 = 왼쪽 · 오른쪽 4비트.
    /// </summary>
    private sealed class SaaBackend : Backend
    {
        private readonly Saa1099 a = new Saa1099(Saa1099.DefaultClock, Rate), b = new Saa1099(Saa1099.DefaultClock, Rate);
        private readonly DcBlock dc = new DcBlock();
        private int freqOnB, noiseOnB;
        private readonly int[] octA = new int[6], octB = new int[6];

        public SaaBackend(ChipMidiSynth s) : base(s) { }

        public override int ToneCount { get { return 9; } }

        public override void Reset()
        {
            dc.Clear();
            foreach (var c in new[] { a, b }) { c.Reset(); c.Write(0, 0x1C, 2); c.Write(0, 0x1C, 1); }
            a.Write(0, 0x14, 0x3F);
            freqOnB = 0x07; noiseOnB = 0;
            b.Write(0, 0x14, freqOnB); b.Write(0, 0x15, 0);
            Array.Clear(octA, 0, 6); Array.Clear(octB, 0, 6);
        }

        /// <summary>f Hz → 옥타브 · 주파수 바이트.</summary>
        private static void Code(double hz, out int oct, out int f)
        {
            const double Base = Saa1099.DefaultClock / 512.0;
            oct = Math.Max(0, Math.Min(7, (int)Math.Floor(Math.Log(hz * 511 / Base, 2))));
            f = Math.Max(0, Math.Min(255, (int)Math.Round(511 - Base * (1 << oct) / hz)));
        }

        private static void SetPitch(Saa1099 c, int[] octs, int ch, double hz)
        {
            Code(hz, out int oct, out int f);
            c.Write(0, 0x08 + ch, f);
            if (octs[ch] != oct)
            {
                octs[ch] = oct;
                int pair = ch & ~1;
                c.Write(0, 0x10 + ch / 2, octs[pair] | (octs[pair + 1] << 4));
            }
        }

        public override void WriteTone(int v, bool force)
        {
            ref var t = ref Tones[v];
            var c = v < 6 ? a : b;
            var octs = v < 6 ? octA : octB;
            int ch = v % 6;
            int vol = 0;
            if (t.Active)
            {
                double level = t.Env * Math.Pow(t.Velocity / 127.0, 1.5) * Gain(t.Channel);
                vol = Math.Max(0, Math.Min(15, (int)Math.Round(level * 15)));
                double hz = Hz(S.SoundingPitch(ref t));
                int div = (int)Math.Round(hz * 16);
                if (force || div != t.LastDiv) { SetPitch(c, octs, ch, hz); t.LastDiv = div; }
            }
            if (force || vol != t.LastVol) { c.Write(0, ch, vol | (vol << 4)); t.LastVol = vol; }
        }

        public override void Drum(int v, DrumKind k, double env, double level, double basePitch, double tonePitch, int noise, int frame)
        {
            int ch = 3 + v, bit = 1 << ch;
            int vol = Math.Max(0, Math.Min(15, (int)Math.Round(env * level * 9)));
            bool tone = tonePitch > 0 && (k != DrumKind.Snare || frame < 3);
            bool nz = noise >= 0;
            if (tonePitch > 0) SetPitch(b, octB, ch, Hz(tonePitch));
            if (nz && frame == 0) b.Write(0, 0x16, (noise < 6 ? 0 : noise < 16 ? 1 : 2) << 4);
            freqOnB = tone ? freqOnB | bit : freqOnB & ~bit;
            noiseOnB = nz ? noiseOnB | bit : noiseOnB & ~bit;
            b.Write(0, 0x14, freqOnB); b.Write(0, 0x15, noiseOnB);
            b.Write(0, ch, vol | (vol << 4));
        }

        public override void DrumSilence(int v) { b.Write(0, 3 + v, 0); }

        public override double Generate()
        {
            a.Generate(out int al, out int ar);
            b.Generate(out int bl, out int br);
            return dc.Next((al + ar + bl + br) * 0.5) * S.SaaGain;
        }
    }

    // ================================================================ POKEY × 2 (아타리 8비트 스테레오)

    /// <summary>
    /// POKEY 둘: 1+2 · 3+4를 16비트로 묶어 1.79MHz 순음 (A 둘 + B 하나 = 멜로디 3음), B의 3 · 4 = 8비트 64kHz 드럼 2음 (순음 · poly17 노이즈).
    /// 16비트 음높이 = 1.79MHz / 2 / (N + 7), 8비트 = 64kHz / 2 / (N + 1). 음량 4비트.
    /// </summary>
    private sealed class PokeyBackend : Backend
    {
        private readonly Pokey a = new Pokey(Pokey.DefaultClock, Rate), b = new Pokey(Pokey.DefaultClock, Rate);
        private readonly DcBlock dc = new DcBlock();

        public PokeyBackend(ChipMidiSynth s) : base(s) { }

        public override int ToneCount { get { return 3; } }
        public override int DrumCount { get { return 2; } }

        public override void Reset()
        {
            a.Reset(); b.Reset();
            dc.Clear();
            a.Write(0, 8, 0x78);   // 1+2 · 3+4 16비트, 1 · 3 = 1.79MHz
            b.Write(0, 8, 0x50);   // 1+2 16비트 1.79MHz, 3 · 4 = 8비트 64kHz
            a.Write(0, 0x0F, 3); b.Write(0, 0x0F, 3);
        }

        public override void WriteTone(int v, bool force)
        {
            ref var t = ref Tones[v];
            var c = v < 2 ? a : b;
            int lo = (v % 2) * 2, hi = lo + 1;
            int vol = 0;
            if (t.Active)
            {
                double level = t.Env * Math.Pow(t.Velocity / 127.0, 1.5) * Gain(t.Channel);
                vol = Math.Max(0, Math.Min(15, (int)Math.Round(level * 15)));
                int n = Math.Max(0, Math.Min(0xFFFF, (int)Math.Round(Pokey.DefaultClock / (2 * Hz(S.SoundingPitch(ref t))) - 7)));
                if (force || n != t.LastDiv) { c.Write(0, lo * 2, n & 0xFF); c.Write(0, hi * 2, n >> 8); t.LastDiv = n; }
            }
            if (force || vol != t.LastVol) { c.Write(0, lo * 2 + 1, 0); c.Write(0, hi * 2 + 1, 0xA0 | vol); t.LastVol = vol; }
        }

        public override void Drum(int v, DrumKind k, double env, double level, double basePitch, double tonePitch, int noise, int frame)
        {
            int ch = 2 + v;
            int vol = Math.Max(0, Math.Min(15, (int)Math.Round(env * level * 7)));
            bool tone = tonePitch > 0 && (k != DrumKind.Snare || frame < 2);
            int n;
            if (tone) n = Math.Max(0, Math.Min(255, (int)Math.Round(Pokey.DefaultClock / 28 / (2 * Hz(tonePitch)) - 1)));
            else n = Math.Max(0, Math.Min(255, noise < 0 ? 0 : noise / 2));
            b.Write(0, ch * 2, n);
            b.Write(0, ch * 2 + 1, (tone ? 0xA0 : 0x80) | vol);
        }

        public override void DrumSilence(int v) { b.Write(0, (2 + v) * 2 + 1, 0); }

        public override double Generate()
        {
            a.Generate(out int al, out int ar);
            b.Generate(out int bl, out int br);
            return dc.Next((al + ar + bl + br) * 0.5) * S.PokeyGain;
        }
    }

    // ================================================================ MSM5232 + AY (타이토: Fairyland Story · Buggy Challenge …)

    /// <summary>MSM5232 2MHz의 키 코드 (0~127) → 음높이 (Hz, 16' 발에서 나는 소리). 칩을 한 번 돌려 읽는다.</summary>
    private static double[] msmHz;

    private static double[] MsmTable()
    {
        if (msmHz != null) return msmHz;
        var t = new double[128];
        var m = new Msm5232(2000000, Rate);
        for (int k = 0; k < 0x58; k++) { m.Write(0, 0, 0x80 | k); t[k] = m.ChannelFrequency(0); }
        msmHz = t;
        return t;
    }

    /// <summary>
    /// MSM5232 8음 (발 16', 칩 엔벨로프 = 바깥 축전기, 음마다 크기 없음 → 벨로시티는 못 냄) + AY 드럼 3음.
    /// 음높이 = 키 코드 (반음), 코어 엔벨로프가 다 줄면 키를 놓는다.
    /// </summary>
    private sealed class TaitoBackend : PsgDrumBackend
    {
        private readonly Msm5232 msm = new Msm5232(2000000, Rate);
        private readonly double[] table = MsmTable();

        public TaitoBackend(ChipMidiSynth s) : base(s) { }

        public override int ToneCount { get { return 8; } }

        public override void Reset()
        {
            msm.Reset();
            msm.Write(0, 0x08, 1); msm.Write(0, 0x09, 1);   // 어택 빠름
            msm.Write(0, 0x0A, 3); msm.Write(0, 0x0B, 3);
            msm.Write(0, 0x0C, 0x11); msm.Write(0, 0x0D, 0x11);   // 16' 발 = 칩 표 (ChannelFrequency) 음높이 그대로 (발 여럿을 같은 크기로 더하면 위 옥타브로 들림), 키를 누르는 동안 유지
            psg.Reset();
        }

        private int Key(double hz)
        {
            int best = -1; double bd = double.MaxValue;
            for (int k = 0; k < 0x58; k++)
            {
                if (table[k] <= 0) continue;
                double d = Math.Abs(Math.Log(table[k] / hz));
                if (d < bd) { bd = d; best = k; }
            }
            return best;
        }

        public override void WriteTone(int v, bool force)
        {
            ref var t = ref Tones[v];
            int key = -1;
            if (t.Active && t.Env * Math.Pow(t.Velocity / 127.0, 1.5) * Gain(t.Channel) > 0.03) key = Key(Hz(S.SoundingPitch(ref t)));
            if (!force && key == t.LastDiv) return;
            if (key < 0) msm.Write(0, v, 0x00);
            else msm.Write(0, v, 0x80 | key);
            t.LastDiv = key;
        }

        public override double Generate()
        {
            msm.Generate(out int l, out int r);
            return (l + r) * 0.5 * S.TaitoGain + psg.Generate() * 1.6;
        }
    }
}
