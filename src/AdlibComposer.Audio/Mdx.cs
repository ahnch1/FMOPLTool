// MDX 재생: mdxplay (Daisuke Nagano, GPL 2.0 — modizer libs/mdxplay) mdxmml_ym2151.c (명령 · 트랙) + mdx2151.c (OPM 쓰기 · 소프트 LFO) + pcm8.c (→ Pcm8Chip)를 옮김.
// 셈은 원본 그대로 (int · long long, C 나눗셈). 다른 것 하나: 틱 시간 = 타이머 B 그대로 (원본은 1ms 격자에 44표본 — 0.2% 빠르고 들쭉날쭉).
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using AdlibComposer.Formats;

namespace AdlibComposer.Audio;

/// <summary>
/// MDX (X68000 MXDRV 곡) + PDX (ADPCM 음색) → VGM: YM2151 (OPM, 4MHz) 쓰기 + PCM8 (이 프로그램 안 명령 DFh, <see cref="Pcm8Chip"/>).
/// <para>파일: 제목 (Shift_JIS, 0x0D 0x0A 0x1A로 끝) → PDX 이름 (0으로 끝) → 여기가 기준: 음색 위치 (2바이트 BE) · 트랙 위치들.
/// 트랙 = 9 (FM 8 + PCM 1), 첫 트랙이 E8로 시작하면 16 (PCM8: PCM 8). 음색 27바이트: 번호 · FL/CON · 슬롯 마스크 · DT1/MUL · TL · KS/AR · AME/D1R · DT2/D2R · D1L/RR.</para>
/// <para>원본 그대로: 음량 = 캐리어 TL을 (127 − 음색 TL) × 음량 (v0~15 = 85~125, @v = 255 − 값) ÷ 127로 매 틱 씀, 소프트 음높이 LFO (톱니 · 사각 · 세모),
/// 음량 LFO (EB)와 키온 늦춤 (F0)은 원본도 무시. 끝: 모든 트랙이 끝나거나, 가장 덜 돈 트랙이 <see cref="Loops"/>번 되돌아가면 원본 페이드 (5틱마다 주 음량 −1).</para>
/// </summary>
public static class Mdx
{
    public static readonly string[] Extensions = { ".mdx" };
    public const double OpmClock = 4000000, MaxSeconds = 600;
    /// <summary>재생: 이만큼 되돌아가면 원본 페이드 (modizer 최대 되풀이 설정과 같은 뜻).</summary>
    public const int Loops = 2;

    public sealed class Header
    {
        public string Title = "", PdxName = "";
        public int Base, VoiceOffset;
        public int[] Tracks;
        public readonly Dictionary<int, byte[]> Voices = new Dictionary<int, byte[]>();
        public byte[] Data;
    }

    /// <summary>원본 mdx_open_mdx · mdx_get_voice_parameter와 같은 자리 (제목 끝이 1024바이트 안에 없으면 MDX 아님).</summary>
    public static Header ReadHeader(byte[] d)
    {
        int t = -1;
        for (int i = 0; i + 2 < d.Length && i < 1024; i++) if (d[i] == 0x0D && d[i + 1] == 0x0A && d[i + 2] == 0x1A) { t = i; break; }
        if (t < 0) throw new InvalidDataException("MDX 파일이 아닙니다 (제목 끝 0x0D 0x0A 0x1A가 없음).");
        int z = Array.IndexOf(d, (byte)0, t + 3);
        if (z < 0 || z + 4 >= d.Length) throw new InvalidDataException("MDX: PDX 이름 끝이 없습니다.");
        var h = new Header { Data = d, Base = z + 1 };
        h.Title = KoreanText.ShiftJis.GetString(d, 0, t).Trim();
        h.PdxName = KoreanText.ShiftJis.GetString(d, t + 3, z - t - 3).Trim();
        h.VoiceOffset = U16(d, h.Base);
        int first = h.Base + U16(d, h.Base + 2);
        int n = first < d.Length && d[first] == 0xE8 ? 16 : 9;
        h.Tracks = new int[n];
        for (int i = 0; i < n; i++) h.Tracks[i] = h.Base + U16(d, h.Base + 2 + 2 * i);
        for (int p = h.Base + h.VoiceOffset; d.Length - p >= 27; p += 27)
        {
            var v = new byte[27];
            Array.Copy(d, p, v, 0, 27);
            h.Voices[v[0]] = v;
        }
        return h;
    }

