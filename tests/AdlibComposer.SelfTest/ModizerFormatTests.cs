using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AdlibComposer.Audio;
using AdlibComposer.Formats;

namespace AdlibComposer.SelfTest;

/// <summary>
/// modizer 대조로 더한 형식 (docs/legacy.md 옛 modizer-plan): 만든 파일 + 실제 표본 (D:\Retro\fmopldata\Modizer, 없으면 건너뜀 —
/// 환경 변수 FMOPL_MODIZER_SAMPLES로 바꿀 수 있음).
/// </summary>
public static class ModizerFormatTests
{
    public static void Run(Action<string, bool, string> check)
    {
        Gym(check);
        NsfeTest(check);
        SapTest(check);
        KssDriverTest(check);
        SgcTest(check);
        LhaYmTest(check);
        QsfTest(check);
        RadTest(check);
        D00Test(check);
        AdPlugSmallTest(check);
        AdPlugM25Test(check);
        AdPlugXadTest(check);
        AdlTest(check);
        A2mTest(check);
        FmpTest(check);
        PmdTest(check);
    }

    internal static string SampleDir()
    {
        string env = Environment.GetEnvironmentVariable("FMOPL_MODIZER_SAMPLES");
        if (!string.IsNullOrEmpty(env) && Directory.Exists(env)) return env;
        const string d = @"D:\Retro\fmopldata\Modizer";
        return Directory.Exists(d) ? d : null;
    }

    internal static string FirstSample(string pattern)
    {
        string dir = SampleDir();
        if (dir == null) return null;
        var f = Directory.GetFiles(dir, pattern, SearchOption.AllDirectories);
        Array.Sort(f, StringComparer.OrdinalIgnoreCase);
        return f.Length > 0 ? f[0] : null;
    }

    internal static double[] Render(VgmSong s, double sec, int skip = 0)
    {
        var p = new VgmPlayer();
        p.Start(s, 0, null);
        for (int i = 0; i < skip; i++) { p.Step(); p.Generate(out _, out _); }
        var o = new double[(int)(sec * 44100)];
        for (int i = 0; i < o.Length; i++) { p.Step(); p.Generate(out double l, out double r); o[i] = (l + r) / 2; }
        return o;
    }

    internal static double Rms(double[] a)
    {
        double s = 0;
        foreach (var x in a) s += x * x;
        return a.Length > 0 ? Math.Sqrt(s / a.Length) : 0;
    }

    // ------------------------------------------------------------ M1-1 GYM

    private static void Gym(Action<string, bool, string> check)
    {
        // 만든 GYM: GYMX 머리말 + YM2612 채널 1 음 하나 + SN76489 음 + DAC 몇 개, 120프레임, 루프 = 프레임 61
        var body = new List<byte>();
        void Fm(int port, int r, int v) { body.Add((byte)(port + 1)); body.Add((byte)r); body.Add((byte)v); }
        // 채널 1 (포트 0, 채널 0): 알고리즘 7, 모든 오퍼레이터 TL 0 · AR 31 · RR 15, 주파수, 키 온
        Fm(0, 0xB0, 0x07); Fm(0, 0xB4, 0xC0);
        foreach (int op in new[] { 0, 4, 8, 12 })
        {
            Fm(0, 0x30 + op, 0x01); Fm(0, 0x40 + op, 0x00); Fm(0, 0x50 + op, 0x1F);
            Fm(0, 0x60 + op, 0x00); Fm(0, 0x70 + op, 0x00); Fm(0, 0x80 + op, 0x0F);
        }
        Fm(0, 0xA4, 0x22); Fm(0, 0xA0, 0x69); Fm(0, 0x28, 0xF0);
        body.Add(3); body.Add(0x8E); body.Add(3); body.Add(0x0F); body.Add(3); body.Add(0x90);   // SN 톤 0: 주기 0xFE, 음량 최대
        for (int f = 0; f < 120; f++)
        {
            if (f == 10) { Fm(0, 0x2B, 0x80); for (int k = 0; k < 8; k++) Fm(0, 0x2A, 0x80 + (k & 1) * 0x60); }
            body.Add(0);
        }
        var d = new byte[GymFormat.HeaderSize + body.Count];
        "GYMX"u8.ToArray().CopyTo(d, 0);
        "Test Song"u8.ToArray().CopyTo(d, 4);
        "Test Game"u8.ToArray().CopyTo(d, 0x24);
        BitConverter.GetBytes(61u).CopyTo(d, 0x1A4);
        body.CopyTo(d, GymFormat.HeaderSize);

        var v = GymFormat.Read(d, "x");
        check("GYM: header title / game", v.TitleEn == "Test Song" && v.GameEn == "Test Game", v.TitleEn + " / " + v.GameEn);
        check("GYM: length 120 frames = 2 s", v.TotalSamples == 120 * 735, v.TotalSamples.ToString());
        check("GYM: loop at frame 61 (60 frames)", v.LoopSamples == 60 * 735, v.LoopSamples.ToString());
        check("GYM: YM2612 + SN76489 clocks", v.Ym2612Clock == GymFormat.Ym2612Clock && v.Sn76489Clock == GymFormat.Sn76489Clock, v.Ym2612Clock + " / " + v.Sn76489Clock);
        double r = Rms(Render(v, 1));
        check("GYM: renders sound", r > 100, r.ToString("0"));

        // 머리말 없는 GYM (예전 형식) · zlib 압축 GYMX
        var raw = GymFormat.Read(body.ToArray(), "Raw");
        check("GYM: headerless body", raw.TotalSamples == 120 * 735 && raw.LoopSamples == 0 && raw.TitleEn == "Raw", raw.TotalSamples + " / " + raw.LoopSamples);
        var ms = new MemoryStream();
        using (var z = new System.IO.Compression.ZLibStream(ms, System.IO.Compression.CompressionLevel.Optimal, true)) z.Write(body.ToArray());
        var packed = new byte[GymFormat.HeaderSize + ms.Length];
        Array.Copy(d, packed, GymFormat.HeaderSize);
        BitConverter.GetBytes((uint)body.Count).CopyTo(packed, 0x1A8);
        ms.ToArray().CopyTo(packed, GymFormat.HeaderSize);
        var pv = GymFormat.Read(packed);
        check("GYM: zlib packed = same length", pv.TotalSamples == v.TotalSamples && pv.SourceFormat.Contains("압축"), pv.SourceFormat);
        check("GYM: ChipSongs knows .gym", ChipSongs.Extensions.Contains(".gym"), "");

        string real = FirstSample("*.gym");
        if (real == null) { Console.WriteLine("SKIP  GYM real file (sample folder not found)"); return; }
        var rv = ChipSongs.Load(real);
        double rr = Rms(Render(rv, 3, 44100));
        check("GYM real " + Path.GetFileName(real) + ": loads, sounds", rv.LengthSeconds > 10 && rr > 100, rv.LengthSeconds.ToString("0") + " s, rms " + rr.ToString("0") + ", " + rv.SourceFormat);
    }

    // ------------------------------------------------------------ M1-2 NSFE

    internal static byte[] Chunk(string id, byte[] data)
    {
        var o = new byte[8 + data.Length];
        BitConverter.GetBytes(data.Length).CopyTo(o, 0);
        System.Text.Encoding.ASCII.GetBytes(id).CopyTo(o, 4);
        data.CopyTo(o, 8);
        return o;
    }

    private static void NsfeTest(Action<string, bool, string> check)
    {
        var nsf = NesPceTests.MakeNsf();
        var body = new byte[nsf.Length - 0x80];
        Array.Copy(nsf, 0x80, body, 0, body.Length);
        var info = new byte[] { 0x00, 0x80, 0x00, 0x80, 0x40, 0x80, 0, 0, 2, 0 };
        var time = new List<byte>(); time.AddRange(BitConverter.GetBytes(1500)); time.AddRange(BitConverter.GetBytes(-1));
        var fade = new List<byte>(); fade.AddRange(BitConverter.GetBytes(500)); fade.AddRange(BitConverter.GetBytes(-1));
        var f = new List<byte>(System.Text.Encoding.ASCII.GetBytes("NSFE"));
        f.AddRange(Chunk("INFO", info));
        f.AddRange(Chunk("auth", System.Text.Encoding.UTF8.GetBytes("Test Game\0Tester\0(C) 1990\0Ripper\0")));
        f.AddRange(Chunk("tlbl", System.Text.Encoding.UTF8.GetBytes("Pulse\0Ｄ ＭＣ\0")));
        f.AddRange(Chunk("time", time.ToArray()));
        f.AddRange(Chunk("fade", fade.ToArray()));
        f.AddRange(Chunk("plst", new byte[] { 1, 0 }));
        f.AddRange(Chunk("DATA", body));
        f.AddRange(Chunk("NEND", new byte[0]));
        var ni = Nsfe.Read(f.ToArray());
        var tracks = Nsfe.Tracks(ni, "x");
        check("NSFE: chunks → songs 2, auth, labels (UTF-8)", ni.Songs == 2 && ni.Game == "Test Game" && ni.Artist == "Tester" && ni.Ripper == "Ripper" && ni.Labels.Count == 2 && ni.Labels[1] == "Ｄ ＭＣ", ni.Game + " / " + string.Join("|", ni.Labels));
        check("NSFE: playlist order 1, 0 + time / fade per song", tracks.Count == 2 && tracks[0].Song == 1 && tracks[1].Song == 0 && tracks[1].Seconds == 1.5 && tracks[1].Fade == 0.5 && tracks[0].Seconds == Nsf.DefaultSeconds,
            string.Join(", ", tracks.Select(t => t.Song + ":" + t.Title + ":" + t.Seconds + "+" + t.Fade)));
        check("NSFE: built NSF header = same code / addresses", Nsf.ReadHeader(ni.Nsf).InitAddr == 0x8000 && Nsf.ReadHeader(ni.Nsf).PlayAddr == 0x8040 && ni.Nsf.Length == nsf.Length, "");

        string tmp = Path.Combine(Path.GetTempPath(), "fmopl_nsfe_test.nsfe");
        File.WriteAllBytes(tmp, f.ToArray());
        try
        {
            var list = ChipSongs.Tracks(tmp);
            var v = ChipSongs.Load(list[1].path);
            double r = Rms(Render(v, 1));
            check("NSFE: ChipSongs tracks + load song 1 (1.5 s + 0.5 s fade), sounds", list.Count == 2 && list[1].title == "Pulse" && Math.Abs(v.LengthSeconds - 2.0) < 0.05 && r > 300 && v.TitleEn == "Pulse" && v.SourceFormat.StartsWith("NSFE"),
                list.Count + " " + v.LengthSeconds.ToString("0.00") + " s, rms " + r.ToString("0") + ", " + v.SourceFormat);
        }
        finally { File.Delete(tmp); }
        // 모르는 필수 청크 → 오류
        var bad = new List<byte>(System.Text.Encoding.ASCII.GetBytes("NSFE"));
        bad.AddRange(Chunk("INFO", info)); bad.AddRange(Chunk("ZZZZ", new byte[2])); bad.AddRange(Chunk("DATA", body));
        bool threw = false;
        try { Nsfe.Read(bad.ToArray()); } catch (InvalidDataException) { threw = true; }
        check("NSFE: unknown required (upper-case) chunk rejected", threw, "");
    }

    // ------------------------------------------------------------ M1-3 SAP

    internal static byte[] MakeSap(string tags, int start, byte[] code)
    {
        var f = new List<byte>(System.Text.Encoding.ASCII.GetBytes("SAP\r\n" + tags.Replace("\n", "\r\n")));
        f.Add(0xFF); f.Add(0xFF);
        int end = start + code.Length - 1;
        f.Add((byte)start); f.Add((byte)(start >> 8)); f.Add((byte)end); f.Add((byte)(end >> 8));
        f.AddRange(code);
        return f.ToArray();
    }

    private static int CountWrites(VgmSong v, int reg)
    {
        int n = 0;
        for (int p = v.DataOffset; p < v.DataEnd; p += Math.Max(1, VgmFormat.CommandLength(v.Data, p)))
            if (v.Data[p] == 0xBB && v.Data[p + 1] == reg) n++;
        return n;
    }

