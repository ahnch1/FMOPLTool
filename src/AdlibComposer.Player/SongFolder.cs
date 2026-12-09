using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AdlibComposer.Audio;
using AdlibComposer.Formats;

namespace AdlibComposer.Player;

/// <summary>목록 한 줄의 종류. Note = 누를 수 없는 알림 줄 (hoot 효과음 범위 등).</summary>
public enum EntryKind { Up, Folder, Zip, Song, Multi, Track, Note }

/// <summary>목록 줄 색: 보통, 곡 파일 없음 (빨강), 아직 재생하지 못함 (회색).</summary>
public enum EntryShade { Normal, Missing, Unsupported }

/// <summary>폴더 목록 한 줄.</summary>
public sealed class FolderEntry
{
    public EntryKind Kind { get; set; }
    /// <summary>폴더 · zip · 곡 파일 경로, 파일 안 곡이면 "파일::번호".</summary>
    public string Path { get; set; }
    public string Name { get; set; }
    /// <summary>오른쪽에 작게 (확장자 · 곡 제목).</summary>
    public string Detail { get; set; } = "";
    /// <summary>hoot 목록 줄이면 <see cref="HootNode"/> (묶음 · 게임) 또는 <see cref="HootSongRef"/> (곡).</summary>
    public object Tag { get; set; }
    public EntryShade Shade { get; set; }
    public bool IsPlayable { get { return Kind == EntryKind.Song || Kind == EntryKind.Track; } }
    public override string ToString() { return Kind + " " + Name; }
}

/// <summary>
/// 화면 없는 폴더 목록 (Jukebox 파일 목록과 같은 기준): 하위 폴더 · zip · 재생할 수 있는 곡 파일.
/// zip은 언제나 캐시 폴더에 풀어서 폴더처럼 연다 (<see cref="ZipFolder.Extract"/>: hoot 아카이브면 .hoot 항목도 만든다).
/// 곡이 여럿 든 파일(KSS · NSF · HES · GBS · hoot …)은 <see cref="EntryKind.Multi"/>로 두고, 열면 <see cref="Tracks"/>로 곡마다 줄.
/// </summary>
public static class SongFolder
{
    /// <summary>Jukebox가 재생하는 확장자 (Windows Jukebox와 같다, <see cref="FileCapabilities.PlayableExtensions"/>).</summary>
    public static readonly string[] SongExtensions = FileCapabilities.PlayableExtensions;

