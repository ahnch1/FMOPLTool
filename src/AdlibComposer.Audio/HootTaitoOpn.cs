using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AdlibComposer.Audio.Cpu;
using AdlibComposer.Formats;

namespace AdlibComposer.Audio;

/// <summary>
/// hoot 타이토 Z80 + YM2203 사운드 보드 (driver taito, type lsasquad · kabukiz …): 사운드 CPU를 흉내 낸다.
/// <para>배치는 MAME 드라이버 sound_map을 따른다.
/// lsasquad (taito/lsasquad.cpp): Z80 3MHz, ROM ~7FFFh, RAM 8000h~87FFh, YM2203 A000h · A001h (3MHz, IRQ → INT), AY C000h · C001h (3MHz), 래치 D000h,
/// NMI 끔 D400h · 켬 D800h (input_merger: 래치 있음 AND 켬 → NMI), D800h 읽기 = bit0 래치 있음 · bit1 소리 → 메인 (늘 0).
/// kabukiz (taito/tnzs.cpp tnzsb 보드의 셋째 CPU): Z80 6MHz, ROM ~7FFFh + 뱅크 8000h~BFFFh (16KB × 8, YM2203 포트 A 쓰기), RAM E000h~FFFFh,
/// YM2203 I/O 00h · 01h (3MHz, 타이머 → NMI), 래치 I/O 02h (메인이 쓰면 IRQ hold).</para>
/// <para>곡: 부팅 1초 뒤 명령, 180초를 YM2203 (+ AY) VGM으로.</para>
/// </summary>
public static class HootTaitoOpn
{
    public const double DefaultSeconds = 180, DefaultFade = 4;

    public enum Cmd { LatchNmi, LatchIrq, SharedRam }

    public sealed class Layout
    {
        public string Name;
        public double CpuClock, OpnClock, AyClock;
        public int RomEnd = 0x8000, RamStart, RamEnd;
        public int BankStart = -1, BankSize = 0x4000;   // 뱅크 창 (없으면 −1), 롬 안 뱅크 n = BankBase + n × BankSize
        public int BankBase, BankReg = -1, BankMask = 7; // BankReg = 뱅크를 고르는 메모리 자리 (없으면 YM2203 포트 A)
        public bool OpnNoIrq;                            // YM2203 IRQ가 안 이어짐 (tnzs 서브 CPU)
        public int CmdAddr = -1;                         // Cmd.SharedRam: 메인 CPU가 곡 번호를 쓰는 공유 RAM 자리
        public int Inputs = -1, InputsEnd = -1;          // 입력 · MCU 자리 (읽기 = InputValue)
        public byte InputValue = 0xFF;
        public byte[] InputValues;                       // 자리마다 읽기 값 (Inputs부터, 없으면 InputValue) — tnzs MCU C001h 상태 01h = 보낼 것 있음 · 받을 칸 빔
        public int DipRead = -1;                         // YM2203 포트 A · B 읽기 = DIP 스위치 (≥ 0이면 이 값, 기본 꺼짐 = FFh)
        public int CmdIdle = -1;                         // Cmd.SharedRam: 비어 있음 값 (부팅 때 CmdAddr에 넣음, 없으면 −1)
        public (int addr, int val)[] Pokes = new (int, int)[0];      // 부팅 전 RAM에 넣을 값 (메인 CPU 인사 등)
        public (int addr, byte[] expect, byte[] bytes)[] Patches = new (int, byte[], byte[])[0];   // 롬 고침 (메인 CPU · MCU 기다림 건너뛰기) — 원래 바이트가 expect일 때만
        public int Opn = -1, OpnIo = -1, Ay = -1;       // 메모리 · I/O 자리 (없으면 −1)
        public int Opn2 = -1;                            // 둘째 YM2203 메모리 자리 (타이머 · IRQ 안 씀, 없으면 −1)
        public int Latch = -1, LatchIo = -1, NmiOn = -1, NmiOff = -1, Status = -1;
        public Cmd Command;
        public bool OpnTimerNmi;                         // YM2203 타이머가 NMI (아니면 INT)
        public bool NmiOnAtStart = true;
        public double IrqHz;                             // 주기 INT (0 = 없음)
        public int SoundOn = -1;                         // 부팅 때 보낼 "소리 켬" 명령 (없으면 −1) — lsasquad EFh (EEh = 끔)
    }

