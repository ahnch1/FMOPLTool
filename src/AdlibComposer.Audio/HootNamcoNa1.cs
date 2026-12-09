using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AdlibComposer.Audio.Chips;
using AdlibComposer.Audio.Cpu;
using AdlibComposer.Formats;

namespace AdlibComposer.Audio;

/// <summary>
/// hoot 남코 NA-1 · NA-2 (driver namco, type na1): C69 · C70 (M37702 + NSA-BIOS, 사운드 드라이버 내장) + C219.
/// <para>MAME namco/namcona1.cpp: MCU 공간 — 0800h~0FFFh 우편함 (16비트 8칸 되풀이, 68000이 칸 4에 쓰면 IRQ0), 1000h~11FFh (1FFFh까지 되풀이) C219 (LE 접속),
/// 2000h~2FFFh = 공유 작업 RAM 첫 4KB, 3000h~AFFFh RAM, C000h~FFFFh 내장 BIOS (c69.bin · c70.bin), 200000h~27FFFFh 공유 작업 RAM (512KB, 바이트 주소 그대로).
/// C219 표본도 작업 RAM. IRQ1 = 수직 귀선 (60Hz). MCU = 50.113MHz ÷ 4. 포트 4 bit 3 = 68000 리셋 풀기.</para>
/// <para>hoot pcm = 68000 롬 공간 일부 (프로그램 롬 짝 · 홀, 200000h~ 데이터 마스크 롬). 게임 프로그램 전체는 돌리지 않고, 롬에서 찾은 사운드 라이브러리만 흉내:
/// ① 68000이 초기화 루틴 (33FC 001F 00EF FF1C 4238 0FBF…)을 돌려 MCU 코드 조각을 올림 (F30h 표 + F72h 명령 3 + 우편함),
/// ② 적재 루틴 (move.b #n,$8F0 앞의 lea/movea src,dst · 복사 고리)대로 롬 → 작업 RAM (표본 20000h~, 순서 자료 70000h~) — 프로그램 롬이 없는 게임은
/// 순서 자료 머리 (1200 xxxx xxxx 0000)를 찾아 그 앞 50000h와 함께, ③ 수직 귀선마다 68000 대신 MCU를 깨움 (FBFh 지움, F72h bit 7, 우편함 칸 4),
/// ④ 곡 = 요청 표 820h~83Fh의 칸 (게임 코드의 move.w #(코드 &lt;&lt; 8 | 40h),$08ss.w에서 찾은 칸, 없으면 820h)에 코드 &lt;&lt; 8 | 40h.</para>
/// </summary>
public static class HootNamcoNa1
{
    public const int OutputRate = 44100;
    public const double McuClock = 50113000 / 4.0;
    public const double DefaultSeconds = 180, DefaultFade = 4;

    public static bool Handles(string driver, string type)
    {
        return string.Equals((driver ?? "").Trim(), "namco", StringComparison.OrdinalIgnoreCase) && string.Equals((type ?? "").Trim(), "na1", StringComparison.OrdinalIgnoreCase);
    }

    public static VgmSong Load(string path)
    {
        string file = ChipSongs.FilePart(path);
        NezM3u.SplitTrack(path, out int n);
        var e = HootArchive.Load(file);
        if (e.Titles.Count == 0) throw new InvalidDataException("hoot 항목에 곡 목록(titlelist)이 없습니다.");
        n = Math.Max(0, Math.Min(n, e.Titles.Count - 1));
        var (code, title) = e.Titles[n];
        string dir = Path.GetDirectoryName(Path.GetFullPath(file));
        var w = new VgmWriter { Title = title, Game = e.Name, System = "Namco NA-1 (hoot)" };
        w.Wait((long)Math.Round((DefaultSeconds + DefaultFade) * VgmSong.Rate));
        var v = VgmFormat.Read(w.ToArray());
        v.FilePath = path;
        v.FadeSeconds = DefaultFade;
        v.SelfRunningName = "Namco NA-1 (C69 + C219)";
        Func<string, byte[]> read = name => { string f = HootArchive.FindFile(dir, name); return f != null ? File.ReadAllBytes(f) : null; };
        var pre = System.Threading.Tasks.Task.Run(() => StartMachine(e, read, code));
        int taken = 0;
        v.SelfRunning = () => new Chip(() => System.Threading.Interlocked.Exchange(ref taken, 1) == 0 ? pre.GetAwaiter().GetResult() : StartMachine(e, read, code), v.SelfRunningName);
        v.SourceFormat = "hoot namco na1 (C69 + C219, 곡 코드 0x" + code.ToString("X2") + ", 길이 " + DefaultSeconds + "초 고정)";
        return v;
    }

    private static Board StartMachine(HootArchive.Entry e, Func<string, byte[]> read, int code) { var m = Boot(e, read); m.Request(code); return m; }

    /// <summary>사운드 초기화가 끝날 때까지 기다리는 최대 시간 (에뮬레이션 초).</summary>
    public static double BootSeconds = 10;
    public static double Level = 0.8;

