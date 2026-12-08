using System;
using System.IO;
using System.Linq;
using AdlibComposer.Audio;
using AdlibComposer.Audio.Chips;
using AdlibComposer.Formats;

namespace AdlibComposer.SelfTest;

/// <summary>hoot 케이브 (메인 68000 + hoot 패치) · Battle Bakraid (Z80) YMZ280B (HootCave): 칩 + 실제 zip. 진단: HOOT_ZIP · HOOT_SONGS · HOOT_PC · HOOT_WAV · HOOT_WAIT · HOOT_SECONDS.</summary>
public static class HootCaveTests
{
    public static void Run(Action<string, bool, string> check)
    {
        check("hoot cave · eighting bbakraid: playable, own board", HootArchive.Playable("cave", "ddonpach") && HootArchive.Playable("cave", "crusherm") && HootArchive.Playable("eighting", "bbakraid")
            && HootCave.Handles("Cave", "gaia") && !HootCave.Handles("cave", "dfeveron") && !HootCave.Handles("eighting", "batrider"), "");
        ChipTests(check);

        string root = SopTests.FindDir("_incoming");
        string want = Environment.GetEnvironmentVariable("HOOT_ZIP");
        foreach (string name in want != null ? want.Split(',') : new[] { "ddonpachj", "gaia", "korokoro", "bbakraid" })
        {
            string zip = root == null ? null : Path.Combine(root, "Hootarchive", "roms", name + ".zip");
            if (zip == null || !File.Exists(zip)) { Console.WriteLine("SKIP  hoot " + name + " (zip not found)"); continue; }
            string dir = ZipFolder.Extract(zip);
            var hoot = Directory.GetFiles(dir, "*" + HootArchive.Extension).Select(HootArchive.Load).FirstOrDefault(x => HootCave.Handles(x.Driver, x.Type));
            if (hoot == null) { check("hoot " + name + ": .hoot entry", false, "none"); continue; }
            if (Environment.GetEnvironmentVariable("HOOT_SONGS") != null)
            {
                foreach (var t in hoot.Titles) Console.WriteLine("  " + name + " 0x" + t.Code.ToString("X4") + " " + Measure(hoot, dir, t.Code, 6).note + " | " + t.Title);
                continue;
            }
            var first = hoot.Titles.FirstOrDefault(t => t.Title.IndexOf("stop", StringComparison.OrdinalIgnoreCase) < 0 && !t.Title.Contains("作曲"));
            double secs = double.TryParse(Environment.GetEnvironmentVariable("HOOT_SECONDS"), out double hs) ? hs : 6;
            var r = Measure(hoot, dir, first.Code, secs);
            check("hoot " + name + ": song 0x" + first.Code.ToString("X4") + " makes sound in " + secs + " s", r.sound, r.note);
        }
    }

    /// <summary>YMZ280B 칩만: 8비트 사인 100 표본 되풀이, fnum 255 → 44.1kHz 재생 = 441Hz, fnum 127 → 220.5Hz, 팬 1 = 오른쪽 끔, 16비트, ADPCM 끝 → 멈춤 + 상태 비트 + IRQ.</summary>
    private static void ChipTests(Action<string, bool, string> check)
    {
        static Ymz280b Make(int mode, int fnum, int pan, bool loop, int len = 100)
        {
            var rom = new byte[0x10000];
            int step = mode == 3 ? 2 : 1;
            for (int i = 0; i < len; i++)
            {
                int v = (int)Math.Round(Math.Sin(2 * Math.PI * i / len) * 20000);
                if (mode == 2) rom[0x1000 + i] = (byte)(sbyte)(v >> 8);
                else if (mode == 3) { rom[0x1000 + i * 2] = (byte)v; rom[0x1000 + i * 2 + 1] = (byte)(v >> 8); }
                else rom[0x1000 + i] = (byte)(i % 2 == 0 ? 0x77 : 0x00);   // ADPCM: 아무 값
            }
            var c = new Ymz280b(16934400) { Rom = rom };
            void W(int reg, int v) { c.Write(0, reg); c.Write(1, v); }
            int start = 0x1000, end = 0x1000 + len * step;   // 끝 = 마지막 바이트 다음 (위치 >= 끝이면 되풀이 · 멈춤)
            W(0xff, 0x90);   // 키 온 켜기 + IRQ 켜기
            W(0xfe, 0xff);
            W(0x20, start >> 16); W(0x40, (start >> 8) & 0xff); W(0x60, start & 0xff);
            W(0x21, start >> 16); W(0x41, (start >> 8) & 0xff); W(0x61, start & 0xff);
            W(0x22, end >> 16); W(0x42, (end >> 8) & 0xff); W(0x62, end & 0xff);
            W(0x23, loop ? 0xff : end >> 16); W(0x43, loop ? 0xff : (end >> 8) & 0xff); W(0x63, loop ? 0xff : end & 0xff);
            W(0x02, 0xff); W(0x03, pan);
            W(0x00, fnum & 0xff);
            W(0x01, 0x80 | (mode << 5) | (loop ? 0x10 : 0) | (fnum >> 8));
            return c;
        }
        static (double hz, int peak, int peakR) Listen(Ymz280b c, int n)
        {
            int cross = 0, prev = 0, peak = 0, peakR = 0;
            for (int i = 0; i < n; i++)
            {
                c.Step(out int l, out int r);
                if (prev < 0 && l >= 0) cross++;
                prev = l; peak = Math.Max(peak, Math.Abs(l)); peakR = Math.Max(peakR, Math.Abs(r));
            }
            return (cross * c.SampleRate / n, peak, peakR);
        }
        var a = Make(2, 255, 8, true); var ra = Listen(a, 88200);
        check("ymz280b: 8-bit looped sine 100 samples at fnum 255 = 441 Hz", Math.Abs(ra.hz - 441) < 3 && ra.peak > 5000 && a.SlotActive(0) && a.KeyOns == 1, ra.hz.ToString("0.0") + " Hz, peak " + ra.peak);
        var b = Make(2, 127, 8, true); var rb = Listen(b, 88200);
        check("ymz280b: fnum 127 = 220.5 Hz", Math.Abs(rb.hz - 220.5) < 2, rb.hz.ToString("0.0") + " Hz");
        var w = Make(3, 255, 8, true); var rw = Listen(w, 88200);
        check("ymz280b: 16-bit sample = 441 Hz", Math.Abs(rw.hz - 441) < 3 && rw.peak > 5000, rw.hz.ToString("0.0") + " Hz, peak " + rw.peak);
        var p = Make(2, 255, 1, true); var rp = Listen(p, 8820);
        check("ymz280b: pan 1 silences the right side", rp.peakR == 0 && rp.peak > 5000, rp.peak + " / " + rp.peakR);
        var d = Make(1, 255, 8, false); Listen(d, 8820);
        bool irq = d.Irq; int status = d.Read(1);
        check("ymz280b: ADPCM one-shot ends → voice stops, status bit 0, IRQ (cleared by status read)", !d.SlotActive(0) && irq && status == 1 && !d.Irq, "irq " + irq + " status " + status);
    }

