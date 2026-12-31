using System.Diagnostics;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Sticky.Core;
namespace Sticky.UI;

/// <summary>Looking inside a vault, and changing what's there.</summary>
public partial class MainWindow
{
    List<SourceItem> _inside = new(); Guid _insideOf; VaultEdit? _edit; bool _adding;
    VaultCard? InsideCard => _vm.T.Vaults.FirstOrDefault(c => c.V.Id == _insideOf);
    bool Unsaved => InsideSheet.IsVisible && _edit is { Dirty: true };

    async void ShowInside(object? s, RoutedEventArgs e) { if (VaultOf(s) is { } v) await LookInside(v); }
    async void EditVault(object? s, RoutedEventArgs e) { if (VaultOf(s) is { } v && AllHere(v) && await LookInside(v)) StartEdit(); }
    void EditFromInside(object? s, RoutedEventArgs e) { if (InsideCard is { } c && AllHere(c.V)) StartEdit(); }

    /// <summary>Editing needs every stick. If one is missing, says which and why.</summary>
    bool AllHere(VaultInfo v)
    {
        if (v.Present == v.N) return true; int gone = v.N - v.Present; var where = _vm.T.Vaults.FirstOrDefault(c => c.V.Id == v.Id)?.Where ?? "";
        var why = $"To change {v.Label}, plug in and unlock all {v.N} of its sticks. {gone} {(gone == 1 ? "is" : "are")} missing. Otherwise the missing {(gone == 1 ? "stick" : "sticks")} would keep a piece of the old version. If one is lost, use Replace missing stick first.";
        if (InsideSheet.IsVisible) InsideNote.Text = why; else _vm.T.Say(why, false); return false;
    }

