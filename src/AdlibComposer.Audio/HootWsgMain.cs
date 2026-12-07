using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using AdlibComposer.Audio.Cpu;
using AdlibComposer.Formats;

namespace AdlibComposer.Audio;

/// <summary>
/// hoot 남코 WSG 메인 CPU 보드 (driver namco, type pacman · jrpacman · rallyx): 사운드 CPU가 없고 메인 Z80이 화면 IRQ마다 소리 RAM을 WSG로 옮긴다.
/// <para>흉내: 메인 롬을 통째로 돌린다 (입력 = 아무것도 안 누름, 딥 스위치 = MAME 기본값). 부팅 (자체 시험 · 데모 시작) 뒤 소리 요청 비트를 RAM에 켠다 —
/// 명령 번호 = 묶음 × 8 + 비트 (팩맨: 00h~07h 음악 = 4ECCh · 4EDCh, 08h~ = 4E9Ch, 10h~ = 4EACh, 18h~ = 4EBCh).</para>
/// <para>메모리 맵 · IRQ (IM2 벡터 = OUT 00h, 래치 비트 = IRQ 켬)는 MAME pacman.cpp · jrpacman.cpp · rallyx.cpp (BSD-3-Clause, Nicola Salmoria)를 보고 맞춤.
/// jrpacman 롬 풀기 표는 MAME jrpacman.cpp init_jrpacman (BSD-3-Clause, 표 = David Caldwell)를 옮김.</para>
/// <para>곡: VGM — WSG 목소리 3개를 15XX 목소리 0~2로 (이 프로그램 안 명령 D8h, 칩 속도 96kHz = 3.072MHz / 32).</para>
/// </summary>
public static class HootWsgMain
{
    public const double DefaultSeconds = 180, DefaultFade = 4;

    /// <summary>명령 번호 묶음: Lo~Hi 번호는 Addrs 자리마다 비트 (번호 − Lo + Bit0)를 켬.</summary>
    public sealed class Cmd
    {
        public int Lo, Hi, Bit0;
        public int[] Addrs;
    }

    public sealed class Layout
    {
        public string Name;
        public int AddrMask = 0xFFFF;
        public (int lo, int hi)[] Rom;
        public int Wsg, IrqLatch, IrqBit;
        public Dictionary<int, int> Reads = new Dictionary<int, int>();
        public (int lo, int hi)[] NoWrite = new (int, int)[0];
        public Cmd[] Cmds;
        public bool JrDecrypt;
        /// <summary>시작 주소 (rallyx: 0000h = 자체 시험 3800h로 감 → 시험 뒤 자리 0003h에서 바로 시작).</summary>
        public int Entry;
        /// <summary>요청 바이트 지킴 (Play 뒤): Guard 자리는 PC가 DriverPc 안일 때만 써짐 — 데모가 켜는 소리 · 크레딧 0일 때 지우기를 막고 소리 드라이버만 고침.</summary>
        public (int lo, int hi) Guard = (-1, -1), DriverPc = (-1, -1);
        /// <summary>롬 고침: 바이트 열 (16진)을 찾아 그 안 Off 자리를 Val로 — 데모 모드가 소리 요청을 지우는 jr nz를 jr로. 세트마다 주소가 달라 찾아서 고침, 부팅 롬 검사가 끝난 뒤 (Play).</summary>
        public (string find, int off, byte val)[] Patches = new (string, int, byte)[0];
        public double CpuClock = 18432000 / 6.0, IrqHz = 60.606, BootSeconds = 8;
    }

