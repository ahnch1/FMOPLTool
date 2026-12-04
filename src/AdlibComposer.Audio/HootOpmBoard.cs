using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AdlibComposer.Audio.Cpu;
using AdlibComposer.Formats;

namespace AdlibComposer.Audio;

/// <summary>
/// hoot 아케이드 Z80 + YM2151 (+ OKIM6295 × 1~2) 사운드 보드: 보드를 그대로 흉내 내고 Z80 사운드 ROM을 돌린다.
/// <para>보드 배치는 MAME와 같게 (<see cref="Layout"/>): CPS1 = ROM 0000h~7FFFh + 뱅크 8000h~BFFFh (F004h bit0 → ROM 8000h + n × 4000h), RAM D000h~D7FFh,
/// YM2151 F000h · F001h, OKI F002h, 핀7 F006h, 래치 F008h (드라이버가 바뀌었는지 보며 읽음, NMI 없음).
/// Double Dragon 2 · Combatribes = ROM 0000h~7FFFh, RAM 8000h~87FFh, YM2151 8800h, OKI 9800h, 래치 A000h (쓰면 NMI).
/// Double Dragon 3 = ROM 0000h~BFFFh, RAM C000h~C7FFh, YM2151 C800h, OKI D800h, 래치 E000h (NMI), OKI 뱅크 E800h.
/// <see cref="Layout.Io"/>면 칩 · 래치 · 뱅크 자리가 Z80 I/O 포트 (아래 8비트) — 카네코 Blazeon · Wing Force, 케이브 Z80 보드.</para>
/// <para>YM2151 타이머 A · B 넘침 = IRQ (<see cref="Layout.YmIrq"/>, 플래그를 지울 때까지). 래치는 폴링 · NMI · IRQ (읽거나 받음 자리에 쓸 때까지) 중 하나.
/// OKI 읽기 = 울리는 음성 (구절 표의 길이로 계산). OKI ROM 뱅크는 64KB 쪽 단위로 기억해 VGM NMK112 칸 (0xB8 0x0E · 0x10~0x13)으로, 256KB 통째 뱅크는 0x0F로.</para>
/// <para>곡: rom code = Z80 ROM, pcm · adpcm · pcm1 = OKI 1, pcm2 · adpcm2 = OKI 2. 부팅 뒤 곡 코드를 래치에 (16비트 래치면 위 바이트는 <see cref="Layout.LatchHi"/>), 180초를 YM2151 + OKIM6295 VGM으로.</para>
/// </summary>
public static class HootOpmBoard
{
    public const double DefaultSeconds = 180, DefaultFade = 4;

    /// <summary>OKI ROM 뱅크 쓰기를 어떻게 풀지.</summary>
    public enum OkiBanking
    {
        /// <summary>256KB 통째 (값 = 뱅크 번호, Double Dragon 3 · Night Slashers).</summary>
        Whole,
        /// <summary>아래 4비트 → 00000h~1FFFFh, 위 4비트 → 20000h~3FFFFh (128KB 쪽, MAME cave oki_bank_w).</summary>
        Halves,
        /// <summary>값 → 20000h~3FFFFh (128KB 쪽), 00000h~1FFFFh는 고정 (MAME kaneko16 bakubrkr_oki1_map).</summary>
        High,
        /// <summary>레이징 GAL (NMK112처럼): 자리 0~2, 한 바이트 = 64KB 칸 둘 (아래 4비트 = 칸 n, 위 4비트 = 칸 n+1), 구절 표도 칸마다 (MAME raizing_oki_bankswitch_w).</summary>
        Raizing,
        /// <summary>NMK112 (포트 8개: 자리 bit2 = 칩, &amp; 3 = 64KB 칸, 값 = ROM 64KB 쪽, 두 칩 모두 구절 표도 쪽마다 — MAME nmk112.cpp 기본 page_mask).</summary>
        Nmk112,
        /// <summary>00000h~1FFFFh 고정, 값 n → 20000h~3FFFFh = ROM 20000h + n × 20000h, 값 3은 무시 (MAME nmk16 tharrier_okibank_w).</summary>
        HighPlus1,
    }

    /// <summary>보드 배치.</summary>
    public sealed class Layout
    {
        public string Name;
        public int FixedEnd = 0x8000, BankStart = -1, BankReg = -1, BankBase = 0x8000, BankMask = 1;
        public int RamStart, RamEnd;
        /// <summary>RAM 거울 (RAM 크기를 넘는 자리를 RAM 크기로 접음, 0 = 없음). Sailor Moon = C000h~FFFFh에 8KB.</summary>
        public int RamMirrorEnd;
        public int Ym, Oki, Pin7Reg = -1, OkiBankReg = -1, Latch;
        public int Oki2 = -1, Oki2BankReg = -1;
        public OkiBanking OkiBank = OkiBanking.Whole;
        public int OkiBankMask = 0xFF;
        /// <summary>칩 · 래치 · 뱅크 자리가 Z80 I/O 포트 (아래 8비트).</summary>
        public bool Io;
        public bool LatchNmi;
        /// <summary>래치가 차 있는 동안 IRQ (MAME generic_latch data_pending → IRQ). 래치를 읽거나 <see cref="LatchAck"/>에 쓰면 내림.</summary>
        public bool LatchIrq;
        public int LatchAck = -1;
        /// <summary>래치가 찼는지 읽는 자리 (차 있으면 0, 비면 1 — 레이징 E01Dh).</summary>
        public int LatchPending = -1;
        /// <summary>16비트 래치의 위 바이트 자리 (케이브 40h).</summary>
        public int LatchHi = -1;
        public int IdleLatch;
        /// <summary>부팅 뒤 메인 CPU가 먼저 보내는 인사 바이트 (-1 = 없음). Battle Garegga = 55h (받으면 C011h = 1, 그 뒤에야 곡 명령을 받음).</summary>
        public int Handshake = -1;
        /// <summary>읽으면 0인 자리 (케이브 20h = 메인 CPU 쪽 래치 상태, 0 = 메인이 다 읽음).</summary>
        public int[] ZeroReads;
        /// <summary>메인 CPU가 화면마다 보내는 빈 명령 (0 = 없음, Hz). Sailor Moon: 명령 0000h NMI마다 D897h를 올리고 본 고리가 그것을 기다림.</summary>
        public double TickHz;
        /// <summary>YM2151 IRQ가 Z80에 이어짐 (Blazeon · Battle Garegga는 아님).</summary>
        public bool YmIrq = true;
        /// <summary>YM2151 CT1 · CT2 (레지스터 1Bh bit6 · 7) = OKI 1 · 2 256KB 뱅크 (MAME fghthist sound_bankswitch_w).</summary>
        public bool YmCtOkiBank;
        /// <summary>FM이 YM2203 (OPN): 타이머 24h~27h (A = 72 × (1024 − TA) / 클럭, B = 1152 × (256 − TB) / 클럭), 상태 = <see cref="Ym"/> 읽기, VGM 55h · A5h. 아니면 YM2151.</summary>
        public bool Opn;
        /// <summary>FM이 OPL: 3812 = YM3812, 3526 = YM3526 (0 = 아님). 타이머 02h · 03h · 04h (T1 = 288 × (256 − v) / 클럭, T2 = 1152 × (256 − v) / 클럭), 상태 bit7 = IRQ · bit6 = T1 · bit5 = T2, VGM 5Ah / 5Bh (둘째 AAh / ABh).</summary>
        public int Opl;
        /// <summary>둘째 YM2203 자리 (-1 = 없음). 타이머는 IRQ에 안 이음 (첫 칩만).</summary>
        public int Ym2 = -1;
        /// <summary>YM2203 · 둘째 YM2203만 I/O 포트, 나머지는 메모리 (Task Force Harrier · Argus 계열).</summary>
        public bool YmIo;
        /// <summary><see cref="Io"/>여도 메모리로 받는 칩 자리 (NMK Macross II: 뱅크 E001h · 래치 F000h는 메모리, 칩은 포트).</summary>
        public int[] MemChips;
        /// <summary>뱅크 창 크기 (보통 4000h, Mad Gear = 8000h~CFFFh 5000h).</summary>
        public int BankWindow = 0x4000;
        /// <summary>OKI 핀7 낮음 (÷165).</summary>
        public bool OkiPin7Low;
        /// <summary>둘째 OKI가 첫째 ROM을 같이 씀 (DJ Boy oki_l · oki_r).</summary>
        public bool Oki2SharesRom;
        /// <summary>래치를 둘째 YM2203 포트 A (레지스터 0Eh 읽기)로 읽음 (Momoko 120%).</summary>
        public bool LatchOnYm2PortA;
        /// <summary>YM 상태를 읽는 다른 자리 (-1 = Ym). Mazinger: 쓰기 50h · 51h, 읽기 52h · 53h.</summary>
        public int YmStatus = -1;
        /// <summary>hoot rom pcm offset에서 뺄 값 (Hotdog Storm: hoot는 OKI ROM을 40000h에 둠, MAME는 0).</summary>
        public int PcmShift;
        /// <summary>OKI 뱅크 값을 이만큼 오른쪽으로 민 뒤 마스크 (Deniam: (값 &gt;&gt; 6) &amp; 1 = 256KB 뱅크).</summary>
        public int OkiBankShift;
        /// <summary>주기 IRQ (Hz, 받을 때까지 걸림 — MAME irq0_line_hold). 0 = 없음. Crazy Climber 2 = 8MHz / 2 / 512.</summary>
        public double IrqHz;
        /// <summary>읽으면 래치를 0으로 지우는 자리 (-1 = 없음, 읽은 값 0). Crazy Climber 2 포트 04h · Aso E000h.</summary>
        public int LatchClear = -1;
        /// <summary>hoot rom code offset에서 뺄 값 (Battle Garegga: hoot는 8000h에 둠).</summary>
        public int CodeShift;
        public double CpuClock = 3579545, YmClock = 3579545, OkiClock = 1056000, Oki2Clock;
        /// <summary>부팅 뒤 곡 명령까지 (초).</summary>
        public double BootSeconds = 1;
    }

