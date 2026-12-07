using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace AdlibComposer.Formats;

/// <summary>
/// 그 밖의 모듈 형식 (MTM · 669 · ULT · FAR · PTM …)을 XM 모델 (<see cref="ExtModule"/>, IsIt = false)로 옮긴다 — 재생 전용.
/// <para>바탕: libxmp <c>src/loaders</c> (Extended Module Player, Copyright (C) 1996-2024 Claudio Matsuoka and Hipolito Carraro Jr, MIT 허락 —
/// 아래 "MIT 허락문" 참고). 파일 배치 · 음 번호 · 효과 번역을 그 로더에서 옮겼고, libxmp 효과 번호를 XM 효과로 바꾼다 (<see cref="Fx"/>).
/// XM에 없는 효과 (669 · FAR 고유 미끄럼, 음 미끄럼 …)는 가까운 XM 효과로 바꾸거나 버린다 — 소리는 원래 재생기와 조금 다를 수 있다.</para>
/// <para>음: libxmp 음 (C-5 = 61이 표본 기준 빠르기) − 12 = 이 모델 음 (XM C-4 = 49가 <see cref="ExtSample.C5Speed"/> ÷ 2).</para>
/// <para>MIT 허락문 (libxmp): Permission is hereby granted, free of charge, to any person obtaining a copy of this software and associated documentation files
/// (the "Software"), to deal in the Software without restriction, including without limitation the rights to use, copy, modify, merge, publish, distribute,
/// sublicense, and/or sell copies of the Software, and to permit persons to whom the Software is furnished to do so, subject to the following conditions:
/// The above copyright notice and this permission notice shall be included in all copies or substantial portions of the Software.
/// THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND.</para>
/// </summary>
internal static class XmpLoaders
{
    public static readonly string[] Extensions = { ".mtm", ".669", ".ult", ".far", ".ptm" };

    /// <summary>머리말로 형식 이름 (모르면 null).</summary>
    public static string Detect(byte[] d)
    {
        if (d.Length >= 66 && d[0] == 'M' && d[1] == 'T' && d[2] == 'M' && d[3] == 0x10) return "mtm";
        if (d.Length >= 497 && ((d[0] == 'i' && d[1] == 'f') || (d[0] == 'J' && d[1] == 'N')) && d[110] <= 64 && d[111] <= 128 && d[240] == 0xFF) return "669";
        if (d.Length >= 64 && Ascii(d, 0, 14) == "MAS_UTrack_V00" && d[14] >= '1' && d[14] <= '4') return "ult";
        if (d.Length >= 98 && d[0] == 'F' && d[1] == 'A' && d[2] == 'R' && d[3] == 0xFE) return "far";
        if (d.Length >= 608 && Ascii(d, 44, 4) == "PTMF") return "ptm";
        return null;
    }

    public static ExtModule Read(byte[] d)
    {
        switch (Detect(d))
        {
            case "mtm": return Mtm(d);
            case "669": return C669(d);
            case "ult": return Ult(d);
            case "far": return Far(d);
            case "ptm": return Ptm(d);
        }
        throw new InvalidDataException("알 수 없는 모듈 형식입니다.");
    }

    public static string ReadTitle(byte[] d)
    {
        switch (Detect(d))
        {
            case "mtm": return ExtModule.Text(d, 4, 20);
            case "669": return ExtModule.Text(d, 2, 36);
            case "ult": return ExtModule.Text(d, 15, 32);
            case "far": return ExtModule.Text(d, 4, 40);
            case "ptm": return ExtModule.Text(d, 0, 28);
        }
        return "";
    }

    // ================================================================ 공용

    // libxmp effects.h
    private const int FX_ARPEGGIO = 0x00, FX_PORTA_UP = 0x01, FX_PORTA_DN = 0x02, FX_TONEPORTA = 0x03, FX_VIBRATO = 0x04, FX_SETPAN = 0x08, FX_OFFSET = 0x09,
        FX_VOLSLIDE = 0x0A, FX_JUMP = 0x0B, FX_VOLSET = 0x0C, FX_BREAK = 0x0D, FX_EXTENDED = 0x0E, FX_SPEED = 0x0F, FX_GLOBALVOL = 0x10, FX_KEYOFF = 0x14,
        FX_MULTI_RETRIG = 0x1B;
    private const int FX_669_PORTA_UP = 0x60, FX_669_PORTA_DN = 0x61, FX_669_TPORTA = 0x62, FX_669_FINETUNE = 0x63, FX_669_VIBRATO = 0x64, FX_ULT_TEMPO = 0x5F,
        FX_ULT_TPORTA = 0x6F, FX_SPEED_CP = 0x7E, FX_FINE_VIBRATO = 0xAC, FX_IT_BREAK = 0x8E;

