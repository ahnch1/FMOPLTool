// AHX · HVL (아미가 AHX · HivelyTracker 신스 곡): HivelyTracker 재생기 hvl_replay.cpp (Xeron/IRIS · Pete Gordon, BSD 3조항 — modizer libs/AHX, 1.6)를 옮김.
// 셈은 원본 그대로 (int8 · int16 · uint16 · int32 · uint32 자리 넘침 포함, 주기 → 주파수는 float, 걸음은 double).
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using AdlibComposer.Audio.Chips;
using AdlibComposer.Formats;

namespace AdlibComposer.Audio;

/// <summary>
/// AHX (THX 머리, 4채널) · HVL (HVL 머리, 4~16채널) 곡: 파형 (세모 · 톱니 · 사각 · 잡음, 필터 31단계씩) + 악기 표 (PList) + ADSR로 소리를 직접 만든다.
/// 재생 = 스스로 도는 칩 (<see cref="Chip"/>, 44,100Hz): 원본 hvl_DecodeFrame처럼 50Hz × 속도 배수마다 hvl_play_irq, 그 사이 (44,100 ÷ 50 ÷ 배수 표본)를 섞기.
/// 곡 = 주 곡 + 부곡 (머리의 부곡 수). 길이 = 원본 hvl_GetPlayTime (곡 끝 표시까지의 irq), 되도는 곡은 이어서 3초 줄임. AHX 스테레오 = modizer와 같은 1 (25%).
/// </summary>
public static class Hvl
{
    public static readonly string[] Extensions = { ".ahx", ".hvl", ".thx" };
    public const int Rate = 44100, AhxStereo = 1;
    public const double FadeSeconds = 3, MaxSeconds = 1800;

    // ------------------------------------------------------------ 파형 (원본 hvl_InitReplayer)

    private const int WhiteNoiseLen = 0x280 * 3;
    private const int FilterSet = 0xfc + 0xfc + 0x80 * 0x1f + 0x80 + 3 * 0x280;
    private const int WoLowpasses = 0;
    private const int WoTriangle04 = WoLowpasses + FilterSet * 31;
    private const int WoTriangle08 = WoTriangle04 + 0x04, WoTriangle10 = WoTriangle08 + 0x08, WoTriangle20 = WoTriangle10 + 0x10, WoTriangle40 = WoTriangle20 + 0x20, WoTriangle80 = WoTriangle40 + 0x40;
    private const int WoSawtooth04 = WoTriangle80 + 0x80;
    private const int WoSawtooth08 = WoSawtooth04 + 0x04, WoSawtooth10 = WoSawtooth08 + 0x08, WoSawtooth20 = WoSawtooth10 + 0x10, WoSawtooth40 = WoSawtooth20 + 0x20, WoSawtooth80 = WoSawtooth40 + 0x40;
    private const int WoSquares = WoSawtooth80 + 0x80;
    private const int WoWhiteNoise = WoSquares + 0x80 * 0x20;
    private const int WoHighpasses = WoWhiteNoise + WhiteNoiseLen;
    private const int WavesSize = WoHighpasses + FilterSet * 31;

    private static readonly uint[] PanLeft = new uint[256], PanRight = new uint[256];   // MakeWaves가 채움 (먼저 만들어야 함)
    private static readonly sbyte[] Waves = MakeWaves();
    private static readonly int[] StereoPanLeft = { 128, 96, 64, 32, 0 }, StereoPanRight = { 128, 160, 193, 225, 255 };
    private static readonly short[] VibTab =
    {
        0, 24, 49, 74, 97, 120, 141, 161, 180, 197, 212, 224, 235, 244, 250, 253, 255, 253, 250, 244, 235, 224, 212, 197, 180, 161, 141, 120, 97, 74, 49, 24,
        0, -24, -49, -74, -97, -120, -141, -161, -180, -197, -212, -224, -235, -244, -250, -253, -255, -253, -250, -244, -235, -224, -212, -197, -180, -161, -141, -120, -97, -74, -49, -24,
    };
    private static readonly ushort[] PeriodTab =
    {
        0x0000, 0x0D60, 0x0CA0, 0x0BE8, 0x0B40, 0x0A98, 0x0A00, 0x0970, 0x08E8, 0x0868, 0x07F0, 0x0780, 0x0714, 0x06B0, 0x0650, 0x05F4,
        0x05A0, 0x054C, 0x0500, 0x04B8, 0x0474, 0x0434, 0x03F8, 0x03C0, 0x038A, 0x0358, 0x0328, 0x02FA, 0x02D0, 0x02A6, 0x0280, 0x025C,
        0x023A, 0x021A, 0x01FC, 0x01E0, 0x01C5, 0x01AC, 0x0194, 0x017D, 0x0168, 0x0153, 0x0140, 0x012E, 0x011D, 0x010D, 0x00FE, 0x00F0,
        0x00E2, 0x00D6, 0x00CA, 0x00BE, 0x00B4, 0x00AA, 0x00A0, 0x0097, 0x008F, 0x0087, 0x007F, 0x0078, 0x0071,
    };
    private static readonly int[] Offsets = { 0x00, 0x04, 0x04 + 0x08, 0x04 + 0x08 + 0x10, 0x04 + 0x08 + 0x10 + 0x20, 0x04 + 0x08 + 0x10 + 0x20 + 0x40 };

    private static sbyte[] MakeWaves()
    {
        // 패닝 표 (원본: 시작값은 float 셈, 더하는 값은 double 셈)
        double aa = (float)((3.14159265f * 2.0f) / 4.0f), ab = 0;
        for (int i = 0; i < 256; i++)
        {
            PanLeft[i] = (uint)(Math.Sin(aa) * 255.0f);
            PanRight[i] = (uint)(Math.Sin(ab) * 255.0f);
            aa += (3.14159265 * 2.0f / 4.0f) / 256.0f;
            ab += (3.14159265 * 2.0f / 4.0f) / 256.0f;
        }
        PanLeft[255] = 0;
        PanRight[0] = 0;

        var w = new sbyte[WavesSize];
        int[] saw = { WoSawtooth04, WoSawtooth08, WoSawtooth10, WoSawtooth20, WoSawtooth40, WoSawtooth80 };
        int[] tri = { WoTriangle04, WoTriangle08, WoTriangle10, WoTriangle20, WoTriangle40, WoTriangle80 };
        for (int k = 0; k < 6; k++) Sawtooth(w, saw[k], 4 << k);
        for (int k = 0; k < 6; k++) Triangle(w, tri[k], 4 << k);
        Square(w, WoSquares);
        WhiteNoise(w, WoWhiteNoise, WhiteNoiseLen);
        FilterWaves(w, WoTriangle04, WoLowpasses, WoHighpasses);
        return w;
    }

    private static void Sawtooth(sbyte[] b, int at, int len)
    {
        int add = 256 / (len - 1), val = -128;
        for (int i = 0; i < len; i++, val += add) b[at++] = unchecked((sbyte)val);
    }

    private static void Triangle(sbyte[] b, int at, int len)
    {
        int d2 = len, d5 = len >> 2, d1 = 128 / d5, d4 = -(d2 >> 1), val = 0;
        for (int i = 0; i < d5; i++) { b[at++] = unchecked((sbyte)val); val += d1; }
        b[at++] = 0x7f;
        if (d5 != 1)
        {
            val = 128;
            for (int i = 0; i < d5 - 1; i++) { val -= d1; b[at++] = unchecked((sbyte)val); }
        }
        int b2 = at + d4;
        for (int i = 0; i < d5 * 2; i++)
        {
            sbyte c = b[b2++];
            c = c == 0x7f ? unchecked((sbyte)0x80) : unchecked((sbyte)-c);
            b[at++] = c;
        }
    }

    private static void Square(sbyte[] b, int at)
    {
        for (int i = 1; i <= 0x20; i++)
        {
            for (int j = 0; j < (0x40 - i) * 2; j++) b[at++] = unchecked((sbyte)0x80);
            for (int j = 0; j < i * 2; j++) b[at++] = 0x7f;
        }
    }

    private static double Clip(double x) { return x > 127.0f ? 127.0f : x < -128.0f ? -128.0f : x; }

