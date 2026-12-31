using System.Collections.ObjectModel;
using Avalonia.Media;
using Avalonia.Threading;
using Sticky.Core;
namespace Sticky.UI;

public sealed class ArrayCard(ArrayInfo info) : Notifier
{
    static readonly IBrush Green = Brush.Parse("#4CCB8F"), Amber = Brush.Parse("#F2B84B"), Red = Brush.Parse("#FF7F7F"), Grey = Brush.Parse("#A9B3C0"), Off = Brush.Parse("#333C48");
    public ArrayInfo Info { get; set; } = info; public bool Running { get; private set; } public ArrayStatus? Status { get; private set; } string _where = "", _locked = "";
    /// <summary>Name and stick of every piece seen since the app started.</summary>
    public Dictionary<int, (string Key, string Name)> Sticks { get; } = new();
    /// <summary>Pieces the running array is doing without.</summary>
    public HashSet<int> Dropped { get; } = new(); public HashSet<int> Refused { get; } = new();
    /// <summary>Sticks kept ready to take over here.</summary>
    public List<SpareStick> Spares = new(); public bool HasSpare => Spares.Count > 0; public bool HasOld => Info.Old.Count > 0;
    public bool CanReplace => Info.Kind.Safe && Info.CanStart && Info.Missing.Any() && Status is not { Rebuilding: true }; public bool CanCopy => Info.Kind.Level == "1" && Info.N < ArrayFiles.MaxSticks && !Info.Missing.Any() && (!Running || Status != null && Good == Info.N && !Status.Checking);
    public string Label => Info.Name; public string Folder = ""; public string? Drive; public bool DriveTried;
    public string SpaceNote => Drive != null ? $"In Windows this is drive {Drive[0]}. This PC shows its free space too." : "Windows only shows free space for drives, so check this folder's space here.";
    public string KindText => $"{Info.Kind.Name} ({Info.Kind.Raid})";
    int Good => Status?.Pieces.Count(p => p == PieceState.Ok) ?? 0;
    bool Short => Running && Status != null && Good < Info.N;
    public string State => Running ? Status == null ? "Running" : Status.Rebuilding ? $"Rebuilding {Status.Percent}%" : Status.Checking ? $"Checking {Status.Percent}%" : Short ? "Running short" : "Running"
        : Info.Pieces.Count >= Info.N ? "Ready to start" : Info.CanStart ? "Can start" : $"{Info.Kind.Needed(Info.N) - Info.Pieces.Count} more needed";
    public IBrush Tint => Running ? Short || Status is { Rebuilding: true } ? Amber : Green : Info.CanStart ? Info.Pieces.Count == Info.N ? Green : Amber : Amber;
    public IBrush PillBack => Brush.Parse(Tint == Green ? "#17332A" : "#352A15");
    public List<Dot> Dots => Enumerable.Range(1, Info.N).Select(i => new Dot(Running && Status != null ? Status.Pieces.ElementAtOrDefault(i - 1) switch { PieceState.Ok => Green, PieceState.Rebuilding => Amber, PieceState.Failed => Red, _ => Off } : Info.Pieces.Any(p => p.Index == i) ? Green : Off, $"Piece {i}")).ToList();
    public string About
    {
        get
        {
            var size = $"{KindText}. About {VaultCard.Size(Info.Kind.Usable(Info.N, Info.PieceBytes))} from {Info.N} sticks. ";
            if (Running)
            {
                var used = KindText + ". " + (Status is { Total: > 0 } s ? $"{(s.Used < 1 << 20 ? "Under 1 MB" : VaultCard.Size(s.Used))} used, {VaultCard.Size(s.Total - s.Used)} free. " : "");
                if (Status is { Rebuilding: true }) return used + "A stick is being rebuilt from the others. You can keep using your files.";
                if (Short) return used + (Info.N - Good >= Info.Kind.CanLose(Info.N) ? "Your files still work, but losing another stick now would close it." : "Your files still work with a stick missing.") + (_locked != "" ? $" {_locked} is plugged in but not unlocked. It will rejoin once it unlocks. See the Sticks page." : " Plug the missing stick back in and it will rejoin, or click Replace missing stick to use another.");
                return used + (Info.Kind.CanLose(Info.N) is > 0 and var n ? $"It can lose {n} {(n == 1 ? "stick" : "sticks")} and carry on." : "Keep every stick plugged in while it runs.");
            }
            int missing = Info.N - Info.Pieces.Count;
            return size + (missing == 0 ? "" : Info.CanStart ? $"{missing} {(missing == 1 ? "stick is" : "sticks are")} missing, but it can start without. If a stick is lost for good, replace it with another." : "Plug in and unlock more of its sticks to start it.");
        }
    }
    public string Where => _where;
    public bool CanStart => !Running && Info.CanStart; public bool IsRunning => Running; public bool CanDelete => !Running;
    public bool CanVerify => Running && Info.Kind.Safe && Status is { Rebuilding: false, Checking: false }; public bool CanRepair => Running && Status?.Pieces.Contains(PieceState.Failed) == true;
    public bool ShowSpace => Running && Status is { Total: > 0 } && !ShowBar; public double UsedPercent => Status is { Total: > 0 } s ? 100.0 * s.Used / s.Total : 0;
    public bool ShowBar => Running && Status is { Rebuilding: true } or { Checking: true }; public double Percent => Status?.Percent ?? 0;
    public void Set(bool running, ArrayStatus? status = null) { Running = running; Status = status; if (!running) { Dropped.Clear(); Drive = null; DriveTried = false; } Raise(""); }
    public void Refresh(Func<string, StickState?> state) { foreach (var p in Info.Pieces) Sticks[p.Index] = (p.Place.Key, p.Place.Name); _locked = string.Join(" and ", Sticks.Where(s => Info.Pieces.All(p => p.Index != s.Key) && state(s.Value.Key) is { } st && st != StickState.Unlocked).Select(s => s.Value.Name)); _where = string.Join("   ", Sticks.OrderBy(s => s.Key).Select(s => $"{s.Key}: {s.Value.Name}" + (Info.Pieces.Any(p => p.Index == s.Key) ? "" : state(s.Value.Key) switch { null => " (not plugged in)", StickState.Unlocked => " (no piece found on it)", _ => " (not unlocked)" }))) + (HasOld ? $"   Out of date: {string.Join(", ", Info.Old.Select(p => p.Place.Name).Distinct())}" : "") + (HasSpare ? $"   Spare: {string.Join(", ", Spares.Select(s => s.Name))}" : ""); Raise(""); }
}