    /// <summary>libxmp 효과 → XM 효과 (0~35)와 인자. volBase = 그 형식의 볼륨 끝 (Cxx · 볼륨 칸을 0~64로).</summary>
    private static bool ToXm(int fxt, int fxp, int volBase, out int e, out int p)
    {
        e = fxt; p = fxp & 0xFF;
        switch (fxt)
        {
            case FX_ARPEGGIO: return p != 0;
            case FX_VOLSET: p = Math.Min(64, p * 64 / volBase); return true;
            case 0x01: case 0x02: case 0x03: case 0x04: case 0x05: case 0x06: case 0x07: case 0x08: case 0x09: case 0x0A: case 0x0B: case 0x0D: case 0x0E:
            case 0x11: case 0x14: case 0x15: case 0x19: case 0x1B: case 0x1D: case 0x21:
                return true;
            case FX_SPEED: return p != 0;
            case FX_GLOBALVOL: p = Math.Min(64, p); return true;
            case 0xA3: e = FX_SPEED; p = Math.Max(1, Math.Min(0x1F, p)); return true;                 // S3M 빠르기
            case 0xAB: case 0x87: e = FX_SPEED; p = Math.Max(0x20, p); return true;                   // S3M · IT BPM
            case FX_SPEED_CP: e = FX_SPEED; p = Math.Max(1, Math.Min(0x1F, p)); return true;
            case 0xA4: e = FX_VOLSLIDE; return true;                                                  // VOLSLIDE_2
            case 0xA0: case 0xC0: e = FX_VOLSLIDE; p = Math.Min(15, p) << 4; return true;             // 볼륨 올림
            case 0xA1: case 0xC1: e = FX_VOLSLIDE; p = Math.Min(15, p); return true;                  // 볼륨 내림
            case 0xAD: case 0xC2: e = FX_EXTENDED; p = 0xA0 | Math.Min(15, p); return true;           // 잔 볼륨 올림
            case 0xAE: case 0xC3: e = FX_EXTENDED; p = 0xB0 | Math.Min(15, p); return true;
            case 0xAF: e = FX_EXTENDED; p = 0x10 | Math.Min(15, p); return true;                      // 잔 포르타
            case 0xB0: e = FX_EXTENDED; p = 0x20 | Math.Min(15, p); return true;
            case 0xB3: e = FX_EXTENDED; p = 0xE0 | Math.Min(15, p); return true;                      // 패턴 지연
            case 0x93: case 0xBB: e = FX_EXTENDED; p = 0x90 | Math.Min(15, p); return true;           // 되풀이
            case FX_FINE_VIBRATO: e = FX_VIBRATO; p = (p & 0xF0) | Math.Max(1, (p & 15) / 4); return true;
            case FX_IT_BREAK: e = FX_BREAK; p = Math.Min(99, p); p = (p / 10) << 4 | (p % 10); return true;
            case 0xB4: case 0x70: case 0x71: case 0x72: e = FX_ARPEGGIO; return p != 0;               // S3M · OKT 아르페지오
            case FX_669_PORTA_UP: case 0x65: case 0x79: e = FX_PORTA_UP; return true;
            case FX_669_PORTA_DN: case 0x66: case 0x78: e = FX_PORTA_DN; return true;
            case FX_669_TPORTA: case FX_ULT_TPORTA: case 0x67: case 0x7A: e = FX_TONEPORTA; return true;
            case FX_669_VIBRATO: case 0x7B: e = FX_VIBRATO; return true;
            case 0x7C: e = FX_VOLSLIDE; p = Math.Min(15, p) << 4; return true;
            case 0x7D: e = FX_VOLSLIDE; p = Math.Min(15, p); return true;
            case FX_ULT_TEMPO: e = FX_SPEED; p = p == 0 ? 6 : p < 0x30 ? Math.Min(0x1F, p) : p; return true;
        }
        return false;
    }

    /// <summary>효과 하나를 칸에 넣는다: 효과 칸이 비었으면 거기, 아니면 볼륨 칸 (Cxx · Axx · 8xx), 흐름 효과 (B · D · F)는 앞 효과를 밀어낸다.</summary>
    private static void Fx(ref ExtCell c, int fxt, int fxp, int volBase = 64)
    {
        if (!ToXm(fxt, fxp, volBase, out int e, out int p)) return;
        if (c.Effect == 0) { c.Effect = (byte)(e + 1); c.Param = (byte)p; return; }
        if (ToVolumeColumn(ref c, e, p)) return;
        bool flow = e == FX_JUMP || e == FX_BREAK || e == FX_SPEED;
        int old = c.Effect - 1;
        bool oldFlow = old == FX_JUMP || old == FX_BREAK || old == FX_SPEED;
        if (flow && !oldFlow)
        {
            ToVolumeColumn(ref c, old, c.Param);
            c.Effect = (byte)(e + 1); c.Param = (byte)p;
        }
    }

