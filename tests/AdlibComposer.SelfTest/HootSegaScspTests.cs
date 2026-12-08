using System;
using System.IO;
using System.Linq;
using AdlibComposer.Audio;
using AdlibComposer.Audio.Chips;
using AdlibComposer.Formats;

namespace AdlibComposer.SelfTest;

/// <summary>hoot 세가 model2a · model3 (HootSegaScsp, 68000 + SCSP): 실제 zip. 진단: HOOT_ZIP = zip 이름, HOOT_SONGS = 곡마다, HOOT_PC = 많이 돈 PC.</summary>
public static class HootSegaScspTests
{
    public static void Run(Action<string, bool, string> check)
    {
        check("hoot sega model2a · model3: playable, own board", HootArchive.Playable("sega", "model2a") && HootArchive.Playable("sega", "model3") && HootSegaScsp.Handles("SEGA", "model3") && !HootSegaScsp.Handles("sega", "model2"), "");
        ChipTests(check);

        string root = SopTests.FindDir("_incoming");
        string want = Environment.GetEnvironmentVariable("HOOT_ZIP");
        foreach (string name in want != null ? want.Split(',') : new[] { "srallyc", "vf3" })
        {
            string zip = root == null ? null : Path.Combine(root, "Hootarchive", "roms", name + ".zip");
            if (zip == null || !File.Exists(zip)) { Console.WriteLine("SKIP  hoot " + name + " (zip not found)"); continue; }
            string dir = ZipFolder.Extract(zip);
            var hoot = Directory.GetFiles(dir, "*" + HootArchive.Extension).Select(HootArchive.Load).FirstOrDefault(x => HootSegaScsp.Handles(x.Driver, x.Type));
            if (hoot == null) { check("hoot " + name + ": .hoot entry", false, "none"); continue; }
            if (Environment.GetEnvironmentVariable("HOOT_SONGS") != null)
            {
                foreach (var t in hoot.Titles) Console.WriteLine("  " + name + " 0x" + t.Code.ToString("X2") + " " + Measure(hoot, dir, t.Code, 6).note + " | " + t.Title);
                continue;
            }
            var first = hoot.Titles.FirstOrDefault(t => t.Title.IndexOf("stop", StringComparison.OrdinalIgnoreCase) < 0 && !t.Title.Contains("停止"));   // vf2 1000h = "Stop the Music", rchase2 20h = 演奏停止
            double secs = double.TryParse(Environment.GetEnvironmentVariable("HOOT_SECONDS"), out double hs) ? hs : 6;
            var r = Measure(hoot, dir, first.Code, secs);
            check("hoot " + name + ": song 0x" + first.Code.ToString("X2") + " makes sound in 6 s", r.sound, r.note);
        }
    }

