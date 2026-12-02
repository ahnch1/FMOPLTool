using System;
using System.IO;
using System.Text;

namespace AdlibComposer.Formats.Eup;

/// <summary>
/// FM TOWNS EUP (Euphony: HEat · 타운스 OS 표준 곡)를 VGM으로: FM = YM2612 쓰기, PCM = 이 프로그램 안 명령 DEh (Audio EupPcmChip).
/// 음색은 곡 머리의 이름으로 같은 폴더의 .FMB (FM) · .PMB (PCM)를 찾는다 (대소문자 무시). 없으면 원본처럼 기본 FM 음색 · PCM 없음.
/// YM2612 클럭 = 44,100 × 144 (6,350,400Hz): 원본 eupmini는 MAME YM2612를 8MHz (55,555Hz)로 만들고 44,100Hz로 표본을 꺼내 쓰므로
/// 그 소리 (음높이 · 엔벨로프 빠르기)와 같게 하려면 칩 속도를 44,100Hz로 둔다.
/// </summary>
public static class EupFormat
{
    public static readonly string[] Extensions = { ".eup" };
    public const double MaxSeconds = 900;
    public const double Ym2612Clock = EupDriver.Rate * 144.0;

    public static VgmSong Load(string path)
    {
        byte[] data = File.ReadAllBytes(path);
        var h = new EupHeader(data);
        var files = Pmd.PcFiles.Finder(path);
        byte[] fmb = h.FmbName.Length > 0 ? files(h.FmbName + ".FMB") : null;
        byte[] pmb = h.PmbName.Length > 0 ? files(h.PmbName + ".PMB") : null;
        var v = Render(data, fmb, pmb, Path.GetFileNameWithoutExtension(path), out _);
        v.FilePath = path;
        return v;
    }

    /// <summary>곡 · 음색 → VGM. info = 음색 · 틱 · 쓰기 수.</summary>
    public static VgmSong Render(byte[] data, byte[] fmb, byte[] pmb, string name, out string info, double maxSeconds = MaxSeconds)
    {
        var fm = new EupFmBank();
        fm.Load(fmb);
        var pcm = pmb != null ? new EupPcmBank(pmb) : null;
        var w = new VgmWriter { System = "FM TOWNS", Notes = "EUP" };
        w.SetClock(VgmWriter.ClockYm2612, Ym2612Clock);
        var o = new VgmOut(w);
        var drv = new EupDriver(data, fm, pcm, o);
        if (pcm != null) pcm.Name = drv.Header.PmbName;
        long limit = (long)(maxSeconds * EupDriver.Rate);
        while (drv.Playing && o.Samples < limit) drv.NextTick();
        var h = drv.Header;
        w.Title = h.Title.Length > 0 ? h.Title : h.Title2.Length > 0 ? h.Title2 : name;
        var v = VgmFormat.Read(w.ToArray());
        v.TitleEn = w.Title;
        if (pcm != null && drv.PcmDevices > 0) v.EupPcm = pcm;
        v.SourceFormat = "EUP (FM TOWNS" + (h.FmbName.Length > 0 ? ", FMB " + h.FmbName + (fmb != null ? "" : " 없음") : "") + (h.PmbName.Length > 0 ? ", PMB " + h.PmbName + (pmb != null ? "" : " 없음") : "") + ")";
        if (drv.Playing) v.FadeSeconds = 5;   // 끝 표시 전에 잘림
        info = "fmb=" + h.FmbName + (fmb != null ? "" : "(missing)") + " pmb=" + h.PmbName + (pmb != null || h.PmbName.Length == 0 ? "" : "(missing)")
            + " ticks=" + drv.Ticks + " writes=" + o.Writes + " pcmops=" + o.PcmOps + " unsupported=" + drv.Unsupported + " sec=" + (o.Samples / (double)EupDriver.Rate).ToString("0.0");
        return v;
    }

    /// <summary>
    /// 시험용: 기준 프로그램 (tests/refharness/eup_harness.cpp)과 같은 기록 — YM2612 쓰기 "뱅크 레지스터 값" (16진) · 틱마다 "t 표본수".
    /// pcmOut이 있으면 PCM만 섞은 44,100Hz 스테레오 16bit (FM 없이)도 (원본 eup_pcm 버퍼와 같은 값).
    /// </summary>
    public static string Trace(byte[] data, byte[] fmb, byte[] pmb, double seconds, Stream pcmOut = null, Func<EupPcmBank, IEupPcmSink> pcmChip = null)
    {
        var fm = new EupFmBank();
        fm.Load(fmb);
        var pcm = pmb != null ? new EupPcmBank(pmb) : null;
        var t = new TraceOut(pcmOut != null && pcm != null ? pcmChip?.Invoke(pcm) : null, pcmOut);
        var drv = new EupDriver(data, fm, pcm, t);
        long limit = (long)(seconds * EupDriver.Rate);
        while (drv.Playing && t.Samples < limit) drv.NextTick();
        return t.Text.ToString();
    }

    /// <summary>시험용 PCM 칩 자리 (Formats는 Audio를 모르므로 시험이 EupPcmChip 감싸개를 넣는다). 칩이 없으면 PCM 출력은 0.</summary>
    public interface IEupPcmSink
    {
        void Write(int op, int value);
        void Generate(out int left, out int right);
    }

    private sealed class VgmOut : IEupOut
    {
        private readonly VgmWriter w;
        public long Samples, Writes, PcmOps;
        public VgmOut(VgmWriter w) { this.w = w; }

        public void Fm(int bank, int addr, int value)
        {
            bool b1 = bank != 0 && addr >= 0x30;
            w.Write(b1 ? (byte)0x53 : (byte)0x52, addr & 0xff, value & 0xff);
            Writes++;
        }

        public void Pcm(int op, int value) { w.Write(0xDE, (byte)op, (byte)value, (byte)(value >> 8)); PcmOps++; }

        public void Tick(int samples) { w.Wait(samples); Samples += samples; }
    }

    private sealed class TraceOut : IEupOut
    {
        public readonly StringBuilder Text = new StringBuilder();
        public readonly IEupPcmSink Chip;
        private readonly Stream pcmOut;
        public long Samples;

        public TraceOut(IEupPcmSink chip, Stream pcmOut) { Chip = chip; this.pcmOut = pcmOut; }

        public void Fm(int bank, int addr, int value)
        {
            int b = bank != 0 && addr >= 0x30 ? 1 : 0;
            Text.Append(b).Append(' ').Append((addr & 0xff).ToString("x")).Append(' ').Append((value & 0xff).ToString("x")).Append('\n');
        }

        public void Pcm(int op, int value) { Chip?.Write(op, value); }

        public void Tick(int samples)
        {
            Text.Append("t ").Append(samples).Append('\n');
            Samples += samples;
            if (pcmOut == null) return;
            var buf = new byte[samples * 4];
            for (int i = 0; i < samples; i++)
            {
                int l = 0, r = 0;
                Chip?.Generate(out l, out r);
                short sl = (short)(l > 32767 ? 32767 : l < -32768 ? -32768 : l);
                short sr = (short)(r > 32767 ? 32767 : r < -32768 ? -32768 : r);
                buf[i * 4] = (byte)sl; buf[i * 4 + 1] = (byte)(sl >> 8);
                buf[i * 4 + 2] = (byte)sr; buf[i * 4 + 3] = (byte)(sr >> 8);
            }
            pcmOut.Write(buf, 0, buf.Length);
        }
    }
}