/// <summary>State behind the Arrays page. Follows sticks as they come and go so a running array is told straight away.</summary>
public sealed class ArraysModel : Notifier
{
    readonly StickManager _m; readonly HashSet<string> _blank = new(); readonly ToolsModel _t; readonly IArrayHost _host; readonly Action<string> _log; readonly SemaphoreSlim _lane = new(1); readonly DispatcherTimer _timer;
    HashSet<string>? _levels; string _setup = ""; string _code = ""; bool _checking, _polling, _follow;
    public ObservableCollection<ArrayCard> List { get; } = new();
    public ArraysModel(StickManager m, ToolsModel t, IArrayHost host, Action<string> log)
    {
        (_m, _t, _host, _log) = (m, t, host, log); t.Arrays = this;
        _timer = new DispatcherTimer(TimeSpan.FromSeconds(2), DispatcherPriority.Background, (_, _) => _ = Poll()); _timer.Stop();
    }
    public Action? Changed;
    public string ArraysTab => ToolsModel.Tab("Arrays", List.Count);
    public bool AnyRunning => List.Any(a => a.Running);
    public bool Ready => _levels != null; public bool ShowSetup => _setup != "" || _checking; public string Setup => _checking ? "Checking Linux on this PC. The first time can take a minute." : _setup;
    public bool Checking => _checking; public bool CanInstall => !_checking && _code == "nomdadm"; public bool CanCheck => !_checking && _setup != ""; public bool CanSeeNeeds => CanCheck && _code != "nomdadm";
    public bool None => List.Count == 0 && !ShowSetup; public bool CanMake => Ready && _t.EnoughSticks; public bool Supports(string level) => _levels?.Contains(level) == true;
    public string EmptyHint => _t.Rows.Count >= 2 ? "Join your sticks into one bigger or safer folder." : "Plug in and unlock at least two sticks, then make one.";
    public void Flags() { foreach (var n in new[] { nameof(CanMake), nameof(None), nameof(ShowSetup), nameof(Setup), nameof(Checking), nameof(CanInstall), nameof(CanCheck), nameof(CanSeeNeeds), nameof(ArraysTab), nameof(EmptyHint), nameof(AnyRunning) }) Raise(n); }
    public string Using(string key) => List.FirstOrDefault(a => a.Running && a.Sticks.Any(s => s.Value.Key == key && !a.Dropped.Contains(s.Key)))?.Label ?? "";