    private static void FilterWaves(sbyte[] w, int src, int low, int high)
    {
        int[] lentab = { 3, 7, 0xf, 0x1f, 0x3f, 0x7f, 3, 7, 0xf, 0x1f, 0x3f, 0x7f,
            0x7f, 0x7f, 0x7f, 0x7f, 0x7f, 0x7f, 0x7f, 0x7f, 0x7f, 0x7f, 0x7f, 0x7f, 0x7f, 0x7f, 0x7f, 0x7f, 0x7f, 0x7f, 0x7f, 0x7f,
            0x7f, 0x7f, 0x7f, 0x7f, 0x7f, 0x7f, 0x7f, 0x7f, 0x7f, 0x7f, 0x7f, 0x7f, (0x280 * 3) - 1 };
        double freq = 8.0f;
        for (int temp = 0; temp < 31; temp++, freq += 3.0f)
        {
            int a0 = src;
            for (int wv = 0; wv < 6 + 6 + 0x20 + 1; wv++)
            {
                // mid += high × fre · low += mid × fre는 FMA (modizer = clang ARM64 · 기준 프로그램 = zig 네이티브 모두 하나로 묶어 셈; 안 묶으면 필터 표 몇 값이 1 다름)
                double mid = 0, lo = 0, hi, fre = freq * 1.25f / 100.0f;
                for (int i = 0; i <= lentab[wv]; i++)
                {
                    hi = Clip(w[a0 + i] - mid - lo);
                    mid = Clip(Math.FusedMultiplyAdd(hi, fre, mid));
                    lo = Clip(Math.FusedMultiplyAdd(mid, fre, lo));
                }
                for (int i = 0; i <= lentab[wv]; i++)
                {
                    hi = Clip(w[a0 + i] - mid - lo);
                    mid = Clip(Math.FusedMultiplyAdd(hi, fre, mid));
                    lo = Clip(Math.FusedMultiplyAdd(mid, fre, lo));
                    w[low++] = (sbyte)(int)lo;
                    w[high++] = (sbyte)(int)hi;
                }
                a0 += lentab[wv] + 1;
            }
        }
    }

    private static void WhiteNoise(sbyte[] b, int at, int len)
    {
        uint ays = 0x41595321;
        do
        {
            sbyte s = unchecked((sbyte)ays);
            if ((ays & 0x100) != 0)
            {
                s = unchecked((sbyte)0x80);
                if ((int)(ays & 0xffff) >= 0) s = 0x7f;
            }
            b[at++] = s;
            len--;
            ays = (ays >> 5) | (ays << 27);
            ays = (ays & 0xffffff00) | ((ays & 0xff) ^ 0x9a);
            ushort bx = (ushort)ays;
            ays = (ays << 2) | (ays >> 30);
            ushort ax = (ushort)ays;
            bx = (ushort)(bx + ax);
            ax ^= bx;
            ays = (ays & 0xffff0000) | ax;
            ays = (ays >> 3) | (ays << 29);
        } while (len != 0);
    }

    // ------------------------------------------------------------ 곡 (원본 hvl_tune · 읽기)

    public sealed class Envelope { public short AFrames, AVolume, DFrames, DVolume, SFrames, RFrames, RVolume; }

    public sealed class PlsEntry { public byte Note, Waveform; public short Fixed; public readonly sbyte[] Fx = new sbyte[2], FxParam = new sbyte[2]; }

    public sealed class Instrument
    {
        public string Name = "";
        public byte Volume, WaveLength, FilterLowerLimit, FilterUpperLimit, FilterSpeed, SquareLowerLimit, SquareUpperLimit, SquareSpeed;
        public byte VibratoDelay, VibratoSpeed, VibratoDepth, HardCutRelease, HardCutReleaseFrames;
        public readonly Envelope Env = new Envelope();
        public short PlsSpeed, PlsLength;
        public PlsEntry[] Entries = new PlsEntry[0];
    }

    public struct Step { public byte Note, Instrument, Fx, FxParam, FxB, FxBParam; }

    public sealed class Tune
    {
        public string Name = "";
        public bool IsHvl;
        public int Channels, PositionNr, Restart, SpeedMultiplier, TrackLength, TrackNr, InstrumentNr, SubsongNr, Version, DefStereo, MixGain;
        public int[] Subsongs;
        public byte[,] PosTrack;
        public sbyte[,] PosTranspose;
        public readonly Step[,] Tracks = new Step[256, 64];
        public Instrument[] Instruments;
        public int DefPanLeft, DefPanRight;
    }

    /// <summary>원본 hvl_LoadTune (+ hvl_load_ahx). 맞지 않으면 null.</summary>
    public static Tune Parse(byte[] buf, int ahxStereo = AhxStereo)
    {
        if (buf == null || buf.Length < 16) return null;
        if (buf[0] == 'T' && buf[1] == 'H' && buf[2] == 'X' && buf[3] < 3) return ParseAhx(buf, ahxStereo);
        if (buf[0] != 'H' || buf[1] != 'V' || buf[2] != 'L' || buf[3] > 1) return null;
        return ParseHvl(buf);
    }

    private static string CStr(byte[] b, int at, out int next)
    {
        int e = at;
        while (e < b.Length && b[e] != 0) e++;
        next = e + 1;
        if (at >= b.Length) return "";
        int n = Math.Min(e - at, 128);
        return Encoding.Latin1.GetString(b, at, n);
    }

    private static Tune ParseAhx(byte[] buf, int defstereo)
    {
        int[] defgain = { 71, 72, 76, 85, 100 };
        int B(int i) { return i >= 0 && i < buf.Length ? buf[i] : 0; }
        int posn = ((buf[6] & 0x0f) << 8) | buf[7], insn = buf[12], ssn = buf[13], trkl = buf[10], trkn = buf[11];
        var ht = new Tune { IsHvl = false, Channels = 4, PositionNr = posn, Restart = (buf[8] << 8) | buf[9], SpeedMultiplier = ((buf[6] >> 5) & 3) + 1,
            TrackLength = trkl, TrackNr = trkn, InstrumentNr = insn, SubsongNr = ssn, DefStereo = defstereo, Version = 0 };
        if (defstereo < 0 || defstereo > 4) return null;
        ht.DefPanLeft = StereoPanLeft[defstereo]; ht.DefPanRight = StereoPanRight[defstereo];
        ht.MixGain = defgain[defstereo] * 256 / 100;
        if (posn == 0 || posn > 1000 || trkl > 64 || insn > 64) return null;
        if (ht.Restart >= posn) ht.Restart = posn - 1;
        int nameAt = (buf[4] << 8) | buf[5];
        ht.Name = CStr(buf, nameAt, out int nptr);
        int p = 14;
        ht.Subsongs = new int[ssn];
        for (int i = 0; i < ssn; i++) { ht.Subsongs[i] = (B(p) << 8) | B(p + 1); if (ht.Subsongs[i] >= posn) ht.Subsongs[i] = 0; p += 2; }
        ht.PosTrack = new byte[posn, 16]; ht.PosTranspose = new sbyte[posn, 16];
        for (int i = 0; i < posn; i++)
            for (int j = 0; j < 4; j++) { ht.PosTrack[i, j] = (byte)B(p++); ht.PosTranspose[i, j] = unchecked((sbyte)B(p++)); }
        for (int i = 0; i <= trkn; i++)
        {
            if ((buf[6] & 0x80) == 0x80 && i == 0) continue;
            for (int j = 0; j < trkl; j++)
            {
                ht.Tracks[i, j] = new Step { Note = (byte)((B(p) >> 2) & 0x3f), Instrument = (byte)(((B(p) & 0x3) << 4) | (B(p + 1) >> 4)), Fx = (byte)(B(p + 1) & 0xf), FxParam = (byte)B(p + 2) };
                p += 3;
            }
        }
        ht.Instruments = new Instrument[insn + 1];
        ht.Instruments[0] = new Instrument();
        for (int i = 1; i <= insn; i++)
        {
            var ins = new Instrument();
            if (nptr < buf.Length) ins.Name = CStr(buf, nptr, out nptr);
            ReadInstrumentCommon(ins, B, p);
            p += 22;
            ins.Entries = new PlsEntry[ins.PlsLength];
            for (int j = 0; j < ins.PlsLength; j++)
            {
                int k = (B(p) >> 5) & 7; if (k == 6) k = 12; if (k == 7) k = 15;
                int l = (B(p) >> 2) & 7; if (l == 6) l = 12; if (l == 7) l = 15;
                var e = new PlsEntry();
                e.Fx[1] = (sbyte)k; e.Fx[0] = (sbyte)l;
                e.Waveform = (byte)(((B(p) << 1) & 6) | (B(p + 1) >> 7));
                e.Fixed = (short)((B(p + 1) >> 6) & 1);
                e.Note = (byte)(B(p + 1) & 0x3f);
                e.FxParam[0] = unchecked((sbyte)B(p + 2));
                e.FxParam[1] = unchecked((sbyte)B(p + 3));
                // 1.6: 판 0 (필터 전) 곡은 "필터 켜기/끄기"를 지움 (AHX와 같게)
                if (buf[3] == 0 && l == 4 && (B(p + 2) & 0xf0) != 0) e.FxParam[0] = (sbyte)(e.FxParam[0] & 0x0f);
                if (buf[3] == 0 && k == 4 && (B(p + 3) & 0xf0) != 0) e.FxParam[0] = (sbyte)(e.FxParam[0] & 0x0f);
                ins.Entries[j] = e;
                p += 4;
            }
            ht.Instruments[i] = ins;
        }
        return ht;
    }

