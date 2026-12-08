using System;
using AdlibComposer.Audio.Chips;

namespace AdlibComposer.Audio;

/// <summary>
/// <see cref="ChipMidiSynth"/>의 칩 쪽 (v3.0.1~): 풍마다 백엔드 하나. 코어 (음 배정 · GM 갈래 · 프레임 엔벨로프 · 드럼 판정)는
/// <c>ChipMidiSynth.cs</c>, 칩 레지스터 쓰기 · 칩 소리는 여기. 새 기종은 <see cref="Backend"/>를 하나 더 만들고 <see cref="CreateBackend"/>에 넣는다.
/// </summary>
public sealed partial class ChipMidiSynth
{
    /// <summary>풍 하나의 칩 쪽. 음 상태는 코어 (<see cref="tones"/> · <see cref="drums"/>)에 있고, 백엔드는 그것을 칩 레지스터로 옮긴다.</summary>
    private abstract class Backend
    {
        protected readonly ChipMidiSynth S;
        protected Backend(ChipMidiSynth s) { S = s; }

        /// <summary>멜로디 음 수 (<see cref="MaxTones"/> 이하).</summary>
        public abstract int ToneCount { get; }
        /// <summary>드럼 음 수 (<see cref="MaxDrums"/> 이하, 칩 리듬 모드처럼 따로 치면 0).</summary>
        public virtual int DrumCount { get { return DrumVoices; } }
        /// <summary>칩을 처음 상태로 (모든 음 끔).</summary>
        public abstract void Reset();
        /// <summary>노트온: 코어가 <paramref name="v"/> 음을 새로 채운 뒤, 첫 <see cref="WriteTone"/> 앞에 (파형 · 음색 넣기, 다시 치기 키 놓기).</summary>
        public virtual void NoteOn(int v, int wave, int family) { }
        /// <summary>음 v를 칩에: 음높이 · 크기 · 키. force = 같은 값이어도 다시 씀.</summary>
        public abstract void WriteTone(int v, bool force);
        /// <summary>이 갈래가 먼저 쓰려는 음 칸인가 (NES · 게임보이: 베이스 = 삼각파 · 파형 채널).</summary>
        public virtual bool Preferred(int v, int family) { return true; }
        /// <summary>드럼 음 v가 이 종류를 낼 수 있는가.</summary>
        public virtual bool DrumAllowed(int v, DrumKind k) { return true; }
        /// <summary>드럼 음을 쓰지 않고 칩이 바로 치는 풍 (FM-PAC 리듬 모드): 쳤으면 true.</summary>
        public virtual bool DirectDrum(DrumKind k, double level) { return false; }
        /// <summary>드럼 음 v의 한 프레임: env = 코어 엔벨로프 (0~1), level = 처음 크기, basePitch = 종류의 기본 음, tonePitch = 이 프레임 톤 음 (−1 = 없음), noise = PSG 노이즈 주기 (−1 = 없음).</summary>
        public abstract void Drum(int v, DrumKind k, double env, double level, double basePitch, double tonePitch, int noise, int frame);
        /// <summary>드럼 음 v를 끔.</summary>
        public abstract void DrumSilence(int v);
        /// <summary>코어의 <see cref="ChipMidiSynth.AllOff"/> 끝에 (c = −1이면 모두).</summary>
        public virtual void AllOff(int c) { }
        /// <summary>드럼 톤 · 노이즈 켜기 (PSG R7 같은 것).</summary>
        public virtual void Mixer() { }
        /// <summary>44.1kHz 모노 샘플 하나 (<see cref="MasterGain"/> 곱하기 전).</summary>
        public abstract double Generate();

        protected Tone[] Tones { get { return S.tones; } }
        protected double Gain(int channel) { return S.gain[channel]; }
    }

    /// <summary>칩 고유 속도 → 44.1kHz (두 샘플 사이를 곧게, 모노).</summary>
    private sealed class Resampler
    {
        private readonly ISoundChip chip;
        private readonly double ratio;
        private double acc, prev, cur;

        public Resampler(ISoundChip chip, int nativeRate) { this.chip = chip; ratio = nativeRate / (double)Rate; }

        public void Clear() { acc = prev = cur = 0; }

        public double Next()
        {
            acc += ratio;
            while (acc >= 1)
            {
                acc -= 1;
                prev = cur;
                chip.Generate(out int l, out int r);
                cur = (l + r) * 0.5;
            }
            return prev + (cur - prev) * acc;
        }
    }

    private Backend CreateBackend(ChipSound s)
    {
        switch (s)
        {
            case ChipSound.Psg: return new PsgBackend(this);
            case ChipSound.FmPac: return new FmPacBackend(this);
            case ChipSound.Pce: return new PceBackend(this);
            case ChipSound.Nes: return new NesBackend(this);
            case ChipSound.MegaDrive: return new MegaDriveBackend(this);
            case ChipSound.GameBoy: return new GameBoyBackend(this);
            case ChipSound.Snes: return new SnesBackend(this);
            case ChipSound.X68000: return new X68000Backend(this);
            default: return new PsgSccBackend(this);
        }
    }

    // ================================================================ MSX PSG 드럼 (PSG + SCC · PSG만)

    /// <summary>드럼 = PSG 3채널: 킥 · 탐은 톤을 쓸어내리고, 스네어는 톤 + 노이즈, 하이햇 · 심벌은 노이즈.</summary>
    private abstract class PsgDrumBackend : Backend
    {
        protected readonly PsgEmulator psg = new PsgEmulator(PsgEmulator.MsxClock, Rate, false);
        protected PsgDrumBackend(ChipMidiSynth s) : base(s) { }

        public override void Drum(int v, DrumKind k, double env, double level, double basePitch, double tonePitch, int noise, int frame)
        {
            int vol = Math.Max(0, Math.Min(15, (int)Math.Round(env * level * 15)));
            if (tonePitch > 0)
            {
                double fr = 440.0 * Math.Pow(2, (tonePitch - 69) / 12.0);
                int period = Math.Max(1, Math.Min(4095, (int)Math.Round(PsgEmulator.MsxClock / (16.0 * fr))));
                psg.Write(v * 2, period & 0xFF);
                psg.Write(v * 2 + 1, period >> 8);
            }
            if (noise >= 0 && frame == 0) psg.Write(6, noise);
            psg.Write(8 + v, vol);
        }

        public override void DrumSilence(int v) { psg.Write(8 + v, 0); }