    private static void SapTest(Action<string, bool, string> check)
    {
        // TYPE B: INIT $2000 = 채널 1 순음 음량 8 + 곡 번호를 $81에 / PLAYER $2010 = $80을 늘려 AUDF1에
        var code = new byte[0x20];
        new byte[] { 0x85, 0x81, 0xA9, 0xA8, 0x8D, 0x01, 0xD2, 0xA9, 0x40, 0x8D, 0x00, 0xD2, 0x60 }.CopyTo(code, 0);
        new byte[] { 0xE6, 0x80, 0xA5, 0x80, 0x8D, 0x00, 0xD2, 0x60 }.CopyTo(code, 0x10);
        var b = MakeSap("AUTHOR \"Me\"\nNAME \"Test Tune\"\nDATE \"1987\"\nSONGS 2\nTYPE B\nINIT 2000\nPLAYER 2010\nTIME 00:01.500\nTIME 00:02.000 LOOP\n", 0x2000, code);
        var h = Sap.ReadHeader(b);
        var tr = Sap.Tracks(h, "x");
        check("SAP: header tags (B, INIT / PLAYER, songs 2)", h.Type == 'B' && h.Init == 0x2000 && h.Player == 0x2010 && h.Songs == 2 && h.Name == "Test Tune" && h.Author == "Me" && h.Date == "1987" && !h.Stereo && !h.Ntsc, h.Name);
        check("SAP: TIME per song (no LOOP = ends, LOOP = + fade)", tr.Count == 2 && tr[0].Seconds == 1.5 && !tr[0].Loop && tr[1].Loop && tr[1].Seconds == 2 + Sap.DefaultFade, string.Join(", ", tr.Select(t => t.Seconds + (t.Loop ? " loop" : ""))));
        var v = Sap.Render(b, 1, 1, 0);
        int plays = CountWrites(v, 0x00);
        check("SAP B: PLAYER every PAL frame (≈ 50 / s) → POKEY VGM", v.PokeyClock == Sap.PalClock && plays >= 49 && plays <= 52 && v.UnsupportedChips.Count == 0, plays + " AUDF1 writes, " + string.Join(",", v.UnsupportedChips));
        double r = Rms(Render(v, 0.5));
        check("SAP B: sounds", r > 200, r.ToString("0"));

        // NTSC + FASTPLAY 156 (= 주사선 156개마다, 두 배 빠르게)
        var bn = MakeSap("TYPE B\nNTSC\nFASTPLAY 131\nINIT 2000\nPLAYER 2010\n", 0x2000, code);
        int pn = CountWrites(Sap.Render(bn, 0, 1, 0), 0x00);
        check("SAP B NTSC FASTPLAY 131: ≈ 120 plays / s", pn >= 118 && pn <= 122, pn.ToString());

        // TYPE C: PLAYER+3 = init (A=$70 → MUSIC 주소를 $82/$83에, A=0 → X=곡), PLAYER+6 = play
        var cc = new byte[0x40];
        new byte[] { 0x4C, 0x20, 0x30, 0x4C, 0x10, 0x30, 0x4C, 0x00, 0x30 }.CopyTo(cc, 0);                        // $3000+0 · +3 · +6 → 아래
        // $3000+0x10 (init): CMP #$70 BNE + / STX $82 STY $83 RTS / +: LDA #$A8 STA $D201 RTS
        new byte[] { 0xC9, 0x70, 0xD0, 0x05, 0x86, 0x82, 0x84, 0x83, 0x60, 0xA9, 0xA8, 0x8D, 0x01, 0xD2, 0x60 }.CopyTo(cc, 0x10);
        new byte[] { 0x60 }.CopyTo(cc, 0x20);
        var cBytes = MakeSap("TYPE C\nMUSIC 4000\nPLAYER 3000\n", 0x3000, cc);
        // PLAYER+6 → JMP $3000 → 그 자리에 play 코드가 없으니 바꿔 넣음: $3000+0x30 = INC $80 LDA $80 STA $D200 RTS, +6 = JMP $3030
        cc[7] = 0x30; cc[8] = 0x30;
        new byte[] { 0xE6, 0x80, 0xA5, 0x80, 0x8D, 0x00, 0xD2, 0x60 }.CopyTo(cc, 0x30);
        cBytes = MakeSap("TYPE C\nMUSIC 4000\nPLAYER 3000\n", 0x3000, cc);
        var cv = Sap.Render(cBytes, 0, 1, 0);
        int cp = CountWrites(cv, 0x00);
        check("SAP C: init (A=$70, X/Y = MUSIC) + PLAYER+6 each frame", cp >= 49 && cp <= 52 && Rms(Render(cv, 0.5)) > 200, cp.ToString());

        // TYPE D: INIT은 돌아오지 않는 고리 (음량을 세우고 JMP *), PLAYER는 인터럽트처럼 (A · X · Y가 고리에서 그대로여야)
        var dc = new byte[0x30];
        // $5000: LDA #$A8 STA $D201 LDX #$33 / loop: CPX #$33 BNE bad / JMP loop / bad: STX $90 JMP bad
        new byte[] { 0xA9, 0xA8, 0x8D, 0x01, 0xD2, 0xA2, 0x33, 0xE0, 0x33, 0xD0, 0x03, 0x4C, 0x07, 0x50, 0x86, 0x90, 0x4C, 0x0E, 0x50 }.CopyTo(dc, 0);
        // $5020 PLAYER: LDX #$00 INC $80 LDA $80 STA $D200 RTS (X를 망가뜨려도 틀이 되돌림)
        new byte[] { 0xA2, 0x00, 0xE6, 0x80, 0xA5, 0x80, 0x8D, 0x00, 0xD2, 0x60 }.CopyTo(dc, 0x20);
        var dv = Sap.Render(MakeSap("TYPE D\nINIT 5000\nPLAYER 5020\n", 0x5000, dc), 0, 1, 0);
        int dp = CountWrites(dv, 0x00);
        check("SAP D: endless INIT + PLAYER as interrupt (registers kept)", dp >= 49 && dp <= 52 && dv.UnsupportedChips.Count == 0 && Rms(Render(dv, 0.5)) > 200, dp + " " + string.Join(",", dv.UnsupportedChips));

        // STEREO: 둘째 POKEY ($D210~)만 소리 → 오른쪽만
        var sc = new byte[0x20];
        new byte[] { 0xA9, 0xAF, 0x8D, 0x11, 0xD2, 0xA9, 0x30, 0x8D, 0x10, 0xD2, 0x60 }.CopyTo(sc, 0);
        sc[0x10] = 0x60;
        var sv = Sap.Render(MakeSap("TYPE B\nSTEREO\nINIT 2000\nPLAYER 2010\n", 0x2000, sc), 0, 1, 0);
        var sp = new VgmPlayer(); sp.Start(sv, 0, null);
        double sl = 0, sr = 0;
        for (int i = 0; i < 22050; i++) { sp.Step(); sp.Generate(out double l, out double rr); sl += l * l; sr += rr * rr; }
        check("SAP STEREO: 2nd POKEY ($D210) → right only", sv.PokeyClock2 > 0 && sv.PokeyStereo && sr > 1e6 && sl < sr / 100, sv.ChipSummary + ", L " + Math.Sqrt(sl / 22050).ToString("0") + " R " + Math.Sqrt(sr / 22050).ToString("0"));

        // TYPE R (레지스터 기록, Furnace식: 빈 줄 뒤 9바이트 × 프레임). 첫 프레임 AUDF1 = 0Dh (CR이어도 몸통으로), 100프레임 = 2 s
        var rd = new List<byte>(System.Text.Encoding.ASCII.GetBytes("SAP\r\nAUTHOR \"R\"\r\nNAME \"Regs\"\r\nPAL\r\nTYPE R\r\n\r\n"));
        for (int f = 0; f < 100; f++) rd.AddRange(new byte[] { (byte)(f == 0 ? 0x0D : 0x40 + (f & 0x1F)), 0xAA, 0, 0, 0, 0, 0, 0, 0 });
        var rh = Sap.ReadHeader(rd.ToArray());
        var rtr = Sap.Tracks(rh, "x");
        check("SAP TYPE R: header ends at blank line, 100 frames, length from dump (2 s)", rh.Type == 'R' && rh.RFrames == 100 && rh.Name == "Regs" && Math.Abs(rtr[0].Seconds - 2.0) < 0.01, rh.RFrames + " frames, " + rtr[0].Seconds.ToString("0.00") + " s");
        var rv = Sap.Render(rd.ToArray(), 0, rtr[0].Seconds, 0);
        int rw0 = CountWrites(rv, 0x00);
        check("SAP TYPE R: AUDF1 per frame (changed only), AUDC1 once, first byte 0Dh kept, sounds", rw0 >= 31 && rw0 <= 100 && CountWrites(rv, 0x01) == 1 && Math.Abs(rv.LengthSeconds - 2.0) < 0.02 && Rms(Render(rv, 0.5)) > 200,
            rw0 + " AUDF1, " + CountWrites(rv, 0x01) + " AUDC1, " + rv.LengthSeconds.ToString("0.00") + " s");
        var rs = new List<byte>(System.Text.Encoding.ASCII.GetBytes("SAP\r\nTYPE R\r\nSTEREO\r\n\r\n"));
        for (int f = 0; f < 10; f++) rs.AddRange(new byte[] { 0x30, 0, 0, 0, 0, 0, 0, 0, 0, 0x30, 0xAF, 0, 0, 0, 0, 0, 0, 0 });
        var rsv = Sap.Render(rs.ToArray(), 0, 0.2, 0);
        check("SAP TYPE R STEREO: 18 bytes / frame, 2nd POKEY regs (80h+)", Sap.ReadHeader(rs.ToArray()).RFrames == 10 && rsv.PokeyStereo && CountWrites(rsv, 0x81) == 1, "");

        string tmp = Path.Combine(Path.GetTempPath(), "fmopl_sap_test.sap");
        File.WriteAllBytes(tmp, b);
        try
        {
            var list = ChipSongs.Tracks(tmp);
            var lv = ChipSongs.Load(list[0].path);
            check("SAP: ChipSongs 2 songs, song 1 = 1.5 s (TIME)", list.Count == 2 && Math.Abs(lv.LengthSeconds - 1.5) < 0.05 && lv.SourceFormat.StartsWith("SAP B"), list.Count + " " + lv.LengthSeconds.ToString("0.00") + " " + lv.SourceFormat);
        }
        finally { File.Delete(tmp); }
    }

    // ------------------------------------------------------------ M1-4 MGS · BGM · MPK · OPX (KSS 드라이버 틀)

    /// <summary>KSSX (RAM, 곡 0) 이미지: 코드를 load부터.</summary>
    private static byte[] MakeKss(int load, byte[] code, int init, int play)
    {
        var b = new byte[0x20 + code.Length];
        System.Text.Encoding.ASCII.GetBytes("KSSX").CopyTo(b, 0);
        b[4] = (byte)load; b[5] = (byte)(load >> 8); b[6] = (byte)code.Length; b[7] = (byte)(code.Length >> 8);
        b[8] = (byte)init; b[9] = (byte)(init >> 8); b[10] = (byte)play; b[11] = (byte)(play >> 8);
        b[0x0E] = 0x10; b[0x0F] = 0x05;
        code.CopyTo(b, 0x20);
        return b;
    }