    /// <summary>MDX 옆의 PDX (이름 그대로 · .PDX 붙여서, 대소문자 무시). 없으면 null.</summary>
    public static string FindPdx(string mdxPath, string pdxName)
    {
        if (string.IsNullOrWhiteSpace(pdxName)) return null;
        string dir = Path.GetDirectoryName(Path.GetFullPath(mdxPath)) ?? ".";
        var want = new List<string> { pdxName };
        if (!pdxName.EndsWith(".pdx", StringComparison.OrdinalIgnoreCase)) want.Add(pdxName + ".PDX");
        foreach (var f in Directory.GetFiles(dir))
            foreach (var w in want)
                if (string.Equals(Path.GetFileName(f), Path.GetFileName(w), StringComparison.OrdinalIgnoreCase)) return f;
        return null;
    }

    public static VgmSong Load(string path)
    {
        var d = File.ReadAllBytes(path);
        var h = ReadHeader(d);
        string pdx = FindPdx(path, h.PdxName);
        var v = Render(d, pdx != null ? File.ReadAllBytes(pdx) : null);
        v.FilePath = path;
        if (v.TitleJp.Length == 0 && v.TitleEn.Length == 0) v.TitleEn = Path.GetFileNameWithoutExtension(path);
        v.SourceFormat = "MDX" + (h.PdxName.Length > 0 ? " + " + (pdx != null ? Path.GetFileName(pdx) : h.PdxName + " (없음)") : "") + " · 트랙 " + h.Tracks.Length;
        if (h.PdxName.Length > 0 && pdx == null) v.UnsupportedChips.Add("PDX 없음: " + h.PdxName);
        return v;
    }

    /// <summary>타이머 B 한 번 = 1024 × (256 − TB) / 4MHz (표본).</summary>
    private static double TickSamples(int tb) { return 1024.0 * (256 - tb) / OpmClock * VgmSong.Rate; }

    /// <summary>MDX (+ PDX)를 VGM으로.</summary>
    public static VgmSong Render(byte[] mdx, byte[] pdx, double maxSeconds = MaxSeconds)
    {
        var h = ReadHeader(mdx);
        var bank = pdx != null && h.PdxName.Length > 0 ? new MdxPdx(pdx) : null;
        var vw = new VgmWriter { System = "X68000 (MDX)", Notes = "MDX (mdxplay) → VGM", Title = h.Title };
        vw.SetClock(VgmWriter.ClockYm2151, OpmClock);
        var o = new VgmOut(vw, bank != null);
        var drv = new Driver(h, bank, o, Loops);
        double time = 0, limit = maxSeconds * VgmSong.Rate;
        long at = 0;
        while (time < limit && drv.Tick())
        {
            time += TickSamples(drv.Tempo);
            long t = (long)time;
            if (t > at) { vw.Wait(t - at); at = t; }
        }
        var v = VgmFormat.Read(vw.ToArray());
        v.TitleJp = h.Title;
        v.TitleEn = "";
        if (o.UsedPcm) v.MdxPcm8 = bank;
        if (time >= limit) v.FadeSeconds = 4;   // 끝 전에 잘림
        if (drv.PcmTracksUsed && bank == null && h.PdxName.Length == 0) v.UnsupportedChips.Add("(ADPCM 트랙이 있지만 PDX 이름이 없음)");
        return v;
    }

    /// <summary>
    /// 시험용: 기준 프로그램 (tests/refharness/mdx_harness.c)과 같은 기록 — OPM 쓰기 "w 레지스터 값" (16진), PCM8 부름 "pn 채널 음색" (음색 없음 = −1) · "pf" · "pv" · "pp" · "pr",
    /// 주 음량 바뀜 "pm", 틱마다 "t 템포". 되풀이 페이드 없음 (원본 max_infinite_loops = 0과 같음).
    /// pcmOut이 있으면 원본 시간 격자 (1ms = 44표본)로 PCM8만 섞은 44,100Hz 스테레오 16bit (기준 프로그램 출력과 같은 값).
    /// </summary>
    public static string Trace(byte[] mdx, byte[] pdx, double seconds, Stream pcmOut = null)
    {
        var h = ReadHeader(mdx);
        var bank = pdx != null ? new MdxPdx(pdx) : null;
        var o = new TraceOut(bank, pcmOut != null && bank != null && h.PdxName.Length > 0 ? new Pcm8Chip(bank) : null);
        var buf = new byte[44 * 4];
        var drv = new Driver(h, bank, o, 0);
        // 멈춤 시점만 원본 격자로 (틱마다 µs 정수 누적, 1ms = 44표본)
        long st = 0, et = 0, samples = 0, limit = (long)(seconds * 44100);
        while (samples < limit && drv.Tick())
        {
            o.Text.Append("t ").Append(drv.Tempo).Append('\n');
            st += 1000 * 1024 * (256 - drv.Tempo) / 4000;
            while (st > et)
            {
                if (pcmOut != null)
                {
                    for (int i = 0; i < 44; i++)
                    {
                        int l = 0, r = 0;
                        o.Chip?.Generate(out l, out r);
                        short sl = SoundChips.Clip(l), sr = SoundChips.Clip(r);
                        buf[i * 4] = (byte)sl; buf[i * 4 + 1] = (byte)(sl >> 8); buf[i * 4 + 2] = (byte)sr; buf[i * 4 + 3] = (byte)(sr >> 8);
                    }
                    pcmOut.Write(buf, 0, buf.Length);
                }
                samples += 44; et += 1000;
            }
        }
        return o.Text.ToString();
    }

