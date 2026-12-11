using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using AdlibComposer.Formats;

namespace AdlibComposer.Audio;

/// <summary>
/// chipmidi C12 (v4.0.11): 게임 음색 뱅크 — GM 16갈래마다 4연산자 FM 음색 하나 (OPN · OPM 공용, 논리 연산자 순서 = 알고리즘 순서).
/// <see cref="FmVoiceHarvest"/>가 hoot · VGM 곡에서 뽑고, <see cref="ChipMidiSynth.SetGameVoices"/>가 FM 풍에 넣는다.
/// 파일 (.fmv) = 글: 머리 줄 "FMOPL game voices 1", name= · source=, 갈래마다 "f alg fb | dt mul tl ks ar d1r d2r sl rr | … (4)".
/// </summary>
public sealed class FmVoiceBank
{
    public const int Families = 16;
    public const string Extension = ".fmv";
    private const string Magic = "FMOPL game voices 1";

    public sealed class Op { public int Dt, Mul, Tl, Ks, Ar, D1r, D2r, Sl, Rr; }

    public sealed class Patch
    {
        public int Alg, Fb;
        public readonly Op[] Ops = new Op[4];
        /// <summary>뽑은 곡에서 이 음색이 울린 시간 (초, 정보용).</summary>
        public double Seconds;
        /// <summary>울린 음 평균 (MIDI 음 번호, 정보용).</summary>
        public double MeanNote;

        public Patch Clone()
        {
            var p = new Patch { Alg = Alg, Fb = Fb, Seconds = Seconds, MeanNote = MeanNote };
            for (int o = 0; o < 4; o++) { var q = Ops[o]; p.Ops[o] = new Op { Dt = q.Dt, Mul = q.Mul, Tl = q.Tl, Ks = q.Ks, Ar = q.Ar, D1r = q.D1r, D2r = q.D2r, Sl = q.Sl, Rr = q.Rr }; }
            return p;
        }

        /// <summary>같은 소리인가 (정보 칸 빼고).</summary>
        public string Key()
        {
            var sb = new StringBuilder();
            sb.Append(Alg).Append('/').Append(Fb);
            foreach (var q in Ops) sb.Append('|').Append(q.Dt).Append(',').Append(q.Mul).Append(',').Append(q.Tl).Append(',').Append(q.Ks).Append(',').Append(q.Ar)
                .Append(',').Append(q.D1r).Append(',').Append(q.D2r).Append(',').Append(q.Sl).Append(',').Append(q.Rr);
            return sb.ToString();
        }
    }

    public string Name = "";
    /// <summary>뽑은 곡 (경로 또는 이름).</summary>
    public string Source = "";
    /// <summary>갈래 0~15 (null = 기본 음색).</summary>
    public readonly Patch[] Patches = new Patch[Families];
    /// <summary>곡에서 찾은 서로 다른 음색 수 (정보용).</summary>
    public int Distinct;

    public int Count { get { return Patches.Count(p => p != null); } }

    public void Save(string path)
    {
        var sb = new StringBuilder();
        sb.Append(Magic).Append('\n');
        sb.Append("name=").Append((Name ?? "").Replace('\n', ' ')).Append('\n');
        sb.Append("source=").Append((Source ?? "").Replace('\n', ' ')).Append('\n');
        sb.Append("distinct=").Append(Distinct.ToString(CultureInfo.InvariantCulture)).Append('\n');
        sb.Append("# family alg fb | dt mul tl ks ar d1r d2r sl rr (operator 1..4 in algorithm order) | seconds mean-note\n");
        for (int f = 0; f < Families; f++)
        {
            var p = Patches[f];
            if (p == null) continue;
            sb.Append(f).Append(' ').Append(p.Alg).Append(' ').Append(p.Fb);
            foreach (var q in p.Ops) sb.Append(" | ").Append(q.Dt).Append(' ').Append(q.Mul).Append(' ').Append(q.Tl).Append(' ').Append(q.Ks).Append(' ').Append(q.Ar)
                .Append(' ').Append(q.D1r).Append(' ').Append(q.D2r).Append(' ').Append(q.Sl).Append(' ').Append(q.Rr);
            sb.Append(" | ").Append(p.Seconds.ToString("0.###", CultureInfo.InvariantCulture)).Append(' ').Append(p.MeanNote.ToString("0.#", CultureInfo.InvariantCulture)).Append('\n');
        }
        File.WriteAllText(path, sb.ToString(), new UTF8Encoding(false));
    }

