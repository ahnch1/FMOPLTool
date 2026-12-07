using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AdlibComposer.Audio.Cpu;
using AdlibComposer.Formats;

namespace AdlibComposer.Audio;

/// <summary>
/// hoot Coreland Cyber Tank (driver taito, type cybertnk): 사운드 CPU를 흉내 낸다.
/// <para>기계 (MAME misc/cybertnk.cpp sound_map): Z80 3.579545MHz, 0000h~7FFFh ROM, 8000h~9FFFh RAM, A000h = Y8950 #1 주소 (읽기 = 상태) · A001h = 자료 (읽기 = 명령 래치),
/// C000h · C001h = Y8950 #2 (3.579545MHz 둘 다, IRQ 안 이음). 명령 = 래치 (메인이 쓰면 IRQ hold — 처리기가 A001h를 읽어 9000h에 둠, 본 고리가 그것을 꺼냄).
/// 본 고리는 Y8950 #1 타이머 상태를 폴링해 박자를 맞춘다.</para>
/// <para>FM 둘 = YMF262 하나의 두 뱅크 (<see cref="HootSnkOpl"/>와 같음), ADPCM 둘 = <see cref="Chips.Y8950Adpcm"/> 둘 (이 프로그램 안 명령 DCh rr vv 칩).
/// rom pcm1 = #1 표본 (ss1 · ss3), pcm2 = #2 표본 (ss2 · ss4). 곡: 부팅 1초 뒤 명령, 180초.</para>
/// </summary>
public static class HootCyberTank
{
    public const double CpuClock = 3579545, OplClock = 3579545;
    public const double DefaultSeconds = 180, DefaultFade = 4;

    public static bool Handles(string driver, string type)
    {
        return string.Equals((driver ?? "").Trim(), "taito", StringComparison.OrdinalIgnoreCase)
            && string.Equals((type ?? "").Trim(), "cybertnk", StringComparison.OrdinalIgnoreCase);
    }

    public static VgmSong Render(HootArchive.Entry e, string dir, int code, double seconds = DefaultSeconds, double fade = DefaultFade)
    {
        var m = Boot(e, name => { string f = HootArchive.FindFile(dir, name); return f != null ? File.ReadAllBytes(f) : null; });
        m.Play(code);
        m.RunSeconds(seconds);
        return m.ToVgm(seconds, fade);
    }

    public static Machine Boot(HootArchive.Entry e, Func<string, byte[]> file)
    {
        var rom = new byte[0x8000];
        var missing = new List<string>();
        var unsupported = new HashSet<string>();
        var pcm = new[] { new List<(long off, byte[] d)>(), new List<(long off, byte[] d)>() };
        bool any = false;
        foreach (var (type, off, text) in e.Roms)
        {
            if (type == "pcm1" || type == "pcm2")
            {
                var pd = file(text);
                if (pd == null) missing.Add(text); else pcm[type == "pcm1" ? 0 : 1].Add((off, pd));
                continue;
            }
            if (type != "code") { unsupported.Add(type); continue; }
            if (off < 0 || off >= 0x8000) { unsupported.Add(type + " offset " + off); continue; }
            var d = file(text);
            if (d == null) { missing.Add(text); continue; }
            Array.Copy(d, 0, rom, off, (int)Math.Min(d.Length, 0x8000 - off));
            any = true;
        }
        if (!any) missing.Add("(code)");
        var m = new Machine(rom);
        for (int c = 0; c < 2; c++)
        {
            var p = new byte[pcm[c].Count == 0 ? 0 : (int)pcm[c].Max(x => x.off + x.d.Length)];
            foreach (var (off, d) in pcm[c]) Array.Copy(d, 0, p, off, d.Length);
            m.Pcm[c] = p;
        }
        m.Missing.AddRange(missing);
        foreach (var u in unsupported) m.Unsupported.Add(u);
        m.RunSeconds(1);
        return m;
    }

    public sealed class Machine : IZ80Bus
    {
        private sealed class Opl
        {
            public int Addr, T1, T2, Ctl, Flags;
            public long Next1 = long.MaxValue, Next2 = long.MaxValue;
        }

