using System;
using System.Text;

namespace AdlibComposer.Formats.Fmp;

// 98fmplayer ppz8.c 중 음색 읽기 (PVI · PZI → 16비트 표본)와 음색 표. 섞기는 AdlibComposer.Audio.Chips.Ppz8Chip.

public sealed class Ppz8Voice
{
    public uint start, len, loopstart, loopend;
    public ushort origfreq;
}

public sealed class Ppz8Bank
{
    public short[] data;
    public uint buflen;
    public readonly Ppz8Voice[] voice = new Ppz8Voice[128];
    public Ppz8Bank() { for (int i = 0; i < 128; i++) voice[i] = new Ppz8Voice(); }
}

/// <summary>PPZ8 (PC-98 소프트웨어 PCM 8채널) 음색 묶음 둘 (원본 struct ppz8의 buf[2]).</summary>
public sealed class Ppz8Data
{
    public readonly Ppz8Bank[] Buf = { new Ppz8Bank(), new Ppz8Bank() };
    /// <summary>읽은 묶음 이름 (표시용).</summary>
    public readonly string[] Names = { "", "" };

    public bool Loaded { get { return Buf[0].data != null || Buf[1].data != null; } }

    private static ushort R16(byte[] b, int i) { return (ushort)(b[i] | b[i + 1] << 8); }
    private static uint R32(byte[] b, int i) { return (uint)(b[i] | b[i + 1] << 8 | b[i + 2] << 16 | b[i + 3] << 24); }

    private static short CalcAcc(short acc, ushort adpcmd, int data)
    {
        data &= 0xf;
        int accD = ((data & 7) << 1) | 1;
        if ((data & 8) != 0) accD = -accD;
        int n = acc + (accD * adpcmd / 8);
        if (n < -32768) n = -32768;
        if (n > 32767) n = 32767;
        return (short)n;
    }

    private static readonly byte[] adpcm_table = { 57, 57, 57, 57, 77, 102, 128, 153 };

    private static ushort CalcAdpcmd(ushort adpcmd, int data)
    {
        uint n = (uint)adpcmd * adpcm_table[data & 7] / 64;
        if (n < 127) n = 127;
        if (n > 24576) n = 24576;
        return (ushort)n;
    }

    /// <summary>ppz8_pvi_load (PVI = OPNA ADPCM 음색 묶음을 PPZ8 표본으로 풂).</summary>
    public bool PviLoad(int bnum, byte[] pvi)
    {
        if (bnum >= 2) return false;
        if (pvi.Length < 0x210) return false;   // 원본은 검사 없이 머리말을 읽음
        var buf = Buf[bnum];
        var decode = new short[(pvi.Length - 0x210) * 2];
        ushort origfreq = (ushort)((0x49bau * 55467) >> 16);
        uint lastaddr = 0;
        for (int i = 0; i < 0x80; i++)
        {
            uint startaddr = (uint)R16(pvi, 0x10 + i * 4) << 6;
            uint endaddr = (uint)(R16(pvi, 0x10 + i * 4 + 2) + 1) << 6;
            if (startaddr != lastaddr) break;
            if (startaddr >= endaddr) break;
            var v = buf.voice[i];
            v.start = startaddr << 1;
            v.len = (endaddr - startaddr) << 1;
            v.loopstart = uint.MaxValue;
            v.loopend = uint.MaxValue;
            v.origfreq = origfreq;
            short acc = 0;
            ushort adpcmd = 127;
            for (uint a = startaddr; a < endaddr; a++)
            {
                if (pvi.Length <= 0x210 + (a >> 1)) return false;
                int data = pvi[0x210 + (a >> 1)];
                data = (a & 1) != 0 ? data & 0xf : data >> 4;
                acc = CalcAcc(acc, adpcmd, data);
                adpcmd = CalcAdpcmd(adpcmd, data);
                decode[a] = acc;
            }
            lastaddr = endaddr;
        }
        buf.data = decode;
        buf.buflen = (uint)((pvi.Length - 0x210) * 2);
        return true;
    }

    /// <summary>ppz8_pzi_load (PZI0 · PZI1 = 8비트 부호 없는 표본 묶음).</summary>
    public bool PziLoad(int bnum, byte[] pzi)
    {
        if (bnum >= 2) return false;
        if (pzi.Length < 0x20 + 18 * 128) return false;
        string id = Encoding.ASCII.GetString(pzi, 0, 4);
        if (id != "PZI0" && id != "PZI1") return false;
        var buf = Buf[bnum];
        for (int i = 0; i < 0x80; i++)
        {
            var v = buf.voice[i];
            int at = 0x20 + 18 * i;
            v.start = R32(pzi, at) * 2;
            v.len = R32(pzi, at + 4) * 2;
            v.loopstart = R32(pzi, at + 8);
            v.loopend = R32(pzi, at + 12);
            v.origfreq = R16(pzi, at + 16);
        }
        buf.buflen = (uint)(pzi.Length - (0x20 + 18 * 128));
        buf.data = new short[(pzi.Length - 0x920) * 2];
        for (uint i = 0; i < buf.buflen; i++) buf.data[i] = (short)((pzi[0x20 + 18 * 128 + i] - 0x80) << 8);
        return true;
    }