    public static Board Boot(HootArchive.Entry e, Func<string, byte[]> file, Action<Board> setup = null)
    {
        var bios = new byte[0x4000];
        var rom = new byte[0x600000];
        var missing = new List<string>();
        var un = new HashSet<string>();
        // pcm: offset 0 = 짝 (68000 윗 바이트), 1 = 홀 — 파일을 바이트마다 번갈아 놓음
        foreach (var (type, off0, text0) in e.Roms)
        {
            int off = (int)Math.Max(0, off0);
            string text = text0;
            // xday2: hoot 목록은 xds1-dat2.4c를 짝 · 홀 둘 다에 놓음 — MAME대로 짝 (윗 바이트)은 xds1-dat3.8c (있으면)
            if (text.Equals("xds1-dat2.4c", StringComparison.OrdinalIgnoreCase) && (off & 1) == 0 && file("xds1-dat3.8c") != null) text = "xds1-dat3.8c";
            var d = file(text);
            if (d == null) { missing.Add(text); continue; }
            switch (type)
            {
                case "code": Array.Copy(d, 0, bios, 0, Math.Min(d.Length, bios.Length)); break;
                case "pcm": for (int i = 0; i < d.Length && off + 2 * i < rom.Length; i++) rom[off + 2 * i] = d[i]; break;
                default: un.Add(type); break;
            }
        }
        var m = new Board(bios, rom, (int)e.Option("subtype", 0), Level);
        m.Missing.AddRange(missing);
        foreach (var u in un) m.Unsupported.Add(u);
        setup?.Invoke(m);
        m.RunUntilReady(BootSeconds);
        return m;
    }

    public sealed class Chip : ISoundChip, ISelfRunningChip
    {
        private readonly Func<Board> boot;
        private readonly string name;
        private Board m;
        private bool failed;
        public Chip(Func<Board> boot, string name) { this.boot = boot; this.name = name; }
        public Board Board { get { return m; } }
        private bool Ensure()
        {
            if (m != null) return true;
            if (failed) return false;
            try { m = boot(); return true; } catch (Exception) { failed = true; return false; }
        }
        public string Name { get { return name; } }
        public int NativeRate { get { return OutputRate; } }
        public int ChannelCount { get { return C219.Voices; } }
        public string ChannelLabel(int ch) { return "C219 " + (ch + 1); }
        public void Reset() { }
        public void Write(int port, int reg, int value) { }
        public void Generate(out int left, out int right)
        {
            if (!Ensure()) { left = right = 0; return; }
            m.Generate(out left, out right);
        }
        public void Skip(double seconds) { if (!Ensure()) return; long k = (long)(seconds * OutputRate); for (long i = 0; i < k; i++) m.Generate(out _, out _); }
        public int VoicesUsed { get { return 0; } }
        public void SetMute(int ch, bool mute) { if (Ensure() && ch < C219.Voices) m.Pcm.Muted[ch] = mute; }
        public void SetPitch(int ch, double ratio) { }
        public double ChannelFrequency(int ch) { return 0; }
        public float ChannelLevel(int ch) { return m == null ? 0 : m.Pcm.Level(ch); }
        public bool ChannelActive(int ch) { return m != null && m.Pcm.Active(ch); }
    }

    public sealed class Board : IM37710Bus
    {
        /// <summary>Rom = hoot pcm 상: 0~1FFFFFh 68000 프로그램 롬 (C00000h), 200000h~ 데이터 마스크 롬 일부.</summary>
        public readonly byte[] Bios, Rom, WorkRam = new byte[0x80000], Ram = new byte[0x8000];
        public long Launches, LaunchAt;
        public readonly Main68k Main;
        public readonly ushort[] Mailbox = new ushort[8];
        public readonly M37710 Cpu;
        public readonly C219 Pcm = new C219();
        public readonly int Subtype;
        public readonly List<string> Missing = new List<string>();
        public readonly HashSet<string> Unsupported = new HashSet<string>();
        public readonly Dictionary<int, int> OtherReads = new Dictionary<int, int>(), OtherWrites = new Dictionary<int, int>(), MailReads = new Dictionary<int, int>(), MailWrites = new Dictionary<int, int>();
        public Dictionary<int, int> PcCount, WorkReads;
        public long[] PcmPages;
        public long PcmWrites, WorkWrites, MainMails;
        /// <summary>사운드 라이브러리 (롬에서 찾은 것): 초기화 진입 · 멈출 곳, 적재 블록, 8F0h · 8F2h 값, 곡 코드 → 요청 칸.</summary>
        public readonly uint RomBase, MaskBase, InitPc, InitStop;
        public readonly List<(uint src, uint dst, int len)> Loads = new List<(uint, uint, int)>();
        public readonly byte Reg8F0 = 7, Reg8F2 = 1;
        public readonly Dictionary<int, uint> Slots = new Dictionary<int, uint>();
        public bool Ready;
        public byte Port4, Port5 = 1, Port8;

        private readonly double gain, cyclesPerSample;
        private readonly long framePeriod;
        private long nextVblank;
        private double cycleFrac;