    public static readonly Dictionary<string, Layout> Layouts = new Dictionary<string, Layout>(StringComparer.OrdinalIgnoreCase)
    {
        // namco pacman: ROM 0000h~3FFFh (A15 없음), RAM 4000h~4FFFh, 5000h~5007h 래치 (0 = IRQ 켬), 5040h~505Fh WSG, 읽기 5000h IN0 · 5040h IN1 · 5080h DSW1 (C9h) · 50C0h DSW2
        ["namco/pacman"] = new Layout { Name = "Namco Pac-Man", AddrMask = 0x7FFF, Rom = new[] { (0x0000, 0x3FFF) }, Wsg = 0x5040, IrqLatch = 0x5000, IrqBit = 0,
            Reads = new Dictionary<int, int> { [0x5000] = 0xFF, [0x5040] = 0xFF, [0x5080] = 0xC9, [0x50C0] = 0xFF },
            NoWrite = new[] { (0x5000, 0x50FF) },
            Patches = new[] { ("3A004E3D2006", 4, (byte)0x18) },   // 01B1h jr nz → jr: 데모 (4E00h = 1)에서 4EACh · 4EBCh를 지우지 않음
            Cmds = new[] { new Cmd { Lo = 0x00, Hi = 0x07, Addrs = new[] { 0x4ECC, 0x4EDC } }, new Cmd { Lo = 0x08, Hi = 0x0F, Addrs = new[] { 0x4E9C } },
                           new Cmd { Lo = 0x10, Hi = 0x17, Addrs = new[] { 0x4EAC } }, new Cmd { Lo = 0x18, Hi = 0x1F, Addrs = new[] { 0x4EBC } } } },
        // namco jrpacman: ROM 0000h~3FFFh · 8000h~DFFFh (풀기 표), RAM 4000h~4FFFh, 래치 5000h (0 = IRQ 켬), WSG 5040h~505Fh, 읽기 5000h P1 · 5040h P2 · 5080h DSW1 (C9h). 소리 엔진 · RAM은 팩맨과 같음
        ["namco/jrpacman"] = new Layout { Name = "Namco Jr. Pac-Man", Rom = new[] { (0x0000, 0x3FFF), (0x8000, 0xDFFF) }, Wsg = 0x5040, IrqLatch = 0x5000, IrqBit = 0, JrDecrypt = true,
            Reads = new Dictionary<int, int> { [0x5000] = 0xFF, [0x5040] = 0xFF, [0x5080] = 0xC9 },
            NoWrite = new[] { (0x5000, 0x50FF) },
            Patches = new[] { ("3A004E3D2006", 4, (byte)0x18) },   // 팩맨과 같음
            Cmds = new[] { new Cmd { Lo = 0x00, Hi = 0x07, Addrs = new[] { 0x4ECC, 0x4EDC } }, new Cmd { Lo = 0x08, Hi = 0x0F, Addrs = new[] { 0x4E9C } },
                           new Cmd { Lo = 0x10, Hi = 0x17, Addrs = new[] { 0x4EAC } }, new Cmd { Lo = 0x18, Hi = 0x1F, Addrs = new[] { 0x4EBC } } } },
        // namco rallyx (+ nrallyxb): ROM 0000h~3FFFh, RAM 8000h~8FFFh · 9800h~9FFFh, 래치 A180h~A187h (1 = IRQ 켬), WSG A100h~A11Fh, 읽기 A000h P1 · A080h P2 · A100h DSW (CBh, 비트 0 = 0이면 시험 모드).
        // 소리 드라이버 2400h (IRQ마다): 요청 = 89F4h · 89F5h · 89F6h 비트 (번호 = 바이트 × 8 + 비트)
        ["namco/rallyx"] = new Layout { Name = "Namco Rally-X", Entry = 0x0003, Rom = new[] { (0x0000, 0x3FFF) }, Wsg = 0xA100, IrqLatch = 0xA180, IrqBit = 1,
            Reads = new Dictionary<int, int> { [0xA000] = 0xFF, [0xA080] = 0xFF, [0xA100] = 0xCB },
            NoWrite = new[] { (0xA000, 0xA1FF) },
            Guard = (0x89F4, 0x89F6), DriverPc = (0x2400, 0x29FF),   // IRQ가 크레딧 (8021h) 0이면 89F4h · 89F5h를 지우고, nrallyxb 데모는 제 소리를 켬 → 드라이버 (2400h~)만 쓰게
            Cmds = new[] { new Cmd { Lo = 0x00, Hi = 0x07, Addrs = new[] { 0x89F4 } }, new Cmd { Lo = 0x08, Hi = 0x0F, Addrs = new[] { 0x89F5 } }, new Cmd { Lo = 0x10, Hi = 0x17, Addrs = new[] { 0x89F6 } } } },
    };

