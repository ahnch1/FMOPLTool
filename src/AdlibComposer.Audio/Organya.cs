// ORG (Organya, Studio Pixel — 동굴 이야기): JTE의 ORG Player v1.08 (in_org.c, WTFPL v2 — modizer libs/libpixel/libpixel/src/organya)를 옮김.
// 파형 100개 · 드럼 표본 (Resources/organya.bin.gz)도 같은 곳의 .inc 표 그대로 (Studio Pixel 공식 악기).
// 원본과 다른 점: 섞은 값을 8비트로 자르지 않고 16비트로 (× 128), Org-03 드럼은 Org-02 표를 씀 (원본은 Org-01 · 02만 드럼 표를 고름).
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using AdlibComposer.Audio.Chips;
using AdlibComposer.Formats;

namespace AdlibComposer.Audio;

/// <summary>
/// Organya 곡 (.org, Org-01 · 02 · 03): 16채널 걸음 시퀀서 — 0~7 = 선율 (256표본 파형 100개 중 하나), 8~15 = 드럼 (22,050Hz 8비트 표본).
/// 머리 = "Org-0n" · 템포 (걸음 ms) · 박 · 마디 · 되돌이 시작 · 끝 걸음, 채널마다 음높이 보정 · 악기 · pi (짧게) · 음표 수, 그다음 채널마다 음표 (자리 · 건반 · 길이 · 음량 · 팬 열).
/// 재생 = 스스로 도는 칩 (44,100Hz). 길이 = 되돌이 끝까지 + 되돌이 한 번 더 + 4초 줄임 (되돌이 안에 음표가 없으면 되돌이 시작에서 끝).
/// </summary>
public static class Organya
{
    public static readonly string[] Extensions = { ".org" };
    public const int Rate = 44100, Channels = 16, WaveLength = 256;
    public const double FadeSeconds = 4, MaxSeconds = 1800;

    // ------------------------------------------------------------ 악기 표 (Resources/organya.bin.gz)

    private static byte[] wave100;
    private static Dictionary<string, byte[]> drums;
    private static readonly string[] TableNames =
    {
        "Wave100", "Bass01", "Bass02", "Snare01", "Snare02", "Tom01", "HiClose", "HiOpen", "Crash", "Per01", "Per02", "Bass03", "Tom02",
        "Bass01Beta", "CrashBeta", "HiCloseBeta", "HiOpenBeta", "Snare01Beta",
        "Bass04", "Bass05", "Snare03", "Snare04", "HiClos2", "HiOpen2", "HiClos3", "HiOpen3", "Crash02", "RevSym", "Ride01", "Tom03", "Tom04", "Orcdrm", "Bell", "Cat",
    };
    /// <summary>Org-01 (베타) 드럼 0~11.</summary>
    private static readonly string[] DrumsV1 = { "Bass01Beta", "Bass02", "Snare01Beta", "Snare02", "Tom01", "HiCloseBeta", "HiOpenBeta", "CrashBeta", "Per01", "Per02", "Bass03", "Tom02" };
    /// <summary>Org-02 드럼 0~27 (12~ = OrgMaker 2).</summary>
    private static readonly string[] DrumsV2 =
    {
        "Bass01", "Bass02", "Snare01", "Snare02", "Tom01", "HiClose", "HiOpen", "Crash", "Per01", "Per02", "Bass03", "Tom02",
        "Bass04", "Bass05", "Snare03", "Snare04", "HiClos2", "HiOpen2", "HiClos3", "HiOpen3", "Crash02", "RevSym", "Ride01", "Tom03", "Tom04", "Orcdrm", "Bell", "Cat",
    };

    private static void LoadTables()
    {
        if (wave100 != null) return;
        var d = new Dictionary<string, byte[]>();
        using (var s = typeof(Organya).Assembly.GetManifestResourceStream("AdlibComposer.Audio.organya.bin.gz") ?? throw new InvalidDataException("organya.bin.gz 자원이 없습니다."))
        using (var g = new GZipStream(s, CompressionMode.Decompress))
        using (var br = new BinaryReader(g))
        {
            if (new string(br.ReadChars(4)) != "ORGW") throw new InvalidDataException("organya.bin.gz 머리가 틀립니다.");
            int n = br.ReadInt32();
            for (int i = 0; i < n && i < TableNames.Length; i++) d[TableNames[i]] = br.ReadBytes(br.ReadInt32());
        }
        drums = d;
        wave100 = d["Wave100"];
    }

