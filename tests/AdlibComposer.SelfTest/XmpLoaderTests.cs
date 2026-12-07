using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using AdlibComposer.Formats;

namespace AdlibComposer.SelfTest;

/// <summary>
/// 그 밖의 모듈 형식 (XmpLoaders: MTM · 669 · ULT · FAR · PTM): 손으로 만든 작은 파일 — 표본 하나 (한 주기 32표본 사인, 되풀이),
/// 패턴 첫 줄에 XM C-4에 해당하는 음 → 8363Hz ÷ 32 = 261.3Hz가 나야 한다. 진짜 파일은 --extsurvey · --extrender 폴더로.
/// </summary>
public static class XmpLoaderTests
{
    public static void Run(Action<string, bool, string> check)
    {
        foreach (var (name, data, kind) in Files())
        {
            ExtModule m = null; string err = "";
            try { m = ExtModule.Read(data); } catch (Exception ex) { err = ex.Message; }
            if (m == null) { check("module " + name + ": loads", false, err); continue; }
            string title = ExtModule.Read(data).Title;
            double f = ExtModuleTests.Pitch(m, -1);
            var c = m.Patterns[m.PlayOrders()[0]][0, 0];
            check("module " + name + ": loads as " + kind + ", C-4 note plays 261 Hz", m.FormatName.StartsWith(kind) && title == "Test Song" && c.Note == 49 && m.Samples.Count >= 1 && m.Samples[0].Length == 32 && Math.Abs(f - 8363 / 32.0) < 3,
                m.FormatName + ", title '" + title + "', note " + c.Note + ", ins " + c.Instrument + ", smp " + m.Samples.Count + "/" + (m.Samples.Count > 0 ? m.Samples[0].Length : 0) + ", " + f.ToString("0.0") + " Hz");
        }
    }

    private static sbyte[] Sine() { return Enumerable.Range(0, 32).Select(i => (sbyte)Math.Round(100 * Math.Sin(2 * Math.PI * i / 32))).ToArray(); }

    private sealed class W
    {
        public readonly List<byte> B = new List<byte>();
        public W U8(int v) { B.Add((byte)v); return this; }
        public W U16(int v) { B.Add((byte)v); B.Add((byte)(v >> 8)); return this; }
        public W U32(int v) { U16(v & 0xFFFF); return U16(v >> 16); }
        public W Str(string s, int len) { var a = Encoding.ASCII.GetBytes(s); for (int i = 0; i < len; i++) B.Add(i < a.Length ? a[i] : (byte)0); return this; }
        public W Zero(int n) { for (int i = 0; i < n; i++) B.Add(0); return this; }
        public W Sample(bool unsigned) { foreach (var s in Sine()) B.Add((byte)(unsigned ? s + 128 : s)); return this; }
        public int Pos { get { return B.Count; } }
        public void Set16(int at, int v) { B[at] = (byte)v; B[at + 1] = (byte)(v >> 8); }
        public byte[] Bytes { get { return B.ToArray(); } }
    }