    private static bool ToVolumeColumn(ref ExtCell c, int e, int p)
    {
        if (c.VolCmd != ExtVolCmd.None) return false;
        switch (e)
        {
            case FX_VOLSET: c.VolCmd = ExtVolCmd.Volume; c.VolValue = (byte)Math.Min(64, p); return true;
            case FX_VOLSLIDE:
                if ((p & 0xF0) != 0 && (p & 0x0F) == 0) { c.VolCmd = ExtVolCmd.SlideUp; c.VolValue = (byte)(p >> 4); return true; }
                if ((p & 0xF0) == 0) { c.VolCmd = ExtVolCmd.SlideDown; c.VolValue = (byte)(p & 15); return true; }
                return false;
            case FX_SETPAN: c.VolCmd = ExtVolCmd.Panning; c.VolValue = (byte)(p * 64 / 255); return true;
        }
        return false;
    }

    /// <summary>libxmp 음 (1~, 0x81 끔 · 0x82 자름 · 0x83 페이드) → 이 모델 음.</summary>
    private static byte Note(int n)
    {
        if (n == 0) return ExtModule.NoteNone;
        if (n == 0x81) return ExtModule.NoteOff;
        if (n == 0x82) return ExtModule.NoteCut;
        if (n == 0x83) return ExtModule.NoteFade;
        n -= 12;
        return n >= 1 && n <= 120 ? (byte)n : ExtModule.NoteNone;
    }

    /// <summary>libxmp 볼륨 칸 (1부터, 0 = 없음) → 볼륨 칸.</summary>
    private static void Vol(ref ExtCell c, int vol, int volBase = 64)
    {
        if (vol <= 0) return;
        c.VolCmd = ExtVolCmd.Volume;
        c.VolValue = (byte)Math.Min(64, (vol - 1) * 64 / volBase);
    }

    private static ExtModule NewModule(string tracker, int channels)
    {
        var m = new ExtModule { IsIt = false, Tracker = tracker, Kind = tracker, LinearSlides = false, MixVolume = 48 };
        m.Channels = Math.Max(1, Math.Min(ExtModule.MaxChannels, channels));
        for (int c = 0; c < ExtModule.MaxChannels; c++) { m.ChannelPan[c] = 32; m.ChannelVolume[c] = 64; }
        return m;
    }

    /// <summary>libxmp 팬 0~255 → 0~64.</summary>
    private static int Pan(int p) { return Math.Max(0, Math.Min(64, p * 64 / 255)); }

    /// <summary>libxmp 음 높이 고침 (xpo 반음 · fin 1/128 반음) → C-5 빠르기.</summary>
    private static double C5(double c4 = 8363, int xpo = 0, int fin = 0) { return c4 * 2 * Math.Pow(2, (xpo + fin / 128.0) / 12.0); }

    [Flags]
    private enum SampleFlags { None = 0, Unsigned = 1, Delta8 = 2, BigEndian = 4 }

    /// <summary>표본 자료를 읽어 16bit로. frames = 표본 수 (16bit면 바이트 ÷ 2), pos는 바이트만큼 나아감.</summary>
    private static short[] SampleData(byte[] d, ref int pos, int frames, bool is16, SampleFlags f)
    {
        frames = Math.Max(0, frames);
        int bytes = frames * (is16 ? 2 : 1);
        int avail = Math.Max(0, Math.Min(bytes, d.Length - pos));
        var raw = new byte[bytes];
        if (avail > 0) Array.Copy(d, pos, raw, 0, avail);
        pos += bytes;
        if ((f & SampleFlags.Delta8) != 0) { byte acc = 0; for (int i = 0; i < raw.Length; i++) { acc = (byte)(acc + raw[i]); raw[i] = acc; } }
        var r = new short[frames];
        bool uns = (f & SampleFlags.Unsigned) != 0, be = (f & SampleFlags.BigEndian) != 0;
        for (int i = 0; i < frames; i++)
        {
            if (is16)
            {
                int v = be ? (raw[i * 2] << 8) | raw[i * 2 + 1] : raw[i * 2] | (raw[i * 2 + 1] << 8);
                r[i] = uns ? (short)(v - 0x8000) : (short)v;
            }
            else r[i] = (short)((uns ? raw[i] - 0x80 : (sbyte)raw[i]) << 8);
        }
        return r;
    }