        public Board(byte[] bios, byte[] rom, int subtype, double gain)
        {
            Bios = bios; Rom = rom; Subtype = subtype; this.gain = gain;
            // hoot 상 0번지의 68000 주소: 두 번째 프로그램 롬 (ep1)만 준 게임은 D00000h
            RomBase = subtype is 0 or 3 or 4 or 9 ? 0xD00000u : 0xC00000u;
            MaskBase = subtype switch { 7 or 8 => 0x800000u, 9 or 10 => 0xA00000u, _ => 0x400000u };
            int init = Find(Rom, "33FC001F00EFFF1C42380FBF", 0, 0x200000);
            if (init >= 0)
            {
                // 초기화: MCU 코드 올리기 세 번 (move.b #3,$F72 · move.w #0,$3F8008) 뒤 bra에서 멈춤
                int k = init;
                for (int n = 0; n < 3 && k >= 0; n++) { k = Find(Rom, "11FC00030F72", k + 2, k + 0x200); }
                if (k >= 0 && Find(Rom, "33FC0000003F8008", k + 6, k + 8) == k + 6) { InitPc = RomBase + (uint)init; InitStop = RomBase + (uint)k + 14; }
            }
            // 적재: move.b #n,$8F0 (11FC 00nn 08F0) 앞 0x100바이트 안의 lea src,a0 · lea dst,a1 · move #n,d7 (41F9 s 43F9 d 2E3C|3E3C n) 블록들.
            // 바퀴 수: n이 …FF면 n+1 (dbra · bcc), 아니면 n (subq · bgt). 한 바퀴 바이트는 고리 몸에서 (LoopBytes).
            // (movea.l #src,a0 · movea.l #dst,a1 = 207C · 227C 도 같음 — knckhead는 장면마다 그렇게 표본 뭉치를 바꿔 실음)
            var sets = new List<(int at, List<(uint, uint, int)> blocks)>();
            for (int at = Find(Rom, "11FC", 0, Rom.Length, "08F0"); at >= 0; at = Find(Rom, "11FC", at + 2, Rom.Length, "08F0"))
            {
                var blocks = new List<(uint, uint, int)>();
                for (int i = Math.Max(0, at - 0x100); i < at; i += 2)
                {
                    bool lea = Rom[i] == 0x41 && Rom[i + 1] == 0xF9 && Rom[i + 6] == 0x43 && Rom[i + 7] == 0xF9;
                    bool movea = Rom[i] == 0x20 && Rom[i + 1] == 0x7C && Rom[i + 6] == 0x22 && Rom[i + 7] == 0x7C;
                    if (!lea && !movea) continue;
                    uint src = Be32(Rom, i + 2), dst = Be32(Rom, i + 8);
                    if (dst >= 0x80000 || ImageOffset(src) < 0) continue;
                    int n, body;
                    if (Rom[i + 12] == 0x2E && Rom[i + 13] == 0x3C) { n = (int)Be32(Rom, i + 14); body = i + 18; }
                    else if (Rom[i + 12] == 0x3E && Rom[i + 13] == 0x3C) { n = Rom[i + 14] << 8 | Rom[i + 15]; body = i + 16; }
                    else continue;
                    int len = ((n & 0xFF) == 0xFF ? n + 1 : n) * LoopBytes(Rom, body);
                    blocks.Add((src, dst, Math.Min(len, 0x80000 - (int)dst)));
                }
                if (blocks.Count > 0) sets.Add((at, blocks));
            }
            LoadSets = sets;
            BuildLoads(0);
            if (sets.Count > 0)
            {
                int at = sets[0].at;
                Reg8F0 = Rom[at + 3];
                int r2 = Find(Rom, "11FC", at - 8, at + 16, "08F2");
                if (r2 >= 0) Reg8F2 = Rom[r2 + 3];
            }
            if (Loads.Count == 0)
            {
                // 프로그램 롬 없이 데이터 롬 (ep1)만 준 게임: 순서 자료 머리 (1200 xxxx xxxx 0000, 1000h 경계)를 찾아
                // 다른 게임들처럼 [Q − 50000h, Q + 10000h) → 작업 RAM 20000h~7FFFFh (표본 · 순서 자료가 잇닿아 있음)
                var heads = new List<int>();
                for (int o = 0x50000; o + 8 <= 0x200000; o += 0x1000)
                    if (Rom[o] == 0x12 && Rom[o + 1] == 0 && Rom[o + 6] == 0 && Rom[o + 7] == 0) heads.Add(o);
                // 머리가 여럿이면 (numanath) 저마다 적재 묶음 — 곡마다 PickBankFor가 고름
                foreach (int q in heads)
                    LoadSets.Add((q, new List<(uint, uint, int)> { (RomBase + (uint)q - 0x50000, 0x20000, 0x50000), (RomBase + (uint)q, 0x70000, 0xF000) }));
                BuildLoads(0);
            }
            // 곡 코드 → 요청 칸: move.w #(코드 << 8 | 40h),$08ss.w (31FC cc40 08ss)
            for (int i = 0; i + 6 <= 0x200000; i += 2)
                if (Rom[i] == 0x31 && Rom[i + 1] == 0xFC && Rom[i + 3] == 0x40 && Rom[i + 4] == 0x08 && Rom[i + 5] >= 0x20 && Rom[i + 5] < 0x40 && (Rom[i + 5] & 1) == 0)
                    Slots.TryAdd(Rom[i + 2], 0x800u + Rom[i + 5]);
            Main = new Main68k(this);
            Pcm.Read = a => { if (PcmPages != null) PcmPages[(a >> 12) & 0xFFF]++; return a >= 0 && a < WorkRam.Length ? WorkRam[a] : (byte)0; };
            cyclesPerSample = McuClock / 2 / OutputRate;
            framePeriod = (long)(McuClock / 2 / 60);
            nextVblank = framePeriod;
            Cpu = new M37710(this);
            Cpu.PortOut = (p, v) =>
            {
                if (p == 4)
                {
                    // 68000 띄움 (MAME port4_w bit 3: 리셋 풀기)
                    if ((v & 0x08) != 0 && (Port4 & 0x08) == 0) { Main.Launch(); Launches++; LaunchAt = Cpu.Cycles; }
                    Port4 = v;
                }
                else if (p == 5) Port5 = (byte)((v & 0xFE) | ((v & 2) >> 1));   // MAME port5_w: bit 0 = bit 1 (BIOS CCD3h에서 봄)
                else if (p == 8) Port8 = v;
            };
        }

