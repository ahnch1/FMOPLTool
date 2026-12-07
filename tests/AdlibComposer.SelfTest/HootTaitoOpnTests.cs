using System;
using System.IO;
using System.Linq;
using AdlibComposer.Audio;
using AdlibComposer.Formats;

namespace AdlibComposer.SelfTest;

/// <summary>hoot 타이토 Z80 + YM2203 (HootTaitoOpn: lsasquad · kabukiz …): 실제 zip, 진단 (HOOT_SONGS = 곡마다).</summary>
public static class HootTaitoOpnTests
{
    public static readonly string[] Archives = { "lsasquad", "kabukiz", "tnzsjo", "extrmatn", "plumppop", "chukatai", "insectx", "kageki", "arknoid2j", "kikikai", "kicknrun", "lkage" };

    public static void Run(Action<string, bool, string> check)
    {
        check("hoot taito lsasquad · kabukiz · tnzs 계열: playable, own board",
            new[] { "lsasquad", "kabukiz", "tnzs", "plumppop", "chukatai", "insectx", "kageki", "arkanoid2", "kikikai", "kicknrun", "kage" }.All(t => HootArchive.Playable("taito", t) && HootTaitoOpn.Handles("taito", t))
            && HootTaitoOpn.Handles("Taito", "LSASquad") && !HootTaitoOpn.Handles("taito", "flstory") && HootTaitoOpn.LayoutOf("tnzs", "extrmatn") == HootTaitoOpn.Extrmatn, "");

        string root = SopTests.FindDir("_incoming");
        string folder = root == null ? null : Path.Combine(root, "Hootarchive", "roms");
        if (folder == null || !Directory.Exists(folder)) { Console.WriteLine("SKIP  hoot taito ym2203 real files (_incoming/Hootarchive/roms not found)"); return; }
        bool all = Environment.GetEnvironmentVariable("HOOT_SONGS") != null;
        string probeArg = Environment.GetEnvironmentVariable("HOOT_PROBE");
        if (probeArg != null) { var pa = probeArg.Split(','); Probe(folder, pa[0], pa.Length > 1 ? pa[1] : null); return; }
        foreach (var arc in Archives)
        {
            string zip = Path.Combine(folder, arc + ".zip");
            if (!File.Exists(zip)) { Console.WriteLine("SKIP  hoot taito ym2203 " + arc + " (zip not found)"); continue; }
            string dir = ZipFolder.Extract(zip);
            var hoot = Directory.GetFiles(dir, "*" + HootArchive.Extension).Select(HootArchive.Load).FirstOrDefault(x => HootTaitoOpn.Handles(x.Driver, x.Type));
            if (hoot == null) { check("hoot taito ym2203 " + arc + ": .hoot entry", false, "none"); continue; }
            if (all)
            {
                foreach (var t in hoot.Titles) Console.WriteLine("  " + arc + " 0x" + t.Code.ToString("X2") + " " + Measure(hoot, dir, t.Code, 8).note + " | " + t.Title);
                continue;
            }
            var r = (sound: false, note: "");
            int code = 0;
            foreach (var t in hoot.Titles.Take(6)) { code = t.Code; r = Measure(hoot, dir, code, 8); if (r.sound) break; }
            check("hoot taito ym2203 " + arc + ": song 0x" + code.ToString("X2") + " makes sound in 8 s", r.sound, r.note);
        }
    }

