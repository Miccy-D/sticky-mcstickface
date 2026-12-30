using System.Diagnostics;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using Sticky.Core;
namespace Sticky.UI;

public partial class MainWindow
{
    static ArrayCard? ArrayOf(object? s) => (s as Control)?.DataContext as ArrayCard;
    void SaidGo(object? s, RoutedEventArgs e) => _vm.T.SaidGo();

    // ---- setting up ----
    async void CheckLinux(object? s, RoutedEventArgs e) => await _vm.A.Check(true);
    void AskInstall(object? s, RoutedEventArgs e) => Ask("Add the RAID tool to Ubuntu?", "This downloads a small, standard Linux program called mdadm from Ubuntu's own package store. You won't need your Ubuntu password.", "Add it", () => _ = _vm.A.Install());

    // ---- making one ----
    ArrayKind _kind = ArrayKind.All[0]; bool _choseKind; List<long> _sizes = new(); long _size;
    void NewArray(object? s, RoutedEventArgs e)
    {
        ArrayName.Text = ""; ArrayError.IsVisible = false; _choseKind = false; _size = 0; int n = 0; foreach (var r in _vm.T.Rows) r.On = n++ < 5;
        if (ArrayKinds.Children.Count == 0) foreach (var k in ArrayKind.All)
        {
            var b = new RadioButton { GroupName = "kinds", Tag = k, Padding = new(8, 4), Content = new StackPanel { Children = { new TextBlock { Text = $"{k.Name} ({k.Raid})", FontWeight = FontWeight.SemiBold }, new TextBlock { FontSize = 13, TextWrapping = TextWrapping.Wrap, Classes = { "dim" } } } } };
            b.IsCheckedChanged += (_, _) => { if (b.IsChecked == true && _kind != k) { _kind = k; if (ArraySheet.IsVisible && !_settingKind) _choseKind = true; DescribeArray(); } }; ArrayKinds.Children.Add(b);
        }
        ArraySheet.IsVisible = true; DescribeArray(); FocusSoon(ArrayName);
    }
    void CloseArraySheet(object? s, RoutedEventArgs e) { ArraySheet.IsVisible = false; foreach (var r in _vm.T.Rows) r.On = false; }
    bool _settingKind, _settingSize;
    void DescribeArray()
    {
        if (!ArraySheet.IsVisible || _settingKind) return; var rows = Chosen; int n = rows.Count;
        bool Fits(ArrayKind k) => n >= k.Min && _vm.A.Supports(k.Level);
        if (!_choseKind || !Fits(_kind)) { _settingKind = true; _kind = ArrayKind.All.FirstOrDefault(Fits) ?? _kind; _settingKind = false; }
        _settingKind = true;
        foreach (RadioButton b in ArrayKinds.Children)
        {
            var k = (ArrayKind)b.Tag!; b.IsEnabled = Fits(k); b.IsChecked = k == _kind; ((TextBlock)((StackPanel)b.Content!).Children[1]).Text = !_vm.A.Supports(k.Level) ? "This version of WSL doesn't support it." : n < k.Min ? $"Needs at least {k.Min} sticks." : k.Blurb;
        }
        _settingKind = false;
        long room = n == 0 ? 0 : rows.Min(r => r.Place.FreeBytes) - ArrayFiles.Reserve; room = Math.Min(room >> 20 << 20, ArrayFiles.MaxPiece);
        var sizes = new long[] { 64, 128, 256, 512, 1024, 1536, 2048 }.Select(m => m << 20).Where(b => b <= room).ToList(); if (room >= ArrayFiles.MinPiece && !sizes.Contains(room)) sizes.Add(room);
        if (!sizes.SequenceEqual(_sizes))
        {
            _settingSize = true; _sizes = sizes; ArraySize.ItemsSource = sizes.Select(b => VaultCard.Size(b) + (b == room ? " (all that fits)" : "")).ToList();
            int at = sizes.FindLastIndex(b => b <= (_size == 0 ? 256L << 20 : _size)); ArraySize.SelectedIndex = at; _settingSize = false;
        }
        long piece = ArraySize.SelectedIndex is >= 0 and var x && x < _sizes.Count ? _sizes[x] : 0;
        if (n < 2) { ArraySummary.Text = "Choose at least two sticks."; return; }
        if (piece == 0) { ArraySummary.Text = "One of these sticks doesn't have room. Each needs at least 80 MB free."; return; }
        int lose = _kind.CanLose(n); var slow = rows.All(r => r.WriteMBs > 0) ? piece / 1e6 / rows.Min(r => r.WriteMBs) : 0;
        ArraySummary.Text = $"You get about {VaultCard.Size(_kind.Usable(n, piece))}. " + (lose == 0 ? "Lose any one stick and everything on it is gone." : $"You can lose {lose} of the {n} sticks and keep your files.") + (slow > 0 ? $" Going by the last health checks, it takes at least {(slow < 90 ? $"{Math.Max(10, Math.Round(slow / 10) * 10)} seconds" : $"{Math.Ceiling(slow / 60)} minutes")} to make." : " Making it can take several minutes.");
    }
    void ArraySizeChanged(object? s, SelectionChangedEventArgs e) { if (_settingSize || ArraySize.SelectedIndex < 0 || ArraySize.SelectedIndex >= _sizes.Count) return; _size = _sizes[ArraySize.SelectedIndex]; DescribeArray(); }
    async void MakeArray(object? s, RoutedEventArgs e)
    {
        void No(string t) { ArrayError.Text = t; ArrayError.IsVisible = true; }
        var name = (ArrayName.Text ?? "").Trim(); var places = Chosen.Select(r => r.Place).ToList(); if (name == "") { No("Give it a name."); return; }
        if (places.Count < _kind.Min || places.Count > ArrayFiles.MaxSticks) { No($"{_kind.Name} needs {_kind.Min} to {ArrayFiles.MaxSticks} sticks."); return; }
        if (ArraySize.SelectedIndex < 0) { No("One of these sticks doesn't have room."); return; }
        var kind = _kind; long piece = _sizes[ArraySize.SelectedIndex]; CloseArraySheet(s, e);
        if (await _vm.A.Create(name, kind, places, piece) is { } c) OfferFolder(c);
    }
    void OfferFolder(ArrayCard c) => _vm.T.Offer("Open folder", () => _ = OpenFolder(c));