    private static void ReadInstrumentCommon(Instrument ins, Func<int, int> B, int p)
    {
        ins.Volume = (byte)B(p);
        ins.FilterSpeed = (byte)(((B(p + 1) >> 3) & 0x1f) | ((B(p + 12) >> 2) & 0x20));
        ins.WaveLength = (byte)(B(p + 1) & 0x07);
        ins.Env.AFrames = (short)B(p + 2); ins.Env.AVolume = (short)B(p + 3);
        ins.Env.DFrames = (short)B(p + 4); ins.Env.DVolume = (short)B(p + 5);
        ins.Env.SFrames = (short)B(p + 6);
        ins.Env.RFrames = (short)B(p + 7); ins.Env.RVolume = (short)B(p + 8);
        ins.FilterLowerLimit = (byte)(B(p + 12) & 0x7f);
        ins.VibratoDelay = (byte)B(p + 13);
        ins.HardCutReleaseFrames = (byte)((B(p + 14) >> 4) & 0x07);
        ins.HardCutRelease = (byte)((B(p + 14) & 0x80) != 0 ? 1 : 0);
        ins.VibratoDepth = (byte)(B(p + 14) & 0x0f);
        ins.VibratoSpeed = (byte)B(p + 15);
        ins.SquareLowerLimit = (byte)B(p + 16);
        ins.SquareUpperLimit = (byte)B(p + 17);
        ins.SquareSpeed = (byte)B(p + 18);
        ins.FilterUpperLimit = (byte)(B(p + 19) & 0x3f);
        ins.PlsSpeed = (short)B(p + 20);
        ins.PlsLength = (short)B(p + 21);
    }

    private static Tune ParseHvl(byte[] buf)
    {
        int B(int i) { return i >= 0 && i < buf.Length ? buf[i] : 0; }
        int posn = ((buf[6] & 0x0f) << 8) | buf[7], insn = buf[12], ssn = buf[13], chnn = (buf[8] >> 2) + 4;
        var ht = new Tune { IsHvl = true, Version = buf[3], PositionNr = posn, Channels = chnn, Restart = ((buf[8] & 3) << 8) | buf[9],
            SpeedMultiplier = ((buf[6] >> 5) & 3) + 1, TrackLength = buf[10], TrackNr = buf[11], InstrumentNr = insn, SubsongNr = ssn,
            MixGain = (buf[14] << 8) / 100, DefStereo = buf[15] };
        if (chnn > 16 || ht.DefStereo > 4) return null;
        ht.DefPanLeft = StereoPanLeft[ht.DefStereo]; ht.DefPanRight = StereoPanRight[ht.DefStereo];
        if (posn == 0 || posn > 1000 || ht.TrackLength > 64 || insn > 64) return null;
        if (ht.Restart >= posn) ht.Restart = posn - 1;
        int nameAt = (buf[4] << 8) | buf[5];
        ht.Name = CStr(buf, nameAt, out int nptr);
        int p = 16;
        ht.Subsongs = new int[ssn];
        for (int i = 0; i < ssn; i++) { ht.Subsongs[i] = (B(p) << 8) | B(p + 1); if (ht.Subsongs[i] >= posn) ht.Subsongs[i] = 0; p += 2; }   // 원본은 검사 없음 (범위 밖이면 정의 안 됨)
        ht.PosTrack = new byte[posn, 16]; ht.PosTranspose = new sbyte[posn, 16];
        for (int i = 0; i < posn; i++)
            for (int j = 0; j < chnn; j++) { ht.PosTrack[i, j] = (byte)B(p++); ht.PosTranspose[i, j] = unchecked((sbyte)B(p++)); }
        for (int i = 0; i <= ht.TrackNr; i++)
        {
            if ((buf[6] & 0x80) == 0x80 && i == 0) continue;
            for (int j = 0; j < ht.TrackLength; j++)
            {
                if (B(p) == 0x3f) { p++; continue; }
                ht.Tracks[i, j] = new Step { Note = (byte)B(p), Instrument = (byte)B(p + 1), Fx = (byte)(B(p + 2) >> 4), FxParam = (byte)B(p + 3), FxB = (byte)(B(p + 2) & 0xf), FxBParam = (byte)B(p + 4) };
                p += 5;
            }
        }
        ht.Instruments = new Instrument[insn + 1];
        ht.Instruments[0] = new Instrument();
        for (int i = 1; i <= insn; i++)
        {
            var ins = new Instrument();
            if (nptr < buf.Length) ins.Name = CStr(buf, nptr, out nptr);
            ReadInstrumentCommon(ins, B, p);
            p += 22;
            ins.Entries = new PlsEntry[ins.PlsLength];
            for (int j = 0; j < ins.PlsLength; j++)
            {
                var e = new PlsEntry();
                e.Fx[0] = (sbyte)(B(p) & 0xf);
                e.Fx[1] = (sbyte)((B(p + 1) >> 3) & 0xf);
                e.Waveform = (byte)(B(p + 1) & 7);
                e.Fixed = (short)((B(p + 2) >> 6) & 1);
                e.Note = (byte)(B(p + 2) & 0x3f);
                e.FxParam[0] = unchecked((sbyte)B(p + 3));
                e.FxParam[1] = unchecked((sbyte)B(p + 4));
                ins.Entries[j] = e;
                p += 5;
            }
            ht.Instruments[i] = ins;
        }
        return ht;
    }

    // ------------------------------------------------------------ 재생기 (원본 hvl_voice · play_irq · mixchunk)

    /// <summary>원본 int8 포인터: 배열 + 자리.</summary>
    private struct Ptr
    {
        public sbyte[] A; public int O;
        public Ptr(sbyte[] a, int o) { A = a; O = o; }
        public bool Null { get { return A == null; } }
    }

    private sealed class Voice
    {
        public short Track, NextTrack, Transpose, NextTranspose, OverrideTranspose;
        public int ADSRVolume;
        public readonly Envelope ADSR = new Envelope();
        public Instrument Instrument;
        public uint SamplePos, Delta;
        public ushort InstrPeriod, TrackPeriod, VibratoPeriod, WaveLength;
        public short NoteMaxVolume;
        public ushort PerfSubVolume;
        public byte NewWaveform, Waveform, PlantPeriod, VoiceVolume, PlantSquare, IgnoreSquare, FixedNote;
        public short VolumeSlideUp, VolumeSlideDown, HardCut;
        public byte HardCutRelease;
        public short HardCutReleaseF;
        public byte PeriodSlideOn;
        public short PeriodSlideSpeed, PeriodSlidePeriod, PeriodSlideLimit, PeriodSlideWithLimit, PeriodPerfSlideSpeed, PeriodPerfSlidePeriod;
        public byte PeriodPerfSlideOn;
        public short VibratoDelay, VibratoSpeed, VibratoCurrent, VibratoDepth;
        public short SquareOn, SquareInit, SquareWait, SquareLowerLimit, SquareUpperLimit, SquarePos, SquareSign, SquareSlidingIn, SquareReverse;
        public byte FilterOn, FilterInit;
        public short FilterWait, FilterSpeed, FilterUpperLimit, FilterLowerLimit, FilterPos, FilterSign, FilterSlidingIn, IgnoreFilter;
        public short PerfCurrent, PerfSpeed, PerfWait;
        public bool PerfList;
        public Ptr AudioSource;
        public byte NoteDelayOn, NoteCutOn;
        public short NoteDelayWait, NoteCutWait, AudioPeriod, AudioVolume;
        public int WNRandom;
        public sbyte[] MixSource;
        public readonly sbyte[] SquareTempBuffer = new sbyte[0x80];
        public readonly sbyte[] VoiceBuffer = new sbyte[0x282 * 4];
        public byte VoiceNum, TrackMasterVolume, TrackOn;
        public short VoicePeriod;
        public uint Pan, SetPan, PanMultLeft, PanMultRight;
        public uint RingSamplePos, RingDelta;
        public sbyte[] RingMixSource;
        public byte RingPlantPeriod;
#pragma warning disable CS0649   // hvl_replay.cpp 구조체 그대로 (원본도 이 칸은 쓰지 않음)
        public short RingInstrPeriod, RingBasePeriod, RingAudioPeriod;
#pragma warning restore CS0649
        public Ptr RingAudioSource;
        public byte RingNewWaveform, RingWaveform, RingFixedPeriod;
        public readonly sbyte[] RingVoiceBuffer = new sbyte[0x282 * 4];
        public bool Muted;
    }