    /// <summary>파일 읽기. 형식이 다르면 <see cref="InvalidDataException"/>.</summary>
    public static FmVoiceBank Load(string path)
    {
        var lines = File.ReadAllLines(path, Encoding.UTF8);
        if (lines.Length == 0 || lines[0].Trim() != Magic) throw new InvalidDataException("게임 음색 파일이 아닙니다: " + Path.GetFileName(path));
        var b = new FmVoiceBank();
        foreach (var raw in lines.Skip(1))
        {
            string l = raw.Trim();
            if (l.Length == 0 || l.StartsWith("#")) continue;
            if (l.StartsWith("name=")) { b.Name = l.Substring(5); continue; }
            if (l.StartsWith("source=")) { b.Source = l.Substring(7); continue; }
            if (l.StartsWith("distinct=")) { int.TryParse(l.Substring(9), NumberStyles.Integer, CultureInfo.InvariantCulture, out b.Distinct); continue; }
            var parts = l.Split('|');
            if (parts.Length < 5) throw new InvalidDataException("줄을 읽을 수 없습니다: " + l);
            var head = Ints(parts[0], 3);
            int f = head[0];
            if (f < 0 || f >= Families) throw new InvalidDataException("갈래 번호가 0~15가 아닙니다: " + l);
            var p = new Patch { Alg = head[1] & 7, Fb = head[2] & 7 };
            for (int o = 0; o < 4; o++)
            {
                var v = Ints(parts[1 + o], 9);
                p.Ops[o] = new Op { Dt = v[0], Mul = v[1], Tl = v[2], Ks = v[3], Ar = v[4], D1r = v[5], D2r = v[6], Sl = v[7], Rr = v[8] };
            }
            if (parts.Length > 5)
            {
                var extra = parts[5].Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                if (extra.Length > 0) double.TryParse(extra[0], NumberStyles.Float, CultureInfo.InvariantCulture, out p.Seconds);
                if (extra.Length > 1) double.TryParse(extra[1], NumberStyles.Float, CultureInfo.InvariantCulture, out p.MeanNote);
            }
            b.Patches[f] = p;
        }
        if (string.IsNullOrEmpty(b.Name)) b.Name = Path.GetFileNameWithoutExtension(path);
        return b;
    }

    private static int[] Ints(string s, int n)
    {
        var t = s.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
        if (t.Length != n) throw new InvalidDataException("숫자 " + n + "개가 아닙니다: " + s.Trim());
        return t.Select(x => int.Parse(x, NumberStyles.Integer, CultureInfo.InvariantCulture)).ToArray();
    }
}

/// <summary>
/// chipmidi C12 (v4.0.11): 칩 기록 곡 (VGM · GYM · S98 · hoot 아케이드 보드처럼 VGM 명령으로 된 것)의 FM 레지스터 쓰기를 따라가며
/// 키를 누를 때마다 그 채널 음색을 모으고, 서로 다른 음색을 GM 16갈래에 나눠 <see cref="FmVoiceBank"/>로.
/// 칩: YM2151 (OPM) · YM2612 (OPN2, 둘째 포함) · YM2203 (OPN, 둘) · YM2608 (OPNA) · YM2610 (OPNB). 곡을 소리 내 돌리지 않고 명령만 읽는다 (빠름).
/// 스스로 도는 기종 흉내 (PC-98 DOS · X68000 hoot 등, 명령이 길이뿐인 곡)는 레지스터 쓰기가 명령에 없어 못 뽑는다 (null).
/// <para>갈래 나누기는 소리 모양으로 어림한다: 평균 음 (베이스), 캐리어 엔벨로프 (오래 가나 · 사라지나 · 느린 어택), 알고리즘 (캐리어 수), 모듈레이터 밝기 (TL · MUL · FB).
/// 갈래마다 점수가 가장 높은 음색 (많이 울린 것에 덤), 이미 다른 갈래에 쓴 음색은 덜 고른다. 곡에 음색이 하나라도 있으면 16갈래를 모두 채운다.</para>
/// </summary>
public static class FmVoiceHarvest
{
    /// <summary>읽는 최대 길이 (초).</summary>
    public const double MaxSeconds = 600;

