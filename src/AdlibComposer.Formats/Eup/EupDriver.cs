// EUP (FM TOWNS Euphony) 재생기: eupmini (Tomoaki Hayasaka, GPL 2.0 — modizer libeupmini, Juergen Wothke 판)의
// eupplayer.cpp (EUPPlayer · 명령) · eupplayer_townsEmulator.cpp (EUP_TownsEmulator · 채널) · TownsFmEmulator2.cpp (FM = YM2612 레지스터)를 옮김.
// PCM 장치(TownsPcmEmulator)는 소리를 만드는 쪽이라 여기서는 명령만 내고 (IEupOut.Pcm), 섞기는 Audio의 EupPcmChip이 한다.
using System;
using System.Collections.Generic;

namespace AdlibComposer.Formats.Eup;

/// <summary>EUP 재생기가 내보내는 것: YM2612 쓰기 · PCM 장치 명령 · 틱 (표본 수).</summary>
public interface IEupOut
{
    /// <summary>YM2612 쓰기 (원본 writeOPN2Reg: bank는 레지스터 0x30 이상일 때만 뜻이 있다).</summary>
    void Fm(int bank, int addr, int value);
    /// <summary>PCM 장치 명령: op = 종류 &lt;&lt; 3 | 장치 (0~7), value = 16비트 (<see cref="EupPcm"/>).</summary>
    void Pcm(int op, int value);
    /// <summary>틱 하나 끝: 이 틱의 표본 수 (44,100Hz).</summary>
    void Tick(int samples);
}

/// <summary>PCM 장치 명령 종류 (VGM 안 명령 DEh op lo hi, op = 종류 &lt;&lt; 3 | 장치).</summary>
public static class EupPcm
{
    /// <summary>음: value = 음 | 켜는 세기 &lt;&lt; 8 (게이트 · 끄는 세기는 먼저 <see cref="GateLow"/> · <see cref="GateHigh"/>).</summary>
    public const int Note = 0;
    /// <summary>게이트 아래 16비트.</summary>
    public const int GateLow = 1;
    /// <summary>게이트 위 8비트 | 끄는 세기 &lt;&lt; 8.</summary>
    public const int GateHigh = 2;
    /// <summary>컨트롤: value = 번호 | 값 &lt;&lt; 8.</summary>
    public const int Control = 3;
    /// <summary>프로그램: value = PCM 악기 번호, 0xFFFF = 없음 (원본: 32 이상이면 바꾸지 않음).</summary>
    public const int Program = 4;
    /// <summary>피치 벤드 (14비트).</summary>
    public const int Bend = 5;
    /// <summary>틱 시작 (장치 0): 게이트 · 엔벨로프 놓기 · 한 틱의 위상 걸음을 정한다. 뒤의 기다림이 그 틱의 표본.</summary>
    public const int Tick = 6;
    public const int NoProgram = 0xFFFF;
}

/// <summary>EUP 곡 머리 (2048바이트) + 명령 (6바이트 묶음, 2048 + 6부터).</summary>
public sealed class EupHeader
{
    public const int Size = 2048, DataStart = Size + 6;
    public string Title = "", Title2 = "", FmbName = "", PmbName = "";
    public int Tempo;
    public readonly int[] TrackChannel = new int[32];
    public readonly int[] FmChannel = new int[6];
    public readonly int[] PcmChannel = new int[8];

    public static bool Looks(byte[] d) { return d != null && d.Length > DataStart; }

    public EupHeader(byte[] d)
    {
        Title = EupDriver.Text(d, 0, 32);
        Title2 = EupDriver.Text(d, 0x20, 32);
        Tempo = d[Size + 5] + 30;
        for (int n = 0; n < 32; n++) TrackChannel[n] = d[0x394 + n];
        for (int n = 0; n < 6; n++) FmChannel[n] = d[0x6d4 + n];
        for (int n = 0; n < 8; n++) PcmChannel[n] = d[0x6da + n];
        FmbName = EupBanks.Name(d, 0x6e2, 8);
        PmbName = EupBanks.Name(d, 0x6ea, 8);
    }
}

/// <summary>
/// EUP 재생기 (원본 그대로): 틱 = 4분음표 1/96, 한 틱의 표본 수 = 44100 × (60,000,000 / (96 × 템포)) / 1,012,000 + 1.
/// 채널 16개마다 장치 목록 (FM 장치 = YM2612 채널 하나, PCM 장치 = 소프트웨어 PCM 하나), 음은 장치를 돌아가며.
/// </summary>
public sealed class EupDriver
{
    public const int Rate = 44100;
    private const int MaxChannels = 16, MaxDevices = 16;