        /// <summary>R7: 드럼마다 톤 · 노이즈 켜기 (0 = 켬).</summary>
        public override void Mixer()
        {
            int m = 0x3F;
            for (int v = 0; v < DrumVoices; v++)
            {
                if (!S.drums[v].Active) continue;
                var k = S.drums[v].Kind;
                bool tone = k == DrumKind.Kick || k == DrumKind.Tom || k == DrumKind.Click || (k == DrumKind.Snare && S.drums[v].Frame < 3);
                bool noise = k == DrumKind.Snare || k == DrumKind.ClosedHat || k == DrumKind.OpenHat || k == DrumKind.Cymbal;
                if (tone) m &= ~(1 << v);
                if (noise) m &= ~(8 << v);
            }
            psg.Write(7, m);
        }
    }

    // ---- PSG + SCC (SCC+ 셋 = 15음)

    private sealed class PsgSccBackend : PsgDrumBackend
    {
        private readonly SccEmulator[] scc = new SccEmulator[SccCount];

        public PsgSccBackend(ChipMidiSynth s) : base(s) { for (int i = 0; i < SccCount; i++) scc[i] = new SccEmulator(SccEmulator.MsxClock, Rate, true); }

        public override int ToneCount { get { return ToneVoices; } }

        public override void Reset()
        {
            foreach (var c in scc) { c.Reset(); c.WritePort(3, 0, 0x1F); }
            psg.Reset();
        }

        public override void NoteOn(int v, int wave, int family)
        {
            if (Tones[v].WaveId == wave) return;
            var chip = scc[v / SccEmulator.Channels];
            int ch = v % SccEmulator.Channels;
            for (int i = 0; i < 32; i++) chip.WriteSccPlus(ch * 32 + i, (byte)Waves[wave][i]);
            Tones[v].WaveId = wave;
        }

        public override void WriteTone(int v, bool force)
        {
            ref var t = ref Tones[v];
            int vol = 0;
            int div = t.LastDiv;
            if (t.Active)
            {
                double vel = t.Velocity / 127.0;
                double level = t.Env * Math.Pow(vel, 1.5) * Gain(t.Channel);
                vol = Math.Max(0, Math.Min(15, (int)Math.Round(level * 15)));
                double f = 440.0 * Math.Pow(2, (S.SoundingPitch(ref t) - 69) / 12.0);
                div = Math.Max(9, Math.Min(4095, (int)Math.Round(SccEmulator.MsxClock / (32.0 * f)) - 1));
            }
            var chip = scc[v / SccEmulator.Channels];
            int ch = v % SccEmulator.Channels;
            if (force || div != t.LastDiv)
            {
                if (div >= 0)
                {
                    chip.WritePort(1, ch * 2, div & 0xFF);
                    chip.WritePort(1, ch * 2 + 1, div >> 8);
                }
                t.LastDiv = div;
            }
            if (force || vol != t.LastVol)
            {
                chip.WritePort(2, ch, vol);
                t.LastVol = vol;
            }
        }

        public override double Generate()
        {
            double s = 0;
            foreach (var c in scc) s += c.Generate();
            s += psg.Generate() * 0.8;
            return s;
        }
    }

    // ---- PSG만 (AY 둘 = 6음, 사각파)

    private sealed class PsgBackend : PsgDrumBackend
    {
        private readonly PsgEmulator[] psgTone = new PsgEmulator[PsgToneChips];

        public PsgBackend(ChipMidiSynth s) : base(s) { for (int i = 0; i < PsgToneChips; i++) psgTone[i] = new PsgEmulator(PsgEmulator.MsxClock, Rate, false); }

        public override int ToneCount { get { return PsgToneVoices; } }

        public override void Reset()
        {
            foreach (var t in psgTone) { t.Reset(); t.Write(7, 0x38); }   // 톤만 켬 (볼륨 0 = 무음)
            psg.Reset();
        }

        public override void WriteTone(int v, bool force)
        {
            ref var t = ref Tones[v];
            int vol = 0;
            int div = t.LastDiv;
            if (t.Active)
            {
                double vel = t.Velocity / 127.0;
                double level = t.Env * Math.Pow(vel, 1.5) * Gain(t.Channel);
                vol = PsgVolume(level);
                double f = 440.0 * Math.Pow(2, (S.SoundingPitch(ref t) - 69) / 12.0);
                div = Math.Max(1, Math.Min(4095, (int)Math.Round(PsgEmulator.MsxClock / (16.0 * f))));
            }
            var pc = psgTone[v / PsgEmulator.Channels];
            int pch = v % PsgEmulator.Channels;
            if ((force || div != t.LastDiv) && div >= 0) { pc.Write(pch * 2, div & 0xFF); pc.Write(pch * 2 + 1, div >> 8); }
            t.LastDiv = div;
            if (force || vol != t.LastVol) pc.Write(8 + pch, vol);
            t.LastVol = vol;
        }

        public override double Generate()
        {
            double s = 0;
            foreach (var t in psgTone) s += t.Generate() * S.PsgToneGain;
            s += psg.Generate() * 0.8;
            return s;
        }
    }

    // ================================================================ FM-PAC (YM2413 둘)

    /// <summary>GM 갈래 → OPLL 내장 악기 (1 바이올린 2 기타 3 피아노 4 플루트 5 클라리넷 6 오보에 7 트럼펫 8 오르간 9 호른 10 신스 11 하프시코드 12 비브라폰 13 신스 베이스 14 베이스 15 일렉 기타).</summary>
    private static readonly int[] OpllFamily = { 3, 12, 8, 2, 14, 1, 1, 7, 5, 4, 10, 10, 10, 2, 12, 10 };

    /// <summary>GM 프로그램 → OPLL 내장 악기 번호 (1~15).</summary>
    public static int OpllInstrument(int program)
    {
        program &= 127;
        if (program == 6) return 11;                          // 하프시코드
        if (program >= 26 && program <= 31) return 15;        // 일렉 · 오버드라이브 · 디스토션 기타
        if (program >= 38 && program <= 39) return 13;        // 신스 베이스
        if (program == 60 || program == 69) return 9;         // 프렌치 호른 · 잉글리시 호른
        if (program == 68) return 6;                          // 오보에
        return OpllFamily[program >> 3];
    }

    /// <summary>FM-PAC: 칩 0 = 리듬 모드 (멜로디 0~5 + BD · SD · TOM · CYM · HH), 칩 1 = 멜로디 9. 엔벨로프는 칩이.</summary>
    private sealed class FmPacBackend : Backend
    {
        private readonly Ym2413[] opll = { new Ym2413(), new Ym2413() };
        private readonly Resampler[] rs;
        private int rhythmKeys;
        private readonly int[] rhythmVol = new int[3];

        public FmPacBackend(ChipMidiSynth s) : base(s) { rs = new[] { new Resampler(opll[0], opll[0].NativeRate), new Resampler(opll[1], opll[1].NativeRate) }; }

        public override int ToneCount { get { return FmPacVoices; } }
        public override int DrumCount { get { return 0; } }