        public void RunSeconds(double s) { long n = (long)(s * OutputRate); for (long i = 0; i < n; i++) Generate(out _, out _); }

        /// <summary>68000 롬 주소 → hoot 상 위치: 프로그램 롬 [RomBase, +200000h) → 0~, 데이터 마스크 롬 창 [MaskBase, +400000h) → 200000h~.</summary>
        public long ImageOffset(uint a)
        {
            if (a >= RomBase && a < RomBase + 0x200000 && a < 0xE00000) return a - RomBase;
            if (a >= MaskBase && a < MaskBase + 0x400000 && a < 0xC00000) return 0x200000 + (a - MaskBase);
            return -1;
        }

        /// <summary>복사 고리 한 바퀴의 바이트: 고리 몸 (바로 뒤, 또는 bsr 대상)의 잇단 move.l (a0)+,(a1)+ (22D8) 수 × 4 (펼친 고리는 4).</summary>
        private static int LoopBytes(byte[] d, int at)
        {
            for (int j = at; j < at + 0x40 && j + 4 <= d.Length; j += 2)
            {
                if (d[j] == 0x61 && d[j + 1] == 0x00) { int t = j + 2 + (short)(d[j + 2] << 8 | d[j + 3]); if (t > 0 && t < d.Length - 0x40) return LoopBytes(d, t); return 32; }
                // 긴 펼친 고리 (cgangpzl 8ACh: 40h개씩 jmp (pc,d7) — 더프 장치)는 셈 = 롱워드 수
                if (d[j] == 0x22 && d[j + 1] == 0xD8) { int k = 0; while (d[j + 2 * k] == 0x22 && d[j + 2 * k + 1] == 0xD8) k++; return k >= 16 ? 4 : 4 * k; }
            }
            return 32;
        }

        private static uint Be32(byte[] d, int o) => (uint)(d[o] << 24 | d[o + 1] << 16 | d[o + 2] << 8 | d[o + 3]);

        /// <summary>hex 무늬를 [from, to) 짝수 자리에서 찾음 (then: 바로 뒤 2바이트 건너 그 다음이 then).</summary>
        private static int Find(byte[] d, string hex, int from, int to, string then = null)
        {
            byte[] p = Convert.FromHexString(hex), q = then == null ? null : Convert.FromHexString(then);
            int end = Math.Min(to, d.Length - p.Length - (q == null ? 0 : q.Length + 2));
            for (int i = Math.Max(0, from) & ~1; i < end; i += 2)
            {
                int j = 0;
                while (j < p.Length && d[i + j] == p[j]) j++;
                if (j < p.Length) continue;
                if (q != null) { int k = 0; while (k < q.Length && d[i + p.Length + 2 + k] == q[k]) k++; if (k < q.Length) continue; }
                return i;
            }
            return -1;
        }

        /// <summary>롬에서 찾은 적재 묶음들 (주소 차례).</summary>
        public List<(int at, List<(uint, uint, int)> blocks)> LoadSets;

        /// <summary>묶음 first를 먼저, 나머지는 롬 주소 차례로 (보통 부팅 때 싣는 것이 앞): 뒤 블록은 앞 것과 겹치지 않을 때만 보탬.</summary>
        private void BuildLoads(int first)
        {
            Loads.Clear();
            if (LoadSets.Count == 0) return;
            for (int k = -1; k < LoadSets.Count; k++)
            {
                if (k == first) continue;
                foreach (var bl in LoadSets[k < 0 ? first : k].blocks)
                    if (!Loads.Exists(x => bl.Item2 < x.dst + x.len && x.dst < bl.Item2 + bl.Item3)) Loads.Add(bl);
            }
        }

        private void CopyLoads()
        {
            foreach (var (src, dst, len) in Loads)
            {
                long o = ImageOffset(src);
                for (int i = 0; i < len && dst + i < WorkRam.Length; i++) WorkRam[dst + i] = o >= 0 && o + i < Rom.Length ? Rom[o + i] : (byte)0xFF;
            }
        }