    public static readonly Layout LsaSquad = new Layout
    {
        Name = "lsasquad", CpuClock = 3000000, OpnClock = 3000000, AyClock = 3000000, RamStart = 0x8000, RamEnd = 0x8800,
        Opn = 0xA000, Ay = 0xC000, Latch = 0xD000, NmiOff = 0xD400, NmiOn = 0xD800, Status = 0xD800, Command = Cmd.LatchNmi, SoundOn = 0xEF,
    };
    public static readonly Layout KabukiZ = new Layout
    {
        Name = "kabukiz", CpuClock = 6000000, OpnClock = 3000000, RamStart = 0xE000, RamEnd = 0x10000, BankStart = 0x8000,
        OpnIo = 0x00, LatchIo = 0x02, Command = Cmd.LatchIrq, OpnTimerNmi = true,
    };
    /// <summary>옛 tnzs 보드의 서브 CPU (taito/tnzs.cpp base_sub_map): Z80 6MHz, ROM ~7FFFh + 뱅크 8000h~9FFFh (8KB × 4, 롬 8000h~), 뱅크 A000h,
    /// YM2203 B000h (3MHz, IRQ 안 이음, 포트 A · B = DIP), 입력 · MCU C000h~C002h, RAM D000h~DFFFh, 공유 RAM E000h~EFFFh, vblank IRQ 60Hz.
    /// 서브 CPU가 입력 · 소리를 맡고 메인 CPU와는 공유 RAM으로만 이야기한다 → 메인 CPU 인사 · MCU (i8742, 롬 없음) 확인을 롬 고침으로 건너뛰고,
    /// 곡 번호는 공유 RAM의 명령 자리 (또는 16칸 큐의 첫 칸, FFh = 비어 있음)에 넣는다. 먼저 EFh (소리 켬, EEh = 끔)를 보낸다.</summary>
    public static Layout TnzsSub(string name, int cmdAddr, bool mcu = true) => new Layout
    {
        Name = name, CpuClock = 6000000, OpnClock = 3000000, RamStart = 0xD000, RamEnd = 0xF000,
        BankStart = 0x8000, BankSize = 0x2000, BankBase = 0x8000, BankReg = 0xA000, BankMask = 3,
        Opn = 0xB000, OpnNoIrq = true, Inputs = 0xC000, InputsEnd = 0xC003, IrqHz = 60, DipRead = 0xFF,
        InputValues = mcu ? new byte[] { 0x00, 0x01, 0xFF } : null,   // MCU: 자료 00h (동전 0), 상태 01h (보낼 것 있음 · 받을 칸 빔)
        Command = Cmd.SharedRam, CmdAddr = cmdAddr, CmdIdle = 0xFF, SoundOn = 0xEF,
    };

    /// <summary>mexico86 계열 사운드 CPU (taito/kikikai.cpp sound_map): Z80 6MHz, ROM ~7FFFh, 메인 CPU와 나누는 RAM 8000h~A7FFh + 제 RAM A800h~BFFFh,
    /// YM2203 C000h (3MHz, IRQ 안 이음, 포트 A · B = DIP), vblank IRQ 60Hz.</summary>
    public static Layout Mexico86Sound(string name, int cmdAddr) => new Layout
    {
        Name = name, CpuClock = 6000000, OpnClock = 3000000, RamStart = 0x8000, RamEnd = 0xC000,
        Opn = 0xC000, OpnNoIrq = true, IrqHz = 60, DipRead = 0xFF,
        Command = Cmd.SharedRam, CmdAddr = cmdAddr, CmdIdle = 0xFF, SoundOn = 0xEF,
    };

