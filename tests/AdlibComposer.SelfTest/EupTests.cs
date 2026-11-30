using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using AdlibComposer.Audio;
using AdlibComposer.Audio.Chips;
using AdlibComposer.Formats;
using AdlibComposer.Formats.Eup;

namespace AdlibComposer.SelfTest;

/// <summary>
/// FM TOWNS EUP (modizer 대조 M3-4): 만든 시험 곡 (실제 음색 glyph.FMB · albus.PMB — _incoming/FM_TOWNS_EUP_An_Empty_Tome-main)을
/// 원본 eupmini 기준 프로그램 (tests/refharness/eup_harness.cpp)과 같은 기록 · PCM 출력이 나오는지 SHA-256으로 본다.
/// </summary>
public static class EupTests
{
    public static readonly string SampleDir = Path.Combine(FindRepo() ?? ".", "_incoming", "FM_TOWNS_EUP_An_Empty_Tome-main");

    /// <summary>시험 곡 이름 → (기록 SHA, PCM SHA): 기준 프로그램 (zig로 빌드한 eupref.exe, 60초)에서 얻은 값.</summary>
    private static readonly (string Name, string Trace, string Pcm)[] Refs =
    {
        ("song0", "20f0a1f337ba68ad", "5e22c0665050981d"),
        ("song1", "71b18e78da0f923f", "d58cb49826c8e22b"),
        ("song2", "4c2c54684a61a816", "818e6ac27ff800bc"),
        ("song3", "21df5c9c8b421e2f", "23a5f6777116a17f"),
        ("song4", "4b8434561c3e15b7", "816bc32ffef1fa5b"),
    };

    public static void Run(Action<string, bool, string> report)
    {
        void check(string name, bool ok, string detail = "") { report(name, ok, detail); }

        // 머리 · 틱 길이
        var song = MakeSong(0);
        var h = new EupHeader(song);
        check("EUP header: tempo, FMB/PMB names, track map", h.Tempo == 120 && h.FmbName == "glyph" && h.PmbName == "albus" && h.TrackChannel[2] == 2 && h.FmChannel[3] == 1,
            h.Tempo + " " + h.FmbName + " " + h.PmbName);
        string trace = EupFormat.Trace(song, null, null, 5);
        var ticks = trace.Split('\n').Where(l => l.StartsWith("t ")).ToList();
        check("EUP tick length at 120 BPM = 44100*5208/1012000+1 = 227 samples", ticks.Count > 0 && ticks[0] == "t 227", ticks.FirstOrDefault());
        check("EUP note writes key-on 0x28", trace.Contains("0 28 f0\n") && trace.Contains("0 28 0\n"));

        // 실제 음색 (있으면)
        string fmbPath = Path.Combine(SampleDir, "glyph.FMB"), pmbPath = Path.Combine(SampleDir, "albus.PMB");
        if (!File.Exists(fmbPath) || !File.Exists(pmbPath)) { check("EUP sample banks present (skipped)", true, "없음: " + SampleDir); return; }
        byte[] fmb = File.ReadAllBytes(fmbPath), pmb = File.ReadAllBytes(pmbPath);
        var pb = new EupPcmBank(pmb);
        check("PMB: 32 instruments, 4 sounds, PIANO split 0 = A_PIANO", pb.SoundCount == 4 && pb.Instrument[0].Name == "PIANO" && pb.Instrument[0].FindSound(60)?.Name == "A_PIANO",
            pb.SoundCount + " " + pb.Instrument[0].Name);
        var v = EupFormat.Render(MakeSong(1), fmb, pmb, "test", out string info, 30);
        check("EUP renders to VGM: YM2612 6,350,400Hz + TOWNS PCM", v.Ym2612Clock == EupFormat.Ym2612Clock && v.EupPcm != null && v.TotalSamples > 44100 * 5, info);
        var player = new VgmPlayer();
        player.Start(v, 0, null);
        double sum = 0;
        int count = 44100 * 4;
        for (int i = 0; i < count; i++) { player.Step(); player.Generate(out double l, out double r); sum += l * l + r * r; }
        check("EUP VGM plays (FM + PCM)", sum > 0, Math.Sqrt(sum / (count * 2)).ToString("0.000"));

        foreach (var (name, traceSha, pcmSha) in Refs)
        {
            int k = int.Parse(name.Substring(4));
            var ms = new MemoryStream();
            string t = EupFormat.Trace(MakeSong(k), fmb, pmb, 60, ms, b => new PcmSink(b));
            check("EUP matches eupmini reference: " + name, Sha(System.Text.Encoding.ASCII.GetBytes(t)) == traceSha && Sha(ms.ToArray()) == pcmSha);
        }
    }