    /// <summary>Looks at Linux once, when the page is first opened. Linux is let go again afterwards.</summary>
    public async Task Check(bool again = false)
    {
        if (_checking || Ready && !again) return;
        _checking = true; Flags(); await _lane.WaitAsync();
        try { _levels = await Task.Run(() => { try { return _host.Check(); } finally { if (!AnyRunning) _host.Close(); } }); _setup = _code = ""; }
        catch (ArrayException e) { _levels = null; _code = e.Code; _setup = e.Message; _log("Arrays: " + e.Message); }
        catch (Exception e) { _levels = null; _code = "other"; _setup = "Linux could not be checked: " + e.Message; _log(_setup); }
        finally { _lane.Release(); _checking = false; Flags(); }
    }
    public async Task Install() { if (await _t.Job("Adding the RAID tool to Ubuntu. This can take a few minutes.", (_, _) => { _host.InstallTool(); return "The RAID tool is ready."; })) await Check(true); }

    public void Found(List<ArrayInfo> parts, Dictionary<string, StickState> states)
    {
        foreach (var g in parts.GroupBy(a => a.Id))
        {
            var c = List.FirstOrDefault(c => c.Info.Id == g.Key); var a = ArrayFiles.Merge(c == null ? g : g.Append(Empty(c.Info)), i => Newest(g.Key, i));
            if (c != null) { if (c.Running) for (int i = c.Info.N + 1; i <= a.N; i++) c.Dropped.Add(i); c.Info = a; } else List.Insert(List.TakeWhile(x => StringComparer.CurrentCultureIgnoreCase.Compare(x.Label, a.Name) <= 0).Count(), new(a));
        }
        foreach (var c in List) { if (parts.All(p => p.Id != c.Info.Id)) c.Info = Empty(c.Info); c.Spares = _m.Read(d => d.Spares.Where(s => s.Array == c.Info.Id).ToList()); c.Refresh(k => states.TryGetValue(k, out var s) ? s : null); }
        Flags(); Changed?.Invoke(); Follow();
    }

    static ArrayInfo Empty(ArrayInfo a) => new() { Id = a.Id, Name = a.Name, Kind = a.Kind, N = a.N, PieceBytes = a.PieceBytes, Created = a.Created };
    DateTime Newest(string id, int i) => _m.Read(d => d.Replaced.GetValueOrDefault($"{id}/{i}"));

    // ---- replacing, adding and retiring sticks ----
    /// <summary>Puts a blank piece on another stick. Once it is found, a running array takes it in and fills it, as if a missing stick had come back.</summary>
    public async Task<bool> PutPiece(ArrayCard c, int index, Place to)
    {
        var a = c.Info; bool extra = index > a.N, running = c.Running;
        return await _t.Job(extra ? $"Getting {to.Name} ready to join {a.Name}" : $"Getting {to.Name} ready to take over in {a.Name}", (p, ct) =>
        {
            var made = ArrayFiles.Replace(a, index, to, p, ct); lock (_blank) _blank.Add(made.Path);
            _m.Edit(d => { d.Replaced[$"{a.Id}/{index}"] = made.Made; d.Spares.RemoveAll(s => s.Key == to.Key); });
            return running ? $"{to.Name} is ready and is joining {a.Name}." : $"{to.Name} is ready. Start {a.Name} and it will be filled in.";
        });
    }
    public async Task<bool> RetireOld(ArrayCard c, Place at, bool spare)
    {
        var a = c.Info; return await _t.Job($"Deleting the old piece on {at.Name}", (_, _) =>
        {
            ArrayFiles.DeleteOld(a, at.Key); if (spare) _m.Edit(d => { d.Spares.RemoveAll(s => s.Key == at.Key); d.Spares.Add(new(a.Id, at.Key, at.Name)); });
            return spare ? $"{at.Name} is now a spare for {a.Name}. Leave it plugged in and it takes over if another stick goes missing." : $"The old piece on {at.Name} has been deleted. The stick is free to use.";
        });
    }
    public void DropSpares(ArrayCard c) { _m.Edit(d => d.Spares.RemoveAll(s => s.Array == c.Info.Id)); _ = _t.Rescan(); }
    public string SpareFor(string key) => List.FirstOrDefault(c => c.Spares.Any(s => s.Key == key))?.Label ?? "";