    private static void KssDriverTest(Action<string, bool, string> check)
    {
        // 확장 I/O 끝 알림: init = PSG 톤 A 켜기 + OUT (40h),7Fh / play = 프레임 셈 ($C000), 120프레임(2초)이 되면 OUT (41h),1
        var code = new byte[0x200];
        new byte[]
        {
            0x3E, 0x07, 0xD3, 0xA0, 0x3E, 0x3E, 0xD3, 0xA1,   // R7 = 3Eh (톤 A만)
            0x3E, 0x08, 0xD3, 0xA0, 0x3E, 0x0F, 0xD3, 0xA1,   // R8 = 15
            0x3E, 0x00, 0xD3, 0xA0, 0x3E, 0x80, 0xD3, 0xA1,   // R0 = 80h
            0x3E, 0x7F, 0xD3, 0x40, 0xAF, 0xD3, 0x41, 0xD3, 0x42,
            0xC9,
        }.CopyTo(code, 0);
        // play ($4100): LD HL,($C000) INC HL LD ($C000),HL LD A,L CP 120 RET NZ LD A,1 OUT (41h),A RET
        new byte[] { 0x2A, 0x00, 0xC0, 0x23, 0x22, 0x00, 0xC0, 0x7D, 0xFE, 120, 0xC0, 0x3E, 0x01, 0xD3, 0x41, 0xC9 }.CopyTo(code, 0x100);
        var stopKss = MakeKss(0x4000, code, 0x4000, 0x4100);
        var sv = Kss.Render(stopKss, 0, 120, 4, 60, 2);
        check("KSS ext I/O 41h stop → length = stop + 1 s", Math.Abs(sv.LengthSeconds - 3.0) < 0.1 && Rms(Render(sv, 1)) > 100, sv.LengthSeconds.ToString("0.00") + " s");
        // 되풀이 횟수: 60프레임마다 OUT (42h),n → 2번째 (2초) + 페이드 4초
        var loopCode = (byte[])code.Clone();
        // play: $C000 = 프레임 (60에서 0으로), $C001 = 초 → OUT (42h)
        new byte[] { 0x21, 0x00, 0xC0, 0x34, 0x7E, 0xFE, 60, 0x20, 0x04, 0x36, 0x00, 0x23, 0x34, 0x3A, 0x01, 0xC0, 0xD3, 0x42, 0xC9 }.CopyTo(loopCode, 0x100);
        var lv = Kss.Render(MakeKss(0x4000, loopCode, 0x4000, 0x4100), 0, 120, 4, 60, 2);
        check("KSS ext I/O 42h loop count 2 → length = loop + fade", Math.Abs(lv.LengthSeconds - 6.0) < 0.2, lv.LengthSeconds.ToString("0.00") + " s");
        var nv = Kss.Render(MakeKss(0x4000, code.Take(0x100).Concat(new byte[] { 0xC9 }).ToArray(), 0x4000, 0x4100), 0, 3, 1, 10, 2);
        check("KSS ext I/O: nothing reported → given length", Math.Abs(nv.LengthSeconds - 3.0) < 0.05, nv.LengthSeconds.ToString("0.00") + " s");

        // 16KB 뱅크 (포트 FEh): 뱅크 밖 값 = 본 RAM 쪽 2로 돌아감 (libkss). 본 RAM 8000h = 55h, 뱅크 1 = AAh → PSG R0 = AAh, R1 = 55h
        var bcode = new byte[0x101];
        new byte[] { 0xAF, 0xD3, 0xFE, 0x3E, 0x55, 0x32, 0x00, 0x80, 0x3E, 0x01, 0xD3, 0xFE, 0x3A, 0x00, 0x80, 0x47, 0xAF, 0xD3, 0xFE, 0x3A, 0x00, 0x80, 0x4F,
            0x3E, 0x00, 0xD3, 0xA0, 0x78, 0xD3, 0xA1, 0x3E, 0x01, 0xD3, 0xA0, 0x79, 0xD3, 0xA1, 0xC9 }.CopyTo(bcode, 0);
        bcode[0x100] = 0xC9;
        var bk = MakeKss(0x4000, bcode, 0x4000, 0x4100).Concat(Enumerable.Repeat((byte)0xAA, 0x4000)).ToArray();
        bk[0x0C] = 1; bk[0x0D] = 1;
        var bv = Kss.Render(bk, 0, 0.5, 0);
        int r0 = -1, r1 = -1;
        for (int p = bv.DataOffset; p < bv.DataEnd; p += Math.Max(1, VgmFormat.CommandLength(bv.Data, p)))
            if (bv.Data[p] == 0xA0) { if (bv.Data[p + 1] == 0) r0 = bv.Data[p + 2]; else if (bv.Data[p + 1] == 1) r1 = bv.Data[p + 2]; }
        check("KSS 16K bank: out-of-range FEh value → main RAM page 2 back (libkss)", r0 == 0xAA && r1 == 0x55, "R0 " + r0.ToString("X") + " R1 " + r1.ToString("X"));

        check("KSS drivers: ChipSongs knows .mgs .bgm .mpk .opx .mbm", new[] { ".mgs", ".bgm", ".mpk", ".opx", ".mbm" }.All(e => ChipSongs.Extensions.Contains(e)), "");
        var hb = KssDrivers.ParseCHeader("/* MGSDRV 0x99 */\n0xc3,0x9d, // 0x11\n0x18,0x4D\n");
        check("KSS drivers: C header parse skips comments", hb.Length == 4 && hb[0] == 0xC3 && hb[3] == 0x4D, string.Join(" ", hb.Select(x => x.ToString("X2"))));

        // 드라이버 없으면 알기 쉬운 오류
        var saved = KssDrivers.Folders.ToList();
        KssDrivers.Folders.Clear();
        KssDrivers.Folders.Add(Path.Combine(Path.GetTempPath(), "fmopl_no_such_dir"));
        bool missing = false;
        try { KssDrivers.Mgs(System.Text.Encoding.ASCII.GetBytes("MGS314\r\n\x1aNo driver\r\n".PadRight(64, '\0'))); }
        catch (FileNotFoundException e) { missing = e.Message.Contains("mgsdrv"); }
        check("KSS drivers: missing driver → FileNotFoundException naming the file", missing, "");
        KssDrivers.Folders.Clear();
        KssDrivers.Folders.AddRange(saved);

        // 목록 제목은 드라이버 없이 머리말에서 (돌리지 않음)
        string tmg = Path.Combine(Path.GetTempPath(), "fmopl_title_test.mgs");
        File.WriteAllBytes(tmg, System.Text.Encoding.ASCII.GetBytes("MGS314\r\nQuick\tTitle\r\n\x1a".PadRight(64, '\0')));
        try { check("MGS: ChipSongs.Title from header (no driver run)", ChipSongs.Title(tmg) == "Quick Title", ChipSongs.Title(tmg)); }
        finally { File.Delete(tmg); }

        // libkss kss-drivers 헤더 (modizer 참고 소스가 있으면)
        string inc = SopTests.FindDir("_incoming");
        string drvDir = inc == null ? null : Path.Combine(inc, "modizer-master", "libs", "libkss", "libkss", "modules", "drivers");
        if (drvDir == null || !Directory.Exists(drvDir)) { Console.WriteLine("SKIP  KSS drivers from libkss headers (_incoming/modizer-master not found)"); return; }
        KssDrivers.Folders.Insert(0, drvDir);
        try
        {
            var mgsdrv = KssDrivers.Find(KssDrivers.Driver.Mgsdrv);
            check("KSS drivers: mgsdrv.h → MGSDRV.COM bytes", mgsdrv != null && mgsdrv.Length > 0x1000 && System.Text.Encoding.ASCII.GetString(mgsdrv, 3, 6) == "MGSDRV", mgsdrv == null ? "null" : mgsdrv.Length.ToString());
            var all = Enum.GetValues(typeof(KssDrivers.Driver)).Cast<KssDrivers.Driver>().Select(d => (d, b: KssDrivers.Find(d))).ToList();
            check("KSS drivers: all 6 headers found", all.All(x => x.b != null && x.b.Length > 0x800), string.Join(", ", all.Select(x => x.d + " " + (x.b?.Length ?? 0))));
            var fake = new byte[0x400];
            System.Text.Encoding.ASCII.GetBytes("MGS314\r\nTest\tTitle\r\n\x1a").CopyTo(fake, 0);
            var c = KssDrivers.Mgs(fake);
            var h = Kss.ReadHeader(c.Kss);
            check("MGS → KSS layout (load 200h, init 8000h, play 8100h, MGSDRV+0Dh at 6000h)", h.LoadAddr == 0x200 && h.InitAddr == 0x8000 && h.PlayAddr == 0x8100 && c.Kss[0x20 + 0x6000 - 0x200] == mgsdrv[0x0D] && c.Title == "Test Title" && h.FmPac,
                c.Title + " / " + c.Format);
            var t0 = System.Diagnostics.Stopwatch.StartNew();
            var v = Kss.Render(c.Kss, 0, 2, 1, 10, 2);   // 잘못된 곡 자료: 멈추지 않고 끝나기만
            check("MGS → KSS: driver runs (bad song data, no hang)", v.LengthSeconds > 0.5 && t0.ElapsedMilliseconds < 20000, v.LengthSeconds.ToString("0.0") + " s, " + t0.ElapsedMilliseconds + " ms");
            var mp = new byte[0x200];
            System.Text.Encoding.ASCII.GetBytes("MPK106\r\nSong\r\nComposer X\r\nArr Y\r\nMemo\r\n").CopyTo(mp, 0);
            var mc = KssDrivers.Mpk(mp);
            var mh = Kss.ReadHeader(mc.Kss);
            check("MPK 1.06 → KSS (driver 4000h, song 200h patched into init)", mc.Driver == KssDrivers.Driver.Mpk106 && mh.InitAddr == 0x6000 && mc.Kss[0x20 + 0x6000 - 0x200 + 14] == 0x00 && mc.Kss[0x20 + 0x6000 - 0x200 + 15] == 0x02 && mc.Title == "Song" && mc.Extra.Contains("Composer X"),
                mc.Title + " | " + mc.Extra);
            var opx = new byte[0x200];
            System.Text.Encoding.ASCII.GetBytes("OPX Title".PadRight(53)).CopyTo(opx, 0);
            opx[0x7D] = 0x1A;
            var oc = KssDrivers.Opx(opx);
            check("OPX → KSS (driver 100h, OPLL tag 401Ch, FMTONE 4C00h)", oc.Title == "OPX Title" && System.Text.Encoding.ASCII.GetString(oc.Kss, 0x20 + 0x401C - 0x100, 4) == "OPLL" && oc.Kss[0x20 + 0x4C00 - 0x100] == 0x3A, oc.Title);

            // MBM (mbm2kss.c): 틀 3E00h · 드라이버 4000h (머리 16바이트 고침) · 곡 = 뱅크 6, MBK 있으면 표본 = 뱅크 4 · 5
            var mbm = new byte[0x400];
            System.Text.Encoding.ASCII.GetBytes("MBM Test Song".PadRight(0x28)).CopyTo(mbm, 0xCF);
            System.Text.Encoding.ASCII.GetBytes("TESTKIT ").CopyTo(mbm, 0x140);
            var bc = KssDrivers.Mbm(mbm, null);
            var bh = Kss.ReadHeader(bc.Kss);
            int drvAt = 0x20 + 0x200;
            check("MBM → KSS (load 3E00h, init 3E40h, play FD9Fh, bank 6 × 1, MSX-AUDIO + MUSIC, MBKLOAD = RET)", bh.LoadAddr == 0x3E00 && bh.InitAddr == 0x3E40 && bh.PlayAddr == 0xFD9F && bh.FirstBank == 6 && bh.BankCount == 1 && bh.MsxAudio && bh.FmPac
                && bc.Kss[drvAt + 4] == 0xC3 && bc.Kss[drvAt + 8] == 0xC9 && bc.Kss[drvAt + 12] == 0xC3 && bc.Title == "MBM Test Song" && bc.Extra.Contains("TESTKIT"), bc.Title + " | " + bc.Extra);
            var bm = KssDrivers.Mbm(mbm, new byte[0x8038]);
            var bmh = Kss.ReadHeader(bm.Kss);
            check("MBM + MBK → banks 4..6, MBK header after driver, MBKLOAD = JP", bmh.FirstBank == 4 && bmh.BankCount == 3 && bm.Kss[drvAt + 8] == 0xC3 && bmh.LoadSize == bm.Kss[drvAt] + (bm.Kss[drvAt + 1] << 8) + 0x200 + 0x38, bmh.LoadSize.ToString("X"));
            var t1 = System.Diagnostics.Stopwatch.StartNew();
            var mv = Kss.Render(bm.Kss, 0, 2, 1, 10, 2);
            check("MBM → KSS: MBR143 runs (empty song, no hang)", mv.LengthSeconds > 0.5 && t1.ElapsedMilliseconds < 20000, mv.LengthSeconds.ToString("0.0") + " s, " + t1.ElapsedMilliseconds + " ms, Y8950 " + mv.Y8950Clock);
            string mdir = Path.Combine(Path.GetTempPath(), "fmopl_mbm_test");
            Directory.CreateDirectory(mdir);
            try
            {
                File.WriteAllBytes(Path.Combine(mdir, "song.mbm"), mbm);
                File.WriteAllBytes(Path.Combine(mdir, "testkit.MBK"), new byte[] { 1, 2, 3 });
                var fm = KssDrivers.FindMbk(Path.Combine(mdir, "song.mbm"), mbm);
                check("MBM: MBK found by header name (case-insensitive)", fm != null && fm.Length == 3, "");
                File.WriteAllBytes(Path.Combine(mdir, "SONG.mbk"), new byte[] { 9 });
                fm = KssDrivers.FindMbk(Path.Combine(mdir, "song.mbm"), mbm);
                check("MBM: same-name MBK comes first", fm != null && fm.Length == 1, "");
                check("MBM: list title from header", ChipSongs.Title(Path.Combine(mdir, "song.mbm")) == "MBM Test Song", ChipSongs.Title(Path.Combine(mdir, "song.mbm")));
            }
            finally { Directory.Delete(mdir, true); }
        }
        finally { KssDrivers.Folders.Remove(drvDir); }
    }

    // ------------------------------------------------------------ M1-5 SGC

    internal static byte[] MakeSgc(int system, int load, byte[] data, int init, int play, int songs = 1, int firstSfx = 0, int lastSfx = 0, bool pal = false, byte[] mapper = null)
    {
        var d = new byte[0xA0 + data.Length];
        System.Text.Encoding.ASCII.GetBytes("SGC\x1a").CopyTo(d, 0);
        d[4] = 1; d[5] = (byte)(pal ? 1 : 0);
        d[8] = (byte)load; d[9] = (byte)(load >> 8); d[0x0A] = (byte)init; d[0x0B] = (byte)(init >> 8);
        d[0x0C] = (byte)play; d[0x0D] = (byte)(play >> 8); d[0x0E] = 0xF0; d[0x0F] = 0xDF;
        (mapper ?? new byte[] { 0, 0, 1, 2 }).CopyTo(d, 0x20);
        d[0x25] = (byte)songs; d[0x26] = (byte)firstSfx; d[0x27] = (byte)lastSfx; d[0x28] = (byte)system;
        System.Text.Encoding.ASCII.GetBytes("SGC Test").CopyTo(d, 0x40);
        System.Text.Encoding.ASCII.GetBytes("Tester").CopyTo(d, 0x60);
        data.CopyTo(d, 0xA0);
        return d;
    }

    private static int CountSn(VgmSong v, int mask, int value)
    {
        int n = 0;
        for (int p = v.DataOffset; p < v.DataEnd; p += Math.Max(1, VgmFormat.CommandLength(v.Data, p)))
            if (v.Data[p] == 0x50 && (v.Data[p + 1] & mask) == value) n++;
        return n;
    }