        public override void Reset()
        {
            for (int i = 0; i < 2; i++) { opll[i].Reset(); rs[i].Clear(); }
            // 칩 0 = 리듬 모드 (멜로디 0~5), 리듬 채널 6~8 주파수는 보통 쓰는 값
            opll[0].Write(0, 0x0E, 0x20);
            opll[0].Write(0, 0x16, 0x20); opll[0].Write(0, 0x17, 0x50); opll[0].Write(0, 0x18, 0xC0);
            opll[0].Write(0, 0x26, 0x05); opll[0].Write(0, 0x27, 0x05); opll[0].Write(0, 0x28, 0x01);
            rhythmKeys = 0;
            Array.Clear(rhythmVol, 0, rhythmVol.Length);
        }

        /// <summary>FM 음 v → 칩 · 채널 (0~5 = 칩 0 (리듬 모드), 6~14 = 칩 1).</summary>
        private void FmChip(int v, out Ym2413 chip, out int ch) { if (v < 6) { chip = opll[0]; ch = v; } else { chip = opll[1]; ch = v - 6; } }

        // LastDiv = 블록 · F번호 (12비트) | 0x1000 키 눌림

        /// <summary>다시 치기: 키를 한 번 놓는다.</summary>
        public override void NoteOn(int v, int wave, int family)
        {
            FmChip(v, out var chip, out int ch);
            int d = Math.Max(0, Tones[v].LastDiv);
            chip.Write(0, 0x20 + ch, (d >> 8) & 0x0F);
            if (Tones[v].LastDiv >= 0) Tones[v].LastDiv &= 0xFFF;
        }

        public override void WriteTone(int v, bool force)
        {
            ref var t = ref Tones[v];
            FmChip(v, out var chip, out int ch);
            if (!t.Active)
            {
                chip.Write(0, 0x20 + ch, (Math.Max(0, t.LastDiv) >> 8) & 0x0F);
                if (t.LastDiv >= 0) t.LastDiv &= 0xFFF;
                return;
            }
            bool key = t.KeyOn || t.Sustained;
            // 크기는 칩 엔벨로프가 내므로 벨로시티 · 채널 크기만 (3dB 칸 = PSG와 같은 표)
            double level = Math.Pow(t.Velocity / 127.0, 1.5) * Gain(t.Channel);
            int att = 15 - PsgVolume(level);
            int vol = OpllInstrument(t.Program) << 4 | att;
            if (force || vol != t.LastVol) { chip.Write(0, 0x30 + ch, vol); t.LastVol = vol; }
            double f = Hz(S.SoundingPitch(ref t));
            int block, fnum = 0;
            for (block = 0; block < 8; block++)
            {
                fnum = (int)Math.Round(f * (1 << (19 - block)) / (Ym2413.DefaultClock / 72));
                if (fnum < 512) break;
            }
            block = Math.Min(7, block);
            fnum = Math.Max(1, Math.Min(511, fnum));
            int hi = (block << 1) | (fnum >> 8);
            int div = (hi << 8 | (fnum & 0xFF)) | (key ? 0x1000 : 0);
            if (force || div != t.LastDiv)
            {
                chip.Write(0, 0x10 + ch, fnum & 0xFF);
                chip.Write(0, 0x20 + ch, (key ? 0x10 : 0) | hi);
                t.LastDiv = div;
            }
        }

        /// <summary>리듬: 종류 → BD · SD · TOM · CYM · HH 키 (놓았다 다시 눌러 새로 친다), 크기 = 리듬 볼륨 (3dB 칸).</summary>
        public override bool DirectDrum(DrumKind k, double level)
        {
            int bit, reg, shift;
            switch (k)
            {
                case DrumKind.Kick: bit = 0x10; reg = 0x36; shift = 0; break;
                case DrumKind.Snare: bit = 0x08; reg = 0x37; shift = 0; break;
                case DrumKind.Tom: bit = 0x04; reg = 0x38; shift = 4; break;
                case DrumKind.Cymbal: bit = 0x02; reg = 0x38; shift = 0; break;
                default: bit = 0x01; reg = 0x37; shift = 4; break;   // 하이햇 · 클릭
            }
            int att = 15 - PsgVolume(level);
            int nv = (rhythmVol[reg - 0x36] & ~(0x0F << shift)) | (att << shift);
            rhythmVol[reg - 0x36] = nv;
            opll[0].Write(0, reg, nv);
            opll[0].Write(0, 0x0E, 0x20 | (rhythmKeys & ~bit));
            rhythmKeys |= bit;
            opll[0].Write(0, 0x0E, 0x20 | rhythmKeys);
            S.FmDrumHits++;
            return true;
        }

        public override void Drum(int v, DrumKind k, double env, double level, double basePitch, double tonePitch, int noise, int frame) { }
        public override void DrumSilence(int v) { }

        public override void AllOff(int c)
        {
            if (c < 0) { rhythmKeys = 0; opll[0].Write(0, 0x0E, 0x20); }
        }

        public override double Generate()
        {
            double s = 0;
            // OPLL은 클럭/72 (약 49.7kHz)로 낸다: 44.1kHz로 줄여
            for (int i = 0; i < 2; i++) s += rs[i].Next() * S.FmPacGain;
            return s;
        }
    }

    // ================================================================ PC엔진 (HuC6280 셋: 멜로디 6 × 2 + 드럼 칩)

    /// <summary>크기 → HuC6280 볼륨 5비트 (한 칸 1.5dB).</summary>
    public static int PceVolume(double level)
    {
        if (level <= 0.0005) return 0;
        return Math.Max(0, Math.Min(31, (int)Math.Round(31 + 20 * Math.Log10(Math.Min(1, level)) / 1.5)));
    }

    /// <summary>드럼 음 0 · 1 = 톤 채널, 그 뒤 = 노이즈 채널 (PC엔진 · 메가드라이브).</summary>
    private static bool ToneNoiseSplit(int v, DrumKind k) { return (v < 2) == ToneKind(k); }

    private sealed class PceBackend : Backend
    {
        private readonly Huc6280Psg[] pce = { new Huc6280Psg(Huc6280Psg.DefaultClock, Rate), new Huc6280Psg(Huc6280Psg.DefaultClock, Rate), new Huc6280Psg(Huc6280Psg.DefaultClock, Rate) };

        public PceBackend(ChipMidiSynth s) : base(s) { }

        public override int ToneCount { get { return PceVoices; } }
        public override int DrumCount { get { return 4; } }

        public override void Reset()
        {
            foreach (var c in pce)
            {
                c.Reset();
                c.Write(0, 1, 0xFF);
                for (int ch = 0; ch < 6; ch++) { c.Write(0, 0, ch); c.Write(0, 5, 0xFF); c.Write(0, 4, 0); }
            }
            for (int ch = 0; ch < 2; ch++) LoadWave(pce[2], ch, (int)Wave.Sine);   // 톤 드럼 = 사인파
        }

