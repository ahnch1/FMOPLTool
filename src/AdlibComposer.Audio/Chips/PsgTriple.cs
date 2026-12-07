using System;

namespace AdlibComposer.Audio.Chips;

/// <summary>
/// AY-3-8910 여러 개 (PC-98 AMD-98 = 3개, v2.5.26~): <see cref="ISoundChip.Write"/>의 port = 칩 번호, 채널 = 칩마다 A · B · C.
/// </summary>
public sealed class PsgTriple : ISoundChip
{
    private readonly PsgEmulator[] psg;

    public PsgTriple(int count, double clock, int rate = 44100)
    {
        psg = new PsgEmulator[Math.Max(1, count)];
        for (int i = 0; i < psg.Length; i++) psg[i] = new PsgEmulator(clock, rate, false);
        NativeRate = rate;
    }

    public string Name { get { return "AY-3-8910 × " + psg.Length; } }
    public int NativeRate { get; }
    public int ChannelCount { get { return psg.Length * 3; } }
    public string ChannelLabel(int ch) { return (ch / 3 + 1) + ((char)('A' + ch % 3)).ToString(); }
    public void Reset() { foreach (var p in psg) p.Reset(); }
    public void Write(int port, int reg, int value) { if (port >= 0 && port < psg.Length) psg[port].Write(reg, value); }

    public void Generate(out int left, out int right)
    {
        int s = 0;
        foreach (var p in psg) s += p.Generate();
        left = right = s / 2;
    }

    public void SetMute(int ch, bool mute) { if (ch >= 0 && ch < ChannelCount) psg[ch / 3].SetMute(ch % 3, mute); }
    public void SetPitch(int ch, double ratio) { if (ch >= 0 && ch < ChannelCount) psg[ch / 3].SetPitch(ch % 3, ratio); }
    public double ChannelFrequency(int ch) { return ch >= 0 && ch < ChannelCount ? psg[ch / 3].ChannelFrequency(ch % 3) : 0; }
    public float ChannelLevel(int ch) { return ch >= 0 && ch < ChannelCount ? psg[ch / 3].ChannelLevel(ch % 3) : 0; }
    public bool ChannelActive(int ch) { return ch >= 0 && ch < ChannelCount && psg[ch / 3].ChannelActive(ch % 3); }
}