    async Task<bool> LookInside(VaultInfo v)
    {
        List<SourceItem> found = new();
        // The file names are shown on screen only: they never go into the log.
        if (!await _vm.T.Job($"Reading the list for {v.Label}", (p, ct) => { found = Vault.List(v, p, ct); return ""; })) return false;
        if (_vm.T.Vaults.FirstOrDefault(c => c.V.Id == v.Id) is not { CanOpen: true }) return false;
        _inside = found; _insideOf = v.Id; _edit = null; int files = found.Count(i => !i.IsFolder), folders = found.Count - files;
        InsideTitle.Text = v.Label; InsideCount.Text = $"{files} {(files == 1 ? "file" : "files")}, {folders} {(folders == 1 ? "folder" : "folders")}, {VaultCard.Size(found.Sum(i => i.Size))}. This closes if too few sticks are left.";
        InsideFind.Text = ""; InsideNote.Text = InsideHelp; LayInside(); InsideSheet.IsVisible = true; FocusSoon(InsideFind); return true;
    }
    void StartEdit()
    {
        if (_edit != null) return; _edit = new(InsideCard!.Label, _inside); InsideName.Text = _edit.Label; _opened.Close(_insideOf); LayInside(); FocusSoon(InsideList);
    }
    void LayInside()
    {
        bool ed = _edit != null; InsideCount.IsVisible = InsideView.IsVisible = InsideNote.IsVisible = !ed; InsideEditHead.IsVisible = InsideEdit.IsVisible = InsideUndo.IsVisible = ed; InsideTitle.Text = ed ? "Edit vault" : InsideCard?.Label;
        FilterInside(null, null);
    }
    void FilterInside(object? s, TextChangedEventArgs? e)
    {
        var q = (InsideFind.Text ?? "").Trim(); var scroll = InsideList.Scroll?.Offset ?? default; bool here = InsideCard is { CanOpen: true };
        IEnumerable<Entry> all = _edit?.Entries ?? (IEnumerable<Entry>)_inside.Select(i => new Entry(i, i.Name, i.Name));
        // Names inside a vault are hidden while too few of its sticks are here. The changes themselves are kept.
        InsideList.ItemsSource = !here ? null : all.Where(i => q == "" || i.Name.Contains(q, StringComparison.OrdinalIgnoreCase)).Select(i => new InsideRow(i, _edit != null)).ToList();
        InsideEmpty.IsVisible = !here; InsideEmpty.Text = "Plug this vault's sticks back in to carry on. Your changes are kept."; InsideTools.IsVisible = here && _edit != null; FitInside(null, null); ShowInto();
        if (scroll != default) Dispatcher.UIThread.Post(() => { if (InsideList.Scroll is { } v) v.Offset = scroll; }, DispatcherPriority.Loaded);
        DescribeEdit();
    }
    /// <summary>The list is as tall as its rows, and the drop area takes what's left, so it is always in view.</summary>
    void FitInside(object? s, SizeChangedEventArgs? e) => InsideList.MaxHeight = Math.Max(60, InsideFrame.Bounds.Height - (_edit != null ? 100 : 2));
    string Into => Picked is [var one] && !one.Removed ? one.IsFolder ? one.Name : one.Parent : "";
    void ShowInto() { EditZoneText.Text = "Drop files or folders here"; EditZoneSub.Text = Into == "" ? "or click to choose them from this PC" : $"or click to choose them. They'll go in {InsideRow.Show(Into)}"; }
    void DescribeEdit()
    {
        if (_edit is not { } ed) return; InsideUndo.IsEnabled = ed.CanUndo; InsideSummary.Text = ed.Summary; string? stop = null; var card = InsideCard;
        var rows = card == null ? [] : _vm.T.Rows.Where(r => card.V.Pieces.Any(p => p.Place.Key == r.Place.Key)).ToList(); long need = Vault.PieceSize(ed.Length, card?.V.K ?? 2) + (1 << 20);
        if (card == null || card.V.Present < card.V.N) stop = card == null ? "This vault's sticks are not plugged in." : $"Plug in and unlock every stick to save. {card.V.N - card.V.Present} of {card.V.N} missing.";
        else if (ed.Label.Trim() == "") stop = "Give the vault a name.";
        else if (ed.Final.All(x => x.IsFolder)) stop = "A vault needs at least one file. To get rid of it, close this and use More > Delete this vault.";
        else if (rows.Where(r => r.Place.FreeBytes < need).OrderBy(r => r.Place.FreeBytes).FirstOrDefault() is { } small) stop = $"{small.Name} needs {VaultCard.Size(need - small.Place.FreeBytes)} more free space. Saving keeps the old version until the new one is checked.";
        InsideProblem.Text = stop; InsideProblem.IsVisible = stop != null && (ed.Dirty || card == null || card.V.Present < card.V.N); InsideNeeds.IsVisible = ed.Dirty && stop == null;
        InsideNeeds.Text = $"Saving uses about {VaultCard.Size(need)} of free space on each stick until it finishes. Files you add stay on this PC too."; InsideSave.IsEnabled = ed.Dirty && stop == null && !_adding;
    }

    void CloseInside(object? s, RoutedEventArgs? e)
    {
        if (Unsaved) { Ask("Discard your changes?", $"{_edit!.Summary} Nothing has been saved, so the vault will stay as it was.", "Discard changes", () => { _edit = null; CloseInside(null, null); }, danger: true, no: "Keep editing"); return; }
        InsideSheet.IsVisible = false; _inside = new(); _edit = null; InsideList.ItemsSource = null; InsideFind.Text = "";
    }

