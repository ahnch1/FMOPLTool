using System;
using System.Collections.Generic;
using AdlibComposer.Audio;
using AdlibComposer.Formats;

namespace AdlibComposer.SelfTest;

/// <summary>P3 p3-f: VGM 재생기의 새 칩 — YMF278B (D0h · ROM 84h) · YMZ280B (5Dh · 86h) · MultiPCM (B5h · C3h · 89h) · X1-010 (C8h · 91h). 칩마다 합성 VGM (ROM 블록 + 키 켬)이 소리 나는지.</summary>
public static class VgmPcmChipTests
{
    private const int Rate = 44100;

    public static void Run(Action<string, bool, string> check)
    {
        // YMF278B: 파형 0 = 8비트, 시작 100h, 되풀이 0, 끝 32 → 사각파
        {
            var rom = new byte[0x200];
            byte[] hdr = { 0x00, 0x01, 0x00, 0x00, 0x00, 0xFF, 0xE0, 0x00, 0xF0, 0x00, 0x0F, 0x00 };
            Array.Copy(hdr, rom, hdr.Length);
            Square(rom, 0x100, 32);
            var cmd = new List<byte>();
            void D0(int p, int a, int v) { cmd.AddRange(new[] { (byte)0xD0, (byte)p, (byte)a, (byte)v }); }
            D0(1, 0x05, 0x03); D0(2, 0x02, 0x10); D0(2, 0x50, 0x01); D0(2, 0x38, 0x50); D0(2, 0x20, 0x00); D0(2, 0x08, 0x00); D0(2, 0x68, 0x80);
            Expect(check, "VGM YMF278B (D0h, ROM 84h)", 0x60, 33868800, 0x84, 0x200000, rom, cmd, "YMF278B");
        }
        // YMZ280B: 8비트 PCM, 시작 0 · 되풀이 0~3Fh · 끝 40h
        {
            var rom = new byte[0x100];
            Square(rom, 0, 64);
            var cmd = new List<byte>();
            void W(int a, int v) { cmd.AddRange(new[] { (byte)0x5D, (byte)a, (byte)v }); }
            W(0xFF, 0xC0); W(0x00, 0x7F); W(0x02, 0xFF); W(0x03, 0x08);
            W(0x60, 0x00); W(0x61, 0x00); W(0x62, 0x3F); W(0x63, 0x40);
            W(0x01, 0x80 | 0x40 | 0x10);
            Expect(check, "VGM YMZ280B (5Dh, ROM 86h)", 0x68, 16934400, 0x86, 0x100, rom, cmd, "YMZ280B");
        }
        // MultiPCM: 표본 0 = 8비트, 시작 100h, 끝 32, AR 15 · RR 15
        {
            var rom = new byte[0x200];
            byte[] hdr = { 0x00, 0x01, 0x00, 0x00, 0x00, 0xFF, 0xE0, 0x00, 0xF0, 0x00, 0x0F, 0x00 };
            Array.Copy(hdr, rom, hdr.Length);
            Square(rom, 0x100, 32);
            var cmd = new List<byte>();
            void W(int slotReg, int v) { cmd.AddRange(new byte[] { 0xB5, 1, 0 }); cmd.AddRange(new byte[] { 0xB5, 2, (byte)slotReg }); cmd.AddRange(new byte[] { 0xB5, 0, (byte)v }); }
            cmd.AddRange(new byte[] { 0xC3, 0x03, 0x00, 0x00 });   // 1MB 뱅크 0 (Model 1)
            W(0, 0x00); W(1, 0x00); W(2, 0x00); W(3, 0x50); W(5, 0x01); W(4, 0x80);
            Expect(check, "VGM MultiPCM (B5h · C3h, ROM 89h)", 0x88, 8053975, 0x89, 0x200, rom, cmd, "MultiPCM");
        }
        // X1-010: 채널 0 PCM, 시작 0, 끝 (100h − FFh) × 1000h = 1000h, 주파수 10h, 볼륨 FFh
        {
            var rom = new byte[0x1000];
            Square(rom, 0, 0x1000);
            var cmd = new List<byte>();
            void W(int a, int v) { cmd.AddRange(new[] { (byte)0xC8, (byte)(a >> 8), (byte)a, (byte)v }); }
            W(1, 0xFF); W(2, 0x10); W(4, 0x00); W(5, 0xFF); W(0, 0x01);
            Expect(check, "VGM X1-010 (C8h, ROM 91h)", 0xD8, 16000000, 0x91, 0x1000, rom, cmd, "X1-010");
        }
    }

    private static void Square(byte[] rom, int at, int n) { for (int i = 0; i < n; i++) rom[at + i] = (byte)(((i / 8) & 1) == 0 ? 0x60 : 0xA0); }

    private static void Expect(Action<string, bool, string> check, string name, int clockOfs, uint clock, int blockType, int total, byte[] rom, List<byte> cmd, string chipName)
    {
        var v = VgmFormat.Read(Build(clockOfs, clock, blockType, total, rom, cmd));
        var p = new VgmPlayer();
        p.Start(v, 0, null);
        double sum = 0; int n = Rate / 4;
        for (int i = 0; i < n; i++) { p.Step(); p.Generate(out double l, out double r); sum += l * l + r * r; }
        double rms = Math.Sqrt(sum / (2 * n));
        check(name + ": chip listed, not unsupported, key-on sounds", v.ChipSummary.Contains(chipName) && !v.UnsupportedChips.Exists(x => x.StartsWith(chipName)) && rms > 50,
            v.ChipSummary + " rms " + rms.ToString("0.0000"));
    }

    /// <summary>VGM 1.71: 헤더 100h (클럭 한 칸), 블록 67h 66h tt [크기] [전체] [시작] 바이트, 명령, 1초 쉼, 끝.</summary>
    private static byte[] Build(int clockOfs, uint clock, int blockType, int total, byte[] rom, List<byte> cmd)
    {
        var d = new List<byte>(new byte[0x100]);
        d.AddRange(new byte[] { 0x67, 0x66, (byte)blockType });
        d.AddRange(BitConverter.GetBytes(rom.Length + 8));
        d.AddRange(BitConverter.GetBytes(total));
        d.AddRange(BitConverter.GetBytes(0));
        d.AddRange(rom);
        d.AddRange(cmd);
        d.AddRange(new byte[] { 0x61, 0x44, 0xAC });   // 44100 표본
        d.Add(0x66);
        var a = d.ToArray();
        "Vgm "u8.ToArray().CopyTo(a, 0);
        BitConverter.GetBytes(a.Length - 4).CopyTo(a, 0x04);
        BitConverter.GetBytes(0x171).CopyTo(a, 0x08);
        BitConverter.GetBytes(44100).CopyTo(a, 0x18);
        BitConverter.GetBytes(0x100 - 0x34).CopyTo(a, 0x34);
        BitConverter.GetBytes(clock).CopyTo(a, clockOfs);
        return a;
    }
}
