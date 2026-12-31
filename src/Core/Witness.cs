using System.Globalization;
using System.Text;
namespace Sticky.Core;

/// <summary>The fingerprints one stick has kept of one record.</summary>
public sealed record StickMemory(Place Place, string Book, List<(int Number, string Hash)> Kept);
/// <summary>How a record compares with what the sticks here remember.</summary>
public sealed record WitnessReport(List<string> Agree, List<string> Conflict, List<string> Ahead, List<string> Other) { public bool Bad => Conflict.Count + Ahead.Count > 0; }

/// <summary>
/// Lets the sticks vouch for a record. After each entry, every stick taking part keeps the entry's number and hash in StickyRecord, and nothing else.
/// Once the sticks are with different people, nobody can rewrite the record, or cut entries off its end, without their sticks disagreeing.
/// It is the useful part of a shared ledger without a network. It doesn't stop someone who has every stick, and these files aren't signed.
/// </summary>
public static class Witness
{
    public const string Folder = "StickyRecord"; const string Header = "STICKY-WITNESS-1"; const long MaxFile = 4 << 20;
    static string FileOf(Place p, string book) => Path.Combine(p.Root, Folder, book + ".txt");
    static bool IsHash(string s) => s.Length == 64 && s.All(c => c is >= '0' and <= '9' or >= 'a' and <= 'f');

    public static List<StickMemory> Read(IEnumerable<Place> places, List<string>? problems = null)
    {
        var found = new List<StickMemory>();
        foreach (var p in places)
        {
            var d = Path.Combine(p.Root, Folder); if (!Directory.Exists(d)) continue;
            foreach (var f in Directory.GetFiles(d, "*.txt"))
            {
                var book = Path.GetFileNameWithoutExtension(f); if (!IsHash(book)) continue;
                try { found.Add(new(p, book, Load(f))); } catch (Exception e) when (e is IOException or UnauthorizedAccessException or InvalidDataException) { problems?.Add($"{p.Name}: {e.Message}"); }
            }
        }
        return found;
    }
    static List<(int, string)> Load(string path)
    {
        if (new FileInfo(path).Length > MaxFile) throw new InvalidDataException("Its copy of the fingerprints is damaged.");
        var l = File.ReadAllText(path).Split('\n', StringSplitOptions.RemoveEmptyEntries); if (l.Length < 2 || l[0] != Header) throw new InvalidDataException("Its copy of the fingerprints is damaged.");
        return l.Skip(1).Select(x => x.Split(' ') is [var n, var h] && int.TryParse(n, NumberStyles.None, CultureInfo.InvariantCulture, out var i) && i > 0 && IsHash(h) ? (i, h) : throw new InvalidDataException("Its copy of the fingerprints is damaged.")).ToList();
    }

    public static WitnessReport Check(RecordRead r, IEnumerable<StickMemory> memories)
    {
        var w = new WitnessReport([], [], [], []); if (r.Hashes.Count == 0) return w;
        foreach (var s in memories.GroupBy(m => m.Place.Key))
        {
            var name = s.First().Place.Name; if (s.FirstOrDefault(m => m.Book == r.Hashes[0]) is not { } m) { w.Other.Add(name); continue; }
            if (m.Kept.Any(k => k.Number <= r.Hashes.Count && r.Hashes[k.Number - 1] != k.Hash)) w.Conflict.Add(name); else if (m.Kept.Any(k => k.Number > r.Hashes.Count)) w.Ahead.Add(name); else w.Agree.Add(name);
        }
        return w;
    }

    /// <summary>Has each stick keep the newest fingerprint. A stick that disagrees with the record is left exactly as it is. Returns the sticks that couldn't.</summary>
    public static List<string> Keep(RecordRead r, IEnumerable<Place> places)
    {
        var failed = new List<string>(); if (r.Trouble != null || r.Hashes.Count == 0) throw new InvalidOperationException("Only a record with nothing wrong can be vouched for.");
        foreach (var p in places)
            try
            {
                var f = FileOf(p, r.Hashes[0]); var had = File.Exists(f) ? Load(f) : []; if (had.Any(k => k.Item1 > r.Hashes.Count || r.Hashes[k.Item1 - 1] != k.Item2)) throw new InvalidDataException("It remembers something different.");
                if (had.Any(k => k.Item1 == r.Hashes.Count)) continue; Directory.CreateDirectory(Path.GetDirectoryName(f)!); var temp = f + ".tmp";
                using (var s = new FileStream(temp, FileMode.Create, FileAccess.Write)) { s.Write(Encoding.UTF8.GetBytes(Header + "\n" + string.Concat(had.Append((r.Hashes.Count, r.Fingerprint)).Select(k => $"{k.Item1} {k.Item2}\n")))); s.Flush(true); }
                File.Move(temp, f, true);
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException or InvalidDataException) { failed.Add($"{p.Name}: {e.Message}"); }
        return failed;
    }
}
