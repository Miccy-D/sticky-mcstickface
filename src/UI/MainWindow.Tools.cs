using System.Diagnostics;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using Sticky.Core;
namespace Sticky.UI;

public partial class MainWindow
{
    readonly List<string> _sources = new(); List<SourceItem> _items = new(); bool _hunt, _choseK; int _k = 2; Action? _ask;
    static VaultInfo? VaultOf(object? s) => ((s as Control)?.DataContext as VaultCard)?.V;
    List<StickRow> Chosen => _vm.T.Rows.Where(r => r.On).ToList();
    void CancelJob(object? s, RoutedEventArgs e) => _vm.T.Cancel();
    async void LookAgain(object? s, RoutedEventArgs e) { _vm.A.Retry(); await _vm.T.LookAgain(); }
    void Dismiss(object? s, RoutedEventArgs e) => _vm.T.Say("");

    // ---- making a vault or a hunt ----
    void NewVault(object? s, RoutedEventArgs e) => StartMake(false);
    void NewHunt(object? s, RoutedEventArgs e) => StartMake(true);
    void StartMake(bool hunt)
    {
        _hunt = hunt; _choseK = false; _sources.Clear(); _items = new(); MakeName.Text = MakeMessage.Text = ""; MakeError.IsVisible = false;
        MakeTitle.Text = hunt ? "New treasure hunt" : "New vault"; MakeGo.Content = hunt ? "Create hunt" : "Create vault"; MakeFiles.IsVisible = !hunt; MakeMessage.IsVisible = hunt; MakeSticksHead.Text = hunt ? "3. Sticks to hide, and their clues" : "3. Sticks to use"; ShowSources();
        int n = 0; foreach (var r in _vm.T.Rows) { r.Clue = ""; r.On = n++ < 5; }
        MakeSheet.IsVisible = true; Describe(); FocusSoon(MakeName);
    }
    void CloseMake(object? s, RoutedEventArgs e) { foreach (var r in _vm.T.Rows) { r.On = false; r.Clue = ""; } MakeMessage.Text = ""; MakeSheet.IsVisible = false; }
    void StepK(object? s, RoutedEventArgs e) { _choseK = true; _k += int.Parse((string)((Button)s!).Tag!); Describe(); }
    void Describe()
    {
        DescribeArray(); if (!MakeSheet.IsVisible) return;
        int n = Chosen.Count; if (!_choseK) _k = n / 2 + 1; _k = Math.Clamp(_k, 2, Math.Max(2, n)); MakeK.Text = _k.ToString();
        if (n < 2) { MakeSummary.Text = "Choose at least two sticks."; return; }
        var t = _k == n ? $"All {n} sticks are needed. Lose one and it's gone for good." : $"Any {_k} of these {n} open it. You can lose {n - _k}, and someone with only {_k - 1} can't see what's inside.";
        if (!_hunt && _items.Count > 0) t += $" Each stick will hold about {VaultCard.Size(Vault.PieceSize(Archive.Length(_items), _k))}.";
        MakeSummary.Text = t;
    }
    // Starts in Documents rather than wherever Windows last looked, which is often a stick that has just been unlocked.
    IStorageFolder? _lastPick;
    async Task<List<string>> Pick(bool folder, string title)
    {
        var start = _lastPick ?? await StorageProvider.TryGetWellKnownFolderAsync(WellKnownFolder.Documents);
        IReadOnlyList<IStorageItem> got = folder ? await StorageProvider.OpenFolderPickerAsync(new() { Title = title, SuggestedStartLocation = start }) : await StorageProvider.OpenFilePickerAsync(new() { AllowMultiple = true, Title = title, SuggestedStartLocation = start });
        try { if (got.Count > 0 && await got[0].GetParentAsync() is { } from) _lastPick = from; } catch (Exception) { } // only a convenience for next time
        return got.Select(f => f.TryGetLocalPath()).OfType<string>().ToList();
    }
    async void AddFiles(object? s, RoutedEventArgs e) => await Add(() => Pick(false, "Choose files to copy into the vault"));
    async void AddFolder(object? s, RoutedEventArgs e) => await Add(() => Pick(true, "Choose a folder to copy into the vault"));
    async void RemoveSource(object? s, RoutedEventArgs e) { if ((s as Control)?.DataContext is Source x) { _sources.Remove(x.Path); await Add(() => Task.FromResult(new List<string>()), true); } }
    async Task Add(Func<Task<List<string>>> pick, bool dropped = false)
    {
        try { AddPaths(_demo && !dropped ? [Demo.Sample()] : await pick()); await Count(); }
        catch (Exception x) { _sources.Clear(); _items = new(); _counting++; MakeGo.IsEnabled = true; ShowSources(); Describe(); MakeProblem("Those files can't all be read, so nothing was added: " + x.Message); }
    }
    void AddPaths(IEnumerable<string> p) { foreach (var x in p) if (!_sources.Contains(x)) _sources.Add(x); }
    public sealed record Source(string Path) { public string Name => System.IO.Path.GetFileName(Path.TrimEnd('\\', '/')) is { Length: > 0 } f ? f + (Directory.Exists(Path) ? "/" : "") : Path; public string Tip => "Remove " + Name; }
    void ShowSources() { MakeList.ItemsSource = _sources.Select(p => new Source(p)).ToList(); bool any = _sources.Count > 0; MakeListBox.IsVisible = any; MakeIcon.IsVisible = !any; MakeTotal.Text = ""; MakeZoneText.Text = ZoneRest; }
    string ZoneRest => _sources.Count > 0 ? "Drop more files or folders here" : "Drop files or folders here"; int _counting;
    async Task Count()
    {
        int turn = ++_counting; MakeError.IsVisible = false; ShowSources(); if (_sources.Count == 0) { _items = new(); MakeGo.IsEnabled = true; Describe(); return; }
        MakeTotal.Text = "Counting files…"; MakeGo.IsEnabled = false; var paths = _sources.ToList();
        try
        {
            var (items, skipped) = await Task.Run(() => Archive.Collect(paths)); if (turn != _counting) return; _items = items; int files = items.Count(i => !i.IsFolder);
            MakeTotal.Text = $"{files} {(files == 1 ? "file" : "files")}, {VaultCard.Size(items.Sum(i => i.Size))}"; if (skipped.Count > 0) MakeProblem($"{skipped.Count} {(skipped.Count == 1 ? "shortcut to another folder" : "shortcuts to other folders")} will be left out.");
        }
        finally { if (turn == _counting) MakeGo.IsEnabled = true; }
        Describe();
    }
    void MakeProblem(string t) { MakeError.Text = t; MakeError.IsVisible = true; }
    async void Make(object? s, RoutedEventArgs e)
    {
        var name = (MakeName.Text ?? "").Trim(); var rows = Chosen; var text = MakeMessage.Text ?? ""; int k = _k; bool hunt = _hunt;
        if (name == "") { MakeProblem("Give it a name."); return; }
        if (rows.Count is < 2 or > Vault.MaxPieces) { MakeProblem($"Choose 2 to {Vault.MaxPieces} sticks."); return; }
        if (hunt ? text.Trim() == "" : _items.All(i => i.IsFolder)) { MakeProblem(hunt ? "Write a secret message first." : "Add at least one file."); return; }
        var items = hunt ? Vault.Message(text) : _items; var places = rows.Select(r => r.Place).ToList(); var clues = hunt ? rows.Select(r => r.Clue.Trim()).ToList() : null;
        long need = Vault.PieceSize(Archive.Length(items), k); if (places.FirstOrDefault(p => p.FreeBytes < need + (1 << 20)) is { } small) { MakeProblem($"{small.Name} doesn't have room. Each stick needs about {VaultCard.Size(need)}."); return; }
        _safe.Hide(hunt ? "hunt" : "vault", name); CloseMake(s, e);
        await _vm.T.Job($"Making {name}. Leave the sticks plugged in.", (p, ct) =>
        {
            Vault.Create(name, items, places, k, hunt, clues, p, ct);
            return hunt ? $"{name} is ready. Hide the sticks: any {k} of {places.Count} win the message." : $"{name} is stored and checked on {places.Count} sticks. Any {k} open it. Keep your original files until you've opened the vault once yourself.";
        });
    }