    // ---- changes ----
    List<Entry> Picked => InsideList.SelectedItems?.OfType<InsideRow>().Select(r => r.Entry).ToList() ?? [];
    void EditName(object? s, TextChangedEventArgs e) { if (_edit != null) { _edit.Label = InsideName.Text ?? ""; DescribeEdit(); } }
    void UndoEdit(object? s, RoutedEventArgs? e) { _edit?.Undo(); FilterInside(null, null); }
    void RowButton(object? s, RoutedEventArgs e) { if ((s as Control)?.DataContext is not InsideRow r || _edit is not { } ed) return; if (r.Entry.Removed) ed.PutBack(r.Entry); else ed.Remove([r.Entry]); FilterInside(null, null); }
    async void EditAddFiles(object? s, RoutedEventArgs e) => await EditPick(false);
    async void EditAddFolder(object? s, RoutedEventArgs e) => await EditPick(true);
    async Task EditPick(bool folder)
    {
        var into = Into; var place = into == "" ? "the vault" : InsideRow.Show(into);
        try { await EditAdd(_demo ? [Demo.Extra()] : await Pick(folder, folder ? $"Choose a folder to copy into {place}" : $"Choose files to copy into {place}"), into); } catch (Exception x) { EditTrouble(x.Message); }
    }
    void EditTrouble(string t) { InsideProblem.Text = t; InsideProblem.IsVisible = true; InsideNeeds.IsVisible = false; }
    async Task EditAdd(List<string> paths, string into)
    {
        if (paths.Count == 0 || _edit is not { } ed || _adding) return; _adding = true; InsideSave.IsEnabled = false; InsideSummary.Text = "Counting files…";
        List<SourceItem> items; List<string> skipped;
        try
        {
            if (InsideCard is { } card && paths.FirstOrDefault(p => card.V.Pieces.Any(x => Path.GetFullPath(p).StartsWith(Path.Combine(x.Place.Root, Vault.Folder), StringComparison.OrdinalIgnoreCase))) != null) throw new IOException("Those are the vault's own pieces, so they weren't added.");
            (items, skipped) = await Task.Run(() => Archive.Collect(paths));
        }
        catch (Exception x) { _adding = false; DescribeEdit(); EditTrouble("Those can't all be read, so nothing was added: " + x.Message); return; }
        _adding = false; if (_edit != ed) return; var clash = ed.Clashes(items, into);
        void Go(bool replace) { ed.Add(items, into, replace); InsideFind.Text = ""; FilterInside(null, null); if (skipped.Count > 0) EditTrouble($"{skipped.Count} {(skipped.Count == 1 ? "shortcut to another folder was" : "shortcuts to other folders were")} left out."); }
        if (clash.Count == 0) { Go(true); return; }
        DescribeEdit();
        Ask(clash.Count == 1 ? $"Replace {clash[0][(clash[0].LastIndexOf('/') + 1)..]}?" : $"Replace {clash.Count} files?", $"{(clash.Count == 1 ? "A file with that name is" : "Files with those names are")} already in the vault:\n\n{Some(clash)}\n\nThe old {(clash.Count == 1 ? "one goes" : "ones go")} for good when you save. You can undo it until then.", clash.Count == 1 ? "Replace it" : "Replace them", () => Go(true), alt: "Keep both", altGo: () => Go(false));
    }
    static string Some(IReadOnlyList<string> names) => string.Join("\n", names.Take(6).Select(InsideRow.Show)) + (names.Count > 6 ? $"\nand {names.Count - 6} more" : "");

    void SaveEdit(object? s, RoutedEventArgs e)
    {
        if (_edit is not { Dirty: true } ed || !InsideSave.IsEnabled) return;
        var gone = ed.Entries.Where(x => x.Removed && !x.IsFolder).Select(x => x.Name).Concat(ed.Entries.Where(x => x.Old != null).Select(x => x.Old!.Name + " (replaced)")).ToList();
        if (gone.Count == 0) { _ = Save(); return; }
        Ask($"Save and lose {gone.Count} old {(gone.Count == 1 ? "file" : "files")}?", $"{(gone.Count == 1 ? "This will be" : "These will be")} gone from the vault for good:\n\n{Some(gone)}\n\nYou can't undo this after saving.", "Save changes", () => _ = Save(), danger: true, no: "Keep editing");
    }
    async Task Save()
    {
        if (_edit is not { } ed || InsideCard is not { } card) return; var v = card.V; var inside = _inside; var of = _insideOf; var final = ed.Final; var places = _vm.T.Rows.Select(r => r.Place).ToList(); string? warning = null; string note = ""; var label = ed.Label.Trim(); _safe.Hide("vault", label);
        InsideSheet.IsVisible = false; _edit = null; InsideList.ItemsSource = null; // the page underneath shows the progress bar
        bool ok = await _vm.T.Job($"Saving {label}. Leave the sticks plugged in.", (p, ct) =>
        {
            try { (var n, warning) = Vault.Edit(v, label, final, places, p, ct); _vm.T.Forget(v.Id); return warning == null ? $"{label} is saved and checked on {n.N} sticks. {ed.Summary}" : $"{label}: {warning}"; }
            catch (OperationCanceledException) { note = "Saving was cancelled. The vault is as it was, and your changes are still here."; throw; }
            catch (Exception x) { note = $"The vault is as it was, and your changes are still here. {x.Message}"; throw; }
        });
        if (ok) { if (warning != null) _vm.T.Say($"{label}: {warning}", false); return; }
        // Nothing was lost: put the changes back on screen with the reason.
        _vm.T.Say(""); _inside = inside; _insideOf = of; _edit = ed; InsideName.Text = ed.Label; LayInside(); InsideSheet.IsVisible = true; EditTrouble(note);
    }