    /// <summary>표본 마다 악기 하나 (모든 음 → 그 표본).</summary>
    private static void OneInstrumentPerSample(ExtModule m)
    {
        m.Instruments.Clear();
        for (int i = 0; i < m.Samples.Count; i++)
        {
            var ins = new ExtInstrument { Name = m.Samples[i].Name };
            for (int n = 0; n < 120; n++) ins.KeySample[n] = i + 1;
            m.Instruments.Add(ins);
            XmReader.FixLoop(m.Samples[i]);
        }
    }

    private static string Ascii(byte[] d, int off, int len)
    {
        if (off + len > d.Length) return "";
        return Encoding.ASCII.GetString(d, off, len);
    }

    private static int U16(byte[] d, int o) { return ExtModule.U16(d, o); }
    private static int U32(byte[] d, int o) { return ExtModule.U32(d, o); }
    private static int U8(byte[] d, int o) { return o < d.Length ? d[o] : 0; }

    private static string Lines(byte[] d, int off, int len, int width)
    {
        var sb = new StringBuilder();
        for (int i = 0; i + width <= len; i += width)
        {
            string s = ExtModule.Text(d, off + i, width);
            if (sb.Length > 0 || s.Length > 0) sb.Append(s).Append('\n');
        }
        return sb.ToString().TrimEnd();
    }

    // ================================================================ MTM (libxmp mtm_load.c)

    private static ExtModule Mtm(byte[] d)
    {
        int ver = d[3], tracks = U16(d, 24), nPat = d[26] + 1, len = d[27] + 1, extra = U16(d, 28), nSmp = d[30], rows = d[32], chn = d[33];
        if (nSmp > 63 || rows != 64 || chn > 32) throw new InvalidDataException("MTM 머리말이 이상합니다.");
        var m = NewModule("MultiTracker " + (ver >> 4) + "." + (ver & 15).ToString("00") + " MTM", chn);
        m.Title = ExtModule.Text(d, 4, 20);
        for (int c = 0; c < chn; c++) m.ChannelPan[c] = Pan((d[34 + c] & 15) << 4);
        int p = 66;
        var lens = new int[nSmp];
        for (int i = 0; i < nSmp; i++, p += 37)
        {
            var s = new ExtSample { Name = ExtModule.Text(d, p, 22) };
            int l = U32(d, p + 22), ls = U32(d, p + 26), le = U32(d, p + 30);
            int fin = (sbyte)(d[p + 34] << 4), vol = d[p + 35], attr = d[p + 36];
            s.Is16Bit = (attr & 1) != 0;
            if (s.Is16Bit) { l >>= 1; ls >>= 1; le >>= 1; }
            s.Loop = le > 2; s.LoopStart = ls; s.LoopEnd = le;
            s.Volume = Math.Min(64, vol);
            s.C5Speed = C5(fin: fin);
            lens[i] = l;
            m.Samples.Add(s);
        }
        for (int i = 0; i < len; i++) m.Orders.Add(U8(d, p + i));
        p += 128;
        int nTrk = tracks + 1;
        int trkBase = p;
        p += tracks * 192;
        for (int i = 0; i < nPat; i++)
        {
            var pat = new ExtPattern(64, chn);
            for (int c = 0; c < 32; c++)
            {
                int t = U16(d, p + (i * 32 + c) * 2);
                if (c >= chn || t == 0 || t >= nTrk) continue;
                int o = trkBase + (t - 1) * 192;
                for (int r = 0; r < 64; r++)
                {
                    int b0 = U8(d, o + r * 3), b1 = U8(d, o + r * 3 + 1), b2 = U8(d, o + r * 3 + 2);
                    var cell = new ExtCell();
                    int n = b0 >> 2;
                    if (n != 0) cell.Note = Note(n + 37);
                    cell.Instrument = (byte)(((b0 & 3) << 4) + (b1 >> 4));
                    int fxt = b1 & 15, fxp = b2;
                    if (fxt == FX_EXTENDED && (fxp >> 4) == 8) { fxt = FX_SETPAN; fxp = (fxp & 15) << 4; }
                    Fx(ref cell, fxt, fxp);
                    pat[r, c] = cell;
                }
            }
            m.Patterns.Add(pat);
        }
        p += nPat * 64;
        if (extra > 0) { m.Message = Lines(d, p, Math.Min(extra, d.Length - p), 40); p += extra; }
        for (int i = 0; i < nSmp; i++) m.Samples[i].Data = SampleData(d, ref p, lens[i], m.Samples[i].Is16Bit, SampleFlags.Unsigned);
        OneInstrumentPerSample(m);
        return m;
    }

    // ================================================================ 669 (libxmp 669_load.c)