    // ---- using them ----
    async void CheckVault(object? s, RoutedEventArgs e)
    {
        if (VaultOf(s) is not { } v) return;
        await _vm.T.Job($"Checking {v.Label}", (p, ct) =>
        {
            var r = Vault.Check(v, true, null, p, ct); if (r.Clean) return $"{v.Label}: all {r.Pieces.Count} pieces here are perfect.";
            var dead = r.Pieces.Where(x => x.Died).ToList(); if (dead.Count > 0) throw new IOException($"{string.Join(" and ", dead.Select(d => d.Stick))} stopped responding. {r.Fixed} damaged blocks were repaired. The vault still opens with the other pieces.");
            return $"{v.Label}: {r.Fixed} damaged blocks repaired on {string.Join(" and ", r.Pieces.Where(x => x.BadBlocks > 0).Select(x => x.Stick))}. Run a health check there too.";
        });
    }
    Action? _askAlt, _askAlt2;
    void Ask(string title, string text, string? yes, Action? go, bool pick = false, bool danger = false, string? no = null, string? alt = null, Action? altGo = null, string? alt2 = null, Action? alt2Go = null)
    {
        AskYes.Classes.Set("danger", danger); AskYes.Classes.Set("main", !danger); AskTitle.Text = title; AskText.Text = text; AskPick.IsVisible = pick; AskYes.IsVisible = yes != null; AskYes.Content = yes; AskNo.Content = no ?? (yes == null ? "Close" : "Cancel");
        AskAlt.IsVisible = alt != null; AskAlt.Content = alt; AskAlt2.IsVisible = alt2 != null; AskAlt2.Content = alt2; _ask = go; _askAlt = altGo; _askAlt2 = alt2Go; AskSheet.IsVisible = true; FocusSoon(AskNo);
    }
    void CloseAsk(object? s, RoutedEventArgs e) { AskSheet.IsVisible = false; AskText.Text = ""; _ask = _askAlt = _askAlt2 = null; if (_behindAfter) { _behindAfter = false; GoBehind(); } }
    void AskGo(object? s, RoutedEventArgs e) { var a = _ask; CloseAsk(s, e); a?.Invoke(); }
    void AskAlt2Go(object? s, RoutedEventArgs e) { var a = _askAlt2; CloseAsk(s, e); a?.Invoke(); }
    void AskAltGo(object? s, RoutedEventArgs e) { var a = _askAlt; CloseAsk(s, e); a?.Invoke(); }