    private static void SgcTest(Action<string, bool, string> check)
    {
        // SMS: 0400h init = 톤 0 주기 0FEh · 음량 최대, GG 스테레오 (포트 06h) · FM 유닛 (F0h/F1h)도 써 봄 / 0420h play = $C000을 늘려 톤 0 낮은 4비트로
        var code = new byte[0x40];
        new byte[]
        {
            0x3E, 0x8E, 0xD3, 0x7F, 0x3E, 0x0F, 0xD3, 0x7F, 0x3E, 0x90, 0xD3, 0x7F,   // 톤 0
            0x3E, 0xF0, 0xD3, 0x06,                                                   // GG 스테레오 (SMS면 무시)
            0x3E, 0x30, 0xD3, 0xF0, 0x3E, 0x10, 0xD3, 0xF1,                           // FM 유닛 레지스터 30h
            0xC9,
        }.CopyTo(code, 0);
        new byte[] { 0x3A, 0x00, 0xC0, 0x3C, 0x32, 0x00, 0xC0, 0xE6, 0x0F, 0xF6, 0x80, 0xD3, 0x7F, 0xC9 }.CopyTo(code, 0x20);
        var sms = MakeSgc(0, 0x400, code, 0x400, 0x420, 3, 3, 4);
        var h = Sgc.ReadHeader(sms);
        var tr = Sgc.Tracks(h, "x");
        check("SGC: header (SMS, songs 3 + SFX 3~4)", h.System == 0 && h.Songs == 3 && h.FirstSfx == 3 && h.LastSfx == 4 && h.TotalSongs == 5 && tr.Count == 5 && tr[3].Song == 3 && tr[3].Title.Contains("SFX") && h.Title == "SGC Test", tr.Count + " " + h.Title);
        var v = Sgc.Render(sms, 0, 1, 0);
        int plays = CountSn(v, 0xF0, 0x80);
        check("SGC SMS: play each NTSC frame (≈ 60 / s) → SN76489 VGM", plays >= 59 && plays <= 63 && v.Sn76489Clock == Sgc.CpuClock && v.SnFeedback == 9 && v.SnWidth == 16, plays + " tone writes, fb " + v.SnFeedback + " w " + v.SnWidth);
        check("SGC SMS: FM unit → YM2413, GG stereo port ignored", v.Ym2413Clock > 0 && !HasCmd(v, 0x4F), v.ChipSummary);
        check("SGC SMS: sounds", Rms(Render(v, 0.5)) > 200, Rms(Render(v, 0.5)).ToString("0"));
        int palPlays = CountSn(Sgc.Render(MakeSgc(0, 0x400, code, 0x400, 0x420, pal: true), 0, 1, 0), 0xF0, 0x80);
        check("SGC PAL: ≈ 50 plays / s", palPlays >= 49 && palPlays <= 53, palPlays.ToString());

        // GG: 스테레오 포트 → VGM 4Fh, FM 유닛 없음
        var gg = Sgc.Render(MakeSgc(1, 0x400, code, 0x400, 0x420), 0, 0.5, 0);
        check("SGC GG: stereo 06h → VGM 4Fh, no FM", HasCmd(gg, 0x4F) && gg.Ym2413Clock == 0, gg.ChipSummary);

        // 뱅크: play 코드를 뱅크 3 (파일 안 0xC000)에 두고 init에서 FFFFh = 3으로 8000h에 비춤
        var big = new byte[0x10000 - 0x400];
        new byte[] { 0x3E, 0x03, 0x32, 0xFF, 0xFF, 0x3E, 0x90, 0xD3, 0x7F, 0xC9 }.CopyTo(big, 0);          // init: FFFFh = 3, 음량
        new byte[] { 0x3A, 0x00, 0xC0, 0x3C, 0x32, 0x00, 0xC0, 0xE6, 0x0F, 0xF6, 0x80, 0xD3, 0x7F, 0xC9 }.CopyTo(big, 0xC000 - 0x400);   // 뱅크 3 처음 = 8000h
        int bp = CountSn(Sgc.Render(MakeSgc(0, 0x400, big, 0x400, 0x8000), 0, 1, 0), 0xF0, 0x80);
        check("SGC SMS: mapper FFFFh switches 8000h bank (play in bank 3)", bp >= 59 && bp <= 63, bp.ToString());

        // 콜레코비전: 8000h에 코드, 포트 FFh = SN76489, RAM 7000h
        var cvc = new byte[0x40];
        new byte[] { 0x3E, 0x90, 0xD3, 0xFF, 0xC9 }.CopyTo(cvc, 0);
        new byte[] { 0x3A, 0x00, 0x70, 0x3C, 0x32, 0x00, 0x70, 0xE6, 0x0F, 0xF6, 0x80, 0xD3, 0xFF, 0xC9 }.CopyTo(cvc, 0x20);
        var cvd = MakeSgc(2, 0x8000, cvc, 0x8000, 0x8020);
        cvd[0x0E] = 0xF0; cvd[0x0F] = 0x73;   // 스택 73F0h
        var cv = Sgc.Render(cvd, 0, 1, 0);
        int cp = CountSn(cv, 0xF0, 0x80);
        check("SGC ColecoVision: ROM 8000h, RAM 6000h, port FFh, SN76489AN noise", cp >= 59 && cp <= 63 && cv.SnFeedback == 3 && cv.SnWidth == 15, cp + " fb " + cv.SnFeedback);

        string tmp = Path.Combine(Path.GetTempPath(), "fmopl_sgc_test.sgc");
        File.WriteAllBytes(tmp, sms);
        try
        {
            var list = ChipSongs.Tracks(tmp);
            var lv = ChipSongs.Load(list[1].path);
            check("SGC: ChipSongs 5 tracks (3 songs + 2 SFX), load song 2", list.Count == 5 && lv.SourceFormat.StartsWith("SGC Sega Master System · 곡 2") && lv.GameEn == "SGC Test", list.Count + " " + lv.SourceFormat);
        }
        finally { File.Delete(tmp); }
    }

    private static bool HasCmd(VgmSong v, int cmd)
    {
        for (int p = v.DataOffset; p < v.DataEnd; p += Math.Max(1, VgmFormat.CommandLength(v.Data, p)))
            if (v.Data[p] == cmd) return true;
        return false;
    }

    // ------------------------------------------------------------ M1-6 LHA · YM · VTX · PSG

    /// <summary>LHA 단계 0 머리말 + 자료 (방식 그대로, 압축 안 함이면 -lh0-).</summary>
    internal static byte[] MakeLha0(string name, byte[] data, string method = "-lh0-", int original = -1, byte[] packed = null)
    {
        packed ??= data;
        var nb = System.Text.Encoding.ASCII.GetBytes(name);
        int hsize = 22 + nb.Length + 2 - 2;
        var h = new List<byte> { (byte)hsize, 0 };
        h.AddRange(System.Text.Encoding.ASCII.GetBytes(method));
        h.AddRange(BitConverter.GetBytes(packed.Length));
        h.AddRange(BitConverter.GetBytes(original >= 0 ? original : data.Length));
        h.AddRange(new byte[4]); h.Add(0x20); h.Add(0);   // 시간 · 속성 · 단계 0
        h.Add((byte)nb.Length); h.AddRange(nb);
        h.AddRange(BitConverter.GetBytes((ushort)Lha.Crc16(data)));
        h.AddRange(packed);
        return h.ToArray();
    }

    /// <summary>LHA 단계 2 머리말 (파일 이름 · 폴더 확장) + 자료 (-lh0-).</summary>
    internal static byte[] MakeLha2(string dir, string name, byte[] data)
    {
        var nameB = System.Text.Encoding.ASCII.GetBytes(name);
        var dirB = System.Text.Encoding.ASCII.GetBytes(dir).Concat(new byte[] { 0xFF }).ToArray();
        // 확장 1: 파일 이름, 확장 2: 폴더 (각각 종류 1 + 자료 + 다음 크기 2)
        int s1 = 1 + nameB.Length + 2, s2 = 1 + dirB.Length + 2;
        var h = new List<byte>();
        int total = 26 + s1 + s2;
        h.AddRange(BitConverter.GetBytes((ushort)total));
        h.AddRange(System.Text.Encoding.ASCII.GetBytes("-lh0-"));
        h.AddRange(BitConverter.GetBytes(data.Length)); h.AddRange(BitConverter.GetBytes(data.Length));
        h.AddRange(BitConverter.GetBytes(0)); h.Add(0x20); h.Add(2);
        h.AddRange(BitConverter.GetBytes((ushort)Lha.Crc16(data))); h.Add((byte)'U');
        h.AddRange(BitConverter.GetBytes((ushort)s1));
        h.Add(0x01); h.AddRange(nameB); h.AddRange(BitConverter.GetBytes((ushort)s2));
        h.Add(0x02); h.AddRange(dirB); h.AddRange(BitConverter.GetBytes((ushort)0));
        h.AddRange(data);
        return h.ToArray();
    }

    /// <summary>YM3 (레지스터 14개 평면): 채널 A 순음, frames 프레임.</summary>
    private static byte[] MakeYm3(int frames, bool loop = false, int loopFrame = 0)
    {
        var d = new List<byte>(System.Text.Encoding.ASCII.GetBytes(loop ? "YM3b" : "YM3!"));
        var planes = new byte[14 * frames];
        for (int f = 0; f < frames; f++)
        {
            planes[0 * frames + f] = (byte)(0x80 + (f & 0x3F));   // R0 (프레임마다 바뀜)
            planes[7 * frames + f] = 0x3E;                         // 톤 A만
            planes[8 * frames + f] = 0x0F;                         // 음량 A
            planes[13 * frames + f] = 0xFF;                        // 엔벨로프 그대로
        }
        d.AddRange(planes);
        if (loop) d.AddRange(BitConverter.GetBytes(loopFrame));
        return d.ToArray();
    }

    private static int CountAy(VgmSong v, int reg)
    {
        int n = 0;
        for (int p = v.DataOffset; p < v.DataEnd; p += Math.Max(1, VgmFormat.CommandLength(v.Data, p)))
            if (v.Data[p] == 0xA0 && v.Data[p + 1] == reg) n++;
        return n;
    }

    /// <summary>YM5 / YM6 곡 (프레임 순서, 50Hz · 2MHz · 되돌이 0). regsOf(f) = 프레임 f의 레지스터 16개.</summary>
    private static byte[] MakeYm56(string id, int frames, Func<int, int[]> regsOf, byte[][] drums, bool drum4Bit)
    {
        var y = new List<byte>(System.Text.Encoding.ASCII.GetBytes(id + "LeOnArD!"));
        void Be32(long x) { y.Add((byte)(x >> 24)); y.Add((byte)(x >> 16)); y.Add((byte)(x >> 8)); y.Add((byte)x); }
        void Be16(int x) { y.Add((byte)(x >> 8)); y.Add((byte)x); }
        Be32(frames); Be32(drum4Bit ? 4 : 0); Be16(drums.Length); Be32(2000000); Be16(50); Be32(0); Be16(0);
        foreach (var dr in drums) { Be32(dr.Length); y.AddRange(dr); }
        y.AddRange(System.Text.Encoding.ASCII.GetBytes("Fx\0\0\0"));
        for (int f = 0; f < frames; f++) { var r = regsOf(f); for (int k = 0; k < 16; k++) y.Add((byte)r[k]); }
        y.AddRange(System.Text.Encoding.ASCII.GetBytes("End!"));
        return y.ToArray();
    }

    private static List<(long t, int reg, int val)> AyWrites(VgmSong v)
    {
        var l = new List<(long, int, int)>();
        long t = 0;
        for (int p = v.DataOffset; p < v.DataEnd; p += Math.Max(1, VgmFormat.CommandLength(v.Data, p)))
        {
            byte c = v.Data[p];
            if (c == 0xA0) l.Add((t, v.Data[p + 1], v.Data[p + 2]));
            else if (c == 0x61) t += v.Data[p + 1] | (v.Data[p + 2] << 8);
            else if (c == 0x62) t += 735;
            else if (c == 0x63) t += 882;
            else if (c >= 0x70 && c <= 0x7F) t += (c & 15) + 1;
        }
        return l;
    }

