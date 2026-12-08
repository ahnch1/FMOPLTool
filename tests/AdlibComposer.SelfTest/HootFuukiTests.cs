using System;
using System.IO;
using System.Linq;
using AdlibComposer.Audio;
using AdlibComposer.Audio.Chips;
using AdlibComposer.Formats;

namespace AdlibComposer.SelfTest;

/// <summary>YMF278B 칩 + hoot 풍기 FG-3 보드 (HootFuuki): asurabld 실제 zip, 진단 (HOOT_ZIP · HOOT_SONGS · HOOT_PC · HOOT_WAV).</summary>
public static class HootFuukiTests
{
    public static void Run(Action<string, bool, string> check)
    {
        check("hoot fuuki fg3: playable, own board", HootArchive.Playable("fuuki", "fg3") && HootFuuki.Handles("Fuuki", "fg3") && !HootFuuki.Handles("konami", "gx400"), "");
        ChipTests(check);

        string root = SopTests.FindDir("_incoming");
        string want = Environment.GetEnvironmentVariable("HOOT_ZIP");
        foreach (string name in want != null ? want.Split(',') : new[] { "asurabld" })
        {
            string zip = root == null ? null : Path.Combine(root, "Hootarchive", "roms", name + ".zip");
            if (zip == null || !File.Exists(zip)) { Console.WriteLine("SKIP  hoot " + name + " (zip not found)"); continue; }
            string dir = ZipFolder.Extract(zip);
            var all = Directory.GetFiles(dir, "*" + HootArchive.Extension).Select(HootArchive.Load).Where(x => HootFuuki.Handles(x.Driver, x.Type)).ToList();
            if (all.Count == 0) { check("hoot " + name + ": .hoot entry", false, "none"); continue; }
            foreach (var hoot in all)
            {
                if (hoot.Titles.Count == 0) continue;
                if (Environment.GetEnvironmentVariable("HOOT_SONGS") != null)
                {
                    foreach (var t in hoot.Titles) Console.WriteLine("  " + hoot.Archive + " 0x" + t.Code.ToString("X2") + " " + Measure(hoot, dir, t.Code, 8).note + " | " + t.Title);
                    continue;
                }
                var first = hoot.Titles.First();
                var r = Measure(hoot, dir, first.Code, 8);
                check("hoot " + hoot.Archive + ": song 0x" + first.Code.ToString("X2") + " makes sound in 8 s", r.sound, r.note);
            }
        }
    }

    /// <summary>YMF278B만 (TL은 키 켤 때 7Fh에서 0으로 표본마다 38씩 내려감 → 6000 표본 봄): NEW2 켜고, 파형 0 머리 (8비트, 시작 100h, 되풀이 0, 끝 32) + 사각파 32 표본 → 키 켜면 PCM 소리, 키 끄면 잦아듦. FM 타이머 1 → IRQ, 4번 레지스터 80h로 지움.</summary>
    private static void ChipTests(Action<string, bool, string> check)
    {
        var mem = new byte[0x400000];
        byte[] hdr = { 0x00, 0x01, 0x00, 0x00, 0x00, 0xFF, 0xE0, 0x00, 0xF0, 0x00, 0x0F, 0x00 };
        Array.Copy(hdr, mem, hdr.Length);
        for (int i = 0; i < 32; i++) mem[0x100 + i] = (byte)(i < 16 ? 0x40 : 0xC0);
        var y = new Ymf278b(33868800);
        y.Pcm.ReadByte = a => mem[a & 0x3FFFFF];
        void Fm(int r, int v) { y.Write(r >= 0x100 ? 2 : 0, r & 0xFF); y.Write(r >= 0x100 ? 3 : 1, v); }
        void Pcm(int r, int v) { y.Write(4, r); y.Write(5, v); }
        Fm(0x105, 3);
        Fm(0x02, 0xFF);   // T1 = 1 단위 (4 FM 표본)
        Fm(0x04, 0x01);
        int irqAt = -1;
        for (int i = 0; i < 16 && irqAt < 0; i++) { y.StepFm(out _, out _); if (y.Irq) irqAt = i; }
        Fm(0x04, 0x80);
        bool cleared = !y.Irq;
        Pcm(0x50, 0x00); Pcm(0x38, 0x00); Pcm(0x20, 0x00); Pcm(0x08, 0x00); Pcm(0x68, 0x80);
        int peakOn = 0;
        for (int i = 0; i < 6000; i++) { y.Mix(0, 0, out double l, out double r); peakOn = Math.Max(peakOn, (int)Math.Abs(l)); }
        Pcm(0x68, 0x00);
        int peakOff = 0;
        for (int i = 0; i < 44100; i++) { y.Mix(0, 0, out double l, out _); if (i > 40000) peakOff = Math.Max(peakOff, (int)Math.Abs(l)); }
        check("ymf278b: FM timer 1 → IRQ, reset clears; PCM wave on key-on (after TL ramp), silent after release", irqAt >= 2 && irqAt <= 4 && cleared && peakOn > 1000 && peakOff < 50 && y.Pcm.KeyOns == 1,
            "irq at " + irqAt + " cleared " + cleared + " peak on " + peakOn + " off " + peakOff + " keyons " + y.Pcm.KeyOns);
    }