    void AskDelete(object? s, RoutedEventArgs e)
    {
        if (VaultOf(s) is not { } v) return; var here = v.Pieces.Where(p => _vm.T.Rows.Any(r => r.Place.Key == p.Place.Key && r.Place.Root == p.Place.Root)).ToList();
        if (here.Count == 0) { _vm.T.Say($"None of the sticks holding {v.Label} are plugged in and unlocked, so there is nothing to delete yet.", false); return; }
        int left = v.N - here.Count; var places = _vm.T.Rows.Select(r => r.Place).ToList();
        Ask($"Delete {v.Label}?", $"This deletes {here.Count} of its {v.N} pieces, the ones plugged in now. " + (left == 0 ? "It will be gone for good." : (left < v.K ? $"The {left} left elsewhere won't be enough to open it, so it will be gone for good." : $"The {left} left elsewhere can still open it.") + " To delete every piece, plug in all of its sticks first."), "Delete", () =>
            _ = _vm.T.Job($"Deleting {v.Label}", (_, _) =>
            {
                var gone = new VaultInfo { Id = v.Id, Label = v.Label, IsHunt = v.IsHunt, K = v.K, N = v.N, Created = v.Created, Length = v.Length, Common = v.Common, Check = v.Check, Pieces = here };
                int n = Vault.Delete(gone); _vm.T.Forget(v.Id); var rest = Vault.Files(places); int other = rest.Vaults.Count + rest.Hunts.Count + rest.Unknown.Count;
                return $"{v.Label}: {n} {(n == 1 ? "piece" : "pieces")} deleted." + (left > 0 ? $" {left} not plugged in, so still on {(left == 1 ? "its stick" : "their sticks")}." : "") + (other > 0 ? $" {other} {(other == 1 ? "piece" : "pieces")} from other vaults or hunts {(other == 1 ? "is" : "are")} still on these sticks." : "");
            }), danger: true);
    }
    static string Left(List<Place> places) { var c = Vault.Copies(places); return c.Count == 0 ? "" : $" Readable copies restored onto the sticks earlier are still there: {string.Join(", ", c)}. Delete those folders yourself if you don't want them."; }
    void AskDeleteVaults(object? s, RoutedEventArgs e) => AskDeleteAll(false);
    void AskDeleteHunts(object? s, RoutedEventArgs e) => AskDeleteAll(true);
    void AskDeleteAll(bool hunts)
    {
        string kind = hunts ? "treasure hunt" : "vault", other = hunts ? "Vaults" : "Treasure hunts"; var places = _vm.T.Rows.Select(r => r.Place).ToList();
        if (places.Count == 0) { _vm.T.Say($"Plug in and unlock the sticks you want to delete {kind}s from.", false); return; }
        (List<string> Vaults, List<string> Hunts, List<string> Unknown) f; try { f = Vault.Files(places); } catch (Exception x) when (x is IOException or UnauthorizedAccessException) { _vm.T.Say(x.Message, false); return; }
        int n = (hunts ? f.Hunts : f.Vaults).Count; string odd = f.Unknown.Count == 0 ? "" : $" {f.Unknown.Count} damaged {(f.Unknown.Count == 1 ? "piece" : "pieces")} could be either kind and will be left. You can delete them yourself in the StickyVault folder.";
        if (n == 0) { _vm.T.Say($"There are no {kind} pieces on these sticks." + odd); return; }
        var names = (hunts ? _vm.T.Hunts : _vm.T.Vaults).Where(c => c.V.Pieces.Any(p => places.Any(x => x.Key == p.Place.Key))).Select(c => c.Label).ToList();
        Ask($"Delete all {kind}s?", $"This deletes {n} {kind} {(n == 1 ? "piece" : "pieces")} on: {string.Join(", ", places.Select(p => p.Name))}." + (names.Count > 0 ? $"\n\nIncluding: {string.Join(", ", names)}." : "") + $"\n\n{other} and your other files are left alone. {(hunts ? "Hunts" : "Vaults")} deleted here can't be brought back unless enough pieces are on other sticks." + odd, $"Delete {n} {(n == 1 ? "piece" : "pieces")}", () =>
            _ = _vm.T.Job($"Deleting {kind}s", (_, _) => { int d = Vault.DeleteAll(places, hunts); _vm.T.ForgetAll(hunts); return $"{d} {kind} {(d == 1 ? "piece" : "pieces")} deleted and confirmed gone. {other} and other files were left alone." + (hunts ? "" : Left(places)); }), danger: true);
    }
    void AskReplace(object? s, RoutedEventArgs e)
    {
        if (VaultOf(s) is not { } v) return; var spare = _vm.T.Rows.Where(r => v.Pieces.All(p => p.Place.Key != r.Place.Key)).ToList();
        if (spare.Count == 0) { _vm.T.Say("Plug in and unlock a stick that doesn't hold a piece of this vault yet.", false); return; }
        var missing = v.Missing.ToList(); PickPiece.ItemsSource = missing.Select(i => $"Piece {i}").ToList(); PickStick.ItemsSource = spare.Select(r => r.Name).ToList(); PickPiece.SelectedIndex = PickStick.SelectedIndex = 0;
        Ask("Replace a lost piece", "This rebuilds a piece that isn't plugged in and writes it to another stick. The lost stick, if someone finds it, still counts as a piece.", "Replace", () =>
        {
            int i = missing[PickPiece.SelectedIndex]; var to = spare[PickStick.SelectedIndex].Place;
            _ = _vm.T.Job($"Rebuilding piece {i} on {to.Name}", (p, ct) => { Vault.Check(v, false, (i, to), p, ct); return $"Piece {i} of {v.Label} is now on {to.Name}."; });
        }, true);
    }
    void Reveal_(object? s, RoutedEventArgs e) { if (VaultOf(s) is { } v) try { Ask($"You found it: {v.Label}", Vault.ReadMessage(v), null, null); } catch (Exception x) { _vm.T.Say(x.Message, false); } }

