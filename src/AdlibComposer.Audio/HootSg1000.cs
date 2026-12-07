using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AdlibComposer.Formats;

namespace AdlibComposer.Audio;

/// <summary>
/// hoot 세가 SG-1000 · SC-3000 (driver sega, type sg1000): 카트리지 롬 하나 (.sg)를 <see cref="Sgc"/> 기계 (기종 3 = SG-1000)로 돌린다.
/// <para>hoot는 게임마다 롬 CRC32로 표를 갖고 있다 (hoot.exe .rdata, 한 줄 1Ch바이트: CRC · 01h 00h · 스택 F380h · 시작 코드 놓을 자리 · play 주소 ·
/// 바이트 4개 · init 주소 · 시작 코드 길이 · 시작 코드 포인터). 시작 코드는 대개 <c>ADD A,80h · LD (요청),A · RET</c> — 게임 소리 드라이버의 요청 바이트에 곡 번호를 넣는다.
/// 흉내: 롬의 그 자리에 시작 코드를 덮어쓰고, SP = F380h, A = 곡 번호로 init을 부른 뒤 화면마다 (NTSC 60Hz) play를 부른다 (SGC와 같은 틀).</para>
/// <para>아래 표는 hoot.exe 표에서 hoot_all의 sg1000 7항목에 해당하는 줄만 옮긴 것 (사실 정보).</para>
/// </summary>
public static class HootSg1000
{
    public const double DefaultSeconds = 120, DefaultFade = 4;

    public sealed class Game
    {
        public string Name;
        public int Load, Init, Play, Stack = 0xF380;
        public byte[] Code;
    }

    private static byte[] Hex(string s) => s.Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(x => Convert.ToByte(x, 16)).ToArray();

    /// <summary>롬 CRC32 → hoot 표 줄.</summary>
    public static readonly Dictionary<uint, Game> Games = new Dictionary<uint, Game>
    {
        [0x5EB48A20] = new Game { Name = "Congo Bongo", Load = 0x0010, Init = 0x0010, Play = 0x0464, Code = Hex("c6 80 32 e6 c1 c9") },
        [0x7F25DECA] = new Game { Name = "Star Jacker (Rev 1)", Load = 0x3FF0, Init = 0x3FF0, Play = 0x5AFA, Code = Hex("fe 0f d0 c6 80 32 66 c0 c9") },   // 0Fh 이상은 무시
        [0x5A917E06] = new Game { Name = "Shinnyushain Tooru Kun", Load = 0x0010, Init = 0x0010, Play = 0x18AA, Code = Hex("c6 80 32 00 c3 c9") },
        [0x3DB74761] = new Game { Name = "Pitfall II (Rev 1)", Load = 0x7FF0, Init = 0x7FF0, Play = 0x3657, Code = Hex("c6 80 32 80 c2 c9") },
        [0xD37BDA49] = new Game { Name = "Chack'n Pop", Load = 0x7FF0, Init = 0x7FF0, Play = 0x6DF9, Code = Hex("c6 80 32 00 c2 c9") },
        [0x4587DE6E] = new Game { Name = "H.E.R.O.", Load = 0x7FF0, Init = 0x7FF0, Play = 0x734A, Code = Hex("c6 80 32 00 c0 c9") },
        [0x26ECD094] = new Game { Name = "The Black Onyx", Load = 0x7FF0, Init = 0x7FF0, Play = 0x77A2, Code = Hex("c6 80 32 d0 c2 c9") },
    };

    public static bool Handles(string driver, string type)
        => string.Equals((driver ?? "").Trim(), "sega", StringComparison.OrdinalIgnoreCase) && string.Equals((type ?? "").Trim(), "sg1000", StringComparison.OrdinalIgnoreCase);

    /// <summary>항목의 code 롬과 hoot 표 줄 (표에 없는 롬이면 game = null).</summary>
    public static (byte[] rom, Game game, string missing) Find(HootArchive.Entry e, Func<string, byte[]> file)
    {
        foreach (var (type, _, text) in e.Roms)
        {
            if (type != "code") continue;
            var d = file(text);
            if (d == null) return (null, null, text);
            Games.TryGetValue(Crc32(d), out var g);
            return (d, g, null);
        }
        return (null, null, "(code)");
    }

    public static Sgc.Header Header(byte[] rom, Game g)
    {
        var data = new byte[Math.Max(rom.Length, g.Load + g.Code.Length)];
        Array.Copy(rom, data, rom.Length);
        Array.Copy(g.Code, 0, data, g.Load, g.Code.Length);
        return new Sgc.Header { System = 3, LoadAddr = 0, InitAddr = g.Init, PlayAddr = g.Play, StackAddr = g.Stack, Data = data, Title = g.Name };
    }

    public static VgmSong Render(HootArchive.Entry e, string dir, int code, double seconds = DefaultSeconds, double fade = DefaultFade)
    {
        var (rom, g, missing) = Find(e, name => { string f = HootArchive.FindFile(dir, name); return f != null ? File.ReadAllBytes(f) : null; });
        if (rom == null) throw new FileNotFoundException("hoot sg1000: 롬이 없습니다: " + missing);
        if (g == null) throw new InvalidDataException("hoot sg1000: hoot 표에 없는 롬입니다 (CRC32 " + Crc32(rom).ToString("X8") + ")");
        return Sgc.Render(Header(rom, g), code, seconds, fade);
    }

    private static uint[] table;

    public static uint Crc32(byte[] d)
    {
        if (table == null)
        {
            var t = new uint[256];
            for (uint i = 0; i < 256; i++) { uint c = i; for (int k = 0; k < 8; k++) c = (c & 1) != 0 ? 0xEDB88320u ^ (c >> 1) : c >> 1; t[i] = c; }
            table = t;
        }
        uint crc = 0xFFFFFFFF;
        foreach (var b in d) crc = table[(crc ^ b) & 0xFF] ^ (crc >> 8);
        return ~crc;
    }
}
