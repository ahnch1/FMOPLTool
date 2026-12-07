using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AdlibComposer.Audio.Cpu;
using AdlibComposer.Formats;

namespace AdlibComposer.Audio;

/// <summary>
/// hoot 세가 피코 (driver sega, type pico): 카트리지 롬 하나와 곡 번호 (81h~)뿐 — 진입 주소는 hoot.exe가 롬 CRC32 표로 안다.
/// <para>hoot.exe 표 (.rdata, 한 줄 1Ch바이트, 파일 오프셋 4B1098h~ 등 여러 곳, 같은 형식 줄 111개 — 메가드라이브 SMPS 68k 게임도 섞임):
/// CRC32 · 033 34AF7h (형식 표시, 모두 같음) · FFFFFFFFh · 소리 드라이버 표 주소 · 요청 바이트 주소 아래 16비트 (FFF009h → F009h) · FFFFFFFFh · 0.
/// 드라이버 표 주소 = SMPS 68k 점프 표 (롬 안 "…BNK  S28" 이름표 뒤): 주소 − 4 = BRA 초기화, 주소 = BRA 화면마다 부르는 갱신, 그 뒤 포인터들과 드라이버 RAM 바탕 (FFF000h · FF0000h).
/// 요청 = 드라이버 RAM 바탕 + 09h (SMPS 68k "sound to play")에 곡 번호.</para>
/// <para>기계: 68000 7.67MHz, 롬 000000h~, RAM FF0000h~FFFFFFh (E00000h부터 거울), PSG = C00011h (SN76489, 3.58MHz), 피코 I/O 800000h~80001Fh
/// (800012h 읽기 bit15 = PCM 준비 → 늘 1, PCM 소리 (uPD7759 FIFO, IRQ3)는 아직 내지 않음). 흉내: 초기화를 한 번 부르고 요청을 쓴 뒤 갱신을 60Hz로 부름. 120초 → VGM (SN76489).</para>
/// <para>MAME segapico.cpp (BSD-3)의 I/O 설명을 참고.</para>
/// </summary>
public static class HootPico
{
    public const double CpuClock = 7670453, PsgClock = 3579545;
    public const double DefaultSeconds = 120, DefaultFade = 4;

    public sealed class Game
    {
        public string Name;
        public int Update, Request;
    }

    /// <summary>롬 CRC32 → hoot 표 줄 (hoot_all pico 3항목, 사실 정보).</summary>
    public static readonly Dictionary<uint, Game> Games = new Dictionary<uint, Game>
    {
        [0xDF7A9599] = new Game { Name = "Sonic The Hedgehog's Gameworld", Update = 0x068018, Request = 0xFF0009 },
        [0xC9334AC9] = new Game { Name = "Sekai Meisaku Gekijou", Update = 0x0FBBD4, Request = 0xFFF009 },
        [0xF3D95A84] = new Game { Name = "Mickey no Tokyo Disneyland Stamp Rally", Update = 0x071018, Request = 0xFFF009 },
    };

    public static bool Handles(string driver, string type)
        => string.Equals((driver ?? "").Trim(), "sega", StringComparison.OrdinalIgnoreCase) && string.Equals((type ?? "").Trim(), "pico", StringComparison.OrdinalIgnoreCase);

    public static (byte[] rom, Game game, string missing) Find(HootArchive.Entry e, Func<string, byte[]> file)
    {
        foreach (var (type, _, text) in e.Roms)
        {
            if (type != "code") continue;
            var d = file(text);
            if (d == null) return (null, null, text);
            Games.TryGetValue(HootSg1000.Crc32(d), out var g);
            return (d, g, null);
        }
        return (null, null, "(code)");
    }

    public static VgmSong Render(HootArchive.Entry e, string dir, int code, double seconds = DefaultSeconds, double fade = DefaultFade)
    {
        var (rom, g, missing) = Find(e, name => { string f = HootArchive.FindFile(dir, name); return f != null ? File.ReadAllBytes(f) : null; });
        if (rom == null) throw new FileNotFoundException("hoot pico: 롬이 없습니다: " + missing);
        if (g == null) throw new InvalidDataException("hoot pico: hoot 표에 없는 롬입니다 (CRC32 " + HootSg1000.Crc32(rom).ToString("X8") + ")");
        var m = new Machine(rom, g);
        m.Play(code);
        m.RunSeconds(seconds);
        return m.ToVgm(seconds, fade, g.Name);
    }

