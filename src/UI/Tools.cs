using System.Collections.ObjectModel;
using Avalonia.Media;
using Avalonia.Threading;
using Sticky.Core;
namespace Sticky.UI;

/// <summary>One line in the list of what's inside a vault.</summary>
public sealed class InsideRow(Entry e, bool editing) : Notifier
{
    bool _aimed; SourceItem I => e.Item;
    public Entry Entry => e; public SourceItem Item => I; public bool Editing => editing;
    public bool Aimed { get => _aimed; set { _aimed = value; Raise(nameof(Back)); } } public IBrush Back => _aimed ? Brush.Parse("#4A3D1E") : Brushes.Transparent;
    bool Openable => !editing && !I.IsFolder; bool Runs => OpenedFiles.WouldRun(I.Name);
    public string Tip => editing ? Show(e.Name) + (e.Moved ? "\nWas " + Show(e.From!) : "") : I.IsFolder ? Show(I.Name) : Runs ? "Programs and scripts can't be opened from here" : "Click to open " + Name;
    public Avalonia.Input.Cursor? Pointer => Openable ? new(Avalonia.Input.StandardCursorType.Hand) : null;
    public IBrush Colour => Brush.Parse(e.Removed ? "#8A94A2" : editing || I.IsFolder ? "#E8EBEF" : Runs ? "#9BA5B3" : "#F6CF85");
    public TextDecorationCollection? Strike => e.Removed ? TextDecorations.Strikethrough : null;
    public string Mark => !editing ? "" : e.Removed ? "Will be removed" : e.Old != null ? "Replaces old one" : e.From == null ? "New" : e.Moved ? "Moved" : ""; public bool HasMark => Mark != "";
    public IBrush MarkTint => Brush.Parse(e.Removed ? "#FF9C9C" : e.From == null && e.Old == null ? "#4CCB8F" : "#F2B84B");
    public string Button => e.Removed ? "Put back" : "Remove"; public string ButtonTip => $"{Button} {Name}";
    readonly int _depth = e.Name.Count(c => c == '/');
    public static string Show(string n) => new(n.Select(c => char.IsControl(c) || c is '\u202E' or '\u202D' ? '?' : c).ToArray());
    public string Name => Show(e.Leaf + (I.IsFolder ? "/" : ""));
    public string Size => I.IsFolder ? "" : I.Size == 0 ? "Empty" : VaultCard.Size(I.Size); public string When => editing ? "" : I.Modified.ToLocalTime().ToString("d MMM yyyy");
    public Avalonia.Thickness Indent => new(Math.Min(_depth, 12) * 20, 0, 12, 0); public FontWeight Weight => I.IsFolder ? FontWeight.SemiBold : FontWeight.Normal;
}

public sealed record Dot(IBrush Fill, string Tip);

public sealed class VaultCard(VaultInfo v, Func<string, string> name, Func<int, string?>? missing = null, bool twin = false, bool away = false)
{
    static readonly IBrush On = Brush.Parse("#4CCB8F"), Off = Brush.Parse("#333C48");
    public VaultInfo V => v;
    public string Label => v.Label;
    public string Count => v.CanOpen ? "Ready to open" : $"{v.K - v.Present} more needed";
    public IBrush Tint => v.CanOpen ? On : Brush.Parse("#F2B84B"); public IBrush PillBack => Brush.Parse(v.CanOpen ? "#17332A" : "#352A15");
    public string About => $"Any {v.K} of {v.N} pieces open it. {v.Present} {(v.IsHunt ? "found" : "here")}." + (v.IsHunt ? "" : $" {Size(v.Length)}, saved {v.Created.ToLocalTime():d MMM yyyy}{(twin ? $" at {v.Created.ToLocalTime():HH:mm}" : "")}.") + (twin ? " Another vault here has the same name. If saving was interrupted, open the newer one, then delete the older." : "");
    public List<Dot> Dots => Enumerable.Range(1, v.N).Select(i => new Dot(v.Pieces.Any(p => p.Index == i) ? On : Off, $"Piece {i}")).ToList();
    public string Where => string.Join("   ", Enumerable.Range(1, v.N).Select(i => v.Pieces.FirstOrDefault(p => p.Index == i) is { } p ? $"{i}: {name(p.Place.Key)}" : missing?.Invoke(i) is { } m ? $"{i}: {m}" : null).OfType<string>());
    public List<string> Clues => v.Pieces.Where(p => p.Clue != "").Select(p => $"Clue on {name(p.Place.Key)}: {p.Clue}").ToList();
    public bool CanOpen => v.CanOpen; public bool CanReplace => v.CanOpen && v.Present < v.N;