    private static ExtModule C669(byte[] d)
    {
        bool unis = d[0] == 'J';
        int nos = d[110], nop = d[111];
        var m = NewModule(unis ? "UNIS 669" : "Composer 669", 8);
        m.Title = ExtModule.Text(d, 2, 36);
        m.Message = Lines(d, 2, 108, 36);
        m.Speed = 6; m.Tempo = 78;
        for (int i = 0; i < 128; i++) { int o = d[113 + i]; if (o > nop) break; m.Orders.Add(o); }
        m.RestartOrder = d[112];
        for (int c = 0; c < 8; c++) m.ChannelPan[c] = (c % 2) == 0 ? 16 : 48;
        int p = 497;
        var lens = new int[nos];
        for (int i = 0; i < nos; i++, p += 25)
        {
            var s = new ExtSample { Name = ExtModule.Text(d, p, 13), Volume = 64, C5Speed = C5() };
            int l = U32(d, p + 13), ls = U32(d, p + 17), le = U32(d, p + 21);
            if (le >= 0xFFFFF) le = 0;
            s.Loop = le > ls && le > 0; s.LoopStart = ls; s.LoopEnd = le;
            lens[i] = l;
            m.Samples.Add(s);
        }
        int[] fx = { FX_669_PORTA_UP, FX_669_PORTA_DN, FX_669_TPORTA, FX_669_FINETUNE, FX_669_VIBRATO, FX_SPEED_CP };
        for (int i = 0; i < nop; i++)
        {
            var pat = new ExtPattern(64, 8);
            for (int j = 0; j < 64 * 8; j++, p += 3)
            {
                int r = j / 8, c = j % 8;
                int e0 = U8(d, p), e1 = U8(d, p + 1), e2 = U8(d, p + 2);
                var cell = new ExtCell();
                if ((e0 & 0xFE) != 0xFE) { cell.Note = Note(1 + 36 + (e0 >> 2)); cell.Instrument = (byte)(1 + (e1 >> 4) + ((e0 & 3) << 4)); }
                if (e0 != 0xFF) Vol(ref cell, ((e1 & 15) << 2) + 1);
                if (e2 != 0xFF && (e2 >> 4) < fx.Length) Fx(ref cell, fx[e2 >> 4], e2 & 15);
                pat[r, c] = cell;
            }
            // 패턴마다 빠르기 (0번 칸) · 끊기 줄 (1번 칸)
            var c0 = pat[0, 0]; Fx(ref c0, FX_SPEED_CP, d[241 + i]); pat[0, 0] = c0;
            int brk = d[369 + i];
            if (brk < 63) { var c1 = pat[brk, 1]; Fx(ref c1, FX_BREAK, 0); pat[brk, 1] = c1; }
            m.Patterns.Add(pat);
        }
        for (int i = 0; i < nos; i++)
        {
            if (lens[i] <= 2) continue;
            m.Samples[i].Data = SampleData(d, ref p, lens[i], false, SampleFlags.Unsigned);
        }
        OneInstrumentPerSample(m);
        return m;
    }

    // ================================================================ ULT (libxmp ult_load.c)

    private static void UltEffect(ref int fxt, ref int fxp)
    {
        switch (fxt)
        {
            case 0x03: fxt = FX_ULT_TPORTA; break;
            case 0x05: case 0x06: fxt = fxp = 0; break;
            case 0x0B: fxt = FX_SETPAN; fxp = (fxp << 4) & 0xFF; break;
            case 0x09: fxp = Math.Min(255, fxp << 2); break;
            case 0x0F: fxt = FX_ULT_TEMPO; break;
        }
    }

