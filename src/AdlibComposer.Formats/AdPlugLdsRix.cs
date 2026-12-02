using System;
using System.IO;

namespace AdlibComposer.Formats;

// AdPlug lds.cpp (Simon Peter) · rix.cpp (BSPAL) — LGPL 2.1을 옮긴 것 (이 파일도 LGPL 2.1).

/// <summary>LDS / LD0 (LOUDNESS Sound System, Andras Molnar). AdPlug lds.cpp. LD0 = MIDI 칸이 없는 옛 판.</summary>
public sealed class LdsPlayer : OplPlayer
{
    private static readonly ushort[] Frequency =
    {
        343, 344, 345, 347, 348, 349, 350, 352, 353, 354, 356, 357, 358,
        359, 361, 362, 363, 365, 366, 367, 369, 370, 371, 373, 374, 375,
        377, 378, 379, 381, 382, 384, 385, 386, 388, 389, 391, 392, 393,
        395, 396, 398, 399, 401, 402, 403, 405, 406, 408, 409, 411, 412,
        414, 415, 417, 418, 420, 421, 423, 424, 426, 427, 429, 430, 432,
        434, 435, 437, 438, 440, 442, 443, 445, 446, 448, 450, 451, 453,
        454, 456, 458, 459, 461, 463, 464, 466, 468, 469, 471, 473, 475,
        476, 478, 480, 481, 483, 485, 487, 488, 490, 492, 494, 496, 497,
        499, 501, 503, 505, 506, 508, 510, 512, 514, 516, 518, 519, 521,
        523, 525, 527, 529, 531, 533, 535, 537, 538, 540, 542, 544, 546,
        548, 550, 552, 554, 556, 558, 560, 562, 564, 566, 568, 571, 573,
        575, 577, 579, 581, 583, 585, 587, 589, 591, 594, 596, 598, 600,
        602, 604, 607, 609, 611, 613, 615, 618, 620, 622, 624, 627, 629,
        631, 633, 636, 638, 640, 643, 645, 647, 650, 652, 654, 657, 659,
        662, 664, 666, 669, 671, 674, 676, 678, 681, 683
    };
    private static readonly byte[] VibTab =
    {
        0, 13, 25, 37, 50, 62, 74, 86, 98, 109, 120, 131, 142, 152, 162,
        171, 180, 189, 197, 205, 212, 219, 225, 231, 236, 240, 244, 247,
        250, 252, 254, 255, 255, 255, 254, 252, 250, 247, 244, 240, 236,
        231, 225, 219, 212, 205, 197, 189, 180, 171, 162, 152, 142, 131,
        120, 109, 98, 86, 74, 62, 50, 37, 25, 13
    };
    private static readonly byte[] TremTab =
    {
        0, 0, 1, 1, 2, 4, 5, 7, 10, 12, 15, 18, 21, 25, 29, 33, 37, 42, 47,
        52, 57, 62, 67, 73, 79, 85, 90, 97, 103, 109, 115, 121, 128, 134,
        140, 146, 152, 158, 165, 170, 176, 182, 188, 193, 198, 203, 208,
        213, 218, 222, 226, 230, 234, 237, 240, 243, 245, 248, 250, 251,
        253, 254, 254, 255, 255, 255, 254, 254, 253, 251, 250, 248, 245,
        243, 240, 237, 234, 230, 226, 222, 218, 213, 208, 203, 198, 193,
        188, 182, 176, 170, 165, 158, 152, 146, 140, 134, 127, 121, 115,
        109, 103, 97, 90, 85, 79, 73, 67, 62, 57, 52, 47, 42, 37, 33, 29,
        25, 21, 18, 15, 12, 10, 7, 5, 4, 2, 1, 1, 0
    };
    private static readonly byte[] OpTable = { 0x00, 0x01, 0x02, 0x08, 0x09, 0x0a, 0x10, 0x11, 0x12 };
    private const int MaxSound = 0x3f, MaxPos = 0xff;

    private sealed class SoundBank
    {
        public byte mod_misc, mod_vol, mod_ad, mod_sr, mod_wave, car_misc, car_vol, car_ad, car_sr, car_wave, feedback, keyoff,
            portamento, glide, finetune, vibrato, vibdelay, mod_trem, car_trem, tremwait, arpeggio;
        public readonly byte[] arp_tab = new byte[12];
    }

    private sealed class Channel
    {
        public ushort gototune, lasttune, packpos;
        public byte finetune, glideto, portspeed, nextvol, volmod, volcar, vibwait, vibspeed, vibrate, trmstay, trmwait, trmspeed, trmrate, trmcount,
            trcwait, trcspeed, trcrate, trccount, arp_size, arp_speed, keycount, vibcount, arp_pos, arp_count, packwait;
        public readonly byte[] arp_tab = new byte[12];
        public byte cheatDelay, cheatSound;
        public ushort cheatHigh;
    }

    private SoundBank[] soundbank = new SoundBank[0];
    private readonly SoundBank emptySound = new SoundBank();
    private readonly Channel[] channel = new Channel[9];
    private ushort[] posPat = new ushort[0];
    private byte[] posTrans = new byte[0];
    private ushort[] patterns = new ushort[0];
    private readonly byte[] fmchip = new byte[256];
    private readonly byte[] chandelay = new byte[9];
    private byte jumping, fadeonoff, allvolume, hardfade, tempo_now, pattplay, tempo, regbd, mode, pattlen;
    private ushort posplay, jumppos, speed;
    private bool playing, songlooped;
    private int numpatch, numposi, mainvolume;