    // ------------------------------------------------------------ 출력

    private interface IOut
    {
        void Opm(int reg, int value);
        /// <summary>PCM8 부름: kind = <see cref="Pcm8Chip.Op"/>.</summary>
        void Pcm(int kind, int ch, int value);
    }

    private sealed class VgmOut : IOut
    {
        private readonly VgmWriter w;
        private readonly bool pcm;
        public bool UsedPcm;
        public VgmOut(VgmWriter w, bool pcm) { this.w = w; this.pcm = pcm; }
        public void Opm(int reg, int value) { w.Write(0x54, (byte)reg, (byte)value); }
        public void Pcm(int kind, int ch, int value)
        {
            if (!pcm) return;
            if (kind == Pcm8Chip.Op.NoteOn) UsedPcm = true;
            w.Write(0xDF, (byte)(kind << 3 | (ch & 7)), (byte)value, (byte)(value >> 8));
        }
    }

    private sealed class TraceOut : IOut
    {
        public readonly StringBuilder Text = new StringBuilder();
        private readonly MdxPdx bank;
        public readonly Pcm8Chip Chip;
        public TraceOut(MdxPdx bank, Pcm8Chip chip) { this.bank = bank; Chip = chip; }
        public void Opm(int reg, int value) { Text.Append("w ").Append((reg & 0xff).ToString("x")).Append(' ').Append((value & 0xff).ToString("x")).Append('\n'); }
        public void Pcm(int kind, int ch, int value)
        {
            Chip?.Write(0, kind << 3 | ch, value);
            switch (kind)
            {
                case Pcm8Chip.Op.NoteOn: Text.Append("pn ").Append(ch).Append(' ').Append(bank != null && bank.Data[value] != null ? value : -1).Append('\n'); break;
                case Pcm8Chip.Op.NoteOff: Text.Append("pf ").Append(ch).Append('\n'); break;
                case Pcm8Chip.Op.Volume: Text.Append("pv ").Append(ch).Append(' ').Append(value).Append('\n'); break;
                case Pcm8Chip.Op.Pan: Text.Append("pp ").Append(value).Append('\n'); break;
                case Pcm8Chip.Op.Freq: Text.Append("pr ").Append(ch).Append(' ').Append(value).Append('\n'); break;
                case Pcm8Chip.Op.Master: Text.Append("pm ").Append(value).Append('\n'); break;
            }
        }
    }

    // ------------------------------------------------------------ 드라이버 (원본 옮김)

    private sealed class TrackWork
    {
        public int Ptr;
        public long Counter, Gate;
        public int Voice, Volume, VolumeNormal, Note, Phase, Q1, Q2, Detune, Portament;
        public int LoopDepth;
        public readonly int[] LoopCounter = new int[1025];
        public int InfiniteLoops;
        public bool PLfo, ALfo, HLfo;
        public int PForm, PClock, PDepth, AForm, AClock, ADepth, LfoDelay;
        public bool WaitingSync, KeyoffDisable, LastVolumeNormal;

        /// <summary>원본 loop_counter[i] — i = −1은 구조체에서 바로 앞인 loop_depth (깊이 0에서 F5가 오면 원본이 그 자리를 읽고 씀).</summary>
        public int Lc(int i) { return i == -1 ? LoopDepth : i >= 0 && i < LoopCounter.Length ? LoopCounter[i] : 0; }
        public void SetLc(int i, int v) { if (i == -1) LoopDepth = v; else if (i >= 0 && i < LoopCounter.Length) LoopCounter[i] = v; }
    }

    private sealed class Lfo { public bool Flag; public int Form, Clock, Depth, Depth2; }

    private sealed class OpmWork
    {
        public bool HlfoFlag;
        public int HlfoVal, LfoDelay;
        public readonly Lfo Plfo = new Lfo(), Alfo = new Lfo();
        public long Portament;
        public int DetOct, DetScale, DetDetune;
        public int Note, NoteOn, Volume, Pan;
        public readonly int[] TotalLevel = new int[4];
        public int Step, LfoStep;
        public readonly int[] FreqReg = new int[3];
        public int Algorithm, SlotMask;
    }