    // What the sticks here mean for this vault, in words, and what to do about it.
    /// <summary>Some of its sticks are here but not enough, which is when people try adding a new stick.</summary>
    public bool Stuck => !v.IsHunt && v.Present > 0 && !v.CanOpen;
    /// <summary>It still opens, but not if one more stick goes. False if the missing ones only need unlocking.</summary>
    public bool OnTheEdge => !v.IsHunt && v.Present == v.K && v.N > v.K && away;
    public bool CanAdvise => Stuck || OnTheEdge;
    public string MissingName(int i) => missing?.Invoke(i) is { } m ? $"piece {i}, {m}" : $"piece {i}";
    /// <summary>A piece that is on more than one stick here, usually because a replaced stick has come back.</summary>
    public List<Piece>? Twice => v.IsHunt ? null : v.Pieces.GroupBy(p => p.Index).Select(g => g.DistinctBy(p => p.Place.Key).ToList()).FirstOrDefault(g => g.Count > 1);
    public bool CanTidy => v.CanOpen && Twice != null;
    static string Pieces(int n) => n == 1 ? "1 piece is" : $"{n} pieces are";
    public string Note => (v.IsHunt ? "" : v.Present == 0 ? $"Plug in any {v.K} of its sticks to open it."
        : Stuck ? $"Won't open yet. Plug in {v.K - v.Present} more of its own sticks. A new stick can't help until then, because a missing piece can only be rebuilt while {v.K} are here."
        : v.K == v.N ? "Every stick is needed. If one is lost, this vault is gone for good."
        : v.Present == v.N ? $"All here. If you lose {(v.N - v.K == 1 ? "one stick" : $"up to {v.N - v.K} sticks")}, it still opens."
        : v.Present == v.K ? $"Still opens, but {Pieces(v.N - v.Present)} missing. If one more stick goes, it won't open. If a stick is lost for good, replace it now."
        : $"Still opens. {Pieces(v.N - v.Present)} missing, and it can manage without {v.Present - v.K} more. If a stick is lost for good, replace it.")
        + (Twice is { } t ? $" Piece {t[0].Index} is on two sticks, {name(t[0].Place.Key)} and {name(t[1].Place.Key)}. It only counts once." : "");
    public bool HasNote => Note != ""; public IBrush NoteTint => Brush.Parse(Stuck ? "#FF9C9C" : v.Present == v.K || Twice != null ? "#F2B84B" : v.Present == 0 ? "#9BA5B3" : v.Present == v.N ? "#9BE3BF" : "#F2B84B");
    public static string Size(long b) => b >= 1L << 30 ? $"{b / 1073741824.0:0.00} GB" : b >= 1 << 20 ? $"{b / 1048576.0:0.#} MB" : $"{Math.Max(1, b / 1024)} KB";
}