    private static void YmEffectTest(Action<string, bool, string> check)
    {
        // YM6: 효과 1 = SID 채널 A (R6 분주 1 = 4, R14 123 → 4,995Hz), 효과 2 = 디지드럼 채널 B (프레임 0만, R8 분주 2 = 10, R15 20 → 12,288Hz, 표본 0 = 15 · 0 200개, 4비트)
        var drum = new byte[200];
        for (int i = 0; i < drum.Length; i++) drum[i] = (byte)(i % 2 == 0 ? 15 : 0);
        var y6 = MakeYm56("YM6!", 50, f => { var r = new int[16]; r[0] = 0x80; r[2] = 0x90; r[7] = 0x38; r[8] = 0x0C | (2 << 5); r[9] = 0; r[13] = 0xFF;
            r[1] = 0x10; r[6] = 1 << 5; r[14] = 123; if (f == 0) { r[3] = 0x60; r[15] = 20; } return r; }, new[] { drum }, true);
        var d6 = AyDumpFormats.ReadYm(y6);
        var v6 = AyDumpFormats.ToVgm(d6);
        var w6 = AyWrites(v6);
        int sidWrites = w6.Count(x => x.reg == 8);
        var r9 = w6.Where(x => x.reg == 9).ToList();
        var r7 = w6.Where(x => x.reg == 7).Select(x => x.val).ToList();
        check("YM6: digidrum read (1 × 200, 4-bit), effect version 6", d6.EffectVersion == 6 && d6.Drums.Count == 1 && d6.Drums[0].Length == 200 && d6.Drum4Bit, d6.Drums.Count + " " + d6.EffectVersion);
        check("YM6 SID voice A: R8 toggles 12 ↔ 0 at timer rate (≈ 4,995 / s)", Math.Abs(sidWrites - 4995) < 120 && w6.Where(x => x.reg == 8).All(x => x.val == 12 || x.val == 0), sidWrites + " writes");
        long drumEnd = r9.Count > 0 ? r9.Max(x => x.t) : 0;
        check("YM6 digidrum voice B: R9 = sample levels at 12,288 Hz (200 samples ≈ 718 samples long), tone + noise off (R7 | 12h) then back",
            r9.Count(x => x.val == 15) >= 90 && r9.Count(x => x.val == 0) >= 90 && drumEnd > 650 && drumEnd < 800 && r7.Contains(0x38 | 0x12) && r7.Last() == 0x38,
            "R9 " + r9.Count + " writes, last at " + drumEnd + ", R7 " + string.Join(",", r7.Distinct().Select(x => x.ToString("X2"))));
        check("YM6 effects: length unchanged (1 s)", Math.Abs(v6.LengthSeconds - 1.0) < 0.01, v6.LengthSeconds.ToString("0.000"));

        // YM6 Sync-Buzzer: 효과 1 종류 3 채널 A (R14 246 → 2,497Hz), 모양 = R8 아래 4비트 (0Eh)
        var yb = MakeYm56("YM6!", 25, f => { var r = new int[16]; r[0] = 0x20; r[7] = 0x3E; r[8] = 0x1E; r[11] = 0x40; r[13] = f == 0 ? 0x0E : 0xFF; r[1] = 0xD0; r[6] = 1 << 5; r[14] = 246; return r; }, new byte[0][], false);
        var wb = AyWrites(AyDumpFormats.ToVgm(AyDumpFormats.ReadYm(yb)));
        int r13 = wb.Count(x => x.reg == 13);
        check("YM6 Sync-Buzzer: R13 rewritten at timer rate (≈ 1,248 in 0.5 s), shape 0Eh", Math.Abs(r13 - 1249) < 40 && wb.Where(x => x.reg == 13).All(x => x.val == 0x0E), r13 + " writes");

        // YM5: R1 bit4~5 = SID 채널 B (R6 분주 3 = 16, R14 100 → 1,536Hz), R3 bit4~5 = 디지드럼 (8비트 표본 → 가까운 4비트 음량)
        var d8 = new byte[100];
        for (int i = 0; i < d8.Length; i++) d8[i] = (byte)(i < 50 ? 255 : 0);
        var y5 = MakeYm56("YM5!", 50, f => { var r = new int[16]; r[7] = 0x38; r[9] = 0x0A; r[13] = 0xFF; r[1] = 0x20; r[6] = 3 << 5; r[14] = 100;
            r[10] = 0; if (f == 10) { r[3] = 0x30; r[8] = 1 << 5; r[15] = 40; } return r; }, new[] { d8 }, false);
        var w5 = AyWrites(AyDumpFormats.ToVgm(AyDumpFormats.ReadYm(y5)));
        int sid5 = w5.Count(x => x.reg == 9);
        var r10 = w5.Where(x => x.reg == 10).Select(x => x.val).ToList();
        check("YM5 SID voice B ≈ 1,536 / s, digidrum voice C 8-bit → volume 15 then 0", Math.Abs(sid5 - 1536) < 100 && r10.Contains(15) && r10.Contains(0) && w5.Any(x => x.reg == 7 && x.val == (0x38 | 0x24)),
            sid5 + " SID writes, R10 " + string.Join(",", r10.Distinct()));
    }

    private static void LhaYmTest(Action<string, bool, string> check)
    {
        // LHA 단계 0 (-lh0-)으로 감싼 YM3
        var ym3 = MakeYm3(100);
        var wrapped = MakeLha0("song.bin", ym3);
        var e0 = Lha.ReadEntries(wrapped);
        check("LHA level 0: entry name / method / CRC", e0.Count == 1 && e0[0].Name == "song.bin" && e0[0].Method == "-lh0-" && Lha.Crc16(Lha.Extract(wrapped, e0[0])) == e0[0].Crc, e0.Count > 0 ? e0[0].Name : "none");
        var d = AyDumpFormats.ReadYm(wrapped);
        check("YM3 in LHA: 100 frames, 2 MHz, 50 Hz, planar regs", d.Frames == 100 && d.Clock == 2000000 && d.FrameHz == 50 && d.Regs[16 * 5 + 0] == 0x85 && d.Regs[16 * 5 + 7] == 0x3E, d.Frames + " " + d.Format);
        var v = AyDumpFormats.ToVgm(d, "x");
        check("YM3 → VGM: 2 s, R0 every frame, R13 FFh never written, YM2149", Math.Abs(v.LengthSeconds - 2.0) < 0.01 && CountAy(v, 0) == 100 && CountAy(v, 13) == 0 && CountAy(v, 7) == 1 && v.AyClock == 2000000 && v.AyType == 0x10, v.LengthSeconds.ToString("0.00") + " s, R0 " + CountAy(v, 0) + ", R13 " + CountAy(v, 13));
        check("YM3 → VGM: sounds", Rms(Render(v, 0.5)) > 200, Rms(Render(v, 0.5)).ToString("0"));
        var lb = AyDumpFormats.ToVgm(AyDumpFormats.ReadYm(MakeYm3(100, true, 50)));
        check("YM3b: loop frame 50 → loop 1 s", Math.Abs(lb.LoopSamples - 44100) < 2, lb.LoopSamples.ToString());

        // YM5 (평면 아님 · 평면) + 제목 · 효과 비트 지움
        foreach (bool planar in new[] { false, true })
        {
            var y = new List<byte>(System.Text.Encoding.ASCII.GetBytes("YM5!LeOnArD!"));
            void Be32(long x) { y.Add((byte)(x >> 24)); y.Add((byte)(x >> 16)); y.Add((byte)(x >> 8)); y.Add((byte)x); }
            void Be16(int x) { y.Add((byte)(x >> 8)); y.Add((byte)x); }
            const int frames = 60;
            Be32(frames); Be32(planar ? 1 : 0); Be16(0); Be32(1773400); Be16(60); Be32(10); Be16(0);
            y.AddRange(System.Text.Encoding.ASCII.GetBytes("Ym Title\0Ym Author\0Comment\0"));
            var regs = new byte[frames * 16];
            for (int f = 0; f < frames; f++)
            {
                int[] r = new int[16];
                r[0] = 0x40 + f; r[1] = 0x30 | 1; r[7] = 0x3E; r[8] = 0x0F | 0xE0; r[13] = f == 0 ? 0x08 : 0xFF;
                for (int k = 0; k < 16; k++) { if (planar) regs[k * frames + f] = (byte)r[k]; else regs[f * 16 + k] = (byte)r[k]; }
            }
            y.AddRange(regs);
            y.AddRange(System.Text.Encoding.ASCII.GetBytes("End!"));
            var yd = AyDumpFormats.ReadYm(y.ToArray());
            var yv = AyDumpFormats.ToVgm(yd);
            check("YM5 " + (planar ? "planar" : "frame order") + ": header (clock, 60 Hz, loop 10, title), R13 once, effect bits cleared",
                yd.Frames == 60 && yd.Clock == 1773400 && yd.FrameHz == 60 && yd.LoopFrame == 10 && yd.Title == "Ym Title" && yd.Author == "Ym Author" && yv.TitleEn == "Ym Title" && CountAy(yv, 13) == 1 && Math.Abs(yv.LengthSeconds - 1.0) < 0.01
                && yd.Regs[16 * 3 + 0] == 0x43 && FirstAy(yv, 1) == 0x01 && FirstAy(yv, 8) == 0x0F,
                yd.Frames + " " + yd.Title + " R1 " + FirstAy(yv, 1).ToString("X2") + " R8 " + FirstAy(yv, 8).ToString("X2"));
        }

        YmEffectTest(check);

        // PSG (ZX): 프레임 3개 + FEh 1 (= 4 프레임) + FDh
        var psg = new List<byte>(System.Text.Encoding.ASCII.GetBytes("PSG\x1a")); psg.AddRange(new byte[12]);
        psg.AddRange(new byte[] { 0x07, 0x3E, 0x08, 0x0F, 0x00, 0x50, 0xFF, 0x00, 0x51, 0xFF, 0xFF, 0xFE, 0x01, 0x00, 0x52, 0xFF, 0xFD });
        var pd = AyDumpFormats.ReadPsg(psg.ToArray());
        var pv = AyDumpFormats.ToVgm(pd);
        check("PSG (ZX): FFh frames + FEh n×4, 1.7734 MHz", pd.Frames == 8 && pd.Clock == AyDumpFormats.ZxClock && Math.Abs(pv.LengthSeconds - 8 / 50.0) < 0.01 && CountAy(pv, 0) == 3, pd.Frames + " frames, R0 " + CountAy(pv, 0));

        // LHA 단계 2 (폴더 · 파일 이름 확장)
        var l2 = MakeLha2("sub", "inner.ym", ym3);
        var e2 = Lha.ReadEntries(l2);
        check("LHA level 2: dir + name extensions, -lh0- extract", e2.Count == 1 && e2[0].Name == "sub/inner.ym" && Lha.Extract(l2, e2[0]).SequenceEqual(ym3), e2.Count > 0 ? e2[0].Name : "none");

        // LZH 압축 폴더: ZipFolder.Extract가 풀어 곡이 보임
        string tmpLzh = Path.Combine(Path.GetTempPath(), "fmopl_lzh_test_" + Environment.ProcessId + ".lzh");
        File.WriteAllBytes(tmpLzh, MakeLha0("a.ym", ym3).Concat(MakeLha2("dir", "b.ym", ym3)).Concat(new byte[] { 0 }).ToArray());
        try
        {
            string dir = ZipFolder.Extract(tmpLzh);
            bool a = File.Exists(Path.Combine(dir, "a.ym")), b = File.Exists(Path.Combine(dir, "dir", "b.ym"));
            check("LZH folder: ZipFolder.Extract (level 0 + 2), IsArchive", a && b && ZipFolder.IsArchive(tmpLzh) && !ZipFolder.IsZip(tmpLzh) && ChipSongs.Load(Path.Combine(dir, "a.ym")).LengthSeconds > 1.9, a + " " + b);
        }
        finally { File.Delete(tmpLzh); }

        // -lh1- (v2.5.33): lhasa 시험 압축 파일 (LHarc 1.13 · 아미가 · OS/2 · 길이 0 ~ 2MB) 모든 항목 CRC
        string inc = SopTests.FindDir("_incoming");
        string lhasaDir = inc == null ? null : Path.Combine(inc, "modizer-master", "libs", "libzxtune", "libzxtune", "3rdparty", "lhasa", "test", "archives");
        if (lhasaDir != null && Directory.Exists(lhasaDir))
        {
            var lh1Files = new[] { "lengths/lh1-0.lzh", "lengths/lh1-1.lzh", "lengths/lh1-64k.lzh", "lengths/lh1-1m.lzh", "lengths/lh1-2m.lzh", "lharc113/lh1.lzh", "lharc113/long.lzh", "lha_amiga_122/lh1.lzh", "lha_os2_208/lh1.lzh" };
            int n1 = 0, ok1 = 0; string bad1 = "";
            var t1 = System.Diagnostics.Stopwatch.StartNew();
            foreach (var rel in lh1Files)
            {
                string fp = Path.Combine(lhasaDir, rel.Replace('/', Path.DirectorySeparatorChar));
                if (!File.Exists(fp)) continue;
                var ab = File.ReadAllBytes(fp);
                foreach (var x in Lha.ReadEntries(ab).Where(x => !x.IsDirectory && x.Method == "-lh1-"))
                {
                    n1++;
                    try { var o = Lha.Extract(ab, x); if (o.Length == x.OriginalSize && Lha.Crc16(o) == x.Crc) ok1++; else bad1 += " " + rel + ":" + x.Name; }
                    catch (Exception ex) { bad1 += " " + rel + ":" + x.Name + " " + ex.Message; }
                }
            }
            check("LHA -lh1- (lhasa test archives): every entry CRC-16 ok", n1 >= 8 && ok1 == n1, ok1 + "/" + n1 + ", " + t1.ElapsedMilliseconds + " ms" + bad1);
        }
        else Console.WriteLine("SKIP  LHA -lh1- (lhasa test archives not found)");

        // 실제 LZH (lh5 등): 모든 항목 CRC
        string real = inc == null ? null : Directory.GetFiles(inc, "*.lzh", SearchOption.TopDirectoryOnly).Concat(Directory.Exists(Path.Combine(inc, "Hootarchive")) ? Directory.GetFiles(Path.Combine(inc, "Hootarchive"), "*.lzh") : new string[0]).FirstOrDefault();
        if (real == null) { Console.WriteLine("SKIP  LHA real archive (_incoming/**/*.lzh not found)"); return; }
        var rb = File.ReadAllBytes(real);
        var re = Lha.ReadEntries(rb).Where(x => !x.IsDirectory).ToList();
        int ok = 0; string bad = "";
        var methods = new HashSet<string>();
        foreach (var x in re)
        {
            methods.Add(x.Method);
            try { var o = Lha.Extract(rb, x); if (o.Length == x.OriginalSize && Lha.Crc16(o) == x.Crc) ok++; else bad = x.Name; }
            catch (Exception ex) { bad = x.Name + " " + ex.Message; }
        }
        check("LHA real " + Path.GetFileName(real) + ": every entry CRC-16 ok", re.Count > 0 && ok == re.Count, ok + "/" + re.Count + " (" + string.Join(",", methods) + ")" + (bad.Length > 0 ? " bad: " + bad : ""));

        // VTX: 실제 -lh5- 흐름을 머리말 없이 붙여 VTX로
        var lh5 = re.FirstOrDefault(x => x.Method == "-lh5-" && x.OriginalSize >= 14 * 10);
        if (lh5 == null) return;
        var vtx = new List<byte>(System.Text.Encoding.ASCII.GetBytes("ay"));
        vtx.Add(1); vtx.AddRange(BitConverter.GetBytes((ushort)0)); vtx.AddRange(BitConverter.GetBytes(1773400)); vtx.Add(50); vtx.AddRange(BitConverter.GetBytes((ushort)1994));
        vtx.AddRange(BitConverter.GetBytes((int)lh5.OriginalSize));
        vtx.AddRange(System.Text.Encoding.ASCII.GetBytes("Vtx Title\0Vtx Author\0Prog\0Tracker\0Comment\0"));
        vtx.AddRange(rb.Skip(lh5.DataOffset).Take((int)lh5.PackedSize));
        var vd = AyDumpFormats.ReadVtx(vtx.ToArray());
        check("VTX: header + raw -lh5- stream → frames = size / 14", vd.Frames == lh5.OriginalSize / 14 && vd.Title == "Vtx Title" && vd.Year == "1994" && vd.Clock == 1773400 && vd.Program.Contains("Tracker"), vd.Frames + " " + vd.Title);
    }