    private static readonly int[] VolConv = { 85, 87, 90, 93, 95, 98, 101, 103, 106, 109, 111, 114, 117, 119, 122, 125 };
    private static readonly int[] NoteCode = { 0, 1, 2, 4, 5, 6, 8, 9, 10, 12, 13, 14 };
    private static readonly int[,] IsVolSet = { { 0, 0, 0, 1 }, { 0, 0, 0, 1 }, { 0, 0, 0, 1 }, { 0, 0, 0, 1 }, { 0, 0, 1, 1 }, { 0, 1, 1, 1 }, { 0, 1, 1, 1 }, { 1, 1, 1, 1 } };
    private static readonly int[] MasterVolTable =
    {
        0, 18, 28, 36, 42, 46, 51, 54, 57, 60, 62, 65, 67, 69, 70, 72, 74, 75, 77, 78, 79, 81, 82, 83, 84, 85, 86, 87, 88, 89, 90, 90,
        91, 92, 93, 93, 94, 95, 96, 96, 97, 97, 98, 99, 99, 100, 100, 101, 102, 102, 103, 103, 104, 104, 105, 105, 105, 106, 106, 107, 107, 108, 108, 109,
        109, 109, 110, 110, 111, 111, 111, 112, 112, 112, 113, 113, 113, 114, 114, 114, 115, 115, 115, 116, 116, 116, 117, 117, 117, 117, 118, 118, 118, 119, 119, 119,
        119, 120, 120, 120, 120, 121, 121, 121, 122, 122, 122, 122, 122, 123, 123, 123, 123, 124, 124, 124, 124, 125, 125, 125, 125, 125, 126, 126, 126, 126, 127, 127,
    };

    private sealed class Driver
    {
        private readonly byte[] data;
        private readonly int tracks;
        private readonly TrackWork[] tr = new TrackWork[16];
        private readonly OpmWork[] opm = new OpmWork[8];
        private readonly byte[][] voice = new byte[256][];
        private readonly int[] regMap = new int[256];
        private readonly Lfo hlfo = new Lfo();
        private bool hlfoSync;
        private int fmMaster = 127;
        private readonly IOut o;
        private readonly MdxPdx pdx;
        private readonly int maxLoops;
        private int fadeOut, fadeOutWait, masterVolume = 127, pcmMaster = Pcm8Chip.MaxVolume;
        private bool allFinished;
        public int Tempo = 200;
        public bool PcmTracksUsed;

        public Driver(Header h, MdxPdx pdx, IOut o, int maxLoops)
        {
            data = h.Data;
            tracks = h.Tracks.Length;
            this.o = o;
            this.pdx = pdx;
            this.maxLoops = maxLoops;
            for (int i = 0; i < 256; i++) voice[i] = h.Voices.TryGetValue(i, out var v) ? v : new byte[27];
            for (int i = 0; i < 16; i++) tr[i] = new TrackWork();
            for (int i = 0; i < 8; i++) opm[i] = new OpmWork();
            // mdx_init_track_work_area_ym2151
            for (int i = 0; i < tracks; i++)
            {
                var t = tr[i];
                t.Counter = 1; t.Gate = 1; t.Ptr = h.Tracks[i];
                t.Voice = 0; t.Volume = 64; t.VolumeNormal = 8; t.Note = 0; t.Phase = 3; t.Q1 = 8; t.Q2 = 0; t.Detune = 0; t.Portament = 0;
                t.LoopDepth = 0; t.InfiniteLoops = 0;
                t.PClock = 255; t.AClock = 255;
            }
            // ym2151_reg_init
            for (int i = 0; i < 8; i++) Reg(0x08, i);
            Reg(0x0f, 0); Reg(0x18, 0); Reg(0x19, 0); Reg(0x19, 128); Reg(0x1b, 0);
            for (int i = 0; i < 8; i++) { Reg(0x20 + i, 3 * 64); Reg(0x28 + i, 0); Reg(0x30 + i, 0); Reg(0x38 + i, 0); }
            for (int i = 0; i < 0x20; i++) { Reg(0x40 + i, 0); Reg(0x60 + i, 0); Reg(0x80 + i, 0); Reg(0xa0 + i, 0); Reg(0xc0 + i, 0); Reg(0xe0 + i, 0); }
            for (int i = 0; i < 8; i++)
            {
                var w = opm[i];
                w.Pan = 3; w.FreqReg[0] = w.FreqReg[1] = w.FreqReg[2] = -1; w.TotalLevel[3] = 127;
            }
        }

        private int D(int p) { return p >= 0 && p < data.Length ? data[p] : 0; }

        private void Reg(int adr, int val)
        {
            if (adr > 0xff) return;
            regMap[adr] = val;
            o.Opm(adr, val);
        }

