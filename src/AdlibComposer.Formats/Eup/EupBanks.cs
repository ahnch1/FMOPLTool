// EUP (FM TOWNS Euphony) 음색 자료: FMB (FM 음색 48바이트 × n) · PMB (PCM 악기 32 + 소리).
// eupmini (Tomoaki Hayasaka, GPL 2.0 — modizer libeupmini, Juergen Wothke 판)의 eupplayer_townsEmulator.cpp
// TownsPcmSound · TownsPcmEnvelope · TownsPcmInstrument · EUP_TownsEmulator::set*InstrumentParameter(s)를 옮김.
using System;

namespace AdlibComposer.Formats.Eup;

/// <summary>FM 음색 128개 (48바이트씩). 처음엔 원본 Adapter의 기본 음색, FMB가 있으면 앞에서부터 덮는다.</summary>
public sealed class EupFmBank
{
    public const int Count = 128, Size = 48;

    /// <summary>원본 emscripten Adapter.cpp가 모든 번호에 먼저 넣는 음색.</summary>
    private static readonly byte[] Default =
    {
        32, 32, 32, 32, 32, 32, 32, 32,
        17, 33, 10, 17, 25, 10, 57, 0, 154, 152, 218, 216, 15, 12, 7, 12,
        0, 5, 3, 5, 38, 40, 70, 40, 20, 0xc0,
        0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
    };

    private readonly byte[][] ins = new byte[Count][];

    public EupFmBank()
    {
        for (int n = 0; n < Count; n++) ins[n] = (byte[])Default.Clone();
    }

    /// <summary>FMB 파일: 머리 8바이트 + 48바이트 음색들 (128개 넘으면 원본처럼 버림).</summary>
    public void Load(byte[] fmb)
    {
        if (fmb == null) return;
        int n = (fmb.Length - 8) / Size;
        for (int i = 0; i < n && i < Count; i++) Array.Copy(fmb, 8 + Size * i, ins[i], 0, Size);
    }

    /// <summary>음색 num (0~127), 범위 밖이면 null (원본 programChange).</summary>
    public byte[] this[int num] { get { return num >= 0 && num < Count ? ins[num] : null; } }
}

/// <summary>PCM 소리 하나 (TownsPcmSound): 8비트 부호+크기 표본, 되풀이 구간, 기준 음.</summary>
public sealed class EupPcmSound
{
    public readonly int Id, NumSamples, LoopStart, LoopLength, SamplingRate, KeyOffset, AdjustedSamplingRate, KeyNote;
    public readonly string Name;
    /// <summary>표본 (+1칸 = 0, 원본처럼 보간이 끝을 넘어도 되게).</summary>
    public readonly sbyte[] Samples;

    public EupPcmSound(byte[] d, int p)
    {
        Name = EupBanks.Name(d, p, 8);
        Id = EupBanks.P4(d, p + 8);
        int num = EupBanks.P4(d, p + 12);
        LoopStart = EupBanks.P4(d, p + 16);
        LoopLength = EupBanks.P4(d, p + 20);
        SamplingRate = EupBanks.P2(d, p + 24);
        KeyOffset = (short)EupBanks.P2(d, p + 26);
        AdjustedSamplingRate = unchecked((SamplingRate + KeyOffset) * (1000 * 0x10000 / 0x62));   // 원본 int 셈 (넘치면 그대로 감김)
        KeyNote = EupBanks.B(d, p + 28);
        int n = Math.Max(0, num);
        Samples = new sbyte[n + 1];
        for (int i = 0; i < n; i++)
        {
            int v = EupBanks.B(d, p + 32 + i);
            Samples[i] = (sbyte)(v >= 0x80 ? (v & 0x7f) : -v);
        }
        if (LoopStart >= num) LoopStart = 0;
        if (LoopLength > num - LoopStart) LoopLength = 0;
        if (LoopLength != 0 && LoopStart + LoopLength < num) num = LoopStart + LoopLength;
        NumSamples = num;
    }
}

/// <summary>PCM 엔벨로프 틀 (TownsPcmEnvelope의 값들). 소리 낼 때마다 <see cref="EupPcmEnvelope"/>로 복사해 쓴다.</summary>
public sealed class EupPcmEnvelopeSpec
{
    public readonly int TotalLevel, AttackRate, DecayRate, SustainLevel, SustainRate, ReleaseRate, RootKeyOffset;

    public EupPcmEnvelopeSpec(byte[] d, int p)
    {
        TotalLevel = EupBanks.B(d, p);
        AttackRate = EupBanks.B(d, p + 1) * 10;
        DecayRate = EupBanks.B(d, p + 2) * 10;
        SustainLevel = EupBanks.B(d, p + 3);
        SustainRate = EupBanks.B(d, p + 4) * 20;
        ReleaseRate = EupBanks.B(d, p + 5) * 10;
        RootKeyOffset = (sbyte)EupBanks.B(d, p + 6);
    }
}

/// <summary>PCM 엔벨로프 (TownsPcmEnvelope): 표본마다 한 칸 (rate = 출력 표본률).</summary>
public sealed class EupPcmEnvelope
{
    private const int Ready = 0, Attacking = 1, Decaying = 2, Sustaining = 3, Releasing = 4;
    private readonly EupPcmEnvelopeSpec s;
    private int state, currentLevel, rate, tickCount, releaseLevel;

    public EupPcmEnvelope(EupPcmEnvelopeSpec spec) { s = spec; }

    public int State { get { return state; } }
    public int RootKeyOffset { get { return s.RootKeyOffset; } }

