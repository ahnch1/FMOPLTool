using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AdlibComposer.Audio.Cpu;
using AdlibComposer.Formats;

namespace AdlibComposer.Audio;

/// <summary>
/// hoot 니치부츠 My Vision (driver nichibutsu, type myvision): 카트리지 롬 (0000h~5FFFh)을 Z80 + AY-3-8910 기계로 돌린다.
/// <para>기계 (MAME nichibutsu/myvision.cpp): Z80 10.738635MHz ÷ 3, RAM A000h~A7FFh, TMS9918 E000h · E002h (여기선 읽기 0), AY 포트 00h 주소 · 01h 자료 · 02h 읽기 (클럭 ÷ 6).</para>
/// <para>hoot는 롬 CRC32 (0000h~5FFFh, 빈 곳 0)마다 표를 갖고 있다 (hoot.exe .rdata, 한 줄 10h바이트: CRC · play 주소 · 길이 10h · 시작 코드 포인터).
/// 시작 코드 16바이트 = +00h init (<c>LD A,FFh · LD (요청),A · CALL play · CALL AY 처음 값 · RET</c> — 게임 부팅과 같음) · +0Ch 요청 (<c>LD (요청),A · RET</c>).
/// 흉내: 시작 코드를 롬 밖 6000h에 놓고 init → A = 곡 번호로 요청 → 화면마다 (60Hz) play 주소를 CALL (play = 게임 IRQ가 부르는 소리 드라이버).</para>
/// </summary>
public static class HootMyVision
{
    public const double DefaultSeconds = 120, DefaultFade = 4;
    public const double CpuClock = 10738635 / 3.0, AyClock = 10738635 / 6.0;
    private const int StubAt = 0x6000, FrameAt = 0x6100, Stack = 0xA3E0;

    public sealed class Game
    {
        public string Name;
        public int Play;
        public byte[] Code;
    }

    private static byte[] Hex(string s) => s.Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(x => Convert.ToByte(x, 16)).ToArray();

    /// <summary>롬 CRC32 → hoot 표 줄 (hoot.exe 표 4줄 그대로, 사실 정보).</summary>
    public static readonly Dictionary<uint, Game> Games = new Dictionary<uint, Game>
    {
        [0xFFF205AC] = new Game { Name = "Gomoku Narabe Renju", Play = 0x2800, Code = Hex("3e ff 32 a0 a7 cd 00 28 cd 47 03 c9 32 a0 a7 c9") },
        [0x4AB8224B] = new Game { Name = "Hanafuda", Play = 0x4800, Code = Hex("3e ff 32 b0 a7 cd 00 48 cd 44 03 c9 32 b0 a7 c9") },
        [0x46BF6C1F] = new Game { Name = "Mahjong", Play = 0x4800, Code = Hex("3e ff 32 a0 a7 cd 00 48 00 00 00 c9 32 a0 a7 c9") },
        [0xB7363738] = new Game { Name = "Tsumeshougi", Play = 0x4800, Code = Hex("3e ff 32 a0 a7 cd 00 48 cd 47 03 c9 32 a0 a7 c9") },
    };

    public static bool Handles(string driver, string type)
        => string.Equals((driver ?? "").Trim(), "nichibutsu", StringComparison.OrdinalIgnoreCase) && string.Equals((type ?? "").Trim(), "myvision", StringComparison.OrdinalIgnoreCase);

    public sealed class Machine : IZ80Bus
    {
        public readonly byte[] Rom = new byte[0x6000];
        public readonly byte[] Ram = new byte[0x800];
        private readonly byte[] hi = new byte[0x200];   // 6000h~61FFh: 시작 코드 · 부르는 틀 (롬 밖)
        private readonly byte[] ay = new byte[16];
        private int ayAddr;
        public readonly Z80 Cpu;
        public readonly List<(double t, int reg, int val)> Log = new List<(double, int, int)>();
        public readonly List<string> Missing = new List<string>();
        public Game Game;

        public Machine() { Cpu = new Z80(this); }

        public byte Read(int a)
        {
            a &= 0xFFFF;
            if (a < 0x6000) return Rom[a];
            if (a < 0x6200) return hi[a - 0x6000];
            if (a >= 0xA000 && a < 0xC000) return Ram[a & 0x7FF];
            return 0;
        }

        public void Write(int a, byte v)
        {
            a &= 0xFFFF;
            if (a >= 0xA000 && a < 0xC000) Ram[a & 0x7FF] = v;
        }

        public byte In(int p)
        {
            if ((p & 0xFF) == 0x02) return ayAddr == 14 || ayAddr == 15 ? (byte)0xFF : ay[ayAddr];   // 포트 A · B = 키 (안 누름)
            return 0xFF;
        }