        /// <summary>원본 mdx_parse_mml_ym2151_async 한 번 (한 틱). 끝이면 false.</summary>
        public bool Tick()
        {
            if (allFinished) return false;
            if (fadeOut > 0)
            {
                if (fadeOutWait == 0) fadeOutWait = fadeOut;
                fadeOutWait--;
                if (fadeOutWait == 0) masterVolume--;
                if (masterVolume == 0) return false;
            }
            fmMaster = MasterVolTable[Math.Max(0, Math.Min(127, masterVolume * 127 / 127))];
            int pm = masterVolume * 127 / 127;
            if (pm != pcmMaster) { o.Pcm(Pcm8Chip.Op.Master, 0, pm); pcmMaster = pm; }

            allFinished = true;
            int infinite = 32767;
            for (int i = 0; i < tracks; i++)
            {
                var t = tr[i];
                if (t.WaitingSync) continue;
                long count = t.Counter;
                if (count < 0) continue;
                allFinished = false;
                t.Gate--;
                if (t.Gate == 0) NoteOff(i);
                if (i < 8) SetFreqVolume(i);
                count--;
                int guard = 0;
                while (count == 0)
                {
                    count = NewEvent(i);
                    if (++guard > 100000) { count = -1; break; }   // 원본에 없음: 쉼 없는 되풀이 (원본은 멈춤)
                }
                t.Counter = count;
                if (infinite > t.InfiniteLoops) infinite = t.InfiniteLoops;
            }
            if (maxLoops > 0 && infinite >= maxLoops) fadeOut = 5;
            return true;
        }