    /// <summary>원본 hvl_tune의 재생 부분.</summary>
    public sealed class Player
    {
        public readonly Tune T;
        private readonly Voice[] v = new Voice[16];
        public int SongNum, PosJump, PlayingTime, Tempo, PosNr, StepWaitFrames, NoteNr, PosJumpNote;
        public bool GetNewPosition, PatternBreak, SongEndReached;
        private int left;   // 이 irq 뒤 남은 표본

        public Player(Tune t, int song)
        {
            T = t;
            for (int i = 0; i < 16; i++) v[i] = new Voice();
            InitSubsong(song);
        }

        public int Channels { get { return T.Channels; } }
        public int SamplesPerIrq { get { return Rate / 50 / T.SpeedMultiplier; } }

        public bool InitSubsong(int nr)
        {
            if (nr > T.SubsongNr) return false;
            SongNum = nr;
            PosNr = nr != 0 ? T.Subsongs[nr - 1] : 0;
            PosJump = 0; PatternBreak = false; NoteNr = 0; PosJumpNote = 0; Tempo = 6; StepWaitFrames = 0; GetNewPosition = true; SongEndReached = false; PlayingTime = 0;
            for (int i = 0; i < 16; i += 4)
            {
                SetDefPan(v[i], T.DefPanLeft); SetDefPan(v[i + 1], T.DefPanRight); SetDefPan(v[i + 2], T.DefPanRight); SetDefPan(v[i + 3], T.DefPanLeft);
            }
            for (int i = 0; i < 16; i++)
            {
                var o = v[i];
                bool muted = o.Muted;
                uint pan = o.Pan, set = o.SetPan, pl = o.PanMultLeft, pr = o.PanMultRight;
                var n = new Voice { Pan = pan, SetPan = set, PanMultLeft = pl, PanMultRight = pr, Muted = muted };
                n.Delta = 1; n.OverrideTranspose = 1000;
                n.WNRandom = 0x280; n.VoiceNum = (byte)i; n.TrackMasterVolume = 0x40; n.TrackOn = 1; n.MixSource = n.VoiceBuffer;
                v[i] = n;
            }
            left = 0;
            return true;
        }

        private static void SetDefPan(Voice x, int p) { x.Pan = (uint)p; x.SetPan = (uint)p; x.PanMultLeft = PanLeft[p]; x.PanMultRight = PanRight[p]; }

        private ref Step StepAt(int track, int note) { return ref T.Tracks[track & 0xff, note & 63]; }

        private void StepFx1(Voice voice, int fx, int p)
        {
            switch (fx)
            {
                case 0x0:
                    if ((p & 0x0f) > 0 && (p & 0x0f) <= 9) PosJump = p & 0xf;
                    break;
                case 0x5: case 0xa:
                    voice.VolumeSlideDown = (short)(p & 0x0f);
                    voice.VolumeSlideUp = (short)(p >> 4);
                    break;
                case 0x7:
                    if (p > 127) p -= 256;
                    voice.Pan = (uint)(p + 128); voice.SetPan = (uint)(p + 128);
                    voice.PanMultLeft = PanLeft[voice.Pan]; voice.PanMultRight = PanRight[voice.Pan];
                    break;
                case 0xb:
                    PosJump = (ushort)(PosJump * 100 + (p & 0x0f) + (p >> 4) * 10);
                    PatternBreak = true;
                    if (PosJump <= PosNr) SongEndReached = true;
                    break;
                case 0xd:
                    PosJump = (ushort)(PosNr + 1);
                    PosJumpNote = (ushort)((p & 0x0f) + (p >> 4) * 10);
                    PatternBreak = true;
                    if (PosJumpNote > T.TrackLength) PosJumpNote = 0;
                    break;
                case 0xe:
                    if ((p >> 4) == 0xc && (p & 0x0f) < Tempo)
                    {
                        voice.NoteCutWait = (short)(p & 0x0f);
                        if (voice.NoteCutWait != 0) { voice.NoteCutOn = 1; voice.HardCutRelease = 0; }
                    }
                    break;
                case 0xf:
                    Tempo = (short)p;
                    if (p == 0) SongEndReached = true;
                    break;
            }
        }

        private static int Shr(int x, int n) { return x >> (n & 31); }

        private void StepFx2(Voice voice, int fx, int p, ref int note)
        {
            switch (fx)
            {
                case 0x9:
                    voice.SquarePos = (short)Shr(p, 5 - voice.WaveLength);
                    voice.PlantSquare = 1; voice.IgnoreSquare = 1;
                    break;
                case 0x5: case 0x3:
                    if (p != 0) voice.PeriodSlideSpeed = (short)p;
                    if (note != 0)
                    {
                        int nw = PeriodTab[note], diff = PeriodTab[voice.TrackPeriod] - nw;
                        nw = diff + voice.PeriodSlidePeriod;
                        if (nw != 0) voice.PeriodSlideLimit = (short)-diff;
                    }
                    voice.PeriodSlideOn = 1; voice.PeriodSlideWithLimit = 1;
                    note = 0;
                    break;
            }
        }

        private void StepFx3(Voice voice, int fx, int p)
        {
            switch (fx)
            {
                case 0x01: voice.PeriodSlideSpeed = (short)-p; voice.PeriodSlideOn = 1; voice.PeriodSlideWithLimit = 0; break;
                case 0x02: voice.PeriodSlideSpeed = (short)p; voice.PeriodSlideOn = 1; voice.PeriodSlideWithLimit = 0; break;
                case 0x04:
                    if (p == 0 || p == 0x40) break;
                    if (p < 0x40) { voice.IgnoreFilter = (short)p; break; }
                    if (p > 0x7f) break;
                    voice.FilterPos = (short)(p - 0x40);
                    break;
                case 0x0c:
                    p &= 0xff;
                    if (p <= 0x40) { voice.NoteMaxVolume = (short)p; break; }
                    if ((p -= 0x50) < 0) break;
                    if (p <= 0x40) { for (int i = 0; i < T.Channels; i++) v[i].TrackMasterVolume = (byte)p; break; }
                    if ((p -= 0xa0 - 0x50) < 0) break;
                    if (p <= 0x40) voice.TrackMasterVolume = (byte)p;
                    break;
                case 0xe:
                    switch (p >> 4)
                    {
                        case 0x1: voice.PeriodSlidePeriod = (short)-(p & 0x0f); voice.PlantPeriod = 1; break;
                        case 0x2: voice.PeriodSlidePeriod = (short)(p & 0x0f); voice.PlantPeriod = 1; break;
                        case 0x4: voice.VibratoDepth = (short)(p & 0x0f); break;
                        case 0x0a: voice.NoteMaxVolume = (short)(voice.NoteMaxVolume + (p & 0x0f)); if (voice.NoteMaxVolume > 0x40) voice.NoteMaxVolume = 0x40; break;
                        case 0x0b: voice.NoteMaxVolume = (short)(voice.NoteMaxVolume - (p & 0x0f)); if (voice.NoteMaxVolume < 0) voice.NoteMaxVolume = 0; break;
                        case 0x0f:
                            if (T.Version < 1) break;
                            if ((p & 0xf) == 1) voice.OverrideTranspose = voice.Transpose;
                            break;
                    }
                    break;
            }
        }