        public void Out(int p, byte v)
        {
            switch (p & 0xFF)
            {
                case 0x00: ayAddr = v & 0x0F; break;
                case 0x01:
                    ay[ayAddr] = v;
                    if (ayAddr < 14) Log.Add((Cpu.Cycles * VgmSong.Rate / CpuClock, ayAddr, v));
                    break;
            }
        }

        /// <summary>addr를 CALL하고 돌아올 때까지 (HALT) 돌린다 (사이클 한도).</summary>
        public void Call(int addr, long maxCycles)
        {
            hi[FrameAt - 0x6000] = 0xCD; hi[FrameAt - 0x6000 + 1] = (byte)addr; hi[FrameAt - 0x6000 + 2] = (byte)(addr >> 8);
            hi[FrameAt - 0x6000 + 3] = 0x76; hi[FrameAt - 0x6000 + 4] = 0x18; hi[FrameAt - 0x6000 + 5] = 0xFE;
            Cpu.PC = FrameAt; Cpu.SP = Stack; Cpu.Halted = false;
            long end = Cpu.Cycles + maxCycles;
            while (!Cpu.Halted && Cpu.Cycles < end) Cpu.Step();
        }

        public void SetStub(byte[] code) { Array.Copy(code, 0, hi, StubAt - 0x6000, code.Length); }
    }

    /// <summary>롬을 싣고 표 줄을 찾아 init (game = null이면 표에 없는 롬).</summary>
    public static Machine Boot(HootArchive.Entry e, Func<string, byte[]> file)
    {
        var m = new Machine();
        foreach (var (type, off, text) in e.Roms)
        {
            if (type != "code") continue;
            var d = file(text);
            if (d == null) { m.Missing.Add(text); continue; }
            int at = (int)Math.Max(0, off);
            if (at < m.Rom.Length) Array.Copy(d, 0, m.Rom, at, Math.Min(d.Length, m.Rom.Length - at));
        }
        Games.TryGetValue(HootSg1000.Crc32(m.Rom), out m.Game);
        if (m.Game == null) return m;
        m.SetStub(m.Game.Code);
        m.Cpu.Im = 1; m.Cpu.Iff1 = m.Cpu.Iff2 = false;
        m.Call(StubAt, (long)CpuClock);   // init: 소리 드라이버 처음 상태 · AY 처음 값
        return m;
    }

    public static void Play(Machine m, int code)
    {
        m.Cpu.A = code & 0xFF;
        m.Call(StubAt + 0x0C, 10000);
        m.Log.Clear();
        m.Cpu.Cycles = 0;   // 기록은 0초부터
    }

    /// <summary>화면마다 play를 부르며 seconds초.</summary>
    public static void Run(Machine m, double seconds)
    {
        long frame = (long)(CpuClock / 60);
        long start = m.Cpu.Cycles, end = start + (long)(seconds * CpuClock);
        for (long next = start; next < end; next += frame)
        {
            m.Call(m.Game.Play, frame);
            if (m.Cpu.Cycles < next + frame) m.Cpu.Cycles = next + frame;
        }
    }

    public static VgmSong Render(HootArchive.Entry e, string dir, int code, double seconds = DefaultSeconds, double fade = DefaultFade)
    {
        var m = Boot(e, name => { string f = HootArchive.FindFile(dir, name); return f != null ? File.ReadAllBytes(f) : null; });
        if (m.Missing.Count > 0) throw new FileNotFoundException("hoot myvision: 롬이 없습니다: " + string.Join(" ", m.Missing));
        if (m.Game == null) throw new InvalidDataException("hoot myvision: hoot 표에 없는 롬입니다 (CRC32 " + HootSg1000.Crc32(m.Rom).ToString("X8") + ")");
        var init = m.Log.ToList();
        Play(m, code);
        Run(m, seconds);

        var w = new VgmWriter { System = "Nichibutsu My Vision (hoot)", Notes = "hoot myvision", Title = m.Game.Name };
        w.SetClock(VgmWriter.ClockAy8910, AyClock);
        foreach (var x in init.GroupBy(x => x.reg).Select(g => g.Last())) w.Write(0xA0, x.reg, x.val);   // init의 AY 처음 값 (믹서 · 포트 방향)
        double total = seconds * VgmSong.Rate;
        long at = 0;
        foreach (var x in m.Log)
        {
            long ts = (long)Math.Min(total, Math.Max(0, x.t));
            if (ts > at) { w.Wait(ts - at); at = ts; }
            w.Write(0xA0, x.reg, x.val);
        }
        if ((long)total > at) w.Wait((long)total - at);
        var v = VgmFormat.Read(w.ToArray());
        v.FadeSeconds = Math.Max(0, Math.Min(fade, seconds / 2));
        if (m.Log.Count == 0) v.UnsupportedChips.Add("(칩 쓰기 없음)");
        return v;
    }
}