    private static ExtModule Ult(byte[] d)
    {
        int ver = d[14] - '0';
        string[] vs = { "< 1.4", "1.4", "1.5", "1.6" };
        var m = NewModule("Ultra Tracker " + vs[ver - 1] + " ULT", 1);
        m.Title = ExtModule.Text(d, 15, 32);
        int msg = d[47], p = 48;
        if (msg > 0) { m.Message = Lines(d, p, msg * 32, 32); p += msg * 32; }
        int nSmp = U8(d, p++);
        var lens = new int[nSmp];
        for (int i = 0; i < nSmp; i++)
        {
            var s = new ExtSample { Name = ExtModule.Text(d, p, 32) };
            int ls = U32(d, p + 44), le = U32(d, p + 48), ss = U32(d, p + 52), se = U32(d, p + 56);
            int vol = U8(d, p + 60), bidi = U8(d, p + 61);
            int c2 = ver >= 4 ? U16(d, p + 62) : 0;
            p += ver >= 4 ? 66 : 64;
            if (ss > se || se - ss > (256 << 10)) throw new InvalidDataException("ULT 표본 크기가 이상합니다.");
            lens[i] = se - ss;
            s.Is16Bit = bidi == 4 || bidi == 20 || bidi == 12 || bidi == 28;
            s.Loop = bidi == 8 || bidi == 12 || bidi == 24 || bidi == 28;
            s.LoopStart = ls; s.LoopEnd = le;
            s.Volume = Math.Min(64, vol * 64 / 256);
            s.C5Speed = ver >= 4 && c2 > 0 ? c2 * 2.0 : C5();
            m.Samples.Add(s);
        }
        var order = new List<int>();
        for (int i = 0; i < 256; i++) { int o = U8(d, p + i); if (o == 0xFF) break; order.Add(o); }
        p += 256;
        int chn = U8(d, p) + 1, nPat = U8(d, p + 1) + 1;
        p += 2;
        m.Channels = Math.Min(ExtModule.MaxChannels, chn);
        m.Orders.AddRange(order);
        for (int c = 0; c < chn; c++)
        {
            if (ver >= 3) { if (c < ExtModule.MaxChannels) m.ChannelPan[c] = Pan(255 * U8(d, p) / 15); p++; }
            else if (c < ExtModule.MaxChannels) m.ChannelPan[c] = (((c + 1) / 2) % 2) == 0 ? 16 : 48;
        }
        for (int i = 0; i < nPat; i++) m.Patterns.Add(new ExtPattern(64, m.Channels));
        for (int c = 0; c < chn; c++)
        {
            for (int j = 0; j < 64 * nPat;)
            {
                if (p >= d.Length) throw new InvalidDataException("ULT 패턴이 잘렸습니다.");
                int cnt = 1, x = d[p++];
                if (x == 0xFC) { cnt = U8(d, p); x = U8(d, p + 1); p += 2; }
                int ins = U8(d, p), ft = U8(d, p + 1), f2p = U8(d, p + 2), fxp = U8(d, p + 3);
                p += 4;
                if (cnt == 0) cnt = 1;
                if (j + cnt > 64 * nPat) throw new InvalidDataException("ULT 패턴이 넘칩니다.");
                int fxt = ft >> 4, f2t = ft & 15;
                UltEffect(ref fxt, ref fxp);
                UltEffect(ref f2t, ref f2p);
                for (int k = 0; k < cnt; k++, j++)
                {
                    if (c >= m.Channels) continue;
                    var cell = new ExtCell { Instrument = (byte)ins };
                    if (x != 0) cell.Note = Note(x + 36);
                    Fx(ref cell, fxt, fxp, 256);
                    Fx(ref cell, f2t, f2p, 256);
                    m.Patterns[j >> 6][j & 63, c] = cell;
                }
            }
        }
        for (int i = 0; i < nSmp; i++)
        {
            if (lens[i] == 0) continue;
            int frames = m.Samples[i].Is16Bit ? lens[i] : lens[i];
            // libxmp: len = sizeend − sizestart (표본 수) — 16bit도 표본 수
            m.Samples[i].Data = SampleData(d, ref p, frames, m.Samples[i].Is16Bit, SampleFlags.None);
        }
        OneInstrumentPerSample(m);
        return m;
    }

    // ================================================================ FAR (libxmp far_load.c · far_extras.c)

    private static readonly int[] FarTempos = { 256, 128, 64, 42, 32, 25, 21, 18, 16, 14, 12, 11, 10, 9, 9, 8 };

    /// <summary>FAR 굵은 빠르기 (0~15) → XM 빠르기 4에서의 BPM (FAR 새 빠르기 방식: 틱 = 1.0034 ÷ bpm 초).</summary>
    private static int FarBpm(int coarse)
    {
        int tempo = FarTempos[Math.Max(0, Math.Min(15, coarse))];
        long divisor = 1197255 / tempo;
        int speed = 0;
        while (divisor > 0xFFFF) { divisor >>= 1; tempo <<= 1; speed++; }
        if (speed >= 2) speed++;
        speed += 4;
        double row = speed * 4.01373 * 0.25 / tempo;
        return (int)Math.Max(32, Math.Min(255, Math.Round(4 * 2.5 / row)));
    }

