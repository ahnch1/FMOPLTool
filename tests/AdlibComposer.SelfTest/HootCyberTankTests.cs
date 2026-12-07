using System;
using System.IO;
using System.Linq;
using AdlibComposer.Audio;
using AdlibComposer.Formats;

namespace AdlibComposer.SelfTest;

/// <summary>hoot 타이토 cybertnk (HootCyberTank, Z80 + Y8950 × 2): 실제 zip, 진단 (HOOT_SONGS = 곡마다).</summary>
public static class HootCyberTankTests
{
    public static void Run(Action<string, bool, string> check)
    {
        check("hoot taito cybertnk: playable, own board", HootArchive.Playable("taito", "cybertnk") && HootCyberTank.Handles("TAITO", "cybertnk") && !HootCyberTank.Handles("snk", "cybertnk"), "");

        string root = SopTests.FindDir("_incoming");
        string zip = root == null ? null : Path.Combine(root, "Hootarchive", "roms", "cybertnk.zip");
        if (zip == null || !File.Exists(zip)) { Console.WriteLine("SKIP  hoot cybertnk real files (cybertnk.zip not found)"); return; }
        string dir = ZipFolder.Extract(zip);
        var hoot = Directory.GetFiles(dir, "*" + HootArchive.Extension).Select(HootArchive.Load).FirstOrDefault(x => HootCyberTank.Handles(x.Driver, x.Type));
        if (hoot == null) { check("hoot cybertnk: .hoot entry", false, "none"); return; }
        if (Environment.GetEnvironmentVariable("HOOT_SONGS") != null)
        {
            foreach (var t in hoot.Titles) Console.WriteLine("  cybertnk 0x" + t.Code.ToString("X2") + " " + Measure(hoot, dir, t.Code, 8).note + " | " + t.Title);
            return;
        }
        var first = hoot.Titles.First();
        var r = Measure(hoot, dir, first.Code, 8);
        check("hoot cybertnk: song 0x" + first.Code.ToString("X2") + " makes sound in 8 s", r.sound, r.note);

        // ADPCM 소리 (효과음 중 ADPCM을 쓰는 첫 곡): 재생기에서 실제 소리
        foreach (var t in hoot.Titles)
        {
            var m = HootCyberTank.Boot(hoot, name => { string f = HootArchive.FindFile(dir, name); return f != null ? File.ReadAllBytes(f) : null; });
            m.Play(t.Code); m.RunSeconds(4);
            if (!m.Log.Any(x => x.chip >= 2 && x.reg == 0x07 && (x.val & 0x80) != 0)) continue;
            var song = m.ToVgm(4, 0);
            var pl = new VgmPlayer(); pl.Start(song, 0, null);
            double peak = 0;
            for (int i = 0; i < 44100 * 3; i++) { pl.Step(); pl.Generate(out double l, out double rr); peak = Math.Max(peak, Math.Abs(l)); }
            int c1 = m.Log.Count(x => x.chip == 2), c2 = m.Log.Count(x => x.chip == 3);
            check("hoot cybertnk 0x" + t.Code.ToString("X2") + ": Y8950 ADPCM sounds in the player", song.Y8950AdpcmClock > 0 && peak > 0.01, "peak " + peak.ToString("0.000") + ", adpcm1 " + c1 + " adpcm2 " + c2 + ", chips " + song.ChipSummary);
            return;
        }
        check("hoot cybertnk: some song uses Y8950 ADPCM", false, "none");
    }

    public static (bool sound, string note) Measure(HootArchive.Entry e, string dir, int code, double seconds)
    {
        var m = HootCyberTank.Boot(e, name => { string f = HootArchive.FindFile(dir, name); return f != null ? File.ReadAllBytes(f) : null; });
        m.Play(code);
        m.RunSeconds(seconds);
        int keyOn = m.Log.Count(x => x.t > 0 && x.chip < 2 && ((x.reg >= 0xB0 && x.reg <= 0xB8 && (x.val & 0x20) != 0) || (x.reg == 0xBD && (x.val & 0x1F) != 0)));
        int a1 = m.Log.Count(x => x.t > 0 && x.chip == 2 && x.reg == 0x07 && (x.val & 0x80) != 0), a2 = m.Log.Count(x => x.t > 0 && x.chip == 3 && x.reg == 0x07 && (x.val & 0x80) != 0);
        string note = "key " + keyOn + " adpcm " + a1 + "/" + a2 + ", writes " + m.Log.Count + ", irq " + m.Irqs + " latch " + m.LatchReads + ", PC " + m.Cpu.PC.ToString("X4")
            + (m.OtherWrites.Count > 0 ? ", other " + string.Join(" ", m.OtherWrites.OrderByDescending(x => x.Value).Take(5).Select(x => x.Key.ToString("X4") + ":" + x.Value)) : "")
            + (m.OtherReads.Count > 0 ? ", reads " + string.Join(" ", m.OtherReads.OrderByDescending(x => x.Value).Take(5).Select(x => x.Key.ToString("X4") + ":" + x.Value)) : "")
            + (m.Missing.Count > 0 ? ", missing " + string.Join(" ", m.Missing) : "") + (m.Unsupported.Count > 0 ? ", unsupported " + string.Join(" ", m.Unsupported) : "");
        return (keyOn + a1 + a2 > 0, note);
    }
}