    /// <summary>true = LD0 (패치에 MIDI 칸 6바이트 없음). <see cref="AdPlugFormats"/>가 확장자로 정한다.</summary>
    public bool NoMidi;

    public override string TypeName { get { return "LOUDNESS Sound System"; } }
    public override float Refresh { get { return 1193182.0f / speed; } }

    public override void Load(byte[] data)
    {
        var f = new AdPlugReader(data);
        mode = (byte)f.Byte();
        if (mode > 2) throw new InvalidDataException("LDS 파일이 아닙니다 (mode " + mode + ").");
        speed = (ushort)f.Int(2);
        tempo = (byte)f.Byte();
        pattlen = (byte)f.Byte();
        for (int i = 0; i < 9; i++) chandelay[i] = (byte)f.Byte();
        regbd = (byte)f.Byte();
        numpatch = (int)f.Int(2);
        soundbank = new SoundBank[numpatch];
        for (int i = 0; i < numpatch; i++)
        {
            var sb = soundbank[i] = new SoundBank();
            sb.mod_misc = (byte)f.Byte(); sb.mod_vol = (byte)f.Byte(); sb.mod_ad = (byte)f.Byte(); sb.mod_sr = (byte)f.Byte();
            sb.mod_wave = (byte)f.Byte(); sb.car_misc = (byte)f.Byte(); sb.car_vol = (byte)f.Byte(); sb.car_ad = (byte)f.Byte();
            sb.car_sr = (byte)f.Byte(); sb.car_wave = (byte)f.Byte(); sb.feedback = (byte)f.Byte(); sb.keyoff = (byte)f.Byte();
            sb.portamento = (byte)f.Byte(); sb.glide = (byte)f.Byte(); sb.finetune = (byte)f.Byte(); sb.vibrato = (byte)f.Byte();
            sb.vibdelay = (byte)f.Byte(); sb.mod_trem = (byte)f.Byte(); sb.car_trem = (byte)f.Byte(); sb.tremwait = (byte)f.Byte();
            sb.arpeggio = (byte)f.Byte();
            for (int j = 0; j < 12; j++) sb.arp_tab[j] = (byte)f.Byte();
            f.Ignore(2 + 2 + 1 + 2);              // start · size · fms · transp
            if (!NoMidi) f.Ignore(6);             // midinst · midvelo · midkey · midtrans · middum1 · middum2
        }
        numposi = (int)f.Int(2);
        posPat = new ushort[9 * numposi];
        posTrans = new byte[9 * numposi];
        for (int i = 0; i < numposi; i++)
            for (int j = 0; j < 9; j++)
            {
                posPat[i * 9 + j] = (ushort)(f.Int(2) / 2);
                posTrans[i * 9 + j] = (byte)f.Byte();
            }
        f.Ignore(2);
        if (f.Error) throw new InvalidDataException("LDS 파일이 잘렸습니다.");
        int psize = Math.Max(0, (data.Length - f.Pos) / 2);
        patterns = new ushort[psize];
        for (int i = 0; i < psize; i++) patterns[i] = (ushort)f.Int(2);
        Rewind(0);
    }

    private SoundBank Sound(int n) { return n >= 0 && n < soundbank.Length ? soundbank[n] : emptySound; }

