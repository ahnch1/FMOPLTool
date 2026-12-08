using System;
using System.IO;
using System.Linq;
using AdlibComposer.Audio;
using AdlibComposer.Audio.Chips;
using AdlibComposer.Formats;

namespace AdlibComposer.SelfTest;

/// <summary>K005289 칩 + hoot 코나미 GX400 보드 (HootKonamiGx400): gradius · gwarrior · twinbee (Bubble System) · konamigt 실제 zip, 진단 (HOOT_ZIP · HOOT_SONGS · HOOT_PC · HOOT_WAV).</summary>
public static class HootKonamiGx400Tests
{
    public static void Run(Action<string, bool, string> check)
    {
        check("hoot konami gx400: playable, own board", HootArchive.Playable("konami", "gx400") && HootKonamiGx400.Handles("Konami", "gx400") && !HootKonamiGx400.Handles("konami", "ddribble"), "");
        ChipTests(check);

        string root = SopTests.FindDir("_incoming");
        string want = Environment.GetEnvironmentVariable("HOOT_ZIP");
        foreach (string name in want != null ? want.Split(',') : new[] { "gradius", "gwarrior", "twinbee", "konamigt" })
        {
            string zip = root == null ? null : Path.Combine(root, "Hootarchive", "roms", name + ".zip");
            if (zip == null || !File.Exists(zip)) { Console.WriteLine("SKIP  hoot " + name + " (zip not found)"); continue; }
            string dir = ZipFolder.Extract(zip);
            var all = Directory.GetFiles(dir, "*" + HootArchive.Extension).Select(HootArchive.Load).Where(x => HootKonamiGx400.Handles(x.Driver, x.Type)).ToList();
            if (all.Count == 0) { check("hoot " + name + ": .hoot entry", false, "none"); continue; }
            foreach (var hoot in all)
            {
                if (hoot.Titles.Count == 0) continue;
                if (Environment.GetEnvironmentVariable("HOOT_SONGS") != null)
                {
                    foreach (var t in hoot.Titles) Console.WriteLine("  " + hoot.Archive + " 0x" + t.Code.ToString("X2") + " " + Measure(hoot, dir, t.Code, 8).note + " | " + t.Title);
                    continue;
                }
                var first = hoot.Titles.First();
                var r = Measure(hoot, dir, first.Code, 8);
                check("hoot " + hoot.Archive + ": song 0x" + first.Code.ToString("X2") + " makes sound in 8 s", r.sound, r.note);
            }
        }
    }

    /// <summary>K005289만: PROM 사각파 (앞 16 = Fh, 뒤 16 = 0), 피치 0FFFh − 0F00h = FFh → 클럭 / (32 × 256) Hz, 볼륨 Fh.</summary>
    private static void ChipTests(Action<string, bool, string> check)
    {
        var prom = new byte[0x200];
        for (int i = 0; i < 0x200; i++) prom[i] = (byte)((i & 0x1F) < 16 ? 0xF : 0);
        var c = new K005289(1789772.5, prom);
        c.ControlA(0x0F); c.Ld1(0xF00); c.Tg1();
        int max = int.MinValue, min = int.MaxValue, flips = 0, prev = 0, n = 32 * 256 * 4;
        for (int i = 0; i < n; i++) { int s = c.Step(); max = Math.Max(max, s); min = Math.Min(min, s); if (i > 0 && Math.Sign(s) != Math.Sign(prev)) flips++; prev = s; }
        double f = c.Frequency(0);
        check("k005289: square PROM → ±level wave at clock/(32·(pitch+1))", max == 7 * 15 * 64 && min == -8 * 15 * 64 && flips >= 7 && flips <= 9 && Math.Abs(f - 1789772.5 / (32 * 256.0)) < 0.01, "max " + max + " min " + min + " flips " + flips + " f " + f.ToString("0.0"));
    }

    public static (bool sound, string note) Measure(HootArchive.Entry e, string dir, int code, double seconds)
    {
        var m = HootKonamiGx400.Boot(e, name => { string f = HootArchive.FindFile(dir, name); return f != null ? File.ReadAllBytes(f) : null; });
        if (Environment.GetEnvironmentVariable("HOOT_PC") != null) m.PcCount = new System.Collections.Generic.Dictionary<int, int>();
        m.Request(code);
        double peak = 0, sum = 0; long n = (long)(seconds * 44100);
        string wav = Environment.GetEnvironmentVariable("HOOT_WAV");
        var pcm = wav != null ? new System.Collections.Generic.List<short>() : null;
        long scc0 = m.SccWrites;
        for (long i = 0; i < n; i++)
        {
            m.Generate(out int l, out int r); double a = Math.Max(Math.Abs(l), Math.Abs(r)) / 32768.0; peak = Math.Max(peak, a); sum += a;
            if (pcm != null) { pcm.Add((short)l); pcm.Add((short)r); }
        }
        if (pcm != null) HootSetaTests.WriteWav(Path.Combine(wav, e.Archive + "_" + code.ToString("X2") + ".wav"), pcm);
        string note = "peak " + peak.ToString("0.000") + " avg " + (sum / n).ToString("0.0000") + ", psg writes " + m.PsgWrites + ", k5289 " + (m.SccWrites - scc0)
            + ", irq " + m.Irqs + " nmi " + m.Nmis + " latch " + m.LatchReads + ", PC " + m.Cpu.PC.ToString("X4")
            + (m.OtherWrites.Count > 0 ? ", other " + string.Join(" ", m.OtherWrites.OrderByDescending(x => x.Value).Take(5).Select(x => x.Key.ToString("X4") + ":" + x.Value)) : "")
            + (m.OtherReads.Count > 0 ? ", reads " + string.Join(" ", m.OtherReads.OrderByDescending(x => x.Value).Take(5).Select(x => x.Key.ToString("X4") + ":" + x.Value)) : "")
            + (m.Missing.Count > 0 ? ", missing " + string.Join(" ", m.Missing) : "") + (m.Unsupported.Count > 0 ? ", unsupported " + string.Join(" ", m.Unsupported) : "");
        if (m.PcCount != null) note += "\n    PCs " + string.Join(" ", m.PcCount.OrderByDescending(x => x.Value).Take(24).Select(x => x.Key.ToString("X4") + ":" + x.Value));
        return (peak > 0.01, note);
    }
}
