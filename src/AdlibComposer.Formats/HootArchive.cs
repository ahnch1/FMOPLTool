using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace AdlibComposer.Formats;

/// <summary>
/// hoot 아카이브 zip ↔ hoot 목록(xml) 항목: zip 이름 = 항목의 &lt;romlist archive="…"&gt;.
/// zip을 풀 때 (<see cref="ZipFolder.Extract"/>) 그 zip을 쓰는 재생할 수 있는 항목(<see cref="Playable"/>: PC-98 DOS 흉내 · SPC · KSS · NSF · GBS)마다
/// 항목 XML 하나를 <see cref="Extension"/> 파일로 푼 폴더에 써 둔다 → 파일 목록 · Jukebox에서 곡이 여럿 든 파일처럼 보인다.
/// <para>목록 찾기: zip이 있는 폴더부터 위로 세 단계까지, 그 폴더나 그 아래 xml_new · xml에 *.xml이 있는 곳 (hoot 배포 모양: hoot.exe 옆 xml\, 기종 폴더 pc98\).
/// 처음 한 번 목록 전체(수십 MB)를 훑어 archive → 항목 색인을 만든다 (기종 흉내 항목만 남김).</para>
/// </summary>
public static class HootArchive
{
    public const string Extension = ".hoot";
    /// <summary>항목을 써 둔 표시 (재생할 수 있는 드라이버가 늘면 이름을 바꿔 이미 푼 zip에도 다시 쓴다: 2 = SPC · KSS · NSF · GBS 더함, 3 = PC/AT DOS, 4 = MIDI 판, 5 = pc98vx · pc98).</summary>
    private const string Mark = ".fmopl_hoot94";

    /// <summary>
    /// 재생할 수 있는 hoot 드라이버 · 형식: pc98dos opn · opna · 86 · beep · pcatdos adlib · soundblaster16 · beep (기계 흉내), 그리고 이미 읽는 파일을 곡 코드로 고르는 것 —
    /// snes spc (rom offset = 곡 코드 → 그 .spc), msx kss · nes nsf · gb gbs (곡 코드 = 파일 안 곡 번호).
    /// 옵션 midiout이 있는 항목(MIDI 판)은 색인에서 뺀다.
    /// </summary>
    /// <summary>HootPsgBoard (Z80 + AY · SN 옛 보드, v2.5.21~) 배치가 있는 "드라이버/형식" — HootPsgBoard.Layouts와 같게 둠 (SelfTest가 확인).</summary>
    /// <summary>HootWsgMain (남코 WSG 메인 CPU 보드, v2.5.23~) 배치가 있는 "드라이버/형식" — HootWsgMain.Layouts와 같게 둠 (SelfTest가 확인).</summary>
    public static readonly HashSet<string> WsgMain = new HashSet<string> { "namco/pacman", "namco/jrpacman", "namco/rallyx" };
    public static readonly HashSet<string> PsgBoard = new HashSet<string> { "konami/circusc", "konami/mikie", "konami/trackfld", "konami/hyperspt", "konami/sbasketb", "tehkan/bombjack", "tecmo/solomon", "nichibutsu/cop01", "nichibutsu/magmax", "nichibutsu/tubep", "tehkan/swimmer", "jaleco/fcombat", "bootleg/masao" };

