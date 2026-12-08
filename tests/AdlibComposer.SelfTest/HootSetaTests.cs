using System;
using System.IO;
using System.Linq;
using AdlibComposer.Audio;
using AdlibComposer.Audio.Chips;
using AdlibComposer.Formats;

namespace AdlibComposer.SelfTest;

/// <summary>hoot 세타 계열 X1-010 (HootSeta: 메인 68000 + hoot 패치): 칩 + 실제 zip. 진단: HOOT_ZIP · HOOT_SONGS · HOOT_PC · HOOT_WAV · HOOT_WAIT · HOOT_SECONDS.</summary>
public static class HootSetaTests
{
    public static void Run(Action<string, bool, string> check)
    {
        check("hoot seta family x1-010: playable, own board", HootArchive.Playable("allumer", "madshark") && HootArchive.Playable("athena", "daioh") && HootArchive.Playable("seta", "metafox")
            && HootSeta.Handles("Athena", "stg") && !HootSeta.Handles("seta", "kamenrid"), "");
        ChipTests(check);

        string root = SopTests.FindDir("_incoming");
        string want = Environment.GetEnvironmentVariable("HOOT_ZIP");
        foreach (string name in want != null ? want.Split(',') : new[] { "daioh", "madshark", "metafox" })
        {
            string zip = root == null ? null : Path.Combine(root, "Hootarchive", "roms", name + ".zip");
            if (zip == null || !File.Exists(zip)) { Console.WriteLine("SKIP  hoot " + name + " (zip not found)"); continue; }
            string dir = ZipFolder.Extract(zip);
            var hoot = Directory.GetFiles(dir, "*" + HootArchive.Extension).Select(HootArchive.Load).FirstOrDefault(x => HootSeta.Handles(x.Driver, x.Type));
            if (hoot == null) { check("hoot " + name + ": .hoot entry", false, "none"); continue; }
            string codes = Environment.GetEnvironmentVariable("HOOT_CODES");   // 진단: 16진 코드 범위 "lo-hi"
            if (codes != null)
            {
                var p = codes.Split('-');
                for (int c = Convert.ToInt32(p[0], 16); c <= Convert.ToInt32(p[p.Length - 1], 16); c++) Console.WriteLine("  " + name + " 0x" + c.ToString("X4") + " " + Measure(hoot, dir, c, 3).note);
                continue;
            }
            if (Environment.GetEnvironmentVariable("HOOT_SONGS") != null)
            {
                foreach (var t in hoot.Titles) Console.WriteLine("  " + name + " 0x" + t.Code.ToString("X4") + " " + Measure(hoot, dir, t.Code, 6).note + " | " + t.Title);
                continue;
            }
            var first = hoot.Titles.FirstOrDefault(t => t.Title.IndexOf("stop", StringComparison.OrdinalIgnoreCase) < 0);
            double secs = double.TryParse(Environment.GetEnvironmentVariable("HOOT_SECONDS"), out double hs) ? hs : 6;
            var r = Measure(hoot, dir, first.Code, secs);
            check("hoot " + name + ": song 0x" + first.Code.ToString("X4") + " makes sound in " + secs + " s", r.sound, r.note);
        }
    }

    /// <summary>X1-010 칩만: PCM 사인 (128 표본, 주파수 10h = 1 표본/걸음) → 31250 / 128 = 244Hz, 볼륨 왼쪽만, 끝에서 키 꺼짐 · 파형 + 엔벨로프.</summary>
    private static void ChipTests(Action<string, bool, string> check)
    {
        var rom = new byte[0x100000];
        for (int i = 0; i < 0x10000; i++) rom[0x1000 + i] = (byte)(sbyte)Math.Round(Math.Sin(2 * Math.PI * i / 128) * 100);
        var c = new X1010(16000000) { ReadByte = a => rom[a % rom.Length] };
        c.Write(1, 0xF0);            // 볼륨 왼쪽 F, 오른쪽 0
        c.Write(2, 0x10);            // 주파수 1.0
        c.Write(4, 0x01);            // 시작 1000h
        c.Write(5, 0x100 - 0x11);    // 끝 11000h
        c.Write(0, 0x01);            // 키 온 (PCM)
        int cross = 0, prev = 0, peakL = 0, peakR = 0, n = 31250;
        for (int i = 0; i < n; i++) { c.Step(out int l, out int r); if (prev < 0 && l >= 0) cross++; prev = l; peakL = Math.Max(peakL, Math.Abs(l)); peakR = Math.Max(peakR, Math.Abs(r)); }
        double hz = cross * c.SampleRate / n;
        check("x1-010: PCM sine 128 samples at freq 0x10 = 244 Hz, left only", Math.Abs(hz - 244.1) < 3 && peakL > 3000 && peakR == 0 && c.KeyOns == 1, hz.ToString("0.0") + " Hz, peak " + peakL + "/" + peakR);
        for (int i = 0; i < 40000; i++) c.Step(out _, out _);
        check("x1-010: PCM key off at sample end", !c.SlotActive(0), "");
        // 파형 0 (1000h~107Fh) = 사인, 엔벨로프 1 (0080h~00FFh) = FFh, 피치 400h = 1 표본/걸음
        for (int i = 0; i < 128; i++) { c.Write(0x1000 + i, (byte)(sbyte)Math.Round(Math.Sin(2 * Math.PI * i / 128) * 100)); c.Write(0x80 + i, 0xFF); }
        c.Write(8 + 1, 0); c.Write(8 + 2, 0x00); c.Write(8 + 3, 0x04); c.Write(8 + 4, 0x00); c.Write(8 + 5, 1); c.Write(8, 0x03);
        cross = 0; prev = 0; peakL = 0;
        for (int i = 0; i < n; i++) { c.Step(out int l, out _); if (prev < 0 && l >= 0) cross++; prev = l; peakL = Math.Max(peakL, Math.Abs(l)); }
        hz = cross * c.SampleRate / n;
        check("x1-010: waveform + envelope = 244 Hz", Math.Abs(hz - 244.1) < 3 && peakL > 3000 && c.SlotIsWave(1), hz.ToString("0.0") + " Hz, peak " + peakL);
    }

