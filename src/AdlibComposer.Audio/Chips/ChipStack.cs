using System;

namespace AdlibComposer.Audio.Chips;

/// <summary>
/// 칩 둘을 한 칩처럼 (v2.5.26~, PC-98 Sound Orchestra = OPN + YM3812): 속도 = 첫 칩, 둘째 칩은 제 속도로 돌려 선형 보간으로 맞춘다.
/// <see cref="Write"/>의 port: 0 · 1 = 첫 칩의 port, 2 · 3 = 둘째 칩의 port 0 · 1. 채널 = 첫 칩 채널 뒤에 둘째 칩 채널.
/// </summary>
public sealed class ChipStack : ISoundChip
{
    private readonly ISoundChip a, b;
    private readonly double step;
    private double pos = 1;
    private int prevL, prevR, curL, curR;
    private readonly double gainB;

    public ChipStack(ISoundChip first, ISoundChip second, double secondGain = 1.0)
    {
        a = first; b = second; gainB = secondGain;
        step = (double)b.NativeRate / a.NativeRate;
    }

    public string Name { get { return a.Name + " + " + b.Name; } }
    public int NativeRate { get { return a.NativeRate; } }
    public int ChannelCount { get { return a.ChannelCount + b.ChannelCount; } }
    public string ChannelLabel(int ch) { return ch < a.ChannelCount ? a.ChannelLabel(ch) : b.ChannelLabel(ch - a.ChannelCount); }
    public void Reset() { a.Reset(); b.Reset(); pos = 1; prevL = prevR = curL = curR = 0; }
    public void Write(int port, int reg, int value) { if (port < 2) a.Write(port, reg, value); else b.Write(port - 2, reg, value); }

    public void Generate(out int left, out int right)
    {
        a.Generate(out int l, out int r);
        pos += step;
        while (pos >= 1) { pos -= 1; prevL = curL; prevR = curR; b.Generate(out curL, out curR); }
        double f = pos / step;   // 지난 둘째 칩 샘플 사이 위치 (0 ~ 1)
        if (f > 1) f = 1;
        left = l + (int)((prevL + (curL - prevL) * f) * gainB);
        right = r + (int)((prevR + (curR - prevR) * f) * gainB);
    }

    public void SetMute(int ch, bool mute) { if (ch < a.ChannelCount) a.SetMute(ch, mute); else b.SetMute(ch - a.ChannelCount, mute); }
    public void SetPitch(int ch, double ratio) { if (ch < a.ChannelCount) a.SetPitch(ch, ratio); else b.SetPitch(ch - a.ChannelCount, ratio); }
    public double ChannelFrequency(int ch) { return ch < a.ChannelCount ? a.ChannelFrequency(ch) : b.ChannelFrequency(ch - a.ChannelCount); }
    public float ChannelLevel(int ch) { return ch < a.ChannelCount ? a.ChannelLevel(ch) : b.ChannelLevel(ch - a.ChannelCount); }
    public bool ChannelActive(int ch) { return ch < a.ChannelCount ? a.ChannelActive(ch) : b.ChannelActive(ch - a.ChannelCount); }
}