    public static bool Playable(string driver, string type)
    {
        string d = (driver ?? "").Trim().ToLowerInvariant(), t = (type ?? "").Trim().ToLowerInvariant();
        if (PsgBoard.Contains(d + "/" + t)) return true;
        if (WsgMain.Contains(d + "/" + t)) return true;
        switch (d)
        {
            case "pc98dos": case "pc9821dos": case "pc88vados": case "pc98vx": case "pc98": case "pc88va": return t == "opn" || t == "opna" || t == "86" || t == "beep" || (d == "pc98vx" && (t == "amd98" || t == "soundorchestra")) || (d == "pc98dos" && t == "soundblaster16");
            case "pcatdos": return t == "adlib" || t == "soundblaster16" || t == "beep" || t == "gameblaster" || t == "tandy" || t == "ps1";   // ps1 = PS/1 SN76496 205h (v2.5.25~)
            case "snes": return t == "spc";
            case "msx": return t == "kss" || t == "generic" || t == "ds4"    // ds4 = hoot ds4.cpp (HootMsx)
                || t == "ascii16";                                                                         // ASCII16 메가롬 카트리지 + 시작 코드 (HootMsx, v2.5.25~)
            case "pc80sr": return t == "opn";   // PC-8001mkIISR (xanadu_80sr): PC-88 hoot 포트 그대로 (HootPc88, v2.5.26~)
            case "pc88": return t == "opn" || t == "opna" || t == "8801-11" || t == "generic"
                || t == "starship"                                                                         // 옛 hoot starship.cpp 이름, 지금 PATCH = hoot 포트 (init_pc E000h, v2.5.26~)
                || t == "romancia" || t == "xanadu" || t == "xanadu2" || t == "asteka2";   // hoot oldfalcom.cpp 규약 (HootPc88 Falcom)   // 8801-11 = OPN을 사운드 보드 II 포트 (A8h~) · generic = OPNA (옛 이름)
            case "x1": return t == "psg" || t == "opm" || t == "opn";   // opn = YM2203 보드 00E0h (HootX1, v2.5.25~)
            case "mucomfm": return t == "ys" || t == "ysav";   // 팔콤 Ys (HootFm7 Falcom, v2.5.27~)
            case "fm7": case "fm77av": return t == "generic" || t == "xanadu" || t == "xanadu2";   // 6809 + PSG · OPN (HootFm7), xanadu · xanadu2 = 팔콤 (v2.5.27~)
            case "neogeo": return t == "generic";
            case "dataeast": return t == "thndzone" || t == "thunderzone" || t == "supbtime" || t == "deco32" || t == "wolffang" || t == "generic"   // HuC6280 + YM2151 + OKIM6295 × 2
                || t == "midres"   // HuC6280 + YM3812 + YM2203 + OKIM6295 (HootDeco midres 배치)
                || t == "cobracom" || t == "drgninja" || t == "karnov" || t == "triothep" || t == "lastmisn" || t == "makyosen"    // 6502 + YM2203 + YM3812/YM3526 (+ OKIM6295) (HootDeco6502)
                || t == "brkthru" || t == "exprraid"                                                       // 6809 + YM2203 + YM3526 (HootDeco6809)
                || t == "nslasher";                                                                        // Z80 + YM2151 + OKIM6295 × 2 (HootOpmBoard.NightSlashers)
            case "jaleco": return t == "megasys1" || t == "argus" || t == "valtric" || t == "butasan" || t == "momoko" || t == "exerizer";   // + Z80 + YM2203 (HootOpmBoard Opn, v2.5.17)                                                       // 68000 + YM2151 + OKIM6295 × 2
            case "sega": return t == "system1" || t == "system16a" || t == "system16b"                   // Z80 + SN76489 × 2 / Z80 + YM2151 + uPD7759
                || t == "system18" || t == "system32"                                                      // Z80 + YM3438 × 2 + RF5C68 (HootSegaSystem18)
                || t == "outrun" || t == "shangon" || t == "toutrun" || t == "aburner" || t == "spmonaco" || t == "gforce" || t == "pdrift"   // Z80 + YM2151 + 세가 PCM
                || t == "hangon" || t == "sharrier" || t == "eropnx2"                                        // Z80 + YM2203 + 세가 PCM
                || t == "sg1000"                                                                           // SG-1000 카트리지 (HootSg1000 → Sgc 기계, v2.5.24~)
                || t == "model2a" || t == "model3"                                                          // 68000 + SCSP (× 2) (HootSegaScsp, v2.5.40~)
                || t == "model2" || t == "system_multi"                                                    // 68000 + YM3438 + MultiPCM × 2 / Z80 + YM3438 + MultiPCM (HootSegaMultiPcm, v2.5.42~)
                || t == "pico";                                                                            // 피코 (HootPico: 68000 + PSG, hoot.exe 롬 CRC32 표, v2.5.28~)
            case "bootleg": return t == "outrun";                                                        // Z80 + YM2151 + 세가 PCM (해적판)
            case "cave": return t == "ddonpach" || t == "uopoko" || t == "guwange" || t == "gaia" || t == "korokoro" || t == "crusherm";   // 메인 68000 게임 프로그램 + hoot 패치 + YMZ280B (HootCave, v2.5.43~)
            case "eighting": return t == "bbakraid";                                                    // Z80 + YMZ280B (HootCave, v2.5.43~)
            case "irem": return t == "m72"                                                               // Z80 + YM2151
                || t == "m62"                                                                              // M6803 + AY-3-8910 × 2 (HootIremM62)
                || t == "m92";                                                                             // 암호 V35 + YM2151 + GA20 (HootIremM92, v3.0.17~)
            case "capcom": return t == "cps1" || t == "cps2" || t == "cps1qs" || t == "zn"              // Z80 + YM2151 + OKIM6295 / Z80 + QSound (cps1qs = Kabuki 암호, zn = 래치 + NMI)
                || t == "opn2" || t == "rushcrsh" || t == "tigerroad" || t == "commando" || t == "sidearms" || t == "blktiger"
                || t == "bionicc" || t == "exedexes" || t == "lastduel" || t == "madgear";                                                                         // Z80 + YM2151 (HootOpmBoard.BionicCommando)                                     // Z80 + YM2203 × 2 (HootCapcomOpn)
            case "technos": return t == "ddragon2" || t == "ddragon3" || t == "ctribe";
            case "tecmo": return t == "tecmo16"   // (spbactn = 배치는 HootOpmBoard에 있으나 무음 — docs/total-plan.md 2절 남김)
                                                                         // Z80 + YM2151 + OKIM6295 (HootOpmBoard.Tecmo16)
                || t == "gaiden"                                                                           // Z80 + YM2203 × 2 + OKIM6295 (HootGaiden)
                || t == "wc90"                                                                             // Z80 + YM2608 (HootYm2610Board.Wc90, v2.5.45~)
                || t == "rygar" || t == "gemini";                                                          // Z80 + YM3812 + MSM5205 (HootTecmoAdpcm)
            case "taito": return t == "f3system" || t == "ringrage" || t == "ridingf" || t == "gseeker" || t == "galastrm" ||   // F3 사운드 보드 (HootTaitoF3)
                 t == "f2system" || t == "bsystem" || t == "dual68" || t == "xsystem" || t == "fx1a" || t == "sonicb"   // Z80 + YM2610 + TC0140SYT
                || t == "fullt" || t == "rainbow" || t == "daisenpuu" || t == "opwolf" || t == "volfied" || t == "darius" || t == "mlanding"   // Z80 + YM2151 (+ MSM5205) + TC0140SYT (HootTaitoOpm)
                || t == "bshark" || t == "spacegun"   // Z 시스템: 서브 68000 + YM2610 (HootTaitoZ, v2.5.50~)
                || t == "masterw" || t == "viofight"   // 타이토 B: Z80 + YM2203 (+ OKIM6295) + TC0140SYT (HootTaitoOpm)
                || t == "bubblebobble" || t == "tokio" // Z80 + YM2203 + YM3526 (HootTaitoBubble)
                || t == "taitosj" || t == "halleysc" // Z80 + AY × 3 + DAC (HootTaitoSj, halleysc = v2.5.35~)
                || t == "cybertnk"   // Z80 + Y8950 × 2 (HootCyberTank, v2.5.36~)
                || t == "flstory" || t == "nycaptor" || t == "msisaac" || t == "buggychl"   // Z80 + AY + MSM5232 (HootTaitoMsm)
                || t == "lsasquad" || t == "kabukiz"   // Z80 + YM2203 (+ AY) (HootTaitoOpn)
                || t == "tnzs" || t == "plumppop" || t == "chukatai" || t == "insectx" || t == "kageki" || t == "arkanoid2"   // 옛 tnzs 보드 서브 CPU + YM2203, 공유 RAM 명령 (HootTaitoOpn, v2.5.34~)
                || t == "zn" || t == "gnet"   // ZOOM 보드: MN10200 + ZSG-2 (HootTaitoZoom, v3.0.18~)
                || t == "kikikai" || t == "kicknrun" || t == "kage";   // mexico86 사운드 CPU (공유 RAM 명령) · Legend of Kage (래치 + YM2203 × 2) (HootTaitoOpn, v2.5.35~)
            case "seibu": return t == "raiden" || t == "raiden2";
            case "yunsung": return t == "nmg5" || t == "pclubys" || t == "yunsun16";                                          // Z80 + YM3812 + OKIM6295 (HootYunsung)                                                          // Z80 + YM3812 + OKIM6295 (HootSeibu)
            case "easttechnology": return t == "gigandes";                                             // 타이토 X 사운드 (HootTaito)
            case "deniam": return t == "deniam16b";                                                      // Z80 + YM3812 + OKI (HootOpmBoard Opl)
            case "f2system": return t == "crospang";                                                     // Z80 + YM3812 + OKI (HootOpmBoard Opl)
            case "kaneko": return t == "airbuster" || t == "djboy" || t == "hvyunit";                     // Z80 + YM2203 (+ OKI) (HootOpmBoard Opn)
            case "nmk": return t == "tdragon2";                                                          // Z80 + YM2203 + OKI × 2 + NMK112 (HootOpmBoard Opn)
            case "fuuki": return t == "fg3";                                                             // Z80 + YMF278B (HootFuuki, v2.5.48~)
            case "marble": return t == "hotdogst";                                                       // 케이브 Z80 + YM2203 + OKI (HootOpmBoard Opn)
            case "dooyong": return t == "superx";                                                        // Z80 + YM2151 + OKIM6295 (HootOpmBoard.DooyongSuperX)
            case "atlus": return t == "blazeon" || t == "wingforc" || t == "pwrinst1" || t == "pwrinst2";                                       // 카네코 Z80 + YM2151 (+ OKIM6295) (HootOpmBoard)
            case "raizing": return t == "bgaregga";                                                      // Z80 + YM2151 + OKIM6295 (HootOpmBoard.RaizingGaregga)
            case "upl": return t == "robokid" || t == "tharrier";                                                           // Z80 + YM2203 × 2 (HootUpl, VGM 듀얼 YM2203)
            case "alpha": return t == "68k2";                                                             // Z80 + YM2203 + YM2413 + DAC (HootAlpha68k)
            case "nichibutsu": return t == "terracre" || t == "terraf" || t == "cclimbr2" || t == "myvision";   // myvision = My Vision 카트리지 (HootMyVision, v2.5.25~)                                  // Z80 + YM3526/YM3812 + DAC (HootNichibutsu)
            case "snk": return t == "3812" || t == "3526_8950" || t == "3526x2" || t == "fitegolf";                                                               // SNK68: Z80 + YM3812 + uPD7759 (HootSnk68)
            case "toaplan": return t == "generic" || t == "snowbros";                                                        // 토아플랜 1 · Twin Cobra: Z80 + YM3812 (HootToaplan)
            case "namco": return t == "system1"                                                          // 6809 + YM2151 + CUS30 (HootNamcoSys1)
                || t == "wsg6809"                                                                          // 6809 + 15XX (HootNamcoWsg6809)
                || t == "wsgz80"                                                                           // Z80 + WSG (HootNamcoWsgZ80)
                || t == "system2"                                                                          // 6809 + YM2151 + C140 (HootNamcoSys2)
                || t == "system86" || t == "wsg63701"                                                      // HD63701 MCU + (YM2151) + CUS30 (HootNamcoSys86)
                || t == "system11" || t == "system22" || t == "nb1"                                        // M37702 + C352, S22 BIOS (HootNamcoC352, v3.0.15~)
                || t == "system12" || t == "nd1"                                                           // H8/3002 + C352 (HootNamcoH8, v3.0.16~)
                || t == "na1";                                                                             // C69 (M37702 NSA-BIOS) + C219 (HootNamcoNa1, v3.0.19~)
            case "banpresto": return t == "dbz" || t == "ultraman"                                         // Z80 + YM2151 + OKIM6295 (HootOpmBoard 배치)
                || t == "agallet" || t == "metmqstr" || t == "mazinger" || t == "macross2"                                                       // 케이브 Z80 + YM2151 + OKIM6295 × 2 (HootOpmBoard)
                || t == "godzilla" || t == "sdgndmps"                                                      // 세이부 사운드 + YM2151 (HootSeibu raiden2)
                || t == "msgundam";                                                                        // 메인 68000 게임 프로그램 + hoot 패치 + X1-010 (HootSeta, v2.5.44~)
            case "allumer": return t == "madshark" || t == "magspeed";                                   // 메인 68000 + hoot 패치 + X1-010 (HootSeta, v2.5.44~)
            case "athena": return t == "atehate" || t == "daioh" || t == "drgnunit" || t == "stg" || t == "wits";   // (HootSeta, v2.5.44~)
            case "seta": return t == "metafox";                                                          // (HootSeta, v2.5.44~)
            case "konami": return t == "snatcher"   // PC-88 Snatcher (pc88 opna 판과 같은 것, 곡 코드 16비트 → HootPc88, v2.5.26~)
                || t == "scramble" || t == "timeplt" || t == "pooyan" || t == "frogger" || t == "rocnrope" || t == "hustler"                     // Z80 + AY-3-8910 × 2 (HootKonamiAy)
                || t == "scontra" || t == "thundercross" || t == "salamander" || t == "hcastle" || t == "crimfght" || t == "twin16" || t == "battlantis" || t == "lethal" || t == "ironhors" || t == "blkpanther" || t == "flakattack" || t == "weclemans" || t == "gradius3" || t == "tmnt"                                                // Z80 + YM2151 + K007232 (HootKonamiK007232)
                || t == "053260" || t == "glfgreat"   // Z80 + YM2151 + K053260 (HootKonami53260, glfgreat v2.5.20)
                || t == "054539" || t == "054539x2" || t == "dadandan" || t == "gaiapolis" || t == "polycomm" || t == "prmrsocr"   // Z80 + (YM2151) + K054539 × 1~2 (HootKonami54539, 뒤 넷 v2.5.19)
                || t == "systemgx"                                                                         // 68000 + K054539 × 2 (HootKonamiGx)
                || t == "hornet" || t == "gticlub"                                                          // 68000 + RF5C400 (HootKonamiHornet, v2.5.41~)
                || t == "rocknrage" || t == "ddribble" || t == "gx400";                                                     // 6809 + YM2151 / YM2203 + VLM5030 (HootKonamiVlm, v2.5.46~)
            case "videosystem": return t == "turbofrc" || t == "aerofgt" || t == "welltris" || t == "fromanc2"
                || t == "fromanc4" || t == "taotaido" || t == "f1gp" || t == "pipedrm" || t == "inufuku"    // v2.5.16 (HootYm2610Board)                                 // Z80 + YM2610 (HootYm2610Board)
                || t == "hatris" || t == "tail2nos";                                                     // Z80 + YM2608 (HootYm2610Board, v2.5.45~)
            case "psikyo": return t == "gunbird" || t == "sengoku";                                                         // Z80 + YM2610 (HootYm2610Board)
            case "atari": return t == "system1";                                                         // 6502 + YM2151 + POKEY (HootAtariSys1, TMS5220 없음)
            case "megadrive": return t == "generic_z80" || t == "iyinc" || t == "1c00" || t == "koei";
            case "x68k": return t == "generic" || t == "mxdrv";   // mxdrv = data 줄 (곡 코드 = offset)의 MDX를 Mdx로
            case "nes": return t == "nsf";
            case "gb": return t == "gbs";
        }
        return false;
    }

