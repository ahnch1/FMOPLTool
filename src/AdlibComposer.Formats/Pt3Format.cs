// PT3 (ZX 스펙트럼 Pro Tracker 3 · Vortex Tracker II): libpt3 pt3player.c (Bulba의 PT3 재생기를 Volutar가 C로, modizer libs/libpt3 — MIT)를 옮김.
// 셈은 원본 그대로 (uint8 · int8 · uint16 · int16 자리 넘침, 원본의 연산자 우선순위까지).
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace AdlibComposer.Formats;

/// <summary>
/// PT3 곡 → 50Hz마다 AY 레지스터 14개 (원본 func_play_tick) → <see cref="AyDumpFormats.ToVgm"/>. modizer 설정 (playpt3.txt) 그대로: AY, 1.75MHz, 50Hz, 음표 표 = 곡 판에 따라.
/// 터보사운드: 끝에 "02TS"/"03TS" 꼬리가 있으면 곡마다 칩 하나 (VGM AY 둘 · 셋은 둘까지), 곡 머리 98번째 바이트가 공백이 아니면 같은 곡으로 두 번째 칩 (패턴 번호 = TS × 3 − 3 − 번호).
/// 길이 = 원본처럼 처음 되돌아갈 때까지, 되돌아갈 자리에서 VGM 루프.
/// </summary>
public static class Pt3Format
{
    public static readonly string[] Extensions = { ".pt3" };
    public const double Clock = 1750000, MaxSeconds = 1800;

