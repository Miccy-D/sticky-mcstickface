namespace Sticky.Core;

/// <summary>One line in a vault being edited. From is its name in the vault now, or null for something new. Old is the file it replaces.</summary>
public sealed record Entry(SourceItem Item, string Name, string? From, bool Removed = false, Entry? Old = null)
{
    public bool IsFolder => Item.IsFolder; public bool Moved => From != null && !Removed && Name != From;
    public string Leaf => Name[(Name.LastIndexOf('/') + 1)..]; public string Parent => Name.LastIndexOf('/') is var i && i < 0 ? "" : Name[..i];
}

/// <summary>Changes to a vault, held in memory until they are saved. Every change can be undone.</summary>
public sealed class VaultEdit
{
    List<Entry> _now; readonly Stack<List<Entry>> _past = new(); readonly List<SourceItem> _first; readonly string _label;
    public VaultEdit(string label, IEnumerable<SourceItem> inside) { _label = Label = label; _first = inside.ToList(); _now = _first.Select(i => new Entry(i, i.Name, i.Name)).ToList(); Sort(); }

    public string Label { get; set; }
    public IReadOnlyList<Entry> Entries => _now;
    public List<Entry> Final => _now.Where(e => !e.Removed).ToList();
    public bool CanUndo => _past.Count > 0;
    public void Undo() { if (_past.TryPop(out var p)) _now = p; }

    public int Added => _now.Count(e => e.From == null && e.Old == null && !e.IsFolder); public int Replaced => _now.Count(e => e.Old != null); public int Moved => _now.Count(e => e.Moved && !e.IsFolder);
    public int Removed => _now.Count(e => e.Removed && !e.IsFolder); public int Same => _now.Count(e => e.From == e.Name && !e.Removed && !e.IsFolder); public bool Renamed => Label.Trim() != _label;
    public bool Dirty => Renamed || _now.Count != _first.Count || _now.Any(e => e.Removed || e.From != e.Name);
    public string Summary
    {
        get
        {
            var t = new[] { (Added, "added"), (Replaced, "replaced"), (Removed, "removed"), (Moved, "moved") }.Where(x => x.Item1 > 0).Select(x => $"{x.Item1} {x.Item2}").ToList();
            if (t.Count == 0 && _now.Any(e => e.IsFolder && (e.Removed || e.From != e.Name))) t.Add("folders changed");
            if (Renamed) t.Add("new name"); if (t.Count == 0) return "No changes yet."; t.Add($"{Same} unchanged"); return char.ToUpper(t[0][0]) + string.Join(", ", t)[1..] + ".";
        }
    }
    public long Length => Archive.Length(Final.Select(e => e.Item with { Name = e.Name }));

    static bool Same_(string a, string b) => a.Equals(b, StringComparison.OrdinalIgnoreCase);
    static bool Under(string name, string folder) => name.StartsWith(folder + "/", StringComparison.OrdinalIgnoreCase);
    static string Join(string folder, string leaf) => folder == "" ? leaf : folder + "/" + leaf;
    Entry? Live(string name) => _now.FirstOrDefault(e => !e.Removed && Same_(e.Name, name));
    string Free(string name)
    {
        int s = name.LastIndexOf('/') + 1; var leaf = name[s..]; var ext = Path.GetExtension(leaf); if (ext == leaf) ext = ""; var stem = leaf[..^ext.Length];
        for (int i = 2; Live(name) != null; i++) name = name[..s] + $"{stem} ({i}){ext}"; return name;
    }
    /// <summary>Folders come before what is in them, whatever other characters their names contain.</summary>
    static int Compare(Entry a, Entry b)
    {
        string[] x = a.Name.Split('/'), y = b.Name.Split('/');
        for (int i = 0; i < Math.Min(x.Length, y.Length); i++) { int c = StringComparer.OrdinalIgnoreCase.Compare(x[i], y[i]); if (c == 0) c = StringComparer.Ordinal.Compare(x[i], y[i]); if (c != 0) return c; }
        return x.Length != y.Length ? x.Length.CompareTo(y.Length) : b.Removed.CompareTo(a.Removed);
    }
    void Sort() => _now = _now.OrderBy(e => e, Comparer<Entry>.Create(Compare)).ToList();
    void Change(Action a) { var before = _now; _now = _now.ToList(); try { a(); } catch { _now = before; throw; } if (_now.SequenceEqual(before)) { _now = before; return; } Sort(); _past.Push(before); }

