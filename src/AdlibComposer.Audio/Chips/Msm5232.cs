// MSM5232 — MAME sound/msm5232.cpp (Jarek Burczynski, Hiromitsu Shioya; GPL-2.0+), Furnace 판 (modizer libfurnace)에서 옮김.
// Furnace가 더한 "외부 입력" 모드 (제어 bit5)는 MAME에 없어 뺐다.
using System;

namespace AdlibComposer.Audio.Chips;

/// <summary>
/// OKI MSM5232 (8음 톤 발생기, 두 묶음 × 4음, 음마다 2' · 4' · 8' · 16' 네 출력 + 엔벨로프 = 바깥 축전기 충방전).
/// MAME와 같은 셈 (음 주기를 표본 한 칸 동안 적분)을 출력 속도에서 바로 돈다. 출력 = 여덟 발 (2' · 4' · 8' · 16' × 두 묶음)의 합 (MAME 경로 1.0씩) — SOLO · 잡음 출력 핀은 보드들처럼 안 씀.
/// VGM에 없는 칩 — 이 프로그램 안 명령 C9h rr vv 00 (rr = 0~0Dh).
/// </summary>
public sealed class Msm5232 : ISoundChip
{
    private const int STEP_SH = 16, R51 = 1400, R52 = 28750, VMAX = 32768, VMIN = 0;

    private sealed class Voice
    {
        public int mode;
        public int TG_count_period, TG_count;
        public int TG_cnt, TG_out16, TG_out8, TG_out4, TG_out2;
        public int egvol, eg_sect, counter, eg;
        public bool eg_arm;
        public double ar_rate, dr_rate, rr_rate;
        public int pitch;
        public int GF;
    }

    private static readonly ushort[] Rom = BuildRom();
    private static ushort[] BuildRom()
    {
        int[] pc = { 478, 451, 426, 402, 379, 358, 338, 319, 301, 284, 268, 253 };
        var r = new ushort[88];
        r[0] = (ushort)(506 | 7 << 9);
        for (int oct = 0; oct < 7; oct++) for (int k = 0; k < 12; k++) r[1 + oct * 12 + k] = (ushort)(pc[k] | (7 - oct) << 9);
        r[0x55] = (ushort)(253 | 1 << 9); r[0x56] = (ushort)(253 | 1 << 9);
        r[0x57] = (ushort)(13 | 7 << 9);
        return r;
    }

    private readonly Voice[] voi = new Voice[8];
    private readonly bool[] mute = new bool[8];
    private readonly double[] cap = new double[8];
    private readonly uint[] enOut16 = new uint[2], enOut8 = new uint[2], enOut4 = new uint[2], enOut2 = new uint[2];
    private readonly double[] arTbl = new double[8], drTbl = new double[16];
    private readonly int chipClock, rate;
    private int noiseCnt, noiseStep, noiseRng, noiseClocks;
    private int updateStep;
    private int control1, control2;
    private readonly int[] level = new int[8];

    public Msm5232(double clock = 2000000, int rate = 44100, double capacitor = 1e-6)
    {
        chipClock = (int)clock;
        this.rate = rate > 0 ? rate : 44100;
        for (int i = 0; i < 8; i++) { voi[i] = new Voice(); cap[i] = capacitor; }
        InitTables();
        Reset();
    }

    public string Name { get { return "MSM5232"; } }
    public int NativeRate { get { return rate; } }
    public int ChannelCount { get { return 8; } }
    public string ChannelLabel(int c) { return "MSM" + (c + 1); }
    public void SetMute(int c, bool m) { if (c >= 0 && c < 8) mute[c] = m; }
    public void SetPitch(int c, double ratio) { }
    public double ChannelFrequency(int c)
    {
        if (c < 0 || c >= 8 || voi[c].mode != 0 || voi[c].eg_sect < 0 || voi[c].pitch < 0) return 0;
        int pg = Rom[voi[c].pitch & 0x7f];
        // 8' 출력: 칩 클럭 / (계수 × 2^(n)) — 0x21에서 2,119,040Hz일 때 440Hz
        int n = (pg >> 9) & 7;
        return chipClock / (double)((pg & 0x1ff) * (1 << Math.Max(0, n - 1)) * 2);
    }
    public float ChannelLevel(int c) { return c >= 0 && c < 8 ? Math.Min(1f, voi[c].egvol / 2048f) : 0f; }
    public bool ChannelActive(int c) { return c >= 0 && c < 8 && voi[c].mode == 1 && voi[c].egvol > 0; }

    private void InitTables()
    {
        updateStep = (int)((double)(1 << STEP_SH) * rate / chipClock);
        double scale = (double)chipClock / rate;
        noiseStep = (int)((1 << STEP_SH) / 128.0 * scale);
        double clockscale = chipClock / 2119040.0;
        for (int i = 0; i < 8; i++) arTbl[i] = ((1 << i) / clockscale) * R51;
        for (int i = 0; i < 8; i++)
        {
            drTbl[i] = ((1 << i) / clockscale) * R52;
            drTbl[i + 8] = (6.25 * (1 << i) / clockscale) * R52;
        }
    }