        private void ProcessStep(Voice voice)
        {
            if (voice.TrackOn == 0) return;
            voice.VolumeSlideUp = voice.VolumeSlideDown = 0;
            var st = StepAt(T.PosTrack[PosNr, voice.VoiceNum], NoteNr);
            int note = st.Note, instr = st.Instrument;
            bool donenotedel = false;
            if ((st.Fx & 0xf) == 0xe && (st.FxParam & 0xf0) == 0xd0)
            {
                if (voice.NoteDelayOn != 0) { voice.NoteDelayOn = 0; donenotedel = true; }
                else if ((st.FxParam & 0x0f) < Tempo)
                {
                    voice.NoteDelayWait = (short)(st.FxParam & 0x0f);
                    if (voice.NoteDelayWait != 0) { voice.NoteDelayOn = 1; return; }
                }
            }
            if (!donenotedel && (st.FxB & 0xf) == 0xe && (st.FxBParam & 0xf0) == 0xd0)
            {
                if (voice.NoteDelayOn != 0) voice.NoteDelayOn = 0;
                else if ((st.FxBParam & 0x0f) < Tempo)
                {
                    voice.NoteDelayWait = (short)(st.FxBParam & 0x0f);
                    if (voice.NoteDelayWait != 0) { voice.NoteDelayOn = 1; return; }
                }
            }
            if (note != 0) voice.OverrideTranspose = 1000;
            StepFx1(voice, st.Fx & 0xf, st.FxParam);
            StepFx1(voice, st.FxB & 0xf, st.FxBParam);
            if (instr != 0 && instr <= T.InstrumentNr)
            {
                voice.Pan = voice.SetPan;
                voice.PanMultLeft = PanLeft[voice.Pan & 0xff]; voice.PanMultRight = PanRight[voice.Pan & 0xff];
                voice.PeriodSlideSpeed = voice.PeriodSlidePeriod = voice.PeriodSlideLimit = 0;
                voice.PerfSubVolume = 0x40;
                voice.ADSRVolume = 0;
                var ins = voice.Instrument = T.Instruments[instr];
                voice.SamplePos = 0;
                var e = ins.Env;
                voice.ADSR.AFrames = e.AFrames;
                voice.ADSR.AVolume = (short)Div(e.AVolume * 256, voice.ADSR.AFrames);
                voice.ADSR.DFrames = e.DFrames;
                voice.ADSR.DVolume = (short)Div((e.DVolume - e.AVolume) * 256, voice.ADSR.DFrames);
                voice.ADSR.SFrames = e.SFrames;
                voice.ADSR.RFrames = e.RFrames;
                voice.ADSR.RVolume = (short)Div((e.RVolume - e.DVolume) * 256, voice.ADSR.RFrames);
                voice.WaveLength = ins.WaveLength;
                voice.NoteMaxVolume = ins.Volume;
                voice.VibratoCurrent = 0;
                voice.VibratoDelay = ins.VibratoDelay;
                voice.VibratoDepth = ins.VibratoDepth;
                voice.VibratoSpeed = ins.VibratoSpeed;
                voice.VibratoPeriod = 0;
                voice.HardCutRelease = ins.HardCutRelease;
                voice.HardCut = ins.HardCutReleaseFrames;
                voice.IgnoreSquare = 0; voice.SquareSlidingIn = 0;
                voice.SquareWait = voice.SquareOn = 0;
                short sqLower = (short)Shr(ins.SquareLowerLimit, 5 - voice.WaveLength), sqUpper = (short)Shr(ins.SquareUpperLimit, 5 - voice.WaveLength);
                if (sqUpper < sqLower) { short t = sqUpper; sqUpper = sqLower; sqLower = t; }
                voice.SquareUpperLimit = sqUpper; voice.SquareLowerLimit = sqLower;
                voice.IgnoreFilter = voice.FilterWait = 0; voice.FilterOn = 0;
                voice.FilterSlidingIn = 0;
                short d6 = ins.FilterSpeed, d3 = ins.FilterLowerLimit, d4 = ins.FilterUpperLimit;
                if ((d3 & 0x80) != 0) d6 |= 0x20;
                if ((d4 & 0x80) != 0) d6 |= 0x40;
                voice.FilterSpeed = d6;
                d3 &= ~0x80; d4 &= ~0x80;
                if (d3 > d4) { short t = d3; d3 = d4; d4 = t; }
                voice.FilterUpperLimit = d4; voice.FilterLowerLimit = d3;
                voice.FilterPos = 32;
                voice.PerfWait = voice.PerfCurrent = 0;
                voice.PerfSpeed = ins.PlsSpeed;
                voice.PerfList = true;
                voice.RingMixSource = null;
                voice.RingSamplePos = 0;
                voice.RingPlantPeriod = 0;
                voice.RingNewWaveform = 0;
            }
            voice.PeriodSlideOn = 0;
            StepFx2(voice, st.Fx & 0xf, st.FxParam, ref note);
            StepFx2(voice, st.FxB & 0xf, st.FxBParam, ref note);
            if (note != 0) { voice.TrackPeriod = (ushort)note; voice.PlantPeriod = 1; }
            StepFx3(voice, st.Fx & 0xf, st.FxParam);
            StepFx3(voice, st.FxB & 0xf, st.FxBParam);
        }

        /// <summary>원본 정수 나눗셈 (0으로 나누면 원본은 멈춤 — 여기서는 0. 예: 하드 컷 놓기 악기를 싣는 줄의 ECx 음 자르기).</summary>
        private static int Div(int a, int b) { return b == 0 ? 0 : a / b; }

        private void PlistCommand(Voice voice, int fx, int p)
        {
            switch (fx)
            {
                case 0:
                    if (p > 0 && p < 0x40)
                    {
                        if (voice.IgnoreFilter != 0) { voice.FilterPos = voice.IgnoreFilter; voice.IgnoreFilter = 0; }
                        else voice.FilterPos = (short)p;
                        voice.NewWaveform = 1;
                    }
                    break;
                case 1: voice.PeriodPerfSlideSpeed = (short)p; voice.PeriodPerfSlideOn = 1; break;
                case 2: voice.PeriodPerfSlideSpeed = (short)-p; voice.PeriodPerfSlideOn = 1; break;
                case 3:
                    if (voice.IgnoreSquare == 0) voice.SquarePos = (short)Shr(p, 5 - voice.WaveLength);
                    else voice.IgnoreSquare = 0;
                    break;
                case 4:
                    if (p == 0) { voice.SquareOn ^= 1; voice.SquareInit = voice.SquareOn; voice.SquareSign = 1; }
                    else
                    {
                        if ((p & 0x0f) != 0)
                        {
                            voice.SquareOn ^= 1; voice.SquareInit = voice.SquareOn;
                            voice.SquareSign = 1;
                            if ((p & 0x0f) == 0x0f) voice.SquareSign = -1;
                        }
                        if ((p & 0xf0) != 0)
                        {
                            voice.FilterOn ^= 1; voice.FilterInit = voice.FilterOn;
                            voice.FilterSign = 1;
                            if ((p & 0xf0) == 0xf0) voice.FilterSign = -1;
                        }
                    }
                    break;
                case 5: voice.PerfCurrent = (short)p; break;
                case 7: case 8:
                    if (p >= 1 && p <= 0x3C) { voice.RingBasePeriod = (short)p; voice.RingFixedPeriod = 1; }
                    else if (p >= 0x81 && p <= 0xBC) { voice.RingBasePeriod = (short)(p - 0x80); voice.RingFixedPeriod = 0; }
                    else
                    {
                        voice.RingBasePeriod = 0; voice.RingFixedPeriod = 0; voice.RingNewWaveform = 0;
                        voice.RingAudioSource = default; voice.RingMixSource = null;
                        break;
                    }
                    voice.RingWaveform = (byte)(fx == 7 ? 0 : 1);
                    voice.RingNewWaveform = 1; voice.RingPlantPeriod = 1;
                    break;
                case 9:
                    if (p > 127) p -= 256;
                    voice.Pan = (uint)(p + 128);
                    voice.PanMultLeft = PanLeft[voice.Pan]; voice.PanMultRight = PanRight[voice.Pan];
                    break;
                case 12:
                    if (p <= 0x40) { voice.NoteMaxVolume = (short)p; break; }
                    if ((p -= 0x50) < 0) break;
                    if (p <= 0x40) { voice.PerfSubVolume = (ushort)p; break; }
                    if ((p -= 0xa0 - 0x50) < 0) break;
                    if (p <= 0x40) voice.TrackMasterVolume = (byte)p;
                    break;
                case 15: voice.PerfSpeed = voice.PerfWait = (short)p; break;
            }
        }

