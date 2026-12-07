using System;
using System.IO;
using System.Linq;
using AdlibComposer.Audio;
using AdlibComposer.Formats;

namespace AdlibComposer.SelfTest;

/// <summary>hoot 세가 피코 (HootPico, v2.5.28~): Playable, 실제 zip (HOOT_SONGS = 곡마다).</summary>
public static class HootPicoTests
{
    public static void Run(Action<string, bool, string> check)
    {
        check("hoot pico: sega/pico is Playable and handled", HootArchive.Playable("sega", "pico") && HootPico.Handles("Sega", "PICO") && !HootPico.Handles("sega", "sg1000"), "");
        string root = SopTests.FindDir("_incoming");
        string folder = root == null ? null : Path.Combine(root, "Hootarchive", "pico");
        if (folder == null || !Directory.Exists(folder)) { Console.WriteLine("SKIP  hoot pico real files (_incoming/Hootarchive/pico not found)"); return; }
        bool all = Environment.GetEnvironmentVariable("HOOT_SONGS") != null;
        int entries = 0;
        foreach (var zip in Directory.GetFiles(folder, "*.zip").OrderBy(x => x, StringComparer.OrdinalIgnoreCase))
        {
            string dir = ZipFolder.Extract(zip);
            var hoot = Directory.GetFiles(dir, "*" + HootArchive.Extension).Select(HootArchive.Load).FirstOrDefault(x => HootPico.Handles(x.Driver, x.Type));
            if (hoot == null) continue;
            entries++;
            string name = Path.GetFileNameWithoutExtension(zip);
            if (all)
            {
                foreach (var t in hoot.Titles) Console.WriteLine("  " + name + " 0x" + t.Code.ToString("X2") + " " + HootSg1000Tests.MeasureVgm(Render(hoot, dir, t.Code, 6)).note + " | " + t.Title);
                continue;
            }
            var r = HootSg1000Tests.MeasureVgm(Render(hoot, dir, hoot.Titles[0].Code, 6));
            check("hoot pico " + name + ": first song 0x" + hoot.Titles[0].Code.ToString("X2") + " makes sound in 6 s", r.sound, r.note);
        }
        check("hoot pico: real entries found", entries == 3, entries + " / 3");
    }

    private static VgmSong Render(HootArchive.Entry e, string dir, int code, double seconds)
    {
        try { return HootPico.Render(e, dir, code, seconds, 0); }
        catch (Exception ex) { Console.WriteLine("  (" + ex.GetType().Name + ": " + ex.Message + ")"); return null; }
    }
}