    public override bool Update()
    {
        if (!playing) return false;

        if (fadeonoff != 0)
        {
            if (fadeonoff <= 128)
            {
                if (allvolume > fadeonoff || allvolume == 0) allvolume = (byte)(allvolume - fadeonoff);
                else
                {
                    allvolume = 1;
                    fadeonoff = 0;
                    if (hardfade != 0)
                    {
                        playing = false;
                        hardfade = 0;
                        for (int i = 0; i < 9; i++) channel[i].keycount = 1;
                    }
                }
            }
            else
            {
                if (((allvolume + (0x100 - fadeonoff)) & 0xff) <= mainvolume) allvolume = (byte)(allvolume + 0x100 - fadeonoff);
                else { allvolume = (byte)mainvolume; fadeonoff = 0; }
            }
        }

        for (int chan = 0; chan < 9; chan++)
        {
            var c = channel[chan];
            if (c.cheatDelay != 0)
                if (--c.cheatDelay == 0) PlaySound(c.cheatSound, chan, c.cheatHigh);
        }

        if (tempo_now == 0)
        {
            bool vbreak = false;
            for (int chan = 0; chan < 9; chan++)
            {
                var c = channel[chan];
                if (c.packwait == 0)
                {
                    int pi = posplay * 9 + chan;
                    ushort patnum = pi < posPat.Length ? posPat[pi] : (ushort)0;
                    byte transpose = pi < posTrans.Length ? posTrans[pi] : (byte)0;
                    ushort comword = patnum + c.packpos < patterns.Length ? patterns[patnum + c.packpos] : (ushort)0x8001;
                    byte comhi = (byte)(comword >> 8), comlo = (byte)comword;
                    if (comword != 0)
                    {
                        if (comhi == 0x80) c.packwait = comlo;
                        else if (comhi >= 0x80)
                        {
                            switch (comhi)
                            {
                                case 0xff:
                                    c.volcar = (byte)((((c.volcar & 0x3f) * comlo) >> 6) & 0x3f);
                                    if ((fmchip[0xc0 + chan] & 1) != 0) c.volmod = (byte)((((c.volmod & 0x3f) * comlo) >> 6) & 0x3f);
                                    break;
                                case 0xfe: tempo = (byte)(comword & 0x3f); break;
                                case 0xfd: c.nextvol = comlo; break;
                                case 0xfc: playing = false; break;
                                case 0xfb: c.keycount = 1; break;
                                case 0xfa: vbreak = true; jumppos = (ushort)((posplay + 1) & MaxPos); break;
                                case 0xf9:
                                    vbreak = true;
                                    jumppos = (ushort)(comlo & MaxPos);
                                    jumping = 1;
                                    if (jumppos < posplay) songlooped = true;
                                    break;
                                case 0xf8: c.lasttune = 0; break;
                                case 0xf7:
                                    c.vibwait = 0;
                                    c.vibspeed = (byte)((comlo >> 4) + 2);
                                    c.vibrate = (byte)((comlo & 15) + 1);
                                    break;
                                case 0xf6: c.glideto = comlo; break;
                                case 0xf5: c.finetune = comlo; break;
                                case 0xf4:
                                    if (hardfade == 0) { allvolume = comlo; mainvolume = comlo; fadeonoff = 0; }
                                    break;
                                case 0xf3: if (hardfade == 0) fadeonoff = comlo; break;
                                case 0xf2: c.trmstay = comlo; break;
                                case 0xf1:
                                case 0xf0: break;   // MIDI (재생 안 함)
                                default:
                                    if (comhi < 0xa0) c.glideto = (byte)(comhi & 0x1f);
                                    break;
                            }
                        }
                        else
                        {
                            int transp = transpose & 127;
                            if ((transpose & 64) != 0) transp |= 128;
                            transp = (sbyte)(byte)transp;
                            byte sound;
                            ushort high;
                            if ((transpose & 128) != 0) { sound = (byte)((comlo + transp) & MaxSound); high = (ushort)(comhi << 4); }
                            else { sound = (byte)(comlo & MaxSound); high = (ushort)((comhi + transp) << 4); }
                            if (chandelay[chan] == 0) PlaySound(sound, chan, high);
                            else { c.cheatDelay = chandelay[chan]; c.cheatSound = sound; c.cheatHigh = high; }
                        }
                    }
                    c.packpos++;
                }
                else c.packwait--;
            }

            tempo_now = tempo;
            pattplay++;
            if (vbreak)
            {
                pattplay = 0;
                for (int i = 0; i < 9; i++) { channel[i].packpos = 0; channel[i].packwait = 0; }
                posplay = jumppos;
            }
            else if (pattplay >= pattlen)
            {
                pattplay = 0;
                for (int i = 0; i < 9; i++) { channel[i].packpos = 0; channel[i].packwait = 0; }
                posplay = (ushort)((posplay + 1) & MaxPos);
            }
        }
        else tempo_now--;

        for (int chan = 0; chan < 9; chan++)
        {
            var c = channel[chan];
            int regnum = OpTable[chan];
            if (c.keycount > 0)
            {
                if (c.keycount == 1) SetRegsAdv(0xb0 + chan, 0xdf, 0);
                c.keycount--;
            }

            ushort arpreg;
            if (c.arp_size == 0) arpreg = 0;
            else
            {
                arpreg = (ushort)(c.arp_tab[c.arp_pos] << 4);
                if (arpreg == 0x800)
                {
                    if (c.arp_pos > 0) c.arp_tab[0] = c.arp_tab[c.arp_pos - 1];
                    c.arp_size = 1; c.arp_pos = 0;
                    arpreg = (ushort)(c.arp_tab[0] << 4);
                }
                if (c.arp_count == c.arp_speed)
                {
                    c.arp_pos++;
                    if (c.arp_pos >= c.arp_size) c.arp_pos = 0;
                    c.arp_count = 0;
                }
                else c.arp_count++;
            }

            if (c.lasttune != 0 && c.lasttune != c.gototune)
            {
                if (c.lasttune > c.gototune)
                {
                    if (c.lasttune - c.gototune < c.portspeed) c.lasttune = c.gototune;
                    else c.lasttune = (ushort)(c.lasttune - c.portspeed);
                }
                else
                {
                    if (c.gototune - c.lasttune < c.portspeed) c.lasttune = c.gototune;
                    else c.lasttune = (ushort)(c.lasttune + c.portspeed);
                }
                if (arpreg >= 0x800) arpreg = (ushort)(c.lasttune - (arpreg ^ 0xff0) - 16);
                else arpreg = (ushort)(arpreg + c.lasttune);
                SetTune(chan, arpreg);
            }
            else
            {
                if (c.vibwait == 0)
                {
                    if (c.vibrate != 0)
                    {
                        ushort wibc = (ushort)(VibTab[c.vibcount & 0x3f] * c.vibrate);
                        ushort tune = (c.vibcount & 0x40) == 0 ? (ushort)(c.lasttune + (wibc >> 8)) : (ushort)(c.lasttune - (wibc >> 8));
                        if (arpreg >= 0x800) tune = (ushort)(tune - (arpreg ^ 0xff0) - 16);
                        else tune = (ushort)(tune + arpreg);
                        SetTune(chan, tune);
                        c.vibcount = (byte)(c.vibcount + c.vibspeed);
                    }
                    else if (c.arp_size != 0) ArpOnly(chan, c, arpreg);
                }
                else
                {
                    c.vibwait--;
                    if (c.arp_size != 0) ArpOnly(chan, c, arpreg);
                }
            }

            // 떨림 (모듈레이터)
            if (c.trmwait == 0)
            {
                if (c.trmrate != 0)
                {
                    ushort tremc = (ushort)(TremTab[c.trmcount & 0x7f] * c.trmrate);
                    byte level = (tremc >> 8) <= (c.volmod & 0x3f) ? (byte)((c.volmod & 0x3f) - (tremc >> 8)) : (byte)0;
                    if (allvolume != 0 && (fmchip[0xc0 + chan] & 1) != 0) SetRegsAdv(0x40 + regnum, 0xc0, ((level * allvolume) >> 8) ^ 0x3f);
                    else SetRegsAdv(0x40 + regnum, 0xc0, level ^ 0x3f);
                    c.trmcount = (byte)(c.trmcount + c.trmspeed);
                }
                else if (allvolume != 0 && (fmchip[0xc0 + chan] & 1) != 0) SetRegsAdv(0x40 + regnum, 0xc0, ((((c.volmod & 0x3f) * allvolume) >> 8) ^ 0x3f) & 0x3f);
                else SetRegsAdv(0x40 + regnum, 0xc0, (c.volmod ^ 0x3f) & 0x3f);
            }
            else
            {
                c.trmwait--;
                if (allvolume != 0 && (fmchip[0xc0 + chan] & 1) != 0) SetRegsAdv(0x40 + regnum, 0xc0, ((((c.volmod & 0x3f) * allvolume) >> 8) ^ 0x3f) & 0x3f);
            }

            // 떨림 (캐리어)
            if (c.trcwait == 0)
            {
                if (c.trcrate != 0)
                {
                    ushort tremc = (ushort)(TremTab[c.trccount & 0x7f] * c.trcrate);
                    byte level = (tremc >> 8) <= (c.volcar & 0x3f) ? (byte)((c.volcar & 0x3f) - (tremc >> 8)) : (byte)0;
                    if (allvolume != 0) SetRegsAdv(0x43 + regnum, 0xc0, ((level * allvolume) >> 8) ^ 0x3f);
                    else SetRegsAdv(0x43 + regnum, 0xc0, level ^ 0x3f);
                    c.trccount = (byte)(c.trccount + c.trcspeed);
                }
                else if (allvolume != 0) SetRegsAdv(0x43 + regnum, 0xc0, ((((c.volcar & 0x3f) * allvolume) >> 8) ^ 0x3f) & 0x3f);
                else SetRegsAdv(0x43 + regnum, 0xc0, (c.volcar ^ 0x3f) & 0x3f);
            }
            else
            {
                c.trcwait--;
                if (allvolume != 0) SetRegsAdv(0x43 + regnum, 0xc0, ((((c.volcar & 0x3f) * allvolume) >> 8) ^ 0x3f) & 0x3f);
            }
        }

        return playing && !songlooped;
    }