    private static int FirstAy(VgmSong v, int reg)
    {
        for (int p = v.DataOffset; p < v.DataEnd; p += Math.Max(1, VgmFormat.CommandLength(v.Data, p)))
            if (v.Data[p] == 0xA0 && v.Data[p + 1] == reg) return v.Data[p + 2];
        return -1;
    }

    // ------------------------------------------------------------ M1-7 PSF 컨테이너 · QSF

    /// <summary>PSF 파일: 판 바이트, zlib 프로그램, 태그.</summary>
    internal static byte[] MakePsf(int version, byte[] program, string tags)
    {
        var ms = new MemoryStream();
        using (var z = new System.IO.Compression.ZLibStream(ms, System.IO.Compression.CompressionLevel.Optimal, true)) z.Write(program);
        var comp = ms.ToArray();
        var f = new List<byte> { (byte)'P', (byte)'S', (byte)'F', (byte)version };
        f.AddRange(BitConverter.GetBytes(0)); f.AddRange(BitConverter.GetBytes(comp.Length)); f.AddRange(BitConverter.GetBytes(0));
        f.AddRange(comp);
        if (tags != null) f.AddRange(System.Text.Encoding.UTF8.GetBytes("[TAG]" + tags));
        return f.ToArray();
    }

    internal static byte[] QsfSection(string name, int start, byte[] data)
    {
        var o = new List<byte>(System.Text.Encoding.ASCII.GetBytes(name));
        o.AddRange(BitConverter.GetBytes(start)); o.AddRange(BitConverter.GetBytes(data.Length)); o.AddRange(data);
        return o.ToArray();
    }

    /// <summary>
    /// QSound 쓰는 작은 Z80 롬: LD SP · EI · JR $, 38h (IRQ 250Hz) = D000h/D001h에 1234h, D002h에 reg. 반환 = (롬, 명령 바이트 자리 표시).
    /// </summary>
    private static (byte[] rom, bool[] op) QsfProgram(int reg)
    {
        var rom = new byte[0x8000];
        var op = new bool[0x8000];
        int at = 0;
        void Emit(params (int b, bool isOp)[] bytes) { foreach (var x in bytes) { rom[at] = (byte)x.b; op[at] = x.isOp; at++; } }
        Emit((0x31, true), (0xF0, false), (0xFF, false), (0xFB, true), (0x18, true), (0xFE, false));
        at = 0x38;
        Emit((0x3E, true), (0x12, false), (0x32, true), (0x00, false), (0xD0, false),
             (0x3E, true), (0x34, false), (0x32, true), (0x01, false), (0xD0, false),
             (0x3E, true), (reg, false), (0x32, true), (0x02, false), (0xD0, false),
             (0xFB, true), (0xC9, true));
        return (rom, op);
    }

    private static void QsfTest(Action<string, bool, string> check)
    {
        check("PSF length tags: m:ss.sss · h:mm:ss · seconds", PsfFile.ParseLength("3:25.5") == 205.5 && PsfFile.ParseLength("1:02:03") == 3723 && PsfFile.ParseLength("95") == 95 && PsfFile.ParseLength("x") == 0, "");
        var tg = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        PsfFile.ParseTags("title=A\r\ncomment=line1\ncomment=line2\n bad line\nLength = 0:05\n", tg);
        check("PSF tags: case-insensitive, repeated lines joined", tg["TITLE"] == "A" && tg["comment"] == "line1\nline2" && tg["length"] == "0:05", string.Join("|", tg.Select(x => x.Key + "=" + x.Value)));

        string dir = Path.Combine(Path.GetTempPath(), "fmopl_qsf_test_" + Environment.ProcessId);
        Directory.CreateDirectory(dir);
        try
        {
            // 라이브러리: Z80 롬 (reg 05h) + 샘플 롬 / 미니: Z80 한 바이트만 고침 (reg → 06h) + 태그
            var (rom, _) = QsfProgram(0x05);
            var smp = new byte[0x1000]; for (int i = 0; i < smp.Length; i++) smp[i] = (byte)(i * 7);
            File.WriteAllBytes(Path.Combine(dir, "game.qsflib"), MakePsf(0x41, QsfSection("Z80", 0, rom).Concat(QsfSection("SMP", 0, smp)).ToArray(), "title=lib title\n"));
            var mini = QsfSection("Z80", 0x38 + 11, new byte[] { 0x06 });
            string miniPath = Path.Combine(dir, "song01.miniqsf");
            File.WriteAllBytes(miniPath, MakePsf(0x41, mini, "_lib=game.qsflib\ntitle=Song One\ngame=Test Game\nartist=Capcom\nlength=0:02\nfade=1\n"));
            var img = Qsf.Read(miniPath);
            check("QSF: _lib then mini (mini patches Z80), tags from mini", img.Parts == 2 && img.Z80.Length == 0x8000 && img.Z80[0x38 + 11] == 0x06 && img.Sample.Length == 0x1000 && img.Title == "Song One" && img.Seconds == 2 && img.Fade == 1,
                img.Parts + " parts, Z80 " + img.Z80.Length + ", title " + img.Title);
            var v = ChipSongs.Load(miniPath);
            int writes = 0, reg6 = 0;
            for (int p = v.DataOffset; p < v.DataEnd; p += Math.Max(1, VgmFormat.CommandLength(v.Data, p)))
                if (v.Data[p] == 0xC4) { writes++; if (v.Data[p + 3] == 0x06 && v.Data[p + 1] == 0x12 && v.Data[p + 2] == 0x34) reg6++; }
            check("QSF: Z80 IRQ 250 Hz → QSound C4h writes (reg from mini), length = length + fade, sample ROM block",
                Math.Abs(v.LengthSeconds - 3.0) < 0.02 && reg6 >= 740 && reg6 == writes && v.QsoundClock > 0 && v.TitleEn == "Song One" && v.SourceFormat.Contains("라이브러리 1"),
                v.LengthSeconds.ToString("0.00") + " s, writes " + writes + " (reg 06 " + reg6 + "), " + v.SourceFormat);
            check("QSF: list title from tags (no run)", ChipSongs.Title(miniPath) == "Song One", ChipSongs.Title(miniPath));

            // Kabuki KEY: 실제 열쇠로 명령 · 자료 바이트를 따로 암호화한 롬 → KEY 구역으로 풀려 같은 소리
            var k = HootCps2.Kabuki.Keys[0];
            var (plain, isOp) = QsfProgram(0x07);
            var enc = new byte[plain.Length];
            for (int a = 0; a < 0x100; a++)
            {
                int sel = isOp[a] ? (a + k.Addr) & 0xFFFF : ((a ^ 0x1FC0) + k.Addr + 1) & 0xFFFF;
                for (int b = 0; b < 256; b++) if (HootCps2.Kabuki.Byte(b, k, sel) == plain[a]) { enc[a] = (byte)b; break; }
            }
            var key = new byte[11];
            key[0] = (byte)(k.Swap1 >> 24); key[1] = (byte)(k.Swap1 >> 16); key[2] = (byte)(k.Swap1 >> 8); key[3] = (byte)k.Swap1;
            key[4] = (byte)(k.Swap2 >> 24); key[5] = (byte)(k.Swap2 >> 16); key[6] = (byte)(k.Swap2 >> 8); key[7] = (byte)k.Swap2;
            key[8] = (byte)(k.Addr >> 8); key[9] = (byte)k.Addr; key[10] = (byte)k.Xor;
            string encPath = Path.Combine(dir, "enc.qsf");
            File.WriteAllBytes(encPath, MakePsf(0x41, QsfSection("KEY", 0, key).Concat(QsfSection("Z80", 0, enc)).ToArray(), "length=0:01\nfade=0\n"));
            var ev = ChipSongs.Load(encPath);
            int ew = 0;
            for (int p = ev.DataOffset; p < ev.DataEnd; p += Math.Max(1, VgmFormat.CommandLength(ev.Data, p)))
                if (ev.Data[p] == 0xC4 && ev.Data[p + 3] == 0x07) ew++;
            check("QSF KEY (" + k.Name + "): big-endian swap / addr / xor → Kabuki decode runs the driver", ew >= 240 && ev.SourceFormat.Contains("Kabuki"), ew + " writes, " + ev.SourceFormat);

            // 잘못된 것: 판이 다른 라이브러리 · 없는 라이브러리
            File.WriteAllBytes(Path.Combine(dir, "psx.psflib"), MakePsf(0x01, new byte[16], null));
            File.WriteAllBytes(Path.Combine(dir, "badver.miniqsf"), MakePsf(0x41, mini, "_lib=psx.psflib\n"));
            File.WriteAllBytes(Path.Combine(dir, "nolib.miniqsf"), MakePsf(0x41, mini, "_lib=missing.qsflib\n"));
            bool badVer = false, noLib = false;
            try { Qsf.Read(Path.Combine(dir, "badver.miniqsf")); } catch (InvalidDataException) { badVer = true; }
            try { Qsf.Read(Path.Combine(dir, "nolib.miniqsf")); } catch (FileNotFoundException) { noLib = true; }
            check("PSF: other-version library / missing library rejected", badVer && noLib, badVer + " " + noLib);
        }
        finally { try { Directory.Delete(dir, true); } catch (Exception) { } }
    }

    // ------------------------------------------------------------ M2 AdPlug 형식 (testref 대조)

    internal static string AdPlugTestDir(string sub)
    {
        string inc = SopTests.FindDir("_incoming");
        string d = inc == null ? null : Path.Combine(inc, "modizer-master", "libs", "Adplug", "adplug-master", "test", sub);
        return d != null && Directory.Exists(d) ? d : null;
    }

    /// <summary>AdPlug test/testmus의 곡을 돌린 글 기록이 testref/*.ref와 줄마다 같은가 (다르면 첫 다른 줄).</summary>
    internal static void AdPlugRef(Action<string, bool, string> check, Func<OplPlayer> make, string file)
    {
        string mus = AdPlugTestDir("testmus"), refs = AdPlugTestDir("testref");
        if (mus == null || refs == null) { Console.WriteLine("SKIP  AdPlug ref " + file + " (_incoming/modizer-master AdPlug test folder not found)"); return; }
        string refPath = Path.Combine(refs, Path.GetFileNameWithoutExtension(file) + ".ref");
        var want = File.ReadAllText(refPath).Replace("\r\n", "\n").Split('\n');
        string got;
        try { got = AdPlugHost.Trace(make(), File.ReadAllBytes(Path.Combine(mus, file)), want.Length + 10); }
        catch (Exception e) { check("AdPlug ref " + file + ": same OPL writes as AdPlug", false, e.GetType().Name + ": " + e.Message); return; }
        var have = got.Split('\n');
        int n = Math.Min(want.Length, have.Length), diff = -1;
        for (int i = 0; i < n; i++) if (want[i] != have[i]) { diff = i; break; }
        if (diff < 0 && want.Length != have.Length) diff = n;
        check("AdPlug ref " + file + ": same OPL writes as AdPlug (" + (want.Length - 1) + " lines)", diff < 0,
            diff < 0 ? "" : "line " + (diff + 1) + ": want '" + (diff < want.Length ? want[diff] : "<end>") + "' got '" + (diff < have.Length ? have[diff] : "<end>") + "'");
    }

    private static void RadTest(Action<string, bool, string> check)
    {
        foreach (var f in new[] { "ALLOYRUN.RAD", "dystopia.rad", "canonind.rad" }) AdPlugRef(check, () => new RadPlayer(), f);
        check("RAD: ChipSongs knows .rad", ChipSongs.Extensions.Contains(".rad"), "");
        string mus = AdPlugTestDir("testmus");
        if (mus == null) return;
        foreach (var f in new[] { "ALLOYRUN.RAD", "dystopia.rad" })
        {
            var v = ChipSongs.Load(Path.Combine(mus, f));
            double r = Rms(Render(v, 3, 44100));
            check("RAD " + f + ": loads as VGM (OPL3), sounds", v.Ymf262Clock > 0 && v.LengthSeconds > 20 && r > 100, v.SourceFormat + ", " + v.LengthSeconds.ToString("0") + " s, rms " + r.ToString("0"));
        }
    }

    private static void D00Test(Action<string, bool, string> check)
    {
        foreach (var f in new[] { "VIB_VOL3.D00", "TheAlibi.d00" }) AdPlugRef(check, () => new D00Player(), f);
        check("D00: ChipSongs knows .d00", ChipSongs.Extensions.Contains(".d00"), "");
        string mus = AdPlugTestDir("testmus");
        if (mus == null) return;
        foreach (var f in new[] { "VIB_VOL3.D00", "TheAlibi.d00" })
        {
            string path = Path.Combine(mus, f);
            var list = ChipSongs.Tracks(path);
            var v = ChipSongs.Load(list[0].path);
            double r = Rms(Render(v, 3, 44100));
            check("D00 " + f + ": tracks, loads as VGM (OPL2), sounds", list.Count >= 1 && v.Ym3812Clock > 0 && v.LengthSeconds > 10 && r > 100,
                list.Count + " track(s) '" + list[0].title + "', " + v.SourceFormat + ", " + v.LengthSeconds.ToString("0") + " s, rms " + r.ToString("0"));
        }
    }