    public static readonly Layout Cps1 = new Layout { Name = "CPS-1", FixedEnd = 0x8000, BankStart = 0x8000, BankReg = 0xF004, BankBase = 0x8000, RamStart = 0xD000, RamEnd = 0xD800, Ym = 0xF000, Oki = 0xF002, Pin7Reg = 0xF006, Latch = 0xF008, LatchNmi = false, IdleLatch = 0xFF, OkiClock = 1000000 };
    public static readonly Layout DoubleDragon2 = new Layout { Name = "Double Dragon 2", FixedEnd = 0x8000, RamStart = 0x8000, RamEnd = 0x8800, Ym = 0x8800, Oki = 0x9800, Latch = 0xA000, LatchNmi = true };
    /// <summary>테크모 16 (Final Star Force · Ganbare Ginkun · Riot, MAME tecmo16 sound_map): ROM ~EFFFh, RAM F000h~FBFFh (SP FC00h), OKI FC00h, YM2151 FC04h, 명령 FC08h (NMI), FC0Ch = 안 씀. Z80 · YM2151 4MHz, OKI 1MHz.</summary>
    public static readonly Layout Tecmo16 = new Layout { Name = "Tecmo 16", FixedEnd = 0xF000, RamStart = 0xF000, RamEnd = 0xFC00, Ym = 0xFC04, Oki = 0xFC00, Latch = 0xFC08, LatchNmi = true, CpuClock = 4000000, YmClock = 4000000, OkiClock = 1000000, BootSeconds = 3 };
    public static readonly Layout DoubleDragon3 = new Layout { Name = "Double Dragon 3", FixedEnd = 0xC000, RamStart = 0xC000, RamEnd = 0xC800, Ym = 0xC800, Oki = 0xD800, Latch = 0xE000, LatchNmi = true, OkiBankReg = 0xE800 };

    // MAME bionicc: ROM ~7FFFh, 8000h · 8001h YM2151 (상태 폴링, IRQ 안 씀), A000h 명령 (NMI), RAM C000h~C7FFh, OKI 없음
    public static readonly Layout BionicCommando = new Layout { Name = "Capcom Bionic Commando", FixedEnd = 0x8000, RamStart = 0xC000, RamEnd = 0xC800, Ym = 0x8000, Oki = 0x10000, Latch = 0xA000, LatchNmi = true };

    // MAME dbz sound_map (반프레스토 Dragon Ball Z 1 · 2): ROM ~7FFFh, RAM 8000h~BFFFh, YM2151 C000h (IRQ), OKI D000h, 명령 E000h (NMI), Z80 · YM 4MHz, OKI 1.056MHz
    public static readonly Layout DragonBallZ = new Layout { Name = "Banpresto Dragon Ball Z", FixedEnd = 0x8000, RamStart = 0x8000, RamEnd = 0xC000, Ym = 0xC000, Oki = 0xD000, Latch = 0xE000, LatchNmi = true, CpuClock = 4000000, YmClock = 4000000, OkiClock = 1056000 };

    // MAME ultraman sound_map (반프레스토 Ultraman): ROM ~7FFFh, RAM 8000h~BFFFh, 명령 C000h (NMI), D000h NMI 켬, OKI E000h, YM2151 F000h, Z80 · YM 4MHz, OKI 1.056MHz
    public static readonly Layout Ultraman = new Layout { Name = "Banpresto Ultraman", FixedEnd = 0x8000, RamStart = 0x8000, RamEnd = 0xC000, Ym = 0xF000, Oki = 0xE000, Latch = 0xC000, LatchNmi = true, CpuClock = 4000000, YmClock = 4000000, OkiClock = 1056000 };

    // MAME dooyong bluehawk_sound_map (Super-X · R-Shark): ROM ~EFFFh, RAM F000h~F7FFh, 명령 F800h (폴링), YM2151 F808h (IRQ), OKI F80Ah. Z80 · YM 4MHz, OKI 1MHz (dooyong_68k)
    public static readonly Layout DooyongSuperX = new Layout { Name = "Dooyong Super-X", FixedEnd = 0xF000, RamStart = 0xF000, RamEnd = 0xF800, Ym = 0xF808, Oki = 0xF80A, Latch = 0xF800, CpuClock = 4000000, YmClock = 4000000, OkiClock = 1000000 };

    // MAME kaneko16 blazeon_soundmem · blazeon_soundport: ROM ~BFFFh, RAM C000h~DFFFh, 포트 02h · 03h YM2151 (IRQ 안 이음), 06h 명령 (NMI). Z80 · YM 4MHz, OKI 없음
    public static readonly Layout KanekoBlazeon = new Layout { Name = "Kaneko Blaze On", Io = true, FixedEnd = 0xC000, RamStart = 0xC000, RamEnd = 0xE000, Ym = 0x02, Oki = -1, Latch = 0x06, LatchNmi = true, YmIrq = false, CpuClock = 4000000, YmClock = 4000000 };

    // MAME kaneko16 wingforc_soundport: Blazeon + 0Ah OKI, 0Ch OKI 뱅크 (& 3 → 20000h~3FFFFh). OKI 16MHz / 16 핀7 높음
    public static readonly Layout KanekoWingForce = new Layout { Name = "Kaneko Wing Force", Io = true, FixedEnd = 0xC000, RamStart = 0xC000, RamEnd = 0xE000, Ym = 0x02, Oki = 0x0A, OkiBankReg = 0x0C, OkiBank = OkiBanking.High, OkiBankMask = 3, Latch = 0x06, LatchNmi = true, YmIrq = false, CpuClock = 4000000, YmClock = 4000000, OkiClock = 1000000 };

    // MAME fghthist z80_sound_map (Night Slashers): ROM ~7FFFh, RAM 8000h~87FFh, YM2151 A000h (IRQ), OKI B000h · C000h, 명령 D000h (차 있으면 IRQ, 읽으면 내림).
    // YM2151 CT1 · CT2 = OKI 1 · 2 뱅크. Z80 · YM 32.22MHz / 9, OKI 1 = / 32, OKI 2 = / 16 (둘 다 핀7 높음)
    public static readonly Layout NightSlashers = new Layout { Name = "Data East Night Slashers", FixedEnd = 0x8000, RamStart = 0x8000, RamEnd = 0x8800, Ym = 0xA000, Oki = 0xB000, Oki2 = 0xC000, Latch = 0xD000, LatchIrq = true, YmCtOkiBank = true, CpuClock = 32220000 / 9.0, YmClock = 32220000 / 9.0, OkiClock = 32220000 / 32.0, Oki2Clock = 32220000 / 16.0 };

