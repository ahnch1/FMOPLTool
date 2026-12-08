using System;
using System.IO;
using System.Linq;
using AdlibComposer.Audio;
using AdlibComposer.Audio.Chips;
using AdlibComposer.Formats;

namespace AdlibComposer.SelfTest;

/// <summary>hoot 코나미 hornet · gticlub (HootKonamiHornet, 68000 + RF5C400): 칩 + 실제 zip. 진단: HOOT_ZIP = zip 이름, HOOT_SONGS = 곡마다, HOOT_PC = 많이 돈 PC, HOOT_WAV = wav 폴더.</summary>
public static class HootKonamiHornetTests
{
    public static void Run(Action<string, bool, string> check)
    {
        check("hoot konami hornet · gticlub: playable, own board", HootArchive.Playable("konami", "hornet") && HootArchive.Playable("konami", "gticlub") && HootKonamiHornet.Handles("KONAMI", "gticlub") && !HootKonamiHornet.Handles("sega", "hornet"), "");
        ChipTests(check);

        string root = SopTests.FindDir("_incoming");
        string want = Environment.GetEnvironmentVariable("HOOT_ZIP");
        foreach (string name in want != null ? want.Split(',') : new[] { "gradius4", "gticlub" })
        {
            string zip = root == null ? null : Path.Combine(root, "Hootarchive", "roms", name + ".zip");
            if (zip == null || !File.Exists(zip)) { Console.WriteLine("SKIP  hoot " + name + " (zip not found)"); continue; }
            string dir = ZipFolder.Extract(zip);
            var hoot = Directory.GetFiles(dir, "*" + HootArchive.Extension).Select(HootArchive.Load).FirstOrDefault(x => HootKonamiHornet.Handles(x.Driver, x.Type));
            if (hoot == null) { check("hoot " + name + ": .hoot entry", false, "none"); continue; }
            if (Environment.GetEnvironmentVariable("HOOT_SONGS") != null)
            {
                foreach (var t in hoot.Titles) Console.WriteLine("  " + name + " 0x" + t.Code.ToString("X8") + " " + Measure(hoot, dir, t.Code, 6).note + " | " + t.Title);
                continue;
            }
            var first = hoot.Titles[0];
            double secs = double.TryParse(Environment.GetEnvironmentVariable("HOOT_SECONDS"), out double hs) ? hs : 6;
            var r = Measure(hoot, dir, first.Code, secs);
            check("hoot " + name + ": song 0x" + first.Code.ToString("X8") + " makes sound in 6 s", r.sound, r.note);
        }
    }

    /// <summary>RF5C400 칩만: 16비트 사인 한 주기 (100 낱말)를 되풀이 → 441Hz, 빠르기 2배 → 882Hz, 8비트 (위 바이트), 키 끄기 뒤 릴리스, 팬.</summary>
    private static void ChipTests(Action<string, bool, string> check)
    {
        static Rf5c400 Make(int freq, bool pcm8, int pan = 0)
        {
            var c = new Rf5c400(16934400);
            for (int i = 0; i < 100; i++)
            {
                int v = (int)Math.Round(Math.Sin(2 * Math.PI * i / 100) * 20000);
                if (pcm8) v = (short)(v & 0xFF00);
                int w = v < 0 ? v ^ 0x7FFF : v;      // 칩은 음수를 ^7FFFh로 바꾼다 (MAME와 같음)
                c.Rom[0x2000 + 2 * i] = (byte)w; c.Rom[0x2000 + 2 * i + 1] = (byte)(w >> 8);
            }
            int b = 0x400;                                 // 채널 0
            c.Write(b + 0x00, 0); c.Write(b + 0x01, 0x1000);   // 시작 = 낱말 1000h
            c.Write(b + 0x03, 0x1063); c.Write(b + 0x04, 0);   // 끝 = 1063h
            c.Write(b + 0x05, 100);                            // 되풀이 = 끝에서 100 낱말 뒤로
            c.Write(b + 0x02, freq);
            c.Write(b + 0x06, pan);
            c.Write(b + 0x08, pcm8 ? 0x8000 : 0);              // 볼륨 0 (최대), 형식
            c.Write(b + 0x09, 0); c.Write(b + 0x0C, 0x0080); c.Write(b + 0x0E, 0);   // 어택 즉시, 디케이 없음, 릴리스
            c.Write(0x01, 0x60);                               // 키 온
            return c;
        }
        static (double hz, int peak, int peakR) Listen(Rf5c400 c, int n)
        {
            int cross = 0, prev = 0, peak = 0, peakR = 0;
            for (int i = 0; i < n; i++)
            {
                c.Step(out int l, out int r);
                if (prev < 0 && l >= 0) cross++;
                prev = l; peak = Math.Max(peak, Math.Abs(l)); peakR = Math.Max(peakR, Math.Abs(r));
            }
            return (cross * 44100.0 / n, peak, peakR);
        }
        var a = Make(0x5000, false); var ra = Listen(a, 44100);
        check("rf5c400: 16-bit looped sine 100 words = 441 Hz", Math.Abs(ra.hz - 441) < 3 && ra.peak > 5000 && a.SlotActive(0), ra.hz.ToString("0.0") + " Hz, peak " + ra.peak);
        var b2 = Make(0x7000, false); var rb = Listen(b2, 44100);
        check("rf5c400: step x2 = 882 Hz", Math.Abs(rb.hz - 882) < 4, rb.hz.ToString("0.0") + " Hz");
        var c8 = Make(0x5000, true); var r8 = Listen(c8, 44100);
        check("rf5c400: 8-bit (high byte) sample = 441 Hz", Math.Abs(r8.hz - 441) < 3 && r8.peak > 5000, r8.hz.ToString("0.0") + " Hz, peak " + r8.peak);
        a.Write(0x01, 0x40);                               // 키 오프 → 릴리스
        Listen(a, 44100);
        check("rf5c400: key off releases the channel", !a.SlotActive(0), "");
        var p = Make(0x5000, false, 0x4700); var rp = Listen(p, 4410);   // 오른쪽 47h = 끝 (0)
        check("rf5c400: pan 47h silences that side", rp.peak > 5000 && rp.peakR == 0, rp.peak + " / " + rp.peakR);
    }