    public static bool Handles(string driver, string type) => Layouts.ContainsKey((driver ?? "").Trim() + "/" + (type ?? "").Trim());

    public static Layout LayoutOf(string driver, string type) => Layouts[(driver ?? "").Trim() + "/" + (type ?? "").Trim()];

    public static VgmSong Render(HootArchive.Entry e, string dir, int code, double seconds = DefaultSeconds, double fade = DefaultFade)
    {
        var m = Boot(e, name => { string f = HootArchive.FindFile(dir, name); return f != null ? File.ReadAllBytes(f) : null; });
        m.Play(code);
        m.RunSeconds(seconds);
        return m.ToVgm(seconds, fade);
    }

    public static Machine Boot(HootArchive.Entry e, Func<string, byte[]> file)
    {
        var L = LayoutOf(e.Driver, e.Type);
        var mem = new byte[0x10000];
        byte[] prom = null;
        var m0 = new List<string>();
        var unsupported = new HashSet<string>();
        bool any = false;
        foreach (var (type, off0, text) in e.Roms)
        {
            int off = (int)Math.Max(0, off0);
            if (type != "code" && type != "pcm") { unsupported.Add(type); continue; }
            var d = file(text);
            if (d == null) { m0.Add(text); continue; }
            if (type == "pcm") { if (off == 0 && d.Length >= 0x100) { prom = new byte[0x100]; Array.Copy(d, prom, 0x100); } continue; }   // 둘째 PROM은 타이밍용
            Array.Copy(d, 0, mem, off, Math.Min(d.Length, 0x10000 - off));
            any = true;
        }
        if (!any) m0.Add("(code)");
        if (prom == null) { m0.Add("(pcm)"); prom = new byte[0x100]; }
        if (L.JrDecrypt) JrDecrypt(mem);
        var m = new Machine(L, mem, prom);
        m.Missing.AddRange(m0);
        foreach (var u in unsupported) m.Unsupported.Add(u);
        m.RunSeconds(L.BootSeconds);
        return m;
    }

    // MAME jrpacman.cpp init_jrpacman (BSD-3-Clause, copyright-holders: Nicola Salmoria; 표 = David Caldwell): (개수, XOR 값) 쌍을 0000h부터 차례로
    private static readonly int[] JrTable =
    {
        0x00C1, 0x00, 0x0002, 0x80, 0x0004, 0x00, 0x0006, 0x80, 0x0003, 0x00, 0x0002, 0x80, 0x0009, 0x00, 0x0004, 0x80,
        0x9968, 0x00, 0x0001, 0x80, 0x0002, 0x00, 0x0001, 0x80, 0x0009, 0x00, 0x0002, 0x80, 0x0009, 0x00, 0x0001, 0x80,
        0x00AF, 0x00, 0x000E, 0x04, 0x0002, 0x00, 0x0004, 0x04, 0x001E, 0x00, 0x0001, 0x80, 0x0002, 0x00, 0x0001, 0x80,
        0x0002, 0x00, 0x0002, 0x80, 0x0009, 0x00, 0x0002, 0x80, 0x0009, 0x00, 0x0002, 0x80, 0x0083, 0x00, 0x0001, 0x04,
        0x0001, 0x01, 0x0001, 0x00, 0x0002, 0x05, 0x0001, 0x00, 0x0003, 0x04, 0x0003, 0x01, 0x0002, 0x00, 0x0001, 0x04,
        0x0003, 0x01, 0x0003, 0x00, 0x0003, 0x04, 0x0001, 0x01, 0x002E, 0x00, 0x0078, 0x01, 0x0001, 0x04, 0x0001, 0x05,
        0x0001, 0x00, 0x0001, 0x01, 0x0001, 0x04, 0x0002, 0x00, 0x0001, 0x01, 0x0001, 0x04, 0x0002, 0x00, 0x0001, 0x01,
        0x0001, 0x04, 0x0002, 0x00, 0x0001, 0x01, 0x0001, 0x04, 0x0001, 0x05, 0x0001, 0x00, 0x0001, 0x01, 0x0001, 0x04,
        0x0002, 0x00, 0x0001, 0x01, 0x0001, 0x04, 0x0002, 0x00, 0x0001, 0x01, 0x0001, 0x04, 0x0001, 0x05, 0x0001, 0x00,
        0x01B0, 0x01, 0x0001, 0x00, 0x0002, 0x01, 0x00AD, 0x00, 0x0031, 0x01, 0x005C, 0x00, 0x0005, 0x01, 0x604E, 0x00,
    };