    // MAME raizing bgaregga_sound_z80_mem: ROM 0000h~7FFFh + 뱅크 8000h~BFFFh (E00Ah & 7 × 4000h), RAM C000h~DFFFh, YM2151 E000h (IRQ 안 이음), OKI E004h, OKI 뱅크 E006h~E008h,
    // 명령 E01Ch (차 있으면 IRQ, E00Ch에 쓰면 내림), E01Dh = 비었으면 1. Z80 · YM 4MHz, OKI 2MHz 핀7 높음
    public static readonly Layout RaizingGaregga = new Layout { Name = "Raizing Battle Garegga", FixedEnd = 0x8000, BankStart = 0x8000, BankReg = 0xE00A, BankBase = 0, BankMask = 7, RamStart = 0xC000, RamEnd = 0xE000, Ym = 0xE000, Oki = 0xE004, OkiBankReg = 0xE006, OkiBank = OkiBanking.Raizing, Latch = 0xE01C, LatchIrq = true, LatchAck = 0xE00C, LatchPending = 0xE01D, Handshake = 0x55, YmIrq = false, CodeShift = 0x8000, CpuClock = 4000000, YmClock = 4000000, OkiClock = 2000000 };

    // MAME cave sailormn_sound_map · sailormn_sound_portmap (Air Gallet · Sailor Moon): ROM 0000h~3FFFh + 뱅크 4000h~7FFFh (포트 00h & 1Fh × 4000h), RAM C000h~DFFFh (E000h~FFFFh 거울),
    // 포트 30h · 40h = 16비트 명령 아래 · 위 (쓰면 NMI), 50h · 51h YM2151 (IRQ), 60h · 80h OKI 1 · 2, 70h · C0h OKI 뱅크 (아래 · 위 128KB 쪽). Z80 8MHz, YM 4MHz, OKI 2.112MHz
    public static readonly Layout CaveSailorMoon = new Layout { Name = "Cave Air Gallet / Sailor Moon", Io = true, FixedEnd = 0x4000, BankStart = 0x4000, BankReg = 0x00, BankBase = 0, BankMask = 0x1F, RamStart = 0xC000, RamEnd = 0xE000, RamMirrorEnd = 0x10000, Ym = 0x50, Oki = 0x60, OkiBankReg = 0x70, Oki2 = 0x80, Oki2BankReg = 0xC0, OkiBank = OkiBanking.Halves, OkiBankMask = 0xF, Latch = 0x30, LatchHi = 0x40, LatchNmi = true, ZeroReads = new[] { 0x20 }, TickHz = 60, CpuClock = 8000000, YmClock = 4000000, OkiClock = 2112000 };

    // MAME cave hotdogst_sound_map · metmqstr_sound_portmap (Metamoqester): ROM 0000h~3FFFh + 뱅크 4000h~7FFFh (포트 00h & 0Fh), RAM E000h~FFFFh,
    // 포트 30h · 40h 명령 (NMI), 50h · 51h YM2151 (IRQ), 60h · 80h OKI 1 · 2, 70h · 90h OKI 뱅크 (& 7). Z80 8MHz, YM 4MHz, OKI 2MHz
    public static readonly Layout CaveMetamoqester = new Layout { Name = "Cave Metamoqester", Io = true, FixedEnd = 0x4000, BankStart = 0x4000, BankReg = 0x00, BankBase = 0, BankMask = 0xF, RamStart = 0xE000, RamEnd = 0x10000, Ym = 0x50, Oki = 0x60, OkiBankReg = 0x70, Oki2 = 0x80, Oki2BankReg = 0x90, OkiBank = OkiBanking.Halves, OkiBankMask = 7, Latch = 0x30, LatchHi = 0x40, LatchNmi = true, ZeroReads = new[] { 0x20 }, CpuClock = 8000000, YmClock = 4000000, OkiClock = 2000000 };