    // ---- while an array runs ----
    public async void Follow()
    {
        if (!AnyRunning) return; if (_lane.CurrentCount == 0) { _follow = true; return; }
        await _lane.WaitAsync(); bool ended = false, acted = false;
        try
        {
            do
            {
                _follow = false; var here = _t.Rows.Select(r => r.Place).ToDictionary(p => p.Key);
                foreach (var c in List.Where(c => c.Running).ToList())
                {
                    foreach (var (i, s) in c.Sticks.Where(s => !c.Dropped.Contains(s.Key) && !here.ContainsKey(s.Value.Key)).ToList())
                    {
                        acted = true; c.Dropped.Add(i); _log($"{c.Label}: {s.Name} has gone"); bool alive = await Task.Run(() => _host.Drop(c.Info.Id, i));
                        if (!alive) { Lost(c, $"{c.Label} has stopped because {s.Name} was removed and it can't run without it. Plug its sticks back in, then click Start."); ended = true; break; }
                        _t.Say($"{s.Name} has gone, but {c.Label} is still running and your files still work. Plug the stick back in when you're ready.");
                    }
                    if (!c.Running || !_t.Idle || !c.Info.Kind.Safe) continue;
                    c.Refused.RemoveWhere(i => !here.ContainsKey(c.Sticks[i].Key));
                    foreach (var p in c.Info.Pieces.Where(p => c.Dropped.Contains(p.Index) && !c.Refused.Contains(p.Index) && here.TryGetValue(p.Place.Key, out var now) && now.Root == p.Place.Root).ToList())
                    {
                        acted = true; try { await Task.Run(() => _host.Join(c.Info.Id, p, c.Info.N)); c.Dropped.Remove(p.Index); bool blank; lock (_blank) blank = _blank.Remove(p.Path); _log($"{c.Label}: {p.Place.Name} is {(blank ? "joining as a new stick" : "rejoining")}"); _t.Say(blank ? $"{p.Place.Name} has joined {c.Label} and is being filled in from the other sticks." : $"{p.Place.Name} is back in {c.Label} and is being rebuilt."); }
                        catch (ArrayException e) when (e.Code is not ("ended" or "slow")) { c.Refused.Add(p.Index); _log($"{c.Label}: {p.Place.Name}: {e.Message}"); _t.Say($"{p.Place.Name} could not join {c.Label}. Click Check sticks again to retry.", false); _t.CheckFlags(); }
                    }
                }
            } while (_follow);
        }
        catch (Exception e) { Broken(e); }
        finally { _lane.Release(); }
        if (ended) await Release();
        if (acted) { Changed?.Invoke(); Flags(); await Poll(); }
    }
    void Lost(ArrayCard c, string why) { c.Set(false); _t.Say(why, false); _log(why); Stopped(); }
    void Broken(Exception e)
    {
        _log("Arrays: " + e.Message); if (e is ArrayException { Code: "slow" }) { _t.Say(e.Message, false); return; }
        foreach (var c in List.Where(c => c.Running)) c.Set(false); _ = Task.Run(() => _host.HideDrive(null)); Stopped(); _t.Say("Linux closed, so any running arrays have stopped. " + e.Message, false);
    }
    void Stopped() { if (!AnyRunning) _timer.Stop(); Flags(); Changed?.Invoke(); }
    async Task Release() { if (!AnyRunning) await Task.Run(_host.Close); }

    async Task Poll()
    {
        if (_polling || !AnyRunning || _lane.CurrentCount == 0) return; _polling = true; await _lane.WaitAsync();
        try { foreach (var c in List.Where(c => c.Running).ToList()) { bool was = c.Status is { Checking: true }, building = c.Status is { Rebuilding: true }; var s = await Task.Run(() => _host.Status(c.Info.Id, c.Info.N)); c.Set(true, s);
            if (!c.DriveTried && s.Total > 0) { c.DriveTried = true; try { c.Drive = await Task.Run(() => _host.ShowDrive(c.Info, s.Total)); } catch (Exception e) { _log($"{c.Label}: no drive letter: {e.Message}"); } c.Set(true, s); }
            if (was && !s.Checking) { _t.Say(s.Mismatches == 0 ? $"{c.Label}: every stick agrees. No problems found." : $"{c.Label}: {s.Mismatches} sectors disagree. Copy your files somewhere safe and check the sticks' health.", s.Mismatches == 0); _log($"{c.Label}: check finished, {s.Mismatches} mismatches"); }
            if (building && !s.Rebuilding && s.Pieces.All(p => p == PieceState.Ok)) { _t.Say($"{c.Label} is whole again."); _log($"{c.Label}: rebuild finished"); } } }
        catch (Exception e) { Broken(e); }
        finally { _lane.Release(); _polling = false; if (_follow) Follow(); }
    }