    /// <summary>Kiki Kaikai (kikikai a85-11): 부팅 롬 합 (0000h~7FFFh = 0), 명령 9FFFh (FFh = 빔), 타이토 드라이버 (EFh 소리 켬).</summary>
    public static readonly Layout Kikikai = Mexico86Sound("kikikai", 0x9FFF);
    /// <summary>Kick and Run (kicknrun a87-06): 명령 A700h.</summary>
    public static readonly Layout KickNRun = Mexico86Sound("kicknrun", 0xA700);
    /// <summary>The Legend of Kage (lkage a54-04, taito/lkage.cpp sound_map — 버블 보블과 같은 틀): Z80 4MHz, RAM 8000h~87FFh, YM2203 9000h (IRQ → INT) · A000h (4MHz),
    /// 래치 B000h, NMI 켬 B001h · 끔 B002h (래치 있음 AND 켬 → NMI, 처음엔 끔), EFh 소리 켬.</summary>
    public static readonly Layout Kage = new Layout
    {
        Name = "kage", CpuClock = 4000000, OpnClock = 4000000, RamStart = 0x8000, RamEnd = 0x8800,
        Opn = 0x9000, Opn2 = 0xA000, Latch = 0xB000, NmiOn = 0xB001, NmiOff = 0xB002, NmiOnAtStart = false, Command = Cmd.LatchNmi, SoundOn = 0xEF, DipRead = 0xFF,
    };

    private static readonly byte[] Call3 = { 0xCD }, Nop3 = { 0, 0, 0 };
    private static (int, int)[] Queue(int at) => Enumerable.Range(at + 1, 15).Select(a => (a, 0xFF)).ToArray();

    /// <summary>The New Zealand Story (tnzsjo, b53-11): 부팅 EF11h = 1 기다림, 00DBh = MCU 초기화 (5A · A5 인사), 0666h = 롬 합 (고치면 틀리므로 0692h = RET). 명령 EF10h.</summary>
    public static readonly Layout Tnzs = Patched(TnzsSub("tnzs", 0xEF10), new[] { (0xEF11, 1) }, (0x00DB, Call3, Nop3), (0x0692, new byte[] { 0xC8 }, new byte[] { 0xC9 }));
    /// <summary>Extermination (extrmatn, b06-19): tnzs와 같은 틀, MCU 초기화 01D7h.</summary>
    public static readonly Layout Extrmatn = Patched(TnzsSub("extrmatn", 0xEF10), new[] { (0xEF11, 1) }, (0x01D7, Call3, Nop3));
    /// <summary>Plump Pop (a98-11): tnzs와 같은 틀, MCU 초기화 02A7h.</summary>
    public static readonly Layout PlumpPop = Patched(TnzsSub("plumppop", 0xEF10), new[] { (0xEF11, 1) }, (0x02A7, Call3, Nop3));
    /// <summary>Chuka Taisen (b44-12w): 00C6h = 메인 CPU 인사 (E003h = 55h · AAh), 명령 큐 E005h~E014h.</summary>
    public static readonly Layout Chukatai = Patched(TnzsSub("chukatai", 0xE005), Queue(0xE005), (0x00C6, Call3, Nop3));
    /// <summary>Insector X (b97-07): 01D2h · 01EAh = 메인 CPU 인사 (EC09h = EEh, 0), 입력은 MCU 없이 C000h~, 명령 큐 EC70h~EC7Fh.</summary>
    public static readonly Layout InsectorX = Patched(TnzsSub("insectx", 0xEC70, mcu: false), Queue(0xEC70), (0x01D2, Call3, Nop3), (0x01EA, Call3, Nop3));
    /// <summary>Kageki (b35-17): 인사 없음, 입력 C000h~ (MCU 없음), 서브 CPU가 스스로 EFh를 냄. 명령 E03Eh (40h~6Fh = 목소리 표본 — 둘째 Z80 DAC, 아직 안 함).</summary>
    public static readonly Layout Kageki = Patched(Without(TnzsSub("kageki", 0xE03E, mcu: false)), new (int, int)[0]);
    /// <summary>Arkanoid - Revenge of DOH (arknoid2j, b08-06): 0A87h 롬 합 (0A9Ah → JR), MCU 인사 55h · AAh (0AFDh) · 5Ah (0B5Dh) 건너뜀. 명령 큐 E733h~E742h.</summary>
    public static readonly Layout Arkanoid2 = Patched(TnzsSub("arkanoid2", 0xE733), Queue(0xE733),
        (0x0A9A, new byte[] { 0x28, 0x07 }, new byte[] { 0x18, 0x07 }), (0x0AFD, Call3, new byte[] { 0xC3, 0x17, 0x0B }), (0x0B5D, Call3, new byte[] { 0xC3, 0x65, 0x0B }));

    private static Layout Without(Layout l) { l.SoundOn = -1; return l; }
    private static Layout Patched(Layout l, (int, int)[] pokes, params (int, byte[], byte[])[] patches) { l.Pokes = pokes; l.Patches = patches; return l; }