    private void ArpOnly(int chan, Channel c, ushort arpreg)
    {
        ushort tune = arpreg >= 0x800 ? (ushort)(c.lasttune - (arpreg ^ 0xff0) - 16) : (ushort)(c.lasttune + arpreg);
        SetTune(chan, tune);
    }

    private void SetTune(int chan, ushort tune)
    {
        ushort freq = Frequency[tune % (12 * 16)];
        ushort octave = (ushort)(tune / (12 * 16) - 1);
        SetRegs(0xa0 + chan, freq & 0xff);
        SetRegsAdv(0xb0 + chan, 0x20, ((octave << 2) + (freq >> 8)) & 0xdf);
    }

    public override void Rewind(int subsong)
    {
        tempo_now = 3; playing = true; songlooped = false;
        jumping = fadeonoff = allvolume = hardfade = pattplay = 0;
        posplay = jumppos = 0;
        mainvolume = 0;
        for (int i = 0; i < 9; i++) channel[i] = new Channel();
        Array.Clear(fmchip, 0, fmchip.Length);

        Opl.Init();
        Opl.Write(1, 0x20);
        Opl.Write(8, 0);
        Opl.Write(0xbd, regbd);
        for (int i = 0; i < 9; i++)
        {
            int op = OpTable[i];
            Opl.Write(0x20 + op, 0); Opl.Write(0x23 + op, 0);
            Opl.Write(0x40 + op, 0x3f); Opl.Write(0x43 + op, 0x3f);
            Opl.Write(0x60 + op, 0xff); Opl.Write(0x63 + op, 0xff);
            Opl.Write(0x80 + op, 0xff); Opl.Write(0x83 + op, 0xff);
            Opl.Write(0xe0 + op, 0); Opl.Write(0xe3 + op, 0);
            Opl.Write(0xa0 + i, 0); Opl.Write(0xb0 + i, 0); Opl.Write(0xc0 + i, 0);
        }
    }

