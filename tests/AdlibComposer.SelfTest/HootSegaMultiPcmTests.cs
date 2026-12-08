using System;
using System.IO;
using System.Linq;
using AdlibComposer.Audio;
using AdlibComposer.Audio.Chips;
using AdlibComposer.Formats;

namespace AdlibComposer.SelfTest;

/// <summary>hoot 세가 model2 (Model 1 사운드 보드) · system_multi (HootSegaMultiPcm, YM3438 + MultiPCM): 칩 + 실제 zip. 진단: HOOT_ZIP · HOOT_SONGS · HOOT_PC · HOOT_WAV · HOOT_WAIT · HOOT_SECONDS.</summary>
public static class HootSegaMultiPcmTests
{
    public static void Run(Action<string, bool, string> check)
    {
        check("hoot sega model2 · system_multi: playable, own board", HootArchive.Playable("sega", "model2") && HootArchive.Playable("sega", "system_multi") && HootSegaMultiPcm.Handles("SEGA", "system_multi") && !HootSegaMultiPcm.Handles("sega", "model2a"), "");
        ChipTests(check);

        string root = SopTests.FindDir("_incoming");
        string want = Environment.GetEnvironmentVariable("HOOT_ZIP");
        foreach (string name in want != null ? want.Split(',') : new[] { "vf", "orunners" })
        {
            string zip = root == null ? null : Path.Combine(root, "Hootarchive", "roms", name + ".zip");
            if (zip == null || !File.Exists(zip)) { Console.WriteLine("SKIP  hoot " + name + " (zip not found)"); continue; }
            string dir = ZipFolder.Extract(zip);
            var hoot = Directory.GetFiles(dir, "*" + HootArchive.Extension).Select(HootArchive.Load).FirstOrDefault(x => HootSegaMultiPcm.Handles(x.Driver, x.Type));
            if (hoot == null) { check("hoot " + name + ": .hoot entry", false, "none"); continue; }
            if (Environment.GetEnvironmentVariable("HOOT_SONGS") != null)
            {
                foreach (var t in hoot.Titles) Console.WriteLine("  " + name + " 0x" + t.Code.ToString("X4") + " " + Measure(hoot, dir, t.Code, 6).note + " | " + t.Title);
                continue;
            }
            var first = hoot.Titles.FirstOrDefault(t => t.Title.IndexOf("stop", StringComparison.OrdinalIgnoreCase) < 0 && t.Title.IndexOf("coin", StringComparison.OrdinalIgnoreCase) < 0);
            double secs = double.TryParse(Environment.GetEnvironmentVariable("HOOT_SECONDS"), out double hs) ? hs : 6;
            var r = Measure(hoot, dir, first.Code, secs);
            check("hoot " + name + ": song 0x" + first.Code.ToString("X4") + " makes sound in 6 s", r.sound, r.note);
        }
    }

    /// <summary>MultiPCM 칩만: 8비트 사인 한 주기 (100 표본) 되풀이 → 446.4Hz (10MHz / 224 / 100), 옥타브 +1, 12비트 표본, 키 끄기 뒤 릴리스, 팬.</summary>
    private static void ChipTests(Action<string, bool, string> check)
    {
        static MultiPcm Make(int oct, bool pcm12, int pan = 0, int release = 8)
        {
            var rom = new byte[0x10000];
            rom[0] = (byte)(pcm12 ? 0x40 : 0); rom[1] = 0x10; rom[2] = 0;   // 시작 1000h, 형식 (bit22 = 12비트)
            rom[3] = 0; rom[4] = 0;                                         // 되풀이 = 0
            rom[5] = 0xFF; rom[6] = 0x9C;                                   // 끝 = 10000h - FF9Ch = 100
            rom[8] = 0xF0; rom[9] = 0x00; rom[10] = (byte)(0xF0 | release); // 어택 F (바로), 디케이 없음, 키 비율 없음
            for (int i = 0; i < 100; i++)
            {
                int v = (int)Math.Round(Math.Sin(2 * Math.PI * i / 100) * 2000);   // 12비트 값 (±2047)
                if (!pcm12) rom[0x1000 + i] = (byte)(sbyte)(v >> 4);
                else
                {
                    int adr = 0x1000 + (i >> 1) * 3, w = v & 0xFFF;
                    if ((i & 1) == 0) { rom[adr] = (byte)(w >> 4); rom[adr + 1] = (byte)((rom[adr + 1] & 0xF0) | (w & 0xF)); }
                    else { rom[adr + 2] = (byte)(w >> 4); rom[adr + 1] = (byte)((rom[adr + 1] & 0x0F) | ((w & 0xF) << 4)); }
                }
            }
            var c = new MultiPcm(10000000) { ReadByte = a => a < rom.Length ? rom[a] : 0 };
            void W(int reg, int v) { c.Write(1, 0); c.Write(2, reg); c.Write(0, v); }
            W(2, 0); W(3, (oct & 0xF) << 4);   // 피치 0, 옥타브
            W(1, 0);                            // 표본 0
            W(0, pan << 4);
            W(5, 0x01);                         // TL 0 바로
            W(4, 0x80);                         // 키 온
            return c;
        }
        static (double hz, int peak, int peakR) Listen(MultiPcm c, int n)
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
        const double Base = 10000000.0 / 224 / 100;
        var a = Make(1, false); var ra = Listen(a, 44643);
        check("multipcm: 8-bit looped sine 100 samples = 446 Hz", Math.Abs(ra.hz - Base) < 3 && ra.peak > 10000 && a.SlotActive(0), ra.hz.ToString("0.0") + " Hz, peak " + ra.peak);
        var b = Make(2, false); var rb = Listen(b, 44643);
        check("multipcm: octave +1 = 893 Hz", Math.Abs(rb.hz - 2 * Base) < 4, rb.hz.ToString("0.0") + " Hz");
        var c12 = Make(1, true); var r12 = Listen(c12, 44643);
        check("multipcm: 12-bit sample = 446 Hz", Math.Abs(r12.hz - Base) < 3 && r12.peak > 10000, r12.hz.ToString("0.0") + " Hz, peak " + r12.peak);
        a.Write(1, 0); a.Write(2, 4); a.Write(0, 0x00);   // 키 오프 → 릴리스
        Listen(a, 44643 * 3);
        check("multipcm: key off releases the slot", !a.SlotActive(0), "");
        var p = Make(1, false, 7); var rp = Listen(p, 4464);   // 팬 7 = 왼쪽 끔
        check("multipcm: pan 7 silences the left side", rp.peak == 0 && rp.peakR > 10000, rp.peak + " / " + rp.peakR);
    }

