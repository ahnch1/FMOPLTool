// YMZ280B (Yamaha PCMD8) — MAME src/devices/sound/ymz280b.cpp를 C#으로 옮김.
// license:BSD-3-Clause, copyright-holders:Aaron Giles
using System;

namespace AdlibComposer.Audio.Chips;

/// <summary>
/// Yamaha YMZ280B: 8음 PCM/ADPCM (4비트 ADPCM · 8비트 · 16비트 PCM), 되풀이 · 멈춤 주소, 총 레벨 256단계 · 팬 16단계, 끝날 때 IRQ.
/// 내부 표본율 = 클럭 / 192 (16.9344MHz → 88.2kHz); 음마다 (fnum + 1) / 512 걸음으로 표본을 뽑아 앞 · 뒤 선형 보간 (MAME와 같음).
/// 표본 메모리는 <see cref="Rom"/> (24비트 주소, 바이트).
/// <para>포트: <see cref="Write"/>(0, 레지스터 번호) · (1, 데이터), <see cref="Read"/>(1) = 상태 (읽으면 지움), (0) = 외부 메모리 읽기.</para>
/// </summary>
public sealed class Ymz280b
{
    private const int FRAC_BITS = 9, FRAC_ONE = 1 << FRAC_BITS;
    private static readonly int[] IndexScale = { 0x0e6, 0x0e6, 0x0e6, 0x0e6, 0x133, 0x199, 0x200, 0x266 };
    private static readonly int[] DiffLookup = new int[16];

    static Ymz280b()
    {
        for (int nib = 0; nib < 16; nib++)
        {
            int value = (nib & 0x07) * 2 + 1;
            DiffLookup[nib] = (nib & 0x08) != 0 ? -value : value;
        }
    }

    private sealed class Voice
    {
        public bool Playing, Ended, KeyOn, Looping;
        public int Mode, Fnum, Level, Pan;
        public int Start, Stop, LoopStart, LoopEnd, Position;
        public int Signal, StepSize, LoopSignal, LoopStep, LoopCount;
        public int OutputLeft, OutputRight, OutputStep, OutputPos = FRAC_ONE;
        public int Last, Curr;
    }

    private readonly Voice[] voices = new Voice[8];
    private int currentRegister, statusRegister, irqMask;
    private bool irqEnable, keyOnEnable, extMemEnable;
    private int extReadLatch, extHi, extMid, extAddress;

    /// <summary>표본 메모리 (주소 24비트를 넘으면 0).</summary>
    public byte[] Rom = Array.Empty<byte>();
    public readonly double Clock;
    /// <summary>내부 표본율 (Hz) = 클럭 / 192.</summary>
    public double SampleRate => Clock / 192.0;
    /// <summary>IRQ 줄 (상태 &amp; 마스크, 켜짐 비트가 있을 때).</summary>
    public bool Irq => irqEnable && (statusRegister & irqMask) != 0;
    public int KeyOns { get; private set; }
    public readonly bool[] Muted = new bool[8];

    public Ymz280b(double clock)
    {
        Clock = clock;
        for (int i = 0; i < 8; i++) voices[i] = new Voice();
        Reset();
    }

    public void Reset()
    {
        for (int i = 0xff; i >= 0; i--) { currentRegister = i; WriteRegister(0); }
        currentRegister = 0; statusRegister = 0; extAddress = 0;
        foreach (var v in voices) { v.Curr = v.Last = 0; v.OutputPos = FRAC_ONE; v.Playing = false; }
    }

    private int ReadByte(int a) { a &= 0xffffff; return a < Rom.Length ? Rom[a] : 0; }

    public int Read(int offset)
    {
        if ((offset & 1) == 0)
        {
            if (!extMemEnable) return 0xff;
            int ret = extReadLatch;
            extReadLatch = ReadByte(extAddress);
            extAddress = (extAddress + 1) & 0xffffff;
            return ret;
        }
        int r = statusRegister;
        statusRegister = 0;
        return r;
    }