        private Ptr WaveformTab(Voice voice, int n)
        {
            switch (n)
            {
                case 0: return new Ptr(Waves, WoTriangle04);
                case 1: return new Ptr(Waves, WoSawtooth04);
                case 2: return new Ptr(voice.SquareTempBuffer, 0);
                case 3: return new Ptr(Waves, WoWhiteNoise);
                default: return new Ptr(Waves, 0);   // 원본: 쓰지 않은 칸 (정의 안 됨)
            }
        }

        private static int Off(int wl) { return wl < Offsets.Length ? Offsets[wl] : 0; }

        private void ProcessFrame(Voice voice)
        {
            if (voice.TrackOn == 0) return;
            if (voice.NoteDelayOn != 0)
            {
                if (voice.NoteDelayWait <= 0) ProcessStep(voice);
                else voice.NoteDelayWait--;
            }
            if (voice.HardCut != 0)
            {
                int nextinst = NoteNr + 1 < T.TrackLength ? StepAt(voice.Track, NoteNr + 1).Instrument : StepAt(voice.NextTrack, 0).Instrument;
                if (nextinst != 0)
                {
                    int d1 = Tempo - voice.HardCut;
                    if (d1 < 0) d1 = 0;
                    if (voice.NoteCutOn == 0)
                    {
                        voice.NoteCutOn = 1;
                        voice.NoteCutWait = (short)d1;
                        voice.HardCutReleaseF = (short)-(d1 - Tempo);
                    }
                    else voice.HardCut = 0;
                }
            }
            if (voice.NoteCutOn != 0)
            {
                if (voice.NoteCutWait <= 0)
                {
                    voice.NoteCutOn = 0;
                    if (voice.HardCutRelease != 0)
                    {
                        voice.ADSR.RVolume = (short)Div(-(voice.ADSRVolume - (voice.Instrument.Env.RVolume << 8)), voice.HardCutReleaseF);
                        voice.ADSR.RFrames = voice.HardCutReleaseF;
                        voice.ADSR.AFrames = voice.ADSR.DFrames = voice.ADSR.SFrames = 0;
                    }
                    else voice.NoteMaxVolume = 0;
                }
                else voice.NoteCutWait--;
            }
            var adsr = voice.ADSR;
            if (adsr.AFrames != 0)
            {
                voice.ADSRVolume += adsr.AVolume;
                if (--adsr.AFrames <= 0) voice.ADSRVolume = voice.Instrument.Env.AVolume << 8;
            }
            else if (adsr.DFrames != 0)
            {
                voice.ADSRVolume += adsr.DVolume;
                if (--adsr.DFrames <= 0) voice.ADSRVolume = voice.Instrument.Env.DVolume << 8;
            }
            else if (adsr.SFrames != 0) adsr.SFrames--;
            else if (adsr.RFrames != 0)
            {
                voice.ADSRVolume += adsr.RVolume;
                if (--adsr.RFrames <= 0) voice.ADSRVolume = voice.Instrument.Env.RVolume << 8;
            }
            voice.NoteMaxVolume = (short)(voice.NoteMaxVolume + voice.VolumeSlideUp - voice.VolumeSlideDown);
            if (voice.NoteMaxVolume < 0) voice.NoteMaxVolume = 0;
            else if (voice.NoteMaxVolume > 0x40) voice.NoteMaxVolume = 0x40;
            if (voice.PeriodSlideOn != 0)
            {
                if (voice.PeriodSlideWithLimit != 0)
                {
                    int d0 = voice.PeriodSlidePeriod - voice.PeriodSlideLimit, d2 = voice.PeriodSlideSpeed;
                    if (d0 > 0) d2 = -d2;
                    if (d0 != 0)
                    {
                        int d3 = (d0 + d2) ^ d0;
                        d0 = d3 >= 0 ? voice.PeriodSlidePeriod + d2 : voice.PeriodSlideLimit;
                        voice.PeriodSlidePeriod = (short)d0;
                        voice.PlantPeriod = 1;
                    }
                }
                else
                {
                    voice.PeriodSlidePeriod = (short)(voice.PeriodSlidePeriod + voice.PeriodSlideSpeed);
                    voice.PlantPeriod = 1;
                }
            }
            if (voice.VibratoDepth != 0)
            {
                if (voice.VibratoDelay <= 0)
                {
                    voice.VibratoPeriod = (ushort)((VibTab[voice.VibratoCurrent & 63] * voice.VibratoDepth) >> 7);
                    voice.PlantPeriod = 1;
                    voice.VibratoCurrent = (short)((voice.VibratoCurrent + voice.VibratoSpeed) & 0x3f);
                }
                else voice.VibratoDelay--;
            }
            if (voice.PerfList)
            {
                var ins = voice.Instrument;
                if (ins != null && voice.PerfCurrent < ins.PlsLength)
                {
                    if (--voice.PerfWait <= 0)
                    {
                        int cur = voice.PerfCurrent++;
                        voice.PerfWait = voice.PerfSpeed;
                        var e = cur >= 0 ? ins.Entries[cur] : null;   // 원본: 음수 자리는 정의 안 됨
                        if (e != null)
                        {
                            if (e.Waveform != 0)
                            {
                                voice.Waveform = (byte)(e.Waveform - 1);
                                voice.NewWaveform = 1;
                                voice.PeriodPerfSlideSpeed = voice.PeriodPerfSlidePeriod = 0;
                            }
                            voice.PeriodPerfSlideOn = 0;
                            for (int i = 0; i < 2; i++) PlistCommand(voice, e.Fx[i] & 0xff, e.FxParam[i] & 0xff);
                            if (e.Note != 0)
                            {
                                voice.InstrPeriod = e.Note;
                                voice.PlantPeriod = 1;
                                voice.FixedNote = (byte)e.Fixed;
                            }
                        }
                    }
                }
                else
                {
                    if (voice.PerfWait != 0) voice.PerfWait--;
                    else voice.PeriodPerfSlideSpeed = 0;
                }
            }
            if (voice.PeriodPerfSlideOn != 0)
            {
                voice.PeriodPerfSlidePeriod = (short)(voice.PeriodPerfSlidePeriod - voice.PeriodPerfSlideSpeed);
                if (voice.PeriodPerfSlidePeriod != 0) voice.PlantPeriod = 1;
            }
            if (voice.Waveform == 3 - 1 && voice.SquareOn != 0)
            {
                if (--voice.SquareWait <= 0)
                {
                    int d1 = voice.SquareLowerLimit, d2 = voice.SquareUpperLimit, d3 = voice.SquarePos;
                    if (voice.SquareInit != 0)
                    {
                        voice.SquareInit = 0;
                        if (d3 <= d1) { voice.SquareSlidingIn = 1; voice.SquareSign = 1; }
                        else if (d3 >= d2) { voice.SquareSlidingIn = 1; voice.SquareSign = -1; }
                    }
                    if (d1 == d3 || d2 == d3)
                    {
                        if (voice.SquareSlidingIn != 0) voice.SquareSlidingIn = 0;
                        else voice.SquareSign = (short)-voice.SquareSign;
                    }
                    d3 += voice.SquareSign;
                    voice.SquarePos = (short)d3;
                    voice.PlantSquare = 1;
                    voice.SquareWait = voice.Instrument.SquareSpeed;
                }
            }
            if (voice.FilterOn != 0 && --voice.FilterWait <= 0)
            {
                int d1 = voice.FilterLowerLimit, d2 = voice.FilterUpperLimit, d3 = voice.FilterPos;
                if (voice.FilterInit != 0)
                {
                    voice.FilterInit = 0;
                    if (d3 <= d1) { voice.FilterSlidingIn = 1; voice.FilterSign = 1; }
                    else if (d3 >= d2) { voice.FilterSlidingIn = 1; voice.FilterSign = -1; }
                }
                uint fmax = voice.FilterSpeed < 3 ? (uint)(5 - voice.FilterSpeed) : 1;
                for (uint i = 0; i < fmax; i++)
                {
                    if (d1 == d3 || d2 == d3)
                    {
                        if (voice.FilterSlidingIn != 0) voice.FilterSlidingIn = 0;
                        else voice.FilterSign = (short)-voice.FilterSign;
                    }
                    d3 += voice.FilterSign;
                }
                if (d3 < 1) d3 = 1;
                if (d3 > 63) d3 = 63;
                voice.FilterPos = (short)d3;
                voice.NewWaveform = 1;
                voice.FilterWait = (short)(voice.FilterSpeed - 3);
                if (voice.FilterWait < 1) voice.FilterWait = 1;
            }
            if (voice.Waveform == 3 - 1 || voice.PlantSquare != 0)
            {
                int sp = WoSquares + (voice.FilterPos - 0x20) * FilterSet;
                int x = voice.SquarePos << (5 - voice.WaveLength & 31);
                if (x > 0x20) { x = 0x40 - x; voice.SquareReverse = 1; }
                if (x > 0) sp += (x - 1) << 7;
                int delta = 32 >> voice.WaveLength;
                int n = (1 << voice.WaveLength) * 4;
                for (int i = 0; i < n && i < 0x80; i++) { voice.SquareTempBuffer[i] = (uint)sp < (uint)Waves.Length ? Waves[sp] : (sbyte)0; sp += delta; }
                voice.NewWaveform = 1;
                voice.Waveform = 3 - 1;
                voice.PlantSquare = 0;
            }
            if (voice.Waveform == 4 - 1) voice.NewWaveform = 1;
            if (voice.RingNewWaveform != 0)
            {
                if (voice.RingWaveform > 1) voice.RingWaveform = 1;
                var r = WaveformTab(voice, voice.RingWaveform);
                r.O += Off(voice.WaveLength);
                voice.RingAudioSource = r;
            }
            if (voice.NewWaveform != 0)
            {
                var src = WaveformTab(voice, voice.Waveform);
                if (voice.Waveform != 3 - 1) src.O += (voice.FilterPos - 0x20) * FilterSet;
                if (voice.Waveform < 3 - 1) src.O += Off(voice.WaveLength);
                if (voice.Waveform == 4 - 1)
                {
                    src.O += (voice.WNRandom & (2 * 0x280 - 1)) & ~1;
                    voice.WNRandom = unchecked(voice.WNRandom + 2239384);
                    voice.WNRandom = unchecked(((((voice.WNRandom >> 8) | (voice.WNRandom << 24)) + 782323) ^ 75) - 6735);
                }
                voice.AudioSource = src;
            }
            if (!voice.RingAudioSource.Null)
            {
                voice.RingAudioPeriod = voice.RingBasePeriod;
                if (voice.RingFixedPeriod == 0)
                {
                    if (voice.OverrideTranspose != 1000) voice.RingAudioPeriod = (short)(voice.RingAudioPeriod + voice.OverrideTranspose + voice.TrackPeriod - 1);
                    else voice.RingAudioPeriod = (short)(voice.RingAudioPeriod + voice.Transpose + voice.TrackPeriod - 1);
                }
                if (voice.RingAudioPeriod > 5 * 12) voice.RingAudioPeriod = 5 * 12;
                if (voice.RingAudioPeriod < 0) voice.RingAudioPeriod = 0;
                voice.RingAudioPeriod = (short)PeriodTab[voice.RingAudioPeriod];
                if (voice.RingFixedPeriod == 0) voice.RingAudioPeriod = (short)(voice.RingAudioPeriod + voice.PeriodSlidePeriod);
                voice.RingAudioPeriod = (short)(voice.RingAudioPeriod + voice.PeriodPerfSlidePeriod + voice.VibratoPeriod);
                if (voice.RingAudioPeriod > 0x0d60) voice.RingAudioPeriod = 0x0d60;
                if (voice.RingAudioPeriod < 0x0071) voice.RingAudioPeriod = 0x0071;
            }
            voice.AudioPeriod = (short)voice.InstrPeriod;
            if (voice.FixedNote == 0)
            {
                if (voice.OverrideTranspose != 1000) voice.AudioPeriod = (short)(voice.AudioPeriod + voice.OverrideTranspose + voice.TrackPeriod - 1);
                else voice.AudioPeriod = (short)(voice.AudioPeriod + voice.Transpose + voice.TrackPeriod - 1);
            }
            if (voice.AudioPeriod > 5 * 12) voice.AudioPeriod = 5 * 12;
            if (voice.AudioPeriod < 0) voice.AudioPeriod = 0;
            voice.AudioPeriod = (short)PeriodTab[voice.AudioPeriod];
            if (voice.FixedNote == 0) voice.AudioPeriod = (short)(voice.AudioPeriod + voice.PeriodSlidePeriod);
            voice.AudioPeriod = (short)(voice.AudioPeriod + voice.PeriodPerfSlidePeriod + voice.VibratoPeriod);
            if (voice.AudioPeriod > 0x0d60) voice.AudioPeriod = 0x0d60;
            if (voice.AudioPeriod < 0x0071) voice.AudioPeriod = 0x0071;
            voice.AudioVolume = (short)((((((((voice.ADSRVolume >> 8) * voice.NoteMaxVolume) >> 6) * voice.PerfSubVolume) >> 6) * voice.TrackMasterVolume) >> 6));
        }

