// YMF278B (OPL4) 묶음 — 포트 · 상태 · 타이머 · 섞기는 ymfm src/ymfm_opl.cpp ymf278b (license BSD-3-Clause, copyright-holders: Aaron Giles)를 따름.
// FM = 이 저장소의 Opl3Emulator, PCM = Ymf278bPcm (ymfm_pcm.cpp를 옮김).
using System;

namespace AdlibComposer.Audio.Chips;

/// <summary>
/// 야마하 YMF278B: 포트 0 = FM 주소 (뱅크 0), 1 · 3 = FM 데이터, 2 = FM 주소 (뱅크 1), 4 = PCM 주소, 5 = PCM 데이터. 읽기 0 = 상태 (bit7 IRQ · bit6 T1 · bit5 T2, NEW2면 bit0 BUSY · bit1 LD = 늘 0), 5 = PCM 데이터.
/// FM 표본율 = 클럭 / 684 (33.8688MHz → 49,516Hz), PCM = 클럭 / 768 (44,100Hz). 타이머 1 = 4 × (256 − T1) FM 표본, 타이머 2 = 16 × (256 − T2).
/// 섞기 (DO2) = (FM × fm_mix + PCM × pcm_mix) / 2048 (F8h · F9h 감쇠 표), DO1 = 출력 채널 비트가 선 PCM.
/// </summary>
public sealed class Ymf278b
{
    private static readonly int[] MixScale = { 0x7FA, 0x5A4, 0x3FD, 0x2D2, 0x1FE, 0x169, 0xFF, 0 };

    public readonly double Clock;
    public readonly Opl3Emulator Fm = new Opl3Emulator();
    public readonly Ymf278bPcm Pcm;
    public double FmRate { get { return Clock / 684.0; } }
    public double PcmRate { get { return Clock / 768.0; } }

    private int address;
    private readonly byte[] fmReg = new byte[0x200];
    private int t1Count, t2Count, status;
    private bool new2, t1On, t2On;
    public long FmWrites, PcmWrites;

    public Ymf278b(double clock)
    {
        Clock = clock;
        Pcm = new Ymf278bPcm(clock);
    }

    public int FmReg(int r) { return fmReg[r & 0x1FF]; }

    /// <summary>IRQ 선 (상태 bit7).</summary>
    public bool Irq { get { return (status & 0x80) != 0; } }

    public byte Read(int offset)
    {
        switch (offset & 7)
        {
            case 0: return (byte)status;
            case 5: if ((address & 0x200) == 0) return 0; { byte v = Pcm.Read(address & 0xFF); if ((address & 0xFF) == 2) v |= 0x20; return v; }
        }
        return 0xFF;
    }

    public void Write(int offset, int data)
    {
        data &= 0xFF;
        switch (offset & 7)
        {
            case 0: address = data; break;
            case 2: address = 0x100 | data; break;
            case 4: address = 0x200 | data; break;
            case 1: case 3: if ((address & 0x200) == 0) WriteFm(address & 0x1FF, data); break;
            case 5: if (new2 && (address & 0x200) != 0) { PcmWrites++; Pcm.Write(address & 0xFF, data); } break;
        }
    }

    private void WriteFm(int r, int v)
    {
        FmWrites++;
        fmReg[r] = (byte)v;
        if (r == 0x105) new2 = (v & 2) != 0;
        if (r == 0x04)
        {
            // ymfm engine_mode_write: bit7 = 깃발만 모두 지움 (타이머는 그대로), 아니면 bit6 · bit5 = 깃발 지움, bit0 · bit1 = 타이머 켬 / 끔
            if ((v & 0x80) != 0) status = 0;
            else
            {
                if ((v & 0x40) != 0) status &= ~0x40;
                if ((v & 0x20) != 0) status &= ~0x20;
                bool on1 = (v & 1) != 0, on2 = (v & 2) != 0;
                if (on1 && !t1On) t1Count = 4 * (256 - fmReg[0x02]);
                if (on2 && !t2On) t2Count = 16 * (256 - fmReg[0x03]);
                t1On = on1; t2On = on2;
            }
            UpdateIrq();
            return;
        }
        if (r == 0x02 || r == 0x03) return;
        Fm.Write(r, v);
    }

    private void UpdateIrq()
    {
        int flags = status & 0x60 & ~(fmReg[0x04] & 0x78);
        status = (status & 0x7F) | (flags != 0 ? 0x80 : 0);
    }

    /// <summary>FM 표본 하나 (타이머도 걸음). 출력 16비트 자리.</summary>
    public void StepFm(out int left, out int right)
    {
        if (t1On && --t1Count <= 0) { t1Count = 4 * (256 - fmReg[0x02]); status |= 0x40; UpdateIrq(); }
        if (t2On && --t2Count <= 0) { t2Count = 16 * (256 - fmReg[0x03]); status |= 0x20; UpdateIrq(); }
        Fm.GenerateStereo(out left, out right);
    }

    /// <summary>FM (FM 표본율로 보간된 값)과 PCM 표본 하나를 섞음 (PCM 표본율).</summary>
    public void Mix(double fmL, double fmR, out double left, out double right)
    {
        Pcm.Step(out int pl, out int pr, out int pl2, out int pr2);
        left = (fmL * MixScale[Pcm.MixFmL] + pl * MixScale[Pcm.MixPcmL]) / 2048.0 + pl2;
        right = (fmR * MixScale[Pcm.MixFmR] + pr * MixScale[Pcm.MixPcmR]) / 2048.0 + pr2;
    }
}