    public static Layout LayoutOf(string type, string archive = null)
    {
        switch ((type ?? "").Trim().ToLowerInvariant())
        {
            case "lsasquad": return LsaSquad;
            case "kabukiz": return KabukiZ;
            case "tnzs": return string.Equals((archive ?? "").Trim(), "extrmatn", StringComparison.OrdinalIgnoreCase) ? Extrmatn : Tnzs;
            case "plumppop": return PlumpPop;
            case "chukatai": return Chukatai;
            case "insectx": return InsectorX;
            case "kageki": return Kageki;
            case "arkanoid2": return Arkanoid2;
            case "kikikai": return Kikikai;
            case "kicknrun": return KickNRun;
            case "kage": return Kage;
            default: return null;
        }
    }

    public static bool Handles(string driver, string type)
    {
        return string.Equals((driver ?? "").Trim(), "taito", StringComparison.OrdinalIgnoreCase) && LayoutOf(type) != null;
    }

    public static VgmSong Render(HootArchive.Entry e, string dir, int code, double seconds = DefaultSeconds, double fade = DefaultFade)
    {
        var m = Boot(e, name => { string f = HootArchive.FindFile(dir, name); return f != null ? File.ReadAllBytes(f) : null; });
        m.Play(code);
        m.RunSeconds(seconds);
        return m.ToVgm(seconds, fade);
    }

    public static Machine Boot(HootArchive.Entry e, Func<string, byte[]> file, Layout layout = null, Dictionary<int, int> probe = null)
    {
        var lay = layout ?? LayoutOf(e.Type, e.Archive) ?? LsaSquad;
        var rom = new byte[0x20000];
        var missing = new List<string>();
        var unsupported = new HashSet<string>();
        bool any = false;
        foreach (var (type, off, text) in e.Roms)
        {
            if (type != "code") { unsupported.Add(type); continue; }
            if (off < 0 || off >= rom.Length) { unsupported.Add(type + " offset " + off); continue; }
            var d = file(text);
            if (d == null) { missing.Add(text); continue; }
            Array.Copy(d, 0, rom, off, (int)Math.Min(d.Length, rom.Length - off));
            any = true;
        }
        if (!any) missing.Add("(code)");
        foreach (var (pa, pe, pb) in lay.Patches)
        {
            if (pe == null || rom.Skip(pa).Take(pe.Length).SequenceEqual(pe)) Array.Copy(pb, 0, rom, pa, pb.Length);
            else unsupported.Add("patch " + pa.ToString("X4") + " (롬 판이 다름)");
        }
        var m = new Machine(lay, rom) { Probe = probe };
        foreach (var (ra, rv) in lay.Pokes) m.Ram[ra - lay.RamStart] = (byte)rv;
        if (lay.Command == Cmd.SharedRam && lay.CmdAddr >= 0 && lay.CmdIdle >= 0) m.Ram[lay.CmdAddr - lay.RamStart] = (byte)lay.CmdIdle;
        m.Missing.AddRange(missing);
        foreach (var u in unsupported) m.Unsupported.Add(u);
        m.RunSeconds(1);
        if (lay.SoundOn >= 0) { m.Send(lay.SoundOn); m.RunSeconds(0.1); }   // 메인 CPU가 처음에 보내는 "소리 켬" (그 전에는 곡 명령을 받아도 소리 없음)
        return m;
    }

    public sealed class Machine : IZ80Bus
    {
        public readonly Layout L;
        public readonly byte[] Rom, Ram;
        public readonly Z80 Cpu;
        public readonly List<string> Missing = new List<string>();
        public readonly HashSet<string> Unsupported = new HashSet<string>();
        /// <summary>칩 쓰기: chip 0 = YM2203, 2 = AY.</summary>
        public readonly List<(double t, int chip, int reg, int val)> Log = new List<(double, int, int, int)>();
        public int Irqs, Nmis, LatchReads;
        /// <summary>진단: 이 CPU가 쓰기 전에 읽은 RAM 자리와 횟수 (null = 안 셈) — 메인 CPU → 소리 입력 자리 찾기.</summary>
        public Dictionary<int, int> Probe;
        /// <summary>진단: PC마다 걸음 수 (null = 안 셈).</summary>
        public Dictionary<int, int> PcHits;
        private readonly bool[] written;
        public readonly Dictionary<int, int> OtherWrites = new Dictionary<int, int>(), OtherReads = new Dictionary<int, int>();