        /// <summary>
        /// 순서 자료 뭉치 (머리 xx00 xxxx xxxx 0000 …, 12h부터 곡 코드마다 LE 포인터 — 빈 곡은 모두 같은 포인터)에 코드의 곡이 있나.
        /// 없으면 -1 (순서 자료 아님), 있으면 1, 빈 곡이면 0.
        /// </summary>
        private int HasSong(uint src, int code)
        {
            long o = ImageOffset(src);
            if (o < 0 || o + 0x12 + 0x400 > Rom.Length || Rom[o + 1] != 0 || Rom[o + 6] != 0 || Rom[o + 7] != 0) return -1;
            var count = new Dictionary<int, int>();
            for (int i = 0; i < 0x110; i++) { int v = Rom[o + 0x12 + 2 * i] | Rom[o + 0x13 + 2 * i] << 8; count.TryGetValue(v, out int c); count[v] = c + 1; }
            int filler = count.OrderByDescending(x => x.Value).First().Key;
            if (count[filler] < 8) return 1;   // 빈 곡이 거의 없음: 판단 못 함
            int e = Rom[o + 0x12 + 2 * code] | Rom[o + 0x13 + 2 * code] << 8;
            return e != filler ? 1 : 0;
        }

        /// <summary>곡이 지금 실린 순서 자료에 없고 다른 적재 묶음 (knckhead: 장면마다 바꾸는 뭉치)에 있으면 그 묶음을 먼저 다시 실음.</summary>
        private void PickBankFor(int code)
        {
            if (LoadSets == null || LoadSets.Count < 2 || code < 0 || code >= 0x110) return;
            if (Loads.Any(b => HasSong(b.src, code) == 1)) return;
            for (int k = 0; k < LoadSets.Count; k++)
                if (LoadSets[k].blocks.Any(b => HasSong(b.Item1, code) == 1)) { BuildLoads(k); CopyLoads(); BankSet = k; return; }
        }
        public int BankSet = -1;

        /// <summary>초기화가 끝남: 적재 블록 복사, 8F0h · 8F2h, 요청 표 비움 → 이제 수직 귀선마다 MCU를 깨움.</summary>
        public void InitDone()
        {
            CopyLoads();
            WorkRam[0x8F0] = Reg8F0; WorkRam[0x8F2] = Reg8F2;
            for (int i = 0; i < 0x20; i++) WorkRam[0x820 + i] = 0;
            Ready = true;
        }

        /// <summary>68000이 사운드를 초기화하고 첫 소리를 청할 때까지 (최대 maxSeconds) 돌림.</summary>
        public void RunUntilReady(double maxSeconds)
        {
            long n = (long)(maxSeconds * OutputRate);
            for (long i = 0; i < n && !Ready; i++) Generate(out _, out _);
            if (!Ready) { Main.Running = false; InitDone(); }   // 초기화가 멈출 곳에 못 닿음: 그래도 자료는 싣고 깨움
            for (int i = 0; i < OutputRate / 10; i++) Generate(out _, out _);
        }

        /// <summary>68000 흉내: 우편함 칸 offset에 낱말 (칸 4 → IRQ0).</summary>
        public void Mail(int offset, ushort value)
        {
            Mailbox[offset & 7] = value;
            if (offset == 4) Cpu.SetIrqLine(M37710.LineIrq0, true);
        }

        /// <summary>곡 요청: 요청 표 칸 (게임 코드가 쓰는 칸, 없으면 820h 배경 음악)에 코드 &lt;&lt; 8 | 40h.</summary>
        public void Request(int code)
        {
            PickBankFor(code);
            uint a = Slots.TryGetValue(code & 0xFF, out uint s) ? s : 0x820u;
            WorkRam[a] = (byte)code; WorkRam[a + 1] = 0x40;   // 100h 넘는 코드 (knckhead 102h · 107h · 108h · 10Bh)는 방법을 모름 — 소리 없음
            Requested = true;
        }
        public bool Requested;

        public void Generate(out int left, out int right)
        {
            cycleFrac += cyclesPerSample;
            long c = (long)cycleFrac;
            cycleFrac -= c;
            long end = Cpu.Cycles + c;
            while (Cpu.Cycles < end)
            {
                long stop = Math.Min(end, nextVblank);
                if (PcCount != null) { while (Cpu.Cycles < stop) { int pc = (int)(Cpu.PG | Cpu.PC); PcCount.TryGetValue(pc, out int k); PcCount[pc] = k + 1; Cpu.RunUntil(Cpu.Cycles + 1); } }
                else Cpu.RunUntil(stop);
                if (Cpu.Cycles >= nextVblank)
                {
                    nextVblank += framePeriod;
                    Cpu.SetIrqLine(M37710.LineIrq1, true);
                    WorkRam[0xF60] = 0; WorkRam[0xF61] = 0;   // MAME simulate_mcu: "mcu ready"
                    Main.Vblank();
                    if (Ready)
                    {
                        // 68000 수직 귀선 처리 흉내 (swcourt C4483Eh): FBFh 지움, F72h bit 7, 우편함 칸 4 → MCU IRQ0
                        WorkRam[0xFBF] = 0; WorkRam[0xF72] |= 0x80; Mail(4, 0);
                    }
                }
            }
            Main.Run(2 * c);   // 68000 = MCU와 같은 클럭 (M37710 Cycles = 클럭 ÷ 2)
            Pcm.Generate(out int l, out int r);
            // MAME: C219 출력 0 → 오른쪽, 1 → 왼쪽
            left = (int)Math.Clamp(r * gain, -32768, 32767);
            right = (int)Math.Clamp(l * gain, -32768, 32767);
        }