public sealed class StickRow(Place p, HealthResult? h) : Notifier
{
    bool _on; string _clue = "", _result = Describe(h); bool _bad = h is { Passed: false };
    public Place Place { get; set; } = p; public Action? Toggled;
    public string Name => Place.Name; public string Free => $"{VaultCard.Size(Place.FreeBytes)} free";
    public bool On { get => _on; set { if (_on == value) return; _on = value; Raise(); Toggled?.Invoke(); } }
    public string Clue { get => _clue; set { _clue = value; Raise(); } }
    public string Result => _result; public IBrush ResultTint => Brush.Parse(_bad ? "#FF7F7F" : _result.StartsWith("Pass") ? "#4CCB8F" : "#A9B3C0");
    public double WriteMBs { get; private set; } = h?.WriteMBs ?? 0;
    public void Update(Place p, HealthResult? h) { Place = p; WriteMBs = h?.WriteMBs ?? 0; _result = Describe(h); _bad = h is { Passed: false }; Raise(""); }
    static string Describe(HealthResult? h) => h == null ? "Not checked yet"
        : (h.Passed ? "Passed" : h.Error != "" ? "Failed. " + h.Error : $"Failed. {h.BadBlocks} MB came back wrong")
        + $"{(h.Passed ? "" : ".")}  Write {h.WriteMBs:0.0} MB/s, read {h.ReadMBs:0.0} MB/s.  {(h.Full ? "Full" : "Quick")} check of {VaultCard.Size(h.Tested)}, {h.When.ToLocalTime():d MMM HH:mm}";
}

/// <summary>State behind the Vaults, Treasure hunt and Health pages. One long job runs at a time.</summary>
public sealed class ToolsModel : Notifier
{
    readonly StickManager _m; readonly Func<StickInfo, string> _root; readonly long _cap; readonly Action<string> _log; readonly HuntMemory _hunts = new();
    CancellationTokenSource? _cts; string _seen = ""; bool _scanning, _again; string _task = "", _said = ""; double _progress; bool _good = true, _warn; long _saidAt;
    public ObservableCollection<VaultCard> Vaults { get; } = new(); public ObservableCollection<VaultCard> Hunts { get; } = new(); public ObservableCollection<StickRow> Rows { get; } = new();
    public ToolsModel(StickManager m, Func<StickInfo, string> root, long cap, Action<string> log) => (_m, _root, _cap, _log) = (m, root, cap, log);

    public bool Busy => _cts != null; public bool Idle => _cts == null;
    public string Task_ { get => _task; set { _task = value; Raise(); } }
    public double Progress { get => _progress; set { _progress = value; Raise(); } }
    public string Said { get => _said; private set { _said = value; Raise(); Raise(nameof(HasSaid)); } } public bool HasSaid => _said != "";
    public IBrush SaidTint => Brush.Parse(_warn ? "#F6D08A" : _good ? "#9BE3BF" : "#FFB0A8"); public IBrush SaidBack => Brush.Parse(_warn ? "#2A2214" : _good ? "#14281F" : "#331E20");
    public string SaidAction { get; private set; } = ""; public bool HasSaidAction => SaidAction != ""; Action? _saidGo;
    public void SaidGo() => _saidGo?.Invoke();
    /// <summary>Adds a button to the message now showing.</summary>
    public void Offer(string label, Action go) { SaidAction = label; _saidGo = go; Raise(nameof(SaidAction)); Raise(nameof(HasSaidAction)); }
    public bool JustSaid => HasSaid && Environment.TickCount64 - _saidAt < 8000;
    public void Say(string t, bool good = true, bool warn = false) { Offer("", () => { }); _good = good; _warn = warn; _saidAt = Environment.TickCount64; Raise(nameof(SaidTint)); Raise(nameof(SaidBack)); Said = t; }
    public string VaultsTab => Tab("Vaults", Vaults.Count); public string HuntsTab => Tab("Treasure hunt", Hunts.Count); internal static string Tab(string t, int n) => n == 0 ? t : $"{t}  {n}";
    /// <summary>What each stick holds, by stick key.</summary>
    public string Holds(string key)
    {
        int v = Vaults.Count(c => c.V.Pieces.Any(p => p.Place.Key == key)), h = Hunts.Count(c => c.V.Pieces.Any(p => p.Memory == null && p.Place.Key == key)), a = Arrays?.List.Count(c => c.Info.Pieces.Any(p => p.Place.Key == key)) ?? 0;
        static string? N(int n, string one, string many) => n == 0 ? null : $"{n} {(n == 1 ? one : many)}";
        var spare = Arrays?.SpareFor(key) is { Length: > 0 } f ? "spare for " + f : null; if (spare != null && v + h + a == 0) return "S" + spare[1..];
        return string.Join(", ", new[] { N(v, "vault piece", "vault pieces"), N(a, "array piece", "array pieces"), N(h, "hunt piece", "hunt pieces"), spare }.OfType<string>());
    }
    public ArraysModel? Arrays;
    public bool NoVaults => Vaults.Count == 0; public bool NoHunts => Hunts.Count == 0; public bool NoRows => Rows.Count == 0;
    public bool EnoughSticks => Rows.Count >= 2 && Idle;
    public bool AllOn { get => Rows.Count > 0 && Rows.All(r => r.On); set { foreach (var r in Rows) r.On = value; Raise(); } }
    public Action? ReportAsked; public Action? RowsChanged; public Action? VaultsChanged;

