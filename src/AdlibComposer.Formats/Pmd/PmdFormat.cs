using System;
using System.IO;
using AdlibComposer.Formats.Fmp;

namespace AdlibComposer.Formats.Pmd;

/// <summary>
/// PMD (PC-98 FM 음원 드라이버 PMD의 곡: .M · .M2 · .MZ)를 VGM (YM2608 + PPZ8)으로.
/// 98fmplayer의 fmdriver_pmd.c를 옮긴 <see cref="PmdDriver"/>를 <see cref="OpnaHost"/> 위에서 돌린다. 되풀이를 두 번 돌면 끝 (페이드).
/// 곡 메모에 적힌 같은 폴더 파일: PPC = OPNA ADPCM 음색, PPZ (둘까지) = PPZ8 음색 (.PVI 먼저, 없으면 .PZI — 98fmplayer와 같은 순서).
/// PCM 파일이 P86 (86 PCM)이면 J 파트가 PMD86 경로 (PMDWin을 옮김, <see cref="P86Data"/>) — PMDWin처럼 메모 확장자가 .P86이면 P86 먼저,
/// 아니면 PPC 먼저 읽고 없으면 같은 이름의 다른 쪽.
/// 메모의 PPS 파일이 있으면 PPSDRV (리듬 파트 SSG 드럼 → 4bit PCM, PMDWin을 옮김). FM 효과음 (EFC)은 소리 없음 (98fmplayer · PMDWin에도 없음).
/// </summary>
public static class PmdFormat
{
    public static readonly string[] Extensions = { ".m", ".m2", ".mz" };
    public const double MaxSeconds = 600;

    public static VgmSong Load(string path)
    {
        var v = Render(File.ReadAllBytes(path), PcFiles.Finder(path), Path.GetFileNameWithoutExtension(path), out _);
        v.FilePath = path;
        return v;
    }

    /// <summary>loadpmdppz: 이름.PVI 또는 이름.PZI를 PPZ8 묶음 bnum에. 읽었으면 true.</summary>
    private static bool LoadPpz(Ppz8Data ppz, int bnum, string name, Func<string, byte[]> files)
    {
        if (name.Length == 0 || files == null) return false;
        var pvi = files(name + ".PVI");
        if (pvi != null && ppz.PviLoad(bnum, pvi)) { ppz.Names[bnum] = name + ".PVI"; return true; }
        var pzi = files(name + ".PZI");
        if (pzi != null && ppz.PziLoad(bnum, pzi)) { ppz.Names[bnum] = name + ".PZI"; return true; }
        return false;
    }

    /// <summary>PMDWin music_load3의 PPC · P86 고르기. P86을 쓰면 drv.UseP86.</summary>
    private static void LoadPcm(PmdDriver drv, P86Data p86, Func<string, byte[]> files, out bool ppcOk, out bool p86Ok)
    {
        ppcOk = p86Ok = false;
        if (drv.PpcFile.Length == 0 || files == null) return;
        bool TryP86()
        {
            var d = files(drv.PpcFile + ".P86");
            if (d == null || !p86.Load(d)) return false;
            p86.Name = drv.PpcFile + ".P86";
            drv.UseP86 = true;
            return true;
        }
        bool TryPpc() { var d = files(drv.PpcFile + ".PPC"); return d != null && drv.PpcLoad(d); }
        if (drv.PcmExt == "P86") { p86Ok = TryP86(); if (!p86Ok) ppcOk = TryPpc(); }
        else { ppcOk = TryPpc(); if (!ppcOk) p86Ok = TryP86(); }
    }

    /// <summary>메모의 PPS 파일 (PMDWin: 메모 이름 그대로, 확장자 없으면 .PPS)을 읽으면 PPSDRV를 켬.</summary>
    private static bool LoadPps(PmdDriver drv, PpsData pps, Func<string, byte[]> files)
    {
        if (drv.PpsFile.Length == 0 || files == null) return false;
        string name = drv.PpsFile + "." + (drv.PpsExt.Length > 0 ? drv.PpsExt : "PPS");
        var d = files(name);
        if (d == null || !pps.Load(d)) return false;
        pps.Name = name;
        drv.UsePps = true;
        return true;
    }