    // ---- opening one file ----
    OpenedFiles _opened = null!;
    void OpenInside(object? s, TappedEventArgs e) { if (_edit == null && (s as Control)?.DataContext is InsideRow r) _ = OpenOne(r); }
    void InsideKey(object? s, KeyEventArgs e)
    {
        if (_edit == null) { if (e.Key == Key.Enter && InsideList.SelectedItem is InsideRow r) { e.Handled = true; _ = OpenOne(r); } return; }
        if (e.Key == Key.Delete && Picked.Count > 0) { e.Handled = true; _edit.Remove(Picked); FilterInside(null, null); }
    }
    const string InsideHelp = "Click a file to open a temporary, read-only copy. To change what's in the vault, click Edit or drop files here.";
    async Task OpenOne(InsideRow row)
    {
        if (row.Item.IsFolder || _vm.T.Busy) return; var file = row.Item.Name[(row.Item.Name.LastIndexOf('/') + 1)..];
        if (OpenedFiles.WouldRun(file)) { InsideNote.Text = "Programs and scripts can't be opened from here. Use Save copies to this PC instead."; return; }
        if (InsideCard is not { CanOpen: true } card) return;
        InsideNote.Text = $"Opening {row.Name}…"; string? path = null; string why = "";
        bool ok = await _vm.T.Job($"Opening a file from {card.Label}", (p, ct) =>
        {
            try { path = Vault.Extract(card.V, row.Item.Name, _opened.NewFolder(card.V.Id), p, ct); File.SetAttributes(path, FileAttributes.ReadOnly); return $"{card.Label}: one file opened."; }
            catch (Exception x) when (x is not OperationCanceledException) { why = x.Message; throw new IOException("The file couldn't be opened from the vault: " + x.Message.Replace(file, "(file)")); }
        });
        if (!InsideSheet.IsVisible) return;
        if (!ok) { InsideNote.Text = why == "" ? InsideHelp : why; return; }
        Release(); // let the program that opens the file come to the front
        try { if (!_demo) Process.Start(new ProcessStartInfo(path!) { UseShellExecute = true })?.Dispose(); InsideNote.Text = $"{row.Name} opened. " + InsideHelp; }
        catch (System.ComponentModel.Win32Exception) { InsideNote.Text = $"Windows has no program set up to open {row.Name}. Use Save copies to this PC instead."; }
    }
    void HideInsideIfLocked()
    {
        bool Ready(Guid id) => _vm.T.Vaults.Any(c => c.V.Id == id && c.CanOpen);
        if (InsideSheet.IsVisible && _edit != null) { if (_edit.Dirty) FilterInside(null, null); else if (Ready(_insideOf)) DescribeEdit(); else { CloseInside(null, null); _vm.T.Say("The list closed because too few of this vault's sticks are plugged in.", false); } }
        else if (InsideSheet.IsVisible && !Ready(_insideOf)) { CloseInside(null, null); _vm.T.Say("The list closed because too few of this vault's sticks are plugged in.", false); }
        foreach (var id in _opened.Vaults) if (!Ready(id)) _ = CloseOpened(id);
        async Task CloseOpened(Guid id)
        {
            for (int i = 0; !_opened.Close(id); i++) { if (i == 3) _vm.T.Say("A file from this vault is still open in another program. Close it and the temporary copy will be deleted.", false); await Task.Delay(2000); if (Ready(id)) return; }
        }
    }