        private int latch, bank;
        private bool pending, nmiOn, nmiLine, latchIrq;
        private int opnAddr, ayAddr, opn2Addr;
        private readonly int[] opn2Reg = new int[0x10];
        private readonly int[] opnReg = new int[0x100];
        private long playStart = -1;
        private readonly double irqCycles;
        private double nextIrq;
        private bool periodicIrq;
        private int timerA, timerB, timerCtl, timerFlags;
        private long nextTimerA = long.MaxValue, nextTimerB = long.MaxValue;
        private readonly int[] last = Enumerable.Repeat(-1, 0x300).ToArray();

        public Machine(Layout layout, byte[] rom)
        {
            L = layout;
            Rom = rom;
            Ram = new byte[layout.RamEnd - layout.RamStart];
            written = new bool[Ram.Length];
            nmiOn = layout.NmiOnAtStart;
            irqCycles = layout.IrqHz > 0 ? layout.CpuClock / layout.IrqHz : double.MaxValue;
            nextIrq = irqCycles;
            Cpu = new Z80(this);
            Cpu.PC = 0; Cpu.SP = 0xFFFF; Cpu.Im = 1;
        }

        public void Play(int code)
        {
            var init = Log.Select(x => (0.0, x.chip, x.reg, x.val)).ToList();
            Log.Clear();
            Log.AddRange(init);
            playStart = Cpu.Cycles;
            Send(code & 0xFF);
        }

        /// <summary>메인 CPU가 명령 래치를 씀.</summary>
        public void Send(int code)
        {
            if (L.Command == Cmd.SharedRam) { if (L.CmdAddr >= 0) Ram[L.CmdAddr - L.RamStart] = (byte)code; return; }
            latch = code;
            pending = true;
            if (L.Command == Cmd.LatchIrq) latchIrq = true;
            UpdateNmi();
        }

        private bool NmiWanted { get { return (L.Command == Cmd.LatchNmi && pending && nmiOn) || (L.OpnTimerNmi && timerFlags != 0); } }

        private void UpdateNmi()
        {
            bool line = NmiWanted;
            if (line && !nmiLine)
            {
                Nmis++;
                Cpu.Halted = false;
                Cpu.Iff2 = Cpu.Iff1;
                Cpu.Iff1 = false;
                Push(Cpu.PC);
                Cpu.PC = 0x66;
                Cpu.Cycles += 11;
            }
            nmiLine = line;
        }

        private void Push(int v)
        {
            Cpu.SP = (Cpu.SP - 2) & 0xFFFF;
            Write(Cpu.SP, (byte)v); Write((Cpu.SP + 1) & 0xFFFF, (byte)(v >> 8));
        }

        private long TimerAPeriod { get { return Math.Max(1, (long)(72.0 * (1024 - timerA) / L.OpnClock * L.CpuClock)); } }
        private long TimerBPeriod { get { return Math.Max(1, (long)(1152.0 * (256 - timerB) / L.OpnClock * L.CpuClock)); } }

        public void RunSeconds(double s) { Run((long)(L.CpuClock * s)); }

        public void Run(long cycles)
        {
            long end = Cpu.Cycles + cycles;
            while (Cpu.Cycles < end)
            {
                long now = Cpu.Cycles;
                if (now >= nextIrq) { nextIrq += irqCycles; periodicIrq = true; }
                bool tick = false;
                if (now >= nextTimerA) { nextTimerA += TimerAPeriod; if ((timerCtl & 4) != 0) { timerFlags |= 1; tick = true; } }
                if (now >= nextTimerB) { nextTimerB += TimerBPeriod; if ((timerCtl & 8) != 0) { timerFlags |= 2; tick = true; } }
                if (tick && L.OpnTimerNmi) UpdateNmi();
                bool line = periodicIrq || latchIrq || (!L.OpnTimerNmi && !L.OpnNoIrq && timerFlags != 0);
                if (line && Cpu.Iff1)
                {
                    periodicIrq = false; latchIrq = false;   // hold: 받으면 내려감 (YM2203 타이머는 깃발을 지울 때까지)
                    Irqs++;
                    Cpu.Halted = false;
                    Cpu.Iff1 = Cpu.Iff2 = false;
                    Push(Cpu.PC);
                    Cpu.PC = 0x38;
                    Cpu.Cycles += 13;
                }
                if (Cpu.Halted)
                {
                    long next = Math.Min((long)Math.Ceiling(nextIrq), Math.Min(nextTimerA, nextTimerB));
                    Cpu.Cycles = Math.Max(Cpu.Cycles + 1, Math.Min(end, next));
                    continue;
                }
                if (PcHits != null) { PcHits.TryGetValue(Cpu.PC, out int h); PcHits[Cpu.PC] = h + 1; }
                Cpu.Step();
            }
        }