    private void PlaySound(int instNumber, int chan, int tunehigh)
    {
        var c = channel[chan];
        var i = Sound(instNumber);
        int regnum = OpTable[chan];

        tunehigh += ((i.finetune + c.finetune + 0x80) & 0xff) - 0x80;
        if (i.arpeggio == 0)
        {
            ushort arpcalc = (ushort)(i.arp_tab[0] << 4);
            if (arpcalc > 0x800) tunehigh = tunehigh - (arpcalc ^ 0xff0) - 16;
            else tunehigh += arpcalc;
        }

        if (c.glideto != 0)
        {
            c.gototune = (ushort)tunehigh;
            c.portspeed = c.glideto;
            c.glideto = c.finetune = 0;
            return;
        }

        SetRegs(0x20 + regnum, i.mod_misc);
        byte volcalc = i.mod_vol;
        if (c.nextvol == 0 || (i.feedback & 1) == 0) c.volmod = volcalc;
        else c.volmod = (byte)((volcalc & 0xc0) | (((volcalc & 0x3f) * c.nextvol) >> 6));
        if ((i.feedback & 1) == 1 && allvolume != 0) SetRegs(0x40 + regnum, ((c.volmod & 0xc0) | (((c.volmod & 0x3f) * allvolume) >> 8)) ^ 0x3f);
        else SetRegs(0x40 + regnum, c.volmod ^ 0x3f);
        SetRegs(0x60 + regnum, i.mod_ad);
        SetRegs(0x80 + regnum, i.mod_sr);
        SetRegs(0xe0 + regnum, i.mod_wave);

        SetRegs(0x23 + regnum, i.car_misc);
        volcalc = i.car_vol;
        if (c.nextvol == 0) c.volcar = volcalc;
        else c.volcar = (byte)((volcalc & 0xc0) | (((volcalc & 0x3f) * c.nextvol) >> 6));
        if (allvolume != 0) SetRegs(0x43 + regnum, ((c.volcar & 0xc0) | (((c.volcar & 0x3f) * allvolume) >> 8)) ^ 0x3f);
        else SetRegs(0x43 + regnum, c.volcar ^ 0x3f);
        SetRegs(0x63 + regnum, i.car_ad);
        SetRegs(0x83 + regnum, i.car_sr);
        SetRegs(0xe3 + regnum, i.car_wave);
        SetRegs(0xc0 + chan, i.feedback);
        SetRegsAdv(0xb0 + chan, 0xdf, 0);

        int fi = tunehigh % (12 * 16);
        ushort freq = Frequency[fi < 0 ? fi + 12 * 16 : fi];
        byte octave = (byte)(tunehigh / (12 * 16) - 1);
        if (i.glide == 0)
        {
            if (i.portamento == 0 || c.lasttune == 0)
            {
                SetRegs(0xa0 + chan, freq & 0xff);
                SetRegs(0xb0 + chan, (octave << 2) + 0x20 + (freq >> 8));
                c.lasttune = c.gototune = (ushort)tunehigh;
            }
            else
            {
                c.gototune = (ushort)tunehigh;
                c.portspeed = i.portamento;
                SetRegsAdv(0xb0 + chan, 0xdf, 0x20);
            }
        }
        else
        {
            SetRegs(0xa0 + chan, freq & 0xff);
            SetRegs(0xb0 + chan, (octave << 2) + 0x20 + (freq >> 8));
            c.lasttune = (ushort)tunehigh;
            c.gototune = (ushort)(tunehigh + ((i.glide + 0x80) & 0xff) - 0x80);
            c.portspeed = i.portamento;
        }

        if (i.vibrato == 0) c.vibwait = c.vibspeed = c.vibrate = 0;
        else
        {
            c.vibwait = i.vibdelay;
            c.vibspeed = (byte)((i.vibrato >> 4) + 2);
            c.vibrate = (byte)((i.vibrato & 15) + 1);
        }

        if ((c.trmstay & 0xf0) == 0)
        {
            c.trmwait = (byte)((i.tremwait & 0xf0) >> 3);
            c.trmspeed = (byte)(i.mod_trem >> 4);
            c.trmrate = (byte)(i.mod_trem & 15);
            c.trmcount = 0;
        }
        if ((c.trmstay & 0x0f) == 0)
        {
            c.trcwait = (byte)((i.tremwait & 15) << 1);
            c.trcspeed = (byte)(i.car_trem >> 4);
            c.trcrate = (byte)(i.car_trem & 15);
            c.trccount = 0;
        }

        c.arp_size = (byte)(i.arpeggio & 15);
        c.arp_speed = (byte)(i.arpeggio >> 4);
        Array.Copy(i.arp_tab, c.arp_tab, 12);
        c.keycount = i.keyoff;
        c.nextvol = c.glideto = c.finetune = c.vibcount = c.arp_pos = c.arp_count = 0;
    }

    private void SetRegs(int reg, int val)
    {
        reg &= 0xff; val &= 0xff;
        if (fmchip[reg] == val) return;
        fmchip[reg] = (byte)val;
        Opl.Write(reg, val);
    }

    private void SetRegsAdv(int reg, int mask, int val) { SetRegs(reg, (fmchip[reg & 0xff] & mask) | (val & 0xff)); }
}