        public readonly byte[] Rom;
        public readonly byte[] Ram = new byte[0x2000];
        public readonly Z80 Cpu;
        public readonly List<string> Missing = new List<string>();
        public readonly HashSet<string> Unsupported = new HashSet<string>();
        /// <summary>쓰기: chip 0 · 1 = Y8950 #1 · #2 FM, 2 · 3 = #1 · #2 ADPCM.</summary>
        public readonly List<(double t, int chip, int reg, int val)> Log = new List<(double, int, int, int)>();
        public int Irqs, LatchReads;
        /// <summary>Y8950 ADPCM 표본 (#1, #2).</summary>
        public readonly byte[][] Pcm = { new byte[0], new byte[0] };
        public readonly Dictionary<int, int> OtherWrites = new Dictionary<int, int>(), OtherReads = new Dictionary<int, int>();

        private readonly Opl[] ym = { new Opl(), new Opl() };
        private int latch;
        private bool latchIrq;
        private long playStart = -1;
        private readonly int[,] last = new int[2, 0x100];

        public Machine(byte[] rom)
        {
            Rom = rom;
            for (int c = 0; c < 2; c++) for (int r = 0; r < 0x100; r++) last[c, r] = -1;
            Cpu = new Z80(this);
            Cpu.PC = 0; Cpu.SP = 0xFFFF; Cpu.Im = 1;
        }

        public void Play(int code)
        {
            var init = Log.Select(x => (0.0, x.chip, x.reg, x.val)).ToList();
            Log.Clear();
            Log.AddRange(init);
            playStart = Cpu.Cycles;
            Send(code);
        }

        /// <summary>메인 CPU가 명령 래치를 씀 (IRQ hold).</summary>
        public void Send(int code) { latch = code & 0xFF; latchIrq = true; }

        private void Push(int v)
        {
            Cpu.SP = (Cpu.SP - 2) & 0xFFFF;
            Write(Cpu.SP, (byte)v); Write((Cpu.SP + 1) & 0xFFFF, (byte)(v >> 8));
        }

        private static long Period(int ticks, int count) { return Math.Max(1, (long)((double)ticks * (256 - count) / OplClock * CpuClock)); }

        public void RunSeconds(double s) { Run((long)(CpuClock * s)); }

        public void Run(long cycles)
        {
            long end = Cpu.Cycles + cycles;
            while (Cpu.Cycles < end)
            {
                long now = Cpu.Cycles;
                foreach (var y in ym)
                {
                    if (now >= y.Next1) { y.Next1 += Period(288, y.T1); if ((y.Ctl & 0x40) == 0) y.Flags |= 0xC0; }
                    if (now >= y.Next2) { y.Next2 += Period(1152, y.T2); if ((y.Ctl & 0x20) == 0) y.Flags |= 0xA0; }
                }
                if (latchIrq && Cpu.Iff1)
                {
                    latchIrq = false;   // hold: 받으면 내려감
                    Irqs++;
                    Cpu.Halted = false;
                    Cpu.Iff1 = Cpu.Iff2 = false;
                    Push(Cpu.PC);
                    Cpu.PC = 0x38;
                    Cpu.Cycles += 13;
                }
                if (Cpu.Halted)
                {
                    long next = Math.Min(Math.Min(ym[0].Next1, ym[0].Next2), Math.Min(ym[1].Next1, ym[1].Next2));
                    if (next >= end) { Cpu.Cycles = end; break; }
                    Cpu.Cycles = Math.Max(Cpu.Cycles + 4, next);
                    continue;
                }
                Cpu.Step();
            }
        }

        public byte Read(int a)
        {
            a &= 0xFFFF;
            if (a < 0x8000) return Rom[a];
            if (a < 0xA000) return Ram[a - 0x8000];
            switch (a)
            {
                case 0xA000: return (byte)(ym[0].Flags | 0x06);   // 상태: bit7 IRQ · bit6 T1 · bit5 T2, ADPCM 준비 (bit3 BUF RDY 아님 · bit2 · 1 = Y8950 고정 1)
                case 0xA001: LatchReads++; return (byte)latch;
                case 0xC000: return (byte)(ym[1].Flags | 0x06);
                case 0xC001: return 0;
                case 0xA005: case 0xA006: return 0;   // MAME nop
            }
            OtherReads.TryGetValue(a, out int c); OtherReads[a] = c + 1;
            return 0xFF;
        }

