using System;
using System.IO;
using System.Linq;
using AdlibComposer.Audio;
using AdlibComposer.Formats;

namespace AdlibComposer.SelfTest;

/// <summary>hoot 세가 SG-1000 (HootSg1000 → Sgc 기종 3, v2.5.24~): Playable, 실제 zip (HOOT_SONGS = 곡마다).</summary>
public static class HootSg1000Tests
{
    /// <summary>실-zip 이름 (hoot archive, _incoming/Hootarchive/sc3000).</summary>
    public static readonly string[] Archives = { "sc_congobongo", "sc_starjackerv1", "sc_chaknpop", "sc_blackonyx", "sc_pitfall2v1", "sc_mikie", "sc_hero" };

    public static void Run(Action<string, bool, string> check)
    {
        check("hoot sg1000: sega/sg1000 is Playable and handled", HootArchive.Playable("sega", "sg1000") && HootSg1000.Handles("sega", "sg1000"), "");
        check("hoot sg1000: CRC32 (\"123456789\" = CBF43926h)", HootSg1000.Crc32(System.Text.Encoding.ASCII.GetBytes("123456789")) == 0xCBF43926u, "");
        string root = SopTests.FindDir("_incoming");
        string folder = root == null ? null : Path.Combine(root, "Hootarchive", "sc3000");
        if (folder == null || !Directory.Exists(folder)) { Console.WriteLine("SKIP  hoot sg1000 real files (_incoming/Hootarchive/sc3000 not found)"); return; }
        foreach (var arc in Archives)
        {
            string zip = Path.Combine(folder, arc + ".zip");
            if (!File.Exists(zip)) { Console.WriteLine("SKIP  hoot sg1000 " + arc + " (zip not found)"); continue; }
            string dir = ZipFolder.Extract(zip);
            var hoot = Directory.GetFiles(dir, "*" + HootArchive.Extension).Select(HootArchive.Load).FirstOrDefault(x => HootSg1000.Handles(x.Driver, x.Type));
            if (hoot == null) { check("hoot sg1000 " + arc + ": .hoot entry", false, "none"); continue; }
            if (Environment.GetEnvironmentVariable("HOOT_SONGS") != null)
            {
                foreach (var t in hoot.Titles) Console.WriteLine("  " + arc + " 0x" + t.Code.ToString("X2") + " " + Measure(hoot, dir, t.Code, 6).note + " | " + t.Title);
                continue;
            }
            var r = Measure(hoot, dir, hoot.Titles[0].Code, 6);
            check("hoot sg1000 " + arc + ": first song 0x" + hoot.Titles[0].Code.ToString("X2") + " makes sound in 6 s", r.sound, r.note);
        }
    }

    public static (bool sound, string note) Measure(HootArchive.Entry e, string dir, int code, double seconds)
    {
        VgmSong v;
        try { v = HootSg1000.Render(e, dir, code, seconds, 0); }
        catch (Exception ex) { return (false, ex.GetType().Name + ": " + ex.Message); }
        return MeasureVgm(v);
    }

    /// <summary>SN76489 쓰기 (VGM 50h): 음량 (감쇠 &lt; 15) 2번 이상 · 주기 2번 이상이면 소리.</summary>
    public static (bool sound, string note) MeasureVgm(VgmSong v)
    {
        if (v == null) return (false, "no render");
        int writes = 0, loud = 0, tones = 0;
        for (int p = v.DataOffset; p < v.DataEnd; p += Math.Max(1, VgmFormat.CommandLength(v.Data, p)))
        {
            if (v.Data[p] != 0x50) continue;
            int b = v.Data[p + 1];
            writes++;
            if ((b & 0x90) == 0x90 && (b & 0x0F) != 0x0F) loud++;      // 음량 (감쇠 < 15)
            else if ((b & 0x90) == 0x80) tones++;                       // 주기 첫 바이트
        }
        return (loud >= 2 && tones >= 2, "sn " + writes + ", loud " + loud + ", tone " + tones);
    }
}
