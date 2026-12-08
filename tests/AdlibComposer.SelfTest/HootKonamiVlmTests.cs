using System;
using System.IO;
using System.Linq;
using AdlibComposer.Audio;
using AdlibComposer.Audio.Chips;
using AdlibComposer.Formats;

namespace AdlibComposer.SelfTest;

/// <summary>VLM5030 칩 + hoot 코나미 6809 음성 보드 (HootKonamiVlm): rockrage · ddribble 실제 zip, 진단 (HOOT_ZIP · HOOT_SONGS · HOOT_PC · HOOT_RAM · HOOT_WAV).</summary>
public static class HootKonamiVlmTests
{
    public static void Run(Action<string, bool, string> check)
    {
        check("hoot konami vlm5030: playable, own board", HootArchive.Playable("konami", "rocknrage") && HootArchive.Playable("konami", "ddribble") && HootKonamiVlm.Handles("Konami", "ddribble") && !HootKonamiVlm.Handles("konami", "yiear"), "");
        ChipTests(check);

        string root = SopTests.FindDir("_incoming");
        string want = Environment.GetEnvironmentVariable("HOOT_ZIP");
        foreach (string name in want != null ? want.Split(',') : new[] { "rockrage", "ddribble" })
        {
            string zip = root == null ? null : Path.Combine(root, "Hootarchive", "roms", name + ".zip");
            if (zip == null || !File.Exists(zip)) { Console.WriteLine("SKIP  hoot " + name + " (zip not found)"); continue; }
            string dir = ZipFolder.Extract(zip);
            var hoot = Directory.GetFiles(dir, "*" + HootArchive.Extension).Select(HootArchive.Load).FirstOrDefault(x => HootKonamiVlm.Handles(x.Driver, x.Type));
            if (hoot == null) { check("hoot " + name + ": .hoot entry", false, "none"); continue; }
            if (Environment.GetEnvironmentVariable("HOOT_SONGS") != null)
            {
                foreach (var t in hoot.Titles) Console.WriteLine("  " + name + " 0x" + t.Code.ToString("X2") + " " + Measure(hoot, dir, t.Code, 8).note + " | " + t.Title);
                continue;
            }
            var first = hoot.Titles.First();
            var r = Measure(hoot, dir, first.Code, 8);
            check("hoot " + name + ": song 0x" + first.Code.ToString("X2") + " makes sound in 8 s", r.sound, r.note);
        }
    }

    /// <summary>VLM5030만: 표 0 → 0100h, 유성 프레임 10 (피치 10 = 31 표본, 에너지 20, K 모두 0) + 끝 → 8136 / 31 = 262Hz 펄스, 끝나면 BSY 내림.</summary>
    private static void ChipTests(Action<string, bool, string> check)
    {
        var rom = new byte[0x10000];
        rom[0] = 0x01; rom[1] = 0x00;
        for (int f = 0; f < 10; f++) { rom[0x100 + 6 * f] = 0x14; rom[0x101 + 6 * f] = 0x05; }
        rom[0x100 + 60] = 0x03;
        var c = new Vlm5030(3579545) { ReadByte = a => rom[a & 0xFFFF] };
        c.Data(0); c.Rst(true); c.Rst(false);   // 매개변수 0 (보통 빠르기, 2400bps)
        c.Data(0); c.St(true); c.Step(); c.St(false);
        bool busy = c.Busy;
        int pulses = 0, peak = 0, n = (int)c.SampleRate;
        for (int i = 0; i < n; i++) { int s = c.Step(); if (s > 0) pulses++; peak = Math.Max(peak, Math.Abs(s)); }
        check("vlm5030: voiced frames → pulses, BSY on while speaking and off at end", busy && c.Starts == 1 && pulses > 10 && peak > 1000 && !c.Busy, "pulses " + pulses + " peak " + peak + " busy " + busy + "/" + c.Busy);
    }

    public static (bool sound, string note) Measure(HootArchive.Entry e, string dir, int code, double seconds)
    {
        var m = HootKonamiVlm.Boot(e, name => { string f = HootArchive.FindFile(dir, name); return f != null ? File.ReadAllBytes(f) : null; });
        if (Environment.GetEnvironmentVariable("HOOT_PC") != null) m.PcCount = new System.Collections.Generic.Dictionary<int, int>();
        if (Environment.GetEnvironmentVariable("HOOT_RAM") != null) m.RamReads = new System.Collections.Generic.Dictionary<int, int>();
        if (Environment.GetEnvironmentVariable("HOOT_TRACE") != null && m.Trace == null) m.Trace = new int[64];
        m.Request(code);
        double peak = 0, sum = 0; long n = (long)(seconds * 44100);
        int starts0 = m.Vlm.Starts;
        string wav = Environment.GetEnvironmentVariable("HOOT_WAV");
        var pcm = wav != null ? new System.Collections.Generic.List<short>() : null;
        for (long i = 0; i < n; i++)
        {
            m.Generate(out int l, out int r); double a = Math.Max(Math.Abs(l), Math.Abs(r)) / 32768.0; peak = Math.Max(peak, a); sum += a;
            if (pcm != null) { pcm.Add((short)l); pcm.Add((short)r); }
        }
        if (pcm != null) HootSetaTests.WriteWav(Path.Combine(wav, e.Archive + "_" + code.ToString("X2") + ".wav"), pcm);
        string note = "peak " + peak.ToString("0.000") + " avg " + (sum / n).ToString("0.0000") + ", fm writes " + m.FmWrites + ", voice " + (m.Vlm.Starts - starts0) + "/" + m.Vlm.Starts
            + ", irq " + m.Irqs + " latch " + m.LatchReads + ", PC " + m.Cpu.PC.ToString("X4")
            + (m.OtherWrites.Count > 0 ? ", other " + string.Join(" ", m.OtherWrites.OrderByDescending(x => x.Value).Take(5).Select(x => x.Key.ToString("X4") + ":" + x.Value)) : "")
            + (m.OtherReads.Count > 0 ? ", reads " + string.Join(" ", m.OtherReads.OrderByDescending(x => x.Value).Take(5).Select(x => x.Key.ToString("X4") + ":" + x.Value)) : "")
            + (m.Missing.Count > 0 ? ", missing " + string.Join(" ", m.Missing) : "") + (m.Unsupported.Count > 0 ? ", unsupported " + string.Join(" ", m.Unsupported) : "");
        if (m.PcCount != null) note += "\n    PCs " + string.Join(" ", m.PcCount.OrderByDescending(x => x.Value).Take(24).Select(x => x.Key.ToString("X4") + ":" + x.Value));
        if (m.Trace != null) note += "\n    trace " + string.Join(" ", Enumerable.Range(0, m.Trace.Length).Select(i => m.Trace[(m.TraceAt + i) % m.Trace.Length].ToString("X4")));
        if (m.RamReads != null) note += "\n    RAM " + string.Join(" ", m.RamReads.OrderByDescending(x => x.Value).Take(24).Select(x => x.Key.ToString("X4") + ":" + x.Value));
        return (peak > 0.01, note);
    }
}