    /// <summary>진단 (HOOT_PROBE=zip이름[,형식]): 서브 CPU가 쓰기 전에 읽는 공유 RAM 자리를 모으고, 자리마다 곡 번호를 넣어 키온이 나는지.</summary>
    public static void Probe(string folder, string arc, string type)
    {
        string dir = ZipFolder.Extract(Path.Combine(folder, arc + ".zip"));
        string xml = HootLists.ReadText(Path.Combine(folder, "..", "xml_all", "taito.xml"));
        var e = HootLists.GameBlocksAt(xml).Select(g => xml.Substring(g.Item1, g.Item2)).Where(g => g.Contains("archive=\"" + arc + "\""))
            .Select(HootArchive.Parse).First(x => type == null || x.Type == type);
        Func<string, byte[]> file = name => { string f = HootArchive.FindFile(dir, name); return f != null ? File.ReadAllBytes(f) : null; };
        var probe = new System.Collections.Generic.Dictionary<int, int>();
        Func<int, HootTaitoOpn.Layout> lay = cmd =>
        {
            var l = Environment.GetEnvironmentVariable("HOOT_BOARD") == "m86" ? HootTaitoOpn.Mexico86Sound(arc, cmd) : HootTaitoOpn.TnzsSub(arc, cmd);
            l.SoundOn = -1; l.CmdIdle = -1; l.InputValues = null;
            string pk = Environment.GetEnvironmentVariable("HOOT_POKE"), pt = Environment.GetEnvironmentVariable("HOOT_PATCH"), idle = Environment.GetEnvironmentVariable("HOOT_IDLE");
            if (!string.IsNullOrEmpty(pk)) l.Pokes = pk.Split(',').Select(x => x.Split('=')).Select(x => (Convert.ToInt32(x[0], 16), Convert.ToInt32(x[1], 16))).ToArray();
            if (!string.IsNullOrEmpty(pt)) l.Patches = pt.Split(',').Select(x => x.Split('=')).Select(x => (Convert.ToInt32(x[0], 16), (byte[])null, Enumerable.Range(0, x[1].Length / 2).Select(i => Convert.ToByte(x[1].Substring(i * 2, 2), 16)).ToArray())).ToArray();
            if (!string.IsNullOrEmpty(idle)) l.CmdIdle = Convert.ToInt32(idle, 16);
            string on = Environment.GetEnvironmentVariable("HOOT_ON");
            if (!string.IsNullOrEmpty(on)) l.SoundOn = Convert.ToInt32(on, 16);
            string inp = Environment.GetEnvironmentVariable("HOOT_INPUT");
            if (!string.IsNullOrEmpty(inp)) l.InputValues = Enumerable.Range(0, inp.Length / 2).Select(i => Convert.ToByte(inp.Substring(i * 2, 2), 16)).ToArray();
            return l;
        };
        string only = Environment.GetEnvironmentVariable("HOOT_CMD");
        var m0 = HootTaitoOpn.Boot(e, file, lay(-1), probe);
        m0.RunSeconds(3);
        Console.WriteLine("  " + arc + " PC " + m0.Cpu.PC.ToString("X4") + " irq " + m0.Irqs + " writes " + m0.Log.Count + " reads-before-write " + probe.Count
            + ", other " + string.Join(" ", m0.OtherWrites.OrderByDescending(x => x.Value).Take(6).Select(x => x.Key.ToString("X4") + ":" + x.Value))
            + ", oreads " + string.Join(" ", m0.OtherReads.OrderByDescending(x => x.Value).Take(6).Select(x => x.Key.ToString("X4") + ":" + x.Value)));
        Console.WriteLine("    " + string.Join(" ", probe.OrderBy(x => x.Key).Select(x => x.Key.ToString("X4") + ":" + x.Value)));
        int[] codes = e.Titles.Take(3).Select(t => t.Code).DefaultIfEmpty(5).ToArray();
        var cands = only != null ? only.Split(',').Select(x => new System.Collections.Generic.KeyValuePair<int, int>(Convert.ToInt32(x, 16), 0)).ToList() : probe.Where(x => x.Key >= Convert.ToInt32(Environment.GetEnvironmentVariable("HOOT_FROM") ?? "E000", 16)).OrderBy(x => x.Key).ToList();
        foreach (var kv in cands)
            foreach (int code in codes)
            {
                var m = HootTaitoOpn.Boot(e, file, lay(kv.Key));
                if (Environment.GetEnvironmentVariable("HOOT_PCR") != null) m.PcHits = new System.Collections.Generic.Dictionary<int, int>();
                m.Play(code);
                m.RunSeconds(4);
                if (m.PcHits != null)
                {
                    var r = Environment.GetEnvironmentVariable("HOOT_PCR").Split(',').Select(x => Convert.ToInt32(x, 16)).ToArray();
                    string peek = Environment.GetEnvironmentVariable("HOOT_PEEK");
                    if (peek != null) Console.WriteLine("    peek " + string.Join(" ", peek.Split(',').Select(x => x + "=" + m.Ram[Convert.ToInt32(x, 16) - m.L.RamStart].ToString("X2"))));
                    Console.WriteLine("    pc " + string.Join(" ", m.PcHits.Where(x => x.Key >= r[0] && x.Key <= r[1]).OrderBy(x => x.Key).Select(x => x.Key.ToString("X4") + ":" + x.Value)));
                }
                int key = m.Log.Count(x => x.t > 0 && x.chip == 0 && x.reg == 0x28 && (x.val & 0xF0) != 0);
                int ssg = m.Log.Count(x => x.t > 0 && x.chip == 0 && x.reg >= 8 && x.reg <= 10 && (x.val & 0x1F) != 0);
                if (key + ssg > 0 || only != null) Console.WriteLine("    " + kv.Key.ToString("X4") + " = " + code.ToString("X2") + ": keyon " + key + " ssg " + ssg + " writes " + m.Log.Count);
            }
    }

    public static (bool sound, string note) Measure(HootArchive.Entry e, string dir, int code, double seconds)
    {
        var m = HootTaitoOpn.Boot(e, name => { string f = HootArchive.FindFile(dir, name); return f != null ? File.ReadAllBytes(f) : null; });
        m.Play(code);
        m.RunSeconds(seconds);
        int key = m.Log.Count(x => x.t > 0 && x.chip <= 1 && x.reg == 0x28 && (x.val & 0xF0) != 0);
        int ssg = m.Log.Count(x => x.t > 0 && x.chip <= 2 && x.reg >= 8 && x.reg <= 10 && (x.val & 0x1F) != 0);
        string note = "fm keyon " + key + " ssg vol " + ssg + ", writes " + m.Log.Count + ", irq " + m.Irqs + " nmi " + m.Nmis + " latch " + m.LatchReads + ", PC " + m.Cpu.PC.ToString("X4")
            + (m.OtherWrites.Count > 0 ? ", other " + string.Join(" ", m.OtherWrites.OrderByDescending(x => x.Value).Take(5).Select(x => x.Key.ToString("X4") + ":" + x.Value)) : "")
            + (m.OtherReads.Count > 0 ? ", reads " + string.Join(" ", m.OtherReads.OrderByDescending(x => x.Value).Take(5).Select(x => x.Key.ToString("X4") + ":" + x.Value)) : "")
            + (m.Missing.Count > 0 ? ", missing " + string.Join(" ", m.Missing) : "") + (m.Unsupported.Count > 0 ? ", unsupported " + string.Join(" ", m.Unsupported) : "");
        return (key + ssg > 0, note);
    }
}