    private static void AdPlugSmallTest(Action<string, bool, string> check)
    {
        string mus = AdPlugTestDir("testmus");
        byte[] insts = mus != null && File.Exists(Path.Combine(mus, "insts.dat")) ? File.ReadAllBytes(Path.Combine(mus, "insts.dat")) : null;
        var cases = new (string file, Func<OplPlayer> make)[]
        {
            ("SATNIGHT.HSP", () => new HspPlayer()),
            ("PLAYMUS1.SNG", () => new SngPlayer()),
            ("TOCCATA.MAD", () => new MadPlayer()),
            ("menu.got", () => new GotPlayer()),
            ("opensong.got", () => new GotPlayer()),
            ("2001.MKJ", () => new MkjPlayer()),
            ("ARAB.BAM", () => new BamPlayer()),
            ("TU_BLESS.AMD", () => new AmdPlayer()),
            ("SCALES.SA2", () => new Sa2Player()),
            ("DEMO4.JBM", () => new JbmPlayer()),
            ("DTM-TRK1.DTM", () => new DtmPlayer()),
            ("BEGIN.KSM", () => new KsmPlayer { Insts = insts }),
        };
        foreach (var (file, make) in cases) AdPlugRef(check, make, file);
        check("AdPlug small formats: ChipSongs knows all 12 extensions", new[] { ".hsp", ".sng", ".mad", ".got", ".mtk", ".mkj", ".bam", ".amd", ".sa2", ".jbm", ".dtm", ".ksm" }.All(e => ChipSongs.Extensions.Contains(e)), "");
        if (mus == null) return;
        int ok = 0; var notes = new List<string>();
        foreach (var (file, _) in cases)
        {
            try
            {
                var v = ChipSongs.Load(Path.Combine(mus, file));
                double r = Rms(Render(v, 2, 22050));
                if (v.LengthSeconds > 1 && r > 50) ok++; else notes.Add(file + " " + v.LengthSeconds.ToString("0") + "s rms " + r.ToString("0"));
            }
            catch (Exception e) { notes.Add(file + " " + e.Message); }
        }
        check("AdPlug small formats: all 12 test songs load via ChipSongs and sound", ok == cases.Length, ok + "/" + cases.Length + (notes.Count > 0 ? " — " + string.Join("; ", notes) : ""));

        // MTK: AdPlug 시험 곡이 없음 → 만든 파일 (압축 없이, 모든 제어 비트 0)로 머리말 · 해제 · 재생만
        const int dataSize = 34 * 2 + 34 * 0x80 + 0x80 * 12 + 0x80 + 1;
        var org = new byte[dataSize + 64 * 9 * 2];
        System.Text.Encoding.ASCII.GetBytes("Mtk Song").CopyTo(org, 1);
        System.Text.Encoding.ASCII.GetBytes("Mtk Author").CopyTo(org, 35);
        int insAt = 34 * 2 + 34 * 0x80;
        new byte[] { 0x01, 0x01, 0x10, 0x10, 0xF0, 0xF0, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00 }.CopyTo(org, insAt);
        org[insAt + 128 * 12] = 0x00; org[insAt + 128 * 12 + 1] = 0xFF;   // 순서표: 패턴 0, 끝
        org[dataSize] = 0x31; org[dataSize + 1] = 0x00;                  // 패턴 0 첫 줄 채널 0: 음
        var mtk = new List<byte>(System.Text.Encoding.Latin1.GetBytes("mpu401tr\x92kk\xeer@data"));
        mtk.AddRange(BitConverter.GetBytes((ushort)0)); mtk.AddRange(BitConverter.GetBytes((ushort)org.Length));
        for (int i = 0; i < org.Length; i++) { if (i % 16 == 0) { mtk.Add(0); mtk.Add(0); } mtk.Add(org[i]); }
        var mp = new MtkPlayer();
        string trace = AdPlugHost.Trace(mp, mtk.ToArray(), 100);
        check("MTK (synthetic, uncompressed): title / author, plays a note", mp.Title == "Mtk Song" && mp.Author == "Mtk Author" && trace.Contains("b0 <- 2"), mp.Title + " / " + mp.Author);
    }
    // M2-5: LDS · LD0 · RIX · CFF · DMO (+ S3M 바탕) · SNG 둘 (Adlib Tracker · Faust Music Creator)
    private static void AdPlugM25Test(Action<string, bool, string> check)
    {
        string mus = AdPlugTestDir("testmus");
        byte[] songIns = mus != null && File.Exists(Path.Combine(mus, "SONG1.ins")) ? File.ReadAllBytes(Path.Combine(mus, "SONG1.ins")) : null;
        var cases = new (string file, Func<OplPlayer> make)[]
        {
            ("loudness.lds", () => new LdsPlayer()),
            ("GENORI.LD0", () => new LdsPlayer { NoMidi = true }),
            ("RI051.RIX", () => new RixPlayer()),
            ("SAILOR.CFF", () => new CffPlayer()),
            ("adlibsp.s3m", () => new AdPlugS3mPlayer()),
            ("fdance03.dmo", () => new DmoPlayer()),
            ("REVELAT.SNG", () => new FmcPlayer()),
            ("SONG1.sng", () => new AdtrackPlayer { Ins = songIns }),
        };
        foreach (var (file, make) in cases) AdPlugRef(check, make, file);
        check("AdPlug M2-5 formats: ChipSongs knows .lds .ld0 .rix .cff .dmo", new[] { ".lds", ".ld0", ".rix", ".cff", ".dmo" }.All(e => ChipSongs.Extensions.Contains(e)), "");
        if (mus == null) return;
        int ok = 0; var notes = new List<string>();
        var files = new[] { "loudness.lds", "GENORI.LD0", "RI051.RIX", "SAILOR.CFF", "fdance03.dmo", "REVELAT.SNG", "SONG1.sng", "PLAYMUS1.SNG" };
        var want = new[] { "LDS", "LD0", "RIX", "CFF", "DMO", "SNG (Faust", "SNG (Adlib Tracker", "SNG (SNG File" };
        for (int i = 0; i < files.Length; i++)
        {
            try
            {
                var v = ChipSongs.Load(Path.Combine(mus, files[i]));
                double r = Rms(Render(v, 2, 22050));
                if (v.LengthSeconds > 1 && r > 50 && v.SourceFormat.StartsWith(want[i])) ok++;
                else notes.Add(files[i] + " " + v.SourceFormat + " " + v.LengthSeconds.ToString("0") + "s rms " + r.ToString("0"));
            }
            catch (Exception e) { notes.Add(files[i] + " " + e.Message); }
        }
        check("AdPlug M2-5: test songs load via ChipSongs (.sng picks the right one of three) and sound", ok == files.Length, ok + "/" + files.Length + (notes.Count > 0 ? " — " + string.Join("; ", notes) : ""));
    }
    // M2-6: XAD 묶음 (BMF · FLASH · HYBRID · HYP · PSI · RAT) + 머리말 없는 BMF
    private static void AdPlugXadTest(Action<string, bool, string> check)
    {
        var cases = new (string file, Func<OplPlayer> make)[]
        {
            ("bmf1_1.bmf", () => new XadBmfPlayer()),
            ("bmf1_2.xad", () => new XadBmfPlayer()),
            ("flash.xad", () => new XadFlashPlayer()),
            ("hybrid.xad", () => new XadHybridPlayer()),
            ("hyp.xad", () => new XadHypPlayer()),
            ("psi1.xad", () => new XadPsiPlayer()),
            ("rat.xad", () => new XadRatPlayer()),
        };
        foreach (var (file, make) in cases) AdPlugRef(check, make, file);
        check("XAD: ChipSongs knows .xad .bmf", ChipSongs.Extensions.Contains(".xad") && ChipSongs.Extensions.Contains(".bmf"), "");
        string mus = AdPlugTestDir("testmus");
        if (mus == null) return;
        int ok = 0; var notes = new List<string>();
        var want = new[] { "BMF (xad: BMF", "XAD (xad: BMF", "XAD (xad: flash", "XAD (xad: Domark", "XAD (xad: hypnosis", "XAD (xad: psi", "XAD (xad: rat" };
        for (int i = 0; i < cases.Length; i++)
        {
            try
            {
                var v = ChipSongs.Load(Path.Combine(mus, cases[i].file));
                double r = Rms(Render(v, 2, 22050));
                if (v.LengthSeconds > 1 && r > 50 && v.SourceFormat.StartsWith(want[i])) ok++;
                else notes.Add(cases[i].file + " " + v.SourceFormat + " " + v.LengthSeconds.ToString("0") + "s rms " + r.ToString("0"));
            }
            catch (Exception e) { notes.Add(cases[i].file + " " + e.Message); }
        }
        check("XAD: test songs load via ChipSongs (header fmt picks the player) and sound", ok == cases.Length, ok + "/" + cases.Length + (notes.Count > 0 ? " — " + string.Join("; ", notes) : ""));
    }
    // M2-7: ADL (Westwood v1 · v3 · v4, 부곡 여럿)
    private static void AdlTest(Action<string, bool, string> check)
    {
        foreach (var f in new[] { "EOBSOUND.ADL", "DUNE19.ADL", "LOREINTR.ADL" }) AdPlugRef(check, () => new AdlPlayer(), f);
        check("ADL: ChipSongs knows .adl (multi-track)", ChipSongs.Extensions.Contains(".adl"), "");
        string mus = AdPlugTestDir("testmus");
        if (mus == null) return;
        int ok = 0; var notes = new List<string>();
        var files = new[] { "EOBSOUND.ADL", "DUNE19.ADL", "LOREINTR.ADL" };
        var vers = new[] { 1, 3, 4 };
        for (int i = 0; i < files.Length; i++)
        {
            try
            {
                string path = Path.Combine(mus, files[i]);
                var list = ChipSongs.Tracks(path);
                var v = ChipSongs.Load(path);
                double r = Rms(Render(v, 2, 22050));
                if (list.Count >= 1 && r > 50 && v.SourceFormat.StartsWith("ADL (Westwood v" + vers[i])) ok++;
                else notes.Add(files[i] + " " + list.Count + " tracks, " + v.SourceFormat + " rms " + r.ToString("0"));
            }
            catch (Exception e) { notes.Add(files[i] + " " + e.Message); }
        }
        check("ADL: v1 / v3 / v4 test files list tracks, load via ChipSongs and sound", ok == files.Length, ok + "/" + files.Length + (notes.Count > 0 ? " — " + string.Join("; ", notes) : ""));
        bool rejected = false;
        try { var p = new AdlPlayer(); AdPlugHost.Trace(p, File.ReadAllBytes(Path.Combine(mus, "well.adl")), 10); }
        catch (InvalidDataException) { rejected = true; }
        check("ADL: Coktel Vision well.adl is not taken as Westwood", rejected, "");
    }
    // M2-3: A2M · A2T (AdLib Tracker 2)
    private static void A2mTest(Action<string, bool, string> check)
    {
        AdPlugRef(check, () => new A2mOldPlayer(), "MARIO.A2M");
        foreach (var f in new[] { "AB_JULIA.A2T", "fank5.a2m", "fm-troni.a2m" }) AdPlugRef(check, () => new A2mV2Player(), f);
        check("A2M: ChipSongs knows .a2m .a2t", ChipSongs.Extensions.Contains(".a2m") && ChipSongs.Extensions.Contains(".a2t"), "");
        string mus = AdPlugTestDir("testmus");
        if (mus == null) return;
        var files = new[] { "MARIO.A2M", "AB_JULIA.A2T", "fank5.a2m", "fm-troni.a2m" };
        int ok = 0; var notes = new List<string>();
        foreach (var f in files)
        {
            try
            {
                var v = ChipSongs.Load(Path.Combine(mus, f));
                double r = Rms(Render(v, 2, 22050));
                if (v.LengthSeconds > 1 && r > 50 && (v.SourceFormat.StartsWith("A2M") || v.SourceFormat.StartsWith("A2T"))) ok++;
                else notes.Add(f + " " + v.SourceFormat + " " + v.LengthSeconds.ToString("0") + "s rms " + r.ToString("0"));
            }
            catch (Exception e) { notes.Add(f + " " + e.Message); }
        }
        check("A2M: test songs load via ChipSongs and sound", ok == files.Length, ok + "/" + files.Length + (notes.Count > 0 ? " — " + string.Join("; ", notes) : ""));
    }
    // M3-1: FMP (98fmplayer fmdriver_fmp.c 옮김) — hoot zip 안 실제 OPI · OVI
    // 기준: 원본 fmdriver_fmp.c를 MSVC로 컴파일해 같은 타이머 흉내로 돌린 OPNA 쓰기 기록 (60초)의 SHA-256 앞 16자리.
    // 2026-11-30 확인: 10개 zip의 FMP 곡 230개 모두 120초까지 기록이 줄마다 같음.
    private static readonly (string zip, string song, string sha)[] FmpRefs =
    {
        ("annivers_98", "APPLE01.OPI", "bc13d6069b30abe2"),
        ("f_crisis_98", "Fcrss_01.OPI", "a08b5725c5257543"),
        ("ikochan_98", "IKO_01.OPI", "cd07825f6a9e2f5f"),
        ("magjam_98", "JAM_01.OPI", "4c67e3d452a72ff4"),
        ("pent_98", "ALLTHING.OPI", "a61621a538074647"),
        ("qouji_98", "QOJI_01.OVI", "7b032f69b0425901"),
        ("saintd_98", "WL_00.OPI", "2a1ef9f8ea811821"),
        ("tiramisu_98", "Tir_01.OPI", "b2f348c92521d19f"),
        ("yozakura_98", "Dm_01.OPI", "86a6ab2ec8e81d56"),
        ("yuugiri_98", "DL_01.OVI", "d7ffcee06e3082cf"),
    };