    // ---- YM2203 보드 (U1-c, v2.5.17) — MAME 사운드 맵 ----
    // 케이브 cave.cpp mazinger: ROM ~3FFFh + 뱅크 4000h (포트 00h & 7), RAM C000h~C7FFh · F800h~FFFFh, 30h 명령 (NMI), 50h · 51h YM2203 (상태 52h), 70h OKI, 74h OKI 뱅크 (아래 · 위 128KB). Z80 · YM 4MHz, OKI 1.056MHz
    public static readonly Layout CaveMazinger = new Layout { Name = "Cave Mazinger Z", Opn = true, Io = true, FixedEnd = 0x4000, BankStart = 0x4000, BankReg = 0x00, BankBase = 0, BankMask = 7, RamStart = 0xC000, RamEnd = 0x10000, Ym = 0x50, Oki = 0x70, OkiBankReg = 0x74, OkiBank = OkiBanking.Halves, OkiBankMask = 0x33, Latch = 0x30, LatchNmi = true, Handshake = 0x55, YmStatus = 0x52, ZeroReads = new[] { 0x53 }, CpuClock = 4000000, YmClock = 4000000, OkiClock = 1056000 };
    // (Mazinger: 부팅 뒤 메인이 55h를 보내야 받음 (NMI 1E2h), 본 고리가 52h 타이머 플래그를 폴링)
    // 케이브 hotdogst: ROM ~3FFFh + 뱅크 4000h (00h & 0Fh), RAM E000h~, 30h · 40h 16비트 명령 (NMI), 50h YM2203, 60h OKI, 70h OKI 뱅크. Z80 · YM 4MHz, OKI 2MHz
    public static readonly Layout CaveHotdogStorm = new Layout { Name = "Cave Hotdog Storm", Opn = true, Io = true, FixedEnd = 0x4000, BankStart = 0x4000, BankReg = 0x00, BankBase = 0, BankMask = 0xF, RamStart = 0xE000, RamEnd = 0x10000, Ym = 0x50, Oki = 0x60, OkiBankReg = 0x70, OkiBank = OkiBanking.Halves, OkiBankMask = 0x33, Latch = 0x40, LatchHi = 0x30, LatchNmi = true, PcmShift = 0x40000, ZeroReads = new[] { 0x20 }, CpuClock = 4000000, YmClock = 4000000, OkiClock = 2000000 };   // hoot 코드 위 바이트 (6Dh = 음악) → 30h, 아래 = 곡 번호 → 40h
    // 케이브 pwrinst2 (Power Instinct Legends): ROM ~7FFFh + 뱅크 8000h (80h & 7), RAM E000h~, 00h · 08h OKI × 2, 10h~17h NMK112, 40h YM2203, 60h 명령 위 · 70h 아래 (NMI). Z80 8MHz, YM 4MHz, OKI 3MHz 핀7 낮음
    public static readonly Layout CavePowerInstinct2 = new Layout { Name = "Cave Power Instinct 2", Opn = true, Io = true, FixedEnd = 0x8000, BankStart = 0x8000, BankReg = 0x80, BankBase = 0, BankMask = 7, RamStart = 0xE000, RamEnd = 0x10000, Ym = 0x40, Oki = 0x00, Oki2 = 0x08, OkiBankReg = 0x10, OkiBank = OkiBanking.Nmk112, Latch = 0x70, LatchHi = 0x60, LatchNmi = true, CpuClock = 8000000, YmClock = 4000000, OkiClock = 3000000, OkiPin7Low = true };
    // NMK nmk16 powerins: ROM ~BFFFh, RAM C000h~DFFFh, 명령 E000h (메모리, 폴링), 포트 00h YM2203 (IRQ), 80h · 88h OKI × 2, 90h~97h NMK112. Z80 6MHz, YM 1.5MHz, OKI 4MHz 핀7 낮음
    public static readonly Layout NmkPowerInstinct = new Layout { Name = "NMK Power Instinct", Opn = true, Io = true, MemChips = new[] { 0xE000 }, FixedEnd = 0xC000, RamStart = 0xC000, RamEnd = 0xE000, Ym = 0x00, Oki = 0x80, Oki2 = 0x88, OkiBankReg = 0x90, OkiBank = OkiBanking.Nmk112, Latch = 0xE000, CpuClock = 6000000, YmClock = 1500000, OkiClock = 4000000, OkiPin7Low = true };
    // NMK nmk16 macross2 · tdragon2: ROM ~7FFFh + 뱅크 8000h (E001h & 7, 메모리), RAM C000h~DFFFh, 명령 F000h (메모리, 폴링), 포트는 powerins와 같음
    public static readonly Layout NmkMacross2 = new Layout { Name = "NMK Macross II", Opn = true, Io = true, MemChips = new[] { 0xE001, 0xF000 }, FixedEnd = 0x8000, BankStart = 0x8000, BankReg = 0xE001, BankBase = 0, BankMask = 7, RamStart = 0xC000, RamEnd = 0xE000, Ym = 0x00, Oki = 0x80, Oki2 = 0x88, OkiBankReg = 0x90, OkiBank = OkiBanking.Nmk112, Latch = 0xF000, CpuClock = 6000000, YmClock = 1500000, OkiClock = 4000000, OkiPin7Low = true };
    // NMK nmk16 tharrier · manybloc: ROM ~BFFFh, RAM C000h~C7FFh, 명령 F000h (폴링), F400h · F500h OKI × 2, F600h · F700h OKI 뱅크 (위 128KB, +1), 포트 00h YM2203. Z80 4.9152MHz (manybloc 3MHz), YM 1.5MHz, OKI 4MHz 핀7 낮음
    public static readonly Layout NmkTaskForceHarrier = new Layout { Name = "NMK Task Force Harrier", Opn = true, YmIo = true, FixedEnd = 0xC000, RamStart = 0xC000, RamEnd = 0xC800, Ym = 0x00, Oki = 0xF400, Oki2 = 0xF500, OkiBankReg = 0xF600, Oki2BankReg = 0xF700, OkiBank = OkiBanking.HighPlus1, Latch = 0xF000, CpuClock = 4915200, YmClock = 1500000, OkiClock = 4000000, OkiPin7Low = true };
    // 카네코 airbustr: ROM ~7FFFh + 뱅크 8000h (00h & 7), RAM C000h~DFFFh, 02h YM2203, 04h OKI, 06h 명령 (NMI). Z80 6MHz, YM 3MHz, OKI 3MHz 핀7 낮음
    public static readonly Layout KanekoAirBuster = new Layout { Name = "Kaneko Air Buster", Opn = true, Io = true, FixedEnd = 0x8000, BankStart = 0x8000, BankReg = 0x00, BankBase = 0, BankMask = 7, RamStart = 0xC000, RamEnd = 0xE000, Ym = 0x02, Oki = 0x04, Latch = 0x06, LatchNmi = true, CpuClock = 6000000, YmClock = 3000000, OkiClock = 3000000, OkiPin7Low = true };
    // 카네코 djboy: 같은 뱅크 · RAM, 02h YM2203, 04h 명령 (NMI), 06h · 07h OKI × 2 (같은 ROM). OKI 1.5MHz 핀7 낮음
    public static readonly Layout KanekoDjBoy = new Layout { Name = "Kaneko DJ Boy", Opn = true, Io = true, FixedEnd = 0x8000, BankStart = 0x8000, BankReg = 0x00, BankBase = 0, BankMask = 7, RamStart = 0xC000, RamEnd = 0xE000, Ym = 0x02, Oki = 0x06, Oki2 = 0x07, Oki2SharesRom = true, Latch = 0x04, LatchNmi = true, CpuClock = 6000000, YmClock = 3000000, OkiClock = 1500000, OkiPin7Low = true };
    // 카네코 hvyunit: 뱅크 00h & 3, RAM C000h~C7FFh, 02h YM2203, 04h 명령 (NMI), OKI 없음
    public static readonly Layout KanekoHeavyUnit = new Layout { Name = "Kaneko Heavy Unit", Opn = true, Io = true, FixedEnd = 0x8000, BankStart = 0x8000, BankReg = 0x00, BankBase = 0, BankMask = 3, RamStart = 0xC000, RamEnd = 0xC800, Ym = 0x02, Oki = -1, Latch = 0x04, LatchNmi = true, CpuClock = 6000000, YmClock = 3000000 };
    // 캡콤 lastduel: ROM ~DFFFh, RAM E000h~E7FFh, E800h · F000h YM2203 × 2, F800h 명령 (폴링). Z80 · YM 3.579545MHz
    public static readonly Layout CapcomLastDuel = new Layout { Name = "Capcom Last Duel", Opn = true, FixedEnd = 0xE000, RamStart = 0xE000, RamEnd = 0xE800, Ym = 0xE800, Ym2 = 0xF000, Oki = -1, Latch = 0xF800, CpuClock = 3579545, YmClock = 3579545 };
    // 캡콤 madgear: ROM ~7FFFh + 뱅크 8000h~CFFFh (F00Ah & 1, ROM 8000h부터 4000h 단위), RAM D000h~D7FFh, F000h · F002h YM2203 × 2, F004h OKI, F006h 명령. OKI 1MHz 핀7 높음
    public static readonly Layout CapcomMadGear = new Layout { Name = "Capcom Mad Gear", Opn = true, FixedEnd = 0x8000, BankStart = 0x8000, BankWindow = 0x5000, BankReg = 0xF00A, BankBase = 0x8000, BankMask = 1, RamStart = 0xD000, RamEnd = 0xD800, Ym = 0xF000, Ym2 = 0xF002, Oki = 0xF004, Latch = 0xF006, CpuClock = 3579545, YmClock = 3579545, OkiClock = 1000000 };
    // 잘레코 argus · valtric: ROM ~7FFFh, RAM 8000h~87FFh, 명령 C000h (폴링), 포트 00h YM2203 (IRQ), (valtric 80h 둘째). Z80 5MHz, YM 1.5MHz
    public static readonly Layout JalecoArgus = new Layout { Name = "Jaleco Argus", Opn = true, YmIo = true, FixedEnd = 0x8000, RamStart = 0x8000, RamEnd = 0x8800, Ym = 0x00, Oki = -1, Latch = 0xC000, CpuClock = 5000000, YmClock = 1500000 };
    public static readonly Layout JalecoValtric = new Layout { Name = "Jaleco Valtric", Opn = true, YmIo = true, FixedEnd = 0x8000, RamStart = 0x8000, RamEnd = 0x8800, Ym = 0x00, Ym2 = 0x80, Oki = -1, Latch = 0xC000, CpuClock = 5000000, YmClock = 1500000 };
    // 잘레코 butasan: ROM ~BFFFh, RAM C000h~C7FFh, 명령 E000h, 포트 00h · 80h YM2203 × 2
    public static readonly Layout JalecoButasan = new Layout { Name = "Jaleco Butasan", Opn = true, YmIo = true, FixedEnd = 0xC000, RamStart = 0xC000, RamEnd = 0xC800, Ym = 0x00, Ym2 = 0x80, Oki = -1, Latch = 0xE000, CpuClock = 5000000, YmClock = 1500000 };
    // 잘레코 momoko: ROM ~7FFFh, RAM 8000h~87FFh, A000h · C000h YM2203 × 2, 명령 = 둘째 YM 포트 A, IRQ 없음 (폴링). Z80 2.5MHz, YM 1.25MHz
    public static readonly Layout JalecoMomoko = new Layout { Name = "Jaleco Momoko 120%", Opn = true, FixedEnd = 0x8000, RamStart = 0x8000, RamEnd = 0x8800, Ym = 0xA000, Ym2 = 0xC000, Oki = -1, Latch = -1, LatchOnYm2PortA = true, YmIrq = false, CpuClock = 2500000, YmClock = 1250000 };
    // 잘레코 skyfox (Exerizer): ROM ~7FFFh, RAM 8000h~87FFh, A000h · C000h YM2203 × 2, B000h 명령, IRQ 없음. Z80 · YM 1.789772MHz
    public static readonly Layout JalecoSkyFox = new Layout { Name = "Jaleco Sky Fox", Opn = true, FixedEnd = 0x8000, RamStart = 0x8000, RamEnd = 0x8800, Ym = 0xA000, Ym2 = 0xC000, Oki = -1, Latch = 0xB000, YmIrq = false, CpuClock = 1789772, YmClock = 1789772 };