    /// <summary>시험 PCM 자리 = Audio EupPcmChip.</summary>
    public sealed class PcmSink : EupFormat.IEupPcmSink
    {
        private readonly EupPcmChip chip;
        public PcmSink(EupPcmBank b) { chip = new EupPcmChip(b); }
        public void Write(int op, int value) { chip.Write(0, op, value); }
        public void Generate(out int left, out int right) { chip.Generate(out left, out right); }
    }

    public static string Sha(byte[] b) { using (var s = SHA256.Create()) return BitConverter.ToString(s.ComputeHash(b)).Replace("-", "").ToLowerInvariant().Substring(0, 16); }

    // ---------------------------------------------------------------- 시험 곡 만들기

    /// <summary>
    /// 시험 곡 k (0 = 짧음, 1~ = 여러 기능): 채널 0 = FM 장치 셋 (화음 돌려쓰기), 채널 1 = FM 둘 (벤드 · 모듈레이션 · 서스테인),
    /// 채널 4 = FM 하나, 채널 2 · 3 = PCM 둘씩 (피아노 · 현 · 기타 · 심벌), 템포 바꾸기 · 마디 · 더미 · 지원 안 하는 명령 · SysEx.
    /// </summary>
    public static byte[] MakeSong(int k)
    {
        var head = new byte[EupHeader.Size + 6];
        void str(int at, string s) { for (int i = 0; i < s.Length; i++) head[at + i] = (byte)s[i]; }
        str(0, "EUP TEST " + k);
        str(0x20, "fmopltool");
        for (int n = 0; n < 32; n++) head[0x394 + n] = (byte)(n < 5 ? n : 0);
        byte[] fmMap = { 0, 0, 0, 1, 1, 4 };
        for (int n = 0; n < 6; n++) head[0x6d4 + n] = fmMap[n];
        byte[] pcmMap = { 2, 2, 3, 3, 0xFF, 0xFF, 0xFF, 0xFF };
        for (int n = 0; n < 8; n++) head[0x6da + n] = pcmMap[n];
        str(0x6e2, "glyph   ");
        str(0x6ea, "albus   ");
        head[EupHeader.Size + 5] = 90;   // 120 BPM

        var ev = new List<byte>();
        var rnd = new Random(1234 + k);
        void pk(int st, int tr, int step, int a, int b) { ev.AddRange(new[] { (byte)st, (byte)tr, (byte)(step & 0x7f), (byte)(step >> 7), (byte)a, (byte)b }); }
        void note(int tr, int step, int n, int on, int gate, int off)
        {
            pk(0x90, tr, step, n, on);
            ev.AddRange(new[] { (byte)0x80, (byte)(gate & 15), (byte)((gate >> 4) & 15), (byte)((gate >> 8) & 15), (byte)((gate >> 12) & 15), (byte)off });
        }
        void bar() { pk(0xF2, 4, 0, 0, 0); }   // 앞 마디 384

        // 첫 마디: 설정
        pk(0xF8, 0, 0, k == 0 ? 90 : 100, 0);
        pk(0xC0, 0, 0, 2, 0);     // FM Fantasy
        pk(0xC0, 1, 0, 0, 0);     // FM Bass
        pk(0xC0, 4, 0, 5, 0);
        pk(0xC0, 2, 0, 0, 0);     // PCM PIANO
        pk(0xC0, 3, 0, 2, 0);     // PCM STRINGS
        pk(0xB0, 0, 0, 7, 110);
        pk(0xB0, 2, 0, 10, 0x20); // PCM 팬 왼쪽
        pk(0xB0, 3, 0, 10, 0x60);
        pk(0xB0, 1, 0, 10, 0x10); // FM 팬 왼쪽
        pk(0xFF, 0, 0, 0, 0);
        note(0, 0, 60, 100, 90, 64);
        note(0, 0, 64, 90, 90, 0);
        note(0, 0, 67, 80, 90, 0x90);
        note(1, 0, 36, 120, 180, 64);
        note(2, 0, 60, 100, 100, 64);
        note(3, 48, 55, 90, 300, 64);
        note(4, 96, 72, 70, 40, 64);
        int measures = k == 0 ? 1 : 12 + k * 4;
        if (k > 0)
        {
            note(0, 192, 62, 100, 90, 64);
            note(0, 192, 65, 100, 90, 64);
            note(0, 192, 69, 100, 90, 64);
            note(0, 192, 72, 100, 90, 64);   // 장치 셋보다 많은 음: 돌려씀
            pk(0xE0, 1, 200, 0, 0x50);       // 벤드 위
            pk(0xE0, 1, 260, 0, 0x30);
            pk(0xE0, 1, 300, 0, 0x40);
            note(2, 288, 72, 127, 40, 30);
        }
        bar();
        for (int m = 1; m < measures; m++)
        {
            if (m == 3) pk(0xF8, 0, 0, 60, 1);   // 템포 30 + 60 + 128 = 218
            if (m == 6) pk(0xF8, 0, 0, 40, 0);
            if (m == 4) { pk(0xB0, 1, 0, 1, 64); pk(0xB0, 1, 0, 64, 127); }   // 모듈레이션 · 서스테인
            if (m == 5) { pk(0xB0, 1, 0, 1, 0); pk(0xB0, 1, 0, 64, 0); }
            if (m == 2) pk(0xC0, 2, 0, 3, 0);   // PCM GUITAR
            if (m == 4) pk(0xC0, 2, 0, 1, 0);   // PCM CYMBAL (72 이상만: 아래 칸은 소리 없음)
            if (m == 5) pk(0xC0, 2, 0, 0, 0);
            if (m == 7) pk(0xC0, 0, 0, 7 + k, 0);
            if (m == 8) pk(0xB0, 3, 0, 7, 60);
            if (m == 9) { pk(0xA0, 0, 0, 60, 30); }   // 지원 안 함: 그 틱 끝
            if (m == 10)
            {
                pk(0xF0, 0, 0, 0xFF, 0xFF);
                ev.AddRange(new byte[] { 0x41, 0x10, 0x42, 0x12, 0x40, 0x01 });
                ev.AddRange(new byte[] { 0x00, 0x7F, 0x7F, 0x7F, 0x7F, 0x7F });
            }
            for (int s = 0; s < 384; s += 48)
            {
                int roll = rnd.Next(100);
                if (roll < 70) note(0, s, 48 + rnd.Next(36), 60 + rnd.Next(67), 20 + rnd.Next(80), rnd.Next(2) == 0 ? 0 : 64);
                if (roll < 40) note(0, s, 48 + rnd.Next(36), 60 + rnd.Next(67), 20 + rnd.Next(80), 64);
                if (s % 96 == 0) note(1, s, 30 + rnd.Next(20), 90 + rnd.Next(37), 60 + rnd.Next(60), 64);
                if (s % 96 == 48) note(4, s, 60 + rnd.Next(24), 50 + rnd.Next(60), 30, 64);
                int pn = m == 4 ? 72 + rnd.Next(40) : 45 + rnd.Next(40);
                if (roll % 3 == 0) note(2, s, pn, 60 + rnd.Next(67), 10 + rnd.Next(200), 0);
                if (s == 0) note(3, s, 48 + rnd.Next(24), 70 + rnd.Next(57), 300 + rnd.Next(1200), 64);
                if (s == 192 && m % 2 == 0) pk(0xE0, 2, s + 10, rnd.Next(128), rnd.Next(128));
            }
            bar();
        }
        pk(0xFE, 0, 384, 0, 0);
        var all = new byte[head.Length + ev.Count];
        Array.Copy(head, all, head.Length);
        ev.CopyTo(all, head.Length);
        return all;
    }