        /// <summary>파형 하나를 채널 ch의 파형 메모리에 (DDA를 켰다 끄면 쓰는 자리가 처음으로).</summary>
        private static void LoadWave(Huc6280Psg chip, int ch, int wave)
        {
            chip.Write(0, 0, ch);
            chip.Write(0, 4, 0x40);
            chip.Write(0, 4, 0x00);
            for (int i = 0; i < 32; i++) chip.Write(0, 6, Math.Max(0, Math.Min(31, (Waves[wave][i] + 128) * 31 / 255)));
        }

        public override void NoteOn(int v, int wave, int family)
        {
            if (Tones[v].WaveId == wave) return;
            LoadWave(pce[v / 6], v % 6, wave);
            Tones[v].WaveId = wave;
        }

        public override void WriteTone(int v, bool force)
        {
            ref var t = ref Tones[v];
            var chip = pce[v / 6];
            int ch = v % 6;
            int vol = 0, div = t.LastDiv;
            if (t.Active)
            {
                vol = PceVolume(t.Env * Math.Pow(t.Velocity / 127.0, 1.5) * Gain(t.Channel));
                div = Math.Max(1, Math.Min(4095, (int)Math.Round(Huc6280Psg.DefaultClock / (32.0 * Hz(S.SoundingPitch(ref t))))));
            }
            chip.Write(0, 0, ch);
            if ((force || div != t.LastDiv) && div >= 0) { chip.Write(0, 2, div & 0xFF); chip.Write(0, 3, div >> 8); }
            t.LastDiv = div;
            if (force || vol != t.LastVol) chip.Write(0, 4, vol > 0 ? 0x80 | vol : 0);
            t.LastVol = vol;
        }

        public override bool DrumAllowed(int v, DrumKind k) { return ToneNoiseSplit(v, k); }

        /// <summary>드럼: 톤 (킥 · 탐 · 클릭) = 채널 0 · 1 사인파를 쓸어내림, 그 밖 = 채널 4 · 5 노이즈.</summary>
        public override void Drum(int v, DrumKind k, double env, double level, double basePitch, double tonePitch, int noise, int frame)
        {
            var chip = pce[2];
            int ch = v < 2 ? v : v + 2;
            chip.Write(0, 0, ch);
            int vol = PceVolume(env * level);
            if (ToneKind(k))
            {
                int per = Math.Max(1, Math.Min(4095, (int)Math.Round(Huc6280Psg.DefaultClock / (32.0 * Hz(Math.Max(20, tonePitch))))));
                chip.Write(0, 2, per & 0xFF); chip.Write(0, 3, per >> 8);
            }
            else if (frame == 0)
            {
                int nf = k == DrumKind.ClosedHat || k == DrumKind.OpenHat ? 0x1F : k == DrumKind.Cymbal ? 0x1D : 0x17;
                chip.Write(0, 7, 0x80 | nf);
            }
            chip.Write(0, 4, vol > 0 ? 0x80 | vol : 0);
        }

        public override void DrumSilence(int v) { pce[2].Write(0, 0, v < 2 ? v : v + 2); pce[2].Write(0, 4, 0); }

        public override double Generate()
        {
            double s = 0;
            foreach (var c in pce) { c.Generate(out int l, out int r); s += (l + r) * 0.5 * S.PceGain; }
            return s;
        }
    }

    // ================================================================ NES (2A03 둘)

    /// <summary>갈래 파형 → 사각파 듀티 (0 = 12.5%, 1 = 25%, 2 = 50%).</summary>
    private static int Duty(Wave w)
    {
        switch (w)
        {
            case Wave.Pulse12: return 0;
            case Wave.Square: case Wave.Organ: case Wave.Sine: case Wave.Triangle: case Wave.Bass: return 2;
            default: return 1;
        }
    }

    /// <summary>NES · 게임보이: 베이스 갈래는 4 · 5 (삼각파 · 파형 채널)부터, 나머지는 0~3 (사각파)부터.</summary>
    private static bool BassSplit(int v, int family) { return family == 4 ? v >= 4 : v < 4; }

    private sealed class NesBackend : Backend
    {
        private readonly NesApu[] nes = { new NesApu(NesApu.NtscClock, Rate), new NesApu(NesApu.NtscClock, Rate) };

        public NesBackend(ChipMidiSynth s) : base(s) { }

        public override int ToneCount { get { return NesVoices; } }
        public override int DrumCount { get { return 2; } }
        public override bool Preferred(int v, int family) { return BassSplit(v, family); }

        public override void Reset()
        {
            foreach (var a in nes)
            {
                a.Reset();
                a.Write(0, 0x15, 0x0F);
                a.Write(0, 0x00, 0x30); a.Write(0, 0x04, 0x30);   // 사각파: 길이 멈춤 · 고정 볼륨 0
                a.Write(0, 0x08, 0x80);                            // 삼각파: 꺼짐
                a.Write(0, 0x0C, 0x30);                            // 노이즈: 고정 볼륨 0
            }
        }

        /// <summary>0~3 = 사각파 (칩 v/2, 채널 v%2), 4 · 5 = 삼각파 (칩 v−4). 사각파 볼륨 4비트 (선형이라 크기의 제곱근), 삼각파는 켜고 끄기만.</summary>
        public override void WriteTone(int v, bool force)
        {
            ref var t = ref Tones[v];
            double level = t.Active ? t.Env * Math.Pow(t.Velocity / 127.0, 1.5) * Gain(t.Channel) : 0;
            if (v < 4)
            {
                var apu = nes[v / 2];
                int b = (v % 2) * 4;
                int vol = t.Active ? Math.Max(0, Math.Min(15, (int)Math.Round(Math.Sqrt(level) * 15))) : 0;
                int reg0 = Duty(t.Patch.Wave) << 6 | 0x30 | vol;
                if (force || reg0 != t.LastVol) { apu.Write(0, b, reg0); t.LastVol = reg0; }
                if (!t.Active) return;
                int timer = Math.Max(8, Math.Min(2047, (int)Math.Round(NesApu.NtscClock / (16.0 * Hz(S.SoundingPitch(ref t)))) - 1));
                if (force || timer != t.LastDiv)
                {
                    apu.Write(0, b + 2, timer & 0xFF);
                    // 위 바이트를 쓰면 위상이 처음으로 돌아가 딸깍거리므로 바뀔 때만
                    if (force || t.LastDiv < 0 || (timer >> 8) != (t.LastDiv >> 8)) apu.Write(0, b + 3, 0x08 | (timer >> 8));
                    t.LastDiv = timer;
                }
                return;
            }
            var tri = nes[v - 4];
            bool on = t.Active && level > 0.03;
            if (on)
            {
                int timer = Math.Max(2, Math.Min(2047, (int)Math.Round(NesApu.NtscClock / (32.0 * Hz(S.SoundingPitch(ref t)))) - 1));
                if (force || timer != t.LastDiv || t.LastVol != 1)
                {
                    tri.Write(0, 0x08, 0xFF);
                    tri.Write(0, 0x0A, timer & 0xFF);
                    if (force || t.LastVol != 1 || t.LastDiv < 0 || (timer >> 8) != (t.LastDiv >> 8)) tri.Write(0, 0x0B, 0x08 | (timer >> 8));
                    t.LastDiv = timer;
                }
            }
            else if (force || t.LastVol != 0)
            {
                tri.Write(0, 0x08, 0x80);
                tri.Write(0, 0x0B, 0x08 | (Math.Max(0, t.LastDiv) >> 8));
            }
            t.LastVol = on ? 1 : 0;
        }

