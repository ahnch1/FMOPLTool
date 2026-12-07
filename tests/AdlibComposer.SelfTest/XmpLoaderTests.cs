using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using AdlibComposer.Formats;

namespace AdlibComposer.SelfTest;

/// <summary>
/// 그 밖의 모듈 형식 (XmpLoaders: MTM · 669 · ULT · FAR · PTM · OKT · AMF · DBM · GDM · MED): 손으로 만든 작은 파일 — 표본 하나 (한 주기 32표본 사인, 되풀이),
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
            check("module " + name + ": loads as " + kind + ", C-4 note plays 261 Hz", m.FormatName.StartsWith(kind) && (title == "Test Song" || name == "okt" || name == "med") && (c.Note == 49 || name == "med") && m.Samples.Count >= 1 && m.Samples[0].Length == 32 && Math.Abs(f - 8363 / 32.0) < 3,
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
        public W B16(int v) { B.Add((byte)(v >> 8)); B.Add((byte)v); return this; }
        public W B32(int v) { B16(v >> 16); return B16(v & 0xFFFF); }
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
        // OKT: IFF 덩이, 4채널, 패턴 1, 표본 1 (8bit 방식)
        {
            var w = new W().Str("OKTASONG", 8);
            w.Str("CMOD", 4).B32(8).Zero(8);
            w.Str("SAMP", 4).B32(36 * 32).Str("Test Song", 20).B32(32).B16(0).B16(16).B16(64).B16(1);
            for (int i = 1; i < 36; i++) w.Zero(32);
            w.Str("SPEE", 4).B32(2).B16(6).Str("SLEN", 4).B32(2).B16(1).Str("PLEN", 4).B32(2).B16(1).Str("PATT", 4).B32(128).Zero(128);
            w.Str("PBOD", 4).B32(2 + 64 * 16).B16(64);
            for (int r = 0; r < 64; r++) for (int c = 0; c < 4; c++) { if (r == 0 && c == 0) w.U8(13).U8(0).U8(0).U8(0); else w.Zero(4); }
            w.Str("SBOD", 4).B32(32).Sample(false);
            yield return ("okt", w.Bytes, "Oktalyzer");
        }
        // AMF 1.4: 4채널, 패턴 1, 트랙 1, 표본 1
        {
            var w = new W().Str("AMF", 3).U8(0x0E).Str("Test Song", 32).U8(1).U8(1).U16(1).U8(4).Zero(32).U8(125).U8(6);
            w.U16(64).U16(1).U16(0).U16(0).U16(0);                         // 패턴 0: 64줄, 채널 0 = 트랙 1
            w.U8(1).Str("sine", 32).Str("SINE.SMP", 13).U32(1).U32(32).U16(8363).U8(64).U32(0).U32(32);
            w.U16(1);                                                      // 트랙 지도 1 → 1
            w.U16(2).U8(0).U8(0).U8(0x80).U8(0).U8(0).U8(60).U8(64);       // 줄 0: 악기 1, 음 60 볼륨 64
            w.Sample(true);
            yield return ("amf", w.Bytes, "DSMI");
        }
        // DBM0: IFF 덩이, 4채널, 패턴 1, 악기 · 표본 1
        {
            var w = new W().Str("DBM0", 4).B16(0x0200).Zero(10).Str("Test Song", 44);
            w.Str("INFO", 4).B32(10).B16(1).B16(1).B16(1).B16(1).B16(4);
            w.Str("SONG", 4).B32(48).Str("Test Song", 44).B16(1).B16(0);
            w.Str("INST", 4).B32(50).Str("sine", 30).B16(1).B16(64).B32(8363).B32(0).B32(32).B16(0).B16(1);
            var pat = new W().U8(1).U8(3).U8(0x40).U8(1); for (int r = 0; r < 64; r++) pat.U8(0);
            w.Str("PATT", 4).B32(6 + pat.Pos).B16(64).B32(pat.Pos); w.B.AddRange(pat.B);
            w.Str("SMPL", 4).B32(8 + 32).B32(1).B32(32).Sample(false);
            yield return ("dbm", w.Bytes, "DigiBooster Pro");
        }
        // GDM: 머리 137바이트, 주문 · 악기 · 패턴 · 표본은 오프셋으로
        {
            var w = new W().U8('G').U8('D').U8('M').U8(0xFE).Str("Test Song", 32).Zero(32).U8(13).U8(10).U8(26).Str("GMFS", 4).U8(1).U8(0).U16(0).U8(1).U8(0);
            for (int i = 0; i < 32; i++) w.U8(i < 4 ? 8 : 255);
            w.U8(64).U8(6).U8(125).U16(0);
            int ofs = w.Pos; w.Zero(4 + 1 + 4 + 1 + 4 + 4 + 1);
            int ord = w.Pos; w.U8(0);
            int ins = w.Pos; w.Str("sine", 32).Str("SINE.SMP", 12).U8(0).U32(32).U32(0).U32(32).U8(1).U16(8363).U8(64).U8(8);
            int pt = w.Pos; var pd = new W().U8(0x20).U8(0x41).U8(1); for (int r = 0; r < 64; r++) pd.U8(0);
            w.U16(pd.Pos + 2); w.B.AddRange(pd.B);
            int sm = w.Pos; w.Sample(true);
            var b = w.Bytes;
            void P32(int at, int v) { b[at] = (byte)v; b[at + 1] = (byte)(v >> 8); b[at + 2] = (byte)(v >> 16); b[at + 3] = (byte)(v >> 24); }
            P32(ofs, ord); b[ofs + 4] = 0; P32(ofs + 5, pt); b[ofs + 9] = 0; P32(ofs + 10, ins); P32(ofs + 14, sm); b[ofs + 18] = 0;
            yield return ("gdm", b, "GDM");
        }
        // MMD1: 4트랙, 블록 1 (64줄), 표본 악기 1 — MED 음 13 (C-2) = 옮김 36 → XM C-4
        {
            var w = new W().Str("MMD1", 4).B32(0).B32(52).B32(0).B32(52 + 788).B32(0).B32(0).B32(0).B32(0).Zero(16);
            int smpArrAt = 24;
            w.B16(0).B16(16).U8(0).U8(0).U8(64).U8(0); w.Zero(62 * 8);
            w.B16(1).B16(1).U8(0).Zero(255).B16(33).U8(0).U8(0x10).U8(0).U8(6);
            for (int i = 0; i < 16; i++) w.U8(64);
            w.U8(64).U8(1);
            w.B32(52 + 788 + 4);                                           // 블록 표
            w.B16(4).B16(63).B32(0);
            for (int r = 0; r < 64; r++) for (int c = 0; c < 4; c++) { if (r == 0 && c == 0) w.U8(13).U8(1).U8(0).U8(0); else w.Zero(4); }
            int smpArr = w.Pos; w.B32(smpArr + 4);
            w.B32(32).B16(0).Sample(false);
            var b = w.Bytes; b[smpArrAt] = (byte)(smpArr >> 24); b[smpArrAt + 1] = (byte)(smpArr >> 16); b[smpArrAt + 2] = (byte)(smpArr >> 8); b[smpArrAt + 3] = (byte)smpArr;
            yield return ("med", b, "MED MMD1");
        }
    }
}
