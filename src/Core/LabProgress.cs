namespace Sticky.Core;

/// <summary>Which steps of each lab have been looked at, which labs are finished, and how each quiz question went last time. Kept on this PC only. The normal app and the simulation share the file, so every change starts by reading it again.</summary>
public sealed class LabProgress(string? file)
{
    public const int Steps = 5; const int All = (1 << Steps) - 1;
    public sealed record Lab(string Key, int Seen, int Last, string Finished) { public bool Done => Finished != ""; public int Count => System.Numerics.BitOperations.PopCount((uint)Seen); public bool Saw(int step) => (Seen >> step & 1) == 1; }
    const string Hush = "!sound|off"; List<Lab> _items = []; // the most recent is last
    public Lab? this[string key] => _items.Find(i => i.Key == key);
    /// <summary>The unfinished lab that was open most recently.</summary>
    public Lab? Latest => _items.FindLast(i => !i.Done);
    public sealed record Reply(bool Right, DateTime When); Dictionary<string, Reply> _replies = []; public Reply? Answer(string id) => _replies.GetValueOrDefault(id);
    public void Record(string id, bool right) { Load(); _replies[id] = new(right, DateTime.UtcNow); Save(); }
    /// <summary>True once the voices in the animations have been turned off.</summary>
    public bool Quiet { get; private set; }
    public void SetQuiet(bool on) { Load(); Quiet = on; Save(); }
    public int DoneCount => _items.Count(i => i.Done); public bool Any => _items.Count > 0 || _replies.Count > 0;

    public void Load() { try { if (file != null && File.Exists(file)) { var l = File.ReadAllLines(file); _items = Parse(l); _replies = Replies(l); Quiet = l.Contains(Hush); } else if (file != null) { _items = []; _replies = []; } } catch (Exception x) when (x is IOException or UnauthorizedAccessException) { } }
    public static List<Lab> Parse(IEnumerable<string> lines)
    {
        var r = new List<Lab>();
        foreach (var line in lines)
        {
            var p = line.Trim().Split('|'); if (p[0] == "" || p[0][0] is '?' or '!') continue; Lab? i = null;
            if (p.Length == 1) i = new(p[0], All, Steps - 1, "before"); // version 0.8.0 only listed the finished ones
            else if (p.Length == 4 && int.TryParse(p[1], out int seen) && int.TryParse(p[2], out int last)) i = new(p[0], seen & All, Math.Clamp(last, 0, Steps - 1), p[3]);
            if (i != null) { r.RemoveAll(x => x.Key == i.Key); r.Add(i); }
        }
        return r;
    }
    // Quiz answers are in the same file, on lines that start with a question mark.
    static Dictionary<string, Reply> Replies(IEnumerable<string> lines) { var r = new Dictionary<string, Reply>(); foreach (var p in lines.Where(l => l.StartsWith('?')).Select(l => l[1..].Split('|'))) if (p.Length == 3 && DateTime.TryParse(p[2], System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.RoundtripKind, out var when)) r[p[0]] = new(p[1] == "1", when); return r; }
    public void See(string key, int step) => Change(key, i => i with { Seen = i.Seen | 1 << step, Last = step });
    public void Finish(string key) => Change(key, i => i with { Finished = DateTime.Now.ToString("yyyy-MM-dd") });
    void Change(string key, Func<Lab, Lab> how) { Load(); var i = how(this[key] ?? new(key, 0, 0, "")); _items.RemoveAll(x => x.Key == key); _items.Add(i); Save(); }
    public void Clear() { _items = []; _replies = []; Save(); }
    void Save() { try { if (file != null) { Directory.CreateDirectory(Path.GetDirectoryName(file)!); File.WriteAllLines(file, _items.Select(i => $"{i.Key}|{i.Seen}|{i.Last}|{i.Finished}").Concat(_replies.Select(r => $"?{r.Key}|{(r.Value.Right ? 1 : 0)}|{r.Value.When:O}")).Concat(Quiet ? [Hush] : [])); } } catch (Exception x) when (x is IOException or UnauthorizedAccessException) { } }
    /// <summary>Something to paste into an email to a teacher.</summary>
    public string Readable(IEnumerable<Lesson> labs) { var all = labs.ToList(); return $"Sticky McStickface labs: {all.Count(l => this[l.Key]?.Done == true)} of {all.Count} finished\n" + string.Join("\n", all.Select(l => $"{l.Number}. {l.Title}: " + (this[l.Key] is not { } i ? "not started" : i.Done ? "finished" + (i.Finished == "before" ? "" : " " + i.Finished) : $"{i.Count} of {Steps} steps"))) + (_replies.Count == 0 ? "" : $"\nQuiz: {_replies.Count(r => r.Value.Right)} of {_replies.Count} questions right last time"); }
}