    public sealed class Machine : IM68kBus
    {
        private const uint Return = 0x7FFFF0;   // 돌아올 자리 (롬 · RAM 밖)
        public readonly byte[] Rom;
        public readonly byte[] Ram = new byte[0x10000];
        public readonly M68000 Cpu;
        public readonly Game Game;
        /// <summary>PSG 쓰기 (시간 = 44100Hz 샘플, 재생부터).</summary>
        public readonly List<(double t, int val)> Log = new List<(double, int)>();
        public int Frames, PcmWrites, Unfinished;
        private long playStart;

        public Machine(byte[] rom, Game g)
        {
            Rom = rom; Game = g;
            Cpu = new M68000(this) { AddressErrors = false };
            Cpu.S = true; Cpu.IntMask = 7; Cpu.A[7] = 0xFFFE00;
        }

        /// <summary>서브루틴을 부르고 돌아올 때까지 (cycles 넘으면 멈춤).</summary>
        public bool Call(int addr, long cycles)
        {
            Cpu.A[7] = 0xFFFE00 - 4;
            Write16(Cpu.A[7], (ushort)(Return >> 16)); Write16(Cpu.A[7] + 2, (ushort)(Return & 0xFFFF));
            Cpu.PC = (uint)addr; Cpu.Stopped = false;
            long end = Cpu.Cycles + cycles;
            while (Cpu.PC != Return && Cpu.Cycles < end && !Cpu.Stopped) Cpu.Step();
            return Cpu.PC == Return;
        }

        public void Play(int code)
        {
            Call(Game.Update - 4, (long)CpuClock);   // 초기화 (BRA 표 0번)
            playStart = Cpu.Cycles;
            Log.Clear();
            Write8((uint)Game.Request, (byte)code);
        }

        public void RunSeconds(double s)
        {
            long frame = (long)(CpuClock / 60);
            long end = playStart + (long)(CpuClock * s);
            long next = Cpu.Cycles;
            while (next < end)
            {
                next += frame;
                if (!Call(Game.Update, frame)) Unfinished++;
                Frames++;
                if (Cpu.Cycles < next) Cpu.Cycles = next;
            }
        }

        public byte Read8(uint a)
        {
            a &= 0xFFFFFF;
            if (a < (uint)Rom.Length) return Rom[a];
            if (a >= 0xE00000) return Ram[a & 0xFFFF];
            if (a >= 0x800000 && a < 0x800020)
            {
                switch (a & 0x1F)
                {
                    case 0x10: return 0x00; case 0x11: return 0x3F;   // PCM FIFO 남은 칸
                    case 0x12: return 0x80; case 0x13: return 0x00;   // PCM 준비 (bit15)
                    default: return 0xFF;
                }
            }
            if (a >= 0xC00000 && a < 0xC00020) return (a & 0x1E) == 0x04 ? (byte)((a & 1) == 0 ? 0x34 : 0x08) : (byte)0;   // VDP 상태 (귀선 중)
            return 0;
        }

        public ushort Read16(uint a) { return (ushort)(Read8(a) << 8 | Read8(a + 1)); }

        public void Write8(uint a, byte v)
        {
            a &= 0xFFFFFF;
            if (a >= 0xE00000) { Ram[a & 0xFFFF] = v; return; }
            if (a >= 0xC00010 && a < 0xC00018 && (a & 1) == 1) { Log.Add(((Cpu.Cycles - playStart) * VgmSong.Rate / CpuClock, v)); return; }
            if (a >= 0x800010 && a < 0x800014) { PcmWrites++; return; }
        }

        public void Write16(uint a, ushort v) { Write8(a, (byte)(v >> 8)); Write8(a + 1, (byte)v); }

        public int Acknowledge(int level) { return -1; }

        public VgmSong ToVgm(double seconds, double fade, string title)
        {
            var w = new VgmWriter { System = "Sega Pico (hoot)", Notes = "hoot sega pico", Title = title ?? "" };
            w.SetClock(VgmWriter.ClockSn76489, PsgClock);
            w.SetHeaderByte(0x28, 0x09); w.SetHeaderByte(0x29, 0x00); w.SetHeaderByte(0x2A, 16);   // 세가 VDP 안 PSG
            double total = seconds * VgmSong.Rate;
            long at = 0;
            foreach (var (t, val) in Log)
            {
                long ts = (long)Math.Min(total, Math.Max(0, t));
                if (ts > at) { w.Wait(ts - at); at = ts; }
                w.Write(0x50, val);
            }
            if ((long)total > at) w.Wait((long)total - at);
            var v = VgmFormat.Read(w.ToArray());
            v.FadeSeconds = Math.Max(0, Math.Min(fade, seconds / 2));
            if (Log.Count == 0) v.UnsupportedChips.Add("(칩 쓰기 없음)");
            return v;
        }
    }
}
