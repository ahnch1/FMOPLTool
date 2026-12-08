// VLM5030 — MAME src/devices/sound/vlm5030.cpp (license BSD-3-Clause, copyright-holders: Tatsuyuki Satoh)
// 계수표: MAME src/devices/sound/tms5110r.hxx vlm5030_coeff (BSD-3-Clause, Frank Palazzolo · Couriersud · Jonathan Gevaryahu;
// 칩 디캡 ogoun · John McMaster). C#으로 옮김 — 표본 하나씩 걷는 꼴로 (MAME는 스트림 덩어리).
using System;

namespace AdlibComposer.Audio.Chips;

/// <summary>
/// 산요 VLM5030 음성 합성 (LPC 10차 격자 필터). 표본율 = 클럭 / 440 (3.58MHz → 8136Hz).
/// 핀: 데이터 래치 (<see cref="Data"/>), RST · ST · VCU, BSY 읽기. ST H→L = 말하기 시작 (간접: ROM 표 [래치 &amp; FEh + (래치 &amp; 1) &lt;&lt; 8] 의 주소).
/// </summary>
public sealed class Vlm5030
{
    private const int FrSize = 4;
    private static readonly int[] SpeedTable = { 160 / FrSize, 120 / FrSize, 80 / FrSize, 80 / FrSize, 160 / FrSize, 240 / FrSize, 200 / FrSize, 200 / FrSize };
    private static readonly int[] KAt = { 42, 37, 33, 29, 26, 23, 20, 17, 14, 11 };   // 프레임 안 비트 자리 (K1~K10)
    private static readonly int[] KBits = { 6, 5, 4, 4, 3, 3, 3, 3, 3, 3 };
    private static readonly int[] Energy = { 0, 1, 2, 3, 5, 6, 7, 9, 11, 13, 15, 17, 19, 22, 24, 27, 31, 34, 38, 42, 47, 51, 57, 62, 68, 75, 82, 89, 98, 107, 116, 127 };
    private static readonly int[] Pitch = { 0, 21, 22, 23, 24, 25, 26, 27, 28, 29, 31, 33, 35, 37, 39, 41, 43, 45, 49, 53, 57, 61, 65, 69, 73, 77, 85, 93, 101, 109, 117, 125 };
    private static readonly int[] K34 = { 0, 64, 128, 192, 256, 320, 384, 448, -512, -448, -384, -320, -256, -192, -128, -64 };
    private static readonly int[] K5 = { 0, 128, 256, 384, -512, -384, -256, -128 };
    private static readonly int[][] KTable =
    {
        new[] { 390, 403, 414, 425, 434, 443, 450, 457, 463, 469, 474, 478, 482, 485, 488, 491, 494, 496, 498, 499, 501, 502, 503, 504, 505, 506, 507, 507, 508, 508, 509, 509,
            -390, -376, -360, -344, -325, -305, -284, -261, -237, -211, -183, -155, -125, -95, -64, -32, 0, 32, 64, 95, 125, 155, 183, 211, 237, 261, 284, 305, 325, 344, 360, 376 },
        new[] { 0, 50, 100, 149, 196, 241, 284, 325, 362, 396, 426, 452, 473, 490, 502, 510, 0, -510, -502, -490, -473, -452, -426, -396, -362, -325, -284, -241, -196, -149, -100, -50 },
        K34, K34, K5, K5, K5, K5, K5, K5,
    };

    private const int PhReset = 0, PhIdle = 1, PhSetup = 2, PhWait = 3, PhRun = 4, PhStop = 5, PhEnd = 6;

    public readonly double Clock;
    public double SampleRate { get { return Clock / 440.0; } }
    /// <summary>음성 ROM 읽기 (주소 0~FFFFh).</summary>
    public Func<int, byte> ReadByte = a => 0;
    /// <summary>진단: 말하기 시작 수.</summary>
    public int Starts { get; private set; }

    private int address, pinBsy, pinSt, pinVcu, pinRst, latch, vcuAddrH, parameter, phase = PhIdle;
    private int frameSize, pitchOffset, interpStep, interpCount, sampleCount, pitchCount;
    private int oldEnergy, oldPitch, targetEnergy, targetPitch, newEnergy, newPitch, currentEnergy, currentPitch;
    private readonly int[] oldK = new int[10], newK = new int[10], currentK = new int[10], targetK = new int[10], x = new int[10];
    private uint rand = 0x12345678;
    private readonly int[] u = new int[11];

    public Vlm5030(double clock)
    {
        Clock = clock;
        Reset();
        phase = PhIdle;
    }

    public void Reset()
    {
        phase = PhReset; address = 0; vcuAddrH = 0; pinBsy = 0;
        oldEnergy = oldPitch = newEnergy = newPitch = currentEnergy = currentPitch = targetEnergy = targetPitch = 0;
        Array.Clear(oldK, 0, 10); Array.Clear(newK, 0, 10); Array.Clear(currentK, 0, 10); Array.Clear(targetK, 0, 10); Array.Clear(x, 0, 10);
        interpCount = sampleCount = pitchCount = 0;
        SetupParameter(0);
    }

