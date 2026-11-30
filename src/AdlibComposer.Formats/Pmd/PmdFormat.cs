using System;
using System.IO;
using System.Linq;
using AdlibComposer.Formats.Fmp;

namespace AdlibComposer.Formats.Pmd;

/// <summary>
/// PMD (PC-98 FM 음원 드라이버 PMD의 곡: .M · .M2 · .MZ, 메모에 적힌 .PPC = ADPCM 음색)를 VGM (YM2608)으로.
/// 98fmplayer의 fmdriver_pmd.c를 옮긴 <see cref="PmdDriver"/>를 <see cref="OpnaHost"/> 위에서 돌린다. 되풀이를 두 번 돌면 끝 (페이드).
/// PPZ8 (PCM) 파트 · PPS · FM 효과음은 소리 없음 (원본 98fmplayer도 PPS · FM 효과음 없음, PPZ8은 M3-3에서).
/// </summary>
public static class PmdFormat
{
    public static readonly string[] Extensions = { ".m", ".m2", ".mz" };
    public const double MaxSeconds = 600;

    public static VgmSong Load(string path)
    {
        var v = Render(File.ReadAllBytes(path), FindPpc(path), Path.GetFileNameWithoutExtension(path), out _);
        v.FilePath = path;
        return v;
    }

    /// <summary>곡 메모의 PPC 이름 → 같은 폴더의 .PPC (대소문자 무시). 없으면 null.</summary>
    public static byte[] FindPpc(string path)
    {
        try
        {
            var drv = new PmdDriver(new NullBus(), null);
            if (!drv.Load(File.ReadAllBytes(path))) return null;
            drv.Init();
            if (drv.PpcFile.Length == 0) return null;
            string dir = Path.GetDirectoryName(Path.GetFullPath(path)) ?? "";
            string want = drv.PpcFile + ".PPC";
            var f = Directory.Exists(dir) ? Directory.GetFiles(dir).FirstOrDefault(x => string.Equals(Path.GetFileName(x), want, StringComparison.OrdinalIgnoreCase)) : null;
            return f != null ? File.ReadAllBytes(f) : null;
        }
        catch (IOException) { return null; }
    }

    /// <summary>곡 자료 → VGM. info = 드라이버 정보 (PPC 이름 · 되풀이 수 · OPNA 쓰기 수).</summary>
    public static VgmSong Render(byte[] data, byte[] ppc, string name, out string info, double maxSeconds = MaxSeconds)
    {
        var w = new VgmWriter { System = "PC-9801", Notes = "PMD" };
        w.SetClock(VgmWriter.ClockYm2608, OpnaHost.OpnaClock);
        var host = new OpnaHost(w);
        var drv = new PmdDriver(host, null);
        if (!drv.Load(data)) throw new InvalidDataException("PMD 곡이 아닙니다.");
        host.Interrupt = drv.Interrupt;
        drv.Init();
        bool ppcOk = ppc != null && drv.PpcFile.Length > 0 && drv.PpcLoad(ppc);
        const int step = 512;
        while (drv.Playing && drv.WorkLoopCnt < 2 && host.Seconds < maxSeconds) host.Advance(step);
        bool looped = (drv.WorkLoopCnt >= 2 && drv.WorkLoopCnt != 0xff) || host.Seconds >= maxSeconds;
        string title = (drv.Comment(0) ?? "").Trim();
        w.Title = title.Length > 0 ? title : name;
        var v = VgmFormat.Read(w.ToArray());
        v.TitleEn = w.Title;
        string composer = (drv.Comment(1) ?? "").Trim();
        if (composer.Length > 0) v.AuthorEn = composer;
        v.SourceFormat = "PMD (PC-98" + (drv.PpcFile.Length > 0 ? ", PPC " + drv.PpcFile + (ppcOk ? "" : " 없음") : "") + (drv.PpzFile.Length > 0 ? ", PPZ " + drv.PpzFile + " 없음" : "") + ")";
        if (looped) v.FadeSeconds = 5;
        info = "ppc=" + drv.PpcFile + (ppcOk ? "" : "(missing)") + " ppz=" + drv.PpzFile + " loops=" + drv.WorkLoopCnt + " writes=" + host.WriteCount + " sec=" + host.Seconds.ToString("0.0");
        return v;
    }

    /// <summary>시험용: OPNA 쓰기 기록 (98fmplayer fmdriver_pmd.c 기준 프로그램과 같은 형식, 되풀이 2번 또는 seconds까지).</summary>
    public static string Trace(byte[] data, byte[] ppc, double seconds)
    {
        var w = new VgmWriter();
        var host = new OpnaHost(w) { Trace = new System.Text.StringBuilder() };
        var drv = new PmdDriver(host, null);
        if (!drv.Load(data)) return "load failed\n";
        host.Interrupt = drv.Interrupt;
        drv.Init();
        if (ppc != null) drv.PpcLoad(ppc);
        long total = 0, limit = (long)(seconds * OpnaHost.SRate);
        while (drv.Playing && drv.WorkLoopCnt < 2 && total < limit) { host.Advance(512); total += 512; }
        return host.Trace.ToString();
    }

    private sealed class NullBus : IOpnaBus
    {
        public void Write(int addr, int data) { }
        public int Read(int addr) { return 0; }
        public int Status(bool a1) { return 0; }
    }
}
