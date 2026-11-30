// X68000 PDX (MDX의 ADPCM 음색 묶음) 읽기: mdxplay pdxfile.c (Daisuke Nagano, GPL 2.0 — modizer libs/mdxplay)를 옮김.
namespace AdlibComposer.Formats;

/// <summary>
/// PDX → 음색마다 풀어 둔 표본 (원본 store_pdx_data · adpcm2pcm 그대로). 뱅크 = 96음 × 8바이트 머리 (주소 · 크기, 빅엔디언),
/// 머리 안 주소 하나라도 다음 머리 (현재 + 768) 이하이면 그 뱅크가 마지막. 크기 2MB 이상 = 16비트 PCM, 아니면 OKI ADPCM (아래 니블 먼저).
/// 표본 값 = 12비트 × 32. <see cref="Orig"/> = 같은 바이트를 16비트로 읽은 값 × 32 (속도 번호 5 이상이면 이것을 씀). 범위를 벗어나면 원본처럼 전부 비움.
/// </summary>
public sealed class MdxPdx
{
    public const int Tones = 96, Banks = 16;
    public readonly int[][] Data = new int[Tones * Banks][];
    public readonly int[][] Orig = new int[Tones * Banks][];

    public MdxPdx(byte[] buf)
    {
        if (buf == null) return;
        long n = buf.Length;
        long B(long i) { return i >= 0 && i < n ? buf[i] : 0; }
        long ptr = 0;
        int num = 0;
        while (true)
        {
            bool cont = true;
            long top = ptr + 768;
            for (int i = 0; i < Tones; i++, num++)
            {
                if (ptr + i * 8 > top) { cont = false; break; }
                long q = ptr + i * 8;
                long address = (B(q) << 24) + (B(q + 1) << 16) + (B(q + 2) << 8) + B(q + 3);
                long size = (B(q + 4) << 24) + (B(q + 5) << 16) + (B(q + 6) << 8) + B(q + 7);
                if (address != 0 && address <= ptr + 768) cont = false;
                if (size <= 0) continue;
                if (size / 2 > 0 && address + (size / 2 - 1) * 2 + 1 >= n) { Clear(); return; }   // 원본: 16비트 읽기가 끝을 넘으면 전부 비움 (큰 크기를 잡기 전에 봄)
                var orig = new int[size / 2];
                for (long j = 0; j < orig.Length; j++)
                {
                    int d = (buf[address + j * 2] << 8) + buf[address + j * 2 + 1];
                    if (d >= 0x8000) d -= 0x10000;
                    orig[j] = d * 32;
                }
                Orig[num] = orig;
                if (size >= 2 * 1024 * 1024) Data[num] = (int[])orig.Clone();
                else
                {
                    var data = new int[size * 2];
                    int slevel = 0, last = 0;
                    for (long j = 0; j < size; j++)
                    {
                        int b = (int)B(address + j);
                        data[j * 2] = Adpcm(ref slevel, ref last, b & 0x0f);
                        data[j * 2 + 1] = Adpcm(ref slevel, ref last, (b >> 4) & 0x0f);
                    }
                    Data[num] = data;
                }
            }
            ptr += 768;
            if (!cont || num >= Tones * Banks) break;
        }
    }

    private void Clear()
    {
        for (int i = 0; i < Data.Length; i++) { Data[i] = null; Orig[i] = null; }
    }

    private static readonly int[] ScaleLevel =
    {
        16, 17, 19, 21, 23, 25, 28, 31, 34, 37, 41, 45, 50, 55, 60, 66, 73, 80, 88, 97, 107, 118, 130, 143, 157, 173, 190, 209,
        230, 253, 279, 307, 337, 371, 408, 449, 494, 544, 598, 658, 724, 796, 876, 963, 1060, 1166, 1282, 1411, 1552,
    };
    private static readonly int[] LevelChange = { -1, -1, -1, -1, 2, 4, 6, 8 };

    private static int Adpcm(ref int slevel, ref int last, int adp)
    {
        int d0 = ((adp & 7) * 2 + 1) * ScaleLevel[slevel] >> 3;
        if (adp > 7) d0 = -d0;
        slevel += LevelChange[adp & 7];
        if (slevel < 0) slevel = 0;
        if (slevel > 48) slevel = 48;
        last += d0;
        if (last > 1023) last = 1023;
        if (last < -1024) last = -1024;
        return last * 32;
    }

    /// <summary>음색이 하나라도 있나.</summary>
    public bool Any { get { foreach (var d in Data) if (d != null) return true; return false; } }
}
