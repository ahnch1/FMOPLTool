using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AdlibComposer.Audio;
using AdlibComposer.Formats;

namespace AdlibComposer.SelfTest;

/// <summary>hoot 아케이드 Z80 + AY · SN 옛 보드 (HootPsgBoard, v2.5.21~): 배치 ↔ Playable 일치, 실제 zip (HOOT_SONGS = 곡마다, HOOT_PC = 많이 돈 PC).</summary>
public static class HootPsgBoardTests
{
    /// <summary>실-zip 이름 (MAME 세트 = hoot archive).</summary>
    public static readonly string[] Archives = { "circusc", "mikie", "trackfld", "hyperspt", "sbasketb", "bombjack", "solomon", "cop01", "magmax", "tubep", "swimmer", "guzzler", "fcombat", "masao" };

    public static void Run(Action<string, bool, string> check)
    {
        var bad = HootPsgBoard.Layouts.Keys.Where(k => { var p = k.Split('/'); return !HootArchive.Playable(p[0], p[1]); }).ToList();
        check("hoot psg board: every layout is Playable (HootArchive.PsgBoard)", bad.Count == 0, string.Join(" ", bad));
        string root = SopTests.FindDir("_incoming");
        string folder = root == null ? null : Path.Combine(root, "Hootarchive", "roms");
        if (folder == null || !Directory.Exists(folder)) { Console.WriteLine("SKIP  hoot psg board real files (_incoming/Hootarchive/roms not found)"); return; }
        foreach (var arc in Archives)
        {
            string zip = Path.Combine(folder, arc + ".zip");
            if (!File.Exists(zip)) { Console.WriteLine("SKIP  hoot psg board " + arc + " (zip not found)"); continue; }
            string dir = ZipFolder.Extract(zip);
            var hoot = Directory.GetFiles(dir, "*" + HootArchive.Extension).Select(HootArchive.Load).FirstOrDefault(x => HootPsgBoard.Handles(x.Driver, x.Type));
            if (hoot == null) { check("hoot psg board " + arc + ": .hoot entry", false, "none"); continue; }
            if (Environment.GetEnvironmentVariable("HOOT_SONGS") != null)
            {
                foreach (var t in hoot.Titles) Console.WriteLine("  " + arc + " 0x" + t.Code.ToString("X2") + " " + Measure(hoot, dir, t.Code, 8).note + " | " + t.Title);
                continue;
            }
            var r = (sound: false, note: "");
            int code = 0;
            var named = hoot.Titles.Where(t => t.Code != 0).Take(6).Select(t => t.Code).ToList();   // 0 = STOP (곡 범위만 적힌 항목은 1~6)
            var codes = named.Count > 0 ? named : Enumerable.Range(1, 6).ToList();
            foreach (var c in codes) { code = c; r = Measure(hoot, dir, code, 8); if (r.sound) break; }
            check("hoot psg board " + arc + " (" + hoot.Type + "): song 0x" + code.ToString("X2") + " makes sound in 8 s", r.sound, r.note);
        }
    }

    public static (bool sound, string note) Measure(HootArchive.Entry e, string dir, int code, double seconds)
    {
        var m = HootPsgBoard.Boot(e, name => { string f = HootArchive.FindFile(dir, name); return f != null ? File.ReadAllBytes(f) : null; });
        if (Environment.GetEnvironmentVariable("HOOT_PC") != null) m.PcCount = new Dictionary<int, int>();
        m.Play(code);
        m.RunSeconds(seconds);
        if (m.PcCount != null) Console.WriteLine("  PC: " + string.Join(" ", m.PcCount.OrderByDescending(x => x.Value).Take(24).Select(x => x.Key.ToString("X4") + ":" + x.Value)));
        // 소리: AY 음량 (8~10h) 0 아닌 쓰기 · SN 음량 바이트 (1rr1vvvv, vvvv ≠ Fh)
        int ay = m.Log.Count(x => x.chip < 3 && x.reg >= 8 && x.reg <= 10 && (x.val & 0x1F) != 0);
        int sn = m.Log.Count(x => x.chip >= 3 && (x.val & 0x90) == 0x90 && (x.val & 0x0F) != 0x0F);
        bool sound = ay + sn >= 16;
        string note = "ay " + ay + " sn " + sn + ", writes " + m.Log.Count + ", irq " + m.Irqs + " nmi " + m.Nmis + " latch " + m.LatchReads + ", PC " + m.Cpu.PC.ToString("X4")
            + (m.OtherWrites.Count > 0 ? ", other w " + string.Join(" ", m.OtherWrites.OrderByDescending(x => x.Value).Take(5).Select(x => x.Key.ToString("X") + ":" + x.Value)) : "")
            + (m.OtherReads.Count > 0 ? ", r " + string.Join(" ", m.OtherReads.OrderByDescending(x => x.Value).Take(5).Select(x => x.Key.ToString("X") + ":" + x.Value)) : "")
            + (m.Missing.Count > 0 ? ", missing " + string.Join(" ", m.Missing.Take(3)) : "") + (m.Unsupported.Count > 0 ? ", unsupported " + string.Join(" ", m.Unsupported) : "");
        return (sound, note);
    }
}