    public void Write(int offset, int data)
    {
        if ((offset & 1) == 0) currentRegister = data & 0xff;
        else WriteRegister(data & 0xff);
    }

    private static void UpdateStep(Voice v) { v.OutputStep = (v.Mode == 1 ? v.Fnum & 0xff : v.Fnum & 0x1ff) + 1; }

    private static void UpdateVolumes(Voice v)
    {
        if (v.Pan == 8) { v.OutputLeft = v.Level; v.OutputRight = v.Level; }
        else if (v.Pan < 8) { v.OutputLeft = v.Level; v.OutputRight = v.Pan == 0 ? 0 : v.Level * (v.Pan - 1) / 7; }
        else { v.OutputLeft = v.Level * (15 - v.Pan) / 7; v.OutputRight = v.Level; }
    }

    private void WriteRegister(int data)
    {
        int r = currentRegister;
        if (r < 0x80)
        {
            var v = voices[(r >> 2) & 7];
            switch (r & 0xe3)
            {
                case 0x00: v.Fnum = (v.Fnum & 0x100) | data; UpdateStep(v); break;
                case 0x01:
                    v.Fnum = (v.Fnum & 0xff) | ((data & 1) << 8);
                    v.Looping = (data & 0x10) != 0;
                    if ((data & 0x60) == 0) data &= 0x7f;
                    else v.Mode = (data & 0x60) >> 5;
                    if (!v.KeyOn && (data & 0x80) != 0 && keyOnEnable)
                    {
                        v.Playing = true; v.Ended = false;
                        v.Position = v.Start;
                        v.Signal = v.LoopSignal = 0;
                        v.StepSize = v.LoopStep = 0x7f;
                        v.LoopCount = 0;
                        KeyOns++;
                    }
                    else if (v.KeyOn && (data & 0x80) == 0) v.Playing = false;
                    v.KeyOn = (data & 0x80) != 0;
                    UpdateStep(v);
                    break;
                case 0x02: v.Level = data; UpdateVolumes(v); break;
                case 0x03: v.Pan = data & 0x0f; UpdateVolumes(v); break;
                case 0x20: v.Start = (v.Start & (0x00ffff << 1)) | (data << 17); break;
                case 0x21: v.LoopStart = (v.LoopStart & (0x00ffff << 1)) | (data << 17); break;
                case 0x22: v.LoopEnd = (v.LoopEnd & (0x00ffff << 1)) | (data << 17); break;
                case 0x23: v.Stop = (v.Stop & (0x00ffff << 1)) | (data << 17); break;
                case 0x40: v.Start = (v.Start & (0xff00ff << 1)) | (data << 9); break;
                case 0x41: v.LoopStart = (v.LoopStart & (0xff00ff << 1)) | (data << 9); break;
                case 0x42: v.LoopEnd = (v.LoopEnd & (0xff00ff << 1)) | (data << 9); break;
                case 0x43: v.Stop = (v.Stop & (0xff00ff << 1)) | (data << 9); break;
                case 0x60: v.Start = (v.Start & (0xffff00 << 1)) | (data << 1); break;
                case 0x61: v.LoopStart = (v.LoopStart & (0xffff00 << 1)) | (data << 1); break;
                case 0x62: v.LoopEnd = (v.LoopEnd & (0xffff00 << 1)) | (data << 1); break;
                case 0x63: v.Stop = (v.Stop & (0xffff00 << 1)) | (data << 1); break;
            }
            return;
        }
        switch (r)
        {
            case 0x84: extHi = data << 16; break;
            case 0x85: extMid = data << 8; break;
            case 0x86:
                extAddress = extHi | extMid | data;
                if (extMemEnable) extReadLatch = ReadByte(extAddress);
                break;
            case 0x87:
                if (extMemEnable) extAddress = (extAddress + 1) & 0xffffff;   // RAM 쓰기 — ROM만 다루므로 주소만 넘김
                break;
            case 0xfe: irqMask = data; break;
            case 0xff:
                extMemEnable = (data & 0x40) != 0;
                irqEnable = (data & 0x10) != 0;
                if (keyOnEnable && (data & 0x80) == 0)
                    foreach (var v in voices) v.Playing = false;
                else if (!keyOnEnable && (data & 0x80) != 0)
                    foreach (var v in voices) if (v.KeyOn && v.Looping) v.Playing = true;
                keyOnEnable = (data & 0x80) != 0;
                break;
        }
    }