        private static void Count(Dictionary<int, int> d, int k) { d.TryGetValue(k, out int c); d[k] = c + 1; }

        public byte Read8(int a)
        {
            a &= 0xFFFFFF;
            if (a >= 0xC000 && a < 0x10000) return Bios[a - 0xC000];
            if (a >= 0x200000 && a < 0x280000) { if (WorkReads != null) Count(WorkReads, a - 0x200000); return WorkRam[a - 0x200000]; }
            if (a >= 0x3000 && a < 0xB000) return Ram[a - 0x3000];
            if (a >= 0x2000 && a < 0x3000) { if (WorkReads != null) Count(WorkReads, a - 0x2000); return WorkRam[a - 0x2000]; }
            if (a >= 0x1000 && a < 0x2000) return Pcm.ReadReg((a & 0x1FF) ^ 1);
            if (a >= 0x0800 && a < 0x1000) { int k = (a >> 1) & 7; Count(MailReads, k); return (byte)((a & 1) != 0 ? Mailbox[k] >> 8 : Mailbox[k]); }
            Count(OtherReads, a);
            return 0xFF;
        }

        public void Write8(int a, byte v)
        {
            a &= 0xFFFFFF;
            if (a >= 0x200000 && a < 0x280000) { WorkRam[a - 0x200000] = v; WorkWrites++; return; }
            if (a >= 0x3000 && a < 0xB000) { Ram[a - 0x3000] = v; return; }
            if (a >= 0x2000 && a < 0x3000) { WorkRam[a - 0x2000] = v; WorkWrites++; return; }
            if (a >= 0x1000 && a < 0x2000) { PcmWrites++; Pcm.WriteReg((a & 0x1FF) ^ 1, v); return; }
            if (a >= 0x0800 && a < 0x1000)
            {
                int k = (a >> 1) & 7; Count(MailWrites, k);
                Mailbox[k] = (a & 1) != 0 ? (ushort)((Mailbox[k] & 0xFF) | v << 8) : (ushort)((Mailbox[k] & 0xFF00) | v);
                return;
            }
            Count(OtherWrites, a);
        }

        public ushort Read16(int a) => (ushort)(Read8(a) | Read8(a + 1) << 8);
        public void Write16(int a, ushort v) { Write8(a, (byte)v); Write8(a + 1, (byte)(v >> 8)); }

        public byte PortIn(int p) => p switch { 4 => Port4, 5 => Port5, 8 => Port8, _ => (byte)0xFF };

        public string Info()
        {
            return "PC " + (Cpu.PG | Cpu.PC).ToString("X6") + " stopped " + Cpu.Stopped + " unimpl " + Cpu.Unimplemented + " c219 w " + PcmWrites + " keyons " + Pcm.KeyOns + " work w " + WorkWrites
                + " port4 " + Port4.ToString("X2") + " launched " + Launches + " at " + LaunchAt + " | 68k PC " + Main.Cpu.PC.ToString("X6") + " irq4 " + Main.Irqs + " exc " + Main.Cpu.Exceptions + " last " + Main.Cpu.LastException + " mails " + MainMails + " {" + Main.LaunchInfo + "} [" + string.Join("; ", Main.Exceptions) + "] other " + string.Join(" ", System.Linq.Enumerable.Take(Main.OtherReads.Keys, 6).Select(k => "r" + k.ToString("X6"))) + " " + string.Join(" ", System.Linq.Enumerable.Take(Main.OtherWrites.Keys, 6).Select(k => "w" + k.ToString("X6"))) + (Ready ? " ready at " + (Main.HaltAt * 2 / McuClock).ToString("0.00") + "s" : " not ready") + " init " + InitPc.ToString("X6") + "-" + InitStop.ToString("X6") + " loads " + string.Join(",", Loads.Select(x => x.src.ToString("X6") + ">" + x.dst.ToString("X5"))) + " bank " + BankSet + " 8F0 " + Reg8F0 + "/" + Reg8F2 + " slots " + Slots.Count + " mailbox " + string.Join(" ", Array.ConvertAll(Mailbox, x => x.ToString("X4")))
                + " irq " + string.Join(" ", Taken());
        }

        private IEnumerable<string> Taken() { for (int g = 0; g < Cpu.Taken.Length; g++) if (Cpu.Taken[g] > 0) yield return g + ":" + Cpu.Taken[g]; }
    }