/// <summary>RIX (Softstar RIX OPL Music — 大富翁 · 仙劍奇俠傳 등). AdPlug rix.cpp. MKF (곡 묶음)는 <see cref="Subsong"/>으로 고른다.</summary>
public sealed class RixPlayer : OplPlayer
{
    private static readonly byte[] AdFlag = { 0, 0, 0, 1, 1, 1, 0, 0, 0, 1, 1, 1, 0, 0, 0, 1, 1, 1 };
    private static readonly byte[] RegData = { 0, 1, 2, 3, 4, 5, 8, 9, 10, 11, 12, 13, 16, 17, 18, 19, 20, 21 };
    private static readonly byte[] AdC0Offs = { 0, 1, 2, 0, 1, 2, 3, 4, 5, 3, 4, 5, 6, 7, 8, 6, 7, 8 };
    private static readonly byte[] Modify = { 0, 3, 1, 4, 2, 5, 6, 9, 7, 10, 8, 11, 12, 15, 13, 16, 14, 17, 12, 15, 16, 0, 14, 0, 17, 0, 13, 0 };
    private static readonly byte[] BdRegData =
    {
        0x00,0x00,0x00,0x00,0x00,0x00,0x10,0x08,0x04,0x02,0x01,
        0x00,0x01,0x01,0x03,0x0F,0x05,0x00,0x01,0x03,0x0F,0x00,
        0x00,0x00,0x01,0x00,0x00,0x01,0x01,0x0F,0x07,0x00,0x02,
        0x04,0x00,0x00,0x00,0x01,0x00,0x00,0x00,0x00,0x00,0x0A,
        0x04,0x00,0x08,0x0C,0x0B,0x00,0x00,0x00,0x01,0x00,0x00,
        0x00,0x00,0x0D,0x04,0x00,0x06,0x0F,0x00,0x00,0x00,0x00,
        0x01,0x00,0x00,0x0C,0x00,0x0F,0x0B,0x00,0x08,0x05,0x00,
        0x00,0x00,0x00,0x00,0x00,0x00,0x04,0x00,0x0F,0x0B,0x00,
        0x07,0x05,0x00,0x00,0x00,0x00,0x00,0x00,0x00,0x01,0x00,
        0x0F,0x0B,0x00,0x05,0x05,0x00,0x00,0x00,0x00,0x00,0x00,
        0x00,0x01,0x00,0x0F,0x0B,0x00,0x07,0x05,0x00,0x00,0x00,
        0x00,0x00,0x00
    };

    private byte[] file = new byte[0];
    private bool mkf;
    private int bufStart;                 // rix_buf = file + bufStart
    private uint pos, length;
    private readonly ushort[] f_buffer = new ushort[300];
    private readonly ushort[] a0b0_data2 = new ushort[11];
    private readonly byte[] a0b0_data3 = new byte[18], a0b0_data4 = new byte[18], a0b0_data5 = new byte[96], addrs_head = new byte[96];
    private readonly ushort[] insbuf = new ushort[28];
    private readonly ushort[] displace = new ushort[11];
    private readonly byte[][] reg_bufs = new byte[18][];
    private readonly byte[] for40reg = new byte[18];
    private uint I;
    private ushort mus_block, ins_block, band, e0_reg_flag;
    private byte rhythm, music_on, pause_flag, band_low, bd_modify;
    private int sustain;
    private bool play_end;

    /// <summary>MKF 묶음에서 고를 곡 (0부터).</summary>
    public int Subsong;

    public RixPlayer() { for (int i = 0; i < 18; i++) reg_bufs[i] = new byte[14]; }

    public override string TypeName { get { return "Softstar RIX OPL Music Format"; } }
    public override float Refresh { get { return 70.0f; } }

    /// <summary>true = MKF (앞에 4바이트 위치 표가 붙은 곡 묶음).</summary>
    public bool Mkf { get { return mkf; } set { mkf = value; } }

    private byte Rb(long i) { long a = bufStart + i; return a >= 0 && a < file.Length ? file[a] : (byte)0; }
    private uint Get32(int i) { int a = 4 * i; return a + 3 < file.Length ? (uint)(file[a] | file[a + 1] << 8 | file[a + 2] << 16 | file[a + 3] << 24) : 0; }

    public override void Load(byte[] data)
    {
        int at = 0;
        if (mkf)
        {
            if (data.Length < 4) throw new InvalidDataException("MKF 파일이 너무 짧습니다.");
            at = BitConverter.ToInt32(data, 0);
        }
        if (at < 0 || at + 2 > data.Length || (data[at] | data[at + 1] << 8) != 0x55aa) throw new InvalidDataException("RIX 파일이 아닙니다 (55AAh가 없음).");
        file = data;
        length = pos = (uint)data.Length;
        bufStart = 0;
        Rewind(Subsong);
    }

    /// <summary>MKF 곡 수 (같은 위치가 겹친 칸은 하나로). RIX 하나면 1.</summary>
    public int Subsongs
    {
        get
        {
            if (!mkf) return 1;
            uint songs = Get32(0) / 4;
            for (uint i = songs - 1; i > 0 && i < 0x10000; i--)
                if (Get32((int)i) == Get32((int)i - 1)) songs--;
            return (int)songs;
        }
    }

    public override bool Update()
    {
        Int08hEntry();
        return !play_end;
    }

    public override void Rewind(int subsong)
    {
        I = 0;
        mus_block = ins_block = 0;
        rhythm = music_on = pause_flag = 0;
        band = 0; band_low = 0; e0_reg_flag = 0; bd_modify = 0;
        sustain = 0; play_end = false;
        Array.Clear(f_buffer, 0, f_buffer.Length);
        Array.Clear(a0b0_data2, 0, 11); Array.Clear(a0b0_data3, 0, 18); Array.Clear(a0b0_data4, 0, 18); Array.Clear(a0b0_data5, 0, 96);
        Array.Clear(addrs_head, 0, 96); Array.Clear(insbuf, 0, 28); Array.Clear(displace, 0, 11);
        foreach (var r in reg_bufs) Array.Clear(r, 0, r.Length);
        for (int i = 0; i < 18; i++) for40reg[i] = 0x7F;

        if (mkf && subsong >= 0)
        {
            uint i, offset, next = 0, tableEnd;
            offset = Get32(0);
            tableEnd = offset / 4;
            for (i = 1; i < tableEnd; i++)
            {
                next = Get32((int)i);
                if (next != offset)
                {
                    if (--subsong < 0) break;
                    offset = next;
                }
            }
            if (offset > pos) offset = pos;
            if (i >= tableEnd || next > pos || next < offset) next = pos;
            bufStart = (int)offset;
            length = next - offset;
        }
        Opl.Init();
        Opl.Write(1, 32);
        AdInitial();
        DataInitial();
    }