    private static void FarEffect(ref ExtCell c, int fx, int prm, int vol)
    {
        switch (fx)
        {
            case 0x0: if (prm == 3) Fx(ref c, FX_KEYOFF, 0); break;
            case 0x1: Fx(ref c, FX_PORTA_UP, prm << 2); break;
            case 0x2: Fx(ref c, FX_PORTA_DN, prm << 2); break;
            case 0x3: Fx(ref c, FX_TONEPORTA, prm << 2); break;
            case 0x4: Fx(ref c, FX_EXTENDED, 0x90 | prm); break;
            case 0x5: Fx(ref c, FX_VIBRATO, prm); break;
            case 0x6: case 0x9: Fx(ref c, FX_VIBRATO, (prm << 4) | 4); break;
            case 0x7: Fx(ref c, FX_EXTENDED, 0xA0 | Math.Min(15, prm * 4)); break;
            case 0x8: Fx(ref c, FX_EXTENDED, 0xB0 | Math.Min(15, prm * 4)); break;
            case 0xA: if (vol >= 1 && vol <= 16) Vol(ref c, (vol - 1) * 16 + 1, 0xF0); break;   // 볼륨까지 미끄럼 → 바로 그 볼륨
            case 0xB: Fx(ref c, FX_SETPAN, (prm << 4) | prm); break;
            case 0xC: Fx(ref c, FX_EXTENDED, 0xD0 | prm); break;
            case 0xF: Fx(ref c, FX_SPEED, FarBpm(prm)); break;
        }
    }

    private static ExtModule Far(byte[] d)
    {
        int hsize = U16(d, 47), ver = d[49], tempo = d[75], textLen = U16(d, 96);
        if (tempo >= 16) throw new InvalidDataException("FAR 빠르기가 이상합니다.");
        var m = NewModule("Farandole Composer " + (ver >> 4) + "." + (ver & 15), 16);
        m.Title = ExtModule.Text(d, 4, 40);
        int p = 98;
        m.Message = Lines(d, p, Math.Min(textLen, Math.Max(0, d.Length - p)), 132);
        p += textLen;
        int ordAt = p, songLen = U8(d, p + 257), restart = U8(d, p + 258);
        var patSize = new int[256];
        for (int i = 0; i < 256; i++) patSize[i] = U16(d, p + 259 + i * 2);
        p += 771;
        if (hsize > 869 + textLen) p = hsize;
        for (int i = 0; i < songLen; i++) m.Orders.Add(U8(d, ordAt + i));
        m.RestartOrder = restart;
        int nPat = 0;
        for (int i = 0; i < 256; i++) if (patSize[i] != 0) nPat = i + 1;
        foreach (var o in m.Orders) if (o + 1 > nPat) nPat = o + 1;
        m.Speed = 4; m.Tempo = FarBpm(tempo);
        for (int i = 0; i < nPat; i++)
        {
            if (patSize[i] == 0) { m.Patterns.Add(new ExtPattern(64, 16)); continue; }
            int rows = (patSize[i] - 2) / 64;
            if (rows <= 0 || rows > 256) throw new InvalidDataException("FAR 패턴 크기가 이상합니다.");
            var pat = new ExtPattern(rows, 16);
            int brk = U8(d, p) + 1;
            p += 2;
            for (int r = 0; r < rows; r++)
                for (int c = 0; c < 16; c++, p += 4)
                {
                    int note = U8(d, p), ins = U8(d, p + 1), vol = U8(d, p + 2), fxb = U8(d, p + 3);
                    var cell = new ExtCell();
                    if (note != 0) cell.Note = Note(note + 48);
                    if (note != 0 || ins != 0) cell.Instrument = (byte)(ins + 1);
                    if (vol >= 1 && vol <= 16) Vol(ref cell, (vol - 1) * 16 + 1, 0xF0);
                    FarEffect(ref cell, fxb >> 4, fxb & 15, vol);
                    if (c == 0 && r == brk && brk < rows) Fx(ref cell, FX_BREAK, 0);
                    pat[r, c] = cell;
                }
            p += patSize[i] - 2 - rows * 64;
            m.Patterns.Add(pat);
        }
        int mapAt = p;
        p += 8;
        int nIns = 0;
        for (int i = 0; i < 64; i++) if ((U8(d, mapAt + i / 8) & (1 << (i % 8))) != 0) nIns = i + 1;
        for (int i = 0; i < nIns; i++)
        {
            var s = new ExtSample { Volume = 64, C5Speed = C5() };
            m.Samples.Add(s);
            if ((U8(d, mapAt + i / 8) & (1 << (i % 8))) == 0) continue;
            s.Name = ExtModule.Text(d, p, 32);
            int len = U32(d, p + 32), ls = U32(d, p + 38), le = U32(d, p + 42), type = U8(d, p + 46), loop = U8(d, p + 47);
            p += 48;
            if (len > 0x10000 || ls > 0x10000 || le > 0x10000) throw new InvalidDataException("FAR 표본 크기가 이상합니다.");
            s.Is16Bit = type != 0;
            if (s.Is16Bit) { len >>= 1; ls >>= 1; le >>= 1; }
            s.Loop = loop != 0; s.LoopStart = ls; s.LoopEnd = le;
            s.Data = SampleData(d, ref p, len, s.Is16Bit, SampleFlags.None);
        }
        for (int c = 0; c < 16; c++)
        {
            if (d[50 + c] == 0) m.ChannelMuted[c] = true;
            int pn = d[76 + c];
            if (pn < 0x10) m.ChannelPan[c] = Pan((pn << 4) | pn);
        }
        OneInstrumentPerSample(m);
        return m;
    }