    private static readonly int[] OperatorOffset = { 0, 8, 4, 12 };   // 레지스터 순서 ≠ 오퍼레이터 순서 (2 · 3 바뀜)
    private static readonly int[] ChnMap = { 0, 1, 2, 4, 5, 6 };
    private static readonly bool[,] IsOutputOperator =
    {
        { false, false, false, true }, { false, false, false, true }, { false, false, false, true }, { false, false, false, true },
        { false, true, false, true }, { false, true, true, true }, { false, true, true, true }, { true, true, true, true },
    };
    private static readonly int[] Fnum = { 0x026a, 0x028f, 0x02b6, 0x02df, 0x030b, 0x0339, 0x036a, 0x039e, 0x03d5, 0x0410, 0x044e, 0x048f };

    private readonly IEupOut o;
    private readonly byte[] d;
    private readonly EupFmBank fmBank;
    private readonly EupPcmBank pcmBank;
    private readonly int[] track2channel = new int[32];
    private readonly List<Device>[] channel = new List<Device>[MaxChannels];
    private readonly int[] lastNoted = new int[MaxChannels];
    private int cur, stepTime, tempo = -1, tickSamples = 1;
    private long tvUsec;
    private bool sysexInProgress;

    public bool Playing { get; private set; }
    public EupHeader Header { get; }
    public int Tempo { get { return tempo; } }
    public int PcmDevices { get; private set; }
    public long Ticks { get; private set; }
    /// <summary>지원하지 않는 명령 (원본도 건너뜀) 수.</summary>
    public int Unsupported { get; private set; }

    public EupDriver(byte[] data, EupFmBank fm, EupPcmBank pcm, IEupOut output)
    {
        if (!EupHeader.Looks(data)) throw new System.IO.InvalidDataException("EUP 곡이 아닙니다 (2054바이트보다 짧음).");
        d = data;
        o = output;
        fmBank = fm ?? new EupFmBank();
        pcmBank = pcm;
        Header = new EupHeader(data);
        for (int c = 0; c < MaxChannels; c++) channel[c] = new List<Device>();
        SetTempo(Header.Tempo);
        for (int n = 0; n < 32; n++) track2channel[n] = Header.TrackChannel[n];
        for (int n = 0; n < 6; n++) Add(Header.FmChannel[n], new FmDevice(this, n));
        for (int n = 0; n < 8; n++) if (Header.PcmChannel[n] < MaxChannels) Add(Header.PcmChannel[n], new PcmDevice(this, PcmDevices++));
        cur = EupHeader.DataStart;
        Playing = true;
        stepTime = 0;
    }

    private void Add(int ch, Device dev)
    {
        if (ch < 0 || ch >= MaxChannels) return;
        if (channel[ch].Count < MaxDevices) channel[ch].Add(dev);
    }

    // ---------------------------------------------------------------- 템포 · 틱

    private void SetTempo(int t)
    {
        tempo = t;
        if (t <= 0) return;
        int t0 = 96 * t;
        long sec = 60 / t0;
        tvUsec = 60L * 1000 * 1000 / t0 - sec * 1000 * 1000;
        tickSamples = (int)((long)Rate * tvUsec / (1000 * 1012)) + 1;
    }

    /// <summary>틱 하나: 명령 → 장치 틱 (FM 게이트 끝 = 키 오프) → PCM 틱 → 표본.</summary>
    public void NextTick()
    {
        if (Playing)
            for (; ; )
            {
                int cmd = At(cur);
                if (Command(cmd) != 0)
                {
                    if (sysexInProgress)
                    {
                        while (cur < d.Length && At(cur) < 0x80) cur += 6;   // END OF EXCLUSIVE를 안 쓰는 곡: 다음 명령까지 건너뜀
                        sysexInProgress = false;
                        if (cur >= d.Length) { Playing = false; break; }
                    }
                    else break;
                }
                if (cur >= d.Length) { Playing = false; break; }
            }
        for (int c = 0; c < MaxChannels; c++)
            foreach (var dev in channel[c]) dev.NextTick();
        if (PcmDevices > 0) o.Pcm(EupPcm.Tick << 3, 0);
        o.Tick(tickSamples);
        stepTime++;
        Ticks++;
    }

    private int At(int i) { return i >= 0 && i < d.Length ? d[i] : 0xFE; }