    private void DataInitial()
    {
        if (0x0D < length)
        {
            rhythm = Rb(2);
            mus_block = (ushort)((Rb(0x0D) << 8) + Rb(0x0C));
            ins_block = (ushort)((Rb(0x09) << 8) + Rb(0x08));
            I = (uint)mus_block + 1;
        }
        else { mus_block = (ushort)length; I = length; }
        if (rhythm != 0)
        {
            AdA0b0lReg_(8, 0x18, 0);
            AdA0b0lReg_(7, 0x1F, 0);
        }
        bd_modify = 0;
        band = 0; music_on = 1;
    }

    private void AdA0b0lReg_(int index, int p2, int p3) { a0b0_data4[index] = (byte)p3; a0b0_data3[index] = (byte)p2; }

    private void AdInitial()
    {
        int k = 0;
        for (uint i = 0; i < 25; i++)
        {
            uint res = (i * 24 + 10000) * 52088 / 250000 * 0x24000 / 0x1B503;
            f_buffer[i * 12] = (ushort)(((ushort)res + 4) >> 3);
            for (int t = 1; t < 12; t++)
            {
                res = (uint)(res * 1.06);
                f_buffer[i * 12 + t] = (ushort)(((ushort)res + 4) >> 3);
            }
        }
        for (int i = 0; i < 8; i++)
            for (int j = 0; j < 12; j++)
            {
                a0b0_data5[k] = (byte)i;
                addrs_head[k] = (byte)j;
                k++;
            }
        e0_reg_flag = 0x20;
    }

    private void AdBop(int reg, int value) { Opl.Write(reg & 0xff, value & 0xff); }

    private void Int08hEntry()
    {
        ushort bandSus = 1;
        while (bandSus != 0)
        {
            if (sustain <= 0)
            {
                bandSus = RixProc();
                if (bandSus != 0) sustain += bandSus;
                else { play_end = true; break; }
            }
            else
            {
                if (bandSus != 0) sustain -= 14;
                break;
            }
        }
    }

    private ushort RixProc()
    {
        if (music_on == 0 || pause_flag == 1) return 0;
        band = 0;
        while (I < length && Rb(I) != 0x80)
        {
            band_low = Rb(I - 1);
            byte ctrl = Rb(I); I += 2;
            switch (ctrl & 0xF0)
            {
                case 0x90: RixGetIns(); Rix90Pro(ctrl & 0x0F); break;
                case 0xA0: RixA0Pro(ctrl & 0x0F, (ushort)(band_low << 6)); break;
                case 0xB0: RixB0Pro(ctrl & 0x0F, band_low); break;
                case 0xC0:
                    SwitchAdBd(ctrl & 0x0F);
                    if (band_low != 0) RixC0Pro(ctrl & 0x0F, band_low);
                    break;
                default: band = (ushort)((ctrl << 8) + band_low); break;
            }
            if (band != 0) return band;
        }
        MusicCtrl();
        I = (uint)mus_block + 1;
        band = 0; music_on = 1;
        return 0;
    }

    private void RixGetIns()
    {
        if (ins_block + (band_low << 6) + 56 >= length) return;
        int baddr = ins_block + (band_low << 6);
        for (int i = 0; i < 28; i++) insbuf[i] = (ushort)((Rb(baddr + i * 2 + 1) << 8) + Rb(baddr + i * 2));
    }

    private void Rix90Pro(int ctrl_l)
    {
        if (ctrl_l >= 11) return;
        if (rhythm == 0 || ctrl_l < 6)
        {
            InsToReg(Modify[ctrl_l * 2], 0, insbuf[26]);
            InsToReg(Modify[ctrl_l * 2 + 1], 13, insbuf[27]);
        }
        else if (ctrl_l > 6) InsToReg(Modify[ctrl_l * 2 + 6], 0, insbuf[26]);
        else
        {
            InsToReg(12, 0, insbuf[26]);
            InsToReg(15, 13, insbuf[27]);
        }
    }

    private void RixA0Pro(int ctrl_l, ushort index)
    {
        if (rhythm == 0 || ctrl_l <= 6)
        {
            PrepareA0b0(ctrl_l, index > 0x3FFF ? (ushort)0x3FFF : index);
            AdA0b0lReg(ctrl_l, a0b0_data3[ctrl_l], a0b0_data4[ctrl_l]);
        }
    }