    // ---- YM3812 · YM3526 보드 (U1-d, v2.5.18) — MAME 사운드 맵 ----
    // 데니암 deniam16b (Karian Cross · Logic Pro): ROM ~F7FFh, RAM F800h~, 포트 01h 명령 (NMI), 02h YM3812 (IRQ), 05h OKI, 07h OKI 뱅크 ((값 >> 6) & 1 = 256KB). Z80 6.25MHz, YM 4.1667MHz, OKI 1.0417MHz 핀7 높음
    public static readonly Layout Deniam16 = new Layout { Name = "Deniam 16", Opl = 3812, Io = true, FixedEnd = 0xF800, RamStart = 0xF800, RamEnd = 0x10000, Ym = 0x02, Oki = 0x05, OkiBankReg = 0x07, OkiBankShift = 6, OkiBankMask = 1, Latch = 0x01, LatchNmi = true, CpuClock = 6250000, YmClock = 25000000 / 6.0, OkiClock = 25000000 / 24.0 };
    // f32 crospang (Cross Pang · Heuk Sun Baek Sa): ROM ~BFFFh, RAM C000h~C7FFh, 포트 00h YM3812 (IRQ), 02h OKI, 06h 명령 (폴링 — MAME 래치에 콜백 없음). Z80 · YM 3.579545MHz, OKI 894.886kHz
    public static readonly Layout CrossPang = new Layout { Name = "F2 System Cross Pang", Opl = 3812, Io = true, FixedEnd = 0xC000, RamStart = 0xC000, RamEnd = 0xC800, Ym = 0x00, Oki = 0x02, Latch = 0x06, CpuClock = 3579545, YmClock = 3579545, OkiClock = 14318181 / 16.0 };
    // 테크모 spbactn (Super Pinball Action): ROM ~EFFFh, RAM F000h~F7FFh, F800h OKI, F810h YM3812 (IRQ), FC20h 명령 (NMI). Z80 · YM 4MHz, OKI 1MHz
    public static readonly Layout TecmoPinballAction = new Layout { Name = "Tecmo Super Pinball Action", Opl = 3812, FixedEnd = 0xF000, RamStart = 0xF000, RamEnd = 0xF800, Oki = 0xF800, Ym = 0xF810, Latch = 0xFC20, LatchNmi = true, CpuClock = 4000000, YmClock = 4000000, OkiClock = 1000000 };
    // 윤성 yunsun16 magicbub: ROM ~DFFFh, RAM E000h~E7FFh, 포트 10h YM3812 (IRQ), 18h 명령 (쓰면 NMI), 1Ch OKI. Z80 · YM 4MHz, OKI 1MHz
    public static readonly Layout YunsungMagicBubble = new Layout { Name = "Yunsung Magic Bubble", Opl = 3812, Io = true, FixedEnd = 0xE000, RamStart = 0xE000, RamEnd = 0xE800, Ym = 0x10, Oki = 0x1C, Latch = 0x18, LatchNmi = true, CpuClock = 4000000, YmClock = 4000000, OkiClock = 1000000 };
    // 카네코 snowbros: ROM ~7FFFh, RAM 8000h~87FFh, 포트 02h YM3812 (IRQ), 04h 명령 (NMI). Z80 6MHz, YM 3MHz
    public static readonly Layout SnowBros = new Layout { Name = "Toaplan Snow Bros.", Opl = 3812, Io = true, FixedEnd = 0x8000, RamStart = 0x8000, RamEnd = 0x8800, Ym = 0x02, Oki = -1, Latch = 0x04, LatchNmi = true, CpuClock = 6000000, YmClock = 3000000 };
    // 니치부츠 armedf cclimbr2 · legion: ROM ~BFFFh, RAM C000h~FFFFh, 포트 00h YM3526 (IRQ 안 이음), 02h · 03h DAC (버림), 04h 읽기 = 래치 지움, 06h 명령 (폴링), 주기 IRQ 8MHz / 2 / 512. Z80 · YM 4MHz
    public static readonly Layout NichibutsuCrazyClimber2 = new Layout { Name = "Nichibutsu Crazy Climber 2", Opl = 3526, Io = true, FixedEnd = 0xC000, RamStart = 0xC000, RamEnd = 0x10000, Ym = 0x00, Oki = -1, Latch = 0x06, LatchClear = 0x04, YmIrq = false, IrqHz = 8000000 / 2.0 / 512, CpuClock = 4000000, YmClock = 4000000 };
    // SNK aso: ROM ~BFFFh, RAM C000h~C7FFh, D000h 명령, E000h 읽기 = 래치 지움, F000h YM3526, F004h 읽기 = 명령 받음, F006h 읽기 = YM IRQ 받음. IRQ = 명령이 차 있음 | YM IRQ. Z80 · YM 4MHz
    public static readonly Layout SnkAso = new Layout { Name = "SNK ASO", Opl = 3526, FixedEnd = 0xC000, RamStart = 0xC000, RamEnd = 0xC800, Ym = 0xF000, Oki = -1, Latch = 0xD000, LatchClear = 0xE000, LatchIrq = true, LatchAck = 0xF004, ZeroReads = new[] { 0xF006 }, CpuClock = 4000000, YmClock = 4000000 };

    public static Layout LayoutOf(string driver, string type)
    {
        string d = (driver ?? "").Trim().ToLowerInvariant(), t = (type ?? "").Trim().ToLowerInvariant();
        if (d == "capcom" && t == "cps1") return Cps1;
        if (d == "capcom" && t == "bionicc") return BionicCommando;
        if (d == "technos" && (t == "ddragon2" || t == "ctribe")) return DoubleDragon2;   // Combatribes = DD2와 같은 사운드 배치 (MAME ctribe_sound_map)
        if (d == "technos" && t == "ddragon3") return DoubleDragon3;
        if (d == "tecmo" && t == "tecmo16") return Tecmo16;
        if (d == "banpresto" && t == "dbz") return DragonBallZ;
        if (d == "banpresto" && t == "ultraman") return Ultraman;
        if (d == "dooyong" && t == "superx") return DooyongSuperX;
        if (d == "atlus" && t == "blazeon") return KanekoBlazeon;
        if (d == "atlus" && t == "wingforc") return KanekoWingForce;
        if (d == "dataeast" && t == "nslasher") return NightSlashers;
        if (d == "raizing" && t == "bgaregga") return RaizingGaregga;
        if (d == "banpresto" && t == "agallet") return CaveSailorMoon;
        if (d == "banpresto" && t == "metmqstr") return CaveMetamoqester;
        if (d == "banpresto" && t == "mazinger") return CaveMazinger;
        if (d == "marble" && t == "hotdogst") return CaveHotdogStorm;
        if (d == "atlus" && t == "pwrinst2") return CavePowerInstinct2;
        if (d == "atlus" && t == "pwrinst1") return NmkPowerInstinct;
        if ((d == "banpresto" && t == "macross2") || (d == "nmk" && t == "tdragon2")) return NmkMacross2;
        if (d == "upl" && t == "tharrier") return NmkTaskForceHarrier;
        if (d == "kaneko" && t == "airbuster") return KanekoAirBuster;
        if (d == "kaneko" && t == "djboy") return KanekoDjBoy;
        if (d == "kaneko" && t == "hvyunit") return KanekoHeavyUnit;
        if (d == "capcom" && t == "lastduel") return CapcomLastDuel;
        if (d == "capcom" && t == "madgear") return CapcomMadGear;
        if (d == "jaleco" && t == "argus") return JalecoArgus;
        if (d == "jaleco" && t == "valtric") return JalecoValtric;
        if (d == "jaleco" && t == "butasan") return JalecoButasan;
        if (d == "jaleco" && t == "momoko") return JalecoMomoko;
        if (d == "jaleco" && t == "exerizer") return JalecoSkyFox;
        if (d == "deniam" && t == "deniam16b") return Deniam16;
        if (d == "f2system" && t == "crospang") return CrossPang;
        if (d == "tecmo" && t == "spbactn") return TecmoPinballAction;
        if (d == "yunsung" && t == "yunsun16") return YunsungMagicBubble;
        if (d == "toaplan" && t == "snowbros") return SnowBros;
        if (d == "nichibutsu" && t == "cclimbr2") return NichibutsuCrazyClimber2;
        if (d == "snk" && t == "aso") return SnkAso;
        return null;
    }

    public static bool Handles(string driver, string type) { return LayoutOf(driver, type) != null; }

    public static VgmSong Render(HootArchive.Entry e, string dir, int code, double seconds = DefaultSeconds, double fade = DefaultFade)
    {
        var m = Boot(e, name => { string f = HootArchive.FindFile(dir, name); return f != null ? File.ReadAllBytes(f) : null; });
        m.Play(code);
        m.RunSeconds(seconds);
        return m.ToVgm(seconds, fade);
    }

