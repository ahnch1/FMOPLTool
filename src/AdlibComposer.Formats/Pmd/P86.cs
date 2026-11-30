// PMDWin (C60) — pmdmini (pmdxmms, AGAWA Koji · BouKiCHi) 판, GPL 2.0 (_incoming/pmdmini-master/inherits/COPYING). PMD 원작 M.Kajihara.
using System;
using System.Text;

namespace AdlibComposer.Formats.Pmd;

/// <summary>
/// P86 (PMD86의 86 PCM 음색 묶음: 머리 0x610 = "PCM86 DATA" 12 + 판 1 + 전체 크기 3 + (시작 3 · 크기 3) × 256, 뒤는 8bit 부호 있는 PCM).
/// PMDWin (pmdmini) p86drv.cpp Load를 옮김 — 시작 = 파일 안 위치 − 0x610.
/// </summary>
public sealed class P86Data
{
    public const int HeaderSize = 0x610, MaxVoices = 256;
    public readonly int[] Start = new int[MaxVoices], Size = new int[MaxVoices];
    public byte[] Pcm = Array.Empty<byte>();
    public string Name = "";
    public bool Loaded { get { return Pcm.Length > 0; } }

    public bool Load(byte[] file)
    {
        if (file == null || file.Length <= HeaderSize) return false;
        for (int i = 0; i < MaxVoices; i++)
        {
            int o = 0x10 + i * 6;
            Start[i] = file[o] | file[o + 1] << 8 | file[o + 2] << 16;
            Start[i] -= HeaderSize;
            Size[i] = file[o + 3] | file[o + 4] << 8 | file[o + 5] << 16;
        }
        Pcm = new byte[file.Length - HeaderSize];
        Array.Copy(file, HeaderSize, Pcm, 0, Pcm.Length);
        return true;
    }
}

/// <summary>P86DRV 호출 (PMDWin p86drv.h의 공개 함수).</summary>
public interface IP86
{
    void Stop();
    void Play();
    void Keyoff();
    void SetVol(int vol);
    void SetOntei(int srcrate, uint ontei);
    void SetPan(int flag, int data);
    void SetNeiro(int num);
    void SetLoop(int loopStart, int loopEnd, int releaseStart, bool adpcm);
}

/// <summary>
/// P86 호출 → 이 프로그램 안 VGM 명령 DAh ff ll hh (ff = 함수, ll hh = 값 16bit) · 시험용 글 기록 (기준 프로그램 pmdwin_log.h와 같은 "p…" 줄).
/// </summary>
public sealed class P86Recorder : IP86
{
    public const int Command = 0xDA;
    public const int FnStop = 0, FnPlay = 1, FnKeyoff = 2, FnVol = 3, FnOnteiLo = 4, FnOnteiHi = 5, FnPan = 6, FnNeiro = 7,
        FnLoopStart = 8, FnLoopEnd = 9, FnRelease = 10, FnReleaseAdpcm = 11;

    private readonly VgmWriter w;
    public StringBuilder Trace;
    public long CallCount { get; private set; }

    public P86Recorder(VgmWriter w) { this.w = w; }

    private void Cmd(int fn, int val)
    {
        CallCount++;
        w?.Write(new byte[] { (byte)Command, (byte)fn, (byte)val, (byte)(val >> 8) });
    }

    private void T(string s) { Trace?.Append(s).Append('\n'); }

    public void Stop() { T("ps"); Cmd(FnStop, 0); }
    public void Play() { T("pk"); Cmd(FnPlay, 0); }
    public void Keyoff() { T("pf"); Cmd(FnKeyoff, 0); }
    public void SetVol(int vol) { T("pv " + vol.ToString("x")); Cmd(FnVol, vol); }

    public void SetOntei(int srcrate, uint ontei)
    {
        T("po " + srcrate.ToString("x") + " " + ontei.ToString("x"));
        // 원본: 범위 밖이면 무시 (false)
        if (srcrate < 0 || srcrate > 7 || ontei > 0x1fffff) return;
        Cmd(FnOnteiLo, (int)(ontei & 0xffff));
        Cmd(FnOnteiHi, (int)(ontei >> 16) | srcrate << 8);
    }

    public void SetPan(int flag, int data) { T("pp " + flag.ToString("x") + " " + data.ToString("x")); Cmd(FnPan, (flag & 0xff) | (data & 0xff) << 8); }
    public void SetNeiro(int num) { T("pn " + num.ToString("x")); Cmd(FnNeiro, num); }

    public void SetLoop(int loopStart, int loopEnd, int releaseStart, bool adpcm)
    {
        T("pl " + (loopStart & 0xffff).ToString("x") + " " + (loopEnd & 0xffff).ToString("x") + " " + (releaseStart & 0xffff).ToString("x") + " " + (adpcm ? "1" : "0"));
        Cmd(FnLoopStart, loopStart);
        Cmd(FnLoopEnd, loopEnd);
        Cmd(adpcm ? FnReleaseAdpcm : FnRelease, releaseStart);   // 이 명령에서 SetLoop 실행
    }
}