    /// <summary>명령 하나 (원본 EUPPlayer_cmd_*): 0 = 다음 명령, 1 = 이 틱 끝 (기다림 · 건너뛴 명령).</summary>
    private int Command(int cmd)
    {
        if (cmd < 0x80) return Invalid();
        switch (cmd & 0xF0)
        {
            case 0x80: return Invalid();
            case 0x90:
            {
                if (Wait()) return 1;
                if ((At(cur + 6) & 0xF0) != 0x80) return Invalid();
                int track = At(cur + 1), note = At(cur + 4), onVelo = At(cur + 5);
                int gate = At(cur + 7) + 0x10 * At(cur + 8) + 0x100 * At(cur + 9) + 0x1000 * At(cur + 10);
                int offVelo = At(cur + 11);
                if (offVelo == 0 || offVelo >= 0x80) offVelo = onVelo;
                int ch = Channel(track);
                if (ch >= 0) ChannelNote(ch, note, onVelo, offVelo, gate);
                cur += 12;
                return 0;
            }
            case 0xA0: return NotSupported();
            case 0xB0:
            {
                if (Wait()) return 1;
                int ch = Channel(At(cur + 1));
                if (ch >= 0) foreach (var dev in channel[ch]) dev.Control(At(cur + 4), At(cur + 5));
                cur += 6;
                return 0;
            }
            case 0xC0:
            {
                if (Wait()) return 1;
                int ch = Channel(At(cur + 1));
                int num = At(cur + 4);
                if (ch >= 0) foreach (var dev in channel[ch]) dev.Program(num);
                cur += 6;
                return 0;
            }
            case 0xD0: return NotSupported();
            case 0xE0:
            {
                if (Wait()) return 1;
                int ch = Channel(At(cur + 1));
                int value = At(cur + 4) | At(cur + 5) << 7;
                if (ch >= 0) foreach (var dev in channel[ch]) dev.Bend(value);
                cur += 6;
                return 0;
            }
        }
        switch (cmd)
        {
            case 0xF0: sysexInProgress = true; return NotSupported();
            case 0xF2:
                if (Wait()) return 1;
                stepTime = 0;   // 마디: 원본 OVERSTEP 2
                cur += 6;
                return 0;
            case 0xF7: case 0xFA: case 0xFB: case 0xFC: return NotSupported();
            case 0xF8:
                if (Wait()) return 1;
                SetTempo(30 + At(cur + 4) + (At(cur + 5) << 7));
                cur += 6;
                return 0;
            case 0xFD:
                if (Wait()) return 1;
                Playing = false;
                return NotSupported();
            case 0xFE:
                if (Wait()) return 1;
                Playing = false;
                return 1;
            case 0xFF:
                cur += 6;
                return 0;
        }
        return Invalid();
    }

    private bool Wait()
    {
        int t = At(cur + 2) + 0x80 * At(cur + 3);
        if (t >= 384) t = 383;
        return t > stepTime;
    }

    private int Invalid() { cur += 6; Unsupported++; return 1; }
    private int NotSupported() { cur += 6; Unsupported++; return 1; }

    /// <summary>트랙 → 채널 (범위 밖이면 -1: 원본 CHECK_CHANNEL_NUM).</summary>
    private int Channel(int track)
    {
        if (track < 0 || track >= 32) return -1;
        int ch = track2channel[track];
        return ch >= 0 && ch < MaxChannels ? ch : -1;
    }

    private void ChannelNote(int ch, int note, int onVelo, int offVelo, int gate)
    {
        var devs = channel[ch];
        int n = lastNoted[ch];
        if (n >= devs.Count || n + 1 >= devs.Count) n = 0;
        else n++;
        if (n < devs.Count) devs[n].Note(note, onVelo, offVelo, gate);
        lastNoted[ch] = n;
    }

    // ---------------------------------------------------------------- 장치

    private abstract class Device
    {
        public abstract void Note(int n, int onVelo, int offVelo, int gate);
        public abstract void Control(int control, int value);
        public abstract void Program(int num);
        public abstract void Bend(int value);
        public abstract void NextTick();
    }

    /// <summary>TownsFmEmulator2: YM2612 채널 하나에 레지스터를 쓴다 (같은 칩 채널을 여러 EUP 채널이 나눠 씀 — 원본 그대로).</summary>
    private sealed class FmDevice : Device
    {
        private readonly EupDriver p;
        private readonly int chn, bank;
        private readonly int[] specTl = { 127, 127, 127, 127 };
        private byte[] ins;
        private int velocity, chnVolume = 100, expression = 127, gateTime, offVelocity, note = 40, pitchBend = 0x2000, algorithm = 7, pan = 0xc0, modulate;
        private bool sustain;

        public FmDevice(EupDriver p, int chn) { this.p = p; this.chn = chn; bank = chn / 3; }

        private void W(int b, int addr, int value) { p.o.Fm(b, addr, value & 0xff); }

        private int Attenuation() { return velocity * velocity * chnVolume / (127 * 127); }

        private void UpdateAttenuation(int op)
        {
            int used = IsOutputOperator[algorithm, op] ? Attenuation() : 127;
            long tl = ((long)specTl[op] << 31) + ((long)(127 - used) << 29);
            W(bank, 0x40 + OperatorOffset[op] + chn % 3, (int)(tl >> 31));
        }

        private void SetVelocity(int v)
        {
            velocity = v;
            for (int op = 0; op < 4; op++) UpdateAttenuation(op);
        }