    // ================================================================ PTM (libxmp ptm_load.c)

    private static ExtModule Ptm(byte[] d)
    {
        int ordNum = U16(d, 32), insNum = U16(d, 34), patNum = U16(d, 36), chn = U16(d, 38);
        if (ordNum > 256 || insNum > 255 || patNum > 128 || chn > 32) throw new InvalidDataException("PTM 머리말이 이상합니다.");
        var m = NewModule("Poly Tracker PTM " + d[30] + "." + d[29].ToString("x2"), chn);
        m.Title = ExtModule.Text(d, 0, 28);
        for (int i = 0; i < ordNum; i++) m.Orders.Add(d[96 + i]);
        for (int c = 0; c < chn; c++) m.ChannelPan[c] = Pan((d[64 + c] & 15) << 4);
        int p = 608;
        var ofs = new int[insNum];
        var lens = new int[insNum];
        for (int i = 0; i < insNum; i++, p += 80)
        {
            int type = U8(d, p), vol = U8(d, p + 13), c4 = U16(d, p + 14);
            ofs[i] = U32(d, p + 18);
            int len = U32(d, p + 22), lb = U32(d, p + 26), le = U32(d, p + 30);
            var s = new ExtSample { Name = ExtModule.Text(d, p + 48, 28), FileName = ExtModule.Text(d, p + 1, 12) };
            s.Is16Bit = (type & 16) != 0;
            if (s.Is16Bit) { len >>= 1; lb >>= 1; le >>= 1; }
            s.Loop = (type & 12) != 0; s.PingPong = (type & 8) != 0;
            s.LoopStart = lb; s.LoopEnd = le;
            s.Volume = Math.Min(64, vol);
            s.C5Speed = c4 > 0 ? c4 * 2.0 : C5();
            lens[i] = (type & 3) == 1 ? len : 0;
            m.Samples.Add(s);
        }
        for (int i = 0; i < patNum; i++)
        {
            var pat = new ExtPattern(64, chn);
            m.Patterns.Add(pat);
            int seg = U16(d, 352 + i * 2);
            if (seg == 0) continue;
            int q = seg * 16, r = 0;
            var seen = new bool[32];
            while (r < 64 && q < d.Length)
            {
                int b = d[q++];
                if (b == 0) { r++; Array.Clear(seen, 0, 32); continue; }
                int c = b & 0x1F;
                if (seen[c]) throw new InvalidDataException("PTM 패턴이 이상합니다.");
                seen[c] = true;
                var cell = new ExtCell();
                if ((b & 0x20) != 0)
                {
                    int n = U8(d, q), ins = U8(d, q + 1); q += 2;
                    cell.Note = n == 255 ? ExtModule.NoteNone : n == 254 ? ExtModule.NoteOff : Note(n + 12);
                    cell.Instrument = (byte)ins;
                }
                if ((b & 0x40) != 0)
                {
                    int fxt = U8(d, q), fxp = U8(d, q + 1); q += 2;
                    if (fxt > 0x17) fxt = fxp = 0;
                    switch (fxt)
                    {
                        case 0x0D: fxt = FX_IT_BREAK; break;
                        case 0x0E: if ((fxp >> 4) == 8) { fxt = FX_SETPAN; fxp = (fxp & 15) << 4; } break;
                        case 0x10: fxt = FX_GLOBALVOL; break;
                        case 0x11: fxt = FX_MULTI_RETRIG; break;
                        case 0x12: fxt = FX_FINE_VIBRATO; break;
                        case 0x13: case 0x14: case 0x15: case 0x16: case 0x17: fxt = fxp = 0; break;   // 음 미끄럼 · 거꾸로: XM에 없음
                    }
                    Fx(ref cell, fxt, fxp);
                }
                if ((b & 0x80) != 0) Vol(ref cell, U8(d, q++) + 1);
                if (c < chn) pat[r, c] = cell;
            }
        }
        for (int i = 0; i < insNum; i++)
        {
            if (lens[i] == 0) continue;
            int q = ofs[i];
            var s = m.Samples[i];
            // 8BDIFF: 바이트 줄 전체에 차분 (16bit는 풀린 바이트 둘이 한 표본)
            s.Data = SampleData(d, ref q, lens[i], s.Is16Bit, SampleFlags.Delta8);
        }
        OneInstrumentPerSample(m);
        return m;
    }
}