    /// <summary>MIDI 판(옵션 midiout)을 낼 수 있는 드라이버: 기계 흉내 (pc98dos · pc98vx · pc98 · pcatdos)의 MPU-401 · MPU-PC98.</summary>
    public static bool MidiPlayable(string driver)
    {
        string d = (driver ?? "").Trim().ToLowerInvariant();
        return d == "pc98dos" || d == "pc9821dos" || d == "pc88vados" || d == "pcatdos" || IsPc98Generic(d) || d == "x68k";
    }

    /// <summary>DOS 없는 PC-98 (hoot PC-98generic): pc98vx, 옛 방식 pc98.</summary>
    public static bool IsPc98Generic(string driver)
    {
        string d = (driver ?? "").Trim().ToLowerInvariant();
        return d == "pc98vx" || d == "pc98" || d == "pc88va";
    }

    /// <summary>항목 하나를 재생할 수 있는가 (드라이버 · 형식 · MIDI 판).</summary>
    public static bool PlayableGame(string driver, string type, bool midiOut)
    {
        return midiOut ? MidiPlayable(driver) : Playable(driver, type);
    }

    private static readonly object gate = new object();
    private static readonly Dictionary<string, Dictionary<string, List<string>>> indexes = new Dictionary<string, Dictionary<string, List<string>>>(StringComparer.OrdinalIgnoreCase);