        public void Write(int a, byte v)
        {
            a &= 0xFFFF;
            if (a >= 0x8000 && a < 0xA000) { Ram[a - 0x8000] = v; return; }
            if (a < 0x8000) return;
            switch (a)
            {
                case 0xA000: ym[0].Addr = v; return;
                case 0xA001: OplWrite(0, v); return;
                case 0xC000: ym[1].Addr = v; return;
                case 0xC001: OplWrite(1, v); return;
                case 0xA005: case 0xA006: return;   // MAME nop
            }
            OtherWrites.TryGetValue(a, out int c); OtherWrites[a] = c + 1;
        }

        public byte In(int p) { return 0xFF; }
        public void Out(int p, byte v) { }

        private void OplWrite(int c, int v)
        {
            var y = ym[c];
            int reg = y.Addr;
            switch (reg)
            {
                case 0x02: y.T1 = v; return;
                case 0x03: y.T2 = v; return;
                case 0x04:
                    {
                        if ((v & 0x80) != 0) { y.Flags = 0; return; }
                        int old = y.Ctl;
                        y.Ctl = v;
                        if ((v & 1) != 0 && (old & 1) == 0) y.Next1 = Cpu.Cycles + Period(288, y.T1); else if ((v & 1) == 0) y.Next1 = long.MaxValue;
                        if ((v & 2) != 0 && (old & 2) == 0) y.Next2 = Cpu.Cycles + Period(1152, y.T2); else if ((v & 2) == 0) y.Next2 = long.MaxValue;
                        return;
                    }
            }
            if (playStart < 0) playStart = Cpu.Cycles;
            double t = Math.Max(0, (Cpu.Cycles - playStart) * VgmSong.Rate / CpuClock);
            if ((reg >= 0x07 && reg <= 0x0C) || (reg >= 0x10 && reg <= 0x12))
            {
                if (Pcm[c].Length > 0) Log.Add((t, 2 + c, reg, v));   // Y8950 ADPCM → 이 프로그램 안 명령 DCh
                return;
            }
            if (reg < 0x20 && reg != 0x08) return;   // 시험 · 키보드 · I/O
            bool keep = (reg >= 0xB0 && reg <= 0xB8) || reg == 0xBD;
            if (!keep) { if (last[c, reg] == v) return; last[c, reg] = v; }
            Log.Add((t, c, reg, v));
        }

        public VgmSong ToVgm(double seconds, double fade)
        {
            var w = new VgmWriter { System = "Cyber Tank Y8950 × 2 (hoot)", Notes = "hoot taito cybertnk" };
            w.SetClock(VgmWriter.ClockYmf262, OplClock * 4);
            w.Write(0x5F, 0x05, 0x01);   // NEW = 1
            bool rhythm2 = Log.Any(x => x.chip == 1 && x.reg == 0xBD && (x.val & 0x20) != 0);
            bool rhythm1 = Log.Any(x => x.chip == 0 && x.reg == 0xBD && (x.val & 0x20) != 0);
            int bank0 = rhythm2 && !rhythm1 ? 1 : 0;
            double total = seconds * VgmSong.Rate;
            long at = 0;
            foreach (var x in Log.OrderBy(x => x.t))
            {
                long ts = (long)Math.Min(total, Math.Max(0, x.t));
                if (ts > at) { w.Wait(ts - at); at = ts; }
                if (x.chip >= 2) { w.Write(new byte[] { 0xDC, (byte)x.reg, (byte)x.val, (byte)(x.chip - 2) }); continue; }
                int bank = x.chip == bank0 ? 0 : 1, r = x.reg, v = x.val;
                if (r >= 0xE0 && r <= 0xF5) v = 0;
                if (r >= 0xC0 && r <= 0xC8) v = (v & 0x0F) | 0x30;
                if (bank == 1 && (r == 0xBD || r == 0x08)) continue;
                w.Write((byte)(bank == 0 ? 0x5E : 0x5F), r, v);
            }
            if ((long)total > at) w.Wait((long)total - at);
            var song = VgmFormat.Read(w.ToArray());
            song.FadeSeconds = Math.Max(0, Math.Min(fade, seconds / 2));
            bool a1 = Log.Any(x => x.chip == 2 && x.reg == 0x07 && (x.val & 0x80) != 0), a2 = Log.Any(x => x.chip == 3 && x.reg == 0x07 && (x.val & 0x80) != 0);
            if (a1 || a2) { song.Y8950AdpcmClock = OplClock; song.Y8950Rom = Pcm[0]; if (a2) song.Y8950Rom2 = Pcm[1]; }
            if (Log.Count == 0) song.UnsupportedChips.Add("(칩 쓰기 없음)");
            return song;
        }
    }
}