    /// <summary>음 하나의 다음 표본 (재생 중이 아니면 0 쪽으로 줄어듦 — MAME의 나머지 램프).</summary>
    private int NextSample(int index, Voice v)
    {
        if (!v.Playing || v.Mode == 0)
        {
            int t = v.Curr;
            return t < 0 ? -((-t * 15) >> 4) : (t * 15) >> 4;
        }
        int s;
        switch (v.Mode)
        {
            case 1:
            {
                int val = ReadByte(v.Position / 2) >> ((~v.Position & 1) << 2);
                int signal = v.Signal + v.StepSize * DiffLookup[val & 15] / 8;
                if (signal > 32767) signal = 32767; else if (signal < -32768) signal = -32768;
                int step = (v.StepSize * IndexScale[val & 7]) >> 8;
                if (step > 0x6000) step = 0x6000; else if (step < 0x7f) step = 0x7f;
                v.Signal = signal; v.StepSize = step;
                s = signal;
                v.Position++;
                if (v.Looping)
                {
                    if (v.Position == v.LoopStart && v.LoopCount == 0) { v.LoopSignal = v.Signal; v.LoopStep = v.StepSize; }
                    if (v.Position >= v.LoopEnd && v.KeyOn)
                    {
                        v.Position = v.LoopStart; v.Signal = v.LoopSignal; v.StepSize = v.LoopStep; v.LoopCount++;
                    }
                }
                break;
            }
            case 2:
                s = (sbyte)ReadByte(v.Position / 2) * 256;
                v.Position += 2;
                if (v.Looping && v.Position >= v.LoopEnd && v.KeyOn) v.Position = v.LoopStart;
                break;
            default:
                s = (short)((ReadByte(v.Position / 2 + 1) << 8) | ReadByte(v.Position / 2));
                v.Position += 4;
                if (v.Looping && v.Position >= v.LoopEnd && v.KeyOn) v.Position = v.LoopStart;
                break;
        }
        if (v.Position >= v.Stop)
        {
            v.Playing = false;
            statusRegister |= 1 << index;
        }
        return s;
    }

    /// <summary>내부 표본율 (<see cref="SampleRate"/>)로 한 표본 (16비트 크기, 왼 · 오른).</summary>
    public void Step(out int left, out int right)
    {
        int l = 0, r = 0;
        for (int i = 0; i < 8; i++)
        {
            var v = voices[i];
            if (!v.Playing && v.Curr == 0 && v.Last == 0) { v.OutputPos = FRAC_ONE; continue; }
            while (v.OutputPos >= FRAC_ONE)
            {
                v.OutputPos -= FRAC_ONE;
                v.Last = v.Curr;
                v.Curr = NextSample(i, v);
            }
            int interp = (v.Last * (FRAC_ONE - v.OutputPos) + v.Curr * v.OutputPos) >> FRAC_BITS;
            v.OutputPos += v.OutputStep;
            if (Muted[i]) continue;
            l += interp * v.OutputLeft;
            r += interp * v.OutputRight;
        }
        left = l >> 9;
        right = r >> 9;
    }

    // ---- 진단 ----
    public bool SlotActive(int n) { return voices[n].Playing; }
    public int SlotsUsed { get { int m = 0; for (int i = 0; i < 8; i++) if (voices[i].Playing) m |= 1 << i; return m; } }
    /// <summary>표본 재생율 (Hz).</summary>
    public double SlotFrequency(int n) { var v = voices[n]; return v.Playing ? SampleRate * v.OutputStep / FRAC_ONE : 0; }
    public int SlotLevel(int n) { return voices[n].Playing ? voices[n].Level : 0; }
    public int SlotMode(int n) { return voices[n].Mode; }
}