    public void Start(int r)
    {
        state = Attacking;
        currentLevel = 0;
        rate = r;
        tickCount = 0;
    }

    public void Release()
    {
        if (state == Ready) return;
        state = Releasing;
        releaseLevel = currentLevel;
        tickCount = 0;
    }

    public int NextTick()
    {
        switch (state)
        {
            case Ready:
                return 0;
            case Attacking:
                if (s.AttackRate == 0) currentLevel = s.TotalLevel;
                else if (s.AttackRate >= 1270) currentLevel = 0;
                else currentLevel = (int)(unchecked(s.TotalLevel * tickCount++) * 1000L / unchecked(s.AttackRate * rate));
                if (currentLevel >= s.TotalLevel) { currentLevel = s.TotalLevel; state = Decaying; tickCount = 0; }
                break;
            case Decaying:
                if (s.DecayRate == 0) currentLevel = s.SustainLevel;
                else if (s.DecayRate >= 1270) currentLevel = s.TotalLevel;
                else currentLevel = (int)(s.TotalLevel - unchecked((s.TotalLevel - s.SustainLevel) * tickCount++) * 1000L / unchecked(s.DecayRate * rate));
                if (currentLevel <= s.SustainLevel) { currentLevel = s.SustainLevel; state = Sustaining; tickCount = 0; }
                break;
            case Sustaining:
                if (s.SustainRate == 0) currentLevel = 0;
                else if (s.SustainRate >= 2540) currentLevel = s.SustainLevel;
                else currentLevel = (int)(s.SustainLevel - unchecked(s.SustainLevel * tickCount++) * 1000L / unchecked(s.SustainRate * rate));
                if (currentLevel <= 0) { currentLevel = 0; state = Ready; tickCount = 0; }
                break;
            case Releasing:
                if (s.ReleaseRate == 0) currentLevel = 0;
                else if (s.ReleaseRate >= 1270) currentLevel = releaseLevel;
                else currentLevel = (int)(releaseLevel - unchecked(releaseLevel * tickCount++) * 1000L / unchecked(s.ReleaseRate * rate));
                if (currentLevel <= 0) { currentLevel = 0; state = Ready; }
                break;
        }
        return currentLevel;
    }
}

/// <summary>PCM 악기 (TownsPcmInstrument): 건반 나누기 8칸 → 소리 · 엔벨로프.</summary>
public sealed class EupPcmInstrument
{
    public const int Splits = 8;
    public readonly string Name;
    private readonly int[] split = new int[Splits], soundId = new int[Splits];
    private readonly EupPcmSound[] sound = new EupPcmSound[Splits];
    private readonly EupPcmEnvelopeSpec[] env = new EupPcmEnvelopeSpec[Splits];

    public EupPcmInstrument(byte[] d, int p)
    {
        Name = EupBanks.Name(d, p, 8);
        for (int n = 0; n < Splits; n++)
        {
            split[n] = EupBanks.P2(d, p + 16 + 2 * n);
            soundId[n] = EupBanks.P4(d, p + 32 + 4 * n);
            env[n] = new EupPcmEnvelopeSpec(d, p + 64 + 8 * n);
        }
    }

    public void Register(EupPcmSound s)
    {
        for (int i = 0; i < Splits; i++) if (soundId[i] == s.Id) sound[i] = s;
    }

    private int SplitOf(int note)
    {
        int n;
        for (n = 0; n < Splits - 1; n++) if (note <= split[n]) break;
        return n;
    }

    public EupPcmSound FindSound(int note) { return sound[SplitOf(note)]; }
    public EupPcmEnvelopeSpec FindEnvelope(int note) { return env[SplitOf(note)]; }
}

/// <summary>PMB 파일: 머리 8바이트 + 악기 32 × 128바이트 + 소리들 (32바이트 머리 + 표본).</summary>
public sealed class EupPcmBank
{
    public const int Instruments = 32, MaxSounds = 128;
    public readonly EupPcmInstrument[] Instrument = new EupPcmInstrument[Instruments];
    public int SoundCount { get; private set; }
    public string Name = "";

    public EupPcmBank(byte[] pmb)
    {
        for (int n = 0; n < Instruments; n++) Instrument[n] = new EupPcmInstrument(pmb, 8 + 128 * n);
        int p = 8 + 128 * Instruments;
        for (int m = 0; m < MaxSounds && p < pmb.Length; m++)
        {
            var s = new EupPcmSound(pmb, p);
            foreach (var ins in Instrument) ins.Register(s);
            SoundCount++;
            long next = p + 32L + EupBanks.P4(pmb, p + 12);
            if (next <= p || next > int.MaxValue) break;
            p = (int)next;
        }
    }

    /// <summary>프로그램 체인지 번호 → 악기 (0~31), 아니면 null.</summary>
    public EupPcmInstrument this[int num] { get { return num >= 0 && num < Instruments ? Instrument[num] : null; } }
}

internal static class EupBanks
{
    public static int B(byte[] d, int i) { return i >= 0 && i < d.Length ? d[i] : 0; }
    public static int P2(byte[] d, int i) { return B(d, i) | B(d, i + 1) << 8; }
    public static int P4(byte[] d, int i) { return P2(d, i) | P2(d, i + 2) << 16; }

    public static string Name(byte[] d, int p, int n)
    {
        var c = new char[n];
        int len = 0;
        for (int i = 0; i < n; i++) { int b = B(d, p + i); if (b == 0) break; c[len++] = (char)b; }
        return new string(c, 0, len).TrimEnd();
    }
}