    private void PrepareA0b0(int index, ushort v)
    {
        if (index >= 11) return;
        short high = 0, low;
        uint res;
        int res1 = (v - 0x2000) * 0x19;
        if (res1 == 0xff) return;
        low = (short)(res1 / 0x2000);
        if (low < 0)
        {
            low = (short)(0x18 - low);
            high = (short)(low < 0 ? -1 : 0);
            res = (uint)(ushort)high; res <<= 16; res = (uint)(res + low);
            low = (short)((short)res / (short)-25);
            a0b0_data2[index] = (ushort)low;
            low = (short)res;
            res = (uint)(low - 0x18);
            high = (short)((short)res % 0x19);
            low = (short)((short)res / 0x19);
            if (high != 0) { low = 0x19; low = (short)(low - high); }
        }
        else
        {
            high = low; res = (uint)high;
            low = (short)((short)res / 0x19);
            a0b0_data2[index] = (ushort)low;
            res = (uint)high;
            low = (short)((short)res % 0x19);
        }
        low = (short)(low * 0x18);
        displace[index] = (ushort)low;
    }

    private void AdA0b0lReg(int index, int p2, int p3)
    {
        if (index >= 11) return;
        ushort i = (ushort)(p2 + a0b0_data2[index]);
        a0b0_data4[index] = (byte)p3;
        a0b0_data3[index] = (byte)p2;
        i = (short)i <= 0x5F ? i : (ushort)0x5F;
        i = (short)i >= 0 ? i : (ushort)0;
        int fi = addrs_head[i] + displace[index] / 2;
        ushort data = fi < f_buffer.Length ? f_buffer[fi] : (ushort)0;
        AdBop(0xA0 + index, data);
        data = (ushort)(a0b0_data5[i] * 4 + (p3 < 1 ? 0 : 0x20) + ((data >> 8) & 3));
        AdBop(0xB0 + index, data);
    }

    private void RixB0Pro(int ctrl_l, int index)
    {
        if (ctrl_l >= 11) return;
        int temp;
        if (rhythm == 0 || ctrl_l < 6) temp = Modify[ctrl_l * 2 + 1];
        else
        {
            temp = ctrl_l > 6 ? ctrl_l * 2 : ctrl_l * 2 + 1;
            temp = Modify[temp + 6];
        }
        for40reg[temp] = (byte)(index > 0x7F ? 0x7F : index);
        Ad40Reg(temp);
    }

    private void RixC0Pro(int ctrl_l, int index)
    {
        int i = index >= 12 ? index - 12 : 0;
        if (ctrl_l < 6 || rhythm == 0) { AdA0b0lReg(ctrl_l, i, 1); return; }
        if (ctrl_l != 6)
        {
            if (ctrl_l == 8)
            {
                AdA0b0lReg(ctrl_l, i, 0);
                AdA0b0lReg(7, i + 7, 0);
            }
        }
        else AdA0b0lReg(ctrl_l, i, 0);
        bd_modify |= BdRegData[ctrl_l];
        AdBdReg();
    }

    private void SwitchAdBd(int index)
    {
        if (rhythm == 0 || index < 6) AdA0b0lReg(index, a0b0_data3[index], 0);
        else
        {
            bd_modify = (byte)(bd_modify & ~BdRegData[index]);
            AdBdReg();
        }
    }

    private void InsToReg(int index, int insOff, ushort value)
    {
        var r = reg_bufs[index];
        for (int i = 0; i < 13; i++) r[i] = (byte)insbuf[insOff + i];
        r[13] = (byte)(value & 3);
        AdBdReg(); AdBop(8, 0);
        Ad40Reg(index); AdC0Reg(index); Ad60Reg(index); Ad80Reg(index); Ad20Reg(index); AdE0Reg(index);
    }

    private void AdE0Reg(int index) { AdBop(0xE0 + RegData[index], e0_reg_flag == 0 ? 0 : (reg_bufs[index][13] & 3)); }

    private void Ad20Reg(int index)
    {
        var r = reg_bufs[index];
        int data = r[9] < 1 ? 0 : 0x80;
        data += r[10] < 1 ? 0 : 0x40;
        data += r[5] < 1 ? 0 : 0x20;
        data += r[11] < 1 ? 0 : 0x10;
        data += r[1] & 0x0F;
        AdBop(0x20 + RegData[index], data);
    }

    private void Ad80Reg(int index) { var r = reg_bufs[index]; AdBop(0x80 + RegData[index], (r[7] & 0x0F) | (r[4] << 4)); }
    private void Ad60Reg(int index) { var r = reg_bufs[index]; AdBop(0x60 + RegData[index], (r[6] & 0x0F) | (r[3] << 4)); }

    private void AdC0Reg(int index)
    {
        var r = reg_bufs[index];
        if (AdFlag[index] == 1) return;
        int data = r[2] * 2;
        data |= r[12] < 1 ? 1 : 0;
        AdBop(0xC0 + AdC0Offs[index], data);
    }

    private void Ad40Reg(int index)
    {
        var r = reg_bufs[index];
        ushort data = (ushort)(0x3F - (0x3F & r[8]));
        data = (ushort)(data * for40reg[index]);
        data = (ushort)(data * 2);
        data = (ushort)(data + 0x7F);
        uint res = data;
        data = (ushort)(res / 0xFE);
        data = (ushort)(data - 0x3F);
        data = (ushort)-data;
        data = (ushort)(data | (r[0] << 6));
        AdBop(0x40 + RegData[index], data);
    }

    private void AdBdReg() { AdBop(0xBD, (rhythm < 1 ? 0 : 0x20) | bd_modify); }

    private void MusicCtrl() { for (int i = 0; i < 11; i++) SwitchAdBd(i); }
}
