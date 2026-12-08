using System;
using AdlibComposer.Audio.Chips;

namespace AdlibComposer.Audio;

/// <summary>
/// VGM 재생기용 껍데기 (P3 p3-f, v2.5.49~): hoot 보드에서 쓰던 칩 엔진을 <see cref="ISoundChip"/>으로 — 칩 표본율에서 44.1kHz로 선형 보간.
/// VGM 명령 · 블록 번호는 VGM 1.71 명세 (libvgm vgmplayer_cmdhandler 표와 같음).
/// </summary>
public abstract class VgmPcmChip : ISoundChip
{
    public const int Rate = 44100;
    private readonly double inc;
    private double phase = 1;
    private int pl, pr, cl, cr;

    protected VgmPcmChip(double chipRate) { inc = chipRate / Rate; }

    public abstract string Name { get; }
    public int NativeRate { get { return Rate; } }
    public abstract int ChannelCount { get; }
    public virtual string ChannelLabel(int ch) { return "PCM" + (ch + 1); }
    public abstract void Reset();
    public abstract void Write(int port, int reg, int value);
    protected abstract void Step(out int left, out int right);

    public void Generate(out int left, out int right)
    {
        phase += inc;
        while (phase >= 1) { phase -= 1; pl = cl; pr = cr; Step(out cl, out cr); }
        left = (int)(pl + (cl - pl) * phase);
        right = (int)(pr + (cr - pr) * phase);
    }

    public abstract void SetMute(int ch, bool mute);
    public void SetPitch(int ch, double ratio) { }
    public abstract double ChannelFrequency(int ch);
    public abstract float ChannelLevel(int ch);
    public abstract bool ChannelActive(int ch);

    /// <summary>ROM 블록 (VGM 67h: 전체 크기 · 시작 · 바이트)을 배열에 넣음 — 배열은 전체 크기까지 늘림.</summary>
    protected static byte[] Load(byte[] rom, int total, byte[] data, int start)
    {
        int need = Math.Max(Math.Max(total, start + data.Length), rom.Length);
        if (need > rom.Length) Array.Resize(ref rom, need);
        Array.Copy(data, 0, rom, start, Math.Min(data.Length, rom.Length - start));
        return rom;
    }
}

/// <summary>YMF278B (OPL4) — VGM 60h 클럭, 명령 D0h pp aa dd (pp 0 · 1 = FM 뱅크, 2 = PCM), ROM 블록 84h · RAM 블록 87h (RAM은 ROM 뒤, 헤더 02h 메모리 방식대로 이어 붙임).</summary>
public sealed class VgmYmf278b : VgmPcmChip
{
    public readonly Ymf278b Chip;
    private byte[] mem = new byte[0x400000];
    private int romSize = 0x200000;
    private double fmPhase = 1;
    private int fpl, fpr, fcl, fcr;
    private readonly double fmInc;

    public VgmYmf278b(double clock) : base(clock / 768.0)
    {
        Chip = new Ymf278b(clock);
        Chip.Pcm.ReadByte = a => mem[a & 0x3FFFFF];
        Chip.Pcm.WriteByte = (a, v) => { a &= 0x3FFFFF; if (a >= romSize) mem[a] = v; };
        fmInc = Chip.FmRate / Chip.PcmRate;
        Chip.Write(2, 0x05); Chip.Write(3, 0x03);   // NEW · NEW2 (VGM은 보통 처음에 씀)
    }

    public override string Name { get { return "YMF278B (OPL4)"; } }
    public override int ChannelCount { get { return Ymf278bPcm.Channels; } }
    public override void Reset() { }
    public void LoadRom(int total, byte[] data, int start) { if (total > 0) romSize = Math.Min(total, 0x400000); mem = Load(mem, 0x400000, data, start); }
    public void LoadRam(byte[] data, int start) { mem = Load(mem, 0x400000, data, Math.Min(0x3FFFFF, romSize + start)); }

    public override void Write(int port, int reg, int value)
    {
        int p = (port & 3) * 2;
        if (p > 4) return;
        Chip.Write(p, reg);
        Chip.Write(p + 1, value);
    }

    protected override void Step(out int left, out int right)
    {
        fmPhase += fmInc;
        while (fmPhase >= 1) { fmPhase -= 1; fpl = fcl; fpr = fcr; Chip.StepFm(out fcl, out fcr); }
        double fl = fpl + (fcl - fpl) * fmPhase, fr = fpr + (fcr - fpr) * fmPhase;
        Chip.Mix(fl, fr, out double l, out double r);
        left = SoundChips.Clip(l * 0.5); right = SoundChips.Clip(r * 0.5);
    }

    public override void SetMute(int ch, bool mute) { if (ch >= 0 && ch < Ymf278bPcm.Channels) Chip.Pcm.Muted[ch] = mute; }
    public override double ChannelFrequency(int ch) { return Chip.Pcm.SlotFrequency(ch); }
    public override float ChannelLevel(int ch) { return Chip.Pcm.SlotLevel(ch); }
    public override bool ChannelActive(int ch) { return Chip.Pcm.SlotActive(ch); }
}

