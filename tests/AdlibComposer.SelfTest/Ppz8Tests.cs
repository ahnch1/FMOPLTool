using System;
using System.Text;
using AdlibComposer.Audio.Chips;
using AdlibComposer.Formats.Fmp;

namespace AdlibComposer.SelfTest;

/// <summary>PPZ8 섞기 대조 — tests/refharness/ppz8_mixtest.c와 같은 호출 순서 (44,100Hz, 3초).</summary>
public static class Ppz8Tests
{
    /// <summary>음색 묶음 (PZI 또는 PVI 내용) → "왼 오" 줄 (원본처럼 16비트로 자름). 읽기 실패면 "load failed".</summary>
    public static string MixScript(byte[] bank)
    {
        var data = new Ppz8Data();
        bool ok = bank.Length >= 3 && bank[0] == 'P' && bank[1] == 'Z' && bank[2] == 'I' ? data.PziLoad(0, bank) : data.PviLoad(0, bank);
        if (!ok) return "load failed\n";
        var vl = new System.Collections.Generic.List<int>();
        for (int i = 0; i < 128; i++) if (data.Buf[0].voice[i].len != 0) vl.Add(i);
        if (vl.Count == 0) return "no voices\n";
        var chip = new Ppz8Chip(data, 44100);
        void W(int fn, int ch, int v) { chip.Write(0, fn << 3 | ch, v & 0xffff); }
        void Freq(int ch, uint f) { W(Ppz8Recorder.FnFreqLo, ch, (int)(f & 0xffff)); W(Ppz8Recorder.FnFreqHi, ch, (int)(f >> 16)); }
        var v = new int[8];
        for (int k = 0; k < 8; k++)
        {
            v[k] = vl[k * vl.Count / 8];
            W(Ppz8Recorder.FnLoopVoice, k, v[k]);
            W(Ppz8Recorder.FnPlay, k, v[k]);
            W(Ppz8Recorder.FnVolume, k, 8 + k);
            W(Ppz8Recorder.FnPan, k, 1 + k);
            Freq(k, (uint)(0x8000 + k * 0x4000));
        }
        var sb = new StringBuilder();
        for (int blk = 0; blk < 180; blk++)
        {
            if (blk == 60)
            {
                W(Ppz8Recorder.FnStop, 2, 0);
                Freq(3, 0x20000);
                W(Ppz8Recorder.FnLoopStartLo, 4, 0x100); W(Ppz8Recorder.FnLoopStartHi, 4, 0);
                W(Ppz8Recorder.FnLoopEndLo, 4, 0x800); W(Ppz8Recorder.FnLoopEndHi, 4, 0);
                W(Ppz8Recorder.FnPlay, 4, v[4]);
                W(Ppz8Recorder.FnPlay, 0, v[0]);
            }
            if (blk == 120) { W(Ppz8Recorder.FnVolume, 5, 0); W(Ppz8Recorder.FnPan, 6, 9); W(Ppz8Recorder.FnPlay, 7, v[7]); }
            for (int i = 0; i < 735; i++)
            {
                chip.Generate(out int l, out int r);
                sb.Append(Clamp(l)).Append(' ').Append(Clamp(r)).Append('\n');
            }
        }
        return sb.ToString();
    }

    private static int Clamp(int x) { return x < -32768 ? -32768 : x > 32767 ? 32767 : x; }
}