    /// <summary>모은 음색 하나 (서로 다른 것만).</summary>
    public sealed class Found
    {
        public FmVoiceBank.Patch Patch;
        public double Seconds;
        public int Notes;
        public double NoteSum;
        public double MeanNote { get { return Notes > 0 ? NoteSum / Notes : 60; } }
    }

    /// <summary>곡에서 음색을 모아 갈래에 나눈다. FM 키온이 하나도 없으면 null.</summary>
    public static FmVoiceBank FromVgm(VgmSong v, string name = null, double maxSeconds = MaxSeconds, Func<bool> cancel = null)
    {
        var found = Collect(v, maxSeconds, cancel);
        if (found == null || found.Count == 0) return null;
        var bank = Assign(found);
        bank.Name = name ?? Path.GetFileNameWithoutExtension(v.FilePath ?? "") ?? "";
        bank.Source = v.FilePath ?? "";
        return bank;
    }

    /// <summary>칩 하나의 레지스터 상태.</summary>
    private sealed class FmChip
    {
        public bool Opm;
        /// <summary>F번호 → Hz에 곱할 값 (OPN: clock / 144 또는 YM2203 clock / 72, OPM은 KC 표로).</summary>
        public double Clock, Prescale;
        public readonly int[][] Regs = { new int[256], new int[256] };
        /// <summary>채널마다: 눌린 키 (슬롯 비트), 지금 음 (기록 중인 것).</summary>
        public readonly int[] KeyMask = new int[8];
        public readonly Found[] Sounding = new Found[8];
        public readonly double[] Started = new double[8];
    }

    /// <summary>곡의 FM 키온마다 음색을 모은다 (같은 음색은 하나로). 칩이 없거나 명령이 없으면 null.</summary>
    public static List<Found> Collect(VgmSong v, double maxSeconds = MaxSeconds, Func<bool> cancel = null)
    {
        if (v == null || v.Data == null || v.DataOffset <= 0 || v.SelfRunning != null || v.SpcImage != null) return null;
        FmChip Opn(double clock, double div) { return clock > 0 ? new FmChip { Clock = clock, Prescale = div } : null; }
        var opm = v.Ym2151Clock > 0 ? new FmChip { Opm = true, Clock = v.Ym2151Clock } : null;
        var opn2 = Opn(v.Ym2612Clock, 144);
        var opn2b = v.Ym2612Clock2 > 0 ? Opn(v.Ym2612Clock2, 144) : null;
        var opn = Opn(v.Ym2203Clock, 72);
        var opnB = v.Ym2203Clock2 > 0 ? Opn(v.Ym2203Clock2, 72) : null;
        var opna = Opn(v.Ym2608Clock, 144);
        var opnb = Opn(v.Ym2610Clock, 144);
        if (opm == null && opn2 == null && opn == null && opna == null && opnb == null) return null;

        var byKey = new Dictionary<string, Found>();
        var d = v.Data;
        int end = Math.Min(d.Length, v.DataEnd > 0 ? v.DataEnd : d.Length);
        long limit = (long)(maxSeconds * VgmSong.Rate);
        long samples = 0;
        int p = v.DataOffset, steps = 0;
        while (p < end && samples < limit)
        {
            if ((++steps & 0xFFFF) == 0 && cancel != null && cancel()) return null;
            int c = d[p];
            int len = VgmFormat.CommandLength(d, p);
            if (len <= 0 || p + len > d.Length) break;
            double t = samples / (double)VgmSong.Rate;
            switch (c)
            {
                case 0x54: Write(opm, 0, d[p + 1], d[p + 2], t, byKey); break;
                case 0x52: Write(opn2, 0, d[p + 1], d[p + 2], t, byKey); break;
                case 0x53: Write(opn2, 1, d[p + 1], d[p + 2], t, byKey); break;
                case 0xA2: Write(opn2b, 0, d[p + 1], d[p + 2], t, byKey); break;
                case 0xA3: Write(opn2b, 1, d[p + 1], d[p + 2], t, byKey); break;
                case 0x55: Write(opn, 0, d[p + 1], d[p + 2], t, byKey); break;
                case 0xA5: Write(opnB, 0, d[p + 1], d[p + 2], t, byKey); break;
                case 0x56: Write(opna, 0, d[p + 1], d[p + 2], t, byKey); break;
                case 0x57: Write(opna, 1, d[p + 1], d[p + 2], t, byKey); break;
                case 0x58: Write(opnb, 0, d[p + 1], d[p + 2], t, byKey); break;
                case 0x59: Write(opnb, 1, d[p + 1], d[p + 2], t, byKey); break;
                case 0x61: samples += d[p + 1] | d[p + 2] << 8; break;
                case 0x62: samples += 735; break;
                case 0x63: samples += 882; break;
                case 0x66: p = end; continue;
                default:
                    if (c >= 0x70 && c <= 0x7F) samples += (c & 15) + 1;
                    else if (c >= 0x80 && c <= 0x8F) samples += c & 15;
                    break;
            }
            p += len;
        }
        // 아직 울리는 음은 끝 시간까지
        double endT = samples / (double)VgmSong.Rate;
        foreach (var ch in new[] { opm, opn2, opn2b, opn, opnB, opna, opnb })
            if (ch != null)
                for (int i = 0; i < 8; i++)
                    if (ch.Sounding[i] != null) { ch.Sounding[i].Seconds += endT - ch.Started[i]; ch.Sounding[i] = null; }
        return byKey.Values.OrderByDescending(f => f.Seconds).ToList();
    }

