using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
namespace Sticky.Core;

public sealed record FileHash(string Name, long Size, string Sha256);

/// <summary>One line in a record. Number and When are set when it is added.</summary>
public sealed record RecordEntry
{
    public int Number { get; init; } public DateTime When { get; init; } public string Action { get; init; } = ""; public string By { get; init; } = ""; public string With { get; init; } = ""; public string Note { get; init; } = "";
    public string Vault { get; init; } = ""; public string VaultId { get; init; } = ""; public int Needed { get; init; } public int Sticks { get; init; }
    /// <summary>One hash that stands for every file: the SHA-256 of the list that SumsText returns.</summary>
    public string Contents { get; init; } = ""; public string Result { get; init; } = ""; public List<FileHash>? Files { get; init; } public string App { get; init; } = "";
}

/// <summary>What a record file holds. Trouble says what is wrong from the first bad line on; entries before it are still good.</summary>
public sealed record RecordRead(List<RecordEntry> Entries, List<string> Hashes, string? Trouble) { public string Fingerprint => Hashes.Count == 0 ? "" : Hashes[^1]; }

/// <summary>
/// A tamper-evident record of what happened to a vault, format 1. A UTF-8 text file with one line per entry:
///   STICKY-RECORD-1
///   (64 hex digits) (space) (JSON)
/// Each hash is the SHA-256 of the previous line's hash, a line feed, and this line's JSON exactly as written. The first uses 64 zeros.
/// Changing, removing or reordering a line breaks every hash after it. Someone could still rewrite the whole file, or cut lines off its end,
/// so the last hash (the fingerprint) has to be kept somewhere that person can't change. Nothing here proves who typed an entry, or that the PC's clock was right.
/// </summary>
public static class RecordBook
{
    public const string Extension = ".stickyrecord", Header = "STICKY-RECORD-1"; public const int MaxText = 2000; const long MaxFile = 64 << 20;
    static readonly string Zeros = new('0', 64); static readonly UTF8Encoding Strict = new(false, true);
    static string Hash(string previous, string json) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(previous + "\n" + json)));

    public static RecordRead Read(string path)
    {
        if (new FileInfo(path) is { Exists: true, Length: > MaxFile }) throw new InvalidDataException("That file is too large to be a record.");
        string all; try { all = Strict.GetString(File.ReadAllBytes(path)); } catch (DecoderFallbackException) { throw new InvalidDataException("That isn't a Sticky McStickface record, or it has been damaged."); }
        return Parse(all);
    }
    public static RecordRead Parse(string all)
    {
        var lines = all.Split('\n'); if (lines[0] != Header) throw new InvalidDataException("That isn't a Sticky McStickface record, or it has been damaged.");
        var r = new RecordRead([], [], null); var last = Zeros;
        for (int i = 1; i < lines.Length; i++)
        {
            var l = lines[i]; bool end = i == lines.Length - 1; if (end && l == "") return r;
            RecordEntry? e = null; if (l.Length > 65 && l[64] == ' ' && l[..64] == Hash(last, l[65..])) try { e = JsonSerializer.Deserialize<RecordEntry>(l[65..]); } catch (JsonException) { }
            if (end || e == null || e.Number != i) return r with { Trouble = $"Entry {i} has been changed, moved or damaged. {(i == 1 ? "Nothing in this record can be relied on." : i == 2 ? "Entry 1 is as it was written, but nothing after it can be relied on." : $"Entries 1 to {i - 1} are as they were written, but nothing after them can be relied on.")}" };
            r.Entries.Add(e); r.Hashes.Add(last = l[..64]);
        }
        return r with { Trouble = "This record has been cut short." };
    }

    /// <summary>Adds an entry and returns the record as it now stands. The file is replaced in one step, so it is never left half written.</summary>
    public static RecordRead Add(string path, RecordEntry e, string? expected = null)
    {
        bool there = File.Exists(path); var text = there ? Strict.GetString(File.ReadAllBytes(path)) : Header + "\n"; var was = Parse(text);
        if (was.Trouble != null) throw new InvalidDataException(was.Trouble + " Nothing was added.");
        if (expected != null && was.Fingerprint != expected) throw new IOException("The record has changed since you opened it, so nothing was added. Open it again.");
        e = e with { Number = was.Entries.Count + 1, When = DateTime.UtcNow, By = Tidy(e.By), With = Tidy(e.With), Note = Tidy(e.Note) };
        var json = JsonSerializer.Serialize(e, new JsonSerializerOptions { DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault }); text += Hash(was.Hashes.LastOrDefault() ?? Zeros, json) + " " + json + "\n";
        var temp = path + ".tmp"; using (var f = new FileStream(temp, FileMode.Create, FileAccess.Write)) { f.Write(Encoding.UTF8.GetBytes(text)); f.Flush(true); }
        var now = Read(temp); if (now.Trouble != null || now.Entries.Count != e.Number) { File.Delete(temp); throw new IOException("The record couldn't be written correctly, so it was left as it was."); }
        File.Move(temp, path, there); return now;
    }
    static string Tidy(string s) => s.Trim() is var t && t.Length > MaxText ? t[..MaxText] : t;

    /// <summary>The list in the form sha256sum uses, sorted so the same files always give the same text.</summary>
    public static string SumsText(IEnumerable<FileHash> files) => string.Concat(files.OrderBy(f => f.Name, StringComparer.Ordinal).Select(f => $"{f.Sha256}  {f.Name}\n"));
    public static string ContentsOf(IEnumerable<FileHash> files) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(SumsText(files))));
    public static RecordEntry? LastDeposit(RecordRead r) => r.Entries.LastOrDefault(e => e.Files != null);

    /// <summary>What differs between the files recorded and the files there now, in words. Empty when they match.</summary>
    public static List<string> Compare(IEnumerable<FileHash> recorded, IEnumerable<FileHash> now)
    {
        var a = recorded.ToDictionary(f => f.Name, StringComparer.Ordinal); var b = now.ToDictionary(f => f.Name, StringComparer.Ordinal);
        return a.Values.Where(f => !b.ContainsKey(f.Name)).Select(f => "Missing: " + f.Name).Concat(a.Values.Where(f => b.TryGetValue(f.Name, out var x) && x.Sha256 != f.Sha256).Select(f => "Changed: " + f.Name)).Concat(b.Values.Where(f => !a.ContainsKey(f.Name)).Select(f => "Added: " + f.Name)).ToList();
    }

    /// <summary>Finds which entry a fingerprint kept elsewhere belongs to. 0 means it isn't in this record.</summary>
    public static int Find(RecordRead r, string typed) { var t = new string(typed.Where(Uri.IsHexDigit).ToArray()).ToLowerInvariant(); return t.Length == 64 ? r.Hashes.IndexOf(t) + 1 : 0; }
    public static string Spaced(string hash) => string.Join(" ", hash.Chunk(8).Select(c => new string(c)));

    /// <summary>A plain copy to read, print or give to someone without the app.</summary>
    public static string Readable(RecordRead r, string name)
    {
        var s = new StringBuilder($"{name}\n\nFingerprint after entry {r.Entries.Count}:\n{Spaced(r.Fingerprint)}\n\nKeep this fingerprint somewhere the person holding the record can't change it.\nNames and times are as typed and as shown by the PC. They are not proof on their own.\n");
        if (r.Trouble != null) s.Append($"\nWARNING: {r.Trouble}\n");
        for (int i = 0; i < r.Entries.Count; i++)
        {
            var e = r.Entries[i]; s.Append($"\n{e.Number}. {e.Action}, {e.When:yyyy-MM-dd HH:mm:ss} UTC\n   By: {e.By}\n"); if (e.With != "") s.Append($"   With: {e.With}\n"); if (e.Vault != "") s.Append($"   Vault: {e.Vault}, any {e.Needed} of {e.Sticks} sticks\n");
            if (e.Result != "") s.Append($"   Result: {e.Result}\n"); if (e.Note != "") s.Append($"   Note: {e.Note.Replace("\r", "").Replace("\n", "\n         ")}\n"); if (e.Contents != "") s.Append($"   Contents: {e.Contents}\n"); s.Append($"   Entry hash: {r.Hashes[i]}\n");
        }
        if (LastDeposit(r) is { } d) s.Append($"\nFiles in entry {d.Number}, as SHA-256 and name:\n\n{SumsText(d.Files!)}"); return s.ToString();
    }
}