    /// <summary>SCSP 칩만: 16비트 사인 한 주기 (100 표본)를 되풀이 → 441Hz, 옥타브 +1 → 882Hz, 8비트 표본, 키 끄기 뒤 릴리스, 타이머 A 인터럽트, MIDI 입력 FIFO.</summary>
    private static void ChipTests(Action<string, bool, string> check)
    {
        static Scsp Make(bool pcm8, int oct)
        {
            var c = new Scsp(22579200);
            for (int i = 0; i < 100; i++)
            {
                int v = (int)Math.Round(Math.Sin(2 * Math.PI * i / 100) * 20000);
                if (pcm8) c.Ram[0x1000 + i] = (byte)(sbyte)(v >> 8);
                else { c.Ram[0x1000 + 2 * i] = (byte)(v >> 8); c.Ram[0x1000 + 2 * i + 1] = (byte)v; }
            }
            c.Write(0x400, 0x000F);                       // MVOL 15
            c.Write(0x02, 0x1000);                        // SA (아래 16비트)
            c.Write(0x04, 0); c.Write(0x06, 100);         // LSA · LEA
            c.Write(0x08, 0x001F);                        // AR 31
            c.Write(0x0A, 0x001F);                        // RR 31
            c.Write(0x0C, 0x0000);                        // TL 0
            c.Write(0x10, (oct & 0xF) << 11);             // OCT, FNS 0
            c.Write(0x16, 0xE000);                        // DISDL 7, DIPAN 0
            c.Write(0x00, 0x1800 | 0x20 | (pcm8 ? 0x10 : 0));   // KYONEX · KYONB, 보통 되풀이
            return c;
        }
        static (double hz, int peak) Listen(Scsp c, int n)
        {
            int cross = 0, prev = 0, peak = 0;
            for (int i = 0; i < n; i++)
            {
                c.Step(out int l, out _);
                if (prev < 0 && l >= 0) cross++;
                prev = l; peak = Math.Max(peak, Math.Abs(l));
            }
            return (cross * 44100.0 / n, peak);
        }
        var a = Make(false, 0); var ra = Listen(a, 44100);
        check("scsp: 16-bit looped sine 100 samples = 441 Hz", Math.Abs(ra.hz - 441) < 3 && ra.peak > 1000 && a.SlotActive(0), ra.hz.ToString("0.0") + " Hz, peak " + ra.peak);
        var b = Make(false, 1); var rb = Listen(b, 44100);
        check("scsp: OCT +1 = 882 Hz", Math.Abs(rb.hz - 882) < 4, rb.hz.ToString("0.0") + " Hz");
        var c8 = Make(true, 0); var r8 = Listen(c8, 44100);
        check("scsp: 8-bit sample = 441 Hz", Math.Abs(r8.hz - 441) < 3 && r8.peak > 1000, r8.hz.ToString("0.0") + " Hz, peak " + r8.peak);
        a.Write(0x00, 0x1000 | 0x20);                    // KYONEX, KYONB 끔 → 릴리스
        Listen(a, 44100);
        check("scsp: key off releases the slot", !a.SlotActive(0), "");

        var t = new Scsp(22579200);
        t.Write(0x424, 0x0040); t.Write(0x426, 0x0040); t.Write(0x428, 0x0000);   // 타이머 A = 수준 3
        t.Write(0x41E, 0x0040);                                                     // SCIEB 타이머 A
        t.Write(0x418, 0x00FE);                                                     // 미리 나눔 1, 1틱 뒤 넘침
        for (int i = 0; i < 4; i++) t.Step(out _, out _);
        bool fired = (t.IrqLines & (1 << 3)) != 0;
        t.Write(0x422, 0x0040);                                                     // SCIRE
        check("scsp: timer A raises its SCILV level, SCIRE clears it", fired && (t.IrqLines & (1 << 3)) == 0, "lines " + t.IrqLines.ToString("X2"));

        var mi = new Scsp(22579200);
        mi.Write(0x424, 0x0008); mi.Write(0x41E, 0x0008);                           // MIDI 입력 = 수준 1
        mi.MidiIn(0xA0); mi.MidiIn(0x10);
        int st = mi.Read(0x404, 0xFF00);                                            // 상태만 읽기는 바이트를 안 가져감
        int b1 = mi.Read(0x404, 0x00FF) & 0xFF, b2 = mi.Read(0x404, 0x00FF) & 0xFF, st2 = mi.Read(0x404, 0xFF00);
        check("scsp: MIDI in FIFO (MIBUF read takes a byte, empty flag, IRQ)", (st & 0x100) == 0 && b1 == 0xA0 && b2 == 0x10 && (st2 & 0x100) != 0 && (mi.IrqLines & 2) == 0, b1.ToString("X2") + " " + b2.ToString("X2") + " st " + st.ToString("X4") + "/" + st2.ToString("X4"));
    }

