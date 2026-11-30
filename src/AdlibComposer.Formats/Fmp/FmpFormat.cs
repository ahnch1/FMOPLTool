using System;
using System.IO;
using System.Linq;

namespace AdlibComposer.Formats.Fmp;

/// <summary>
/// FMP (PC-98 FM 음원 드라이버 FMP의 곡: OPI · OVI · OZI, 같은 폴더의 PVI = ADPCM 음색)를 VGM (YM2608)으로.
/// 98fmplayer의 fmdriver_fmp.c를 옮긴 <see cref="FmpDriver"/>를 <see cref="OpnaHost"/> 위에서 돌린다. 되풀이를 두 번 돌면 끝 (페이드).
/// PPZ8 (PCM) 파트: 곡이 적은 PPZ 이름의 같은 폴더 .PVI를 PPZ8 묶음 0으로 (98fmplayer와 같음).
/// </summary>
public static class FmpFormat
{
    public static readonly string[] Extensions = { ".opi", ".ovi", ".ozi" };
    public const double MaxSeconds = 600;

    public static VgmSong Load(string path)
    {
        var files = AdlibComposer.Formats.Pmd.PcFiles.Finder(path);
        var drv = new FmpDriver(new NullBus(), null);
        byte[] data = File.ReadAllBytes(path);
        byte[] pvi = drv.Load(data) && drv.PviName.Length > 0 ? files(drv.PviName + ".PVI") : null;
        var v = Render(data, pvi, Path.GetFileNameWithoutExtension(path), out _, MaxSeconds, files);
        v.FilePath = path;
        return v;
    }

    /// <summary>곡 안 PVI 이름 → 같은 폴더의 .PVI (대소문자 무시). 없으면 null.</summary>
    public static byte[] FindPcm(string path)
    {
        try
        {
            var drv = new FmpDriver(new NullBus(), null);
            if (!drv.Load(File.ReadAllBytes(path)) || drv.PviName.Length == 0) return null;
            string dir = Path.GetDirectoryName(Path.GetFullPath(path)) ?? "";
            string want = drv.PviName + ".PVI";
            var f = Directory.Exists(dir) ? Directory.GetFiles(dir).FirstOrDefault(x => string.Equals(Path.GetFileName(x), want, StringComparison.OrdinalIgnoreCase)) : null;
            return f != null ? File.ReadAllBytes(f) : null;
        }
        catch (IOException) { return null; }
    }

    /// <summary>곡 자료 → VGM. info = 드라이버 정보 (PVI 이름 · 되풀이 수 · OPNA 쓰기 수).</summary>
    public static VgmSong Render(byte[] data, byte[] pvi, string name, out string info, double maxSeconds = MaxSeconds, Func<string, byte[]> files = null)
    {
        var w = new VgmWriter { System = "PC-9801", Notes = "FMP" };
        w.SetClock(VgmWriter.ClockYm2608, OpnaHost.OpnaClock);
        var host = new OpnaHost(w);
        var ppz = new Ppz8Data();
        var rec = new Ppz8Recorder(w, ppz);
        var drv = new FmpDriver(host, rec);
        if (!drv.Load(data)) throw new InvalidDataException("FMP 곡이 아닙니다 (FMC · ELF 표시가 없음).");
        host.Interrupt = drv.Interrupt;
        drv.Init();
        bool pviOk = pvi != null && drv.PviName.Length > 0 && drv.AdpcmLoad(pvi);
        byte[] ppzPvi = drv.PpzName.Length > 0 && files != null ? files(drv.PpzName + ".PVI") : null;
        bool ppzOk = ppzPvi != null && ppz.PviLoad(0, ppzPvi);
        if (ppzOk) ppz.Names[0] = drv.PpzName + ".PVI";
        const int step = 512;
        while (drv.Playing && drv.WorkLoopCnt < 2 && host.Seconds < maxSeconds) host.Advance(step);
        bool looped = (drv.WorkLoopCnt >= 2 && drv.WorkLoopCnt != 0xff) || host.Seconds >= maxSeconds;
        string title = drv.Comment[0].Trim();
        w.Title = title.Length > 0 ? title : name;
        var v = VgmFormat.Read(w.ToArray());
        v.TitleEn = w.Title;
        if (ppz.Loaded) v.Ppz8 = ppz;
        v.SourceFormat = "FMP (PC-98" + (drv.PviName.Length > 0 ? ", PVI " + drv.PviName + (pviOk ? "" : " 없음") : "") + (drv.PpzName.Length > 0 ? ", PPZ " + drv.PpzName + (ppzOk ? "" : " 없음") : "") + ")";
        if (looped) v.FadeSeconds = 5;
        info = "pvi=" + drv.PviName + (pviOk ? "" : "(missing)") + " ppz=" + drv.PpzName + (ppzOk || drv.PpzName.Length == 0 ? "" : "(missing)") + " ppzcalls=" + rec.CallCount + " loops=" + drv.WorkLoopCnt + " writes=" + host.WriteCount + " sec=" + host.Seconds.ToString("0.0");
        return v;
    }

    /// <summary>시험용: OPNA 쓰기 기록 (98fmplayer fmdriver_fmp.c 기준 프로그램과 같은 형식, 되풀이 2번 또는 seconds까지).
    /// withPpz8 = PPZ8을 붙이고 호출도 "z…" 줄로 (기준 프로그램 다섯째 인자), ppz = PPZ8 묶음 0으로 쓸 PVI (없으면 null).</summary>
    public static string Trace(byte[] data, byte[] pvi, double seconds, bool withPpz8 = false, byte[] ppz = null)
    {
        var w = new VgmWriter();
        var host = new OpnaHost(w) { Trace = new System.Text.StringBuilder() };
        var pz = new Ppz8Data();
        var drv = new FmpDriver(host, withPpz8 ? new Ppz8Recorder(null, pz) { Trace = host.Trace } : null);
        if (!drv.Load(data)) return "load failed\n";
        host.Interrupt = drv.Interrupt;
        drv.Init();
        if (pvi != null) drv.AdpcmLoad(pvi);
        if (withPpz8 && ppz != null) pz.PviLoad(0, ppz);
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