    // ------------------------------------------------------------ 곡

    public sealed class Note { public uint Position; public byte Key, Len, Vol, Pan; }

    public sealed class Track
    {
        public ushort Pitch;
        public byte Inst, Pi;
        public Note[] Notes = new Note[0];
    }

    public sealed class Tune
    {
        public int Version;
        public ushort Tempo;
        public byte Steps, Beats;
        public uint LoopStart, LoopEnd;
        public readonly Track[] Tracks = new Track[Channels];
        /// <summary>되돌이 안 (시작 &lt; 자리 &lt; 끝)에 음표가 없음 → 되돌이 시작에서 끝남.</summary>
        public bool NonLooping;
        public int Used { get { int n = 0; foreach (var t in Tracks) if (t.Notes.Length > 0) n++; return n; } }
    }

    public static Tune Parse(byte[] d)
    {
        if (d == null || d.Length < 18 + Channels * 6) return null;
        if (d[0] != 'O' || d[1] != 'r' || d[2] != 'g' || d[3] != '-' || d[4] != '0' || d[5] < '1' || d[5] > '3') return null;
        var t = new Tune { Version = d[5] - '0' };
        int p = 6;
        t.Tempo = (ushort)(d[p] | d[p + 1] << 8); p += 2;
        t.Steps = d[p++]; t.Beats = d[p++];
        t.LoopStart = BitConverter.ToUInt32(d, p); p += 4;
        t.LoopEnd = BitConverter.ToUInt32(d, p); p += 4;
        var counts = new int[Channels];
        for (int i = 0; i < Channels; i++)
        {
            var tr = new Track { Pitch = (ushort)(d[p] | d[p + 1] << 8), Inst = d[p + 2], Pi = d[p + 3] };
            counts[i] = d[p + 4] | d[p + 5] << 8;
            p += 6;
            t.Tracks[i] = tr;
        }
        t.NonLooping = true;
        for (int i = 0; i < Channels; i++)
        {
            int n = counts[i];
            if (n == 0) continue;
            if (p + n * 8L > d.Length) throw new InvalidDataException("ORG 음표가 파일 끝을 넘습니다.");
            var notes = new Note[n];
            for (int j = 0; j < n; j++)
            {
                notes[j] = new Note { Position = BitConverter.ToUInt32(d, p) }; p += 4;
                if (notes[j].Position > t.LoopStart && notes[j].Position < t.LoopEnd) t.NonLooping = false;
            }
            for (int j = 0; j < n; j++) notes[j].Key = d[p++];
            for (int j = 0; j < n; j++) notes[j].Len = d[p++];
            for (int j = 0; j < n; j++) notes[j].Vol = d[p++];
            for (int j = 0; j < n; j++) notes[j].Pan = d[p++];
            t.Tracks[i].Notes = notes;
        }
        return t;
    }

    // ------------------------------------------------------------ 재생기 (원본 load_org · set_step · get_576_samples)

    public sealed class Player
    {
        private sealed class Chan
        {
            public byte[] Block; public int BlockOffset; public uint Length;
            public int Freq;
            public double Pos;
            public double Wave;
            public uint PlayPosition; public byte Key, Len, Pan; public bool Dimmed; public int Vol;
            public bool Muted;
        }

        private readonly Tune t;
        private readonly Chan[] ch = new Chan[Channels];
        private uint step, tick;
        private readonly uint ticksPerStep, endStep;
        public bool Ended { get; private set; }

        public Player(Tune tune)
        {
            LoadTables();
            t = tune;
            ticksPerStep = (uint)Math.Max(1, tune.Tempo * Rate / 1000);
            endStep = tune.LoopStart > 0 ? tune.LoopStart : LastStep(tune) + 1;
            for (int i = 0; i < Channels; i++)
            {
                var tr = tune.Tracks[i];
                var c = new Chan();
                if (i < Channels / 2)
                {
                    c.Block = wave100; c.BlockOffset = tr.Inst * WaveLength; c.Length = WaveLength + 1;
                    c.Freq = 44100 + tr.Pitch - 1000;
                }
                else
                {
                    var names = tune.Version == 1 ? DrumsV1 : DrumsV2;
                    if (tr.Inst < names.Length) { c.Block = drums[names[tr.Inst]]; c.Length = (uint)c.Block.Length; }
                    c.Freq = 22050 + tr.Pitch - 1000;
                }
                ch[i] = c;
            }
            ClearSound();
            SetStep(0);
        }

