using System;
using System.IO;
using System.Linq;
using AdlibComposer.Audio;
using AdlibComposer.Formats;

namespace AdlibComposer.SelfTest;

/// <summary>hoot 니치부츠 My Vision (HootMyVision, v2.5.25~): Playable, 실제 zip (HOOT_SONGS = 곡마다).</summary>
public static class HootMyVisionTests
{
    public static readonly string[] Archives = { "tsumesho_mv", "hanafuda_mv", "gomoku_mv", "mahjong_mv" };

    public static void Run(Action<string, bool, string> check)
    {
        check("hoot myvision: nichibutsu/myvision is Playable and handled", HootArchive.Playable("nichibutsu", "myvision") && HootMyVision.Handles("nichibutsu", "myvision"), "");
        string root = SopTests.FindDir("_incoming");
        string folder = root == null ? null : Path.Combine(root, "Hootarchive", "mv");
        if (folder == null || !Directory.Exists(folder)) { Console.WriteLine("SKIP  hoot myvision real files (_incoming/Hootarchive/mv not found)"); return; }
        foreach (var arc in Archives)
        {
            string zip = Path.Combine(folder, arc + ".zip");
            if (!File.Exists(zip)) { Console.WriteLine("SKIP  hoot myvision " + arc + " (zip not found)"); continue; }
            string dir = ZipFolder.Extract(zip);
            var hoot = Directory.GetFiles(dir, "*" + HootArchive.Extension).Select(HootArchive.Load).FirstOrDefault(x => HootMyVision.Handles(x.Driver, x.Type));
            if (hoot == null) { check("hoot myvision " + arc + ": .hoot entry", false, "none"); continue; }
            if (Environment.GetEnvironmentVariable("HOOT_SONGS") != null)
            {
                foreach (var t in hoot.Titles) Console.WriteLine("  " + arc + " 0x" + t.Code.ToString("X2") + " " + Measure(hoot, dir, t.Code, 6).note + " | " + t.Title);
                continue;
            }
            var r = Measure(hoot, dir, hoot.Titles[0].Code, 6);
            check("hoot myvision " + arc + ": first song 0x" + hoot.Titles[0].Code.ToString("X2") + " makes sound in 6 s", r.sound, r.note);
        }
    }

    public static (bool sound, string note) Measure(HootArchive.Entry e, string dir, int code, double seconds)
    {
        var m = HootMyVision.Boot(e, name => { string f = HootArchive.FindFile(dir, name); return f != null ? File.ReadAllBytes(f) : null; });
        if (m.Game == null) return (false, "not in table, crc " + HootSg1000.Crc32(m.Rom).ToString("X8") + (m.Missing.Count > 0 ? ", missing " + string.Join(" ", m.Missing) : ""));
        HootMyVision.Play(m, code);
        HootMyVision.Run(m, seconds);
        int vol = m.Log.Count(x => x.reg >= 8 && x.reg <= 10 && (x.val & 0x1F) != 0);
        int tone = m.Log.Count(x => x.reg <= 5);
        return (vol >= 2 && tone >= 2, "ay " + m.Log.Count + ", vol " + vol + ", tone " + tone + ", PC " + m.Cpu.PC.ToString("X4"));
    }
}