    /// <summary>Files already in the vault that adding these would replace.</summary>
    public List<string> Clashes(IReadOnlyList<SourceItem> items, string folder) { folder = Nearest(folder); return items.Where(i => !i.IsFolder).Select(i => Join(folder, i.Name)).Where(n => Live(n) is { IsFolder: false }).ToList(); }

    /// <summary>The folder itself, or the closest one above it that isn't being removed.</summary>
    string Nearest(string folder) { while (folder != "" && Live(folder) is not { IsFolder: true }) folder = folder.LastIndexOf('/') is var i && i < 0 ? "" : folder[..i]; return folder; }

    public void Add(IReadOnlyList<SourceItem> items, string folder, bool replace) => Change(() =>
    {
        var where = new Dictionary<string, string> { [""] = Nearest(folder) };
        foreach (var i in items)
        {
            int s = i.Name.LastIndexOf('/'); var to = Join(where[s < 0 ? "" : i.Name[..s]], i.Name[(s + 1)..]); var there = Live(to); Entry? old = null;
            if (i.IsFolder) { if (there is { IsFolder: true }) { where[i.Name] = there.Name; continue; } where[i.Name] = to = Free(to); }
            else if (there is { IsFolder: false } && replace) { _now.Remove(there); old = there.From != null ? there : there.Old; }
            else to = Free(to);
            _now.Add(new(i, to, null, false, old));
        }
    });

    public void Remove(IEnumerable<Entry> which) => Change(() =>
    {
        foreach (var w in which.ToList())
            foreach (var e in _now.Where(e => ReferenceEquals(e, w) || w.IsFolder && Under(e.Name, w.Name)).Where(e => !e.Removed).ToList())
            { int i = _now.IndexOf(e); if (e.From != null) _now[i] = e with { Removed = true }; else if (e.Old != null) _now[i] = e.Old with { Removed = true }; else _now.RemoveAt(i); }
    });

    public void PutBack(Entry w) => Change(() =>
    {
        // Folders above it come back too, or it would have nowhere to go.
        foreach (var e in _now.Where(e => e.Removed && (ReferenceEquals(e, w) || w.IsFolder && Under(e.Name, w.Name) || e.IsFolder && Under(w.Name, e.Name))).OrderBy(e => e.Name.Length).ToList())
        {
            if (e.IsFolder && Live(e.Name) is { IsFolder: true } dup && dup.From == null) _now.Remove(dup);
            _now[_now.IndexOf(e)] = e with { Removed = false, Name = Free(e.Name) };
        }
    });

    public bool CanMove(IEnumerable<Entry> which, string folder) => (folder == "" || Live(folder) is { IsFolder: true }) && which.Any(e => !e.Removed) && which.All(e => !e.IsFolder || !Same_(e.Name, folder) && !Under(folder, e.Name)) && which.Any(e => !Same_(e.Parent, folder));
    public void Move(IEnumerable<Entry> which, string folder) => Change(() =>
    {
        var all = which.Where(e => !e.Removed).ToList(); if (!CanMove(all, folder)) return;
        foreach (var w in all.Where(w => !Same_(w.Parent, folder) && !all.Any(o => o.IsFolder && Under(w.Name, o.Name)))) // things inside a moved folder go with it
        {
            var to = Free(Join(folder, w.Leaf)); foreach (var e in _now.Where(e => ReferenceEquals(e, w) || w.IsFolder && Under(e.Name, w.Name)).ToList()) _now[_now.IndexOf(e)] = e with { Name = to + e.Name[w.Name.Length..] };
        }
    });
}