        private int NewEvent(int t)
        {
            var w = tr[t];
            int ptr = w.Ptr, count = 0, follower = 0;
            int c = D(ptr);
            if (c <= 0x7f)
            {
                NoteOff(t);
                count = c + 1;
                w.Gate = count + 1;
            }
            else if (c <= 0xdf)
            {
                NoteOnCmd(t, c);
                count = D(ptr + 1) + 1;
                Quantize(t, count);
                follower = 1;
            }
            else
            {
                switch (c)
                {
                    case 0xff: if (D(ptr + 1) >= 2) Tempo = D(ptr + 1); follower = 1; break;
                    case 0xfe:
                        if (t < 8) SetReg(D(ptr + 1), D(ptr + 2));
                        if (D(ptr + 1) == 0x12) Tempo = D(ptr + 2);
                        follower = 2; break;
                    case 0xfd: SetVoice(t, D(ptr + 1)); follower = 1; break;
                    case 0xfc: SetPhase(t, D(ptr + 1)); follower = 1; break;
                    case 0xfb: SetVolume(t, D(ptr + 1)); follower = 1; break;
                    case 0xfa: DecVolume(t); break;
                    case 0xf9: IncVolume(t); break;
                    case 0xf8:
                        {
                            int v = D(ptr + 1);
                            if (v < 9) { w.Q1 = v; w.Q2 = 0; } else { w.Q1 = 8; w.Q2 = 0x100 - v; }
                            follower = 1; break;
                        }
                    case 0xf7: w.KeyoffDisable = true; break;
                    case 0xf6:
                        w.SetLc(w.LoopDepth, D(ptr + 1));
                        if (w.LoopDepth < 1024) w.LoopDepth++;
                        follower = 2; break;
                    case 0xf5:
                        {
                            int i = w.LoopDepth - 1;
                            int v = w.Lc(i) - 1;
                            w.SetLc(i, v);
                            if (v == 0) { if (--w.LoopDepth < 0) w.LoopDepth = 0; }
                            else if (D(ptr + 1) >= 0x80) ptr = ptr + 2 - (0x10000 - (D(ptr + 1) * 256 + D(ptr + 2))) - 2;
                            else ptr = ptr + 2 + D(ptr + 1) * 256 + D(ptr + 2) - 2;
                            follower = 2; break;
                        }
                    case 0xf4:
                        if (w.Lc(w.LoopDepth - 1) == 1)
                        {
                            if (--w.LoopDepth < 0) w.LoopDepth = 0;
                            ptr = ptr + 2 + D(ptr + 1) * 256 + D(ptr + 2) - 2 + 2;
                        }
                        follower = 2; break;
                    case 0xf3:
                        if (t < 8)
                        {
                            int v = D(ptr + 1) * 256 + D(ptr + 2);
                            if (D(ptr + 1) >= 0x80) v -= 0x10000;
                            w.Detune = v;
                            SetDetune(t, v);
                        }
                        follower = 2; break;
                    case 0xf2:
                        if (t < 8)
                        {
                            int v = D(ptr + 1) * 256 + D(ptr + 2);
                            if (D(ptr + 1) >= 0x80) v -= 0x10000;
                            w.Portament = v;
                            opm[t].Portament = v; opm[t].Step = 0;
                        }
                        follower = 2; break;
                    case 0xf1:
                        if (D(ptr + 1) == 0) { count = -1; NoteOff(t); follower = 1; }
                        else { ptr = ptr + 2 - (0x10000 - (D(ptr + 1) * 256 + D(ptr + 2))) - 2; w.InfiniteLoops++; follower = 2; }
                        break;
                    case 0xf0: follower = 1; break;
                    case 0xef: { int n = D(ptr + 1); if (n < 16) tr[n].WaitingSync = false; follower = 1; break; }
                    case 0xee: w.WaitingSync = true; count = 1; break;
                    case 0xed:
                        if (t >= 8) o.Pcm(Pcm8Chip.Op.Freq, t - 8, D(ptr + 1));
                        else Reg(0x0f, D(ptr + 1));
                        follower = 1; break;
                    case 0xec:
                        if (D(ptr + 1) == 0x80 || D(ptr + 1) == 0x81) { w.PLfo = D(ptr + 1) == 0x81; PlfoToOpm(t); follower = 1; }
                        else
                        {
                            int v1 = D(ptr + 1), tt = D(ptr + 2) * 256 + D(ptr + 3), d = D(ptr + 4) * 256 + D(ptr + 5);
                            if (d >= 0x8000) d -= 0x10000;
                            if (v1 > 4) d *= 256;
                            w.PForm = v1; w.PClock = tt; w.PDepth = d; w.PLfo = true;
                            PlfoToOpm(t);
                            follower = 5;
                        }
                        break;
                    case 0xeb:
                        if (D(ptr + 1) == 0x80 || D(ptr + 1) == 0x81) { w.ALfo = D(ptr + 1) == 0x81; follower = 1; }
                        else
                        {
                            int d = D(ptr + 4) * 256 + D(ptr + 5);
                            if (D(ptr + 4) >= 0x80) d -= 0x10000;
                            w.AForm = D(ptr + 1); w.AClock = D(ptr + 2) * 256 + D(ptr + 3); w.ADepth = d; w.ALfo = true;
                            follower = 5;
                        }
                        if (t < 8) { var a = opm[t].Alfo; a.Flag = w.ALfo; a.Form = w.AForm; a.Clock = w.AClock; a.Depth = w.ADepth; }   // 원본도 저장만 (소리에 안 씀)
                        break;
                    case 0xea:
                        if (D(ptr + 1) == 0x80 || D(ptr + 1) == 0x81)
                        {
                            w.HLfo = D(ptr + 1) == 0x81;
                            if (t < 8) { opm[t].HlfoFlag = w.HLfo; Reg(0x38 + t, w.HLfo ? opm[t].HlfoVal : 0); }
                            follower = 1;
                        }
                        else
                        {
                            if (t < 8) SetHlfo(t, D(ptr + 1), D(ptr + 2), D(ptr + 3), D(ptr + 4), D(ptr + 5));
                            follower = 5;
                        }
                        break;
                    case 0xe9: w.LfoDelay = D(ptr + 1); if (t < 8) opm[t].LfoDelay = D(ptr + 1); follower = 1; break;
                    case 0xe8: break;
                    case 0xe7:
                        if (D(ptr + 1) == 0) { follower = 1; fadeOut = 5 + 1; }
                        else { follower = 2; fadeOut = D(ptr + 2) + 1; }
                        break;
                    default: count = -1; break;
                }
            }
            w.Ptr = ptr + 1 + follower;
            return count;
        }

        private void NoteOff(int t)
        {
            var w = tr[t];
            if (!w.KeyoffDisable)
            {
                w.Note = -1;
                if (t < 8) { opm[t].NoteOn = 0; opm[t].Portament = 0; }
                else o.Pcm(Pcm8Chip.Op.NoteOff, t - 8, 0);
            }
            w.KeyoffDisable = false;
        }

        private void NoteOnCmd(int t, int note)
        {
            var w = tr[t];
            note -= 0x80;
            w.Note = note;
            if (w.Phase == 0) return;
            if (t < 8) { FmNoteOn(t, note); return; }
            PcmTracksUsed = true;
            if (note < MdxPdx.Tones && pdx != null) o.Pcm(Pcm8Chip.Op.NoteOn, t - 8, note + w.Voice * MdxPdx.Tones);
        }

        private void Quantize(int t, int count)
        {
            var w = tr[t];
            int gate;
            if (w.KeyoffDisable) { gate = count + 2; w.KeyoffDisable = false; }
            else if (w.Q2 > 0) { gate = count - w.Q2; if (gate <= 0) gate = 1; }
            else gate = count * w.Q1 / 8;
            if (gate + 1 < count) gate++;
            w.Gate = gate;
        }