    // ---- drag and drop ----
    List<Entry> _drag = new(), _pickedBefore = new(); Point _pressed, _pointer; InsideRow? _pressedRow; long _lastOver; InsideRow? _target; bool _aiming;
    void SetUpDrop()
    {
        InsideList.SelectionChanged += (_, _) => { if (_edit != null) ShowInto(); };
        InsideList.AddHandler(PointerPressedEvent, (_, e) =>
        {
            _pressedRow = _edit != null && e.GetCurrentPoint(InsideList).Properties.IsLeftButtonPressed && (e.Source as Visual)?.FindAncestorOfType<Button>(true) == null ? Under<InsideRow>(e.Source) : null; _pressed = e.GetPosition(this); _pickedBefore = Picked;
        }, RoutingStrategies.Tunnel);
        InsideList.AddHandler(PointerMovedEvent, (_, e) =>
        {
            _pointer = e.GetPosition(this); if (_drag.Count > 0) { e.Handled = true; AimRows(); return; }
            if (_pressedRow is not { } r || _edit == null) return; if (!e.GetCurrentPoint(InsideList).Properties.IsLeftButtonPressed) { _pressedRow = null; return; }
            var d = e.GetPosition(this) - _pressed; if (Math.Abs(d.X) + Math.Abs(d.Y) < 8 || r.Entry.Removed) return; _pressedRow = null;
            _drag = _pickedBefore.Count > 1 && _pickedBefore.Contains(r.Entry) ? _pickedBefore : [r.Entry]; e.Handled = true; _ = Dragging();
        }, RoutingStrategies.Tunnel);
        InsideList.AddHandler(PointerReleasedEvent, async (_, e) =>
        {
            _pressedRow = null; if (_drag.Count == 0) return; _pointer = e.GetPosition(this); e.Handled = true; var go = PlanRows(out string? _, out InsideRow? _); _drag = new(); Aim(null, null); if (go != null) await go();
        }, RoutingStrategies.Tunnel);
        InsideList.AddHandler(PointerCaptureLostEvent, (_, _) => { _pressedRow = null; if (_drag.Count > 0) { _drag = new(); Aim(null, null); } }, RoutingStrategies.Bubble | RoutingStrategies.Direct, true);
        AddHandler(KeyDownEvent, (_, e) => { if (_drag.Count > 0 && e.Key == Key.Escape) { _drag = new(); Aim(null, null); e.Handled = true; } }, RoutingStrategies.Tunnel);
        AddHandler(DragDrop.DragOverEvent, (_, e) => { if (_demo) { e.DragEffects = DragDropEffects.None; Aim("The simulation doesn't use real files. Click Add files for made-up ones", null); e.Handled = true; return; } e.DragEffects = Plan(e, out var hint, out var row) == null ? DragDropEffects.None : DragDropEffects.Copy; Aim(hint, row); e.Handled = true; });
        AddHandler(DragDrop.DropEvent, async (_, e) => { if (_demo) { Aim(null, null); e.Handled = true; return; } var go = Plan(e, out string? _, out InsideRow? _); Aim(null, null); e.Handled = true; if (go != null) try { await go(); } catch (Exception x) { _vm.T.Say(x.Message, false); } });
    }
    // Moving rows is followed with the mouse alone. Windows' own drag system is only for files from outside.
    Func<Task>? PlanRows(out string? hint, out InsideRow? row) => Plan(null, this.InputHitTest(_pointer), out hint, out row);
    void AimRows() { PlanRows(out var hint, out var row); Aim(hint, row); }
    /// <summary>While rows are being dragged: scrolls near the top and bottom of the list, and keeps the hint up.</summary>
    async Task Dragging()
    {
        var mine = _drag; AimRows();
        while (_drag == mine && mine.Count > 0)
        {
            await Task.Delay(50); if (_drag != mine) return; if (this.TranslatePoint(_pointer, InsideList) is not { } at || InsideList.Scroll is not { } v) continue;
            double by = at.Y < 0 || at.Y > InsideList.Bounds.Height ? 0 : at.Y < 28 ? -16 : at.Y > InsideList.Bounds.Height - 28 ? 16 : 0; if (by != 0) v.Offset = v.Offset.WithY(Math.Clamp(v.Offset.Y + by, 0, Math.Max(0, v.Extent.Height - v.Viewport.Height)));
            AimRows();
        }
    }
    static T? Under<T>(object? source) where T : class { for (var c = source as Visual; c != null; c = c.GetVisualParent()) if ((c as Control)?.DataContext is T t) return t; return null; }

