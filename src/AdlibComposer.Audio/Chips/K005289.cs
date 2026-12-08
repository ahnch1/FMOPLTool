// K005289 — MAME src/devices/sound/k005289.cpp (license BSD-3-Clause, copyright-holders: Bryan McPhail). C#으로 옮김.
namespace AdlibComposer.Audio.Chips;

/// <summary>
/// 코나미 005289 (Nemesis · Bubble System): 주소 발생기 2채널. 파형 = PROM (4비트, 채널마다 256바이트: 32 표본 × 8 파형),
/// 파형 번호 (bit5~7) · 볼륨 (bit0~3)은 AY-3-8910 포트 A · B에서. LD1 · LD2 = 주소 버스 12비트를 피치로 (0FFFh − 주소), TG1 · TG2 = 피치를 주파수로.
/// 표본율 = 클럭 (MAME 스트림), 출력 = Σ (PROM − 8) × 볼륨 (MAME add_int(…, 512)).
/// </summary>
public sealed class K005289
{
    private readonly byte[] prom;
    private readonly int[] counter = new int[2], frequency = new int[2], pitch = new int[2], waveform = new int[2], volume = new int[2];
    public readonly bool[] Muted = new bool[2];
    public readonly double Clock;
    public double SampleRate { get { return Clock; } }

    /// <param name="prom">파형 PROM 512바이트 (채널 0 = 000h~0FFh, 채널 1 = 100h~1FFh).</param>
    public K005289(double clock, byte[] prom) { Clock = clock; this.prom = prom; }

    public void ControlA(int data) { volume[0] = data & 0xF; waveform[0] = (waveform[0] & ~0xE0) | (data & 0xE0); }
    public void ControlB(int data) { volume[1] = data & 0xF; waveform[1] = (waveform[1] & ~0xE0) | (data & 0xE0); }
    public void Ld1(int offset) { pitch[0] = 0xFFF - (offset & 0xFFF); }
    public void Ld2(int offset) { pitch[1] = 0xFFF - (offset & 0xFFF); }
    public void Tg1() { frequency[0] = pitch[0]; }
    public void Tg2() { frequency[1] = pitch[1]; }

    public int Volume(int ch) { return volume[ch]; }
    /// <summary>채널 주파수 (Hz): 32 표본 한 바퀴 = 32 × (주파수 + 1) 걸음.</summary>
    public double Frequency(int ch) { return volume[ch] == 0 ? 0 : Clock / (32.0 * (frequency[ch] + 1)); }

    /// <summary>표본 하나 (MAME 값 × 1 / 512 → ±1 자리를 16비트로: × 64).</summary>
    public int Step()
    {
        int sum = 0;
        for (int i = 0; i < 2; i++)
        {
            if (--counter[i] < 0) { waveform[i] = (waveform[i] & ~0x1F) | ((waveform[i] + 1) & 0x1F); counter[i] = frequency[i]; }
            if (!Muted[i]) sum += ((prom[((i & 1) << 8 | waveform[i]) % prom.Length] & 0xF) - 8) * volume[i];
        }
        return sum * 64;
    }
}