        private void SetPhase(int t, int val)
        {
            tr[t].Phase = val;
            if (t < 8)
            {
                int v = val < 0 ? 0 : val > 3 ? 3 : val;
                if (opm[t].Pan != v) Reg(0x20 + t, (regMap[0x20 + t] & 0x3f) + (v << 6));
                opm[t].Pan = v;
            }
            else o.Pcm(Pcm8Chip.Op.Pan, 0, val);
            if (val == 0)
            {
                if (t < 8) { opm[t].NoteOn = 0; opm[t].Portament = 0; }
                else o.Pcm(Pcm8Chip.Op.NoteOff, t - 8, 0);
            }
        }

        private void VolumeOut(int t, int v)
        {
            if (t < 8) opm[t].Volume = v < 0 ? 0 : v > 127 ? 127 : v;
            else o.Pcm(Pcm8Chip.Op.Volume, t - 8, v);
        }

        private void SetVolume(int t, int val)
        {
            var w = tr[t];
            int v; bool m;
            if (val < 0x10) { w.VolumeNormal = val; v = VolConv[val]; m = true; }
            else if (val >= 0x80) { v = 255 - val; m = false; }
            else { v = 0; m = false; }
            w.Volume = v;
            w.LastVolumeNormal = m;
            VolumeOut(t, v);
        }

        private void IncVolume(int t)
        {
            var w = tr[t];
            if (w.LastVolumeNormal) { if (++w.VolumeNormal > 0x0f) w.VolumeNormal = 0x0f; w.Volume = VolConv[w.VolumeNormal]; }
            else if (++w.Volume > 0x7f) w.Volume = 0x7f;
            VolumeOut(t, w.Volume);
        }

        private void DecVolume(int t)
        {
            var w = tr[t];
            if (w.LastVolumeNormal) { if (--w.VolumeNormal < 0) w.VolumeNormal = 0; w.Volume = VolConv[w.VolumeNormal]; }
            else if (--w.Volume < 0) w.Volume = 0;
            VolumeOut(t, w.Volume);
        }

        private void SetVoice(int t, int val)
        {
            if (t > 7 && val >= MdxPdx.Banks) return;
            tr[t].Voice = val;
            if (t >= 8) return;
            var v = voice[val];
            var w = opm[t];
            int j = regMap[0x20 + t];
            Reg(0x20 + t, (j & 0xc0) + v[1]);
            w.Algorithm = v[1] & 7;
            w.SlotMask = v[2];
            for (int i = 0; i < 4; i++)
            {
                int r = t + i * 8;
                Reg(0x40 + r, v[3 + i]);
                Reg(0x80 + r, v[11 + i]);
                Reg(0xa0 + r, v[15 + i]);
                Reg(0xc0 + r, v[19 + i]);
                Reg(0xe0 + r, v[23 + i]);
                w.TotalLevel[i] = 127 - v[7 + i];
                Reg(0x60 + r, IsVolSet[w.Algorithm, i] == 0 ? v[7 + i] & 0x7f : 127);
            }
        }

        private void SetDetune(int t, int val)
        {
            opm[t].DetOct = val / (64 * 12);
            opm[t].DetScale = (val / 64) % 12;
            opm[t].DetDetune = val % 64;
        }

        private void SetReg(int adr, int val)
        {
            Reg(adr, val);
            if (adr >= 0x60 && adr < 0x80 && val < 128) opm[(adr - 0x60) / 4].TotalLevel[(adr - 0x60) % 4] = 127 - val;
            if (adr >= 0x20 && adr < 0x28) opm[adr - 0x20].Pan = (val & 0xc0) >> 6;
        }

        private void PlfoToOpm(int t)
        {
            if (t >= 8) return;
            var w = tr[t];
            var l = opm[t].Plfo;
            l.Flag = w.PLfo; l.Form = w.PForm; l.Clock = w.PClock; l.Depth = w.PDepth;
            opm[t].LfoStep = 0;
        }

        private void SetHlfo(int t, int v1, int v2, int v3, int v4, int v5)
        {
            hlfo.Form = v1 & 0x03; hlfo.Clock = v2; hlfo.Depth = v3 | 0x80; hlfo.Depth2 = v4 & 0x7f;
            Reg(0x1b, hlfo.Form); Reg(0x18, hlfo.Clock); Reg(0x19, hlfo.Depth); Reg(0x19, hlfo.Depth2);
            hlfoSync = (v1 & 0x40) != 0;
            opm[t].HlfoFlag = true;
            opm[t].HlfoVal = v5;
            Reg(0x38 + t, v5);
        }