    public static (bool sound, string note) Measure(HootArchive.Entry e, string dir, int code, double seconds)
    {
        var m = HootSeta.Boot(e, name => { string f = HootArchive.FindFile(dir, name); return f != null ? File.ReadAllBytes(f) : null; });
        bool pc = Environment.GetEnvironmentVariable("HOOT_PC") != null;
        if (pc) { m.PcCount = new System.Collections.Generic.Dictionary<int, int>(); m.X1Writes = new System.Collections.Generic.Dictionary<int, int>(); }
        long keys0 = m.X1.KeyOns;
        if (double.TryParse(Environment.GetEnvironmentVariable("HOOT_WAIT"), out double wait)) m.RunSeconds(wait);
        m.Request(code);
        double peak = 0, sum = 0; long n = (long)(seconds * 44100);
        string wav = Environment.GetEnvironmentVariable("HOOT_WAV");
        var pcm = wav != null ? new System.Collections.Generic.List<short>() : null;
        int used = 0;
        for (long i = 0; i < n; i++)
        {
            m.Generate(out int l, out int rr); double a = Math.Max(Math.Abs(l), Math.Abs(rr)) / 32768.0; peak = Math.Max(peak, a); sum += a;
            if (pcm != null) { pcm.Add((short)l); pcm.Add((short)rr); }
            if ((i & 255) == 0) used |= m.X1.SlotsUsed;
        }
        if (pcm != null) WriteWav(Path.Combine(wav, e.Archive + "_" + code.ToString("X4") + ".wav"), pcm);
        string note = "boot " + m.BootTime.ToString("0.00") + "s" + (m.Ready ? "" : " (not idle)") + " peak " + peak.ToString("0.000") + " avg " + (sum / n).ToString("0.0000")
            + ", keyons " + keys0 + "/" + m.X1.KeyOns + " voices " + used.ToString("X4") + ", vblank L" + m.VblankLevel + " irqs " + m.Irqs + " pit " + m.PitIrqs + ", PC " + m.Cpu.PC.ToString("X6") + " mask " + m.Cpu.IntMask
            + (m.OtherWrites.Count > 0 ? ", other " + string.Join(" ", m.OtherWrites.OrderByDescending(x => x.Value).Take(5).Select(x => x.Key.ToString("X6") + ":" + x.Value)) : "")
            + (m.OtherReads.Count > 0 ? ", reads " + string.Join(" ", m.OtherReads.OrderByDescending(x => x.Value).Take(5).Select(x => x.Key.ToString("X6") + ":" + x.Value)) : "")
            + (m.Missing.Count > 0 ? ", missing " + string.Join(" ", m.Missing) : "") + (m.Unsupported.Count > 0 ? ", unsupported " + string.Join(" ", m.Unsupported) : "");
        if (pc) note += "\n    X1 " + string.Join(" ", m.X1Writes.OrderBy(x => x.Key).Take(120).Select(x => x.Key.ToString("X5") + ":" + x.Value));
        if (pc) note += "\n    PCs " + string.Join(" ", m.PcCount.OrderByDescending(x => x.Value).Take(24).Select(x => x.Key.ToString("X6") + ":" + x.Value));
        return (peak > 0.01, note);
    }

    internal static void WriteWav(string path, System.Collections.Generic.List<short> pcm)
    {
        using var w = new BinaryWriter(File.Create(path));
        int bytes = pcm.Count * 2;
        w.Write("RIFF"u8.ToArray()); w.Write(36 + bytes); w.Write("WAVEfmt "u8.ToArray()); w.Write(16); w.Write((short)1); w.Write((short)2);
        w.Write(44100); w.Write(44100 * 4); w.Write((short)4); w.Write((short)16); w.Write("data"u8.ToArray()); w.Write(bytes);
        foreach (short v in pcm) w.Write(v);
    }
}