    private void InitVoice(int i)
    {
        var v = voi[i];
        v.mode = 0; v.TG_count_period = 0; v.TG_count = 0; v.TG_cnt = 0; v.TG_out16 = v.TG_out8 = v.TG_out4 = v.TG_out2 = 0;
        v.egvol = 0; v.counter = 0; v.GF = 0;
        v.ar_rate = arTbl[0] * cap[i];
        v.dr_rate = drTbl[0] * cap[i];
        v.rr_rate = drTbl[0] * cap[i];
        v.eg_sect = -1;
        v.eg = 0;
        v.eg_arm = false;
        v.pitch = -1;
    }

    public void Reset()
    {
        for (int i = 0; i < 8; i++) InitVoice(i);
        for (int i = 0; i < 8; i++) { Write(0, i, 0x80); Write(0, i, 0x00); }
        noiseCnt = 0; noiseRng = 1; noiseClocks = 0;
        control1 = control2 = 0;
        for (int g = 0; g < 2; g++) enOut16[g] = enOut8[g] = enOut4[g] = enOut2[g] = 0;
    }

    public void Write(int port, int offset, int data)
    {
        data &= 0xff;
        if (offset < 0 || offset > 0x0d) return;
        if (offset < 0x08)
        {
            var v = voi[offset];
            v.GF = (data & 0x80) >> 7;
            if ((data & 0x80) != 0)
            {
                if (data >= 0xd8) { v.mode = 1; v.eg_sect = 0; }
                else
                {
                    if (v.pitch != (data & 0x7f))
                    {
                        v.pitch = data & 0x7f;
                        int pg = Rom[data & 0x7f];
                        v.TG_count_period = (pg & 0x1ff) * updateStep / 2;
                        int n = (pg >> 9) & 7;
                        v.TG_out16 = 1 << n;
                        n = n > 0 ? n - 1 : 0; v.TG_out8 = 1 << n;
                        n = n > 0 ? n - 1 : 0; v.TG_out4 = 1 << n;
                        n = n > 0 ? n - 1 : 0; v.TG_out2 = 1 << n;
                    }
                    v.mode = 0;
                    v.eg_sect = 0;
                }
            }
            else v.eg_sect = !v.eg_arm ? 2 : 1;
            return;
        }
        switch (offset)
        {
            case 0x08: for (int i = 0; i < 4; i++) voi[i].ar_rate = arTbl[data & 7] * cap[i]; break;
            case 0x09: for (int i = 0; i < 4; i++) voi[i + 4].ar_rate = arTbl[data & 7] * cap[i + 4]; break;
            case 0x0a: for (int i = 0; i < 4; i++) voi[i].dr_rate = drTbl[data & 0xf] * cap[i]; break;
            case 0x0b: for (int i = 0; i < 4; i++) voi[i + 4].dr_rate = drTbl[data & 0xf] * cap[i + 4]; break;
            case 0x0c:
            case 0x0d:
                {
                    int g = offset - 0x0c;
                    if (g == 0) control1 = data; else control2 = data;
                    for (int i = 0; i < 4; i++)
                    {
                        var v = voi[g * 4 + i];
                        if ((data & 0x10) != 0 && v.eg_sect == 1) v.eg_sect = 0;
                        v.eg_arm = (data & 0x10) != 0;
                    }
                    enOut16[g] = (data & 1) != 0 ? ~0u : 0;
                    enOut8[g] = (data & 2) != 0 ? ~0u : 0;
                    enOut4[g] = (data & 4) != 0 ? ~0u : 0;
                    enOut2[g] = (data & 8) != 0 ? ~0u : 0;
                    break;
                }
        }
    }

    private void EgAdvance()
    {
        foreach (var v in voi)
        {
            switch (v.eg_sect)
            {
                case 0:
                    if (v.eg < VMAX)
                    {
                        v.counter -= (int)((VMAX - v.eg) / v.ar_rate);
                        if (v.counter <= 0)
                        {
                            int n = -v.counter / rate + 1;
                            v.counter += n * rate;
                            if ((v.eg += n) > VMAX) v.eg = VMAX;
                        }
                    }
                    if (!v.eg_arm && v.eg >= VMAX * 80 / 100) v.eg_sect = 1;
                    v.egvol = v.eg / 16;
                    break;
                case 1:
                case 2:
                    if (v.eg > VMIN)
                    {
                        v.counter -= (int)((v.eg - VMIN) / (v.eg_sect == 1 ? v.dr_rate : v.rr_rate));
                        if (v.counter <= 0)
                        {
                            int n = -v.counter / rate + 1;
                            v.counter += n * rate;
                            if ((v.eg -= n) < VMIN) v.eg = VMIN;
                        }
                    }
                    else v.eg_sect = -1;
                    v.egvol = v.eg / 16;
                    break;
            }
        }
    }

