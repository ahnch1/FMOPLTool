using System;
using System.Collections.Generic;

namespace AdlibComposer.Formats.Fmp;

/// <summary>
/// PC-98 FM 드라이버 (FMP · PMD 옮긴 것)를 돌리는 OPNA 틀: 레지스터 그림자 · 상태 · 타이머 A/B (98fmplayer opnatimer.c와 같은 셈 —
/// 55,467Hz 표본 단위, 타이머 B = (256 − 값) × 16, A = 1024 − 값)를 흉내 내고, 쓴 레지스터를 VGM (YM2608)으로 모은다.
/// ADPCM 메모리 쓰기 (0x108 되풀이)는 VGM 자료 덩어리 (0x81)로 묶는다.
/// </summary>
public sealed class OpnaHost : IOpnaBus
{
    public const double OpnaClock = 7987200;
    public const int SRate = 55467;
    private const int TimerABits = 10, TimerBShift = 4, TimerBBits = 8 + TimerBShift;

    private readonly VgmWriter w;
    private readonly int[] regs = new int[0x200];
    private int timera, timerb, timerbCnt, status;
    private bool timeraLoad, timeraEnable, timerbLoad, timerbEnable;
    private double vgmFrac;
    private long opnaSamples;

    // ADPCM 메모리 쓰기 모으기
    private readonly byte[] adpcmRam = new byte[1 << 18];
    private int memWriteAt = -1, memFirst = int.MaxValue, memLast = -1;

    public Action Interrupt;
    /// <summary>시험용 글 기록 ("레지스터 값" 줄 · 인터럽트마다 "i") — 98fmplayer 기준 프로그램과 같은 형식.</summary>
    public System.Text.StringBuilder Trace;
    public long WriteCount { get; private set; }
    public double Seconds { get { return opnaSamples / (double)SRate; } }

    public OpnaHost(VgmWriter w) { this.w = w; }

    public int Read(int addr) { return regs[addr & 0x1ff]; }

    public int Status(bool a1)
    {
        int s = status;
        if (!a1) s &= 0x83;
        return s;
    }

    public void Write(int addr, int data)
    {
        addr &= 0x1ff;
        data &= 0xff;
        Trace?.Append(addr.ToString("x")).Append(' ').Append(data.ToString("x")).Append('\n');
        if (addr == 0x108 && (regs[0x100] & 0x60) == 0x60 && memWriteAt >= 0)
        {
            if (memWriteAt < adpcmRam.Length)
            {
                adpcmRam[memWriteAt] = (byte)data;
                memFirst = Math.Min(memFirst, memWriteAt);
                memLast = Math.Max(memLast, memWriteAt);
            }
            memWriteAt++;
            return;
        }
        if (addr == 0x100) FlushAdpcm();
        regs[addr] = data;
        switch (addr)
        {
            case 0x24: timera = (timera & ~0xff) | data; return;
            case 0x25: timera = (timera & 0xff) | ((data & 3) << 8); return;
            case 0x26: timerb = data; timerbCnt = timerb << TimerBShift; return;
            case 0x27:
                timeraLoad = (data & 1) != 0;
                timeraEnable = (data & 4) != 0;
                timerbLoad = (data & 2) != 0;
                timerbEnable = (data & 8) != 0;
                if ((data & 0x10) != 0) status &= ~1;
                if ((data & 0x20) != 0) status &= ~2;
                break;
        }
        if ((addr == 0x100 && (data & 0x60) == 0x60) || ((addr == 0x102 || addr == 0x103) && (regs[0x100] & 0x60) == 0x60 && memLast < 0))
        {
            int unit = (regs[0x101] & 2) != 0 ? 32 : 4;
            memWriteAt = (regs[0x102] | regs[0x103] << 8) * unit;
        }
        WriteCount++;
        if (addr < 0x100) w.Write(0x56, addr, data);
        else w.Write(0x57, addr & 0xff, data);
    }

    private void FlushAdpcm()
    {
        if (memLast < 0) { memWriteAt = -1; return; }
        int len = memLast - memFirst + 1;
        var blk = new byte[7 + 8 + len];
        blk[0] = 0x67; blk[1] = 0x66; blk[2] = 0x81;
        BitConverter.GetBytes(len + 8).CopyTo(blk, 3);
        BitConverter.GetBytes(adpcmRam.Length).CopyTo(blk, 7);
        BitConverter.GetBytes(memFirst).CopyTo(blk, 11);
        Array.Copy(adpcmRam, memFirst, blk, 15, len);
        w.Write(blk);
        memFirst = int.MaxValue; memLast = -1; memWriteAt = -1;
    }

    /// <summary>OPNA 표본 n개만큼 시간을 보내며 타이머를 돌린다 (넘치면 Interrupt).</summary>
    public void Advance(int samples)
    {
        while (samples > 0)
        {
            int gen = samples;
            if (timerbEnable && timerbLoad) gen = Math.Min(gen, (1 << TimerBBits) - timerbCnt);
            if (timeraEnable && timeraLoad) gen = Math.Min(gen, (1 << TimerABits) - timera);
            if (gen <= 0) gen = 1;
            Wait(gen);
            samples -= gen;
            if (timeraLoad)
            {
                timera = (timera + gen) & ((1 << TimerABits) - 1);
                if (timera == 0 && timeraEnable && (status & 1) == 0) { status |= 1; Trace?.Append("i\n"); Interrupt?.Invoke(); }
            }
            if (timerbLoad)
            {
                timerbCnt = (timerbCnt + gen) & ((1 << TimerBBits) - 1);
                if (timerbCnt == 0 && timerbEnable && (status & 2) == 0) { status |= 2; Trace?.Append("i\n"); Interrupt?.Invoke(); }
            }
        }
    }

    private void Wait(int opnaSamplesN)
    {
        opnaSamples += opnaSamplesN;
        vgmFrac += opnaSamplesN * 44100.0 / SRate;
        long n = (long)vgmFrac;
        if (n > 0) { w.Wait(n); vgmFrac -= n; }
    }
}