    public static (bool sound, string note) Measure(HootArchive.Entry e, string dir, int code, double seconds)
    {
        var m = HootSegaMultiPcm.Boot(e, name => { string f = HootArchive.FindFile(dir, name); return f != null ? File.ReadAllBytes(f) : null; });
        bool pc = Environment.GetEnvironmentVariable("HOOT_PC") != null;
        if (pc) m.PcCount = new System.Collections.Generic.Dictionary<int, int>();
        long keys0 = m.Pcm1.KeyOns + (m.Pcm2?.KeyOns ?? 0);
        if (double.TryParse(Environment.GetEnvironmentVariable("HOOT_WAIT"), out double wait)) m.RunSeconds(wait);
        m.Request(code);
        double peak = 0, sum = 0; long n = (long)(seconds * 44100);
        string wav = Environment.GetEnvironmentVariable("HOOT_WAV");
        var pcm = wav != null ? new System.Collections.Generic.List<short>() : null;
        int fmActive = 0;
        for (long i = 0; i < n; i++)
        {
            m.Generate(out int l, out int rr); double a = Math.Max(Math.Abs(l), Math.Abs(rr)) / 32768.0; peak = Math.Max(peak, a); sum += a;
            if (pcm != null) { pcm.Add((short)l); pcm.Add((short)rr); }
            if ((i & 1023) == 0) for (int ch = 0; ch < 6; ch++) if (m.Opn.ChannelActive(ch)) fmActive |= 1 << ch;
        }
        if (pcm != null) WriteWav(Path.Combine(wav, e.Archive + "_" + code.ToString("X4") + ".wav"), pcm);
        string extra = "";
        if (m is HootSegaMultiPcm.Model1Board m1) extra = ", uart reads " + string.Join(" ", m1.UartReadPcs.OrderByDescending(x => x.Value).Take(4).Select(x => x.Key.ToString("X6") + ":" + x.Value)) + ", PC " + m1.Cpu.PC.ToString("X6") + " mask " + m1.Cpu.IntMask
            + (m1.TxBytes.Count > 0 ? ", tx " + string.Join(" ", m1.TxBytes.Take(12).Select(b => b.ToString("X2"))) : "");
        if (m is HootSegaMultiPcm.Multi32Board mm) extra = ", PC " + mm.Cpu.PC.ToString("X4") + " req " + mm.Ram[0x700].ToString("X2") + "/" + mm.Ram[0x800].ToString("X2");
        string note = "boot " + m.BootTime.ToString("0.00") + "s peak " + peak.ToString("0.000") + " avg " + (sum / n).ToString("0.0000")
            + ", pcm keyons " + keys0 + "/" + (m.Pcm1.KeyOns + (m.Pcm2?.KeyOns ?? 0)) + " voices " + m.Pcm1.SlotsUsed.ToString("X7") + (m.Pcm2 != null ? "/" + m.Pcm2.SlotsUsed.ToString("X7") : "") + ", fm " + fmActive.ToString("X2")
            + ", timer irqs " + m.TimerIrqs + extra
            + (m.OtherWrites.Count > 0 ? ", other " + string.Join(" ", m.OtherWrites.OrderByDescending(x => x.Value).Take(5).Select(x => x.Key.ToString("X6") + ":" + x.Value)) : "")
            + (m.OtherReads.Count > 0 ? ", reads " + string.Join(" ", m.OtherReads.OrderByDescending(x => x.Value).Take(5).Select(x => x.Key.ToString("X6") + ":" + x.Value)) : "")
            + (m.Missing.Count > 0 ? ", missing " + string.Join(" ", m.Missing) : "") + (m.Unsupported.Count > 0 ? ", unsupported " + string.Join(" ", m.Unsupported) : "");
        if (Environment.GetEnvironmentVariable("HOOT_SLOTS") != null) note += "\n    pcm1" + m.Pcm1.Describe() + (m.Pcm2 != null ? "\n    pcm2" + m.Pcm2.Describe() : "");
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