        private byte OpnRead(int a)
        {
            if ((a & 1) == 0) return (byte)(timerFlags & 3);   // 상태 (바쁨 없음)
            if (L.DipRead >= 0 && (opnAddr == 0x0E || opnAddr == 0x0F)) return (byte)L.DipRead;
            return (byte)(opnAddr < 0x10 ? opnReg[opnAddr] : 0);   // SSG 레지스터 되읽기
        }

        public byte Read(int a)
        {
            a &= 0xFFFF;
            if (a < L.RomEnd) return Rom[a];
            if (L.BankStart >= 0 && a >= L.BankStart && a < L.BankStart + L.BankSize) return Rom[(L.BankBase + bank * L.BankSize + a - L.BankStart) % Rom.Length];
            if (a >= L.RamStart && a < L.RamEnd)
            {
                if (Probe != null && !written[a - L.RamStart]) { Probe.TryGetValue(a, out int n); Probe[a] = n + 1; }
                return Ram[a - L.RamStart];
            }
            if (a >= L.Inputs && a < L.InputsEnd) return L.InputValues != null && a - L.Inputs < L.InputValues.Length ? L.InputValues[a - L.Inputs] : L.InputValue;
            if (L.Opn >= 0 && (a & ~1) == L.Opn) return OpnRead(a);
            if (L.Opn2 >= 0 && (a & ~1) == L.Opn2) return (byte)((a & 1) == 0 ? 0 : opn2Addr < 0x10 ? opn2Reg[opn2Addr] : 0);
            if (a == L.Latch) return ReadLatch();
            if (a == L.Status) return (byte)(pending ? 1 : 0);   // bit0 = 래치 있음, bit1 = 소리 → 메인 (늘 비어 있음)
            if (a >= 0xE000 && a < 0xF000) return 0;   // 진단 ROM 자리
            OtherReads.TryGetValue(a, out int c); OtherReads[a] = c + 1;
            return 0xFF;
        }

        private byte ReadLatch()
        {
            LatchReads++;
            pending = false;
            UpdateNmi();
            return (byte)latch;
        }

        public void Write(int a, byte v)
        {
            a &= 0xFFFF;
            if (a >= L.RamStart && a < L.RamEnd) { Ram[a - L.RamStart] = v; written[a - L.RamStart] = true; return; }
            if (a == L.BankReg) { bank = v & L.BankMask; return; }
            if (a < L.RomEnd || (L.BankStart >= 0 && a >= L.BankStart && a < L.BankStart + L.BankSize)) return;
            if (L.Opn >= 0 && (a & ~1) == L.Opn) { OpnPort(a & 1, v); return; }
            if (L.Opn2 >= 0 && (a & ~1) == L.Opn2)
            {
                if ((a & 1) == 0) opn2Addr = v;
                else { if (opn2Addr < 0x10) opn2Reg[opn2Addr] = v; if (opn2Addr == 0x27) Emit(1, 0x27, v & 0xC0); else if (opn2Addr >= 0x24 && opn2Addr <= 0x26 || opn2Addr == 0x0E || opn2Addr == 0x0F) { } else Emit(1, opn2Addr, v); }
                return;
            }
            if (L.Ay >= 0 && a == L.Ay) { ayAddr = v & 15; return; }
            if (L.Ay >= 0 && a == L.Ay + 1) { if (ayAddr < 14) Emit(2, ayAddr, v); return; }
            if (a == L.NmiOn) { nmiOn = true; UpdateNmi(); return; }
            if (a == L.NmiOff) { nmiOn = false; UpdateNmi(); return; }
            if (a == L.Latch) return;   // 소리 → 메인 래치
            OtherWrites.TryGetValue(a, out int c); OtherWrites[a] = c + 1;
        }