    private static readonly int[] OpmSlot = { 0, 16, 8, 24 };   // 논리 1~4 (M1 C1 M2 C2) → OPM 칸
    private static readonly int[] OpnSlot = { 0, 8, 4, 12 };    // 논리 1~4 → OPN 칸 (S1 S2 S3 S4 = +0 +8 +4 +12)
    private static readonly int[] OpmNoteIndex = { 0, 1, 2, 2, 3, 4, 5, 5, 6, 7, 8, 8, 9, 10, 11, 11 };   // KC 아래 4비트 → C#부터 반음

    private static void Write(FmChip x, int port, int r, int val, double t, Dictionary<string, Found> byKey)
    {
        if (x == null) return;
        x.Regs[port][r] = val;
        int ch = -1, mask = 0;
        if (x.Opm && r == 0x08) { ch = val & 7; mask = val >> 3 & 15; }
        else if (!x.Opm && port == 0 && r == 0x28)
        {
            int c = val & 7;
            if ((c & 3) == 3) return;
            ch = c < 4 ? c : c - 1;   // 0~2, 4~6 → 0~5
            mask = val >> 4 & 15;
        }
        if (ch < 0) return;
        int before = x.KeyMask[ch];
        x.KeyMask[ch] = mask;
        if (mask != 0 && before == 0)
        {
            var patch = Snapshot(x, ch);
            if (patch == null) return;
            string key = patch.Key();
            if (!byKey.TryGetValue(key, out var f)) byKey[key] = f = new Found { Patch = patch };
            f.Notes++;
            f.NoteSum += NoteOf(x, ch);
            x.Sounding[ch] = f;
            x.Started[ch] = t;
        }
        else if (mask == 0 && before != 0 && x.Sounding[ch] != null)
        {
            x.Sounding[ch].Seconds += t - x.Started[ch];
            x.Sounding[ch] = null;
        }
    }