    private static IEnumerable<(string, byte[], string)> Files()
    {
        // MTM: 4채널, 트랙 1개, 패턴 1개, 표본 1개
        {
            var w = new W().Str("MTM", 3).U8(0x10).Str("Test Song", 20).U16(1).U8(0).U8(0).U16(0).U8(1).U8(0).U8(64).U8(4);
            for (int i = 0; i < 32; i++) w.U8(i % 2 == 0 ? 3 : 12);
            w.Str("sine", 22).U32(32).U32(0).U32(32).U8(0).U8(64).U8(0);
            w.U8(0).Zero(127);                                             // 주문
            w.U8(24 << 2).U8(0x10).U8(0); w.Zero(63 * 3);                 // 트랙 1: C-4, 악기 1
            w.U16(1); w.Zero(31 * 2);                                      // 패턴 0: 채널 0 = 트랙 1
            w.Sample(true);
            yield return ("mtm", w.Bytes, "MultiTracker");
        }
        // 669: 8채널, 패턴 1개, 표본 1개
        {
            var w = new W().Str("if", 2).Str("Test Song", 108).U8(1).U8(1).U8(0);
            w.U8(0); for (int i = 1; i < 128; i++) w.U8(0xFF);              // 주문
            w.U8(6); w.Zero(127);                                          // 빠르기
            w.U8(63); w.Zero(127);                                         // 끊기 줄
            w.Str("sine", 13).U32(32).U32(0).U32(32);
            for (int j = 0; j < 64 * 8; j++) { if (j == 0) w.U8(24 << 2).U8(0x0F).U8(0xFF); else w.U8(0xFF).U8(0xFF).U8(0xFF); }
            w.Sample(true);
            yield return ("669", w.Bytes, "Composer 669");
        }
        // ULT V004: 채널 2, 패턴 1, 표본 1
        {
            var w = new W().Str("MAS_UTrack_V004", 15).Str("Test Song", 32).U8(0).U8(1);
            w.Str("sine", 32).Str("SINE.WAV", 12).U32(0).U32(32).U32(0).U32(32).U8(255).U8(8).U16(8363).U16(0);
            w.U8(0); for (int i = 1; i < 256; i++) w.U8(0xFF);
            w.U8(1).U8(0).U8(0).U8(15);                                    // 채널 2, 패턴 1, 팬
            w.U8(25).U8(1).U8(0).U8(0).U8(0);                              // 채널 0 줄 0: 음 25, 악기 1
            w.U8(0xFC).U8(63).U8(0).U8(0).U8(0).U8(0).U8(0);               // 나머지 63줄 빔
            w.U8(0xFC).U8(64).U8(0).U8(0).U8(0).U8(0).U8(0);               // 채널 1 64줄 빔
            w.Sample(false);
            yield return ("ult", w.Bytes, "Ultra Tracker");
        }
        // FAR: 16채널, 패턴 1 (64줄), 표본 1
        {
            var w = new W().U8('F').U8('A').U8('R').U8(0xFE).Str("Test Song", 40).U8(13).U8(10).U8(26);
            int hs = w.Pos; w.U16(0); w.U8(0x10);
            for (int i = 0; i < 16; i++) w.U8(1);
            w.Zero(9).U8(4);
            for (int i = 0; i < 16; i++) w.U8(i % 2 == 0 ? 3 : 12);
            w.Zero(4).U16(0);                                              // 글 길이 0
            w.U8(0).Zero(255).U8(1).U8(1).U8(0);                           // 주문, 패턴 수, 곡 길이, 되돌아감
            w.U16(2 + 64 * 64); w.Zero(255 * 2);
            w.Set16(hs, w.Pos);
            w.U8(63).U8(0);
            for (int r = 0; r < 64; r++) for (int c = 0; c < 16; c++) { if (r == 0 && c == 0) w.U8(13).U8(0).U8(16).U8(0); else w.Zero(4); }
            w.U8(1).Zero(7);                                               // 표본 지도
            w.Str("sine", 32).U32(32).U8(0).U8(15).U32(0).U32(32).U8(0).U8(8);
            w.Sample(false);
            yield return ("far", w.Bytes, "Farandole Composer");
        }
        // PTM: 4채널, 패턴 1, 표본 1
        {
            var w = new W().Str("Test Song", 28).U8(0x1A).U8(3).U8(2).U8(0).U16(1).U16(1).U16(1).U16(4).U16(0).U16(0).Str("PTMF", 4).Zero(16);
            for (int i = 0; i < 32; i++) w.U8(i % 2 == 0 ? 3 : 12);
            w.U8(0); for (int i = 1; i < 256; i++) w.U8(0xFF);
            int seg = w.Pos; w.Zero(256);
            int smp = w.Pos;
            w.U8(1 | 4).Str("SINE.SMP", 12).U8(64).U16(8363).U16(0).U32(0).U32(32).U32(0).U32(32).Zero(12).U8(0).U8(0).Str("sine", 28).Str("PTMS", 4);
            while (w.Pos % 16 != 0) w.U8(0);
            w.Set16(seg, w.Pos / 16);
            w.U8(0x20).U8(49).U8(1).U8(0);                                 // 줄 0: 채널 0 음 49 악기 1, 줄 끝
            for (int r = 1; r < 64; r++) w.U8(0);
            int data = w.Pos;
            sbyte prev = 0; foreach (var s in Sine()) { w.U8((byte)(s - prev)); prev = s; }   // 8BDIFF
            var b = w.Bytes; b[smp + 18] = (byte)data; b[smp + 19] = (byte)(data >> 8); b[smp + 20] = (byte)(data >> 16);
            yield return ("ptm", b, "Poly Tracker");
        }
    }
}