        public byte In(int port)
        {
            port &= 0xFF;
            if (L.OpnIo >= 0 && (port & ~1) == L.OpnIo) return OpnRead(port);
            if (port == L.LatchIo) return ReadLatch();
            return 0xFF;
        }

        public void Out(int port, byte v)
        {
            port &= 0xFF;
            if (L.OpnIo >= 0 && (port & ~1) == L.OpnIo) { OpnPort(port & 1, v); return; }
            OtherWrites.TryGetValue(0x10000 | port, out int c); OtherWrites[0x10000 | port] = c + 1;
        }

        private void OpnPort(int a1, int v)
        {
            if (a1 == 0) { opnAddr = v; return; }
            int reg = opnAddr;
            if (reg < 0x10) opnReg[reg] = v;
            switch (reg)
            {
                case 0x0E: if (L.BankStart >= 0 && L.BankReg < 0 && v != 0xFF) bank = v & 7; return;   // 포트 A = 뱅크 (kabukiz sound_bank_w)
                case 0x0F: return;   // 포트 B (kabukiz DAC — 아직 안 씀)
                case 0x24: timerA = (timerA & 3) | (v << 2); return;
                case 0x25: timerA = (timerA & 0x3FC) | (v & 3); return;
                case 0x26: timerB = v; return;
                case 0x27:
                    {
                        int old = timerCtl;
                        timerCtl = v;
                        if ((v & 0x10) != 0) timerFlags &= ~1;
                        if ((v & 0x20) != 0) timerFlags &= ~2;
                        if ((v & 1) != 0 && (old & 1) == 0) nextTimerA = Cpu.Cycles + TimerAPeriod; else if ((v & 1) == 0) nextTimerA = long.MaxValue;
                        if ((v & 2) != 0 && (old & 2) == 0) nextTimerB = Cpu.Cycles + TimerBPeriod; else if ((v & 2) == 0) nextTimerB = long.MaxValue;
                        if (L.OpnTimerNmi) UpdateNmi();
                        Emit(0, reg, v & 0xC0);
                        return;
                    }
            }
            Emit(0, reg, v);
        }

        private void Emit(int chip, int reg, int val)
        {
            bool keep = chip <= 1 && (reg == 0x28 || reg == 0x0D || (reg >= 0xA0 && reg <= 0xAE)) || chip == 2 && reg == 13;   // 27h는 모드 비트만 내므로 같으면 버림 (kabukiz는 타이머 NMI마다 다시 씀)
            if (!keep && last[chip << 8 | reg] == val) return;
            last[chip << 8 | reg] = val;
            if (playStart < 0) playStart = Cpu.Cycles;
            Log.Add((Math.Max(0, (Cpu.Cycles - playStart) * VgmSong.Rate / L.CpuClock), chip, reg, val));
        }

        public VgmSong ToVgm(double seconds, double fade)
        {
            var w = new VgmWriter { System = "Taito Z80 + YM2203 (hoot)", Notes = "hoot taito " + L.Name };
            bool two = Log.Any(x => x.chip == 1);
            w.SetClock(VgmWriter.ClockYm2203, L.OpnClock, two ? 0x40000000u : 0);   // bit30 = YM2203 둘 (둘째 = 명령 A5h)
            bool ay = Log.Any(x => x.chip == 2);
            if (ay) w.SetClock(VgmWriter.ClockAy8910, L.AyClock);
            double total = seconds * VgmSong.Rate;
            long at = 0;
            foreach (var x in Log.OrderBy(x => x.t))
            {
                long ts = (long)Math.Min(total, Math.Max(0, x.t));
                if (ts > at) { w.Wait(ts - at); at = ts; }
                if (x.chip == 0) w.Write(0x55, x.reg, x.val); else if (x.chip == 1) w.Write(0xA5, x.reg, x.val); else w.Write(0xA0, x.reg, x.val);
            }
            if ((long)total > at) w.Wait((long)total - at);
            var v = VgmFormat.Read(w.ToArray());
            v.FadeSeconds = Math.Max(0, Math.Min(fade, seconds / 2));
            if (Log.Count == 0) v.UnsupportedChips.Add("(칩 쓰기 없음)");
            return v;
        }
    }
}