        private void ClearSound()
        {
            foreach (var c in ch) { c.Pos = -2.0; c.PlayPosition = 0; c.Len = 0; }
        }

        /// <summary>원본 set_step (되돌이는 끝없이 — 길이는 바깥에서 자름).</summary>
        private bool SetStep(uint newStep)
        {
            step = newStep;
            if (step >= endStep && t.NonLooping) return true;
            if (step == t.LoopEnd && t.LoopEnd > t.LoopStart) { ClearSound(); return SetStep(t.LoopStart); }
            for (int i = 0; i < Channels; i++)
            {
                var c = ch[i];
                var notes = t.Tracks[i].Notes;
                if (c.Len > 0) c.Len--;
                for (int j = (int)c.PlayPosition; j < notes.Length; j++)
                {
                    var n = notes[j];
                    if (n.Position != step) continue;
                    c.PlayPosition = (uint)(j + 1);
                    if (n.Key != 0xFF)
                    {
                        c.Key = n.Key;
                        c.Len = t.Tracks[i].Pi != 0 ? (byte)1 : n.Len;
                        c.Pos = -1.0;
                        c.Dimmed = false;
                    }
                    if (n.Vol != 0xFF)
                    {
                        c.Vol = n.Vol + 50;
                        if (i < Channels / 2 && c.Dimmed) c.Vol = 3 * c.Vol / 4;
                    }
                    if (n.Pan != 0xFF) c.Pan = n.Pan;
                }
            }
            return false;
        }

        private int Sample(Chan c, int index)
        {
            int k = c.BlockOffset + index;
            return k >= 0 && k < c.Block.Length ? c.Block[k] : 0;
        }

        /// <summary>스테레오 표본 하나 (16비트).</summary>
        public void Generate(out short left, out short right)
        {
            if (Ended) { left = right = 0; return; }
            double l = 0, r = 0;
            for (int i = 0; i < Channels; i++)
            {
                var c = ch[i];
                if (c.Pos < -1.0 || c.Block == null) continue;
                if (((i < Channels / 2 && c.Len <= 0) || i >= Channels / 2) && c.Pos > 0.0 && (uint)c.Pos >= c.Length + 1)
                {
                    c.Pos = -2.0; c.Wave = 0;
                    continue;
                }
                double frac = c.Pos - Math.Floor(c.Pos);
                int ip = (int)c.Pos;
                double w = 0;
                if (i >= Channels / 2)
                {
                    if (ip > 0) w = (Sample(c, ip - 1) - 0x80) * (1.0 - frac);
                    if ((uint)ip + 1 < c.Length) w += (Sample(c, ip) - 0x80) * frac;
                }
                else
                {
                    if (ip > 0) w = (sbyte)Sample(c, ip - 1) * (1.0 - frac);
                    if ((uint)ip + 1 < c.Length) w += (sbyte)Sample(c, ip) * frac;
                }
                c.Wave = (short)(w * (c.Vol / 256.0));   // 원본: short wave에 넣음 (잘림)
                if (c.Muted) continue;
                double pl = Math.Min(1.0, 1.5 - c.Pan / 8.0), pr = Math.Min(1.0, c.Pan / 8.0);
                l += c.Wave * pl; r += c.Wave * pr;
            }
            left = SoundChips.Clip(l * 128); right = SoundChips.Clip(r * 128);

            for (int i = 0; i < Channels; i++)
            {
                var c = ch[i];
                if (c.Pos < -1.0 || c.Block == null) continue;
                double move = i < Channels / 2 ? Math.Pow(2.0, c.Key / 12.0 - 2.4) : c.Key / 28.0;
                move = Math.Abs(move) * c.Freq / Rate;
                c.Pos += move;
                if (!c.Dimmed && c.Pos >= c.Length) { c.Vol = 3 * c.Vol / 4; c.Dimmed = true; }
                while (i < Channels / 2 && c.Pos >= c.Length && c.Len > 0) c.Pos -= c.Length;
            }
            if (++tick >= ticksPerStep)
            {
                tick = 0;
                if (SetStep(step + 1)) Ended = true;
            }
        }

