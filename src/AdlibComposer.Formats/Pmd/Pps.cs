// PMDWin (C60) — pmdmini (pmdxmms, AGAWA Koji · BouKiCHi) 판, GPL 2.0 (_incoming/pmdmini-master/inherits/COPYING). PMD 원작 M.Kajihara.
using System;
using System.Text;

namespace AdlibComposer.Formats.Pmd;

/// <summary>
/// PPS (PPSDRV — SSG 드럼을 4bit PCM으로: 머리 = (위치 WORD · 길이 WORD · 음정 BYTE · 음량 BYTE) × 14, 뒤는 바이트마다 위 · 아래 4bit 표본).
/// PMDWin (pmdmini) ppsdrv.cpp Load를 옮김 — 4bit 펼치기 + 끝 160표본을 줄여 가는 고침 (원본의 위치 셈 (머리 × 2를 뺌)도 그대로).
/// </summary>
public sealed class PpsData
{
    public const int MaxPps = 14, HeaderSize = MaxPps * 6;
    public readonly int[] Address = new int[MaxPps], Length = new int[MaxPps], ToneOfs = new int[MaxPps], VolumeOfs = new int[MaxPps];
    public int[] Data = Array.Empty<int>();
    public string Name = "";
    public bool Loaded { get { return Data.Length > 0; } }

    public bool Load(byte[] file)
    {
        if (file == null || file.Length <= HeaderSize) return false;
        for (int i = 0; i < MaxPps; i++)
        {
            int o = i * 6;
            Address[i] = file[o] | file[o + 1] << 8;
            Length[i] = file[o + 2] | file[o + 3] << 8;
            ToneOfs[i] = file[o + 4];
            VolumeOfs[i] = file[o + 5];
        }
        int size = file.Length - HeaderSize;
        Data = new int[size * 2];
        for (int i = 0; i < size; i++) { Data[i * 2] = file[HeaderSize + i] / 16; Data[i * 2 + 1] = file[HeaderSize + i] & 0x0f; }
        for (int i = 0; i < MaxPps; i++)
        {
            uint end = unchecked((uint)(Address[i] - HeaderSize * 2 + Length[i] * 2));
            uint start = unchecked(end - 160);
            uint first = unchecked((uint)(Address[i] - HeaderSize * 2));
            if (start < first) start = first;
            for (uint j = start; j < end; j++)
            {
                if (j >= (uint)Data.Length) break;   // 원본은 범위 밖도 씀
                int v = (int)(Data[j] - (j - start) * 16 / (end - start));
                Data[j] = v < 0 ? 0 : v;
            }
        }
        return true;
    }
}

/// <summary>PPSDRV 호출 (PMDWin ppsdrv.h).</summary>
public interface IPps
{
    void Stop();
    void Play(int num, int shift, int volshift);
}

/// <summary>PPS 호출 → VGM 안 명령 DAh (P86과 같은 명령, 함수 번호 16~) · 시험용 "s…" 줄 (기준 프로그램 pmdwin_log.h와 같음).</summary>
public sealed class PpsRecorder : IPps
{
    public const int FnStop = 16, FnPlayArgs = 17, FnPlay = 18;
    private readonly VgmWriter w;
    public StringBuilder Trace;
    public long CallCount { get; private set; }

    public PpsRecorder(VgmWriter w) { this.w = w; }

    private void Cmd(int fn, int val) { CallCount++; w?.Write(new byte[] { (byte)P86Recorder.Command, (byte)fn, (byte)val, (byte)(val >> 8) }); }

    public void Stop() { Trace?.Append("ss\n"); Cmd(FnStop, 0); }

    public void Play(int num, int shift, int volshift)
    {
        Trace?.Append("sp ").Append(num.ToString("x")).Append(' ').Append((shift & 0xff).ToString("x")).Append(' ').Append((volshift & 0xff).ToString("x")).Append('\n');
        Cmd(FnPlayArgs, (num & 0xff) | (volshift & 0xff) << 8);
        Cmd(FnPlay, shift);   // 음정 (부호 있는 16bit) — 이 명령에서 Play
    }
}