    /// <summary>What a drop here would do, in words, or null if it would do nothing.</summary>
    Func<Task>? Plan(DragEventArgs e, out string? hint, out InsideRow? row) => Plan(e.DataTransfer, e.Source, out hint, out row);
    Func<Task>? Plan(IDataTransfer? from, object? source, out string? hint, out InsideRow? row)
    {
        hint = null; row = null; if (!_vm.T.Idle || AskSheet.IsVisible || _adding) return null; bool files = from?.Contains(DataFormat.File) == true, rows = from == null && _drag.Count > 0; if (!files && !rows) return null;
        List<string> Paths() => (from!.TryGetFiles() ?? []).Select(f => f.TryGetLocalPath()).OfType<string>().ToList();
        if (InsideSheet.IsVisible)
        {
            if (InsideCard is not { } card || !card.CanOpen) return null; bool zone = (source as Visual)?.FindAncestorOfType<Button>(true) == EditZone; var at = Under<InsideRow>(source); var into = zone && files ? Into : at == null || at.Entry.Removed ? "" : at.Entry.IsFolder ? at.Entry.Name : at.Entry.Parent; if (into != "") row = (InsideList.ItemsSource as IEnumerable<InsideRow>)?.FirstOrDefault(r => r.Entry.IsFolder && !r.Entry.Removed && r.Entry.Name == into);
            var place = into == "" ? card.Label : InsideRow.Show(into);
            if (rows) { if (_edit is not { } ed || (source as Visual)?.FindAncestorOfType<ListBox>(true) != InsideList && !zone || !ed.CanMove(_drag, into)) { row = null; return null; } hint = into == "" ? "Move out of any folder" : $"Move into {place}"; var what = _drag; return () => { ed.Move(what, into); FilterInside(null, null); return Task.CompletedTask; }; }
            if (_edit == null && card.V.Present < card.V.N) { hint = "Plug in every stick to add files"; return null; }
            hint = $"Add to {place}"; return () => { if (_edit == null) StartEdit(); return EditAdd(Paths(), into); };
        }
        if (rows) return null;
        if (MakeSheet.IsVisible) { if (_hunt) return null; hint = "Add to the new vault"; return () => { var p = Paths(); return Add(() => Task.FromResult(p), true); }; }
        if (TabVaults.IsChecked != true || Sheets.Any(s => s.IsVisible)) return null;
        if (Under<VaultCard>(source) is { } c)
        {
            if (c.V.Present < c.V.N) { hint = $"Plug in every stick to add to {c.Label}"; return null; }
            hint = $"Add to {c.Label}"; return async () => { var p = Paths(); if (await LookInside(c.V)) { StartEdit(); await EditAdd(p, ""); } };
        }
        if (!_vm.T.EnoughSticks) { hint = "Unlock at least two sticks first"; return null; }
        hint = "Make a new vault"; return () => { var p = Paths(); StartMake(false); return Add(() => Task.FromResult(p), true); };
    }
    /// <summary>Shows what a drop would do. Hides itself when the drag stops or leaves.</summary>
    void Aim(string? hint, InsideRow? row)
    {
        if (_target != row) { if (_target != null) _target.Aimed = false; _target = row; if (row != null) row.Aimed = true; }
        // Where there is a drop area on screen it says what will happen. Elsewhere a label at the bottom does.
        _aiming = hint != null; bool make = MakeSheet.IsVisible, edit = InsideSheet.IsVisible && _edit != null, page = !make && !InsideSheet.IsVisible && PageZone.IsEffectivelyVisible;
        MakeZone.Classes.Set("aimed", _aiming && make); EditZone.Classes.Set("aimed", _aiming && edit); PageZone.Classes.Set("aimed", _aiming && page);
        MakeZoneText.Text = _aiming ? "Let go to add them" : ZoneRest; PageZoneText.Text = _aiming ? "Let go to make a vault" : "Drop files here to make a vault"; if (edit) { if (_aiming) { EditZoneText.Text = hint; EditZoneSub.Text = "Let go to do this"; } else ShowInto(); }
        DropHint.IsVisible = _aiming && !make && !edit && !page; DropText.Text = hint; if (!_aiming) return;
        bool idle = _lastOver == 0; _lastOver = Environment.TickCount64; if (idle) _ = Fade();
        async Task Fade() { while (_aiming && Environment.TickCount64 - _lastOver < 700) await Task.Delay(150); _lastOver = 0; Aim(null, null); }
    }
}