    public static (bool sound, string note) Measure(HootArchive.Entry e, string dir, int code, double seconds)
    {
        var m = HootKonamiHornet.Boot(e, name => { string f = HootArchive.FindFile(dir, name); return f != null ? File.ReadAllBytes(f) : null; });
        bool pc = Environment.GetEnvironmentVariable("HOOT_PC") != null;
        if (pc) m.PcCount = new System.Collections.Generic.Dictionary<int, int>();
        long keys0 = m.KeyOns;
        if (double.TryParse(Environment.GetEnvironmentVariable("HOOT_WAIT"), out double wait)) m.RunSeconds(wait);
        m.Request(code);
        double peak = 0, sum = 0; long n = (long)(seconds * 44100);
        string wav = Environment.GetEnvironmentVariable("HOOT_WAV");
        var pcm = wav != null ? new System.Collections.Generic.List<short>() : null;
        for (long i = 0; i < n; i++) { m.Generate(out int l, out int rr); double a = Math.Abs(l) / 32768.0; peak = Math.Max(peak, a); sum += a; if (pcm != null) { pcm.Add((short)Math.Clamp(l, -32768, 32767)); pcm.Add((short)Math.Clamp(rr, -32768, 32767)); } }
        if (pcm != null) WriteWav(Path.Combine(wav, e.Archive + "_" + code.ToString("X8") + ".wav"), pcm);
        string note = "boot " + m.BootTime.ToString("0.00") + "s peak " + peak.ToString("0.000") + " avg " + (sum / n).ToString("0.0000") + ", voices " + m.Pcm.SlotsUsed.ToString("X8")
            + ", keyons " + keys0 + "/" + m.KeyOns + ", irq host " + m.HostIrqs + " timer " + m.TimerIrqs + ", PC " + m.Cpu.PC.ToString("X6") + " mask " + m.Cpu.IntMask
            + ", to host " + m.SoundToHost(0).ToString("X2") + " " + m.SoundToHost(1).ToString("X2")
            + ", latch reads " + string.Join(" ", m.LatchReadPcs.OrderByDescending(x => x.Value).Take(4).Select(x => x.Key.ToString("X6") + ":" + x.Value))
            + (m.OtherWrites.Count > 0 ? ", other " + string.Join(" ", m.OtherWrites.OrderByDescending(x => x.Value).Take(5).Select(x => x.Key.ToString("X6") + ":" + x.Value)) : "")
            + (m.OtherReads.Count > 0 ? ", reads " + string.Join(" ", m.OtherReads.OrderByDescending(x => x.Value).Take(5).Select(x => x.Key.ToString("X6") + ":" + x.Value)) : "")
            + (m.Missing.Count > 0 ? ", missing " + string.Join(" ", m.Missing) : "") + (m.Unsupported.Count > 0 ? ", unsupported " + string.Join(" ", m.Unsupported) : "");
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