    public static Machine Boot(HootArchive.Entry e, Func<string, byte[]> file)
    {
        var layout = LayoutOf(e.Driver, e.Type) ?? throw new InvalidDataException("YM2151 보드가 아닙니다: " + e.Driver + " / " + e.Type);
        var code = new List<(long off, byte[] d)>();
        var pcm = new List<(long off, byte[] d)>();
        var pcm2 = new List<(long off, byte[] d)>();
        var missing = new List<string>();
        var unsupported = new HashSet<string>();
        foreach (var (type, off0, text) in e.Roms)
        {
            var list = type == "code" ? code : type == "pcm" || type == "pcm1" || type == "adpcm" || type == "adpcm1" ? pcm : type == "pcm2" || type == "adpcm2" ? pcm2 : null;
            if (list == null) { unsupported.Add(type); continue; }
            long off = type == "code" ? off0 - layout.CodeShift : off0 - layout.PcmShift;
            if (off < 0) { unsupported.Add(type + " offset " + off0); continue; }
            var d = file(text);
            if (d == null) { missing.Add(text); continue; }
            list.Add((off, d));
        }
        if (code.Count == 0) missing.Add("(code)");
        byte[] Join(List<(long off, byte[] d)> parts, int min)
        {
            long size = Math.Max(min, parts.Count == 0 ? 0 : parts.Max(p => p.off + p.d.Length));
            var r = new byte[size];
            foreach (var (off, d) in parts) Array.Copy(d, 0, r, off, d.Length);
            return r;
        }
        var p1 = Join(pcm, 0);
        var m = new Machine(layout, Join(code, 0x10000), p1, layout.Oki2SharesRom ? p1 : Join(pcm2, 0));
        if (Environment.GetEnvironmentVariable("HOOT_PCR") != null) m.PcCount = new Dictionary<int, int>();   // 진단: 부팅부터 PC 세기
        m.Missing.AddRange(missing);
        foreach (var u in unsupported) m.Unsupported.Add(u);
        m.RunSeconds(layout.BootSeconds);
        if (layout.Handshake >= 0) { m.Send(layout.Handshake); m.RunSeconds(0.1); }
        return m;
    }

    public sealed class Machine : IZ80Bus
    {
        public readonly Layout L;
        public readonly byte[] Rom, Pcm, Pcm2;
        public readonly byte[] Ram;
        public readonly Z80 Cpu;
        public readonly List<string> Missing = new List<string>();
        public readonly HashSet<string> Unsupported = new HashSet<string>();
        /// <summary>칩 쓰기: chip 0 = YM2151 (reg, val), 1 · 2 = OKIM6295 1 · 2 (VGM 레지스터, val).</summary>
        public readonly List<(double t, int chip, int reg, int val)> Log = new List<(double, int, int, int)>();
        public int Nmis, Irqs, LatchReads, OkiStarts;
        public Dictionary<int, int> PcCount;

        private int bank, latch, ymAddr, ym2Addr;
        private readonly int[] lastOpn = Enumerable.Repeat(-1, 0x200).ToArray();
        private bool latchFull;
        private long playStart = -1;
        private readonly byte[] ymRegs = new byte[256];
        private int timerA, timerB, timerCtl, timerFlags;
        private long nextTimerA = long.MaxValue, nextTimerB = long.MaxValue, nextTick = long.MaxValue;
        private double nextIrq = double.MaxValue;
        private bool irqHold;
        private readonly Oki[] oki = { new Oki(), new Oki() };

        /// <summary>OKIM6295 하나 (울리는 음성 · 뱅크 계산용).</summary>
        private sealed class Oki
        {
            public int Pending = -1;
            public bool Pin7 = true;
            public readonly long[] VoiceEnd = new long[4];
            /// <summary>64KB 칸 0~3 → ROM 64KB 쪽 번호. Whole이면 0x0F 칸으로, 아니면 NMK112 칸으로 낸다.</summary>
            public readonly int[] Page = { 0, 1, 2, 3 };
            public bool Nmk, NmkTable;
        }

        public Machine(Layout layout, byte[] rom, byte[] pcm, byte[] pcm2 = null)
        {
            L = layout; Rom = rom; Pcm = pcm ?? new byte[0]; Pcm2 = pcm2 ?? new byte[0];
            Ram = new byte[L.RamEnd - L.RamStart];
            latch = L.IdleLatch;
            Cpu = new Z80(this);
            Cpu.PC = 0; Cpu.SP = 0xFFFF; Cpu.Im = 1;
            oki[0].Pin7 = oki[1].Pin7 = !L.OkiPin7Low;
            if (L.IrqHz > 0) nextIrq = L.CpuClock / L.IrqHz;
            if (L.OkiBank == OkiBanking.Raizing || L.OkiBank == OkiBanking.Nmk112) { oki[0].Nmk = oki[1].Nmk = true; oki[0].NmkTable = oki[1].NmkTable = true; }
            else if (L.OkiBank != OkiBanking.Whole) { oki[0].Nmk = oki[1].Nmk = true; }
        }

        public void Play(int code)
        {
            var init = Log.Select(x => (0.0, x.chip, x.reg, x.val)).ToList();
            Log.Clear();
            Log.AddRange(init);
            playStart = Cpu.Cycles;
            if (L.TickHz > 0) nextTick = Cpu.Cycles + (long)(L.CpuClock / L.TickHz);   // 부팅 중엔 보내지 않음 (Air Gallet은 부팅 중 NMI면 멈춤)
            Send(L.LatchHi >= 0 ? code & 0xFFFF : code & 0xFF);
        }

        public void Send(int code)
        {
            latch = code;
            latchFull = true;
            if (!L.LatchNmi) return;
            Nmis++;
            Cpu.Halted = false;
            Cpu.Iff2 = Cpu.Iff1;
            Cpu.Iff1 = false;
            Push(Cpu.PC);
            Cpu.PC = 0x66;
            Cpu.Cycles += 11;
        }

        private void Push(int v)
        {
            Cpu.SP = (Cpu.SP - 2) & 0xFFFF;
            Write(Cpu.SP, (byte)v); Write((Cpu.SP + 1) & 0xFFFF, (byte)(v >> 8));
        }

        // YM2151 타이머: A = 64 × (1024 − TA) / 클럭, B = 1024 × (256 − TB) / 클럭
        private long TimerAPeriod { get { return Math.Max(1, (long)(L.Opl > 0 ? 288.0 * (256 - (timerA & 0xFF)) / L.YmClock * L.CpuClock : (L.Opn ? 72.0 : 64.0) * (1024 - timerA) / L.YmClock * L.CpuClock)); } }
        private long TimerBPeriod { get { return Math.Max(1, (long)((L.Opn || L.Opl > 0 ? 1152.0 : 1024.0) * (256 - timerB) / L.YmClock * L.CpuClock)); } }

        private bool IrqLine { get { return (L.YmIrq && timerFlags != 0) || (L.LatchIrq && latchFull) || irqHold; } }

        public void RunSeconds(double s) { Run((long)(L.CpuClock * s)); }

        public void Run(long cycles)
        {
            long end = Cpu.Cycles + cycles;
            while (Cpu.Cycles < end)
            {
                long now = Cpu.Cycles;
                if (now >= nextTimerA) { nextTimerA += TimerAPeriod; if ((timerCtl & 4) != 0) timerFlags |= 1; }
                if (now >= nextTimerB) { nextTimerB += TimerBPeriod; if ((timerCtl & 8) != 0) timerFlags |= 2; }
                if (now >= nextIrq) { nextIrq += L.CpuClock / L.IrqHz; irqHold = true; }
                if (now >= nextTick) { nextTick += (long)(L.CpuClock / L.TickHz); Send(0); }
                if (IrqLine && Cpu.Iff1)
                {
                    Irqs++;
                    irqHold = false;   // 주기 IRQ는 받으면 내림
                    Cpu.Halted = false;
                    Cpu.Iff1 = Cpu.Iff2 = false;
                    Push(Cpu.PC);
                    // IM 2: 데이터 버스 FFh → 벡터 (I × 100h + FFh), IM 0 · 1 = RST 38h
                    Cpu.PC = Cpu.Im == 2 ? Read((Cpu.I << 8) | 0xFF) | (Read(((Cpu.I << 8) | 0xFF) + 1 & 0xFFFF) << 8) : 0x38;
                    Cpu.Cycles += 13;
                }
                if (Cpu.Halted)
                {
                    long next = Math.Min(end, Math.Min((long)Math.Min(nextIrq, long.MaxValue / 2), Math.Min(nextTick, Math.Min(nextTimerA, nextTimerB))));
                    Cpu.Cycles = Math.Max(Cpu.Cycles + 1, next);
                    continue;
                }
                if (PcCount != null) { PcCount.TryGetValue(Cpu.PC, out int k); PcCount[Cpu.PC] = k + 1; }
                Cpu.Step();
            }
        }

