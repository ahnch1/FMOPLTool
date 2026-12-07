using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AdlibComposer.Audio;
using AdlibComposer.Formats;

namespace AdlibComposer.SelfTest;

/// <summary>hoot 남코 WSG 메인 CPU 보드 (HootWsgMain, v2.5.23~): 배치 ↔ Playable 일치, 실제 zip (HOOT_SONGS = 곡마다, HOOT_PC = 많이 돈 PC).</summary>
public static class HootWsgMainTests
{
    /// <summary>실-zip 이름 (MAME 세트 = hoot archive).</summary>
    public static readonly string[] Archives = { "pacman", "jrpacman", "rallyx", "nrallyxb" };

    public static void Run(Action<string, bool, string> check)
    {
        var bad = HootWsgMain.Layouts.Keys.Where(k => { var p = k.Split('/'); return !HootArchive.Playable(p[0], p[1]); }).ToList();
        check("hoot wsg main: every layout is Playable (HootArchive.WsgMain)", bad.Count == 0, string.Join(" ", bad));
        string root = SopTests.FindDir("_incoming");
        string folder = root == null ? null : Path.Combine(root, "Hootarchive", "roms");
        if (folder == null || !Directory.Exists(folder)) { Console.WriteLine("SKIP  hoot wsg main real files (_incoming/Hootarchive/roms not found)"); return; }
        foreach (var arc in Archives)
        {
            string zip = Path.Combine(folder, arc + ".zip");
            if (!File.Exists(zip)) { Console.WriteLine("SKIP  hoot wsg main " + arc + " (zip not found)"); continue; }
            string dir = ZipFolder.Extract(zip);
            var hoot = Directory.GetFiles(dir, "*" + HootArchive.Extension).Select(HootArchive.Load).FirstOrDefault(x => HootWsgMain.Handles(x.Driver, x.Type));
            if (hoot == null) { check("hoot wsg main " + arc + ": .hoot entry", false, "none"); continue; }
            if (Environment.GetEnvironmentVariable("HOOT_SONGS") != null)
            {
                foreach (var t in hoot.Titles) Console.WriteLine("  " + arc + " 0x" + t.Code.ToString("X2") + " " + Measure(hoot, dir, t.Code, 6).note + " | " + t.Title);
                continue;
            }
            // 무음 기준선: 요청 없이 같은 시간 → 데모가 소리를 내지 않아야 요청이 먹었다고 볼 수 있음
            var quiet = Measure(hoot, dir, -1, 6);
            var r = (sound: false, note: "");
            int code = 0;
            foreach (var c in hoot.Titles.Select(t => t.Code).Take(6)) { code = c; r = Measure(hoot, dir, code, 6); if (r.sound) break; }
            check("hoot wsg main " + arc + " (" + hoot.Type + "): song 0x" + code.ToString("X2") + " makes sound in 6 s (quiet without request)", r.sound && !quiet.sound, r.note + " | quiet: " + quiet.note);
        }
    }

    public static (bool sound, string note) Measure(HootArchive.Entry e, string dir, int code, double seconds)
    {
        var m = HootWsgMain.Boot(e, name => { string f = HootArchive.FindFile(dir, name); return f != null ? File.ReadAllBytes(f) : null; });
        if (Environment.GetEnvironmentVariable("HOOT_PC") != null) m.PcCount = new Dictionary<int, int>();
        if (code >= 0) m.Play(code);
        else m.Play(0x100);   // 아무 비트도 안 켬 (기록만 새로 시작)
        m.RunSeconds(seconds);
        if (m.PcCount != null) Console.WriteLine("  PC: " + string.Join(" ", m.PcCount.OrderByDescending(x => x.Value).Take(24).Select(x => x.Key.ToString("X4") + ":" + x.Value)));
        // 소리: 15XX 음량 (reg 3 · 11 · 19) 0 아닌 쓰기
        int vol = m.Log.Count(x => (x.reg & 7) == 3 && x.val != 0 && x.t > 0);
        bool sound = vol >= 1 && m.Log.Count >= 20;   // 사이렌 등은 음량을 한 번만 씀
        string note = "vol " + vol + ", writes " + m.Log.Count + ", irq " + m.Irqs + ", PC " + m.Cpu.PC.ToString("X4")
            + (m.Missing.Count > 0 ? ", missing " + string.Join(" ", m.Missing.Take(3)) : "") + (m.Unsupported.Count > 0 ? ", unsupported " + string.Join(" ", m.Unsupported) : "");
        return (sound, note);
    }
}