    // ---- requirements ----
    async void ShowNeeds(object? s, RoutedEventArgs e)
    {
        try
        {
            var found = _demo ? [Needs.Windows(new(10, 0, 22631), true), Needs.Letters(5), Needs.Wsl("3.0.1", true)] : await Task.Run(Sticky.Windows.NeedsCheck.Run);
            found.Insert(1, new("Kingston's login software", NeedState.Ok, "Already on each DT5000. The app can work through Kingston's setup window on a new stick for you."));
            NeedsIntro.Text = found.Any(n => n.State == NeedState.Missing) ? "Something here needs attention." : found.Any(n => n.State == NeedState.Optional) ? "Everything needed for sticks, vaults, hunts and health checks is here. Arrays need one more thing." : "Nothing is missing. Arrays also need a small RAID tool inside Linux, which the Arrays page checks for.";
            NeedsList.ItemsSource = found.Select(n => new NeedRow(n)).ToList(); NeedsSheet.IsVisible = true; FocusSoon(NeedsClose);
        }
        catch (Exception x) { _vm.T.Say("Could not check this PC: " + x.Message, false); }
    }
    void CloseNeeds(object? s, RoutedEventArgs e) => NeedsSheet.IsVisible = false;
    async void CopyCommand(object? s, RoutedEventArgs e)
    {
        if (s is not Button b || b.DataContext is not NeedRow { Command: { } c } || Clipboard == null) return;
        try { await Clipboard.SetTextAsync(c); b.Content = "Copied"; } catch (Exception x) { b.Content = "Copy failed"; OnLog("Could not copy: " + x.Message); }
    }