        /// <summary>드럼: 노이즈 채널 (주기 번호: 작을수록 높음; 킥 · 탐 = 낮은 노이즈).</summary>
        public override void Drum(int v, DrumKind k, double env, double level, double basePitch, double tonePitch, int noise, int frame)
        {
            var apu = nes[v];
            int vol = Math.Max(0, Math.Min(15, (int)Math.Round(Math.Sqrt(env * level) * 15)));
            apu.Write(0, 0x0C, 0x30 | vol);
            if (frame == 0)
            {
                int idx;
                switch (k)
                {
                    case DrumKind.Kick: idx = 13; break;
                    case DrumKind.Tom: idx = 10; break;
                    case DrumKind.Snare: idx = 6; break;
                    case DrumKind.Cymbal: idx = 3; break;
                    case DrumKind.ClosedHat: case DrumKind.OpenHat: idx = 1; break;
                    default: idx = 4; break;
                }
                apu.Write(0, 0x0E, idx);
                apu.Write(0, 0x0F, 0x08);
            }
        }

        public override void DrumSilence(int v) { nes[v].Write(0, 0x0C, 0x30); }

        public override double Generate()
        {
            double s = 0;
            foreach (var a in nes) { a.Generate(out int l, out int r); s += (l + r) * 0.5 * S.NesGain; }
            return s;
        }
    }

    // ================================================================ 메가드라이브 (YM2612 둘 + SN76489 드럼)

    /// <summary>SN76489 감쇠 (2dB 칸, 15 = 끔).</summary>
    private static int SnAtt(double level)
    {
        if (level <= 0.0005) return 15;
        return Math.Max(0, Math.Min(15, (int)Math.Round(-20 * Math.Log10(Math.Min(1, level)) / 2)));
    }

    private sealed class MegaDriveBackend : Backend
    {
        private readonly OpnChip[] opn2 = { new OpnChip(OpnChip.Variant.Ym2612), new OpnChip(OpnChip.Variant.Ym2612) };
        private readonly Resampler[] rs;
        private readonly Sn76489 sn = new Sn76489(Sn76489.DefaultClock, Rate);

        public MegaDriveBackend(ChipMidiSynth s) : base(s) { rs = new[] { new Resampler(opn2[0], opn2[0].NativeRate), new Resampler(opn2[1], opn2[1].NativeRate) }; }

        public override int ToneCount { get { return MegaDriveVoices; } }

        public override void Reset()
        {
            for (int i = 0; i < 2; i++)
            {
                var o = opn2[i];
                o.Reset();
                rs[i].Clear();
                o.Write(0, 0x22, 0); o.Write(0, 0x27, 0); o.Write(0, 0x2B, 0);
                for (int c = 0; c < 7; c++) if (c != 3) o.Write(0, 0x28, c);
                for (int port = 0; port < 2; port++) for (int c = 0; c < 3; c++) o.Write(port, 0xB4 + c, 0xC0);
            }
            sn.Reset();
            foreach (int r in new[] { 0x9F, 0xBF, 0xDF, 0xFF }) sn.Write(0, 0, r);
        }

        private void Chip(int v, out OpnChip chip, out int port, out int ch, out int keyCh)
        {
            chip = opn2[v / 6];
            int c = v % 6;
            port = c / 3; ch = c % 3;
            keyCh = c < 3 ? c : c + 1;
        }

        private void KeyOff(int v)
        {
            Chip(v, out var chip, out _, out _, out int keyCh);
            chip.Write(0, 0x28, keyCh);
            if (Tones[v].LastDiv >= 0) Tones[v].LastDiv &= 0x3FFF;
        }

        public override void NoteOn(int v, int wave, int family)
        {
            KeyOff(v);
            if (Tones[v].WaveId != family)
            {
                Chip(v, out var chip, out int port, out int ch, out _);
                OpnLoadVoice(chip, port, ch, MdVoices[family]);
                Tones[v].WaveId = family;
            }
        }

        /// <summary>크기 = 캐리어 TL (0.75dB 칸), 엔벨로프는 칩이. LastDiv = 블록 · F번호 (14비트) | 0x4000 키 눌림.</summary>
        public override void WriteTone(int v, bool force)
        {
            ref var t = ref Tones[v];
            Chip(v, out var chip, out int port, out int ch, out int keyCh);
            if (!t.Active)
            {
                if (t.LastDiv < 0 || (t.LastDiv & 0x4000) != 0 || force) chip.Write(0, 0x28, keyCh);
                if (t.LastDiv >= 0) t.LastDiv &= 0x3FFF;
                return;
            }
            bool key = t.KeyOn || t.Sustained;
            double level = Math.Pow(t.Velocity / 127.0, 1.5) * Gain(t.Channel);
            int att = level <= 0.0001 ? 127 : Math.Min(127, (int)Math.Round(-20 * Math.Log10(Math.Min(1, level)) / 0.75));
            if (force || att != t.LastVol)
            {
                var fv = MdVoices[Math.Max(0, t.WaveId)];
                for (int o = 0; o < 4; o++)
                    if (Carrier(fv.Alg, o)) chip.Write(port, 0x40 + SlotOffset[o] + ch, Math.Min(127, fv.Ops[o].Tl + att));
                t.LastVol = att;
            }
            double f = Hz(S.SoundingPitch(ref t));
            double fs = OpnChip.Ym2612Clock / 144;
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

        public override bool DrumAllowed(int v, DrumKind k) { return ToneNoiseSplit(v, k); }

        /// <summary>드럼: 톤 (킥 · 탐 · 클릭) = SN76489 톤 0 · 1 쓸어내림, 그 밖 = 노이즈.</summary>
        public override void Drum(int v, DrumKind k, double env, double level, double basePitch, double tonePitch, int noise, int frame)
        {
            int att = SnAtt(env * level);
            if (ToneKind(k))
            {
                int per = Math.Max(1, Math.Min(1023, (int)Math.Round(Sn76489.DefaultClock / (32.0 * Hz(Math.Max(20, tonePitch))))));
                sn.Write(0, 0, 0x80 | v << 5 | (per & 15));
                sn.Write(0, 0, (per >> 4) & 0x3F);
                sn.Write(0, 0, 0x90 | v << 5 | att);
                return;
            }
            if (frame == 0)
            {
                int rate = k == DrumKind.Snare ? 1 : 0;
                sn.Write(0, 0, 0xE0 | 0x04 | rate);
            }
            sn.Write(0, 0, 0xF0 | att);
        }

        public override void DrumSilence(int v) { sn.Write(0, 0, v < 2 ? 0x9F | v << 5 : 0xFF); }

        public override double Generate()
        {
            double s = 0;
            // YM2612는 클럭/144 (약 53kHz)로 낸다: 44.1kHz로 줄여
            for (int i = 0; i < 2; i++) s += rs[i].Next() * S.MegaDriveGain;
            { sn.Generate(out int l, out int r); s += (l + r) * 0.5 * S.MegaDriveGain * 0.8; }
            return s;
        }
    }