        public void SetMute(int i, bool m) { if (i >= 0 && i < Channels) ch[i].Muted = m; }
        public bool Active(int i) { return i >= 0 && i < Channels && ch[i].Pos >= -1.0 && ch[i].Block != null && ch[i].Vol > 0; }
        public float Level(int i) { return Active(i) ? (float)Math.Min(1.0, ch[i].Vol / 304.0) : 0; }
        public double Frequency(int i)
        {
            if (i >= Channels / 2 || !Active(i)) return 0;
            // 한 파형 (256표본)을 도는 빠르기: 걸음 × 44,100 ÷ 256
            return Math.Pow(2.0, ch[i].Key / 12.0 - 2.4) * ch[i].Freq / WaveLength;
        }
    }

    // ------------------------------------------------------------ 길이 · 불러오기

    /// <summary>곡 길이 (초): 되돌이가 있으면 끝까지 + 되돌이 한 번 더, 없으면 되돌이 시작까지.</summary>
    public static double Seconds(Tune t)
    {
        double ms = t.NonLooping || t.LoopEnd <= t.LoopStart
            ? (double)t.LoopStart * t.Tempo
            : ((double)t.LoopEnd + (t.LoopEnd - t.LoopStart)) * t.Tempo;
        if (t.NonLooping && t.LoopStart == 0) ms = (double)LastStep(t) * t.Tempo + 2000;
        return Math.Min(MaxSeconds, ms / 1000.0);
    }

    private static uint LastStep(Tune t)
    {
        uint m = 0;
        foreach (var tr in t.Tracks) foreach (var n in tr.Notes) m = Math.Max(m, n.Position + n.Len);
        return m;
    }

    public static VgmSong Load(string path)
    {
        var v = Render(File.ReadAllBytes(path), Path.GetFileNameWithoutExtension(path));
        v.FilePath = path;
        return v;
    }

    public static VgmSong Render(byte[] data, string title)
    {
        var t = Parse(data) ?? throw new InvalidDataException("ORG (Organya) 곡이 아닙니다.");
        double seconds = Seconds(t);
        bool loops = !t.NonLooping && t.LoopEnd > t.LoopStart;
        double fade = loops ? FadeSeconds : 0;
        var w = new VgmWriter { Title = title ?? "", System = "PC (Organya)", Notes = "ORG" };
        w.Wait((long)((seconds + fade) * Rate));
        var v = VgmFormat.Read(w.ToArray());
        v.TitleEn = title ?? "";
        v.FadeSeconds = fade;
        v.SelfRunningName = "Organya";
        v.SelfRunning = () => new Chip(t);
        v.SourceFormat = "ORG (Organya, Org-0" + t.Version + ") · " + t.Used + "채널 · 걸음 " + t.Tempo + "ms" + (loops ? "" : " · 되돌이 없음");
        return v;
    }

    /// <summary>시험용: 앞 seconds초를 44,100Hz 스테레오 16비트로.</summary>
    public static short[] RenderPcm(byte[] data, double seconds)
    {
        var p = new Player(Parse(data) ?? throw new InvalidDataException("ORG (Organya) 곡이 아닙니다."));
        int n = (int)(seconds * Rate);
        var o = new short[n * 2];
        for (int i = 0; i < n; i++) { p.Generate(out o[i * 2], out o[i * 2 + 1]); }
        return o;
    }

    /// <summary>스스로 도는 칩 (채널 = 16: 선율 8 · 드럼 8).</summary>
    public sealed class Chip : ISoundChip, ISelfRunningChip
    {
        private readonly Tune tune;
        private Player p;
        private int used;
        public Chip(Tune t) { tune = t; p = new Player(t); }
        public string Name { get { return "Organya"; } }
        public int NativeRate { get { return Rate; } }
        public int ChannelCount { get { return Channels; } }
        public string ChannelLabel(int c) { return c < Channels / 2 ? "W" + (c + 1) : "D" + (c - Channels / 2 + 1); }
        public void Reset() { p = new Player(tune); }
        public void Write(int port, int reg, int value) { }
        public void Generate(out int left, out int right)
        {
            p.Generate(out short l, out short r);
            left = l; right = r;
            for (int i = 0; i < Channels; i++) if (p.Active(i)) used |= 1 << i;
        }
        public void Skip(double seconds) { long n = (long)(seconds * Rate); for (long i = 0; i < n; i++) p.Generate(out _, out _); }
        public int VoicesUsed { get { return used; } }
        public void SetMute(int c, bool m) { p.SetMute(c, m); }
        public void SetPitch(int c, double ratio) { }
        public double ChannelFrequency(int c) { return p.Frequency(c); }
        public float ChannelLevel(int c) { return p.Level(c); }
        public bool ChannelActive(int c) { return p.Active(c); }
    }
}