    /// <summary>zip 옆 (위로 세 단계까지)의 hoot 목록 폴더. 없으면 null.</summary>
    public static string FindListDir(string zipPath)
    {
        string dir;
        try { dir = Path.GetDirectoryName(Path.GetFullPath(zipPath)); } catch (Exception) { return null; }
        for (int up = 0; up < 4 && !string.IsNullOrEmpty(dir); up++)
        {
            foreach (var name in new[] { "xml_new", "xml" })
            {
                string d = Path.Combine(dir, name);
                try { if (Directory.Exists(d) && Directory.EnumerateFiles(d, "*.xml").Any()) return d; } catch (Exception) { }
            }
            dir = Path.GetDirectoryName(dir);
        }
        return null;
    }

    private static readonly Regex ArchiveRx = new Regex(@"<romlist[^>]*\barchive\s*=\s*""([^""]*)""", RegexOptions.Compiled);   // "archive = "x"" (띄어 쓴 판도, v2.5.50~)
    private static readonly Regex MidiOutRx = new Regex(@"<option\s+name=""midiout""", RegexOptions.Compiled);
    private static readonly Regex DriverRx = new Regex(@"<driver(?:\s+type=""([^""]*)"")?\s*>\s*([^<\s]+)\s*</driver>", RegexOptions.Compiled);