    // ================================================================ 게임보이 (DMG 둘)

    private sealed class GameBoyBackend : Backend
    {
        private readonly GbApu[] gb = { new GbApu(GbApu.DefaultClock, Rate), new GbApu(GbApu.DefaultClock, Rate) };

        public GameBoyBackend(ChipMidiSynth s) : base(s) { }

        public override int ToneCount { get { return GameBoyVoices; } }
        public override int DrumCount { get { return 2; } }
        public override bool Preferred(int v, int family) { return BassSplit(v, family); }

        public override void Reset()
        {
            foreach (var a in gb)
            {
                a.Reset();
                a.Write(0, 0x16, 0x80); a.Write(0, 0x14, 0x77); a.Write(0, 0x15, 0xFF);
                a.Write(0, 0x02, 0x08); a.Write(0, 0x07, 0x08); a.Write(0, 0x11, 0x08);
                a.Write(0, 0x0A, 0x80); a.Write(0, 0x0C, 0x00);
            }
        }

        /// <summary>파형 채널에 갈래 파형 (4비트 32칸).</summary>
        private static void LoadWave(GbApu apu, int wave)
        {
            apu.Write(0, 0x0A, 0x00);
            for (int i = 0; i < 16; i++)
            {
                int hi = Math.Max(0, Math.Min(15, (Waves[wave][i * 2] + 128) * 15 / 255));
                int lo = Math.Max(0, Math.Min(15, (Waves[wave][i * 2 + 1] + 128) * 15 / 255));
                apu.Write(0, 0x20 + i, hi << 4 | lo);
            }
            apu.Write(0, 0x0A, 0x80);
        }

        public override void NoteOn(int v, int wave, int family)
        {
            if (v < 4 || Tones[v].WaveId == wave) return;
            LoadWave(gb[v - 4], wave);
            Tones[v].WaveId = wave;
        }

        /// <summary>0~3 = 사각파 (칩 v/2, 채널 v%2), 4 · 5 = 파형 채널 (칩 v−4). 사각파 볼륨이 바뀌면 다시 트리거한다 (옛 드라이버처럼).</summary>
        public override void WriteTone(int v, bool force)
        {
            ref var t = ref Tones[v];
            double level = t.Active ? t.Env * Math.Pow(t.Velocity / 127.0, 1.5) * Gain(t.Channel) : 0;
            if (v < 4)
            {
                var apu = gb[v / 2];
                int b = (v % 2) * 5;
                int vol = t.Active ? Math.Max(0, Math.Min(15, (int)Math.Round(Math.Sqrt(level) * 15))) : 0;
                int x = t.LastDiv;
                if (t.Active) x = Math.Max(0, Math.Min(2047, (int)Math.Round(2048 - 131072.0 / Hz(S.SoundingPitch(ref t)))));
                if (force || vol != t.LastVol)
                {
                    apu.Write(0, b + 1, Duty(t.Patch.Wave) << 6);
                    apu.Write(0, b + 2, vol << 4 | 0x08);
                    apu.Write(0, b + 3, Math.Max(0, x) & 0xFF);
                    apu.Write(0, b + 4, 0x80 | (Math.Max(0, x) >> 8));
                    t.LastVol = vol;
                    t.LastDiv = x;
                    return;
                }
                if (t.Active && x != t.LastDiv)
                {
                    apu.Write(0, b + 3, x & 0xFF);
                    apu.Write(0, b + 4, x >> 8);
                    t.LastDiv = x;
                }
                return;
            }
            var w = gb[v - 4];
            int code = !t.Active ? 0 : level > 0.5 ? 1 : level > 0.2 ? 2 : level > 0.05 ? 3 : 0;
            if (force || code != t.LastVol) { w.Write(0, 0x0C, code << 5); t.LastVol = code; }
            if (!t.Active) return;
            int wx = Math.Max(0, Math.Min(2047, (int)Math.Round(2048 - 65536.0 / Hz(S.SoundingPitch(ref t)))));
            if (force || wx != t.LastDiv)
            {
                w.Write(0, 0x0D, wx & 0xFF);
                w.Write(0, 0x0E, (force ? 0x80 : 0) | (wx >> 8));
                t.LastDiv = wx;
            }
        }

        /// <summary>드럼: 노이즈 채널, 처음 한 번만 (칩 엔벨로프로 줄어든다).</summary>
        public override void Drum(int v, DrumKind k, double env, double level, double basePitch, double tonePitch, int noise, int frame)
        {
            if (frame != 0) return;
            var apu = gb[v];
            int vol = Math.Max(1, Math.Min(15, (int)Math.Round(Math.Sqrt(env * level) * 15)));
            int period, nr43;
            switch (k)
            {
                case DrumKind.Kick: period = 2; nr43 = 0x63; break;
                case DrumKind.Tom: period = 2; nr43 = 0x52; break;
                case DrumKind.Snare: period = 2; nr43 = 0x31; break;
                case DrumKind.Cymbal: period = 5; nr43 = 0x10; break;
                case DrumKind.OpenHat: period = 3; nr43 = 0x00; break;
                case DrumKind.ClosedHat: period = 1; nr43 = 0x00; break;
                default: period = 1; nr43 = 0x08; break;
            }
            apu.Write(0, 0x11, vol << 4 | period);
            apu.Write(0, 0x12, nr43);
            apu.Write(0, 0x13, 0x80);
        }

        public override void DrumSilence(int v) { gb[v].Write(0, 0x11, 0x08); gb[v].Write(0, 0x13, 0x80); }

        public override double Generate()
        {
            double s = 0;
            foreach (var a in gb) { a.Generate(out int l, out int r); s += (l + r) * 0.5 * S.GameBoyGain; }
            return s;
        }
    }