/// <summary>YMZ280B — VGM 68h 클럭, 명령 5Dh aa dd, ROM 블록 86h.</summary>
public sealed class VgmYmz280b : VgmPcmChip
{
    public readonly Ymz280b Chip;
    public VgmYmz280b(double clock) : base(clock / 192.0) { Chip = new Ymz280b(clock); }
    public override string Name { get { return "YMZ280B"; } }
    public override int ChannelCount { get { return 8; } }
    public override void Reset() { Chip.Reset(); }
    public void LoadRom(int total, byte[] data, int start) { Chip.Rom = Load(Chip.Rom, total, data, start); }
    public override void Write(int port, int reg, int value) { Chip.Write(0, reg); Chip.Write(1, value); }
    protected override void Step(out int left, out int right) { Chip.Step(out left, out right); }
    public override void SetMute(int ch, bool mute) { if (ch >= 0 && ch < 8) Chip.Muted[ch] = mute; }
    public override double ChannelFrequency(int ch) { return Chip.SlotFrequency(ch); }
    public override float ChannelLevel(int ch) { return Chip.SlotLevel(ch) / 255f; }
    public override bool ChannelActive(int ch) { return Chip.SlotActive(ch); }
}

/// <summary>MultiPCM (YMW258-F) — VGM 88h 클럭, 명령 B5h aa dd (aa = 칩 포트 0 · 1 · 2), C3h 뱅크 (세가 Model 1 1MB · Multi 32 512KB), ROM 블록 89h.</summary>
public sealed class VgmMultiPcm : VgmPcmChip
{
    public readonly MultiPcm Chip;
    private byte[] rom = Array.Empty<byte>();
    private bool segaBanking;
    private int bank0, bank1;

    public VgmMultiPcm(double clock) : base(clock / 224.0)
    {
        Chip = new MultiPcm(clock);
        Chip.ReadByte = a =>
        {
            // 세가 뱅크: 100000h 위 = 뱅크 (80000h 비트로 낮은 · 높은 뱅크)
            if (segaBanking && (a & 0x100000) != 0) a = (a & 0x07FFFF) | ((a & 0x080000) != 0 ? bank1 : bank0);
            return rom.Length == 0 ? 0 : rom[a % rom.Length];
        };
    }

    public override string Name { get { return "MultiPCM"; } }
    public override int ChannelCount { get { return 28; } }
    public override void Reset() { Chip.Reset(); }
    public void LoadRom(int total, byte[] data, int start) { rom = Load(rom, total, data, start); }

    public override void Write(int port, int reg, int value)
    {
        if (port == 1)
        {
            // C3h cc ll hh (여기엔 reg = cc, value = ll): cc bit1 = 낮은 뱅크 · bit0 = 높은 뱅크, 둘 다 + ll bit3 꺼짐 = 1MB 뱅크 (Model 1), 아니면 512KB
            int mask = reg & 3;
            segaBanking = true;
            if (mask == 3 && (value & 0x08) == 0) { bank0 = (value / 0x10) << 20; bank1 = bank0 | 0x080000; }
            else { if ((mask & 2) != 0) bank0 = (value / 0x08) << 19; if ((mask & 1) != 0) bank1 = (value / 0x08) << 19; }
            return;
        }
        Chip.Write(reg & 0x7F, value);
    }

    protected override void Step(out int left, out int right) { Chip.Step(out left, out right); }
    public override void SetMute(int ch, bool mute) { if (ch >= 0 && ch < 28) Chip.Muted[ch] = mute; }
    public override double ChannelFrequency(int ch) { return Chip.SlotFrequency(ch); }
    public override float ChannelLevel(int ch) { return Chip.SlotLevel(ch); }
    public override bool ChannelActive(int ch) { return Chip.SlotActive(ch); }
}

/// <summary>세타 X1-010 — VGM D8h 클럭, 명령 C8h mm ll dd (오프셋 16비트), ROM 블록 91h.</summary>
public sealed class VgmX1010 : VgmPcmChip
{
    public readonly X1010 Chip;
    private byte[] rom = Array.Empty<byte>();
    public VgmX1010(double clock) : base(clock / 512.0)
    {
        Chip = new X1010(clock);
        Chip.ReadByte = a => rom.Length == 0 ? 0 : rom[a % rom.Length];
    }
    public override string Name { get { return "X1-010"; } }
    public override int ChannelCount { get { return 16; } }
    public override void Reset() { }
    public void LoadRom(int total, byte[] data, int start) { rom = Load(rom, total, data, start); }
    public override void Write(int port, int reg, int value) { Chip.Write(reg & 0x1FFF, value); }
    protected override void Step(out int left, out int right) { Chip.Step(out left, out right); }
    public override void SetMute(int ch, bool mute) { if (ch >= 0 && ch < 16) Chip.Muted[ch] = mute; }
    public override double ChannelFrequency(int ch) { return Chip.SlotFrequency(ch); }
    public override float ChannelLevel(int ch) { return Chip.SlotLevel(ch) / 15f; }
    public override bool ChannelActive(int ch) { return Chip.SlotActive(ch); }
}