    /// <summary>목록 폴더의 색인: archive(소문자) → 흉내 낼 수 있는 항목 XML들 (파일 순서).</summary>
    public static Dictionary<string, List<string>> Index(string listDir)
    {
        lock (gate)
        {
            if (indexes.TryGetValue(listDir, out var have)) return have;
            var idx = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
            foreach (var f in Directory.GetFiles(listDir, "*.xml").OrderBy(x => x, StringComparer.OrdinalIgnoreCase))
            {
                string t;
                try { t = HootLists.ReadText(f); } catch (Exception) { continue; }
                foreach (var (at, len) in HootLists.GameBlocksAt(t))
                {
                    string g = t.Substring(at, len);
                    var dm = DriverRx.Match(g);
                    if (!dm.Success || !(Playable(dm.Groups[2].Value, dm.Groups[1].Value) || (MidiOutRx.IsMatch(g) && MidiPlayable(dm.Groups[2].Value)))) continue;
                    if (MidiOutRx.IsMatch(g) && !MidiPlayable(dm.Groups[2].Value)) continue;   // MIDI로 내는 판: DOS 기계 (MPU-401 · MPU-PC98)만
                    var am = ArchiveRx.Match(g);
                    if (!am.Success) continue;
                    string a = am.Groups[1].Value.Split(',')[0].Trim();   // "rona_msx,fmpac_msx" = 이 zip + 같이 쓰는 zip
                    if (a.Length == 0) continue;
                    if (!idx.TryGetValue(a, out var l)) idx[a] = l = new List<string>();
                    l.Add(g);
                }
            }
            indexes[listDir] = idx;
            return idx;
        }
    }