    /// <summary>채널 음색 (캐리어 TL은 가장 작은 캐리어가 0이 되게 — 곡의 음량은 빼고 모양만).</summary>
    private static FmVoiceBank.Patch Snapshot(FmChip x, int ch)
    {
        var p = new FmVoiceBank.Patch();
        if (x.Opm)
        {
            var rg = x.Regs[0];
            int con = rg[0x20 + ch];
            p.Alg = con & 7; p.Fb = con >> 3 & 7;
            for (int o = 0; o < 4; o++)
            {
                int s = OpmSlot[o] + ch;
                p.Ops[o] = new FmVoiceBank.Op
                {
                    Dt = rg[0x40 + s] >> 4 & 7, Mul = rg[0x40 + s] & 15, Tl = rg[0x60 + s] & 127, Ks = rg[0x80 + s] >> 6, Ar = rg[0x80 + s] & 31,
                    D1r = rg[0xA0 + s] & 31, D2r = rg[0xC0 + s] & 31, Sl = rg[0xE0 + s] >> 4, Rr = rg[0xE0 + s] & 15,
                };
            }
        }
        else
        {
            int port = ch / 3, c = ch % 3;
            var rg = x.Regs[port];
            int fb = rg[0xB0 + c];
            p.Alg = fb & 7; p.Fb = fb >> 3 & 7;
            for (int o = 0; o < 4; o++)
            {
                int s = OpnSlot[o] + c;
                p.Ops[o] = new FmVoiceBank.Op
                {
                    Dt = rg[0x30 + s] >> 4 & 7, Mul = rg[0x30 + s] & 15, Tl = rg[0x40 + s] & 127, Ks = rg[0x50 + s] >> 6, Ar = rg[0x50 + s] & 31,
                    D1r = rg[0x60 + s] & 31, D2r = rg[0x70 + s] & 31, Sl = rg[0x80 + s] >> 4, Rr = rg[0x80 + s] & 15,
                };
            }
        }
        int min = 127;
        for (int o = 0; o < 4; o++) if (ChipMidiSynth.Carrier(p.Alg, o)) min = Math.Min(min, p.Ops[o].Tl);
        if (min >= 100) return null;   // 캐리어가 모두 꺼진 채널 (소리 없음 · 초기화 중)
        for (int o = 0; o < 4; o++) if (ChipMidiSynth.Carrier(p.Alg, o)) p.Ops[o].Tl -= min;
        if (p.Ops.All(q => q.Ar == 0)) return null;   // 어택 0 = 소리 안 남
        return p;
    }

    /// <summary>채널 지금 음 (MIDI 음 번호, 어림).</summary>
    private static double NoteOf(FmChip x, int ch)
    {
        if (x.Opm)
        {
            int kc = x.Regs[0][0x28 + ch];
            int oct = kc >> 4 & 7;
            double m = 13 + oct * 12 + OpmNoteIndex[kc & 15];   // 3.579545MHz 기준
            return m + 12 * Math.Log(x.Clock / 3579545.0, 2);
        }
        int port = ch / 3, c = ch % 3;
        int hi = x.Regs[port][0xA4 + c], lo = x.Regs[port][0xA0 + c];
        int block = hi >> 3 & 7, fnum = (hi & 7) << 8 | lo;
        if (fnum == 0) return 60;
        double hz = fnum * (x.Clock / x.Prescale) * Math.Pow(2, block - 1) / (1 << 20);
        return 69 + 12 * Math.Log(hz / 440.0, 2);
    }

    // ------------------------------------------------------------ 갈래 나누기

    /// <summary>소리 모양 (0~1 칸들).</summary>
    private struct Shape
    {
        public double Note, Sustain, SlowAttack, Bright, Carriers, Percussive, Inharmonic, Release;
    }

    private static Shape ShapeOf(Found f)
    {
        var p = f.Patch;
        var s = new Shape { Note = f.MeanNote };
        int nc = 0; double sus = 0, ar = 0, rr = 0, dec = 0;
        double bright = 0; int nm = 0; bool inharm = false;
        for (int o = 0; o < 4; o++)
        {
            var q = p.Ops[o];
            if (ChipMidiSynth.Carrier(p.Alg, o))
            {
                nc++;
                // 오래 가는가: D1R 0이거나 SL 0이면 첫 감쇠 없음, D2R 0이면 머무름
                bool firstHolds = q.D1r == 0 || q.Sl == 0;
                double hold = (firstHolds ? 1 : Math.Max(0, 1 - q.Sl / 6.0)) * (q.D2r == 0 ? 1 : Math.Max(0, 1 - q.D2r / 8.0));
                sus += hold;
                dec += Math.Max(firstHolds ? 0 : q.D1r, q.D2r) / 31.0;
                ar += q.Ar;
                rr += q.Rr;
            }
            else
            {
                nm++;
                bright += Math.Max(0, (60 - q.Tl) / 60.0) * (q.Mul >= 4 ? 1.3 : 1);
                if (q.Mul >= 5 && q.Mul != 8) inharm |= q.Tl < 40;
            }
        }
        s.Carriers = nc / 4.0;
        s.Sustain = nc > 0 ? sus / nc : 0;
        s.SlowAttack = nc > 0 ? Math.Max(0, Math.Min(1, (28 - ar / nc) / 16.0)) : 0;
        s.Release = nc > 0 ? rr / nc / 15.0 : 0.5;
        s.Bright = Math.Min(1, (nm > 0 ? bright / nm : 0) + p.Fb / 14.0);
        s.Percussive = Math.Min(1, (nc > 0 ? dec / nc : 0) * 2) * (1 - s.Sustain);
        s.Inharmonic = inharm ? 1 : 0;
        return s;
    }