    /// <summary>
    /// 68000 (게임 프로그램): MAME namcona1_main_map — 000000h 작업 RAM, 3F8000h 우편함 (칸 4 쓰기 → MCU IRQ0), 400000h 데이터 롬, C00000h 프로그램 롬,
    /// E00000h EEPROM (홀수 바이트), E40000h 커스텀 키 (게임 번호), EFFF00h 화면 레지스터 (1Ah = 인터럽트 허용, 0이 허용), F00000h~ 화면 RAM.
    /// 인터럽트: 수직 귀선 레벨 4 (vreg 1Ah bit 3이 0일 때).
    /// </summary>
    public sealed class Main68k : IM68kBus
    {
        private readonly Board b;
        public readonly M68000 Cpu;
        public bool Running, Halted;
        public long HaltAt;
        public readonly ushort[] Vreg = new ushort[0x80];
        public readonly byte[] Eeprom = new byte[0x800], Palette = new byte[0x2000], Cg = new byte[0x40000], Video = new byte[0x10000];
        public readonly Dictionary<int, int> OtherReads = new Dictionary<int, int>(), OtherWrites = new Dictionary<int, int>();
        public Dictionary<int, int> PcCount;
        public List<string> WatchLog;
        public readonly List<string> Exceptions = new List<string>();
        public readonly uint[] Ring = new uint[64];

        private int ringPos;
        public readonly HashSet<string> WatchSeen = new HashSet<string>();
        public uint WatchFrom, WatchTo;
        public bool WatchByPc;
        public long Irqs;
        private bool enableInts;
        private int irqPending;
        private uint keyval;
        private readonly Random rnd = new Random(1);

        public Main68k(Board b)
        {
            this.b = b;
            Cpu = new M68000(this);
            Cpu.OnException = (v, pc, x) =>
            {
                if (Exceptions.Count < 6 && v != 28 && v != 27)
                    Exceptions.Add("v" + v + " pc " + pc.ToString("X6") + " " + x.ToString("X6") + " @" + (b.Cpu.Cycles * 2 / McuClock).ToString("0.00")
                        + (Exceptions.Count == 0 ? " after " + string.Join(",", Enumerable.Range(0, 64).Select(i => Ring[(ringPos + i) & 63].ToString("X6")).Distinct().TakeLast(24)) : ""));
            };
            for (int i = 0; i < Eeprom.Length; i++) Eeprom[i] = 0xFF;
        }

        public void Launch()
        {
            Cpu.Reset();
            if (b.InitPc == 0) { b.InitDone(); return; }
            Running = true; Cpu.PC = b.InitPc;
            LaunchInfo = "ssp " + Cpu.A[7].ToString("X6") + " pc " + Cpu.PC.ToString("X6") + " ram0 " + string.Join("", Enumerable.Range(0, 16).Select(i => b.WorkRam[i].ToString("X2")));
        }
        public string LaunchInfo = "";
        public void Vblank() { if (enableInts && (~Vreg[0x1A / 2] & 8) != 0) { irqPending |= 1 << 4; Irqs++; } }

        public void Run(long cycles)
        {
            if (!Running) return;
            long end = Cpu.Cycles + cycles;
            while (Cpu.Cycles < end)
            {
                Cpu.IrqLevel = (irqPending & 0x10) != 0 ? 4 : (irqPending & 8) != 0 ? 3 : 0;
                if (PcCount != null) { int pc = (int)(Cpu.PC & 0xFFFFFF); PcCount.TryGetValue(pc, out int n); PcCount[pc] = n + 1; }
                Ring[ringPos++ & 63] = Cpu.PC;
                Cpu.Step();
                if (Cpu.PC == b.InitStop) { Running = false; Halted = true; HaltAt = b.Cpu.Cycles; b.InitDone(); return; }
            }
        }

        public int Acknowledge(int level) { irqPending &= ~(1 << level); return -1; }

        private ushort Key(int off)
        {
            ushort count = (ushort)rnd.Next(0x10000);
            switch (b.Subtype)
            {
                case 0: if (off == 2) return 0x015C; break;
                case 1: if (off == 1) return 0x0164; if (off == 2) return count; break;
                case 2: if (off == 2) return 0x015E; break;
                case 3: if (off == 2) return 0x015D; if (off == 4) return count; break;
                case 4: if (off == 1) return 0x0166; if (off == 2) return count; break;
                case 5: if (off == 2) return 0x016D; break;
                case 6: if (off == 1) return 0x0165; if (off == 2) return count; break;
                case 7:
                    if (off == 7) return 0x016F;
                    if (off == 4) keyval = 0;
                    if (off == 3)
                    {
                        int[] bits = { 22, 26, 31, 23, 18, 20, 16, 30, 24, 21, 25, 19, 17, 29, 28, 27 };
                        int res = 0;
                        for (int i = 0; i < 16; i++) res |= (int)((keyval >> bits[i]) & 1) << (15 - i);
                        keyval >>= 1;
                        if (keyval == 0 || (System.Numerics.BitOperations.PopCount(keyval & 0x58000C00) & 1) != 0) keyval ^= 0x80000000;
                        return (ushort)res;
                    }
                    break;
                case 8: if (off == 2) return 0x018A; if (off == 3) return count; break;
                case 9: if (off == 1) return 0x0167; if (off == 2) return count; break;
                case 10: if (off == 1) return 0x0168; if (off == 2) return count; break;
                default: return 0;
            }
            return (ushort)rnd.Next(0x10000);
        }