    /// <summary>
    /// 푼 zip 폴더에 그 zip의 기종 흉내 항목을 <see cref="Extension"/> 파일로 쓴다 (한 번만: 표시 파일).
    /// 목록을 못 찾으면 아무것도 안 하고 표시도 남기지 않는다 (다음에 다시 본다). 쓴 파일 수.
    /// </summary>
    public static int WriteEntries(string zipPath, string dir, string listDir = null)
    {
        if (File.Exists(Path.Combine(dir, Mark))) return 0;
        listDir = listDir ?? FindListDir(zipPath);
        if (listDir == null) return 0;
        var idx = Index(listDir);
        int n = 0;
        if (idx.TryGetValue(Path.GetFileNameWithoutExtension(zipPath).Trim(), out var games))
        {
            var used = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var g in games)
            {
                if (MissingRom(dir, g) != null) continue;   // 이 zip에 그 판의 곡 파일이 없음
                string name = EntryFileName(g, Path.GetFileNameWithoutExtension(zipPath));
                string file = name;
                for (int k = 2; !used.Add(file); k++) file = name + " (" + k + ")";
                File.WriteAllText(Path.Combine(dir, file + Extension), "<?xml version=\"1.0\" encoding=\"utf-8\"?>\r\n" + g + "\r\n", new UTF8Encoding(true));
                n++;
            }
        }
        File.WriteAllText(Path.Combine(dir, Mark), listDir);
        File.SetAttributes(Path.Combine(dir, Mark), FileAttributes.Hidden);
        return n;
    }

    /// <summary>
    /// 항목 하나(&lt;game&gt; XML)를 푼 zip 폴더에 <see cref="Extension"/> 파일로 (hoot 트리에서 고른 항목 재생). 같은 내용의 파일이 있으면 그것,
    /// 이름만 같고 내용이 다르면 " (2)" … 를 붙인다. 쓴 (또는 있던) 파일 경로.
    /// </summary>
    public static string WriteEntry(string dir, string gameXml, string fallbackName)
    {
        string text = "<?xml version=\"1.0\" encoding=\"utf-8\"?>\r\n" + gameXml.Trim() + "\r\n";
        string name = EntryFileName(gameXml, fallbackName);
        for (int k = 1; ; k++)
        {
            string path = Path.Combine(dir, (k == 1 ? name : name + " (" + k + ")") + Extension);
            if (!File.Exists(path)) { File.WriteAllText(path, text, new UTF8Encoding(true)); return path; }
            string have;
            try { have = File.ReadAllText(path); } catch (Exception) { continue; }
            if (Same(have, text)) return path;
        }
    }

    /// <summary>두 항목 XML이 같은가 (공백 · 줄바꿈 · 머리말 차이는 무시).</summary>
    private static bool Same(string a, string b)
    {
        string Norm(string s)
        {
            int g = s.IndexOf("<game>", StringComparison.Ordinal);
            return Regex.Replace(g >= 0 ? s.Substring(g) : s, @"\s+", "");
        }
        return Norm(a) == Norm(b);
    }

    /// <summary>zip을 푼 폴더에서 rom 이름의 파일 (대소문자 · '/' 무시, 하위 폴더 포함, 이름만 맞아도). 없으면 null.</summary>
    /// <summary>
    /// 항목의 파일 찾기: 푼 zip 폴더, 없으면 archive="a,b,…"의 뒤 zip들 (같은 폴더의 b.zip …, 예: msx fmbios = fmpac_msx.zip의 FMPAC.ROM).
    /// </summary>
    public static Func<string, byte[]> Files(Entry e, string dir)
    {
        var extra = (e?.Archive ?? "").Split(',').Skip(1).Select(x => x.Trim()).Where(x => x.Length > 0).ToList();
        string zip = extra.Count > 0 ? ZipFolder.SourceZip(dir) : null;
        string lib = zip != null ? Path.GetDirectoryName(zip) : null;
        return name =>
        {
            string f = FindFile(dir, name);
            if (f == null && lib != null)
                foreach (var a in extra)
                {
                    string other = Path.Combine(lib, a + ".zip");
                    if (!File.Exists(other)) continue;
                    try { f = FindFile(ZipFolder.Extract(other), name); } catch (Exception) { }
                    if (f != null) break;
                }
            return f != null ? File.ReadAllBytes(f) : null;
        };
    }

    public static string FindFile(string dir, string name)
    {
        string rel = name.Replace('/', Path.DirectorySeparatorChar).Replace('\\', Path.DirectorySeparatorChar).TrimStart(Path.DirectorySeparatorChar);
        string direct = Path.Combine(dir, rel);
        if (File.Exists(direct)) return direct;
        string leaf = Path.GetFileName(rel), byLeaf = null;
        foreach (var f in Directory.EnumerateFiles(dir, "*", SearchOption.AllDirectories))
        {
            if (string.Equals(Path.GetRelativePath(dir, f), rel, StringComparison.OrdinalIgnoreCase)) return f;
            if (byLeaf == null && string.Equals(Path.GetFileName(f), leaf, StringComparison.OrdinalIgnoreCase)) byLeaf = f;
        }
        return byLeaf ?? ByBoardLocation(dir, leaf) ?? ByPrefix(dir, leaf);
    }

    private static readonly Regex LocationRx = new Regex(@"^(?=.*\d)(?=.*[a-z])[0-9a-z]{2,3}$", RegexOptions.Compiled | RegexOptions.IgnoreCase);

    /// <summary>
    /// 이름이 다른 판의 zip (MAME 롬 이름이 바뀐 것: amidar.5c ↔ s1.5c, 11-7a.bin ↔ s1.7a): 기판 위치 코드 (숫자 + 글자 2~3자, 예 5c · 7a · 3f)가
    /// 같은 파일이 폴더에 꼭 하나 있으면 그것. 없거나 여럿이면 null.
    /// </summary>
    public static string ByBoardLocation(string dir, string leaf)
    {
        var codes = Locations(leaf);
        if (codes.Count == 0) return null;
        string hit = null;
        foreach (var f in Directory.EnumerateFiles(dir, "*", SearchOption.AllDirectories))
        {
            string n = Path.GetFileName(f);
            if (n.StartsWith(".", StringComparison.Ordinal) || n.EndsWith(Extension, StringComparison.OrdinalIgnoreCase)) continue;
            if (!Locations(n).Overlaps(codes)) continue;
            if (hit != null) return null;   // 여럿이면 고르지 않음
            hit = f;
        }
        return hit;
    }

    /// <summary>목록 이름이 실제 파일 이름에 군더더기가 붙은 것 (mpr-12715.b4b4 ↔ mpr-12715.b4): 목록 이름이 그 파일 이름으로 시작하는 파일이 꼭 하나면 그것.</summary>
    public static string ByPrefix(string dir, string leaf)
    {
        string hit = null;
        foreach (var f in Directory.EnumerateFiles(dir, "*", SearchOption.AllDirectories))
        {
            string n = Path.GetFileName(f);
            if (n.Length < 4 || n.StartsWith(".", StringComparison.Ordinal) || n.EndsWith(Extension, StringComparison.OrdinalIgnoreCase)) continue;
            if (!leaf.StartsWith(n, StringComparison.OrdinalIgnoreCase)) continue;
            if (hit != null) return null;
            hit = f;
        }
        return hit;
    }

    private static HashSet<string> Locations(string name)
    {
        var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var t in name.Split('.', '-', '_', ' '))
            if (LocationRx.IsMatch(t) && !string.Equals(t, "bin", StringComparison.OrdinalIgnoreCase)) set.Add(t);
        return set;
    }

    /// <summary>
    /// 파일을 바로 읽는 항목(kss · nsf · gbs: rom 파일 하나)인데 그 파일이 푼 zip에 없으면 그 이름 (같은 archive 이름을 다른 판과 나눠 쓰는 항목이 있다).
    /// 기계 흉내(pc98dos) · SPC(곡마다 파일)는 null.
    /// </summary>
    public static string MissingRom(string dir, string gameXml)
    {
        var dm = DriverRx.Match(gameXml);
        string driver = dm.Success ? dm.Groups[2].Value.ToLowerInvariant() : "";
        if (driver != "msx" && driver != "nes" && driver != "gb") return null;
        var rom = Regex.Match(gameXml, @"<rom\b[^>]*>\s*([^<]+?)\s*</rom>");
        if (!rom.Success) return "(rom 없음)";
        string name = System.Net.WebUtility.HtmlDecode(rom.Groups[1].Value);
        return FindFile(dir, name) == null ? name : null;
    }

    /// <summary>항목 이름 → 파일 이름 ("[PC-9801] " 떼고, 쓸 수 없는 글자 → _, 80자까지).</summary>
    private static string EntryFileName(string game, string fallback)
    {
        string name = Regex.Match(game, @"<name>(.*?)</name>", RegexOptions.Singleline).Groups[1].Value;
        name = Regex.Replace(System.Net.WebUtility.HtmlDecode(name), @"\s+", " ").Trim();
        name = Regex.Replace(name, @"^\[[^\]]*\]\s*", "");
        var bad = Path.GetInvalidFileNameChars();
        name = new string(name.Select(c => Array.IndexOf(bad, c) >= 0 ? '_' : c).ToArray()).Trim().TrimEnd('.');
        if (name.Length > 80) name = name.Substring(0, 80).Trim();
        return name.Length > 0 ? name : fallback;
    }

    // ------------------------------------------------------------ 항목 읽기

    /// <summary>항목 하나: 드라이버 · 형식 · 옵션 · rom 줄(종류 · offset · 글자) · 곡 목록(코드 · 제목).</summary>
    public sealed class Entry
    {
        public string Name = "", Driver = "", Type = "", Archive = "";
        public readonly Dictionary<string, string> Options = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        public readonly List<(string Type, long Offset, string Text)> Roms = new List<(string, long, string)>();
        public readonly List<(int Code, string Title)> Titles = new List<(int, string)>();

        public int Option(string name, int fallback)
        {
            return Options.TryGetValue(name, out var v) && TryNumber(v, out long n) ? (int)n : fallback;
        }
    }

    /// <summary>"0x1e" · "30" · "-1" → 수.</summary>
    public static bool TryNumber(string s, out long v)
    {
        s = (s ?? "").Trim();
        bool neg = s.StartsWith("-");
        if (neg) s = s.Substring(1);
        bool ok = s.StartsWith("0x", StringComparison.OrdinalIgnoreCase)
            ? long.TryParse(s.Substring(2), System.Globalization.NumberStyles.HexNumber, System.Globalization.CultureInfo.InvariantCulture, out v)
            : long.TryParse(s, System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out v);
        if (neg) v = -v;
        return ok;
    }

    /// <summary>&lt;game&gt; XML (또는 <see cref="Extension"/> 파일 내용) 읽기.</summary>
    public static Entry Parse(string xml)
    {
        var e = XElement.Parse(xml.Replace("&nbsp;", "&#160;"));
        if (e.Name != "game") e = e.Descendants("game").First();
        var r = new Entry { Name = Clean((string)e.Element("name")) };
        var d = e.Element("driver");
        if (d != null) { r.Driver = Clean(d.Value); r.Type = ((string)d.Attribute("type") ?? "").Trim(); }
        foreach (var o in e.Descendants("option"))
        {
            string n = (string)o.Attribute("name");
            if (n != null) r.Options[n] = (string)o.Attribute("value") ?? "";
        }
        var rl = e.Element("romlist");
        if (rl != null)
        {
            r.Archive = ((string)rl.Attribute("archive") ?? "").Trim();
            foreach (var rom in rl.Elements("rom"))
            {
                TryNumber((string)rom.Attribute("offset") ?? "-1", out long off);
                r.Roms.Add((((string)rom.Attribute("type") ?? "").Trim().ToLowerInvariant(), off, rom.Value.Trim()));
            }
        }
        var tl = e.Element("titlelist");
        if (tl != null)
        {
            foreach (var t in tl.Elements("title"))
                if (TryNumber((string)t.Attribute("code"), out long code)) r.Titles.Add(((int)code, Clean(t.Value)));
            // 제목 없이 range만 있는 항목 (예: "BGM %02x"): range가 곧 곡 목록 (보통은 효과음이라 뺀다)
            if (r.Titles.Count == 0)
                foreach (var rg in tl.Elements("range"))
                {
                    if (!TryNumber((string)rg.Attribute("min"), out long lo) || !TryNumber((string)rg.Attribute("max"), out long hi)) continue;
                    string fmt = Clean(rg.Value);
                    for (long c = lo; c <= hi && r.Titles.Count < 256; c++) r.Titles.Add(((int)c, RangeTitle(fmt, c)));
                }
        }
        // 제목도 range도 없으면 bgm 파일이 곧 곡 목록 (코드 = bgm 번호, 제목 = 파일 이름 — FM-7 Reviver · WiBARM 등)
        if (r.Titles.Count == 0)
            foreach (var (type, off, text) in r.Roms)
                if (type == "bgm" && off >= 0 && r.Titles.Count < 256) r.Titles.Add(((int)off, Path.GetFileNameWithoutExtension(text)));
        return r;
    }

    public static Entry Load(string path) { return Parse(File.ReadAllText(path)); }

    /// <summary>range 이름 무늬 ("BGM %02x" · "%d") → 그 코드의 제목.</summary>
    public static string RangeTitle(string fmt, long code)
    {
        return Regex.Replace(fmt, @"%0?(\d*)([xXdu])", m =>
        {
            int w = m.Groups[1].Value.Length > 0 ? int.Parse(m.Groups[1].Value) : 0;
            string s = m.Groups[2].Value == "x" ? code.ToString("x") : m.Groups[2].Value == "X" ? code.ToString("X") : code.ToString();
            return s.PadLeft(w, '0');
        });
    }

    private static string Clean(string s) { return Regex.Replace(s ?? "", @"\s+", " ").Trim(); }
}