    List<(Place Place, HealthResult? Health)> Places() => _m.Snapshot().Where(s => s.Stick.State == StickState.Unlocked && s.Stick.Info is { DataRoot: not null, FileSystem: not null })
        .Select(s => (new Place(s.Stick.Info.Key, _m.Name(s.Stick.Info), _root(s.Stick.Info), Math.Min(s.Stick.Info.FreeBytes, _cap)), s.Record.Health)).ToList();

    public void Sync()
    {
        var now = Places();
        foreach (var r in Rows.Where(r => now.All(n => n.Place.Key != r.Place.Key)).ToList()) Rows.Remove(r);
        foreach (var (p, h) in now) { var r = Rows.FirstOrDefault(r => r.Place.Key == p.Key); if (r == null) Rows.Insert(Math.Min(now.FindIndex(n => n.Place.Key == p.Key), Rows.Count), new StickRow(p, h) { Toggled = () => RowsChanged?.Invoke() }); else r.Update(p, h); }
        Raise(nameof(NoRows)); Raise(nameof(EnoughSticks)); Raise(nameof(AllOn)); Arrays?.Follow(); RowsChanged?.Invoke();
        var seen = string.Join("|", now.Select(n => n.Place.Key + n.Place.Root)) + "#" + string.Join("|", _m.Snapshot().Select(s => s.Stick.Info.Key + (s.Stick.State == StickState.Unlocked))); if (seen != _seen) { _seen = seen; _retries = 0; _ = Rescan(); }
    }