    public static (bool sound, string note) Measure(HootArchive.Entry e, string dir, int code, double seconds)
    {
        var m = HootFuuki.Boot(e, name => { string f = HootArchive.FindFile(dir, name); return f != null ? File.ReadAllBytes(f) : null; });
        if (Environment.GetEnvironmentVariable("HOOT_PC") != null) m.PcCount = new System.Collections.Generic.Dictionary<int, int>();
        m.Request(code);
        double peak = 0, sum = 0; long n = (long)(seconds * 44100);
        string wav = Environment.GetEnvironmentVariable("HOOT_WAV");
        var pcm = wav != null ? new System.Collections.Generic.List<short>() : null;
        int fmPeak = 0, pcmPeak = 0;
        for (long i = 0; i < n; i++)
        {
            m.Generate(out int l, out int r);
            fmPeak = Math.Max(fmPeak, Math.Abs(m.LastFm)); pcmPeak = Math.Max(pcmPeak, Math.Abs(m.LastPcm)); double a = Math.Max(Math.Abs(l), Math.Abs(r)) / 32768.0; peak = Math.Max(peak, a); sum += a;
            if (pcm != null) { pcm.Add((short)l); pcm.Add((short)r); }
        }
        if (pcm != null) HootSetaTests.WriteWav(Path.Combine(wav, e.Archive + "_" + code.ToString("X2") + ".wav"), pcm);
        string note = "peak " + peak.ToString("0.000") + " avg " + (sum / n).ToString("0.0000") + ", fm writes " + m.Ymf.FmWrites + " pcm writes " + m.Ymf.PcmWrites + " keyons " + m.Ymf.Pcm.KeyOns
            + ", irq " + m.Irqs + " cmds " + m.Commands + " hs " + m.Handshakes + " [7FF0] " + m.Shared[0].ToString("X2") + ", mix " + m.Ymf.Pcm.Read(0xF8).ToString("X2") + "/" + m.Ymf.Pcm.Read(0xF9).ToString("X2") + " active " + Enumerable.Range(0, 24).Count(m.Ymf.Pcm.SlotActive) + " timers " + m.Ymf.FmReg(2).ToString("X2") + "/" + m.Ymf.FmReg(3).ToString("X2") + "/" + m.Ymf.FmReg(4).ToString("X2") + " fmpeak " + fmPeak + " pcmpeak " + pcmPeak + ", PC " + m.Cpu.PC.ToString("X4")
            + (m.OtherWrites.Count > 0 ? ", other " + string.Join(" ", m.OtherWrites.OrderByDescending(x => x.Value).Take(5).Select(x => x.Key.ToString("X4") + ":" + x.Value)) : "")
            + (m.OtherReads.Count > 0 ? ", reads " + string.Join(" ", m.OtherReads.OrderByDescending(x => x.Value).Take(5).Select(x => x.Key.ToString("X4") + ":" + x.Value)) : "")
            + (m.Missing.Count > 0 ? ", missing " + string.Join(" ", m.Missing) : "") + (m.Unsupported.Count > 0 ? ", unsupported " + string.Join(" ", m.Unsupported) : "");
        if (m.PcCount != null) note += "\n    PCs " + string.Join(" ", m.PcCount.OrderByDescending(x => x.Value).Take(24).Select(x => x.Key.ToString("X4") + ":" + x.Value));
        return (peak > 0.01, note);
    }
}