    public uint VoiceLength(int v)
    {
        v &= 0xff;
        return Buf[v >> 7].voice[v & 0x7f].len;
    }
}

/// <summary>
/// 드라이버의 PPZ8 호출을 VGM에 이 프로그램 안 명령 DDh oo ll hh로 적는다 (oo = 기능 &lt;&lt; 3 | 채널, hhll = 16비트 값).
/// 기능: 0 play(음색) · 1 stop · 2 음량 · 3 팬 · 4/5 주파수 아래/위 16비트 (5에서 적용) · 6/7 되풀이 시작 · 8/9 되풀이 끝 (9에서 적용) · 10 되풀이 음색 · 11 전체 음량.
/// 원본 함수 원형 (uint8_t 채널 · 음색 · 음량 · 팬)대로 잘라서 넘긴다. Trace가 있으면 기준 프로그램과 같은 "z…" 줄도 남긴다.
/// </summary>
public sealed class Ppz8Recorder : IPpz8
{
    public const int Command = 0xDD;
    public const int FnPlay = 0, FnStop = 1, FnVolume = 2, FnPan = 3, FnFreqLo = 4, FnFreqHi = 5, FnLoopStartLo = 6, FnLoopStartHi = 7, FnLoopEndLo = 8, FnLoopEndHi = 9, FnLoopVoice = 10, FnTotalVolume = 11;

    private readonly VgmWriter w;
    private readonly Ppz8Data data;
    public StringBuilder Trace;
    public long CallCount { get; private set; }

    public Ppz8Recorder(VgmWriter w, Ppz8Data data) { this.w = w; this.data = data ?? new Ppz8Data(); }

    private void Cmd(int fn, int ch, int val)
    {
        CallCount++;
        w?.Write(new byte[] { (byte)Command, (byte)(fn << 3 | (ch & 7)), (byte)val, (byte)(val >> 8) });
    }

    private void T(string s) { Trace?.Append(s).Append('\n'); }

    public void ChannelPlay(int ch, int bufnum)
    {
        ch &= 0xff; bufnum &= 0xff;
        T("zp " + ch.ToString("x") + " " + bufnum.ToString("x"));
        if (ch < 8) Cmd(FnPlay, ch, bufnum);
    }

    public void ChannelStop(int ch)
    {
        ch &= 0xff;
        T("zs " + ch.ToString("x"));
        if (ch < 8) Cmd(FnStop, ch, 0);
    }

    public void ChannelVolume(int ch, int vol)
    {
        ch &= 0xff; vol &= 0xff;
        T("zv " + ch.ToString("x") + " " + vol.ToString("x"));
        if (ch < 8) Cmd(FnVolume, ch, vol);
    }

    public void ChannelFreq(int ch, uint freq)
    {
        ch &= 0xff;
        T("zf " + ch.ToString("x") + " " + freq.ToString("x"));
        if (ch < 8) { Cmd(FnFreqLo, ch, (int)(freq & 0xffff)); Cmd(FnFreqHi, ch, (int)(freq >> 16)); }
    }

    public void ChannelLoopVoice(int ch, int voice)
    {
        ch &= 0xff; voice &= 0xff;
        T("zo " + ch.ToString("x") + " " + voice.ToString("x"));
        if (ch < 8) Cmd(FnLoopVoice, ch, voice);
    }

    public void ChannelLoopOffset(int ch, uint start, uint end)
    {
        ch &= 0xff;
        T("zl " + ch.ToString("x") + " " + start.ToString("x") + " " + end.ToString("x"));
        if (ch < 8)
        {
            Cmd(FnLoopStartLo, ch, (int)(start & 0xffff)); Cmd(FnLoopStartHi, ch, (int)(start >> 16));
            Cmd(FnLoopEndLo, ch, (int)(end & 0xffff)); Cmd(FnLoopEndHi, ch, (int)(end >> 16));
        }
    }

    public void ChannelPan(int ch, int pan)
    {
        ch &= 0xff; pan &= 0xff;
        T("zn " + ch.ToString("x") + " " + pan.ToString("x"));
        if (ch < 8) Cmd(FnPan, ch, pan);
    }

    public void TotalVolume(int vol)
    {
        vol &= 0xff;
        T("zt " + vol.ToString("x"));
        Cmd(FnTotalVolume, 0, vol);
    }

    public uint VoiceLength(int voice) { return data.VoiceLength(voice); }
}