    /// <summary>묶음 하나 (4음)의 네 발 출력 합 (o2 + o4 + o8 + o16, 꺼진 발은 뺌).</summary>
    private int TgGroup(int g)
    {
        int o2 = 0, o4 = 0, o8 = 0, o16 = 0;
        for (int k = 0; k < 4; k++)
        {
            var v = voi[g * 4 + k];
            int out2 = 0, out4 = 0, out8 = 0, out16 = 0;
            if (v.mode == 0)
            {
                int left = 1 << STEP_SH;
                do
                {
                    int nextevent = left;
                    if ((v.TG_cnt & v.TG_out16) != 0) out16 += v.TG_count;
                    if ((v.TG_cnt & v.TG_out8) != 0) out8 += v.TG_count;
                    if ((v.TG_cnt & v.TG_out4) != 0) out4 += v.TG_count;
                    if ((v.TG_cnt & v.TG_out2) != 0) out2 += v.TG_count;
                    v.TG_count -= nextevent;
                    while (v.TG_count <= 0)
                    {
                        if (v.TG_count_period <= 0) { v.TG_count = 1; break; }   // 음이 아직 안 정해짐 (원본은 0 주기로 멈춤)
                        v.TG_count += v.TG_count_period;
                        v.TG_cnt = (v.TG_cnt + 1) & 0xff;
                        if ((v.TG_cnt & v.TG_out16) != 0) out16 += v.TG_count_period;
                        if ((v.TG_cnt & v.TG_out8) != 0) out8 += v.TG_count_period;
                        if ((v.TG_cnt & v.TG_out4) != 0) out4 += v.TG_count_period;
                        if ((v.TG_cnt & v.TG_out2) != 0) out2 += v.TG_count_period;
                        if (v.TG_count > 0) break;
                        v.TG_count += v.TG_count_period;
                        v.TG_cnt = (v.TG_cnt + 1) & 0xff;
                        if ((v.TG_cnt & v.TG_out16) != 0) out16 += v.TG_count_period;
                        if ((v.TG_cnt & v.TG_out8) != 0) out8 += v.TG_count_period;
                        if ((v.TG_cnt & v.TG_out4) != 0) out4 += v.TG_count_period;
                        if ((v.TG_cnt & v.TG_out2) != 0) out2 += v.TG_count_period;
                    }
                    if ((v.TG_cnt & v.TG_out16) != 0) out16 -= v.TG_count;
                    if ((v.TG_cnt & v.TG_out8) != 0) out8 -= v.TG_count;
                    if ((v.TG_cnt & v.TG_out4) != 0) out4 -= v.TG_count;
                    if ((v.TG_cnt & v.TG_out2) != 0) out2 -= v.TG_count;
                    left -= nextevent;
                } while (left > 0);
            }
            else
            {
                if ((noiseClocks & 8) != 0) out16 += 1 << STEP_SH;
                if ((noiseClocks & 4) != 0) out8 += 1 << STEP_SH;
                if ((noiseClocks & 2) != 0) out4 += 1 << STEP_SH;
                if ((noiseClocks & 1) != 0) out2 += 1 << STEP_SH;
            }
            int half = 1 << (STEP_SH - 1);
            int a16 = (int)(((long)(out16 - half) * v.egvol) >> STEP_SH);
            int a8 = (int)(((long)(out8 - half) * v.egvol) >> STEP_SH);
            int a4 = (int)(((long)(out4 - half) * v.egvol) >> STEP_SH);
            int a2 = (int)(((long)(out2 - half) * v.egvol) >> STEP_SH);
            int idx = g * 4 + k;
            if (mute[idx]) { level[idx] = 0; continue; }
            o16 += a16; o8 += a8; o4 += a4; o2 += a2;
            level[idx] = Math.Abs(a16) + Math.Abs(a8);
        }
        o16 = (int)((uint)o16 & enOut16[g]);
        o8 = (int)((uint)o8 & enOut8[g]);
        o4 = (int)((uint)o4 & enOut4[g]);
        o2 = (int)((uint)o2 & enOut2[g]);
        return o2 + o4 + o8 + o16;
    }

    public void Generate(out int left, out int right)
    {
        EgAdvance();
        int s = TgGroup(0) + TgGroup(1);
        int cnt = (noiseCnt += noiseStep) >> STEP_SH;
        noiseCnt &= (1 << STEP_SH) - 1;
        while (cnt > 0)
        {
            int tmp = noiseRng & (1 << 16);
            if ((noiseRng & 1) != 0) noiseRng ^= 0x24000;
            noiseRng >>= 1;
            if ((noiseRng & (1 << 16)) != tmp) noiseClocks++;
            cnt--;
        }
        left = right = s;
    }
}
