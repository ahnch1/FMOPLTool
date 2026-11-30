// X68000 PCM8 (MDX의 ADPCM 8채널 소프트웨어 섞기): mdxplay pcm8.c (Daisuke Nagano, GPL 2.0 — modizer libs/mdxplay)를 옮김.
using System;
using AdlibComposer.Formats;

namespace AdlibComposer.Audio;

/// <summary>
/// PCM8 채널 8개 (MDX 트랙 9~16). VGM 안 명령 DFh op lo hi (이 프로그램 안에서만): op = 종류 &lt;&lt; 3 | 채널 (<see cref="Op"/>).
/// 원본 섞기 그대로: 채널마다 풀어 둔 표본을 가장 가까운 표본으로 늘이고 (위상 f: 출력 표본마다 + 속도, 0 이상이면 − 44,100씩 다음 표본),
/// 읽을 때 음량 (÷128)을 곱하고, 다 읽으면 마지막 표본에 머물다가 원본 버퍼 (1ms = 44표본) 끝에서 멈춘다.
/// 출력 = 합 ÷ 2 × 주 음량 ÷ 128, 팬은 모든 채널이 하나 (원본 master_pan). 44,100Hz로만.
/// </summary>
public sealed class Pcm8Chip : ISoundChip
{
    public const int Channels = 8, Rate = 44100, Block = 44, MaxVolume = 128;
    /// <summary>
    /// 원본 출력 = PCM8 + MAME YM2151 × 750/1024. 이 프로그램 YM2151은 같은 쓰기에 그 값의 0.978~1.044배 (실제 곡 6개 RMS 비) → 1로 둠
    /// (재생기가 이 칩에 곱해 FM : PCM 균형을 원본과 같게).
    /// </summary>
    public const double FmBalance = 1.0;

    public static class Op
    {
        public const int NoteOn = 0, NoteOff = 1, Volume = 2, Pan = 3, Freq = 4, Master = 5;
    }

    private static readonly int[] FreqList = { 3900, 5200, 7800, 10400, 15600 };

    private sealed class Work
    {
        public int[] data;      // null = ptr NULL
        public int ptr, end;
        public bool top;        // top_ptr != NULL (울리는 중 · 끝난 뒤에도 note_off 전까지 남음 = 원본 "이음")
        public int volume = MaxVolume, freq = 15600;
        public bool adpcm = true;
        public int fnum, snum;
        public bool noteEnd;
        public int level;
    }

    private readonly Work[] w = new Work[Channels];
    private readonly bool[] mute = new bool[Channels];
    private readonly MdxPdx pdx;
    private int masterVolume, masterPan, inBlock;

    public Pcm8Chip(MdxPdx pdx)
    {
        this.pdx = pdx;
        Reset();
    }

    public string Name { get { return "X68000 PCM8 (MDX)"; } }
    public int NativeRate { get { return Rate; } }
    public int ChannelCount { get { return Channels; } }
    public string ChannelLabel(int c) { return "P" + (c + 1); }
    public void Reset()
    {
        for (int i = 0; i < Channels; i++) w[i] = new Work();
        masterVolume = MaxVolume; masterPan = 3; inBlock = 0;
    }
    public void SetMute(int c, bool m) { if (c >= 0 && c < Channels) mute[c] = m; }
    public void SetPitch(int c, double ratio) { }
    public double ChannelFrequency(int c) { return 0; }
    public float ChannelLevel(int c) { return c >= 0 && c < Channels && w[c].data != null ? Math.Min(1f, w[c].level / 32768f) : 0f; }
    public bool ChannelActive(int c) { return c >= 0 && c < Channels && w[c].data != null && w[c].volume > 0; }

    public void Write(int port, int op, int value)
    {
        int kind = op >> 3, ch = op & 7;
        var c = w[ch];
        switch (kind)
        {
            case Op.NoteOn:
                {
                    if (c.top) return;   // 원본: 이음
                    int n = value & 0xffff;
                    int[] d = pdx == null || n >= pdx.Data.Length ? null : c.adpcm ? pdx.Data[n] : pdx.Orig[n];
                    c.data = d; c.ptr = 0; c.end = d?.Length ?? 0; c.top = d != null; c.noteEnd = false;
                    break;
                }
            case Op.NoteOff: c.data = null; c.top = false; c.noteEnd = false; break;
            case Op.Volume: if (value >= 0 && value <= MaxVolume) c.volume = value; break;
            case Op.Pan: masterPan = value; break;
            case Op.Freq:
                if (value >= FreqList.Length) { c.adpcm = false; c.freq = 15600; }
                else { c.freq = FreqList[value]; c.adpcm = true; }
                break;
            case Op.Master: if (value >= 0 && value <= MaxVolume) masterVolume = value; break;
        }
    }

    public void Generate(out int left, out int right)
    {
        int sum = 0;
        for (int i = 0; i < Channels; i++)
        {
            var c = w[i];
            if (c.data == null) continue;
            int f = c.fnum, s = c.snum;
            while (f >= 0)
            {
                s = c.data[c.ptr++] * c.volume / MaxVolume;
                if (c.ptr >= c.end) { c.ptr--; c.noteEnd = true; }
                f -= Rate;
            }
            if (!mute[i]) sum += s;
            c.level = Math.Abs(s);
            f += c.freq;
            c.fnum = f; c.snum = s;
        }
        if (++inBlock == Block)
        {
            inBlock = 0;
            for (int i = 0; i < Channels; i++)
            {
                var c = w[i];
                if (c.data != null && c.noteEnd) { c.data = null; c.fnum = 0; c.snum = 0; c.level = 0; }
                c.noteEnd = false;
            }
        }
        int v = sum / 2 * masterVolume / MaxVolume;
        left = masterPan == 2 ? 0 : v;
        right = masterPan == 1 ? 0 : v;
    }
}
