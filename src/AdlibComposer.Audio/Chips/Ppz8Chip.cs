using System;
using AdlibComposer.Formats.Fmp;

namespace AdlibComposer.Audio.Chips;

/// <summary>
/// PPZ8 (PC-98 소프트웨어 PCM 8채널 — FMP · PMD가 씀). 98fmplayer ppz8.c의 채널 · 섞기를 옮김 (7탭 sinc 보간, 섞기 음량 0xA000).
/// 원본은 OPNA 출력 (55,467Hz)에 더하지만 여기서는 재생 속도 (보통 44,100Hz)에서 따로 낸다 — 걸음 계산이 속도를 쓰므로 음높이는 같다.
/// VGM에 없는 칩 — 이 프로그램 안 명령 DDh oo ll hh (<see cref="Ppz8Recorder"/>).
/// </summary>
public sealed class Ppz8Chip : ISoundChip
{
    private const ulong None = ulong.MaxValue;
    private const uint None32 = uint.MaxValue;
    private const int MixVolume = 0xa000;

    private sealed class Ch
    {
        public ulong ptr, loopstartptr, loopendptr, endptr;
        public uint freq, loopstartoff, loopendoff;
        public byte vol, pan, voice;
        public bool playing, looped;
        public uint freqLatch, lsLatch, leLatch, lsLatched;
        public double pitch = 1;
        public int level;
        public void Init()
        {
            ptr = None; loopstartptr = None; loopendptr = None; endptr = 0;
            freq = 0; loopstartoff = None32; loopendoff = None32;
            vol = 8; pan = 5; voice = 0; looped = false; playing = false;
            freqLatch = lsLatch = leLatch = lsLatched = 0; level = 0;
        }
    }

    private static readonly byte[,] panVol = { { 0, 0 }, { 4, 0 }, { 4, 1 }, { 4, 2 }, { 4, 3 }, { 4, 4 }, { 3, 4 }, { 2, 4 }, { 1, 4 }, { 0, 4 } };

    private readonly Ch[] ch = new Ch[8];
    private readonly bool[] mute = new bool[8];
    private readonly Ppz8Data data;
    private readonly ushort srate;
    private byte totalvol = 12;   // 원본도 섞을 때 쓰지 않음
    private readonly short[] win = new short[7];

    public Ppz8Chip(Ppz8Data data, int rate = 44100)
    {
        this.data = data ?? new Ppz8Data();
        NativeRate = rate > 0 && rate <= 0xffff ? rate : 44100;
        srate = (ushort)NativeRate;
        for (int i = 0; i < 8; i++) { ch[i] = new Ch(); ch[i].Init(); }
    }

    public string Name { get { return "PPZ8"; } }
    public int NativeRate { get; }
    public int ChannelCount { get { return 8; } }
    public string ChannelLabel(int c) { return "PPZ" + (c + 1); }
    public void Reset() { foreach (var c in ch) c.Init(); totalvol = 12; }
    public void SetMute(int c, bool m) { if (c >= 0 && c < 8) mute[c] = m; }
    public void SetPitch(int c, double ratio) { if (c >= 0 && c < 8) ch[c].pitch = ratio > 0 ? ratio : 1; }
    public double ChannelFrequency(int c) { return 0; }
    public float ChannelLevel(int c) { return c >= 0 && c < 8 && ch[c].playing ? Math.Min(1f, ch[c].level / 16384f) : 0f; }
    public bool ChannelActive(int c) { return c >= 0 && c < 8 && ch[c].playing && ch[c].vol != 0; }

    private Ppz8Voice Voice(byte v) { return data.Buf[v >> 7].voice[v & 0x7f]; }

    public void Write(int port, int op, int value)
    {
        int fn = (op >> 3) & 0x1f, c = op & 7;
        uint v = (uint)value & 0xffff;
        var h = ch[c];
        switch (fn)
        {
            case Ppz8Recorder.FnPlay:
                {
                    h.voice = (byte)v;
                    var vc = Voice(h.voice);
                    h.ptr = ((ulong)vc.start >> 1) << 16;
                    h.endptr = ((ulong)unchecked(vc.start + vc.len) >> 1) << 16;
                    h.loopstartptr = h.loopstartoff == None32 ? None : h.ptr + ((ulong)h.loopstartoff << 16);
                    h.loopendptr = h.loopendoff == None32 ? None : h.ptr + ((ulong)h.loopendoff << 16);
                    h.playing = true;
                    h.looped = false;
                    break;
                }
            case Ppz8Recorder.FnStop: h.playing = false; h.ptr = None; break;
            case Ppz8Recorder.FnVolume: if (v < 16) h.vol = (byte)v; break;
            case Ppz8Recorder.FnPan: if (v < 10) h.pan = (byte)v; break;
            case Ppz8Recorder.FnFreqLo: h.freqLatch = v; break;
            case Ppz8Recorder.FnFreqHi: h.freq = h.freqLatch | v << 16; break;
            case Ppz8Recorder.FnLoopStartLo: h.lsLatch = v; break;
            case Ppz8Recorder.FnLoopStartHi: h.lsLatched = h.lsLatch | v << 16; break;
            case Ppz8Recorder.FnLoopEndLo: h.leLatch = v; break;
            case Ppz8Recorder.FnLoopEndHi: h.loopstartoff = h.lsLatched; h.loopendoff = h.leLatch | v << 16; break;
            case Ppz8Recorder.FnLoopVoice: { var vc = Voice((byte)v); h.loopstartoff = vc.loopstart; h.loopendoff = vc.loopend; break; }
            case Ppz8Recorder.FnTotalVolume: if (v < 16) totalvol = (byte)v; break;
        }
    }