        public byte Read(int a)
        {
            a &= 0xFFFF;
            if (a < L.FixedEnd) return a < Rom.Length ? Rom[a] : (byte)0xFF;
            if (L.BankStart >= 0 && a >= L.BankStart && a < L.BankStart + L.BankWindow)
            {
                long at = L.BankBase + (long)bank * 0x4000 + (a - L.BankStart);
                return Rom[at % Rom.Length];
            }
            int ra = RamIndex(a);
            if (ra >= 0) return Ram[ra];
            return L.Io && (L.MemChips == null || Array.IndexOf(L.MemChips, a) < 0) ? (byte)0xFF : ChipRead(a);
        }

        public void Write(int a, byte v)
        {
            a &= 0xFFFF;
            int ra = RamIndex(a);
            if (ra >= 0) { Ram[ra] = v; return; }
            if (a < L.FixedEnd) return;   // ROM 자리 쓰기는 버림 (YmIo의 포트 번호와 겹치지 않게)
            if (!L.Io || (L.MemChips != null && Array.IndexOf(L.MemChips, a) >= 0)) ChipWrite(a, v);
        }

        public byte In(int port) { port &= 0xFF; return L.Io || (L.YmIo && IsYmPort(port)) ? ChipRead(port) : (byte)0xFF; }
        public void Out(int port, byte v) { port &= 0xFF; if (L.Io || (L.YmIo && IsYmPort(port))) ChipWrite(port, v); }
        private bool IsYmPort(int p) { return p == L.Ym || p == L.Ym + 1 || (L.Ym2 >= 0 && (p == L.Ym2 || p == L.Ym2 + 1)); }

        private int RamIndex(int a)
        {
            if (a >= L.RamStart && a < L.RamEnd) return a - L.RamStart;
            if (L.RamMirrorEnd > 0 && a >= L.RamEnd && a < L.RamMirrorEnd) return (a - L.RamStart) % Ram.Length;
            return -1;
        }

        private byte ChipRead(int a)
        {
            if (L.Opl > 0 && (a == L.Ym || a == L.Ym + 1)) return (byte)((timerFlags != 0 ? 0x80 : 0) | ((timerFlags & 1) << 6) | ((timerFlags & 2) << 4));   // OPL 상태
            if (L.Opl > 0 && L.Ym2 >= 0 && (a == L.Ym2 || a == L.Ym2 + 1)) return 0;
            if (a == L.Ym || (!L.Opn && a == L.Ym + 1) || (L.YmStatus >= 0 && a == L.YmStatus)) return (byte)(timerFlags & 3);   // 상태 (바쁨 없음)
            if (L.LatchOnYm2PortA && a == L.Ym2 + 1 && ym2Addr == 0x0E) { LatchReads++; return (byte)latch; }
            if (L.Opn && (a == L.Ym + 1 || (L.Ym2 >= 0 && (a == L.Ym2 || a == L.Ym2 + 1)))) return 0;
            if (a == L.Oki) return OkiStatus(0);
            if (L.Oki2 >= 0 && a == L.Oki2) return OkiStatus(1);
            if (a == L.Latch) { LatchReads++; if (L.LatchAck < 0) latchFull = false; return (byte)latch; }
            if (L.LatchHi >= 0 && a == L.LatchHi) return (byte)(latch >> 8);
            if (L.LatchPending >= 0 && a == L.LatchPending) return (byte)(latchFull ? 0 : 1);
            if (L.ZeroReads != null && Array.IndexOf(L.ZeroReads, a) >= 0) return 0;
            if (a == L.LatchClear) { latch = 0; latchFull = false; return 0; }
            if (a == L.LatchAck) { latchFull = false; return 0; }   // 읽어서 받음 (Aso F004h)
            return 0xFF;
        }

        private void ChipWrite(int a, byte v)
        {
            if (a == L.Ym) { ymAddr = v; return; }
            if (a == L.Ym + 1) { YmWrite(ymAddr, v); return; }
            if (L.Ym2 >= 0 && a == L.Ym2) { ym2Addr = v; return; }
            if (L.Ym2 >= 0 && a == L.Ym2 + 1) { if (L.Opl > 0) { if (ym2Addr < 2 || ym2Addr > 4) Emit(3, ym2Addr, v); } else OpnEmit(3, ym2Addr, v); return; }
            if (a == L.Oki) { OkiWrite(0, v); return; }
            if (L.Oki2 >= 0 && a == L.Oki2) { OkiWrite(1, v); return; }
            if (a == L.BankReg) { bank = v & L.BankMask; return; }
            if (a == L.LatchAck) { latchFull = false; return; }
            if (a == L.Pin7Reg) { oki[0].Pin7 = (v & 1) != 0; Emit(1, 0x0C, oki[0].Pin7 ? 1 : 0); return; }
            if (L.OkiBankReg >= 0 && L.OkiBank == OkiBanking.Raizing && a >= L.OkiBankReg && a <= L.OkiBankReg + 2)
            {
                int n = a - L.OkiBankReg;   // 칸 n ← 아래 4비트, 칸 n+1 ← 위 4비트
                SetPage(0, n, v & 15);
                SetPage(0, n + 1, (v >> 4) & 15);
                return;
            }
            if (L.OkiBankReg >= 0 && L.OkiBank == OkiBanking.Nmk112 && a >= L.OkiBankReg && a < L.OkiBankReg + 8) { int n = a - L.OkiBankReg; SetPage(n >> 2, n & 3, v); return; }
            if (a == L.OkiBankReg) { OkiBankWrite(0, v); return; }
            if (L.Oki2BankReg >= 0 && a == L.Oki2BankReg) { OkiBankWrite(1, v); return; }
        }

        private void OkiBankWrite(int chip, int v)
        {
            v = (v >> L.OkiBankShift) & L.OkiBankMask;
            switch (L.OkiBank)
            {
                case OkiBanking.Whole: WholeBank(chip, v); break;
                case OkiBanking.High: SetPage(chip, 2, v * 2); SetPage(chip, 3, v * 2 + 1); break;
                case OkiBanking.HighPlus1: v &= 3; if (v != 3) { SetPage(chip, 2, (v + 1) * 2); SetPage(chip, 3, (v + 1) * 2 + 1); } break;
                case OkiBanking.Halves:
                    {
                        int lo = v & 15, hi = (v >> 4) & 15;
                        SetPage(chip, 0, lo * 2); SetPage(chip, 1, lo * 2 + 1);
                        SetPage(chip, 2, hi * 2); SetPage(chip, 3, hi * 2 + 1);
                        break;
                    }
            }
        }

        private void WholeBank(int chip, int b)
        {
            var o = oki[chip];
            for (int i = 0; i < 4; i++) o.Page[i] = b * 4 + i;
            Emit(1 + chip, 0x0F, b);
        }

        private void SetPage(int chip, int slot, int page)
        {
            var o = oki[chip];
            if (slot < 0 || slot > 3) return;
            o.Page[slot] = page;
            Emit(1 + chip, 0x10 + slot, page);
        }

        /// <summary>타이머 제어 (YM2151 14h = YM2203 27h: bit0 · 1 = A · B 돌림, 2 · 3 = 플래그 켬, 4 · 5 = 플래그 지움).</summary>
        private void TimerControl(int v)
        {
            int old = timerCtl;
            timerCtl = v;
            if ((v & 0x10) != 0) timerFlags &= ~1;
            if ((v & 0x20) != 0) timerFlags &= ~2;
            if ((v & 1) != 0 && (old & 1) == 0) nextTimerA = Cpu.Cycles + TimerAPeriod; else if ((v & 1) == 0) nextTimerA = long.MaxValue;
            if ((v & 2) != 0 && (old & 2) == 0) nextTimerB = Cpu.Cycles + TimerBPeriod; else if ((v & 2) == 0) nextTimerB = long.MaxValue;
        }

        private void Emit(int chip, int reg, int val)
        {
            if (playStart < 0) playStart = Cpu.Cycles;
            Log.Add((Math.Max(0, (Cpu.Cycles - playStart) * VgmSong.Rate / L.CpuClock), chip, reg, val));
        }

        /// <summary>YM2203 쓰기 기록 (chip 0 = 첫째, 3 = 둘째). 같은 값 다시 쓰기는 버림 (키온 28h · SSG 엔벨로프 0Dh · 주파수 A0h~AEh는 둠). 둘째 칩 타이머 24h~26h는 버림.</summary>
        private void OpnEmit(int chip, int reg, int v)
        {
            if (chip == 3 && reg >= 0x24 && reg <= 0x26) return;
            if (reg == 0x27) v &= 0xC0;   // 3채널 모드 비트만
            int k = (chip == 3 ? 0x100 : 0) | reg;
            bool keep = reg == 0x28 || reg == 0x0D || reg == 0x27 || (reg >= 0xA0 && reg <= 0xAE);
            if (!keep && lastOpn[k] == v) return;
            lastOpn[k] = v;
            Emit(chip, reg, v);
        }