        private void FmNoteOn(int t, int n)
        {
            var w = opm[t];
            if (w.Step != 0) w.Portament = 0;
            if (w.NoteOn == 0) { w.Step = 0; w.LfoStep = 0; }
            w.Note = n;
            w.NoteOn = 1;
            w.FreqReg[0] = w.FreqReg[1] = w.FreqReg[2] = -1;
            Reg(0x1b, hlfo.Form); Reg(0x18, hlfo.Clock); Reg(0x19, hlfo.Depth); Reg(0x19, hlfo.Depth2);
            if (w.HlfoFlag && hlfoSync) { Reg(0x01, 0x02); Reg(0x01, 0x00); }
            FreqWrite(t);
            VolumeWrite(t);
        }

        private void SetFreqVolume(int t)
        {
            opm[t].Step++;
            opm[t].LfoStep++;
            FreqWrite(t);
            VolumeWrite(t);
        }

        private void FreqWrite(int t)
        {
            var w = opm[t];
            int ofsO = w.DetOct, ofsS = w.DetScale, ofsF = w.DetDetune, c;
            long f;
            if (w.Portament != 0)
            {
                f = w.Portament * w.Step / 256;
                Carry(ref ofsO, ref ofsS, ref ofsF, f);
            }
            int d = w.LfoStep - w.LfoDelay;
            if (w.Plfo.Flag && d >= 0)
            {
                var l = w.Plfo;
                int cl;
                switch (l.Form)
                {
                    case 0: case 4:
                        if (l.Clock == 0) { f = 0; break; }   // 원본은 0으로 나눔 (멈춤)
                        cl = d % l.Clock;
                        f = unchecked(l.Depth * cl);
                        break;
                    case 1: case 3: case 5: case 7:
                        if (l.Clock == 0) { f = 0; break; }
                        cl = d % (l.Clock * 2);
                        f = cl < l.Clock ? l.Depth / 2 : -(l.Depth / 2);
                        break;
                    case 2: case 6:
                        {
                            int half = l.Clock / 2;
                            if (half == 0) { f = 0; break; }
                            cl = d % (l.Clock * 2);
                            int cc = cl % half;
                            switch (cl / half)
                            {
                                case 0: f = unchecked(l.Depth * cc); break;
                                case 1: f = unchecked(l.Depth * (half - cc)); break;
                                case 2: f = -unchecked(l.Depth * cc); break;
                                case 3: f = -unchecked(l.Depth * (half - cc)); break;
                                default: f = 0; break;
                            }
                            break;
                        }
                    default: f = 0; break;
                }
                f /= 256;
                Carry(ref ofsO, ref ofsS, ref ofsF, f);
            }
            int kf = ofsF;
            c = 0;
            while (kf > 63) { kf -= 64; c++; }
            while (kf < 0) { kf += 64; c--; }
            int scale = c + (w.Note % 12) + ofsS;
            c = 0;
            while (scale > 11) { scale -= 12; c++; }
            while (scale < 0) { scale += 12; c--; }
            scale = NoteCode[scale];
            int oct = c + (w.Note / 12) + ofsO;
            if (oct > 7) oct = 7; else if (oct < 0) oct = 0;
            int key = w.NoteOn != 0 ? w.SlotMask << 3 : 0;
            if (w.FreqReg[0] != oct * 16 + scale) { w.FreqReg[0] = oct * 16 + scale; Reg(0x28 + t, w.FreqReg[0]); }
            if (w.FreqReg[1] != kf * 4) { w.FreqReg[1] = kf * 4; Reg(0x30 + t, w.FreqReg[1]); }
            if (w.FreqReg[2] != key + t) { w.FreqReg[2] = key + t; Reg(0x08, w.FreqReg[2]); }
        }

        /// <summary>원본의 1/64 반음 값 f를 디튠 · 음 · 옥타브에 더함 (원본 셈 그대로).</summary>
        private static void Carry(ref int ofsO, ref int ofsS, ref int ofsF, long f)
        {
            ofsF += (int)(f % 64);
            int c = 0;
            while (ofsF > 63) { ofsF -= 64; c++; }
            while (ofsF < 0) { ofsF += 64; c--; }
            ofsS += c + (int)((f / 64) % 12);
            c = 0;
            while (ofsS > 11) { ofsS -= 12; c++; }
            while (ofsS < 0) { ofsS += 12; c--; }
            ofsO += c + (int)(f / (64 * 12));
        }

        private void VolumeWrite(int t)
        {
            var w = opm[t];
            for (int i = 0; i < 4; i++)
            {
                if (IsVolSet[w.Algorithm, i] == 0) continue;
                int vol = fmMaster * w.Volume * w.TotalLevel[i] / 127 / 127;
                if (vol > 127) vol = 127;
                if (vol < 0) vol = 0;
                Reg(0x60 + t + i * 8, 127 - vol);
            }
        }
    }

    private static int U16(byte[] d, int o) { return o + 1 < d.Length ? (d[o] << 8) | d[o + 1] : 0; }
}