    private static void JrDecrypt(byte[] mem)
    {
        int a = 0;
        for (int i = 0; i < JrTable.Length; i += 2)
            for (int j = 0; j < JrTable[i] && a < mem.Length; j++) mem[a++] ^= (byte)JrTable[i + 1];
    }

    public sealed class Machine : IZ80Bus
    {
        public readonly Layout L;
        public readonly byte[] Mem, Prom;
        public readonly Z80 Cpu;
        public readonly List<string> Missing = new List<string>();
        public readonly HashSet<string> Unsupported = new HashSet<string>();
        /// <summary>WSG 쓰기를 15XX 레지스터로 옮긴 것 (reg = 목소리 × 8 + 3~6, 바뀐 것만).</summary>
        public readonly List<(double t, int reg, int val)> Log = new List<(double, int, int)>();
        public int Irqs;
        public Dictionary<int, int> PcCount;

        private readonly byte[] wsg = new byte[0x20];
        private readonly int[] last = Enumerable.Repeat(-1, 0x40).ToArray();
        private long playStart = -1;
        private double nextIrq;
        private bool irqOn, irqLine, guardOn;
        private int vector = 0xFF;

        public Machine(Layout l, byte[] mem, byte[] prom)
        {
            L = l; Mem = mem; Prom = prom;
            Cpu = new Z80(this);
            Cpu.PC = l.Entry; Cpu.SP = 0xFFFF;
            nextIrq = l.CpuClock / l.IrqHz;
        }

        public void Play(int code)
        {
            var init = Log.Select(x => (0.0, x.reg, x.val)).ToList();
            Log.Clear();
            Log.AddRange(init);
            playStart = Cpu.Cycles;
            guardOn = L.Guard.lo >= 0;
            foreach (var (find, off, val) in L.Patches)
            {
                var f = Enumerable.Range(0, find.Length / 2).Select(i => Convert.ToByte(find.Substring(i * 2, 2), 16)).ToArray();
                for (int a = 0; a + f.Length <= Mem.Length; a++)
                {
                    int i = 0;
                    while (i < f.Length && Mem[a + i] == f[i]) i++;
                    if (i == f.Length) { Mem[a + off] = val; break; }
                }
            }
            foreach (var c in L.Cmds)
            {
                if (code < c.Lo || code > c.Hi) continue;
                int bit = code - c.Lo + c.Bit0;
                foreach (var a in c.Addrs) Mem[a] |= (byte)(1 << (bit & 7));
            }
        }

        public void RunSeconds(double s) { Run((long)(L.CpuClock * s)); }

        public void Run(long cycles)
        {
            long end = Cpu.Cycles + cycles;
            while (Cpu.Cycles < end)
            {
                if (Cpu.Cycles >= nextIrq) { nextIrq += L.CpuClock / L.IrqHz; if (irqOn) irqLine = true; }
                if (irqLine && Cpu.Iff1)
                {
                    irqLine = false;
                    Irqs++;
                    Cpu.Halted = false;
                    Cpu.Iff1 = Cpu.Iff2 = false;
                    Cpu.SP = (Cpu.SP - 2) & 0xFFFF;
                    Write(Cpu.SP, (byte)Cpu.PC); Write((Cpu.SP + 1) & 0xFFFF, (byte)(Cpu.PC >> 8));
                    if (Cpu.Im == 2) { int v = (Cpu.I << 8) | vector; Cpu.PC = Read(v) | (Read((v + 1) & 0xFFFF) << 8); }
                    else if (Cpu.Im == 0 && (vector & 0xC7) == 0xC7) Cpu.PC = vector & 0x38;   // IM 0: 데이터 버스 = RST (rallyx F7h = RST 30h)
                    else Cpu.PC = 0x38;
                    Cpu.Cycles += 19;
                }
                if (Cpu.Halted) { Cpu.Cycles = Math.Max(Cpu.Cycles + 4, Math.Min(end, (long)Math.Ceiling(nextIrq))); continue; }
                if (PcCount != null) { PcCount.TryGetValue(Cpu.PC, out int pc); PcCount[Cpu.PC] = pc + 1; }
                Cpu.Step();
            }
        }