    private static ulong Loop(Ch c, ulong ptr)
    {
        unchecked
        {
            if (c.loopstartptr != None)
            {
                ulong loopendptr = c.loopendptr == None ? c.endptr : c.loopendptr;
                if (ptr >= loopendptr)
                {
                    if (loopendptr == c.loopstartptr) return None;
                    uint offset = (uint)((ptr - loopendptr) >> 16);
                    uint period = (uint)((loopendptr - c.loopstartptr) >> 16);
                    if (period == 0) return None;   // 원본은 0으로 나눔
                    offset %= period;
                    offset += (uint)(c.loopstartptr >> 16);
                    return (ptr & 0xffff) | ((ulong)offset << 16);
                }
            }
            ulong limit = c.endptr;
            if (c.loopstartptr != None && c.loopendptr != None && c.loopendptr > c.endptr) limit = c.loopendptr;
            return ptr >= limit ? None : ptr;
        }
    }

    private void Centered(Ch c, short[] obuf, int samples)
    {
        unchecked
        {
            var buf = data.Buf[c.voice >> 7];
            uint currind = (uint)(c.ptr >> 16);
            uint ls = (uint)(c.loopstartptr >> 16);
            for (int i = 0; i < samples; i++)
            {
                int indoff = i - (samples - 1) / 2;
                uint ind = (uint)(currind + indoff);
                if (indoff < 0)
                {
                    if (c.loopstartptr != None && c.looped)
                    {
                        uint loopendind = (uint)((c.loopendptr == None ? c.endptr : c.loopendptr) >> 16);
                        uint loopperiod = loopendind - ls;
                        if (loopperiod == 0) ind = None32;
                        else
                        {
                            uint loopoffset = 0u - (ind - ls - loopperiod);
                            loopoffset %= loopperiod;
                            if (loopoffset == 0) loopoffset = loopperiod;
                            ind = ls + loopperiod - loopoffset;
                        }
                    }
                    else if ((uint)-indoff > currind) ind = None32;
                }
                else
                {
                    // 원본: 여기서는 >> 16 없이 uint32로 자름 (그대로 옮김)
                    uint loopendind = (uint)(c.loopendptr == None ? c.endptr : c.loopendptr);
                    if (c.loopstartptr != None && ind >= loopendind)
                    {
                        uint loopperiod = loopendind - ls;
                        if (loopperiod == 0) ind = None32;
                        else
                        {
                            uint loopoffset = ind - ls;
                            loopoffset %= loopperiod;
                            ind = ls + loopoffset;
                        }
                    }
                }
                if ((ulong)ind >= (c.endptr >> 16) || ind >= buf.buflen || buf.data == null || ind >= buf.data.Length) obuf[i] = 0;
                else obuf[i] = buf.data[ind];
            }
        }
    }

    private int Calc(Ch c)
    {
        var vc = Voice(c.voice);
        int o = 0;
        if (c.vol != 0)
        {
            Centered(c, win, 7);
            int frac = (byte)(c.ptr >> 8);
            var t = Ppz8SincTable.T;
            for (int i = 0; i < 7; i++) o += win[i] * t[frac * 7 + i];
            o >>= 15;
            o >>= 7 - ((c.vol & 0xf) >> 1);
            if ((c.vol & 1) == 0) { o = unchecked(o * 0xb505); o >>= 16; }
        }
        ulong ptrdiff = (((ulong)c.freq * vc.origfreq) << 1) / srate;
        if (c.pitch != 1) ptrdiff = (ulong)(ptrdiff * c.pitch);
        ulong newptr = unchecked(c.ptr + ptrdiff);
        c.ptr = Loop(c, newptr);
        if (newptr != c.ptr) c.looped = true;
        if (c.ptr == None) c.playing = false;
        return o;
    }

    public void Generate(out int left, out int right)
    {
        int lo = 0, ro = 0;
        for (int p = 0; p < 8; p++)
        {
            var c = ch[p];
            if (!c.playing) { c.level = 0; continue; }
            int o = Calc(c);
            int a = Math.Abs(o);
            c.level = a > c.level ? a : c.level - (c.level >> 10);
            if (mute[p]) continue;
            o = unchecked(o * MixVolume) >> 15;
            lo += (o * panVol[c.pan, 0]) >> 2;
            ro += (o * panVol[c.pan, 1]) >> 2;
        }
        left = lo;
        right = ro;
    }
}
