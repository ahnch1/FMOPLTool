using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AdlibComposer.Audio;

namespace AdlibComposer.SelfTest;

/// <summary>ORG (Organya, v2.5.29~): 머리 읽기 · 길이 · 선율 · 드럼 소리 · 팬 · 되돌이 없는 곡의 끝.</summary>
public static class OrganyaTests
{
    /// <summary>작은 Org-02 곡: 걸음 100ms, 되돌이 0~16, 채널 0 = 파형 0 (건반 48, 걸음 0 · 4 · 8 · 12), 채널 8 = Bass01 (걸음 0 · 8), 채널 1 = 오른쪽 팬 끝 (걸음 2).</summary>
    public static byte[] MakeSong(string version = "Org-02", uint loopStart = 0, uint loopEnd = 16)
    {
        var o = new List<byte>(System.Text.Encoding.ASCII.GetBytes(version));
        void U16(int v) { o.Add((byte)v); o.Add((byte)(v >> 8)); }
        void U32(uint v) { o.AddRange(BitConverter.GetBytes(v)); }
        U16(100); o.Add(4); o.Add(4); U32(loopStart); U32(loopEnd);
        var notes = new (uint pos, byte key, byte len, byte vol, byte pan)[16][];
        for (int i = 0; i < 16; i++) notes[i] = new (uint, byte, byte, byte, byte)[0];
        notes[0] = new[] { (0u, (byte)48, (byte)2, (byte)200, (byte)6), (4u, (byte)52, (byte)2, (byte)200, (byte)6), (8u, (byte)55, (byte)2, (byte)200, (byte)6), (12u, (byte)60, (byte)2, (byte)200, (byte)6) };
        notes[1] = new[] { (2u, (byte)60, (byte)1, (byte)200, (byte)12) };
        notes[8] = new[] { (0u, (byte)30, (byte)1, (byte)200, (byte)6), (8u, (byte)30, (byte)1, (byte)200, (byte)6) };
        for (int i = 0; i < 16; i++) { U16(1000); o.Add(0); o.Add(0); U16(notes[i].Length); }
        for (int i = 0; i < 16; i++)
        {
            foreach (var n in notes[i]) U32(n.pos);
            foreach (var n in notes[i]) o.Add(n.key);
            foreach (var n in notes[i]) o.Add(n.len);
            foreach (var n in notes[i]) o.Add(n.vol);
            foreach (var n in notes[i]) o.Add(n.pan);
        }
        return o.ToArray();
    }

    private static double Rms(short[] pcm, int from, int to, int ch)
    {
        double s = 0; int n = 0;
        for (int i = from; i < to && i * 2 + ch < pcm.Length; i++) { double v = pcm[i * 2 + ch]; s += v * v; n++; }
        return n == 0 ? 0 : Math.Sqrt(s / n);
    }

    public static void Run(Action<string, bool, string> check)
    {
        var song = MakeSong();
        var t = Organya.Parse(song);
        check("org: header (Org-02, tempo 100, loop 0..16, 3 channels used)", t != null && t.Version == 2 && t.Tempo == 100 && t.LoopEnd == 16 && t.Used == 3 && !t.NonLooping,
            t == null ? "null" : t.Version + " " + t.Tempo + " " + t.LoopStart + ".." + t.LoopEnd + " used " + t.Used);
        check("org: not an ORG → null", Organya.Parse(new byte[200]) == null && Organya.Parse(System.Text.Encoding.ASCII.GetBytes("Org-04" + new string('\0', 200))) == null, "");
        check("org: length = loop end + one more loop (3.2 s)", Math.Abs(Organya.Seconds(t) - 3.2) < 1e-9, Organya.Seconds(t).ToString("0.###"));

        var pcm = Organya.RenderPcm(song, 1.6);
        int step = Organya.Rate / 10;
        double first = Rms(pcm, 0, step, 0), silentGap = Rms(pcm, (int)(2.5 * step), (int)(3.5 * step), 0);
        check("org: melody + drum sound on step 0, louder than the rest between notes", first > 500 && first > silentGap * 2, "rms " + first.ToString("0") + " / " + silentGap.ToString("0"));
        // 걸음 2: 채널 1 팬 12 = 오른쪽만 (왼쪽 0) — 채널 0은 길이 2로 걸음 2에서 끝남, 드럼은 아직 울릴 수 있어 오른쪽이 더 큼만 봄
        double l2 = Rms(pcm, 2 * step + 50, 3 * step - 50, 0), r2 = Rms(pcm, 2 * step + 50, 3 * step - 50, 1);
        check("org: pan 12 note is right-heavy", r2 > l2 * 1.3, "L " + l2.ToString("0") + " R " + r2.ToString("0"));

        var v = Organya.Render(song, "test");
        check("org: Render → self-running chip, fade 4 s", v.SelfRunning != null && Math.Abs(v.FadeSeconds - 4) < 1e-9 && v.SourceFormat.Contains("Org-02"), v.SourceFormat);
        check("org: .org is a chip song", AdlibComposer.Audio.ChipSongs.IsChipSong("x.org"), "");

        // 되돌이 안에 음표가 없음 (되돌이 20..40) → 걸음 20에서 끝
        var once = Organya.Parse(MakeSong("Org-01", 20, 40));
        var p = new Organya.Player(once);
        int samples = 0;
        while (!p.Ended && samples < Organya.Rate * 10) { p.Generate(out _, out _); samples++; }
        check("org: non-looping song ends at loop start (step 20 = 2 s), Org-01 drums load", once.NonLooping && p.Ended && Math.Abs(samples - 20 * step) <= 1, samples + " samples");
    }
}