    public static (bool sound, string note) Measure(HootArchive.Entry e, string dir, int code, double seconds)
    {
        var m = HootCave.Boot(e, name => { string f = HootArchive.FindFile(dir, name); return f != null ? File.ReadAllBytes(f) : null; });
        bool pc = Environment.GetEnvironmentVariable("HOOT_PC") != null;
        if (pc) m.PcCount = new System.Collections.Generic.Dictionary<int, int>();
        long keys0 = m.Ymz.KeyOns;
        if (m is HootCave.CaveBoard tb && Environment.GetEnvironmentVariable("HOOT_TRACE") != null) tb.Trace = new System.Collections.Generic.List<int>();
        if (double.TryParse(Environment.GetEnvironmentVariable("HOOT_WAIT"), out double wait)) m.RunSeconds(wait);
        m.Request(code);
        double peak = 0, sum = 0; long n = (long)(seconds * 44100);
        string wav = Environment.GetEnvironmentVariable("HOOT_WAV");
        var pcm = wav != null ? new System.Collections.Generic.List<short>() : null;
        int used = 0;
        for (long i = 0; i < n; i++)
        {
            m.Generate(out int l, out int rr); double a = Math.Max(Math.Abs(l), Math.Abs(rr)) / 32768.0; peak = Math.Max(peak, a); sum += a;
            if (pcm != null) { pcm.Add((short)l); pcm.Add((short)rr); }
            if ((i & 255) == 0) used |= m.Ymz.SlotsUsed;
        }
        if (pcm != null) WriteWav(Path.Combine(wav, e.Archive + "_" + code.ToString("X4") + ".wav"), pcm);
        string extra = "";
        if (m is HootCave.CaveBoard cb) extra = ", PC " + cb.Cpu.PC.ToString("X6") + " ymzw " + cb.YmzWrites + " mask " + cb.Cpu.IntMask + (cb.Ready ? " (loop)" : " (not in loop)");
        if (m is HootCave.BakraidBoard bb) extra = ", PC " + bb.Cpu.PC.ToString("X4") + " iff " + bb.Cpu.Iff1 + (bb.Replies.Count > 0 ? ", replies " + string.Join(" ", bb.Replies.Take(8).Select(x => x.ToString("X2"))) : "");
        string note = "boot " + m.BootTime.ToString("0.00") + "s peak " + peak.ToString("0.000") + " avg " + (sum / n).ToString("0.0000")
            + ", keyons " + keys0 + "/" + m.Ymz.KeyOns + " voices " + used.ToString("X2") + ", irqs " + m.Irqs + extra
            + (m.OtherWrites.Count > 0 ? ", other " + string.Join(" ", m.OtherWrites.OrderByDescending(x => x.Value).Take(5).Select(x => x.Key.ToString("X6") + ":" + x.Value)) : "")
            + (m.OtherReads.Count > 0 ? ", reads " + string.Join(" ", m.OtherReads.OrderByDescending(x => x.Value).Take(5).Select(x => x.Key.ToString("X6") + ":" + x.Value)) : "")
            + (m.Missing.Count > 0 ? ", missing " + string.Join(" ", m.Missing) : "") + (m.Unsupported.Count > 0 ? ", unsupported " + string.Join(" ", m.Unsupported) : "");
        if (m is HootCave.CaveBoard tc && tc.Trace != null) note += "\n    trace " + string.Join(" ", tc.Trace.Take(80).Select(x => x.ToString("X")));
        if (pc) note += "\n    PCs " + string.Join(" ", m.PcCount.OrderByDescending(x => x.Value).Take(24).Select(x => x.Key.ToString("X6") + ":" + x.Value));
        return (peak > 0.01, note);
    }

    private static void WriteWav(string path, System.Collections.Generic.List<short> pcm)
    {
        using var w = new BinaryWriter(File.Create(path));
        int bytes = pcm.Count * 2;
        w.Write("RIFF"u8.ToArray()); w.Write(36 + bytes); w.Write("WAVEfmt "u8.ToArray()); w.Write(16); w.Write((short)1); w.Write((short)2);
        w.Write(44100); w.Write(44100 * 4); w.Write((short)4); w.Write((short)16); w.Write("data"u8.ToArray()); w.Write(bytes);
        foreach (short v in pcm) w.Write(v);
    }
}