    readonly Dictionary<string, (VaultInfo Vault, Dictionary<int, (string Key, string Name)> Sticks)> _known = new();
    string _lastFound = ""; int _retries;
    // ---- "Check sticks again" ----
    List<string> _trouble = []; bool _checking;
    public bool CanCheck => Idle && !_checking; public string CheckLabel => _checking ? "Checking…" : "Check sticks again";
    /// <summary>A stick couldn't be read, or its array turned it away, so checking again may help.</summary>
    public bool CheckNeeded => _trouble.Any(Checked.MayPass) || Arrays?.List.Any(a => a.Refused.Count > 0) == true;
    public string CheckTip => CheckNeeded ? "A stick had trouble. Click to try it again" : "Reads your unlocked sticks again. The app does this by itself when you plug one in, so you'll rarely need it";
    public void CheckFlags() { Raise(nameof(CanCheck)); Raise(nameof(CheckLabel)); Raise(nameof(CheckNeeded)); Raise(nameof(CheckTip)); }
    List<Checked.Thing> Things() => [.. Vaults.Select(c => new Checked.Thing("v" + Vault.Identity(c.V), "vault", c.V.Label, c.V.Present)), .. Hunts.Select(c => new Checked.Thing("h" + Vault.Identity(c.V), "treasure hunt", c.V.Label, c.V.Present)), .. Arrays?.List.Select(a => new Checked.Thing("a" + a.Info.Id, "array", a.Label, a.Info.Pieces.Count)) ?? []];
    /// <summary>Reads every unlocked stick again, and always says what came of it.</summary>
    public async Task LookAgain()
    {
        if (!CanCheck) return; _checking = true; Say(""); CheckFlags();
        try
        {
            while (_scanning) await Task.Delay(50); var before = Things(); var retried = Arrays?.Retry() ?? []; _lastFound = ""; _retries = 5; var shown = Task.Delay(700); // long enough to see that something happened
            for (int go = 0; go < 3; go++) { await Rescan(); if (!_trouble.Any(Checked.MayPass)) break; if (go < 2) await Task.Delay(1500); }
            await shown; if (Busy) return; var said = Checked.Describe(Places().Count, before, Things(), _trouble, retried); _log("Checked again: " + said); Say(said, _trouble.Count == 0);
        }
        finally { _checking = false; CheckFlags(); }
    }
    async Task Later() { await Task.Delay(1500); await Rescan(); }

    public async Task Rescan()
    {
        if (Busy) return; // the job rescans when it finishes
        if (_scanning) { _again = true; return; }
        _scanning = true;
        try
        {
            do
            {
                _again = false; var places = Places().Select(p => p.Place).ToList(); var problems = new List<string>();
                var parts = new List<VaultInfo>();
                var scans = places.Select(p => (Place: p, Task: Task.Run(() => { var bad = new List<string>(); return (Found: Vault.Scan([p], bad), Arrays: ArrayFiles.Scan([p], bad), Bad: bad); }))).ToList(); var arrays = new List<ArrayInfo>();
                await Task.WhenAny(Task.WhenAll(scans.Select(s => s.Task)), Task.Delay(8000));
                foreach (var s in scans) if (s.Task.IsCompletedSuccessfully) { parts.AddRange(s.Task.Result.Found); arrays.AddRange(s.Task.Result.Arrays); problems.AddRange(s.Task.Result.Bad); } else problems.Add($"{s.Place.Name} isn't responding.{(s.Task.Exception is { } x ? " " + x.InnerException!.Message : "")}");
                var all = Vault.Merge(parts); var names = Rows.ToDictionary(r => r.Place.Key, r => r.Name); string Name(string k) => names.GetValueOrDefault(k) ?? "a stick now unplugged";
                // A vault seen since the app started stays listed, so it's clear which sticks it is waiting for.
                foreach (var v in all.Where(v => !v.IsHunt)) { var id = Vault.Identity(v); if (!_known.TryGetValue(id, out var k)) _known[id] = k = (v, new()); foreach (var p in v.Pieces) k.Sticks[p.Index] = (p.Place.Key, p.Place.Name); }
                var states = _m.Snapshot().ToDictionary(s => s.Stick.Info.Key, s => s.Stick.State);
                string? Missing(string id, int i) => !_known[id].Sticks.TryGetValue(i, out var s) ? null : $"{s.Name} ({(!states.TryGetValue(s.Key, out var st) ? "not plugged in" : st == StickState.Unlocked ? "no piece found on it" : "not unlocked")})";
                // Missing because it isn't plugged in, rather than still locked.
                bool Away(string id, List<VaultInfo> found) => found.FirstOrDefault(v => Vault.Identity(v) == id) is { } v && v.Missing.Any(i => !_known[id].Sticks.TryGetValue(i, out var s) || !states.ContainsKey(s.Key));
                Vaults.Clear();
                foreach (var (id, k) in _known.OrderBy(k => k.Value.Vault.Label, StringComparer.CurrentCultureIgnoreCase)) Vaults.Add(new(all.FirstOrDefault(v => Vault.Identity(v) == id) ?? Vault.WithoutPieces(k.Vault), Name, i => Missing(id, i), _known.Values.Count(o => o.Vault.Label.Equals(k.Vault.Label, StringComparison.OrdinalIgnoreCase)) > 1, Away(id, all)));
                Hunts.Clear(); foreach (var v in _hunts.Merge(all)) Hunts.Add(new(v, Name));
                Arrays?.Found(arrays, states);
                var summary = string.Join("; ", all.Select(v => $"{v.Label}: {v.Present} of {v.N} pieces here, {v.K} needed")); if (summary != _lastFound) { _lastFound = summary; if (summary != "") _log("Found " + summary); }
                if (problems.Count == 0) { _retries = 0; _trouble = []; }
                else if (_checking) _trouble = problems;
                else if (_retries < 5) { _retries++; _ = Later(); } // a stick can be unreadable for a moment just after it unlocks
                else { foreach (var p in problems) _log(p); _trouble = problems; Say(problems.FirstOrDefault(Checked.MayPass) is { } p1 ? p1 + " Click Check sticks again, or re-plug it." : problems[0], false); }
            } while (_again);
        }
        catch (Exception e) { Say("Could not look for vaults: " + e.Message, false); }
        finally { _scanning = false; Raise(nameof(NoVaults)); Raise(nameof(NoHunts)); Raise(nameof(VaultsTab)); Raise(nameof(HuntsTab)); CheckFlags(); VaultsChanged?.Invoke(); }
    }