    private static void FmpTest(Action<string, bool, string> check)
    {
        check("FMP: ChipSongs knows .opi .ovi .ozi", ChipSongs.Extensions.Contains(".opi") && ChipSongs.Extensions.Contains(".ovi") && ChipSongs.Extensions.Contains(".ozi"), "");
        string inc = SopTests.FindDir("_incoming");
        string dir = inc == null ? null : Path.Combine(inc, "Hootarchive", "pc98");
        if (dir == null || !Directory.Exists(dir)) { Console.WriteLine("SKIP  FMP real files (_incoming/Hootarchive/pc98 not found)"); return; }
        int same = 0, tried = 0; var diffs = new List<string>();
        foreach (var (zipName, song, sha) in FmpRefs)
        {
            string zip = Path.Combine(dir, zipName + ".zip");
            if (!File.Exists(zip)) continue;
            string f = Directory.GetFiles(ZipFolder.Extract(zip)).FirstOrDefault(x => string.Equals(Path.GetFileName(x), song, StringComparison.OrdinalIgnoreCase));
            if (f == null) continue;
            tried++;
            string trace = AdlibComposer.Formats.Fmp.FmpFormat.Trace(File.ReadAllBytes(f), null, 60);
            string got = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.ASCII.GetBytes(trace))).ToLowerInvariant().Substring(0, 16);
            if (got == sha) same++; else diffs.Add(zipName + "/" + song + " " + got);
        }
        check("FMP: OPNA writes identical to 98fmplayer fmdriver_fmp.c (60 s, " + tried + " songs)", tried > 0 && same == tried, same + "/" + tried + (diffs.Count > 0 ? " — " + string.Join("; ", diffs) : ""));

        int ok = 0, sounded = 0, rejected = 0; var notes = new List<string>();
        foreach (var (zipName, _, _) in FmpRefs)
        {
            string zip = Path.Combine(dir, zipName + ".zip");
            if (!File.Exists(zip)) continue;
            var songs = Directory.GetFiles(ZipFolder.Extract(zip)).Where(x => AdlibComposer.Formats.Fmp.FmpFormat.Extensions.Contains(Path.GetExtension(x).ToLowerInvariant())).OrderBy(x => x).Take(3).ToList();
            foreach (var f in songs)
            {
                try
                {
                    var v = AdlibComposer.Formats.Fmp.FmpFormat.Render(File.ReadAllBytes(f), AdlibComposer.Formats.Fmp.FmpFormat.FindPcm(f), Path.GetFileNameWithoutExtension(f), out string info, 30, AdlibComposer.Formats.Pmd.PcFiles.Finder(f));
                    sounded++;
                    double r = Rms(Render(v, 10, 22050));
                    if (v.Ym2608Clock > 0 && r > 50) ok++; else notes.Add(zipName + "/" + Path.GetFileName(f) + " rms " + r.ToString("0") + " " + info);
                }
                catch (InvalidDataException) { rejected++; }
                catch (Exception e) { notes.Add(zipName + "/" + Path.GetFileName(f) + " " + e.GetType().Name + ": " + e.Message); }
            }
        }
        check("FMP: real songs render to YM2608 VGM and sound (files without FMC/ELF mark rejected like 98fmplayer)", sounded > 0 && ok == sounded && notes.Count == 0,
            ok + "/" + sounded + " sound, " + rejected + " rejected" + (notes.Count > 0 ? " — " + string.Join("; ", notes.Take(6)) : ""));
    }

    // M3-2: PMD (98fmplayer fmdriver_pmd.c 옮김) — hoot zip 안 실제 .M · .M2
    // 기준: 원본 fmdriver_pmd.c + ppz8.c를 zig cc로 컴파일한 tests/refharness/pmd_harness.c 기록 (OPNA 쓰기 + PPZ8 호출, 60초, PPC 없이)의 SHA-256 앞 16자리.
    // 2026-11-30 확인: zip 36개의 PMD 곡 811개가 120초까지 (PPC 있는 zip은 PPC 넣고) 기록이 줄마다 같음 (원본이 멈추는 MF98N03.M 1곡만 예외 — 멈춘 곳까지 같음).
    private static readonly (string zip, string song, string sha)[] PmdRefs =
    {
        ("5venus_98", "5_01.M", "05aab30ba0ecbbbd"),
        ("grnseed_98", "Gs_01.M", "d87c8ede5e473b8d"),
        ("vangel_98", "VA_M01.M", "d0b1a7ff8f9277bb"),
        ("goice_98", "GOICE_02.M", "6b786c94e9560d8f"),
        ("filsnown_98", "FR_FM42.M", "7efc278b6db7a117"),
        ("mjgensk1_98", "MF98N02.M", "14b204e02ab29ffe"),
        ("imd_2_98", "ANI151.M", "fbe708bac8816108"),
        ("sa2_98", "BGM01.M", "7216d15c7cf82d80"),
        ("coco_98", "COCO_01.M", "38cb1a23efae6c68"),
        ("kotohi_98", "M001.M", "e8ee1d0760f6f00a"),
    };

    // M3-3: PMDPPZ 곡 (PPZ8 파트) — 같은 기준 프로그램에 EVE.PZI를 넣은 기록. 2026-11-30: eveppz8_98의 65곡 모두 120초까지 줄마다 같음.
    private static readonly (string song, string sha)[] PpzRefs = { ("EVE_01.M", "5b2f4746615bbc07"), ("EVE_20.M", "66bdde84c482da64") };
    // ppz8.c 섞기 대조 (tests/refharness/ppz8_mixtest.c, 44,100Hz 3초, 출력 줄의 SHA-256 앞 16자리) — PZI · PVI 묶음 하나씩.
    private static readonly (string zip, string bank, string sha)[] Ppz8MixRefs = { ("eveppz8_98", "EVE.PZI", "fc1e6fe7ae3c0ec8"), ("mforce98", "MF.PVI", "909a43ead0ea8fd7") };

    private static string Sha16(string text)
    {
        return Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.ASCII.GetBytes(text))).ToLowerInvariant().Substring(0, 16);
    }

    private static void PmdTest(Action<string, bool, string> check)
    {
        check("PMD: ChipSongs knows .m .m2 .mz", ChipSongs.Extensions.Contains(".m") && ChipSongs.Extensions.Contains(".m2") && ChipSongs.Extensions.Contains(".mz"), "");
        string inc = SopTests.FindDir("_incoming");
        string dir = inc == null ? null : Path.Combine(inc, "Hootarchive", "pc98");
        if (dir == null || !Directory.Exists(dir)) { Console.WriteLine("SKIP  PMD real files (_incoming/Hootarchive/pc98 not found)"); return; }
        int same = 0, tried = 0; var diffs = new List<string>();
        foreach (var (zipName, song, sha) in PmdRefs)
        {
            string zip = Path.Combine(dir, zipName + ".zip");
            if (!File.Exists(zip)) continue;
            string f = Directory.GetFiles(ZipFolder.Extract(zip), "*", SearchOption.AllDirectories).FirstOrDefault(x => string.Equals(Path.GetFileName(x), song, StringComparison.OrdinalIgnoreCase));
            if (f == null) { diffs.Add(zipName + "/" + song + " missing"); continue; }
            tried++;
            string trace = AdlibComposer.Formats.Pmd.PmdFormat.Trace(File.ReadAllBytes(f), null, 60);
            string got = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.ASCII.GetBytes(trace))).ToLowerInvariant().Substring(0, 16);
            if (got == sha) same++; else diffs.Add(zipName + "/" + song + " " + got);
        }
        check("PMD: OPNA writes identical to 98fmplayer fmdriver_pmd.c (60 s, " + tried + " songs)", tried > 0 && same == tried && diffs.Count == 0, same + "/" + tried + (diffs.Count > 0 ? " — " + string.Join("; ", diffs) : ""));

        int ok = 0, sounded = 0, rejected = 0; var notes = new List<string>();
        foreach (var zipName in new[] { "grnseed_98", "vangel_98", "5venus_98" })
        {
            string zip = Path.Combine(dir, zipName + ".zip");
            if (!File.Exists(zip)) continue;
            var songs = Directory.GetFiles(ZipFolder.Extract(zip)).Where(x => AdlibComposer.Formats.Pmd.PmdFormat.Extensions.Contains(Path.GetExtension(x).ToLowerInvariant())).OrderBy(x => x).Take(2).ToList();
            foreach (var f in songs)
            {
                try
                {
                    var v = AdlibComposer.Formats.Pmd.PmdFormat.Render(File.ReadAllBytes(f), AdlibComposer.Formats.Pmd.PcFiles.Finder(f), Path.GetFileNameWithoutExtension(f), out string info, 30);
                    sounded++;
                    double r = Rms(Render(v, 10, 22050));
                    if (v.Ym2608Clock > 0 && r > 50) ok++; else notes.Add(zipName + "/" + Path.GetFileName(f) + " rms " + r.ToString("0") + " " + info);
                }
                catch (InvalidDataException) { rejected++; }
                catch (Exception e) { notes.Add(zipName + "/" + Path.GetFileName(f) + " " + e.GetType().Name + ": " + e.Message); }
            }
        }
        check("PMD: real songs render to YM2608 VGM and sound (PPC from song memo)", sounded > 0 && ok == sounded && notes.Count == 0,
            ok + "/" + sounded + " sound, " + rejected + " rejected" + (notes.Count > 0 ? " — " + string.Join("; ", notes.Take(6)) : ""));
        Ppz8Test(check, dir);
    }

    private static void Ppz8Test(Action<string, bool, string> check, string dir)
    {
        int same = 0, tried = 0; var diffs = new List<string>();
        foreach (var (zipName, bank, sha) in Ppz8MixRefs)
        {
            string zip = Path.Combine(dir, zipName + ".zip");
            if (!File.Exists(zip)) continue;
            string f = Directory.GetFiles(ZipFolder.Extract(zip)).FirstOrDefault(x => string.Equals(Path.GetFileName(x), bank, StringComparison.OrdinalIgnoreCase));
            if (f == null) { diffs.Add(bank + " missing"); continue; }
            tried++;
            string got = Sha16(Ppz8Tests.MixScript(File.ReadAllBytes(f)));
            if (got == sha) same++; else diffs.Add(bank + " " + got);
        }
        check("PPZ8: mixer output identical to 98fmplayer ppz8.c (sinc, PZI + PVI banks, " + tried + ")", tried > 0 && same == tried && diffs.Count == 0, same + "/" + tried + (diffs.Count > 0 ? " — " + string.Join("; ", diffs) : ""));

        string eve = Path.Combine(dir, "eveppz8_98.zip");
        if (!File.Exists(eve)) { Console.WriteLine("SKIP  PPZ8 PMDPPZ songs (eveppz8_98.zip not found)"); return; }
        var files = Directory.GetFiles(ZipFolder.Extract(eve));
        byte[] pzi = File.ReadAllBytes(files.First(x => string.Equals(Path.GetFileName(x), "EVE.PZI", StringComparison.OrdinalIgnoreCase)));
        same = 0; tried = 0; diffs.Clear();
        foreach (var (song, sha) in PpzRefs)
        {
            string f = files.FirstOrDefault(x => string.Equals(Path.GetFileName(x), song, StringComparison.OrdinalIgnoreCase));
            if (f == null) { diffs.Add(song + " missing"); continue; }
            tried++;
            string got = Sha16(AdlibComposer.Formats.Pmd.PmdFormat.Trace(File.ReadAllBytes(f), null, 60, pzi));
            if (got == sha) same++; else diffs.Add(song + " " + got);
        }
        check("PPZ8: PMDPPZ OPNA writes + PPZ8 calls identical to 98fmplayer (60 s, EVE.PZI, " + tried + " songs)", tried > 0 && same == tried && diffs.Count == 0, same + "/" + tried + (diffs.Count > 0 ? " — " + string.Join("; ", diffs) : ""));

        string s1 = files.First(x => string.Equals(Path.GetFileName(x), "EVE_01.M", StringComparison.OrdinalIgnoreCase));
        var v = AdlibComposer.Formats.Pmd.PmdFormat.Render(File.ReadAllBytes(s1), AdlibComposer.Formats.Pmd.PcFiles.Finder(s1), "EVE_01", out string info, 20);
        double withPpz = Rms(Render(v, 10, 22050));
        // 칩 수가 같아야 섞기 몫이 같다 → 빈 묶음 (PPZ8 칩은 있지만 소리 없음)과 비교
        var ppz = v.Ppz8;
        v.Ppz8 = new AdlibComposer.Formats.Fmp.Ppz8Data();
        double without = Rms(Render(v, 10, 22050));
        v.Ppz8 = ppz;
        check("PPZ8: PMD song finds EVE.PZI from its memo and the PPZ8 parts are audible in the VGM", ppz != null && v.SourceFormat.Contains("PPZ EVE") && !v.SourceFormat.Contains("없음") && withPpz > without * 1.05,
            v.SourceFormat + " rms " + withPpz.ToString("0") + " vs " + without.ToString("0") + " with an empty PPZ8 bank — " + info);
    }
}