    // ---- using them ----
    async void StartArray(object? s, RoutedEventArgs e)
    {
        if (ArrayOf(s) is not { } c) return;
        async Task Go(bool force)
        {
            var r = await _vm.A.Start(c, force); if (r == "ok") OfferFolder(c);
            if (r == "stale") Ask($"Recover {c.Label}?", "Its pieces don't agree, usually because sticks were pulled out while it was running. The app can bring it back using the newest pieces, but anything saved around the time it stopped may be lost.\n\nIf one of its sticks isn't plugged in, cancel and plug that in first.", "Recover it", () => _ = Go(true));
        }
        await Go(false);
    }
    async void StopArray(object? s, RoutedEventArgs e) { if (ArrayOf(s) is { } c) await StopAndAsk(c); }
    async Task StopAndAsk(ArrayCard c)
    {
        if (await _vm.A.Stop(c) || !c.Running || _vm.T.Said.Contains("still open") == false) return;
        Ask($"Stop {c.Label} anyway?", "A file or folder on it is still open. Close any windows showing it, then try again. If you stop it anyway, unsaved changes in other programs will be lost.", "Stop anyway", () => _ = _vm.A.Stop(c, true), danger: true);
    }
    async void OpenArray(object? s, RoutedEventArgs e) { if (ArrayOf(s) is { } c) await OpenFolder(c); }
    async Task OpenFolder(ArrayCard c)
    {
        if (!c.Running) { _vm.T.Say($"{c.Label} isn't running. Click Start first.", false); return; }
        var f = c.Folder; if (_demo) { _vm.T.Say("In demo mode there is no real folder to open."); return; }
        var there = await Task.Run(() => new[] { f, f.Replace(@"\\wsl.localhost\", @"\\wsl$\") }.FirstOrDefault(Directory.Exists));
        if (there == null) { _vm.T.Say($"{c.Label} is running, but File Explorer can't see {f}. Click Report a problem so this can be looked into.", false); OnLog("Not visible to Windows: " + f); return; }
        Release(); try { Process.Start(new ProcessStartInfo("explorer.exe", [there]))?.Dispose(); } catch (Exception x) { _vm.T.Say(x.Message, false); }
    }
    async void VerifyArray(object? s, RoutedEventArgs e) { if (ArrayOf(s) is { } c) await _vm.A.Verify(c); }
    async void RepairArray(object? s, RoutedEventArgs e) { if (ArrayOf(s) is { } c) await _vm.A.Repair(c); }
    void AskDeleteArray(object? s, RoutedEventArgs e)
    {
        if (ArrayOf(s) is not { } c) return; int here = c.Info.Pieces.Count, left = c.Info.N - here;
        if (here == 0) { _vm.T.Say($"None of the sticks holding {c.Label} are plugged in and unlocked, so there is nothing to delete yet.", false); return; }
        Ask($"Delete {c.Label}?", $"This deletes the array and every file saved on it, from: {string.Join(", ", c.Info.Pieces.Select(p => p.Place.Name))}." + (left > 0 ? $"\n\n{left} of its {c.Info.N} pieces {(left == 1 ? "isn't" : "aren't")} plugged in and will be left. " + (left >= c.Info.Kind.Needed(c.Info.N) ? "What's left can still start it." : "What's left won't be enough to start it.") : "") + "\n\nVaults, treasure hunts and your other files are left alone.", "Delete", () => _ = _vm.A.Delete(c), danger: true);
    }

    // ---- saving copies of a vault ----
    VaultInfo? _restore; string? _restoreTo;
    void AskRestore(object? s, RoutedEventArgs e) { if (VaultOf(s) is { } v) ShowRestore(v); }
    void RestoreFromInside(object? s, RoutedEventArgs e) { var v = _vm.T.Vaults.FirstOrDefault(c => c.V.Id == _insideOf)?.V; CloseInside(null, null); if (v != null) ShowRestore(v); }
    void ShowRestore(VaultInfo v)
    {
        _restore = v; if (_restoreTo == null || !Directory.Exists(_restoreTo)) _restoreTo = _demo ? Demo.Temp : Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
        RestoreTitle.Text = $"Save copies from {v.Label}"; DescribeRestore(); RestoreSheet.IsVisible = true; FocusSoon(RestoreGo);
    }
    void DescribeRestore()
    {
        RestorePath.Text = _demo ? @"C:\Users\You\Documents" : _restoreTo; long free = -1; try { free = new DriveInfo(Path.GetPathRoot(_restoreTo!)!).AvailableFreeSpace; } catch (Exception x) when (x is IOException or ArgumentException or UnauthorizedAccessException) { }
        bool room = free < 0 || free > _restore!.Length; RestoreSpace.Text = room ? $"In a new folder named after the vault. Needs {VaultCard.Size(_restore!.Length)}." : $"There isn't room there. It needs {VaultCard.Size(_restore!.Length)}.";
        RestoreSpace.Foreground = Brush.Parse(room ? "#9BA5B3" : "#FF8F8F"); RestoreGo.IsEnabled = room;
    }
    async void ChangeRestore(object? s, RoutedEventArgs e)
    {
        try { if ((await StorageProvider.OpenFolderPickerAsync(new() { Title = "Choose where to save the copies" })).FirstOrDefault()?.TryGetLocalPath() is { } f) { _restoreTo = f; DescribeRestore(); } }
        catch (Exception x) { _vm.T.Say(x.Message, false); }
    }
    void CloseRestore(object? s, RoutedEventArgs? e) => RestoreSheet.IsVisible = false;
    async void Restore(object? s, RoutedEventArgs e)
    {
        CloseRestore(s, e); if (_restore is not { } v || _restoreTo is not { } to) return; string? made = null;
        bool ok = await _vm.T.Job($"Saving copies from {v.Label}", (p, ct) =>
        {
            Directory.CreateDirectory(to); var r = Vault.Open(v, to, p, ct); made = r.Folder;
            return $"{r.Files} {(r.Files == 1 ? "file" : "files")} from {v.Label} saved in {(_demo ? @"C:\Users\You\Documents\" + Path.GetFileName(r.Folder) : r.Folder)}. These copies are not encrypted." + (r.Damaged.Count > 0 ? $" Damage was found on piece {string.Join(" and ", r.Damaged)}, so run Check and repair." : "");
        });
        if (ok && made != null) _vm.T.Offer("Show in folder", () => { if (!_demo) try { Release(); Process.Start(new ProcessStartInfo(made) { UseShellExecute = true })?.Dispose(); } catch (Exception x) { _vm.T.Say(x.Message, false); } });
    }

    // ---- settings, help, keys, dropping files ----
    void OpenSettings(object? s, RoutedEventArgs e) { SettingsSheet.IsVisible = true; FocusSoon(SettingsClose); }
    void CloseSettings(object? s, RoutedEventArgs? e) => SettingsSheet.IsVisible = false;
    void PasswordFromSettings(object? s, RoutedEventArgs e) { CloseSettings(s, e); OpenPassword(s, e); }
    void NeedsFromSettings(object? s, RoutedEventArgs e) { CloseSettings(s, e); ShowNeeds(s, e); }
    void ToggleActivity(object? s, RoutedEventArgs e) { _activity = !_activity; LayOut(); }
    bool _activity = true;
    void LayOut()
    {
        ActivityList.IsVisible = _activity; LastEvent.IsVisible = !_activity; ActivityButton.Content = _activity ? "Hide" : "Show";
        Page.RowDefinitions[5].Height = new GridLength(!_activity ? 54 : Bounds.Height is > 0 and < 740 ? 92 : 150);
    }

    HelpWindow? _help;
    void ShowHelp(object? s, RoutedEventArgs? e)
    {
        var at = TabVaults.IsChecked == true ? "Vaults" : TabArrays.IsChecked == true ? "Arrays" : TabHunt.IsChecked == true ? "Treasure hunts" : TabHealth.IsChecked == true ? "Health checks" : "Start here";
        if (_help == null) { _help = new HelpWindow(); _help.Closed += (_, _) => _help = null; _help.Show(this); } else _help.Activate();
        _help.GoTo(at);
    }

    Control[] Sheets => [AskSheet, RestoreSheet, NeedsSheet, InsideSheet, ArraySheet, MakeSheet, PasswordSheet, SettingsSheet];
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e); if (e.Handled) return;
        if (e.Key == Key.F1) { e.Handled = true; ShowHelp(null, null); }
        if (e.Key == Key.Enter && PasswordSheet.IsVisible && (Pw1.IsFocused || Pw2.IsFocused)) { e.Handled = true; if (Pw1.IsFocused && (Pw2.Text ?? "") == "") Pw2.Focus(); else SavePassword(null, new()); }
        if (e.Key != Key.Escape || Sheets.FirstOrDefault(x => x.IsVisible) is not { } top) return; e.Handled = true; var none = new RoutedEventArgs();
        if (top == AskSheet) CloseAsk(null, none); else if (top == RestoreSheet) CloseRestore(null, null); else if (top == NeedsSheet) CloseNeeds(null, none); else if (top == InsideSheet) CloseInside(null, null);
        else if (top == ArraySheet) CloseArraySheet(null, none); else if (top == MakeSheet) CloseMake(null, none); else if (top == PasswordSheet) ClosePassword(null, none); else CloseSettings(null, null);
    }

    /// <summary>Files dropped on the Vaults page start a new vault; dropped on the form, they are added to it.</summary>
    void SetUpDrop()
    {
        bool Can(DragEventArgs e) => e.DataTransfer.Contains(DataFormat.File) && _vm.T.Idle && (MakeSheet.IsVisible ? !_hunt : TabVaults.IsChecked == true && _vm.T.EnoughSticks && Sheets.All(s => !s.IsVisible));
        AddHandler(DragDrop.DragOverEvent, (_, e) => { e.DragEffects = Can(e) ? DragDropEffects.Copy : DragDropEffects.None; e.Handled = true; });
        AddHandler(DragDrop.DropEvent, async (_, e) =>
        {
            if (!Can(e)) return; var files = (e.DataTransfer.TryGetFiles() ?? []).Select(f => f.TryGetLocalPath()).ToList(); if (!MakeSheet.IsVisible) StartMake(false);
            await Add(() => Task.FromResult<IEnumerable<string?>>(files));
        });
    }
}