        private static void Count(Dictionary<int, int> d, int k) { d.TryGetValue(k, out int c); d[k] = c + 1; }

        public ushort Read16(uint a)
        {
            a &= 0xFFFFFE;
            if (a < 0x80000) return (ushort)(b.WorkRam[a] << 8 | b.WorkRam[a + 1]);
            if (a >= 0xC00000 && a < 0xE00000) { long o = b.ImageOffset(a); return o >= 0 ? (ushort)(b.Rom[o] << 8 | b.Rom[o + 1]) : (ushort)0xFFFF; }
            if (a >= 0x3F8000 && a < 0x400000) return b.Mailbox[(a >> 1) & 7];
            if (a >= 0x400000 && a < 0xC00000) { long o = b.ImageOffset(a); return o >= 0 && o + 1 < b.Rom.Length ? (ushort)(b.Rom[o] << 8 | b.Rom[o + 1]) : (ushort)0xFFFF; }
            if (a >= 0xE00000 && a < 0xE01000) return (ushort)(0xFF00 | Eeprom[((a - 0xE00000) >> 1) & 0x7FF]);
            if (a >= 0xE40000 && a < 0xE40010) return Key((int)((a - 0xE40000) >> 1));
            if (a >= 0xEFFF00) { if (a < 0xF00000) return Vreg[(a - 0xEFFF00) >> 1]; }
            if (a >= 0xF00000 && a < 0xF02000) { uint o = a - 0xF00000; return (ushort)(Palette[o] << 8 | Palette[o + 1]); }
            if (a >= 0xF40000 && a < 0xF80000) { uint o = a - 0xF40000; return (ushort)(Cg[o] << 8 | Cg[o + 1]); }
            if (a >= 0xFF0000) { uint o = a - 0xFF0000; return (ushort)(Video[o] << 8 | Video[o + 1]); }
            Count(OtherReads, (int)a);
            return 0xFFFF;
        }

        public byte Read8(uint a) { ushort w = Read16(a & 0xFFFFFE); return (a & 1) != 0 ? (byte)w : (byte)(w >> 8); }

        public void Write16(uint a, ushort v) { Write(a & 0xFFFFFE, v, 0xFFFF); }
        public void Write8(uint a, byte v) { Write(a & 0xFFFFFE, (ushort)(v << 8 | v), (a & 1) != 0 ? (ushort)0x00FF : (ushort)0xFF00); }

        private static void Put(byte[] m, uint o, ushort v, ushort mask)
        {
            if ((mask & 0xFF00) != 0) m[o] = (byte)(v >> 8);
            if ((mask & 0x00FF) != 0) m[o + 1] = (byte)v;
        }

        private void Write(uint a, ushort v, ushort mask)
        {
            a &= 0xFFFFFE;
            if (a < 0x80000)
            {
                if (WatchLog != null && a >= WatchFrom && a < WatchTo && WatchLog.Count < 400 && WatchSeen.Add(WatchByPc ? Cpu.PC.ToString("X6") : Cpu.PC.ToString("X6") + a.ToString("X"))) WatchLog.Add(Cpu.PC.ToString("X6") + ":" + a.ToString("X") + "=" + v.ToString("X4") + "/" + mask.ToString("X4") + "@" + (b.Cpu.Cycles * 2 / McuClock).ToString("0.00"));
                Put(b.WorkRam, a, v, mask); return;
            }
            if (a >= 0x3F8000 && a < 0x400000)
            {
                int k = (int)((a >> 1) & 7);
                b.Mailbox[k] = (ushort)((b.Mailbox[k] & ~mask) | (v & mask));
                if (k == 4) b.Cpu.SetIrqLine(M37710.LineIrq0, true);
                b.MainMails++;
                if (WatchLog != null && WatchLog.Count < 400 && WatchSeen.Add("M" + Cpu.PC.ToString("X6") + k + "=" + v.ToString("X4"))) WatchLog.Add("mail" + k + "=" + v.ToString("X4") + "/" + mask.ToString("X4") + " pc " + Cpu.PC.ToString("X6") + "@" + (b.Cpu.Cycles * 2 / McuClock).ToString("0.00"));
                return;
            }
            if (a >= 0xE00000 && a < 0xE01000) { if ((mask & 0xFF) != 0) Eeprom[((a - 0xE00000) >> 1) & 0x7FF] = (byte)v; return; }
            if (a >= 0xE40000 && a < 0xE40010) return;
            if (a >= 0xEFFF00 && a < 0xF00000)
            {
                int r = (int)((a - 0xEFFF00) >> 1);
                Vreg[r] = (ushort)((Vreg[r] & ~mask) | (v & mask));
                if (r == 0x1A / 2) enableInts = true;
                return;
            }
            if (a >= 0xF00000 && a < 0xF02000) { Put(Palette, a - 0xF00000, v, mask); return; }
            if (a >= 0xF40000 && a < 0xF80000) { Put(Cg, a - 0xF40000, v, mask); return; }
            if (a >= 0xFF0000) { Put(Video, a - 0xFF0000, v, mask); return; }
            Count(OtherWrites, (int)a);
        }
    }
}