        private void YmWrite(int reg, int v)
        {
            ymRegs[reg] = (byte)v;
            if (L.Opl > 0)
            {
                switch (reg)
                {
                    case 0x02: timerA = v; return;
                    case 0x03: timerB = v; return;
                    case 0x04:
                        if ((v & 0x80) != 0) { timerFlags = 0; return; }   // IRQ 지움
                        if ((v & 0x40) != 0) timerFlags &= ~1;
                        if ((v & 0x20) != 0) timerFlags &= ~2;
                        TimerControl((v & 3) | ((v & 0x40) == 0 ? 4 : 0) | ((v & 0x20) == 0 ? 8 : 0));   // OPL 04h → 공통 (bit0 · 1 돌림, 2 · 3 플래그 켬)
                        return;
                }
                Emit(0, reg, v);
                return;
            }
            if (L.Opn)
            {
                switch (reg)
                {
                    case 0x24: timerA = (timerA & 3) | (v << 2); return;
                    case 0x25: timerA = (timerA & 0x3FC) | (v & 3); return;
                    case 0x26: timerB = v; return;
                    case 0x27: TimerControl(v); OpnEmit(0, reg, v); return;
                }
                OpnEmit(0, reg, v);
                return;
            }
            switch (reg)
            {
                case 0x10: timerA = (timerA & 3) | (v << 2); return;
                case 0x11: timerA = (timerA & 0x3FC) | (v & 3); return;
                case 0x12: timerB = v; return;
                case 0x14: TimerControl(v); return;
                case 0x1B:
                    if (L.YmCtOkiBank) { WholeBank(0, (v >> 6) & 1); WholeBank(1, (v >> 7) & 1); }
                    break;
            }
            Emit(0, reg, v);
        }

        private double OkiRate(int chip) { double clk = chip == 1 && L.Oki2Clock > 0 ? L.Oki2Clock : L.OkiClock; return clk / (oki[chip].Pin7 ? 132.0 : 165.0); }

        /// <summary>OKI가 보는 ROM 바이트 (칩 Okim6295와 같은 뱅크 풀이).</summary>
        private int PcmByte(int chip, long a)
        {
            var o = oki[chip];
            var rom = chip == 0 ? Pcm : Pcm2;
            if (o.Nmk && o.NmkTable && a < 0x400) a = (a & 0x3FF) | ((long)o.Page[(a >> 8) & 3] << 16);
            else a = (a & 0xFFFF) | ((long)o.Page[(a >> 16) & 3] << 16);
            return a >= 0 && a < rom.Length ? rom[a] : 0;
        }

        private void OkiWrite(int chip, int d)
        {
            var o = oki[chip];
            Emit(1 + chip, 0x00, d);
            if (o.Pending >= 0)
            {
                int phrase = o.Pending;
                o.Pending = -1;
                int voices = (d >> 4) & 15;
                long t = phrase * 8;
                long start = ((PcmByte(chip, t) << 16) | (PcmByte(chip, t + 1) << 8) | PcmByte(chip, t + 2)) & 0x3FFFF;
                long stop = ((PcmByte(chip, t + 3) << 16) | (PcmByte(chip, t + 4) << 8) | PcmByte(chip, t + 5)) & 0x3FFFF;
                long nibbles = Math.Max(0, stop - start + 1) * 2;
                long cycles = (long)(nibbles / OkiRate(chip) * L.CpuClock);
                for (int i = 0; i < 4; i++)
                    if ((voices & (1 << i)) != 0 && Cpu.Cycles >= o.VoiceEnd[i]) { o.VoiceEnd[i] = Cpu.Cycles + cycles; OkiStarts++; }
                return;
            }
            if ((d & 0x80) != 0) { o.Pending = d & 0x7F; return; }
            int stopMask = (d >> 3) & 15;
            for (int i = 0; i < 4; i++) if ((stopMask & (1 << i)) != 0) o.VoiceEnd[i] = 0;
        }

        private byte OkiStatus(int chip)
        {
            int r = 0xF0;
            for (int i = 0; i < 4; i++) if (Cpu.Cycles < oki[chip].VoiceEnd[i]) r |= 1 << i;
            return (byte)r;
        }

        public VgmSong ToVgm(double seconds, double fade)
        {
            var w = new VgmWriter { System = L.Name + " (hoot)", Notes = "hoot " + L.Name };
            if (L.Opl > 0) w.SetClock(L.Opl == 3526 ? VgmWriter.ClockYm3526 : VgmWriter.ClockYm3812, L.YmClock, L.Ym2 >= 0 ? 0x40000000u : 0);
            else if (L.Opn) w.SetClock(VgmWriter.ClockYm2203, L.YmClock, L.Ym2 >= 0 ? 0x40000000u : 0);   // bit30 = YM2203 둘
            else w.SetClock(VgmWriter.ClockYm2151, L.YmClock);
            bool o1 = Pcm.Length > 0, o2 = Pcm2.Length > 0 && L.Oki2 >= 0;
            if (o1 || o2) w.SetClock(VgmWriter.ClockOkim6295, L.OkiClock, (L.OkiPin7Low ? 0 : 0x80000000u) | (o1 && o2 ? 0x40000000u : 0));   // bit31 = 핀7 높음 (÷132)
            void Block(byte[] data, bool second)
            {
                var cmd = new byte[7 + 8 + data.Length];
                cmd[0] = 0x67; cmd[1] = 0x66; cmd[2] = 0x8B;
                uint size = (uint)(8 + data.Length) | (second ? 0x80000000u : 0);
                cmd[3] = (byte)size; cmd[4] = (byte)(size >> 8); cmd[5] = (byte)(size >> 16); cmd[6] = (byte)(size >> 24);
                int total = data.Length;
                cmd[7] = (byte)total; cmd[8] = (byte)(total >> 8); cmd[9] = (byte)(total >> 16); cmd[10] = (byte)(total >> 24);
                Array.Copy(data, 0, cmd, 15, data.Length);
                w.Write(cmd);
            }
            if (o1) Block(Pcm, false);
            if (o2) Block(Pcm2, o1);
            // NMK112 풀이 켜기 (64KB 쪽 뱅크) — 처음 쪽 0~3
            void NmkOn(int chip, bool on)
            {
                if (!on || !oki[chip].Nmk) return;
                int sel = chip == 1 && o1 ? 0x80 : 0;
                w.Write(0xB8, 0x0E | sel, oki[chip].NmkTable ? 0x80 : 0x01);
                for (int i = 0; i < 4; i++) w.Write(0xB8, (0x10 + i) | sel, i);
            }
            NmkOn(0, o1);
            NmkOn(1, o2);
            double total2 = seconds * VgmSong.Rate;
            long at = 0;
            foreach (var x in Log.OrderBy(x => x.t))
            {
                if (x.chip == 1 && !o1) continue;
                if (x.chip == 2 && !o2) continue;
                long ts = (long)Math.Min(total2, Math.Max(0, x.t));
                if (ts > at) { w.Wait(ts - at); at = ts; }
                byte c0 = L.Opl == 3526 ? (byte)0x5B : L.Opl > 0 ? (byte)0x5A : L.Opn ? (byte)0x55 : (byte)0x54;
                if (x.chip == 0) w.Write(c0, x.reg, x.val);
                else if (x.chip == 3) w.Write((byte)(c0 + 0x50), x.reg, x.val);   // 둘째 칩 = 첫째 + 50h (A5h · AAh · ABh)
                else w.Write(0xB8, x.chip == 2 && o1 ? x.reg | 0x80 : x.reg, x.val);
            }
            if ((long)total2 > at) w.Wait((long)total2 - at);
            var v = VgmFormat.Read(w.ToArray());
            v.FadeSeconds = Math.Max(0, Math.Min(fade, seconds / 2));
            if (o1 && o2 && L.Oki2Clock > 0) { v.Okim6295Clock = L.OkiClock; v.Okim6295Clock2 = L.Oki2Clock; }   // 두 OKI 클럭이 다름 (Night Slashers)
            if (Log.Count == 0) v.UnsupportedChips.Add("(칩 쓰기 없음)");
            return v;
        }
    }
}
