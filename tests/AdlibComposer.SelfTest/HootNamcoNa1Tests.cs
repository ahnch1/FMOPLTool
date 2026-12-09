using System;
using System.IO;
using System.Linq;
using AdlibComposer.Audio;
using AdlibComposer.Formats;

namespace AdlibComposer.SelfTest;

/// <summary>hoot 남코 NA-1 (HootNamcoNa1, C69 + C219): 실제 zip, 진단 (HOOT_ZIP · HOOT_SONGS · HOOT_PC · HOOT_WAV · HOOT_PEEK 주소,길이 · HOOT_MAIL 칸=낱말,… (c = 곡 코드) · HOOT_BOOT · HOOT_SEC).</summary>
public static class HootNamcoNa1Tests
{
    private const string NL = "\n";
    public static void Run(Action<string, bool, string> check)
    {
        check("hoot namco na1: playable, own board", HootArchive.Playable("namco", "na1") && HootNamcoNa1.Handles("Namco", "na1") && !HootNamcoNa1.Handles("namco", "na2"), "");
        string root = SopTests.FindDir("_incoming");
        string want = Environment.GetEnvironmentVariable("HOOT_ZIP");
        foreach (string name in want != null ? want.Split(',') : new[] { "swcourt", "knckhead", "bkrtmaq" })
        {
            string zip = root == null ? null : Path.Combine(root, "Hootarchive", "roms", name + ".zip");
            if (zip == null || !File.Exists(zip)) { Console.WriteLine("SKIP  hoot " + name + " (zip not found)"); continue; }
            string dir = ZipFolder.Extract(zip);
            var all = Directory.GetFiles(dir, "*" + HootArchive.Extension).Select(HootArchive.Load).Where(x => HootNamcoNa1.Handles(x.Driver, x.Type)).ToList();
            if (all.Count == 0) { check("hoot " + name + ": .hoot entry", false, "none"); continue; }
            double sec = Environment.GetEnvironmentVariable("HOOT_SEC") is string s ? double.Parse(s, System.Globalization.CultureInfo.InvariantCulture) : 8;
            foreach (var hoot in all)
            {
                if (hoot.Titles.Count == 0) continue;
                if (Environment.GetEnvironmentVariable("HOOT_SONGS") != null)
                {
                    foreach (var t in hoot.Titles) Console.WriteLine("  " + hoot.Archive + " 0x" + t.Code.ToString("X2") + " " + Measure(hoot, dir, t.Code, sec).note + " | " + t.Title);
                    continue;
                }
                var first = hoot.Titles.First(t => t.Title.IndexOf("stop", StringComparison.OrdinalIgnoreCase) < 0);
                var r = Measure(hoot, dir, first.Code, sec);
                check("hoot " + hoot.Archive + ": song 0x" + first.Code.ToString("X2") + " makes sound in " + sec + " s", r.sound, r.note);
            }
        }
    }