    // ================================================================ 슈퍼패미컴 (S-DSP 둘: 멜로디 13 + 드럼 3)

    /// <summary>S-DSP RAM 배치: 디렉터리 0200h, 샘플 0400h~, 에코 C000h~ (EDL 3 = 6KB).</summary>
    private const int SnesDir = 0x0200, SnesSampleBase = 0x0400, SnesEcho = 0xC000;
    /// <summary>샘플 번호: 0~8 = 갈래 파형 (한 주기 32칸, 반복), 9 = 킥, 10 = 스네어 (한 번).</summary>
    private const int SnesKick = 9, SnesSnare = 10;
    /// <summary>파형 샘플 한 주기 칸 수 (피치 = f × 32 / 32000 × 4096).</summary>
    private const int SnesCycle = 32;

    private static byte[] snesImage, snesDirectory;

    /// <summary>샘플 RAM 그림 (처음 쓸 때 만든다).</summary>
    private static byte[] SnesImage { get { if (snesImage == null) snesImage = BuildSnesImage(out snesDirectory); return snesImage; } }

    /// <summary>16비트 PCM → BRR (필터 0만: 반복이 어긋나지 않게). 마지막 블록에 END (반복이면 LOOP도).</summary>
    public static byte[] EncodeBrr(short[] pcm, bool loop)
    {
        int blocks = (pcm.Length + 15) / 16;
        var o = new byte[blocks * 9];
        for (int b = 0; b < blocks; b++)
        {
            int max = 0;
            for (int i = 0; i < 16; i++) { int at = b * 16 + i; if (at < pcm.Length) max = Math.Max(max, Math.Abs((int)pcm[at])); }
            int shift = 0;
            while (shift < 12 && (int)Math.Round(max / (double)(1 << shift)) > 7) shift++;   // 풀 때 (n << shift) >> 1 을 다시 ×2 하므로 n ≈ pcm / 2^shift
            int head = shift << 4;
            if (b == blocks - 1) head |= 1 | (loop ? 2 : 0);
            o[b * 9] = (byte)head;
            for (int i = 0; i < 16; i += 2)
            {
                int Nib(int at)
                {
                    int s = at < pcm.Length ? pcm[at] : 0;
                    int n = (int)Math.Round(s / (double)(1 << shift));
                    return Math.Max(-8, Math.Min(7, n)) & 15;
                }
                o[b * 9 + 1 + i / 2] = (byte)(Nib(b * 16 + i) << 4 | Nib(b * 16 + i + 1));
            }
        }
        return o;
    }

    /// <summary>합성 킥: 사인을 쓸어내림 (rate Hz, 0.25초).</summary>
    internal static short[] SynthKick(int rate)
    {
        var kick = new short[rate / 4];
        double ph = 0;
        for (int i = 0; i < kick.Length; i++)
        {
            double t = i / (double)rate;
            ph += 2 * Math.PI * (45 + 110 * Math.Exp(-t * 30)) / rate;
            kick[i] = (short)(Math.Sin(ph) * 26000 * Math.Exp(-t * 12));
        }
        return kick;
    }

    /// <summary>합성 스네어: 노이즈 + 짧은 톤 (rate Hz, 0.2초).</summary>
    internal static short[] SynthSnare(int rate, Random rnd)
    {
        var snare = new short[rate / 5];
        double ph = 0;
        for (int i = 0; i < snare.Length; i++)
        {
            double t = i / (double)rate;
            ph += 2 * Math.PI * 190 / rate;
            double n = rnd.NextDouble() * 2 - 1;
            snare[i] = (short)((n * 0.75 * Math.Exp(-t * 18) + Math.Sin(ph) * 0.45 * Math.Exp(-t * 35)) * 24000);
        }
        return snare;
    }

    /// <summary>샘플 RAM 그림 (0400h부터)과 디렉터리 (샘플마다 시작 · 반복 주소).</summary>
    private static byte[] BuildSnesImage(out byte[] dir)
    {
        var parts = new System.Collections.Generic.List<(byte[] data, bool loop)>();
        for (int w = 0; w < Waves.Length; w++)
        {
            var pcm = new short[SnesCycle];
            for (int i = 0; i < SnesCycle; i++) pcm[i] = (short)(Waves[w][i] * 180);
            parts.Add((EncodeBrr(pcm, true), true));
        }
        var rnd = new Random(1234);
        parts.Add((EncodeBrr(SynthKick(32000), false), false));
        parts.Add((EncodeBrr(SynthSnare(32000, rnd), false), false));
        int total = 0;
        foreach (var p in parts) total += p.data.Length;
        var img = new byte[total];
        dir = new byte[parts.Count * 4];
        int at = 0;
        for (int k = 0; k < parts.Count; k++)
        {
            int addr = SnesSampleBase + at;
            Array.Copy(parts[k].data, 0, img, at, parts[k].data.Length);
            dir[k * 4] = (byte)addr; dir[k * 4 + 1] = (byte)(addr >> 8);
            dir[k * 4 + 2] = (byte)addr; dir[k * 4 + 3] = (byte)(addr >> 8);   // 반복 = 처음부터 (한 주기)
            at += parts[k].data.Length;
        }
        return img;
    }

    private sealed class SnesBackend : Backend
    {
        private readonly SnesSpc[] snes = { SnesSpc.DspOnly(), SnesSpc.DspOnly() };
        private readonly Resampler[] rs;
        private readonly int[] kof = new int[2];
        private readonly int[] non = new int[2];

        public SnesBackend(ChipMidiSynth s) : base(s) { rs = new[] { new Resampler(snes[0], SnesSpc.Rate), new Resampler(snes[1], SnesSpc.Rate) }; }

        public override int ToneCount { get { return SnesVoices; } }

        public override void Reset()
        {
            for (int i = 0; i < 2; i++) { Init(snes[i]); rs[i].Clear(); kof[i] = 0; non[i] = 0; }
        }

        /// <summary>S-DSP 하나를 세운다: 샘플 · 디렉터리, 주 볼륨, 에코 (48ms · 되먹임 50% · 작게 16%), 키 오프 모두.</summary>
        private static void Init(SnesSpc d)
        {
            d.Reset();
            d.LoadRam(SnesSampleBase, SnesImage);
            d.LoadRam(SnesDir, snesDirectory);
            d.WriteDsp(0x5D, SnesDir >> 8);
            d.WriteDsp(0x0C, 0x7F); d.WriteDsp(0x1C, 0x7F);           // MVOL
            d.WriteDsp(0x6D, SnesEcho >> 8); d.WriteDsp(0x7D, 3);      // ESA · EDL
            d.WriteDsp(0x0D, 0x40);                                   // EFB
            d.WriteDsp(0x2C, 0x14); d.WriteDsp(0x3C, 0x14);           // EVOL
            d.WriteDsp(0x0F, 0x7F);
            for (int i = 1; i < 8; i++) d.WriteDsp(i * 0x10 + 0x0F, 0);  // FIR = 그대로
            d.WriteDsp(0x2D, 0); d.WriteDsp(0x3D, 0); d.WriteDsp(0x4D, 0);
            d.WriteDsp(0x5C, 0);
            d.WriteDsp(0x6C, 0x00);                                   // FLG: 소리 · 에코 켬
        }