    public bool Busy { get { return pinBsy != 0; } }
    public void Data(byte v) { latch = v; }

    public void Rst(bool state)
    {
        int s = state ? 1 : 0;
        if (pinRst == s) return;
        pinRst = s;
        if (s == 0) SetupParameter(latch);
        else if (pinBsy != 0) Reset();
    }

    public void Vcu(bool state) { pinVcu = state ? 1 : 0; }

    public void St(bool state)
    {
        int s = state ? 1 : 0;
        if (pinSt == s) return;
        pinSt = s;
        if (s == 0)
        {
            if (pinVcu != 0) { vcuAddrH = (latch << 8) + 1; return; }
            if (vcuAddrH != 0) { address = (vcuAddrH & 0xFF00) + latch; vcuAddrH = 0; }
            else
            {
                int table = (latch & 0xFE) + ((latch & 1) << 8);
                address = (ReadByte(table) << 8) | ReadByte(table + 1);
            }
            sampleCount = frameSize;
            interpCount = FrSize;
            phase = PhRun;
            Starts++;
        }
        else
        {
            phase = PhSetup;
            sampleCount = 1;
            pinBsy = 1;
        }
    }

    private void SetupParameter(int p)
    {
        parameter = p;
        interpStep = (p & 2) != 0 ? 4 : (p & 1) != 0 ? 2 : 1;
        frameSize = SpeedTable[(p >> 3) & 7];
        pitchOffset = (p & 0x80) != 0 ? -8 : (p & 0x40) != 0 ? 8 : 0;
    }

    private int GetBits(int sbit, int bits)
    {
        int o = address + (sbit >> 3);
        int d = ReadByte(o & 0xFFFF) | (ReadByte((o + 1) & 0xFFFF) << 8);
        return (d >> (sbit & 7)) & (0xFF >> (8 - bits));
    }

    private int ParseFrame()
    {
        oldEnergy = newEnergy; oldPitch = newPitch;
        Array.Copy(newK, oldK, 10);
        int cmd = ReadByte(address & 0xFFFF);
        if ((cmd & 1) != 0)
        {
            newEnergy = newPitch = 0;
            Array.Clear(newK, 0, 10);
            address++;
            if ((cmd & 2) != 0) return 0;              // 말 끝
            return ((cmd >> 2) + 1) * 2 * FrSize;      // 조용한 프레임
        }
        newPitch = Pitch[GetBits(1, 5)];
        if (newPitch > 0) newPitch += pitchOffset;
        newEnergy = Energy[GetBits(6, 5)];
        for (int i = 9; i >= 0; i--) newK[i] = KTable[i][GetBits(KAt[i], KBits[i])];
        address += 6;
        return FrSize;
    }

    /// <summary>표본 하나 (−32768~32767 자리, MAME 값 / 512).</summary>
    public int Step()
    {
        if (phase == PhRun || phase == PhStop)
        {
            if (sampleCount == 0)
            {
                if (phase == PhStop) { phase = PhEnd; sampleCount = 1; return 0; }
                sampleCount = frameSize;
                if (interpCount == 0)
                {
                    interpCount = ParseFrame();
                    if (interpCount == 0) { interpCount = FrSize; sampleCount = frameSize; phase = PhStop; }
                    currentEnergy = oldEnergy; currentPitch = oldPitch;
                    Array.Copy(oldK, currentK, 10);
                    if (currentEnergy == 0) { targetEnergy = 0; targetPitch = currentPitch; Array.Copy(currentK, targetK, 10); }
                    else { targetEnergy = newEnergy; targetPitch = newPitch; Array.Copy(newK, targetK, 10); }
                }
                interpCount -= interpStep;
                int eff = FrSize - (interpCount % FrSize);
                currentEnergy = oldEnergy + (targetEnergy - oldEnergy) * eff / FrSize;
                if (oldPitch > 1) currentPitch = oldPitch + (targetPitch - oldPitch) * eff / FrSize;
                for (int i = 0; i <= 9; i++) currentK[i] = oldK[i] + (targetK[i] - oldK[i]) * eff / FrSize;
            }
            int val;
            if (oldEnergy == 0) val = 0;
            else if (oldPitch <= 1) { rand = rand * 1103515245 + 12345; val = ((rand >> 16) & 1) != 0 ? currentEnergy : -currentEnergy; }
            else val = pitchCount == 0 ? currentEnergy : 0;
            u[10] = val;
            for (int i = 9; i >= 0; i--) u[i] = u[i + 1] - ((-currentK[i] * x[i]) / 512);
            for (int i = 9; i >= 1; i--) x[i] = x[i - 1] + ((-currentK[i - 1] * u[i - 1]) / 512);
            x[0] = u[0];
            sampleCount--;
            pitchCount++;
            if (pitchCount >= currentPitch) pitchCount = 0;
            return Math.Max(-512, Math.Min(511, u[0])) * 64;
        }
        if (phase == PhSetup) { if (--sampleCount <= 0) { sampleCount = 0; phase = PhWait; } }
        else if (phase == PhEnd) { if (--sampleCount <= 0) { sampleCount = 0; pinBsy = 0; phase = PhIdle; } }
        return 0;
    }
}