    /// <summary>곡 자료 → VGM. files = 같은 폴더 파일 찾기 (이름.확장자 → 내용, 없으면 null). info = 드라이버 정보.</summary>
    public static VgmSong Render(byte[] data, Func<string, byte[]> files, string name, out string info, double maxSeconds = MaxSeconds)
    {
        var w = new VgmWriter { System = "PC-9801", Notes = "PMD" };
        w.SetClock(VgmWriter.ClockYm2608, OpnaHost.OpnaClock);
        var host = new OpnaHost(w);
        var ppz = new Ppz8Data();
        var rec = new Ppz8Recorder(w, ppz);
        var drv = new PmdDriver(host, rec);
        var p86 = new P86Data();
        var p86rec = new P86Recorder(w);
        drv.AttachP86(p86rec);
        var pps = new PpsData();
        var ppsrec = new PpsRecorder(w);
        drv.AttachPps(ppsrec);
        if (!drv.Load(data)) throw new InvalidDataException("PMD 곡이 아닙니다.");
        host.Interrupt = drv.Interrupt;
        drv.Init();
        LoadPcm(drv, p86, files, out bool ppcOk, out bool p86Ok);
        bool ppsOk = LoadPps(drv, pps, files);
        bool ppz1 = LoadPpz(ppz, 0, drv.PpzFile, files), ppz2 = LoadPpz(ppz, 1, drv.PpzFile2, files);
        const int step = 512;
        while (drv.Playing && drv.WorkLoopCnt < 2 && host.Seconds < maxSeconds) host.Advance(step);
        bool looped = (drv.WorkLoopCnt >= 2 && drv.WorkLoopCnt != 0xff) || host.Seconds >= maxSeconds;
        string title = (drv.Comment(0) ?? "").Trim();
        w.Title = title.Length > 0 ? title : name;
        var v = VgmFormat.Read(w.ToArray());
        v.TitleEn = w.Title;
        string composer = (drv.Comment(1) ?? "").Trim();
        if (composer.Length > 0) v.AuthorEn = composer;
        if (ppz.Loaded) v.Ppz8 = ppz;
        if (p86Ok) v.P86 = p86;
        if (ppsOk) v.Pps = pps;
        string Pcm(string kind, string file, bool ok) { return file.Length > 0 ? ", " + kind + " " + file + (ok ? "" : " 없음") : ""; }
        v.SourceFormat = "PMD" + (p86Ok ? "86" : "") + " (PC-98" + (p86Ok ? Pcm("P86", drv.PpcFile, true) : Pcm("PPC", drv.PpcFile, ppcOk)) + Pcm("PPS", drv.PpsFile, ppsOk) + Pcm("PPZ", drv.PpzFile, ppz1) + Pcm("PPZ", drv.PpzFile2, ppz2) + ")";
        if (looped) v.FadeSeconds = 5;
        info = "ppc=" + drv.PpcFile + (ppcOk || p86Ok ? "" : "(missing)") + (p86Ok ? " p86 calls=" + p86rec.CallCount : "") + (ppsOk ? " pps calls=" + ppsrec.CallCount : "") + " ppz=" + drv.PpzFile + (ppz1 || drv.PpzFile.Length == 0 ? "" : "(missing)")
            + " ppzcalls=" + rec.CallCount + " loops=" + drv.WorkLoopCnt + " writes=" + host.WriteCount + " sec=" + host.Seconds.ToString("0.0");
        return v;
    }

    /// <summary>
    /// 시험용: OPNA 쓰기 · PPZ8 호출 기록 (98fmplayer fmdriver_pmd.c 기준 프로그램 pmd_harness.c와 같은 형식, 되풀이 2번 또는 seconds까지).
    /// ppz = PPZ8 묶음 0 (.PVI 또는 .PZI 내용, 없으면 null).
    /// </summary>
    public static string Trace(byte[] data, byte[] ppc, double seconds, byte[] ppz = null)
    {
        var w = new VgmWriter();
        var host = new OpnaHost(w) { Trace = new System.Text.StringBuilder() };
        var pz = new Ppz8Data();
        var rec = new Ppz8Recorder(null, pz) { Trace = host.Trace };
        var drv = new PmdDriver(host, rec);
        if (!drv.Load(data)) return "load failed\n";
        host.Interrupt = drv.Interrupt;
        drv.Init();
        if (ppc != null) drv.PpcLoad(ppc);
        if (ppz != null) { if (ppz.Length >= 3 && ppz[0] == 'P' && ppz[1] == 'Z' && ppz[2] == 'I') pz.PziLoad(0, ppz); else pz.PviLoad(0, ppz); }
        long total = 0, limit = (long)(seconds * OpnaHost.SRate);
        while (drv.Playing && drv.WorkLoopCnt < 2 && total < limit) { host.Advance(512); total += 512; }
        return host.Trace.ToString();
    }

    /// <summary>
    /// 시험용: PMD86 · PPS 기록 — PMDWin 기준 프로그램 (tests/refharness/pmdwin_harness.cpp)과 같은 형식.
    /// 첫 줄 "use_p86 n pps n", 타이머 B 처리마다 "i", P86 호출 "p…", PPS 호출 "s…". files = 곡 곁 파일 찾기 (PPC · P86 고르기도 PMDWin처럼).
    /// </summary>
    public static string TraceP86(byte[] data, Func<string, byte[]> files, double seconds)
    {
        var host = new OpnaHost(new VgmWriter());
        var sb = new System.Text.StringBuilder();
        var drv = new PmdDriver(host, new Ppz8Recorder(null, new Ppz8Data()));
        var p86rec = new P86Recorder(null) { Trace = sb };
        drv.AttachP86(p86rec);
        drv.AttachPps(new PpsRecorder(null) { Trace = sb });
        if (!drv.Load(data)) return "load failed\n";
        host.Interrupt = drv.Interrupt;
        drv.Init();
        LoadPcm(drv, new P86Data(), files, out _, out _);
        LoadPps(drv, new PpsData(), files);
        drv.TickTrace = sb;
        string body0 = sb.ToString(); sb.Clear();
        long total = 0, limit = (long)(seconds * OpnaHost.SRate);
        while (drv.Playing && drv.WorkLoopCnt < 2 && total < limit) { host.Advance(512); total += 512; }
        return "use_p86 " + (drv.UseP86 ? 1 : 0) + " pps " + (drv.UsePps ? 1 : 0) + "\n" + body0 + sb.ToString();
    }
}

/// <summary>PC-98 드라이버 곡 곁 파일 찾기 (같은 폴더, 대소문자 무시).</summary>
public static class PcFiles
{
    public static Func<string, byte[]> Finder(string songPath)
    {
        string dir = Path.GetDirectoryName(Path.GetFullPath(songPath)) ?? "";
        string[] all = null;
        return file =>
        {
            try
            {
                all ??= Directory.Exists(dir) ? Directory.GetFiles(dir) : new string[0];
                foreach (var f in all) if (string.Equals(Path.GetFileName(f), file, StringComparison.OrdinalIgnoreCase)) return File.ReadAllBytes(f);
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
            return null;
        };
    }
}
