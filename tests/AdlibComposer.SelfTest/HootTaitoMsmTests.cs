using System;
using System.IO;
using System.Linq;
using AdlibComposer.Audio;
using AdlibComposer.Audio.Chips;
using AdlibComposer.Formats;

namespace AdlibComposer.SelfTest;

/// <summary>hoot 타이토 Z80 + AY + MSM5232 (HootTaitoMsm: flstory · nycaptor · msisaac · buggychl) + MSM5232 칩: 실제 zip, 진단 (HOOT_SONGS = 곡마다).</summary>
public static class HootTaitoMsmTests
{
    public static readonly string[] Archives = { "flstory", "onna34ro", "victnine", "40love", "fieldday", "nycaptor", "cyclshtg", "wyvernf0", "msisaac", "buggychl" };

    public static void Run(Action<string, bool, string> check)
    {
        // MSM5232: 음 0x21 (8' = 440Hz @ 2,119,040Hz) 키온 → 8' 출력 켜면 소리, 키오프 뒤 (ARM 0) 릴리스로 줄어듦
        var msm = new Msm5232(2119040, 44100);
        msm.Write(0, 0x0C, 0x12);   // 묶음 1: 8'만, ARM = 1 (키오프까지 유지)
        msm.Write(0, 0x00, 0x80 | 0x21);
        double sum = 0; int cross = 0, prev = 0;
        for (int i = 0; i < 44100; i++) { msm.Generate(out int l, out _); sum += (double)l * l; if (prev <= 0 && l > 0) cross++; prev = l; }
        double rms = Math.Sqrt(sum / 44100);
        check("MSM5232: pitch 0x21 on 8' = 440 Hz at 2,119,040 Hz clock", rms > 50 && Math.Abs(cross - 440) <= 3, "rms " + rms.ToString("0") + ", " + cross + " Hz");
        msm.Write(0, 0x00, 0x21);
        for (int i = 0; i < 44100; i++) msm.Generate(out _, out _);
        msm.Generate(out int after, out _);
        msm.Write(0, 0x0C, 0x02);   // ARM = 0: 키오프 = 릴리스
        check("MSM5232: key off → release to silence", Math.Abs(after) < 5, after.ToString());

        // VGM 안 C9h → VgmPlayer
        var w = new VgmWriter();
        foreach (var (r, val) in new[] { (0x0C, 0x0F), (0x00, 0x80 | 0x30) }) w.Write(new byte[] { HootTaitoMsm.Msm5232Command, (byte)r, (byte)val, 0 });
        w.Wait(44100);
        var v = VgmFormat.Read(w.ToArray());
        v.Msm5232Clock = 2000000;
        var p = new VgmPlayer(); p.Start(v, 0, null);
        double peak = 0;
        for (int i = 0; i < 44100; i++) { p.Step(); p.Generate(out double l, out _); peak = Math.Max(peak, Math.Abs(l)); }
        check("VGM MSM5232 (in-app C9h) plays", v.ChipSummary.Contains("MSM5232") && peak > 100, "peak " + peak.ToString("0") + ", " + v.ChipSummary);
        check("hoot taito flstory · nycaptor · msisaac · buggychl: playable, own board",
            HootArchive.Playable("taito", "flstory") && HootArchive.Playable("taito", "buggychl") && HootTaitoMsm.Handles("Taito", "NYCaptor") && HootTaitoMsm.Handles("taito", "msisaac") && !HootTaitoMsm.Handles("taito", "taitosj"), "");

        string root = SopTests.FindDir("_incoming");
        string folder = root == null ? null : Path.Combine(root, "Hootarchive", "roms");
        if (folder == null || !Directory.Exists(folder)) { Console.WriteLine("SKIP  hoot taito msm5232 real files (_incoming/Hootarchive/roms not found)"); return; }
        bool all = Environment.GetEnvironmentVariable("HOOT_SONGS") != null;
        foreach (var arc in Archives)
        {
            string zip = Path.Combine(folder, arc + ".zip");
            if (!File.Exists(zip)) { Console.WriteLine("SKIP  hoot taito msm5232 " + arc + " (zip not found)"); continue; }
            string dir = ZipFolder.Extract(zip);
            var hoot = Directory.GetFiles(dir, "*" + HootArchive.Extension).Select(HootArchive.Load).FirstOrDefault(x => HootTaitoMsm.Handles(x.Driver, x.Type));
            if (hoot == null) { check("hoot taito msm5232 " + arc + ": .hoot entry", false, "none"); continue; }
            if (all)
            {
                foreach (var t in hoot.Titles) Console.WriteLine("  " + arc + " 0x" + t.Code.ToString("X2") + " " + Measure(hoot, dir, t.Code, 8).note + " | " + t.Title);
                continue;
            }
            var r = (sound: false, note: "");
            int code = 0;
            foreach (var t in hoot.Titles.Take(6)) { code = t.Code; r = Measure(hoot, dir, code, 8); if (r.sound) break; }
            check("hoot taito msm5232 " + arc + ": song 0x" + code.ToString("X2") + " makes sound in 8 s", r.sound, r.note);
        }
    }

    public static (bool sound, string note) Measure(HootArchive.Entry e, string dir, int code, double seconds)
    {
        var m = HootTaitoMsm.Boot(e, name => { string f = HootArchive.FindFile(dir, name); return f != null ? File.ReadAllBytes(f) : null; });
        m.Play(code);
        m.RunSeconds(seconds);
        int ay = m.Log.Count(x => x.t > 0 && x.chip <= 1 && x.reg >= 8 && x.reg <= 10 && (x.val & 0x1F) != 0);
        int key = m.Log.Count(x => x.t > 0 && x.chip == 2 && x.reg < 8 && (x.val & 0x80) != 0);
        int ctl = m.Log.Count(x => x.chip == 2 && (x.reg == 0x0C || x.reg == 0x0D) && (x.val & 0x0F) != 0);
        string note = "ay vol " + ay + " msm keyon " + key + " (out on " + ctl + "), writes " + m.Log.Count + ", irq " + m.Irqs + " nmi " + m.Nmis + " latch " + m.LatchReads + ", PC " + m.Cpu.PC.ToString("X4")
            + (m.OtherWrites.Count > 0 ? ", other " + string.Join(" ", m.OtherWrites.OrderByDescending(x => x.Value).Take(5).Select(x => x.Key.ToString("X4") + ":" + x.Value)) : "")
            + (m.OtherReads.Count > 0 ? ", reads " + string.Join(" ", m.OtherReads.OrderByDescending(x => x.Value).Take(5).Select(x => x.Key.ToString("X4") + ":" + x.Value)) : "")
            + (m.Missing.Count > 0 ? ", missing " + string.Join(" ", m.Missing) : "") + (m.Unsupported.Count > 0 ? ", unsupported " + string.Join(" ", m.Unsupported) : "");
        return (ay + key > 0 && (key == 0 || ctl > 0 || ay > 0), note);
    }
}