        private static uint DeltaOf(short period, double freqf)
        {
            const float c = 3546897f * 65536f;
            double freq2 = c / (float)period;   // 원본 Period2Freq: float 셈
            uint delta = (uint)(long)(freq2 / freqf);
            if (delta > (0x280u << 16)) delta -= 0x280u << 16;
            if (delta == 0) delta = 1;
            return delta;
        }

        private static void CopyWave(sbyte[] dst, int dstAt, Ptr src, int n)
        {
            for (int i = 0; i < n; i++)
            {
                int s = src.O + i;
                dst[dstAt + i] = (uint)s < (uint)src.A.Length ? src.A[s] : (sbyte)0;
            }
        }

        private void SetAudio(Voice voice)
        {
            if (voice.TrackOn == 0) { voice.VoiceVolume = 0; return; }
            voice.VoiceVolume = (byte)voice.AudioVolume;
            if (voice.PlantPeriod != 0)
            {
                voice.PlantPeriod = 0;
                voice.VoicePeriod = voice.AudioPeriod;
                voice.Delta = DeltaOf(voice.AudioPeriod, Rate);
            }
            if (voice.NewWaveform != 0 && !voice.AudioSource.Null)
            {
                if (voice.Waveform == 4 - 1) CopyWave(voice.VoiceBuffer, 0, voice.AudioSource, 0x280);
                else
                {
                    int len = 4 * (1 << voice.WaveLength), loops = (1 << (5 - voice.WaveLength & 31)) * 5;
                    for (int i = 0; i < loops && i * len + len <= voice.VoiceBuffer.Length; i++) CopyWave(voice.VoiceBuffer, i * len, voice.AudioSource, len);
                }
                voice.VoiceBuffer[0x280] = voice.VoiceBuffer[0];
                voice.MixSource = voice.VoiceBuffer;
            }
            if (voice.RingPlantPeriod != 0)
            {
                voice.RingPlantPeriod = 0;
                voice.RingDelta = DeltaOf(voice.RingAudioPeriod, Rate);
            }
            if (voice.RingNewWaveform != 0 && !voice.RingAudioSource.Null)
            {
                int len = 4 * (1 << voice.WaveLength), loops = (1 << (5 - voice.WaveLength & 31)) * 5;
                for (int i = 0; i < loops && i * len + len <= voice.RingVoiceBuffer.Length; i++) CopyWave(voice.RingVoiceBuffer, i * len, voice.RingAudioSource, len);
                voice.RingVoiceBuffer[0x280] = voice.RingVoiceBuffer[0];
                voice.RingMixSource = voice.RingVoiceBuffer;
            }
        }

        /// <summary>원본 hvl_play_irq.</summary>
        public void PlayIrq()
        {
            if (StepWaitFrames <= 0)
            {
                if (GetNewPosition)
                {
                    int nextpos = PosNr + 1 == T.PositionNr ? 0 : PosNr + 1;
                    for (int i = 0; i < T.Channels; i++)
                    {
                        v[i].Track = T.PosTrack[PosNr, i];
                        v[i].Transpose = T.PosTranspose[PosNr, i];
                        v[i].NextTrack = T.PosTrack[nextpos, i];
                        v[i].NextTranspose = T.PosTranspose[nextpos, i];
                    }
                    GetNewPosition = false;
                }
                for (int i = 0; i < T.Channels; i++) ProcessStep(v[i]);
                StepWaitFrames = Tempo;
            }
            for (int i = 0; i < T.Channels; i++) ProcessFrame(v[i]);
            PlayingTime++;
            if (Tempo > 0 && --StepWaitFrames <= 0)
            {
                if (!PatternBreak)
                {
                    NoteNr++;
                    if (NoteNr >= T.TrackLength) { PosJump = PosNr + 1; PosJumpNote = 0; PatternBreak = true; }
                }
                if (PatternBreak)
                {
                    PatternBreak = false;
                    PosNr = (short)PosJump;
                    NoteNr = PosJumpNote;
                    if (PosNr >= T.PositionNr || PosNr < 0) { SongEndReached = true; PosNr = T.Restart; }   // 원본은 == 만 (넘으면 정의 안 됨)
                    PosJumpNote = 0;
                    PosJump = 0;
                    GetNewPosition = true;
                }
            }
            for (int i = 0; i < T.Channels; i++) SetAudio(v[i]);
        }