    public static (bool sound, string note) Measure(HootArchive.Entry e, string dir, int code, double seconds)
    {
        Func<string, byte[]> rd = name => { string f = HootArchive.FindFile(dir, name); return f != null ? File.ReadAllBytes(f) : null; };
        if (Environment.GetEnvironmentVariable("HOOT_BOOT") is string bs) HootNamcoNa1.BootSeconds = double.Parse(bs, System.Globalization.CultureInfo.InvariantCulture);
        var m = HootNamcoNa1.Boot(e, rd, Environment.GetEnvironmentVariable("HOOT_WATCH") is string wa ? b =>
        {
            var p = wa.Split(',');
            b.Main.WatchFrom = Convert.ToUInt32(p[0], 16); b.Main.WatchTo = Convert.ToUInt32(p[1], 16); b.Main.WatchLog = new System.Collections.Generic.List<string>(); b.Main.WatchByPc = p.Length > 2;
        } : null);
        string boot = m.Info();
        if (Environment.GetEnvironmentVariable("HOOT_PC") != null) m.PcCount = new System.Collections.Generic.Dictionary<int, int>();
        if (Environment.GetEnvironmentVariable("HOOT_WR") != null) { m.WorkReads = new System.Collections.Generic.Dictionary<int, int>(); m.PcmPages = new long[0x1000]; }
        if (Environment.GetEnvironmentVariable("HOOT_MAIL") is string mail)
            foreach (var kv in mail.Split(','))
            {
                var p = kv.Split('=');
                int v = p[1] == "c" ? code : p[1].StartsWith("c") ? code | Convert.ToInt32(p[1].Substring(1), 16) : Convert.ToInt32(p[1], 16);
                m.Mail(Convert.ToInt32(p[0], 16), (ushort)v);
            }
        else m.Request(code);
        double peak = 0, sum = 0; long n = (long)(seconds * 44100), clip = 0;
        string wav = Environment.GetEnvironmentVariable("HOOT_WAV");
        var pcm = wav != null ? new System.Collections.Generic.List<short>() : null;
        for (long i = 0; i < n; i++)
        {
            m.Generate(out int l, out int r); double a = Math.Max(Math.Abs(l), Math.Abs(r)) / 32768.0; peak = Math.Max(peak, a); sum += a; if (a >= 0.999) clip++;
            if (pcm != null) { pcm.Add((short)l); pcm.Add((short)r); }
        }
        if (pcm != null) HootSetaTests.WriteWav(Path.Combine(wav, e.Archive + "_" + code.ToString("X2") + ".wav"), pcm);
        string note = "peak " + peak.ToString("0.000") + " avg " + (sum / n).ToString("0.0000") + " clipped " + clip + ", " + m.Info() + " | boot: " + boot
            + (m.MailReads.Count > 0 ? ", mail r " + string.Join(" ", m.MailReads.OrderBy(x => x.Key).Select(x => x.Key + ":" + x.Value)) : "")
            + (m.MailWrites.Count > 0 ? ", mail w " + string.Join(" ", m.MailWrites.OrderBy(x => x.Key).Select(x => x.Key + ":" + x.Value)) : "")
            + (m.OtherWrites.Count > 0 ? ", other w " + string.Join(" ", m.OtherWrites.OrderByDescending(x => x.Value).Take(6).Select(x => x.Key.ToString("X6") + ":" + x.Value)) : "")
            + (m.OtherReads.Count > 0 ? ", other r " + string.Join(" ", m.OtherReads.OrderByDescending(x => x.Value).Take(6).Select(x => x.Key.ToString("X6") + ":" + x.Value)) : "")
            + (m.Missing.Count > 0 ? ", missing " + string.Join(" ", m.Missing) : "") + (m.Unsupported.Count > 0 ? ", unsupported " + string.Join(" ", m.Unsupported) : "");
        if (m.WorkReads != null) note += "\n    work r " + string.Join(" ", m.WorkReads.OrderBy(x => x.Key).Select(x => x.Key.ToString("X5") + ":" + x.Value));
        if (m.PcmPages != null) note += NL + "    pcm pages " + string.Join(" ", Enumerable.Range(0, 0x1000).Where(i => m.PcmPages[i] > 0).Select(i => (i << 12).ToString("X6") + ":" + m.PcmPages[i] + "/nz" + Enumerable.Range(0, 0x1000).Count(k => (i << 12) + k < m.WorkRam.Length && m.WorkRam[(i << 12) + k] != 0)));
        if (m.Main.WatchLog != null) note += NL + "    watch " + string.Join(" ", m.Main.WatchLog);
        if (m.PcCount != null) note += "\n    PCs " + string.Join(" ", m.PcCount.OrderByDescending(x => x.Value).Take(24).Select(x => x.Key.ToString("X6") + ":" + x.Value));
        if (Environment.GetEnvironmentVariable("HOOT_PEEK") is string pk)
        {
            var p = pk.Split(',');
            int at = Convert.ToInt32(p[0], 16), cnt = p.Length > 1 ? int.Parse(p[1]) : 64;
            for (int i = 0; i < cnt; i += 16) note += "\n    " + (at + i).ToString("X6") + " " + string.Join(" ", Enumerable.Range(0, 16).Select(k => m.Cpu.Peek(at + i + k).ToString("X2")));
        }
        if (Environment.GetEnvironmentVariable("HOOT_WPEEK") is string wk)
        {
            var p = wk.Split(',');
            int at = Convert.ToInt32(p[0], 16), cnt = p.Length > 1 ? int.Parse(p[1]) : 64;
            for (int i = 0; i < cnt; i += 16) note += NL + "    w" + (at + i).ToString("X5") + " " + string.Join(" ", Enumerable.Range(0, 16).Select(k => m.WorkRam[at + i + k].ToString("X2")));
        }
        if (Environment.GetEnvironmentVariable("HOOT_DIS") is string ds)
        {
            // 주소,개수[,mx] — mx = 두 자리 (1 = 8비트): REP · SEP를 따라 감
            var p = ds.Split(',');
            int at = Convert.ToInt32(p[0], 16), cnt = int.Parse(p[1]);
            bool m8 = p.Length < 3 || p[2][0] == '1', x8 = p.Length < 3 || p[2][1] == '1';
            for (int i = 0; i < cnt; i++)
            {
                var (t, len) = AdlibComposer.Audio.Cpu.M37710Dis.One(a2 => m.Cpu.Peek(a2), at, m8, x8);
                note += "\n    " + at.ToString("X6") + "  " + string.Join(" ", Enumerable.Range(0, len).Select(k => m.Cpu.Peek(at + k).ToString("X2"))).PadRight(18) + t;
                int imm = m.Cpu.Peek(at + 1);
                if (m.Cpu.Peek(at) == 0xE2) { if ((imm & 0x20) != 0) m8 = true; if ((imm & 0x10) != 0) x8 = true; }
                if (m.Cpu.Peek(at) == 0xC2) { if ((imm & 0x20) != 0) m8 = false; if ((imm & 0x10) != 0) x8 = false; }
                if (m.Cpu.Peek(at) == 0xF8) m8 = true;
                if (m.Cpu.Peek(at) == 0xD8) m8 = false;
                at += Math.Max(1, len);
            }
        }
        return (peak > 0.01, note);
    }
}