    /// <summary>--eupmake 폴더: 시험 곡 EUPTEST0~4.EUP + 음색 (glyph.FMB · albus.PMB 복사) — 기준 프로그램용.</summary>
    public static int Make(string dir)
    {
        Directory.CreateDirectory(dir);
        for (int k = 0; k <= 4; k++) File.WriteAllBytes(Path.Combine(dir, "EUPTEST" + k + ".EUP"), MakeSong(k));
        foreach (var f in new[] { "glyph.FMB", "albus.PMB" })
            if (File.Exists(Path.Combine(SampleDir, f))) File.Copy(Path.Combine(SampleDir, f), Path.Combine(dir, f), true);
        Console.WriteLine("made " + dir);
        return 0;
    }

    /// <summary>--euptrace 곡.eup 출력.txt 초 [출력.pcm]: 기준 프로그램과 같은 기록.</summary>
    public static int TraceCli(string[] args)
    {
        string path = args[1];
        byte[] data = File.ReadAllBytes(path);
        var h = new EupHeader(data);
        var files = AdlibComposer.Formats.Pmd.PcFiles.Finder(path);
        byte[] fmb = h.FmbName.Length > 0 ? files(h.FmbName + ".FMB") : null;
        byte[] pmb = h.PmbName.Length > 0 ? files(h.PmbName + ".PMB") : null;
        double sec = args.Length > 3 ? double.Parse(args[3], System.Globalization.CultureInfo.InvariantCulture) : 60;
        Stream pcm = args.Length > 4 ? File.Create(args[4]) : null;
        string t = EupFormat.Trace(data, fmb, pmb, sec, pcm, b => new PcmSink(b));
        pcm?.Dispose();
        File.WriteAllText(args[2], t);
        Console.WriteLine("trace " + Sha(System.Text.Encoding.ASCII.GetBytes(t)) + (args.Length > 4 ? " pcm " + Sha(File.ReadAllBytes(args[4])) : ""));
        return 0;
    }