    /// <summary>갈래 f에 이 모양이 맞는 정도 (클수록).</summary>
    private static double Score(int f, Shape s)
    {
        double bass = Clamp((52 - s.Note) / 10.0), high = Clamp((s.Note - 66) / 12.0), mid = 1 - Math.Min(1, Math.Abs(s.Note - 62) / 18.0);
        double sus = s.Sustain, dec = 1 - s.Sustain, slow = s.SlowAttack, fast = 1 - s.SlowAttack, bright = s.Bright, many = s.Carriers;
        switch (f)
        {
            case 0: return dec * 2 + fast + mid - bass * 2;                              // 피아노
            case 1: return dec * 1.5 + fast + high + s.Inharmonic * 1.5 - bass * 2;      // 크로매틱 타악기
            case 2: return sus * 2 + fast + many * 2 - bass;                             // 오르간
            case 3: return dec * 1.5 + fast + bright + mid * 0.5 - bass;                 // 기타
            case 4: return bass * 4 + fast * 0.5;                                        // 베이스
            case 5: return sus * 2 + slow * 2 + mid - bass * 2 - bright * 0.5;           // 현악기
            case 6: return sus * 2 + slow * 1.5 + many - bass * 2;                       // 앙상블
            case 7: return sus * 2 + bright * 1.5 + mid + (1 - many) * 0.5 - bass * 2;   // 금관
            case 8: return sus * 2 + fast + mid + (1 - bright) * 0.5 - bass * 2;         // 리드 (목관)
            case 9: return sus * 1.5 + (1 - bright) * 1.5 + high - bass * 2;             // 파이프
            case 10: return sus * 2 + fast + bright * 1.5 + high * 0.5 - bass * 2;       // 신스 리드
            case 11: return sus * 1.5 + slow * 2 + many * 1.5 - bass * 2;                // 신스 패드
            case 12: return s.Inharmonic + slow + bright - bass;                         // 신스 효과
            case 13: return dec * 1.5 + bright + high * 0.5 - bass;                      // 민속 악기
            case 14: return s.Percussive * 2 + dec + s.Inharmonic - bass;                // 타악기
            default: return s.Inharmonic * 2 + bright - bass;                            // 효과음
        }
    }

    private static double Clamp(double x) { return x < 0 ? 0 : x > 1 ? 1 : x; }

    /// <summary>모은 음색을 16갈래에 (많이 울린 것에 덤, 같은 음색을 여러 갈래에 쓰면 점수를 깎는다).</summary>
    public static FmVoiceBank Assign(IList<Found> found)
    {
        var bank = new FmVoiceBank { Distinct = found.Count };
        if (found.Count == 0) return bank;
        var shapes = found.Select(ShapeOf).ToArray();
        double maxSec = Math.Max(1e-6, found.Max(f => f.Seconds));
        var used = new int[found.Count];
        // 베이스 먼저 (가장 뚜렷), 그다음 차례대로
        int[] order = { 4, 0, 2, 5, 7, 10, 11, 3, 8, 1, 6, 9, 13, 14, 12, 15 };
        foreach (int f in order)
        {
            int best = -1; double bestScore = double.MinValue;
            for (int i = 0; i < found.Count; i++)
            {
                double use = found[i].Seconds / maxSec;
                double sc = Score(f, shapes[i]) + 0.8 * Math.Sqrt(use) - 1.2 * used[i];
                if (sc > bestScore) { bestScore = sc; best = i; }
            }
            used[best]++;
            var p = found[best].Patch.Clone();
            p.Seconds = found[best].Seconds;
            p.MeanNote = found[best].MeanNote;
            bank.Patches[f] = p;
        }
        return bank;
    }
}