    // ---- health ----
    async void CheckHealth(object? s, RoutedEventArgs e)
    {
        bool full = (s as Control)?.Tag == null; var rows = Chosen; if (rows.Count == 0) { _vm.T.Say("Tick the sticks you want to check.", false); return; }
        int bad = 0, done = 0;
        await _vm.T.Job("Starting", (p, ct) =>
        {
            foreach (var r in rows)
            {
                Avalonia.Threading.Dispatcher.UIThread.Post(() => _vm.T.Task_ = $"Checking {r.Name} ({done + 1} of {rows.Count}). Leave it plugged in.");
                var h = HealthCheck.Run(r.Place.Root, r.Place.FreeBytes, full, new Part(p, done, rows.Count), ct);
                _vm.T.SaveHealth(r.Place.Key, h); if (!h.Passed) { bad++; OnLog($"{r.Name} failed its health check: {h.BadBlocks} bad MB. {h.Error}"); } done++;
            }
            return bad == 0 ? $"{done} {(done == 1 ? "stick" : "sticks")} checked. No problems found." : throw new IOException($"{bad} of {done} sticks failed. Don't trust them with anything you need.");
        });
    }
    sealed class Part(IProgress<double> p, int i, int n) : IProgress<double> { public void Report(double v) => p.Report((i + v) / n); }
}