        private void Key(int chip, int voice, bool on)
        {
            var d = snes[chip];
            int bit = 1 << voice;
            if (on)
            {
                kof[chip] &= ~bit;
                d.WriteDsp(0x5C, kof[chip]);
                d.WriteDsp(0x4C, bit);
            }
            else
            {
                kof[chip] |= bit;
                d.WriteDsp(0x5C, kof[chip]);
            }
        }

        /// <summary>갈래 → ADSR: 어택 (프레임) · 서스테인 · 감쇠를 칩 ADSR 칸으로.</summary>
        private static void Adsr(Patch p, out int adsr1, out int adsr2)
        {
            int ar = p.Attack <= 0 ? 15 : p.Attack < 4 ? 13 : p.Attack < 10 ? 11 : 9;
            int sl = Math.Max(0, Math.Min(7, (int)Math.Round(p.Sustain * 8) - 1));
            // 감쇠 빠르기를 다른 풍의 프레임 감쇠 (0.965 ≈ 0.5초)에 맞추고, 서스테인이 있으면 그 크기에서 멈춘다 (다른 풍처럼)
            int dr = p.Decay >= 0.999 ? 7 : p.Decay >= 0.96 ? 1 : p.Decay >= 0.9 ? 3 : 4;
            int sr = p.Sustain > 0 ? 0 : 14;
            adsr1 = 0x80 | dr << 4 | ar;
            adsr2 = sl << 5 | sr;
        }

        /// <summary>샘플 = 갈래 파형, 엔벨로프 = 칩 ADSR (키 오프 = 칩 놓음), 크기 = 보이스 볼륨 (선형 7비트), 에코 켬.</summary>
        public override void WriteTone(int v, bool force)
        {
            ref var t = ref Tones[v];
            int chip = v < 8 ? 0 : 1, voice = v < 8 ? v : v - 8;
            var d = snes[chip];
            int b = voice << 4;
            if (!t.Active)
            {
                if (force || t.LastVol != 0) { Key(chip, voice, false); t.LastVol = 0; }
                return;
            }
            bool key = t.KeyOn || t.Sustained;
            double level = Math.Pow(t.Velocity / 127.0, 1.5) * Gain(t.Channel);
            // 보이스 볼륨은 선형 7비트: 서스테인 음이 PSG + SCC (4비트 볼륨)와 비슷한 크기가 되게 0.62배
            int vol = Math.Max(0, Math.Min(127, (int)Math.Round(level * 127 * 0.62)));
            int p = Math.Max(1, Math.Min(0x3FFF, (int)Math.Round(Hz(S.SoundingPitch(ref t)) * SnesCycle / 32000.0 * 4096)));
            if (force || p != t.LastDiv) { d.WriteDsp(b + 2, p & 0xFF); d.WriteDsp(b + 3, p >> 8); t.LastDiv = p; }
            int state = vol << 1 | (key ? 1 : 0);
            if (force)
            {
                Adsr(t.Patch, out int a1, out int a2);
                d.WriteDsp(b + 0, vol); d.WriteDsp(b + 1, vol);
                d.WriteDsp(b + 4, (int)t.Patch.Wave);
                d.WriteDsp(b + 5, a1); d.WriteDsp(b + 6, a2);
                non[chip] &= ~(1 << voice);
                d.WriteDsp(0x3D, non[chip]);
                d.WriteDsp(0x4D, 0xFF & ~(chip == 1 ? 0xE0 : 0));   // 에코: 멜로디만
                Key(chip, voice, true);
                t.LastVol = state;
                return;
            }
            if (state == t.LastVol) return;
            if ((t.LastVol >> 1) != vol) { d.WriteDsp(b + 0, vol); d.WriteDsp(b + 1, vol); }
            if ((t.LastVol & 1) != 0 && !key) Key(chip, voice, false);
            t.LastVol = state;
        }

        /// <summary>드럼 (칩 1의 보이스 5~7): 킥 · 탐 = 킥 샘플 (탐은 높여서), 스네어 = 스네어 샘플, 하이햇 · 심벌 · 클릭 = DSP 노이즈. 처음 한 번 키 온, 끝은 칩 엔벨로프.</summary>
        public override void Drum(int v, DrumKind k, double env, double level, double basePitch, double tonePitch, int noise, int frame)
        {
            if (frame != 0) return;
            var d = snes[1];
            int voice = 5 + v, b = voice << 4;
            int vol = Math.Max(0, Math.Min(127, (int)Math.Round(level * 64)));   // 샘플 드럼은 PSG 드럼보다 크다: 반으로
            int srcn = SnesKick, p = 0x1000, sr = 18, noiseRate = -1;
            switch (k)
            {
                case DrumKind.Kick: break;
                case DrumKind.Tom: p = (int)(0x1000 * Math.Pow(2, (basePitch - 40) / 12.0)); sr = 16; break;
                case DrumKind.Snare: srcn = SnesSnare; break;
                case DrumKind.ClosedHat: noiseRate = 0x1F; sr = 27; break;
                case DrumKind.OpenHat: noiseRate = 0x1F; sr = 20; break;
                case DrumKind.Cymbal: noiseRate = 0x1D; sr = 16; break;
                default: noiseRate = 0x1C; sr = 28; break;
            }
            p = Math.Max(1, Math.Min(0x3FFF, p));
            d.WriteDsp(b + 0, vol); d.WriteDsp(b + 1, vol);
            d.WriteDsp(b + 2, p & 0xFF); d.WriteDsp(b + 3, p >> 8);
            d.WriteDsp(b + 4, noiseRate >= 0 ? 0 : srcn);
            d.WriteDsp(b + 5, 0x8F | 7 << 4);   // AR 15 · DR 7
            d.WriteDsp(b + 6, sr);              // SL 0 · SR
            if (noiseRate >= 0) { non[1] |= 1 << voice; d.WriteDsp(0x6C, noiseRate); }
            else non[1] &= ~(1 << voice);
            d.WriteDsp(0x3D, non[1]);
            Key(1, voice, true);
        }

        public override void DrumSilence(int v) { Key(1, 5 + v, false); }

        public override double Generate()
        {
            double s = 0;
            // S-DSP는 32kHz: 44.1kHz로 늘려
            for (int i = 0; i < 2; i++) s += rs[i].Next() * S.SnesGain;
            return s;
        }
    }
}