    /// <summary>--eupfm 곡.eup 출력.raw 초: 같은 쓰기를 이 프로그램의 YM2612 (OpnChip, 44,100Hz)에 — 원본 MAME와 크기 · 모양 대조용 (16bit 스테레오).</summary>
    public static int FmCli(string[] args)
    {
        string path = args[1];
        byte[] data = File.ReadAllBytes(path);
        var h = new EupHeader(data);
        var files = AdlibComposer.Formats.Pmd.PcFiles.Finder(path);
        var fm = new EupFmBank();
        fm.Load(h.FmbName.Length > 0 ? files(h.FmbName + ".FMB") : null);
        double sec = args.Length > 3 ? double.Parse(args[3], System.Globalization.CultureInfo.InvariantCulture) : 60;
        using (var f = File.Create(args[2]))
        {
            var o = new FmOnly(f);
            var drv = new EupDriver(data, fm, null, o);
            while (drv.Playing && o.Samples < sec * EupDriver.Rate) drv.NextTick();
        }
        return 0;
    }

    private sealed class FmOnly : IEupOut
    {
        private readonly OpnChip chip = new OpnChip(OpnChip.Variant.Ym2612, EupFormat.Ym2612Clock);
        private readonly Stream f;
        public long Samples;
        public FmOnly(Stream f) { this.f = f; chip.Reset(); }
        public void Fm(int bank, int addr, int value) { chip.Write(bank != 0 && addr >= 0x30 ? 1 : 0, addr, value); }
        public void Pcm(int op, int value) { }
        public void Tick(int samples)
        {
            var b = new byte[samples * 4];
            for (int i = 0; i < samples; i++)
            {
                chip.Generate(out int l, out int r);
                short sl = SoundChips.Clip(l), sr = SoundChips.Clip(r);
                b[i * 4] = (byte)sl; b[i * 4 + 1] = (byte)(sl >> 8); b[i * 4 + 2] = (byte)sr; b[i * 4 + 3] = (byte)(sr >> 8);
            }
            f.Write(b, 0, b.Length);
            Samples += samples;
        }
    }

    private static string FindRepo()
    {
        var d = new DirectoryInfo(AppContext.BaseDirectory);
        while (d != null && !Directory.Exists(Path.Combine(d.FullName, "_incoming"))) d = d.Parent;
        return d?.FullName;
    }
}