        private bool InRom(int a) { foreach (var r in L.Rom) if (a >= r.lo && a <= r.hi) return true; return false; }

        public byte Read(int a)
        {
            a &= L.AddrMask;
            if (L.Reads.TryGetValue(a, out int v)) return (byte)v;
            return Mem[a];
        }

        public void Write(int a, byte v)
        {
            a &= L.AddrMask;
            if (InRom(a)) return;
            if (a >= L.Wsg && a < L.Wsg + 0x20) { WsgWrite(a - L.Wsg, v & 15); return; }
            if (a >= L.IrqLatch && a < L.IrqLatch + 8) { if (a - L.IrqLatch == L.IrqBit) { irqOn = (v & 1) != 0; if (!irqOn) irqLine = false; } return; }
            foreach (var r in L.NoWrite) if (a >= r.lo && a <= r.hi) return;
            if (guardOn && a >= L.Guard.lo && a <= L.Guard.hi && (Cpu.PC < L.DriverPc.lo || Cpu.PC > L.DriverPc.hi)) return;
            Mem[a] = v;
        }

        public byte In(int p) { return 0xFF; }
        public void Out(int p, byte v) { if ((p & 0xFF) == 0) vector = v; }

        /// <summary>WSG 레지스터 (0x05 · 0x0A · 0x0F 파형, 0x10~0x14 · 0x16~0x19 · 0x1B~0x1E 주파수, 0x15 · 0x1A · 0x1F 음량) → 15XX 목소리 0~2.</summary>
        private void WsgWrite(int r, int v)
        {
            wsg[r] = (byte)v;
            int c = r < 0x10 ? (r - 5) / 5 : r == 0x10 ? 0 : (r - 0x11) / 5;
            if (c < 0 || c > 2) return;
            int b = c * 5;
            int freq = (c == 0 ? wsg[0x10] : 0) | (wsg[b + 0x11] << 4) | (wsg[b + 0x12] << 8) | (wsg[b + 0x13] << 12) | (wsg[b + 0x14] << 16);
            int wave = wsg[b + 0x05] & 7, vol = wsg[b + 0x15];
            Emit(c * 8 + 3, vol);
            Emit(c * 8 + 4, freq & 0xFF);
            Emit(c * 8 + 5, (freq >> 8) & 0xFF);
            Emit(c * 8 + 6, (wave << 4) | ((freq >> 16) & 15));
        }

        private void Emit(int reg, int val)
        {
            if (last[reg] == val) return;
            last[reg] = val;
            if (playStart < 0) playStart = Cpu.Cycles;
            Log.Add((Math.Max(0, (Cpu.Cycles - playStart) * VgmSong.Rate / L.CpuClock), reg, val));
        }

        public VgmSong ToVgm(double seconds, double fade)
        {
            var w = new VgmWriter { System = L.Name + " (hoot)", Notes = "hoot namco wsg main cpu" };
            for (int i = 0; i < Prom.Length; i++) w.Write(new byte[] { 0xD8, (byte)((0x200 + i) >> 8), (byte)(0x200 + i), Prom[i] });   // 파형 PROM
            double total = seconds * VgmSong.Rate;
            long at = 0;
            foreach (var x in Log.OrderBy(x => x.t))
            {
                long ts = (long)Math.Min(total, Math.Max(0, x.t));
                if (ts > at) { w.Wait(ts - at); at = ts; }
                w.Write(new byte[] { 0xD8, 0, (byte)x.reg, (byte)x.val });
            }
            if ((long)total > at) w.Wait((long)total - at);
            var v = VgmFormat.Read(w.ToArray());
            v.Cus30Clock = L.CpuClock / 32;
            v.Cus30Is15xx = true;
            v.FadeSeconds = Math.Max(0, Math.Min(fade, seconds / 2));
            if (Log.Count == 0) v.UnsupportedChips.Add("(칩 쓰기 없음)");
            return v;
        }
    }
}