    public static (bool sound, string note) Measure(HootArchive.Entry e, string dir, int code, double seconds)
    {
        var m = HootSegaScsp.Boot(e, name => { string f = HootArchive.FindFile(dir, name); return f != null ? File.ReadAllBytes(f) : null; });
        bool pc = Environment.GetEnvironmentVariable("HOOT_PC") != null;
        if (pc) m.PcCount = new System.Collections.Generic.Dictionary<int, int>();
        int used0 = m.Scsp1.SlotsUsed;
        if (double.TryParse(Environment.GetEnvironmentVariable("HOOT_WAIT"), out double wait)) m.RunSeconds(wait);
        string pre = Environment.GetEnvironmentVariable("HOOT_PRE");   // 진단: 곡 요청 앞에 보낼 MIDI 바이트 (16진, 빈칸)
        if (pre != null) { m.SendMidi(pre.Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(x => Convert.ToInt32(x, 16)).ToArray()); m.RunSeconds(0.5); }
        m.Request(code);
        double peak = 0, sum = 0; long n = (long)(seconds * 44100);
        string wav = Environment.GetEnvironmentVariable("HOOT_WAV");
        var pcm = wav != null ? new System.Collections.Generic.List<short>() : null;
        for (long i = 0; i < n; i++) { m.Generate(out int l, out int rr); double a = Math.Abs(l) / 32768.0; peak = Math.Max(peak, a); sum += a; if (pcm != null) { pcm.Add((short)Math.Clamp(l, -32768, 32767)); pcm.Add((short)Math.Clamp(rr, -32768, 32767)); } }
        if (pcm != null) WriteWav(Path.Combine(wav, e.Archive + "_" + code.ToString("X3") + ".wav"), pcm);
        string note = "boot " + m.BootTime.ToString("0.00") + "s peak " + peak.ToString("0.000") + " avg " + (sum / n).ToString("0.0000") + ", slots " + m.Scsp1.SlotsUsed.ToString("X8") + " (boot " + used0.ToString("X8") + ")"
            + (m.Scsp2 != null ? " / " + m.Scsp2.SlotsUsed.ToString("X8") : "") + ", PC " + m.Cpu.PC.ToString("X6") + " irq " + m.Scsp1.IrqLines.ToString("X2") + " mask " + m.Cpu.IntMask + " mvol " + m.Scsp1.MasterVolume
            + ", midi reads " + string.Join(" ", m.MidiReadPcs.OrderByDescending(x => x.Value).Take(4).Select(x => x.Key.ToString("X6") + ":" + x.Value))
            + (m.MidiOutBytes.Count > 0 ? ", midi out " + string.Join(" ", m.MidiOutBytes.Take(16).Select(b => b.ToString("X2"))) : "")
            + (m.OtherWrites.Count > 0 ? ", other " + string.Join(" ", m.OtherWrites.OrderByDescending(x => x.Value).Take(5).Select(x => x.Key.ToString("X6") + ":" + x.Value)) : "")
            + (m.OtherReads.Count > 0 ? ", reads " + string.Join(" ", m.OtherReads.OrderByDescending(x => x.Value).Take(5).Select(x => x.Key.ToString("X6") + ":" + x.Value)) : "")
            + (m.Missing.Count > 0 ? ", missing " + string.Join(" ", m.Missing) : "") + (m.Unsupported.Count > 0 ? ", unsupported " + string.Join(" ", m.Unsupported) : "");
        if (pc) note += "\n    PCs " + string.Join(" ", m.PcCount.OrderByDescending(x => x.Value).Take(24).Select(x => x.Key.ToString("X6") + ":" + x.Value));
        if (Environment.GetEnvironmentVariable("HOOT_DSP") != null) note += "\n    dsp writes " + string.Join(" ", m.DspWritePcs.OrderByDescending(x => x.Value).Take(8).Select(x => x.Key.ToString("X6") + ":" + x.Value)) + "\n    " + m.Scsp1.Describe() + (m.Scsp2 != null ? "\n    #2 " + m.Scsp2.Describe() : "");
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