    public static bool IsSong(string path)
    {
        string ext = System.IO.Path.GetExtension(ChipSongs.FilePart(path) ?? "") ?? "";
        return SongExtensions.Any(e => string.Equals(e, ext, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>
    /// 폴더 안 목록: [..] · 폴더 · zip · 곡 (이름 순, 대소문자 무시). 숨은 폴더(점으로 시작)는 뺀다.
    /// </summary>
    /// <param name="showUp">맨 위에 위 폴더 줄을 넣는가 (뿌리 폴더면 false).</param>
    public static List<FolderEntry> List(string dir, bool showUp)
    {
        var l = new List<FolderEntry>();
        if (showUp)
        {
            string parent = System.IO.Path.GetDirectoryName(dir.TrimEnd('/', '\\'));
            if (parent != null) l.Add(new FolderEntry { Kind = EntryKind.Up, Path = parent, Name = ".." });
        }
        var cmp = StringComparer.OrdinalIgnoreCase;
        foreach (var d in Directory.GetDirectories(dir).OrderBy(x => System.IO.Path.GetFileName(x), cmp))
        {
            string name = System.IO.Path.GetFileName(d);
            if (name.StartsWith(".")) continue;
            l.Add(new FolderEntry { Kind = EntryKind.Folder, Path = d, Name = name });
        }
        var files = Directory.GetFiles(dir).OrderBy(x => System.IO.Path.GetFileName(x), cmp).ToList();
        foreach (var z in files.Where(ZipFolder.IsArchive))
            l.Add(new FolderEntry { Kind = EntryKind.Zip, Path = z, Name = System.IO.Path.GetFileName(z), Detail = ZipFolder.IsZip(z) ? "ZIP" : "LZH" });
        foreach (var f in files)
        {
            if (!IsSong(f)) continue;
            bool multi;
            try { multi = ChipSongs.HasTracks(f); } catch (Exception) { multi = false; }
            l.Add(new FolderEntry
            {
                Kind = multi ? EntryKind.Multi : EntryKind.Song,
                Path = f,
                Name = System.IO.Path.GetFileName(f),
                Detail = System.IO.Path.GetExtension(f).TrimStart('.').ToUpperInvariant(),
            });
        }
        return l;
    }

    /// <summary>곡이 여럿 든 파일의 곡마다 한 줄 ("파일::번호").</summary>
    public static List<FolderEntry> Tracks(string file)
    {
        var l = new List<FolderEntry>();
        var tracks = ChipSongs.Tracks(file);
        for (int i = 0; i < tracks.Count; i++)
        {
            var (path, title) = tracks[i];
            // 제목이 "이름 #n"뿐이면 (m3u 없음) 번호만
            bool plain = System.Text.RegularExpressions.Regex.IsMatch(title ?? "", @" #\d+$");
            l.Add(new FolderEntry { Kind = EntryKind.Track, Path = path, Name = (i + 1).ToString("00") + (plain || string.IsNullOrEmpty(title) ? "" : "  " + title), Detail = "" });
        }
        return l;
    }

    /// <summary>
    /// 파일 이름 검색: <paramref name="dir"/>와 그 아래 모든 폴더(숨은 폴더 · 읽을 수 없는 폴더는 뺌)에서
    /// 이름에 검색어 낱말이 모두 든 폴더 · zip · 곡 (대소문자 무시, 낱말은 빈칸으로 나눔).
    /// zip 안은 <paramref name="intoArchives"/>일 때만 (zip을 열고 찾을 때): 안의 zip · lzh도 캐시 폴더에 풀어
    /// <see cref="MaxNestedArchives"/>겹까지 함께 찾는다 (Windows 파일 목록 v3.0.14와 같음, 못 푸는 것은 건너뜀).
    /// 줄 이름 = <paramref name="dir"/>에서의 상대 경로 (폴더 구분 '/', zip 안 zip이면 그 zip 이름부터 이음),
    /// 차례 = 얕은 폴더부터 (폴더 안은 <see cref="List"/>와 같은 차례, zip 안 zip은 그 깊이의 폴더를 다 본 뒤).
    /// </summary>
    /// <param name="max">이만큼 찾으면 멈춘다 (<paramref name="truncated"/> = true).</param>
    /// <param name="cancelled">폴더마다 확인 — true면 그때까지 찾은 것.</param>
    public static List<FolderEntry> Search(string dir, string query, int max, Func<bool> cancelled, out bool truncated, bool intoArchives = false)
    {
        truncated = false;
        var l = new List<FolderEntry>();
        var words = (query ?? "").Split((char[])null, StringSplitOptions.RemoveEmptyEntries);
        if (words.Length == 0 || !Directory.Exists(dir)) return l;
        bool Match(string name) { return words.All(w => name.IndexOf(w, StringComparison.OrdinalIgnoreCase) >= 0); }
        string root = dir.TrimEnd('/', '\\');

        var cmp = StringComparer.OrdinalIgnoreCase;
        // (폴더, 그 폴더의 보이는 상대 경로, zip 안 zip 깊이)
        var queue = new Queue<(string Dir, string Shown, int Depth)>();
        queue.Enqueue((root, "", 0));
        var archives = new List<(string Dir, string Shown, int Depth)>();
        while (queue.Count > 0 || archives.Count > 0)
        {
            if (cancelled != null && cancelled()) return l;
            if (queue.Count == 0)
            {
                // 폴더를 다 본 뒤 zip 안 zip으로: 차례가 오면 캐시 폴더에 풀고 그 폴더를 찾는다
                var zip = archives[0];
                archives.RemoveAt(0);
                try { queue.Enqueue((ZipFolder.Extract(zip.Dir), zip.Shown, zip.Depth)); } catch (Exception) { }
                continue;
            }
            var (cur, curShown, depth) = queue.Dequeue();
            string Rel(string p) { string n = System.IO.Path.GetFileName(p); return curShown.Length == 0 ? n : curShown + "/" + n; }
            string[] dirs, files;
            try
            {
                dirs = Directory.GetDirectories(cur);
                files = Directory.GetFiles(cur);
            }
            catch (Exception) { continue; }   // 권한 없음 (Android/data 등) · 그사이 지워짐
            Array.Sort(dirs, (a, b) => cmp.Compare(System.IO.Path.GetFileName(a), System.IO.Path.GetFileName(b)));
            Array.Sort(files, (a, b) => cmp.Compare(System.IO.Path.GetFileName(a), System.IO.Path.GetFileName(b)));

            var found = new List<FolderEntry>();
            foreach (var d in dirs)
            {
                string name = System.IO.Path.GetFileName(d);
                if (name.StartsWith(".")) continue;
                queue.Enqueue((d, Rel(d), depth));
                if (Match(name)) found.Add(new FolderEntry { Kind = EntryKind.Folder, Path = d, Name = Rel(d) });
            }
            foreach (var z in files)
            {
                if (!ZipFolder.IsArchive(z)) continue;
                if (Match(System.IO.Path.GetFileName(z)))
                    found.Add(new FolderEntry { Kind = EntryKind.Zip, Path = z, Name = Rel(z), Detail = ZipFolder.IsZip(z) ? "ZIP" : "LZH" });
                if (intoArchives && depth < MaxNestedArchives) archives.Add((z, Rel(z), depth + 1));   // 푸는 것은 차례가 올 때
            }
            foreach (var f in files)
            {
                if (!IsSong(f) || !Match(System.IO.Path.GetFileName(f))) continue;
                bool multi;
                try { multi = ChipSongs.HasTracks(f); } catch (Exception) { multi = false; }
                found.Add(new FolderEntry
                {
                    Kind = multi ? EntryKind.Multi : EntryKind.Song,
                    Path = f,
                    Name = Rel(f),
                    Detail = System.IO.Path.GetExtension(f).TrimStart('.').ToUpperInvariant(),
                });
            }
            foreach (var e in found)
            {
                if (l.Count >= max) { truncated = true; return l; }
                l.Add(e);
            }
        }
        return l;
    }

    /// <summary>zip 안 zip을 풀어 찾는 깊이 (열린 zip에서 몇 겹까지).</summary>
    public const int MaxNestedArchives = 4;

    /// <summary>목록 안에서만 거르기 (곡 여럿 든 파일의 곡 목록 등): 이름에 검색어 낱말이 모두 든 줄.</summary>
    public static List<FolderEntry> Filter(IEnumerable<FolderEntry> entries, string query)
    {
        var words = (query ?? "").Split((char[])null, StringSplitOptions.RemoveEmptyEntries);
        return entries.Where(e => e.Kind != EntryKind.Up && words.All(w => (e.Name ?? "").IndexOf(w, StringComparison.OrdinalIgnoreCase) >= 0)).ToList();
    }

    /// <summary>zip을 (아직이면) 캐시 폴더에 풀고 그 폴더. 실패하면 예외.</summary>
    public static string OpenZip(string zipPath) { return ZipFolder.Extract(zipPath); }

    /// <summary>목록에서 재생할 수 있는 줄의 경로 (순서대로) = 재생 목록.</summary>
    public static List<string> Playlist(IEnumerable<FolderEntry> entries)
    {
        return entries.Where(e => e.IsPlayable).Select(e => e.Path).ToList();
    }
}