        /// <summary>표본 하나 (원본 hvl_DecodeFrame · hvl_mixchunk 순서: irq → 그 irq 몫의 표본들). 원본처럼 int16으로 자름 (넘치면 되돌아감).</summary>
        public void Generate(out short l, out short r)
        {
            if (left <= 0) { PlayIrq(); left = SamplesPerIrq; }
            left--;
            int a = 0, b = 0;
            for (int i = 0; i < T.Channels; i++)
            {
                var x = v[i];
                if (x.SamplePos >= (0x280u << 16)) x.SamplePos -= 0x280u << 16;
                int j;
                if (x.RingMixSource != null)
                {
                    if (x.RingSamplePos >= (0x280u << 16)) x.RingSamplePos -= 0x280u << 16;
                    j = ((x.MixSource[x.SamplePos >> 16] * x.RingMixSource[x.RingSamplePos >> 16]) >> 7) * x.VoiceVolume;
                    x.RingSamplePos += x.RingDelta;
                }
                else j = x.MixSource[x.SamplePos >> 16] * x.VoiceVolume;
                if (!x.Muted)
                {
                    a += (j * (int)x.PanMultLeft) >> 7;
                    b += (j * (int)x.PanMultRight) >> 7;
                }
                x.SamplePos += x.Delta;
            }
            a = (a * T.MixGain) >> 8;
            b = (b * T.MixGain) >> 8;
            l = unchecked((short)a);
            r = unchecked((short)b);
        }

        public void SetMute(int c, bool m) { if (c >= 0 && c < 16) v[c].Muted = m; }
        public bool Active(int c) { return c >= 0 && c < T.Channels && v[c].VoiceVolume > 0; }
        public float Level(int c) { return c >= 0 && c < T.Channels ? Math.Min(1f, v[c].VoiceVolume / 64f) : 0; }
        public double Frequency(int c)
        {
            if (c < 0 || c >= T.Channels || v[c].VoiceVolume == 0 || v[c].AudioPeriod <= 0) return 0;
            return 3546897.0 / v[c].AudioPeriod / (4 << Math.Min(5, (int)v[c].WaveLength));
        }

        /// <summary>원본 hvl_GetPlayTime처럼 곡 끝 표시까지 irq 수 (상태가 바뀜 — 따로 만든 재생기로). 최대 maxIrq.</summary>
        public int CountIrqsToEnd(int maxIrq)
        {
            int n = 0;
            while (!SongEndReached && n < maxIrq) { PlayIrq(); n++; }
            return n;
        }
    }

    // ------------------------------------------------------------ 곡 목록 · 불러오기

    public static List<string> Tracks(string path)
    {
        var t = Parse(File.ReadAllBytes(path));
        var l = new List<string>();
        string name = t != null && t.Name.Trim().Length > 0 ? t.Name.Trim() : Path.GetFileNameWithoutExtension(path);
        int n = t != null ? t.SubsongNr + 1 : 1;
        for (int i = 0; i < n; i++) l.Add(i == 0 ? name : name + " #" + (i + 1));
        return l;
    }

    /// <summary>부곡이 있나 (파일 목록이 곡마다 펼칠지).</summary>
    public static bool HasSubsongs(string path)
    {
        try { var t = Parse(File.ReadAllBytes(path)); return t != null && t.SubsongNr > 0; } catch (IOException) { return false; }
    }

    public static VgmSong Load(string path)
    {
        path = NezM3u.SplitTrack(path, out int song);
        var data = File.ReadAllBytes(path);
        var v = Render(data, song, out _);
        v.FilePath = path;
        return v;
    }

    /// <summary>곡 → 길이만 든 VGM + 스스로 도는 칩. info = 곡 끝까지 irq 수.</summary>
    public static VgmSong Render(byte[] data, int song, out int irqs)
    {
        var t = Parse(data) ?? throw new InvalidDataException("AHX · HVL 곡이 아닙니다.");
        song = Math.Max(0, Math.Min(song, t.SubsongNr));
        var probe = new Player(t, song);
        int max = (int)(MaxSeconds * 50 * t.SpeedMultiplier);
        irqs = probe.CountIrqsToEnd(max);
        bool stopped = probe.Tempo == 0 && probe.SongEndReached;
        long samples = (long)irqs * probe.SamplesPerIrq;
        double fade = stopped ? 0 : FadeSeconds;
        var w = new VgmWriter { Title = t.Name.Trim(), System = "Amiga", Notes = t.IsHvl ? "HivelyTracker" : "AHX" };
        w.Wait(samples + (long)(fade * Rate));
        var v = VgmFormat.Read(w.ToArray());
        v.TitleEn = t.Name.Trim();
        v.FadeSeconds = fade;
        v.SelfRunningName = t.IsHvl ? "HVL" : "AHX";
        v.SelfRunning = () => new Chip(t, song);
        v.SourceFormat = (t.IsHvl ? "HVL (HivelyTracker " + (t.Version == 0 ? "1.0~1.4" : "1.5+") + ")" : "AHX") + " · " + t.Channels + "채널 · 곡 " + (song + 1) + "/" + (t.SubsongNr + 1)
            + (t.SpeedMultiplier > 1 ? " · " + (50 * t.SpeedMultiplier) + "Hz" : "");
        return v;
    }

    /// <summary>시험용: 곡 앞 seconds초를 원본과 같은 44,100Hz 스테레오 16bit로 (원본 hvl_DecodeFrame을 irq 수만큼).</summary>
    public static byte[] RenderPcm(byte[] data, int song, double seconds, int ahxStereo = AhxStereo, int muteMask = 0)
    {
        var t = Parse(data, ahxStereo) ?? throw new InvalidDataException("AHX · HVL 곡이 아닙니다.");
        var p = new Player(t, song);
        for (int c = 0; c < 16; c++) p.SetMute(c, (muteMask >> c & 1) != 0);
        int frames = (int)(seconds * 50);
        long n = (long)frames * t.SpeedMultiplier * p.SamplesPerIrq;
        var o = new byte[n * 4];
        for (long i = 0; i < n; i++)
        {
            p.Generate(out short l, out short r);
            o[i * 4] = (byte)l; o[i * 4 + 1] = (byte)(l >> 8); o[i * 4 + 2] = (byte)r; o[i * 4 + 3] = (byte)(r >> 8);
        }
        return o;
    }

    /// <summary>스스로 도는 칩: 곡 하나를 재생기로 (채널 = 곡 채널 수).</summary>
    public sealed class Chip : ISoundChip, ISelfRunningChip
    {
        private readonly Tune tune;
        private readonly int song;
        private Player p;
        private int used;
        public Chip(Tune t, int song) { tune = t; this.song = song; p = new Player(t, song); }
        public string Name { get { return tune.IsHvl ? "HivelyTracker" : "AHX"; } }
        public int NativeRate { get { return Rate; } }
        public int ChannelCount { get { return tune.Channels; } }
        public string ChannelLabel(int c) { return "V" + (c + 1); }
        public void Reset() { p = new Player(tune, song); }
        public void Write(int port, int reg, int value) { }
        public void Generate(out int left, out int right)
        {
            p.Generate(out short l, out short r);
            left = l; right = r;
            for (int i = 0; i < tune.Channels; i++) if (p.Active(i)) used |= 1 << i;
        }
        public void Skip(double seconds) { long n = (long)(seconds * Rate); for (long i = 0; i < n; i++) Generate(out _, out _); }
        public int VoicesUsed { get { return used; } }
        public void SetMute(int c, bool m) { p.SetMute(c, m); }
        public void SetPitch(int c, double ratio) { }
        public double ChannelFrequency(int c) { return p.Frequency(c); }
        public float ChannelLevel(int c) { return p.Level(c); }
        public bool ChannelActive(int c) { return p.Active(c); }
    }
}