        private void SetOperator(int op, int col)
        {
            int off = OperatorOffset[op] + chn % 3;
            W(bank, 0x30 + off, ins[col + 8]);
            specTl[op] = ins[col + 12] & 127;
            UpdateAttenuation(op);
            W(bank, 0x50 + off, ins[col + 16] & 0xdf);
            W(bank, 0x60 + off, modulate != 0 ? (0x80 | (ins[col + 20] & 31)) : (ins[col + 20] & 31));
            W(bank, 0x70 + off, ins[col + 24] & 31);
            W(bank, 0x80 + off, sustain ? (ins[col + 28] & 0xf0) : ins[col + 28]);
        }

        private void SetChipRegisters()
        {
            int amsPms = 0;
            if (modulate != 0) { amsPms |= (modulate >> 4) << 3; amsPms |= modulate >> 5; }
            W(0, 0x22, 0x08);
            W(bank, 0xb4 + chn % 3, pan | amsPms);
            algorithm = ins[32] & 7;
            W(bank, 0xb0 + chn % 3, ins[32]);
            SetOperator(0, 0);
            SetOperator(1, 2);
            SetOperator(2, 1);
            SetOperator(3, 3);
        }

        private void Frequency()
        {
            int n = note - 8;
            int block = n / 12;
            int idx = n % 12;
            if (idx < 0) idx += 12;   // 원본은 음 8 아래에서 표 밖을 읽는다 (정의되지 않음) — 여기서는 감아 쓴다
            double bend = ((double)pitchBend - 0x2000) / 0x2000;
            bend = Math.Pow(1.059327523542, 2 * bend);
            int freq = (int)(Fnum[idx] * bend);
            W(bank, 0xa4 + chn % 3, ((freq >> 8) & 7) | (block << 3));
            W(bank, 0xa0 + chn % 3, freq & 0xff);
        }

        public override void Note(int n, int onVelo, int offVelo, int gate)
        {
            if (ins == null) return;
            SetVelocity(onVelo);
            offVelocity = offVelo;
            gateTime = gate;
            note = n;
            Frequency();
            SetChipRegisters();
            W(0, 0x28, 0xf0 | ChnMap[chn]);
        }

        public override void Control(int control, int value)
        {
            switch (control)
            {
                case 1: modulate = value; break;
                case 7: chnVolume = value; SetVelocity(velocity); break;
                case 10: pan = value < 0x20 ? 0x80 : value < 0x60 ? 0xc0 : 0x40; break;
                case 11: expression = value; SetVelocity(velocity); break;
                case 64: sustain = value > 63; break;
            }
        }

        public override void Program(int num) { ins = p.fmBank[num]; }

        public override void Bend(int value) { pitchBend = value; Frequency(); }

        public override void NextTick()
        {
            if (gateTime > 0 && --gateTime <= 0)
            {
                SetVelocity(offVelocity);
                W(0, 0x28, 0x00 | ChnMap[chn]);
            }
        }
    }

    /// <summary>TownsPcmEmulator의 명령 쪽: 소리 만들기는 EupPcmChip (같은 장치 번호).</summary>
    private sealed class PcmDevice : Device
    {
        private readonly EupDriver p;
        private readonly int dev;

        public PcmDevice(EupDriver p, int dev) { this.p = p; this.dev = dev; }

        private void Op(int kind, int value) { p.o.Pcm(kind << 3 | dev, value & 0xffff); }

        public override void Note(int n, int onVelo, int offVelo, int gate)
        {
            Op(EupPcm.GateLow, gate & 0xffff);
            Op(EupPcm.GateHigh, ((gate >> 16) & 0xff) | (offVelo & 0xff) << 8);
            Op(EupPcm.Note, (n & 0xff) | (onVelo & 0xff) << 8);
        }

        public override void Control(int control, int value) { Op(EupPcm.Control, (control & 0xff) | (value & 0xff) << 8); }

        public override void Program(int num)
        {
            // 원본: 32 이상이면 악기 없음 → PCM 장치는 바꾸지 않는다
            if (p.pcmBank != null && num >= 0 && num < EupPcmBank.Instruments) Op(EupPcm.Program, num);
        }

        public override void Bend(int value) { Op(EupPcm.Bend, value); }

        public override void NextTick() { }   // PCM 틱은 NextTick 끝에서 한 번 (모든 장치)
    }

    // ---------------------------------------------------------------- 글

    internal static string Text(byte[] d, int p, int n)
    {
        int len = 0;
        while (len < n && p + len < d.Length && d[p + len] != 0) len++;
        if (len == 0) return "";
        var b = new byte[len];
        Array.Copy(d, p, b, 0, len);
        return KoreanText.ShiftJis.GetString(b).Trim();
    }
}