    /// <summary>Runs a job off the UI thread and reports how it went.</summary>
    public async Task<bool> Job(string title, Func<IProgress<double>, CancellationToken, string> work)
    {
        if (Busy) return false;
        _cts = new(); Task_ = title; Progress = 0; Say(""); Flags(); bool ok = false; long last = 0;
        var progress = new Direct(v => { long t = Environment.TickCount64; if (t - last < 80 && v < 1) return; last = t; Dispatcher.UIThread.Post(() => Progress = v * 100); });
        try { var token = _cts.Token; var t = await Task.Run(() => work(progress, token)); Say(t); if (t != "") _log(t); ok = true; }
        catch (OperationCanceledException) { Say("Cancelled.", false); _log(title + ": cancelled"); }
        catch (Exception e) { Say(e.Message, false); Offer("Report this", () => ReportAsked?.Invoke()); _log($"{title}: {e.Message}\t[{e.GetType().Name} 0x{e.HResult:X8}] Sticks: {string.Join(", ", Rows.Select(r => r.Name + " " + r.Place.Root))}"); }
        _cts.Dispose(); _cts = null; Flags(); await Rescan(); return ok;
    }
    void Flags() { Raise(nameof(Busy)); Raise(nameof(Idle)); CheckFlags(); Arrays?.Flags(); Raise(nameof(EnoughSticks)); }
    public void Cancel() { if (_cts != null) { Task_ = "Stopping and tidying up"; _cts.Cancel(); } }
    public void Forget(Guid id) { _hunts.Forget(id); lock (_known) foreach (var k in _known.Where(k => k.Value.Vault.Id == id).Select(k => k.Key).ToList()) _known.Remove(k); }
    public void ForgetAll(bool hunts) { if (hunts) _hunts.Clear(); else lock (_known) _known.Clear(); }
    /// <summary>The stick that held this piece when it was last seen, or null.</summary>
    public string? KeyOf(VaultInfo v, int i) => _known.TryGetValue(Vault.Identity(v), out var k) && k.Sticks.TryGetValue(i, out var s) ? s.Key : null;
    public void SaveHealth(string key, HealthResult h) => _m.SaveHealth(key, h);
    sealed class Direct(Action<double> a) : IProgress<double> { public void Report(double v) => a(v); }
}