    private static readonly byte[,] Vol3334 = new byte[16, 16] {
        { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
        { 0, 0, 0, 0, 0, 0, 0, 0, 1, 1, 1, 1, 1, 1, 1, 1 },
        { 0, 0, 0, 0, 0, 0, 1, 1, 1, 1, 1, 2, 2, 2, 2, 2 },
        { 0, 0, 0, 0, 1, 1, 1, 1, 2, 2, 2, 2, 3, 3, 3, 3 },
        { 0, 0, 0, 0, 1, 1, 1, 2, 2, 2, 3, 3, 3, 4, 4, 4 },
        { 0, 0, 0, 1, 1, 1, 2, 2, 3, 3, 3, 4, 4, 4, 5, 5 },
        { 0, 0, 0, 1, 1, 2, 2, 3, 3, 3, 4, 4, 5, 5, 6, 6 },
        { 0, 0, 1, 1, 2, 2, 3, 3, 4, 4, 5, 5, 6, 6, 7, 7 },
        { 0, 0, 1, 1, 2, 2, 3, 3, 4, 5, 5, 6, 6, 7, 7, 8 },
        { 0, 0, 1, 1, 2, 3, 3, 4, 5, 5, 6, 6, 7, 8, 8, 9 },
        { 0, 0, 1, 2, 2, 3, 4, 4, 5, 6, 6, 7, 8, 8, 9, 10 },
        { 0, 0, 1, 2, 3, 3, 4, 5, 6, 6, 7, 8, 9, 9, 10, 11 },
        { 0, 0, 1, 2, 3, 4, 4, 5, 6, 7, 8, 8, 9, 11, 11, 12 },
        { 0, 0, 1, 2, 3, 4, 5, 6, 7, 7, 8, 9, 10, 11, 12, 13 },
        { 0, 0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14 },
        { 0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15 } };
    private static readonly byte[,] Vol35 = new byte[16, 16] {
        { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
        { 0, 0, 0, 0, 0, 0, 0, 0, 1, 1, 1, 1, 1, 1, 1, 1 },
        { 0, 0, 0, 0, 1, 1, 1, 1, 1, 1, 1, 1, 2, 2, 2, 2 },
        { 0, 0, 0, 1, 1, 1, 1, 1, 2, 2, 2, 2, 2, 3, 3, 3 },
        { 0, 0, 1, 1, 1, 1, 2, 2, 2, 2, 3, 3, 3, 3, 4, 4 },
        { 0, 0, 1, 1, 1, 2, 2, 2, 3, 3, 3, 4, 4, 4, 5, 5 },
        { 0, 0, 1, 1, 2, 2, 2, 3, 3, 4, 4, 4, 5, 5, 6, 6 },
        { 0, 0, 1, 1, 2, 2, 3, 3, 4, 4, 5, 5, 6, 6, 7, 7 },
        { 0, 1, 1, 2, 2, 3, 3, 4, 4, 5, 5, 6, 6, 7, 7, 8 },
        { 0, 1, 1, 2, 2, 3, 4, 4, 5, 5, 6, 7, 7, 8, 8, 9 },
        { 0, 1, 1, 2, 3, 3, 4, 5, 5, 6, 7, 7, 8, 9, 9, 10 },
        { 0, 1, 1, 2, 3, 4, 4, 5, 6, 7, 7, 8, 9, 10, 10, 11 },
        { 0, 1, 2, 2, 3, 4, 5, 6, 6, 7, 8, 9, 10, 10, 11, 12 },
        { 0, 1, 2, 3, 3, 4, 5, 6, 7, 8, 9, 10, 10, 11, 12, 13 },
        { 0, 1, 2, 3, 4, 5, 6, 7, 7, 8, 9, 10, 11, 12, 13, 14 },
        { 0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15 } };

    private static readonly ushort[] NotePt3334r = {
        0xC21,0xB73,0xACE,0xA33,0x9A0,0x916,0x893,0x818,0x7A4,0x736,0x6CE,0x66D,0x610,0x5B9,0x567,0x519,0x4D0,0x48B,0x449,0x40C,0x3D2,0x39B,0x367,0x336,
        0x308,0x2DC,0x2B3,0x28C,0x268,0x245,0x224,0x206,0x1E9,0x1CD,0x1B3,0x19B,0x184,0x16E,0x159,0x146,0x134,0x122,0x112,0x103,0x0F4,0x0E6,0x0D9,0x0CD,
        0x0C2,0x0B7,0x0AC,0x0A3,0x09A,0x091,0x089,0x081,0x07A,0x073,0x06C,0x066,0x061,0x05B,0x056,0x051,0x04D,0x048,0x044,0x040,0x03D,0x039,0x036,0x033,
        0x030,0x02D,0x02B,0x028,0x026,0x024,0x022,0x020,0x01E,0x01C,0x01B,0x019,0x018,0x016,0x015,0x014,0x013,0x012,0x011,0x010,0x00F,0x00E,0x00D,0x00C };
    private static readonly ushort[] NotePt3435 = {
        0xC22,0xB73,0xACF,0xA33,0x9A1,0x917,0x894,0x819,0x7A4,0x737,0x6CF,0x66D,0x611,0x5BA,0x567,0x51A,0x4D0,0x48B,0x44A,0x40C,0x3D2,0x39B,0x367,0x337,
        0x308,0x2DD,0x2B4,0x28D,0x268,0x246,0x225,0x206,0x1E9,0x1CE,0x1B4,0x19B,0x184,0x16E,0x15A,0x146,0x134,0x123,0x112,0x103,0x0F5,0x0E7,0x0DA,0x0CE,
        0x0C2,0x0B7,0x0AD,0x0A3,0x09A,0x091,0x089,0x082,0x07A,0x073,0x06D,0x067,0x061,0x05C,0x056,0x052,0x04D,0x049,0x045,0x041,0x03D,0x03A,0x036,0x033,
        0x031,0x02E,0x02B,0x029,0x027,0x024,0x022,0x020,0x01F,0x01D,0x01B,0x01A,0x018,0x017,0x016,0x014,0x013,0x012,0x011,0x010,0x00F,0x00E,0x00D,0x00C };
    private static readonly ushort[] NoteSt = {
        0xEF8,0xE10,0xD60,0xC80,0xBD8,0xB28,0xA88,0x9F0,0x960,0x8E0,0x858,0x7E0,0x77C,0x708,0x6B0,0x640,0x5EC,0x594,0x544,0x4F8,0x4B0,0x470,0x42C,0x3FD,
        0x3BE,0x384,0x358,0x320,0x2F6,0x2CA,0x2A2,0x27C,0x258,0x238,0x216,0x1F8,0x1DF,0x1C2,0x1AC,0x190,0x17B,0x165,0x151,0x13E,0x12C,0x11C,0x10A,0x0FC,
        0x0EF,0x0E1,0x0D6,0x0C8,0x0BD,0x0B2,0x0A8,0x09F,0x096,0x08E,0x085,0x07E,0x077,0x070,0x06B,0x064,0x05E,0x059,0x054,0x04F,0x04B,0x047,0x042,0x03F,
        0x03B,0x038,0x035,0x032,0x02F,0x02C,0x02A,0x027,0x025,0x023,0x021,0x01F,0x01D,0x01C,0x01A,0x019,0x017,0x016,0x015,0x013,0x012,0x011,0x010,0x00F };
    private static readonly ushort[] NoteAsm34r = {
        0xD3E,0xC80,0xBCC,0xB22,0xA82,0x9EC,0x95C,0x8D6,0x858,0x7E0,0x76E,0x704,0x69F,0x640,0x5E6,0x591,0x541,0x4F6,0x4AE,0x46B,0x42C,0x3F0,0x3B7,0x382,
        0x34F,0x320,0x2F3,0x2C8,0x2A1,0x27B,0x257,0x236,0x216,0x1F8,0x1DC,0x1C1,0x1A8,0x190,0x179,0x164,0x150,0x13D,0x12C,0x11B,0x10B,0x0FC,0x0EE,0x0E0,
        0x0D4,0x0C8,0x0BD,0x0B2,0x0A8,0x09F,0x096,0x08D,0x085,0x07E,0x077,0x070,0x06A,0x064,0x05E,0x059,0x054,0x050,0x04B,0x047,0x043,0x03F,0x03C,0x038,
        0x035,0x032,0x02F,0x02D,0x02A,0x028,0x026,0x024,0x022,0x020,0x01E,0x01D,0x01B,0x01A,0x019,0x018,0x015,0x014,0x013,0x012,0x011,0x010,0x00F,0x00E };
    private static readonly ushort[] NoteAsm3435 = {
        0xD10,0xC55,0xBA4,0xAFC,0xA5F,0x9CA,0x93D,0x8B8,0x83B,0x7C5,0x755,0x6EC,0x688,0x62A,0x5D2,0x57E,0x52F,0x4E5,0x49E,0x45C,0x41D,0x3E2,0x3AB,0x376,
        0x344,0x315,0x2E9,0x2BF,0x298,0x272,0x24F,0x22E,0x20F,0x1F1,0x1D5,0x1BB,0x1A2,0x18B,0x174,0x160,0x14C,0x139,0x128,0x117,0x107,0x0F9,0x0EB,0x0DD,
        0x0D1,0x0C5,0x0BA,0x0B0,0x0A6,0x09D,0x094,0x08C,0x084,0x07C,0x075,0x06F,0x069,0x063,0x05D,0x058,0x053,0x04E,0x04A,0x046,0x042,0x03E,0x03B,0x037,
        0x034,0x031,0x02F,0x02C,0x029,0x027,0x025,0x023,0x021,0x01F,0x01D,0x01C,0x01A,0x019,0x017,0x016,0x015,0x014,0x012,0x011,0x010,0x00F,0x00E,0x00D };
    private static readonly ushort[] NoteReal34r = {
        0xCDA,0xC22,0xB73,0xACF,0xA33,0x9A1,0x917,0x894,0x819,0x7A4,0x737,0x6CF,0x66D,0x611,0x5BA,0x567,0x51A,0x4D0,0x48B,0x44A,0x40C,0x3D2,0x39B,0x367,
        0x337,0x308,0x2DD,0x2B4,0x28D,0x268,0x246,0x225,0x206,0x1E9,0x1CE,0x1B4,0x19B,0x184,0x16E,0x15A,0x146,0x134,0x123,0x113,0x103,0x0F5,0x0E7,0x0DA,
        0x0CE,0x0C2,0x0B7,0x0AD,0x0A3,0x09A,0x091,0x089,0x082,0x07A,0x073,0x06D,0x067,0x061,0x05C,0x056,0x052,0x04D,0x049,0x045,0x041,0x03D,0x03A,0x036,
        0x033,0x031,0x02E,0x02B,0x029,0x027,0x024,0x022,0x020,0x01F,0x01D,0x01B,0x01A,0x018,0x017,0x016,0x014,0x013,0x012,0x011,0x010,0x00F,0x00E,0x00D };
    private static readonly ushort[] NoteReal3435 = {
        0xCDA,0xC22,0xB73,0xACF,0xA33,0x9A1,0x917,0x894,0x819,0x7A4,0x737,0x6CF,0x66D,0x611,0x5BA,0x567,0x51A,0x4D0,0x48B,0x44A,0x40C,0x3D2,0x39B,0x367,
        0x337,0x308,0x2DD,0x2B4,0x28D,0x268,0x246,0x225,0x206,0x1E9,0x1CE,0x1B4,0x19B,0x184,0x16E,0x15A,0x146,0x134,0x123,0x112,0x103,0x0F5,0x0E7,0x0DA,
        0x0CE,0x0C2,0x0B7,0x0AD,0x0A3,0x09A,0x091,0x089,0x082,0x07A,0x073,0x06D,0x067,0x061,0x05C,0x056,0x052,0x04D,0x049,0x045,0x041,0x03D,0x03A,0x036,
        0x033,0x031,0x02E,0x02B,0x029,0x027,0x024,0x022,0x020,0x01F,0x01D,0x01B,0x01A,0x018,0x017,0x016,0x014,0x013,0x012,0x011,0x010,0x00F,0x00E,0x00D };

    private sealed class Chan
    {
        public ushort AddressInPattern, OrnamentPointer, SamplePointer, Ton;
        public byte LoopOrnamentPosition, OrnamentLength, PositionInOrnament, LoopSamplePosition, SampleLength, PositionInSample, Volume, NumberOfNotesToSkip, Note, SlideToNote, Amplitude;
        public bool EnvelopeEnabled, Enabled, SimpleGliss;
        public short CurrentAmplitudeSliding, CurrentNoiseSliding, CurrentEnvelopeSliding, TonSlideCount, CurrentOnOff, OnOffDelay, OffOnDelay, TonSlideDelay, CurrentTonSliding, TonAccumulator, TonSlideStep, TonDelta;
        public sbyte NoteSkipCounter;
    }

    /// <summary>원본 PlConsts[ch] + PlParams[ch]: 칩 하나.</summary>
    public sealed class Chip
    {
        public readonly byte[] Ram = new byte[65536];
        public uint TickCounter;
        public byte Ts = 0x20, Version = 6;
        public int Length;
        // PT3_Parameters
        public ushort EnvBase;
        public short CurEnvSlide, EnvSlideAdd;
        public sbyte CurEnvDelay, EnvDelay;
        public byte NoiseBase, Delay, AddToNoise, DelayCounter, CurrentPosition;
        private readonly Chan[] c = { new Chan(), new Chan(), new Chan() };
        public readonly byte[] Ay = new byte[14];
        private byte tempMixer;
        private short addToEnv;

        private byte R(int a) { return Ram[a & 0xffff]; }
        private ushort W(int a) { return (ushort)(R(a) | R(a + 1) << 8); }
        private byte TonTableId { get { return Ram[99]; } }
        private byte NumberOfPositions { get { return Ram[101]; } set { Ram[101] = value; } }
        private byte LoopPosition { get { return Ram[102]; } }
        private ushort PatternsPointer { get { return W(103); } }
        private ushort SamplesPointer(int i) { return W(105 + 2 * i); }
        private ushort OrnamentsPointer(int i) { return W(169 + 2 * i); }
        private byte PositionList(int i) { return R(201 + i); }

        private ushort NoteFreq(int j)
        {
            j &= 0xff;
            ushort[] t;
            switch (TonTableId)
            {
                case 0: t = Version <= 3 ? NotePt3334r : NotePt3435; break;
                case 1: t = NoteSt; break;
                case 2: t = Version <= 3 ? NoteAsm34r : NoteAsm3435; break;
                default: t = Version <= 3 ? NoteReal34r : NoteReal3435; break;
            }
            return j < t.Length ? t[j] : (ushort)0;   // 원본: 표 밖은 정의 안 됨
        }

        private void Pattern(Chan ch)
        {
            bool quit = false;
            byte f1 = 0, f2 = 0, f3 = 0, f4 = 0, f5 = 0, f8 = 0, f9 = 0, counter = 0;
            int prNote = ch.Note, prSliding = ch.CurrentTonSliding;
            while (!quit)
            {
                byte op = R(ch.AddressInPattern);
                if (op >= 0xf0)
                {
                    ch.OrnamentPointer = OrnamentsPointer(op - 0xf0);
                    ch.LoopOrnamentPosition = R(ch.OrnamentPointer++);
                    ch.OrnamentLength = R(ch.OrnamentPointer++);
                    ch.PositionInOrnament = 0;
                    ch.SamplePointer = SamplesPointer(R(++ch.AddressInPattern) / 2);
                    ch.LoopSamplePosition = R(ch.SamplePointer++);
                    ch.SampleLength = R(ch.SamplePointer++);
                    ch.EnvelopeEnabled = false;
                }
                else if (op >= 0xd1)
                {
                    ch.SamplePointer = SamplesPointer(op - 0xd0);
                    ch.LoopSamplePosition = R(ch.SamplePointer++);
                    ch.SampleLength = R(ch.SamplePointer++);
                }
                else if (op == 0xd0) quit = true;
                else if (op >= 0xc1) ch.Volume = (byte)(op - 0xc0);
                else if (op == 0xc0)
                {
                    ch.PositionInSample = 0; ch.CurrentAmplitudeSliding = 0; ch.CurrentNoiseSliding = 0; ch.CurrentEnvelopeSliding = 0;
                    ch.PositionInOrnament = 0; ch.TonSlideCount = 0; ch.CurrentTonSliding = 0; ch.TonAccumulator = 0; ch.CurrentOnOff = 0;
                    ch.Enabled = false;
                    quit = true;
                }
                else if (op >= 0xb2)
                {
                    ch.EnvelopeEnabled = true;
                    Ay[13] = (byte)(op - 0xb1);
                    EnvBase = (ushort)(R(++ch.AddressInPattern) << 8 | (EnvBase & 0xff));
                    EnvBase = (ushort)((EnvBase & 0xff00) | R(++ch.AddressInPattern));
                    ch.PositionInOrnament = 0;
                    CurEnvSlide = 0; CurEnvDelay = 0;
                }
                else if (op == 0xb1) ch.NumberOfNotesToSkip = R(++ch.AddressInPattern);
                else if (op == 0xb0) { ch.EnvelopeEnabled = false; ch.PositionInOrnament = 0; }
                else if (op >= 0x50)
                {
                    ch.Note = (byte)(op - 0x50);
                    ch.PositionInSample = 0; ch.CurrentAmplitudeSliding = 0; ch.CurrentNoiseSliding = 0; ch.CurrentEnvelopeSliding = 0;
                    ch.PositionInOrnament = 0; ch.TonSlideCount = 0; ch.CurrentTonSliding = 0; ch.TonAccumulator = 0; ch.CurrentOnOff = 0;
                    ch.Enabled = true;
                    quit = true;
                }
                else if (op >= 0x40)
                {
                    ch.OrnamentPointer = OrnamentsPointer(op - 0x40);
                    ch.LoopOrnamentPosition = R(ch.OrnamentPointer++);
                    ch.OrnamentLength = R(ch.OrnamentPointer++);
                    ch.PositionInOrnament = 0;
                }
                else if (op >= 0x20) NoiseBase = (byte)(op - 0x20);
                else if (op >= 0x11)
                {
                    Ay[13] = (byte)(op - 0x10);
                    EnvBase = (ushort)(R(++ch.AddressInPattern) << 8 | (EnvBase & 0xff));
                    EnvBase = (ushort)((EnvBase & 0xff00) | R(++ch.AddressInPattern));
                    CurEnvSlide = 0; CurEnvDelay = 0;
                    ch.EnvelopeEnabled = true;
                    ch.SamplePointer = SamplesPointer(R(++ch.AddressInPattern) / 2);
                    ch.LoopSamplePosition = R(ch.SamplePointer++);
                    ch.SampleLength = R(ch.SamplePointer++);
                    ch.PositionInOrnament = 0;
                }
                else if (op == 0x10)
                {
                    ch.EnvelopeEnabled = false;
                    ch.SamplePointer = SamplesPointer(R(++ch.AddressInPattern) / 2);
                    ch.LoopSamplePosition = R(ch.SamplePointer++);
                    ch.SampleLength = R(ch.SamplePointer++);
                    ch.PositionInOrnament = 0;
                }
                else if (op == 9) f9 = ++counter;
                else if (op == 8) f8 = ++counter;
                else if (op == 5) f5 = ++counter;
                else if (op == 4) f4 = ++counter;
                else if (op == 3) f3 = ++counter;
                else if (op == 2) f2 = ++counter;
                else if (op == 1) f1 = ++counter;
                ch.AddressInPattern++;
            }
            while (counter > 0)
            {
                if (counter == f1)
                {
                    ch.TonSlideDelay = R(ch.AddressInPattern++);
                    ch.TonSlideCount = ch.TonSlideDelay;
                    ch.TonSlideStep = (short)W(ch.AddressInPattern);
                    ch.SimpleGliss = true;
                    ch.CurrentOnOff = 0;
                    if (ch.TonSlideCount == 0 && Version >= 7) ch.TonSlideCount++;
                    ch.AddressInPattern += 2;
                }
                else if (counter == f2)
                {
                    ch.SimpleGliss = false;
                    ch.CurrentOnOff = 0;
                    ch.TonSlideDelay = R(ch.AddressInPattern++);
                    ch.TonSlideCount = ch.TonSlideDelay;
                    ch.TonSlideStep = (short)Math.Abs((int)(short)W(ch.AddressInPattern + 2));
                    ch.TonDelta = (short)(NoteFreq(ch.Note) - NoteFreq(prNote));
                    ch.SlideToNote = ch.Note;
                    ch.Note = (byte)prNote;
                    if (Version >= 6) ch.CurrentTonSliding = (short)prSliding;
                    if (ch.TonDelta - ch.CurrentTonSliding < 0) ch.TonSlideStep = (short)-ch.TonSlideStep;
                    ch.AddressInPattern += 4;
                }
                else if (counter == f3) ch.PositionInSample = R(ch.AddressInPattern++);
                else if (counter == f4) ch.PositionInOrnament = R(ch.AddressInPattern++);
                else if (counter == f5)
                {
                    ch.OnOffDelay = R(ch.AddressInPattern++);
                    ch.OffOnDelay = R(ch.AddressInPattern++);
                    ch.CurrentOnOff = ch.OnOffDelay;
                    ch.TonSlideCount = 0;
                    ch.CurrentTonSliding = 0;
                }
                else if (counter == f8)
                {
                    EnvDelay = (sbyte)R(ch.AddressInPattern++);
                    CurEnvDelay = EnvDelay;
                    EnvSlideAdd = (short)W(ch.AddressInPattern);
                    ch.AddressInPattern += 2;
                }
                else if (counter == f9) Delay = R(ch.AddressInPattern++);
                counter--;
            }
            ch.NoteSkipCounter = (sbyte)ch.NumberOfNotesToSkip;
        }

        private void Change(Chan ch)
        {
            if (ch.Enabled)
            {
                int sp = ch.SamplePointer + ch.PositionInSample * 4;
                ch.Ton = W(sp + 2);
                ch.Ton = (ushort)(ch.Ton + ch.TonAccumulator);
                byte b0 = R(sp), b1 = R(sp + 1);
                if ((b1 & 0x40) != 0) ch.TonAccumulator = (short)ch.Ton;
                byte j = (byte)(ch.Note + R(ch.OrnamentPointer + ch.PositionInOrnament));
                if (j >= 128) j = 0; else if (j > 95) j = 95;
                short w = (short)NoteFreq(j);
                ch.Ton = (ushort)((ch.Ton + ch.CurrentTonSliding + w) & 0xfff);
                if (ch.TonSlideCount > 0)
                {
                    ch.TonSlideCount--;
                    if (ch.TonSlideCount == 0)
                    {
                        ch.CurrentTonSliding += ch.TonSlideStep;
                        ch.TonSlideCount = ch.TonSlideDelay;
                        if (!ch.SimpleGliss && ((ch.TonSlideStep < 0 && ch.CurrentTonSliding <= ch.TonDelta) || (ch.TonSlideStep >= 0 && ch.CurrentTonSliding >= ch.TonDelta)))
                        {
                            ch.Note = ch.SlideToNote;
                            ch.TonSlideCount = 0;
                            ch.CurrentTonSliding = 0;
                        }
                    }
                }
                ch.Amplitude = (byte)(b1 & 15);
                if ((b0 & 0x80) != 0)
                {
                    if ((b0 & 0x40) != 0) { if (ch.CurrentAmplitudeSliding < 15) ch.CurrentAmplitudeSliding++; }
                    else if (ch.CurrentAmplitudeSliding > -15) ch.CurrentAmplitudeSliding--;
                }
                ch.Amplitude = (byte)(ch.Amplitude + ch.CurrentAmplitudeSliding);
                if (ch.Amplitude >= 128) ch.Amplitude = 0;
                else if (ch.Amplitude > 15) ch.Amplitude = 15;
                ch.Amplitude = Version <= 4 ? Vol3334[ch.Volume & 15, ch.Amplitude] : Vol35[ch.Volume & 15, ch.Amplitude];
                if ((b0 & 1) == 0 && ch.EnvelopeEnabled) ch.Amplitude |= 0x10;
                if ((b1 & 0x80) != 0)
                {
                    // 원본 우선순위 그대로: (b0>>1) | (0xF0 + 미끄럼), (b0>>1) & (0x0f + 미끄럼)
                    j = (b0 & 0x20) != 0 ? (byte)((b0 >> 1) | (0xF0 + ch.CurrentEnvelopeSliding)) : (byte)((b0 >> 1) & (0x0f + ch.CurrentEnvelopeSliding));
                    if ((b1 & 0x20) != 0) ch.CurrentEnvelopeSliding = j;
                    addToEnv += j;
                }
                else
                {
                    AddToNoise = (byte)((b0 >> 1) + ch.CurrentNoiseSliding);
                    if ((b1 & 0x20) != 0) ch.CurrentNoiseSliding = AddToNoise;
                }
                tempMixer = (byte)(((b1 >> 1) & 0x48) | tempMixer);
                ch.PositionInSample++;
                if (ch.PositionInSample >= ch.SampleLength) ch.PositionInSample = ch.LoopSamplePosition;
                ch.PositionInOrnament++;
                if (ch.PositionInOrnament >= ch.OrnamentLength) ch.PositionInOrnament = ch.LoopOrnamentPosition;
            }
            else ch.Amplitude = 0;
            tempMixer >>= 1;
            if (ch.CurrentOnOff > 0)
            {
                ch.CurrentOnOff--;
                if (ch.CurrentOnOff == 0)
                {
                    ch.Enabled = !ch.Enabled;
                    ch.CurrentOnOff = ch.Enabled ? ch.OnOffDelay : ch.OffOnDelay;
                }
            }
        }

        /// <summary>원본 func_play_tick: 한 프레임. 되돌아가면 true.</summary>
        public bool Tick()
        {
            bool ret = false;
            Ay[13] = 0xff;
            DelayCounter--;
            if (DelayCounter == 0)
            {
                c[0].NoteSkipCounter--;
                if (c[0].NoteSkipCounter == 0)
                {
                    if (R(c[0].AddressInPattern) == 0)
                    {
                        CurrentPosition++;
                        if (CurrentPosition == NumberOfPositions) { CurrentPosition = LoopPosition; ret = true; }
                        int i = PositionList(CurrentPosition);
                        if (Ts != 0x20) i = Ts * 3 - 3 - i;
                        for (int k = 0; k < 3; k++) c[k].AddressInPattern = W(PatternsPointer + (i + k) * 2);
                        NoiseBase = 0;
                    }
                    Pattern(c[0]);
                }
                for (int k = 1; k < 3; k++)
                {
                    c[k].NoteSkipCounter--;
                    if (c[k].NoteSkipCounter == 0) Pattern(c[k]);
                }
                DelayCounter = Delay;
            }
            addToEnv = 0;
            tempMixer = 0;
            Change(c[0]); Change(c[1]); Change(c[2]);
            Ay[0] = (byte)c[0].Ton; Ay[1] = (byte)(c[0].Ton >> 8);
            Ay[2] = (byte)c[1].Ton; Ay[3] = (byte)(c[1].Ton >> 8);
            Ay[4] = (byte)c[2].Ton; Ay[5] = (byte)(c[2].Ton >> 8);
            Ay[6] = (byte)((NoiseBase + AddToNoise) & 0x1f);
            Ay[7] = tempMixer;
            Ay[8] = c[0].Amplitude; Ay[9] = c[1].Amplitude; Ay[10] = c[2].Amplitude;
            ushort env = (ushort)(EnvBase + addToEnv + CurEnvSlide);
            Ay[11] = (byte)env; Ay[12] = (byte)(env >> 8);
            if (CurEnvDelay > 0)
            {
                CurEnvDelay--;
                if (CurEnvDelay == 0) { CurEnvDelay = EnvDelay; CurEnvSlide += EnvSlideAdd; }
            }
            TickCounter++;
            return ret;
        }

        /// <summary>원본 func_setup_music의 칩마다 부분 (판 · 위치 수 · 첫 패턴 · 채널 처음값). 위치 목록이 맞지 않으면 false.</summary>
        public bool Setup(int length)
        {
            Length = length;
            Version = 6;
            Ts = 0x20;
            if (Ram[13] >= '0' && Ram[13] <= '9') Version = (byte)(Ram[13] - '0');
            TickCounter = 0;
            int i = 0;
            while (i < length && PositionList(i) != 255) i++;
            if (i >= 65535 - 201) return false;
            NumberOfPositions = (byte)(i > 255 ? 255 : i);
            Restart();
            return true;
        }

        /// <summary>원본 func_restart_music.</summary>
        public void Restart()
        {
            DelayCounter = 1; Delay = Ram[100]; NoiseBase = 0; AddToNoise = 0; CurEnvSlide = 0; CurEnvDelay = 0; EnvBase = 0; CurrentPosition = 0;
            int i = PositionList(0);
            if (Ts != 0x20) i = Ts * 3 - 3 - i;
            for (int k = 0; k < 3; k++)
            {
                var x = c[k];
                x.AddressInPattern = W(PatternsPointer + (i + k) * 2);
                x.OrnamentPointer = OrnamentsPointer(0);
                x.LoopOrnamentPosition = R(x.OrnamentPointer++);
                x.OrnamentLength = R(x.OrnamentPointer++);
                x.SamplePointer = SamplesPointer(1);
                x.LoopSamplePosition = R(x.SamplePointer++);
                x.SampleLength = R(x.SamplePointer++);
                x.Volume = 15; x.NoteSkipCounter = 1; x.Enabled = false; x.EnvelopeEnabled = false; x.Note = 0; x.Ton = 0;
            }
        }

        /// <summary>깊은 복사 (원본 memcpy(&PlConsts[ch+1], &PlConsts[ch]) — 재생 상태는 PlParams라 처음값).</summary>
        public Chip CopyConsts()
        {
            var n = new Chip();
            Array.Copy(Ram, n.Ram, Ram.Length);
            n.TickCounter = TickCounter; n.Ts = Ts; n.Version = Version; n.Length = Length;
            return n;
        }
    }

    /// <summary>원본 func_setup_music: 칩들 (터보사운드면 둘 · 셋). 맞지 않으면 null.</summary>
    public static List<Chip> Setup(byte[] music)
    {
        if (music == null || music.Length < 202 || music.Length > 65536) return null;
        int n = music.Length;
        string tsid = n >= 4 ? Encoding.ASCII.GetString(music, n - 4, 4) : "";
        int U16(int at) { return at >= 0 && at + 1 < n ? music[at] | music[at + 1] << 8 : 0; }
        int size0 = U16(n - 22 + 4), size1 = U16(n - 22 + 10), size2 = U16(n - 22 + 16);
        var chips = new Chip[4];
        for (int i = 0; i < 4; i++) chips[i] = new Chip();
        int ts = 1;
        void Copy(Chip c, int at, int len) { len = Math.Max(0, Math.Min(len, Math.Min(n - at, 65536))); if (at >= 0 && at < n) Array.Copy(music, at, c.Ram, 0, len); }
        if (tsid == "03TS") { Copy(chips[0], 0, size0); Copy(chips[1], size0, size1); Copy(chips[2], size0 + size1, size2); ts = 3; }
        else if (tsid == "02TS") { Copy(chips[0], 0, size1); Copy(chips[1], size1, size2); ts = 2; }
        else Copy(chips[0], 0, n);
        int extra = 0;
        for (int ich = 1; ich <= ts; ich++)
        {
            int ch = ich - 1;
            int length = ts == 3 ? (ich == 1 ? size0 : ich == 2 ? size1 : size2) : ts == 2 ? (ich == 1 ? size1 : size2) : n;
            var c = chips[ch];
            Chip second = null;
            int tss = c.Ram[98];
            if (tss != 0x20 && ts == 1)
            {
                // 원본: 위치 수를 세기 전에 다음 칩 자리로 복사, 그 칩 TS = tss (libpt3 · modizer는 칩 수를 늘리지 않아 내지 않음 — 여기서는 func_restart_music으로 세워 냄)
                c.Version = (byte)(c.Ram[13] >= '0' && c.Ram[13] <= '9' ? c.Ram[13] - '0' : 6);
                second = c.CopyConsts();
                second.Ts = (byte)tss;
            }
            if (!c.Setup(length)) return null;
            if (second != null) { second.Restart(); chips[ch + 1] = second; extra = 1; }
        }
        var l = new List<Chip>();
        for (int i = 0; i < ts + extra; i++) l.Add(chips[i]);
        return l;
    }

    /// <summary>PT3 머리 (곡 이름 · 판 · 만든이).</summary>
    public static (string title, string author, int version) Info(byte[] music)
    {
        string head = Encoding.Latin1.GetString(music, 0, Math.Min(99, music.Length));
        string title = "", author = "";
        // "ProTracker 3.x compilation of " + 32 이름 + " by " + 32 만든이
        int of = head.IndexOf("compilation of ", StringComparison.Ordinal);
        if (of >= 0 && head.Length >= of + 15 + 32)
        {
            title = head.Substring(of + 15, 32).Trim();
            int by = of + 15 + 32;
            if (head.Length > by + 4) author = head.Substring(by + 4, Math.Min(32, head.Length - by - 4)).Trim();
        }
        int ver = music.Length > 13 && music[13] >= '0' && music[13] <= '9' ? music[13] - '0' : 6;
        return (title, author, ver);
    }

    public static VgmSong Load(string path)
    {
        var data = File.ReadAllBytes(path);
        var v = Render(data, Path.GetFileNameWithoutExtension(path));
        v.FilePath = path;
        return v;
    }

    /// <summary>곡 → VGM (AY 하나 또는 둘). 처음 되돌아갈 때까지 + 되돌아간 자리를 루프로.</summary>
    public static VgmSong Render(byte[] data, string name)
    {
        var chips = Setup(data) ?? throw new InvalidDataException("PT3 곡이 아닙니다.");
        int nchips = Math.Min(2, chips.Count);
        var info = Info(data);
        var frames = new List<byte[]>();
        int loopFrame = -1, maxFrames = (int)(MaxSeconds * 50);
        // 되돌아갈 위치가 처음 시작한 프레임 = 루프 자리 (위치가 바뀐 틱에서 본다)
        var first = chips[0];
        byte lastPos = first.CurrentPosition;
        if (first.Ram[102] == 0) loopFrame = 0;
        while (frames.Count < maxFrames)
        {
            bool end = first.Tick();
            for (int k = 1; k < nchips; k++) chips[k].Tick();
            if (end) break;
            if (loopFrame < 0 && first.CurrentPosition != lastPos && first.CurrentPosition == first.Ram[102]) loopFrame = frames.Count;
            lastPos = first.CurrentPosition;
            var f = new byte[16 * nchips];
            for (int k = 0; k < nchips; k++) Array.Copy(chips[k].Ay, 0, f, 16 * k, 14);
            frames.Add(f);
        }
        var w = new VgmWriter { System = "ZX Spectrum (PT3" + (nchips > 1 ? ", TurboSound" : "") + ")", Title = info.title.Length > 0 ? info.title : name, Author = info.author, Notes = "Pro Tracker 3." + info.version };
        w.SetClock(VgmWriter.ClockAy8910, Clock, nchips > 1 ? 0x40000000u : 0u);
        w.SetHeaderByte(0x78, 0x00);
        w.SetHeaderByte(0x79, 0x01);
        var last = new int[2, 14];
        for (int k = 0; k < 2; k++) for (int r = 0; r < 14; r++) last[k, r] = -1;
        for (int fi = 0; fi < frames.Count; fi++)
        {
            if (fi == loopFrame) { w.MarkLoop(); for (int k = 0; k < 2; k++) for (int r = 0; r < 14; r++) last[k, r] = -1; }
            for (int k = 0; k < nchips; k++)
                for (int r = 0; r < 14; r++)
                {
                    int val = frames[fi][16 * k + r];
                    if (r == 13) { if (val == 0xff) continue; }
                    else if (val == last[k, r]) continue;
                    last[k, r] = val;
                    w.Write(0xA0, r | (k << 7), val);
                }
            w.Wait(882);
        }
        var song = VgmFormat.Read(w.ToArray());
        song.TitleEn = w.Title;
        song.AuthorEn = info.author;
        song.SourceFormat = "PT3 (Pro Tracker 3." + info.version + ")" + (nchips > 1 ? " · TurboSound AY ×2" : "") + " · " + frames.Count + " 프레임" + (loopFrame >= 0 ? " · 루프" : "");
        return song;
    }

    /// <summary>시험용: 기준 프로그램 (tests/refharness/pt3_harness.c)과 같은 기록 — 프레임마다 칩마다 "f 칩 r0 … r13" (16진).</summary>
    public static string Trace(byte[] data, int frames)
    {
        var chips = Setup(data);
        if (chips == null) return "fail\n";
        var sb = new StringBuilder();
        for (int f = 0; f < frames; f++)
            for (int k = 0; k < chips.Count; k++)
            {
                bool end = chips[k].Tick();
                sb.Append(f).Append(' ').Append(k).Append(end ? " *" : "");
                foreach (var b in chips[k].Ay) sb.Append(' ').Append(b.ToString("x2"));
                sb.Append('\n');
            }
        return sb.ToString();
    }
}