    // ---- what the buttons do ----
    async Task<bool> Work(string title, Func<IProgress<double>, CancellationToken, string> work)
    {
        await _lane.WaitAsync(); bool ok; try { ok = await _t.Job(title, work); } finally { _lane.Release(); } return ok;
    }
    void Begin(ArrayCard c) { c.Dropped.Clear(); foreach (int i in Enumerable.Range(1, c.Info.N)) if (c.Info.Pieces.All(p => p.Index != i)) c.Dropped.Add(i); c.Folder = _host.FolderFor(c.Info); c.Set(true); _timer.Start(); Flags(); Changed?.Invoke(); Follow(); _ = Poll(); }
    public async Task<ArrayCard?> Create(string name, ArrayKind kind, List<Place> places, long piece)
    {
        ArrayInfo? made = null;
        bool ok = await Work($"Making {name}. Leave the sticks plugged in.", (p, ct) =>
        {
            var a = ArrayFiles.Create(name, kind, places, piece, p, ct);
            try { _host.Create(a); } catch { ArrayFiles.Delete(a); throw; }
            made = a; return $"{name} is running. Open its folder and use it like any other.";
        });
        if (!ok || made == null || List.FirstOrDefault(c => c.Info.Id == made.Id) is not { } card) { await Release(); return null; }
        Begin(card); return card;
    }
    /// <summary>Returns "ok", "stale" if only a forced start can work, or "failed".</summary>
    public async Task<string> Start(ArrayCard c, bool force)
    {
        string result = "failed"; var info = c.Info;
        bool ok = await Work($"Starting {c.Label}", (_, _) =>
        {
            try { _host.Start(info, force); result = "ok"; return $"{info.Name} is running. Open its folder and use it like any other."; }
            catch (ArrayException e) when (e.Code == "stale" && !force) { result = "stale"; return ""; }
        });
        if (ok && result == "ok") Begin(c); else await Release(); return ok ? result : "failed";
    }
    public async Task<bool> Stop(ArrayCard c, bool force = false)
    {
        var id = c.Info.Id; bool ok = await Work($"Stopping {c.Label}. Wait for this before unplugging.", (_, _) => { _host.Stop(id, force); return $"{c.Label} has stopped. Its sticks are safe to unplug."; });
        if (ok) { c.Set(false); Stopped(); await Release(); } else { c.Drive = null; c.DriveTried = false; } return ok;
    }
    public async Task Verify(ArrayCard c) { await _lane.WaitAsync(); try { await Task.Run(() => _host.Verify(c.Info.Id)); _t.Say($"Checking that {c.Label}'s sticks agree. You can keep using your files."); } catch (Exception e) { _t.Say(e.Message, false); } finally { _lane.Release(); } await Task.Delay(300); await Poll(); }
    public async Task Repair(ArrayCard c)
    {
        var bad = c.Info.Pieces.Where(p => c.Status?.Pieces.ElementAtOrDefault(p.Index - 1) == PieceState.Failed).ToList(); await _lane.WaitAsync();
        try { foreach (var p in bad) { if (!await Task.Run(() => _host.Drop(c.Info.Id, p.Index))) { Lost(c, $"{c.Label} has stopped because too many sticks failed."); break; } c.Dropped.Add(p.Index); } } catch (Exception e) { Broken(e); } finally { _lane.Release(); }
        Follow();
    }
    public async Task Delete(ArrayCard c)
    {
        var a = c.Info; int left = a.N - a.Pieces.Count;
        if (await Work($"Deleting {c.Label}", (_, _) => { int n = ArrayFiles.Delete(a); _m.Edit(d => d.Spares.RemoveAll(s => s.Array == a.Id)); return $"{a.Name}: {n} {(n == 1 ? "piece" : "pieces")} deleted. Vaults, hunts and other files were left alone." + (left > 0 ? $" {left} not plugged in, so still on {(left == 1 ? "its stick" : "their sticks")}." : ""); })) { List.Remove(c); Flags(); Changed?.Invoke(); }
    }
    /// <summary>Lets sticks that were turned away try once more, and returns their names.</summary>
    public List<string> Retry() { var r = List.SelectMany(c => c.Refused.Select(i => c.Info.Pieces.FirstOrDefault(p => p.Index == i)?.Place.Name)).OfType<string>().Distinct().ToList(); foreach (var c in List) c.Refused.Clear(); return r; }
    public IArrayHost Host => _host;
}
