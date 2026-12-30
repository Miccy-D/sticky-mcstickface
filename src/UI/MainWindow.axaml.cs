using System.Diagnostics;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using Sticky.Core;
namespace Sticky.UI;

public partial class MainWindow : Window
{
    readonly StickManager _m = null!; readonly MainModel _vm = null!; readonly string? _logPath; readonly bool _demo;
    readonly CancellationTokenSource _stop = new();
    public MainWindow()
    {
        InitializeComponent();
        Title = "Sticky McStickface " + MainModel.AppVersion;
        // On short windows the activity list gives way to the page.
        SizeChanged += (_, _) => LayOut();
        // While a sheet is up, the page behind it must not take key presses.
        foreach (var sheet in Sheets) sheet.PropertyChanged += (_, e) => { if (e.Property == IsVisibleProperty) Page.IsEnabled = Sheets.All(x => !x.IsVisible); };
    }
    // A control that has just been shown can't take focus until it has been laid out.
    static void FocusSoon(Control c) => Dispatcher.UIThread.Post(() => c.Focus(), DispatcherPriority.Loaded);
    public MainWindow(StickManager m, string? logPath, bool demo) : this()
    {
        (_m, _logPath, _demo) = (m, logPath, demo);
        DataContext = _vm = new MainModel(m, demo ? Demo.Folder : i => i.DataRoot!, demo ? 400L << 20 : long.MaxValue, OnLog, demo ? new DemoArrays() : Sticky.Windows.WslHost.Create(OnLog));
        SetUpDrop(); TabArrays.IsCheckedChanged += (_, _) => { if (TabArrays.IsChecked == true) _ = _vm.A.Check(); };
        _vm.A.Changed = _vm.ShowHolds; _vm.Events.CollectionChanged += (_, _) => LastEvent.Text = _vm.Events.FirstOrDefault()?.Text;
        _vm.T.RowsChanged = Describe; _vm.T.VaultsChanged = () => { _vm.ShowHolds(); HideInsideIfLocked(); };
        _opened = new(demo ? Path.Combine(Demo.Temp, "opened") : Path.Combine(Path.GetDirectoryName(logPath!)!, "Opened")); _opened.CloseAll(); Closed += (_, _) => _opened.CloseAll();
        m.Changed += () => Dispatcher.UIThread.Post(HoldFront);
        if (demo) _vm.Notice = "Demo mode. These sticks are simulated and use a temporary folder.";
        if (demo) Closed += (_, _) => Demo.CleanUp();
        m.Log += OnLog;
        m.Changed += () => Dispatcher.UIThread.Post(_vm.Sync);
        Closing += (_, e) =>
        {
            // Let a running job tidy up its half-written files, and stop arrays cleanly, before the window goes.
            bool windowsClosing = e.CloseReason == WindowCloseReason.OSShutdown;
            if (!windowsClosing && !_left && (_vm.T.Busy || _vm.A.AnyRunning)) { e.Cancel = true; _vm.T.Cancel(); if (!_leaving) { _leaving = true; _ = LeaveWhenIdle(); } return; }
            _stop.Cancel(); if (windowsClosing) Task.Run(_vm.A.Host.Close).Wait(4000);
        };
        Opened += (_, _) => { _ = Task.Run(WatchLoop); _ = Task.Run(UnlockLoop); if (!m.HasPassword) OpenPassword(null, new()); };
    }

    bool _leaving;
    bool _left;
    async Task LeaveWhenIdle()
    {
        while (_vm.T.Busy) await Task.Delay(150);
        foreach (var c in _vm.A.List.Where(c => c.Running).ToList())
            if (!await _vm.A.Stop(c) && c.Running)
            {
                _leaving = false; Ask($"{c.Label} is still in use", "A file or folder on it is still open. Close any windows showing it, then close this app again. If you close now, unsaved changes in other programs will be lost.", "Close anyway", () => { _leaving = true; _ = Force(); }, danger: true); return;
            }
        _left = true; Close();
        async Task Force() { foreach (var c in _vm.A.List.Where(c => c.Running).ToList()) await _vm.A.Stop(c, true); _left = true; Close(); }
    }

    // ---- staying in front of the folder windows Windows opens for a new stick ----
    long _holdUntil, _holdLimit; bool _holding; HashSet<string> _known = new(), _asked = new();
    void HoldFront()
    {
        var now = _m.Snapshot(); var keys = now.Select(s => s.Stick.Info.Key).ToHashSet(); bool arrived = keys.Any(k => !_known.Contains(k)); _known = keys;
        bool working = now.Any(s => s.Stick.State is StickState.Settling or StickState.Queued or StickState.Unlocking);
        // If Kingston's own window needs the user, get out of its way, once per occurrence.
        var needs = now.Where(s => s.Stick.State is StickState.NeedsSetup or StickState.Paused or StickState.Problem).Select(s => s.Stick.Info.Key).ToHashSet();
        bool newNeed = needs.Any(k => !_asked.Contains(k)); _asked = needs;
        if (newNeed && !_demo && TryGetPlatformHandle() is { } h) { Topmost = false; if (Sticky.Windows.LauncherUnlocker.GoBehindKingston(h.Handle)) { _holding = false; return; } if (_holding) Topmost = true; }
        if (arrived && _m.StayInFront && WindowState != Avalonia.Controls.WindowState.Minimized || _holding && working)
        {
            if (arrived) _holdLimit = Environment.TickCount64 + 45000; // a stick that gets stuck must not pin the window forever
            _holdUntil = Math.Min(Environment.TickCount64 + 10000, _holdLimit); // set before the loop starts, or it would end at once
            if (!_holding && _holdUntil > Environment.TickCount64) { _holding = true; Topmost = true; _ = HoldLoop(); }
        }
    }
    async Task HoldLoop() { while (_holding && _m.StayInFront && Environment.TickCount64 < _holdUntil) await Task.Delay(300); Release(); }
    void Release() { _holding = false; Topmost = false; }

    async Task WatchLoop()
    {
        string last = "";
        while (!_stop.IsCancellationRequested)
        {
            var sw = Stopwatch.StartNew();
            try { _m.Refresh(); last = ""; if (sw.ElapsedMilliseconds > 5000) OnLog($"Windows took {sw.ElapsedMilliseconds / 1000} seconds to list the sticks"); }
            catch (Exception e) { if (e.Message != last) OnLog("Could not check for sticks: " + (last = e.Message)); }
            await Task.Delay(1000);
        }
    }
    async Task UnlockLoop()
    {
        while (!_stop.IsCancellationRequested)
        {
            try { if (_m.ProcessNext()) continue; } catch (Exception e) { OnLog("Unlock stopped: " + e.Message); }
            await Task.Delay(300);
        }
    }
    void OnLog(string t)
    {
        if (_logPath != null) try { lock (_stop) File.AppendAllText(_logPath, $"{DateTime.Now:yyyy-MM-dd HH:mm:ss}  {t}{Environment.NewLine}"); } catch (IOException) { }
        Dispatcher.UIThread.Post(() => _vm.AddEvent(t));
    }
    void Try(Action a) { try { a(); _vm.Notice = _demo ? _vm.Notice : ""; } catch (Exception e) { _vm.Notice = e.Message; } }

    static Card? CardOf(object? s) => (s as Control)?.DataContext as Card;
    void CardAction(object? s, RoutedEventArgs e) { if (CardOf(s) is { } c) Try(() => { if (c.IsTrust) _m.Trust(c.Key); else _m.RequestUnlock(c.Key); }); }
    void OpenDrive(object? s, RoutedEventArgs e) { if (!_demo && CardOf(s)?.DataRoot is { } r) Try(() => Process.Start(new ProcessStartInfo(r) { UseShellExecute = true })); }
    void Renamed(object? s, RoutedEventArgs e) { if (CardOf(s) is { } c) Try(() => _m.Rename(c.Key, c.Name)); }
    void NameKey(object? s, KeyEventArgs e) { if (e.Key == Key.Enter) Focus(); }

    void OpenPassword(object? s, RoutedEventArgs e) { PwError.IsVisible = false; PwRemove.IsVisible = _m.HasPassword; PasswordSheet.IsVisible = true; FocusSoon(Pw1); }
    void ClosePassword(object? s, RoutedEventArgs e) { Pw1.Text = Pw2.Text = ""; Reveal.IsChecked = false; PasswordSheet.IsVisible = false; }
    void RemovePassword(object? s, RoutedEventArgs e) { Try(() => _m.SetPassword(null)); ClosePassword(s, e); }
    void SavePassword(object? s, RoutedEventArgs e)
    {
        var p = Pw1.Text ?? "";
        var problem = PasswordRules.Problem(p) ?? (p != (Pw2.Text ?? "") ? "The two entries don't match." : null);
        if (problem == null) try { _m.SetPassword(p); } catch (Exception x) { problem = x.Message; }
        if (problem != null) { PwError.Text = problem; PwError.IsVisible = true; return; }
        ClosePassword(s, e);
    }

    // Names and sizes at the top level and in StickyVault. The volume number shows whether two drive letters are really the same stick.
    static string OnSticks(List<Place> places)
    {
        var b = new System.Text.StringBuilder();
        foreach (var p in places)
        {
            b.AppendLine($"{p.Name} {p.Root} volume {Sticky.Windows.Diagnostics.VolumeId(p.Root)}");
            foreach (var d in new[] { p.Root, Path.Combine(p.Root, Vault.Folder), Path.Combine(p.Root, ArrayFiles.Folder) })
                try { if (Directory.Exists(d)) foreach (var f in new DirectoryInfo(d).EnumerateFileSystemInfos().Take(60)) b.AppendLine($"  {(d == p.Root ? "" : Path.GetFileName(d) + "\\")}{f.Name}  {(f is FileInfo x ? x.Length + " bytes" : "folder")}  {f.LastWriteTime:MM-dd HH:mm:ss}"); }
                catch (Exception x) when (x is IOException or UnauthorizedAccessException) { b.AppendLine("  " + x.Message); }
        }
        return b.ToString();
    }
    async void Report(object? s, RoutedEventArgs e)
    {
        try
        {
            var path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), $"sticky-report-{DateTime.Now:yyyyMMdd-HHmmss}.txt");
            var page = string.Join("\n", _vm.T.Rows.Select(r => $"stick {r.Name} {r.Place.Root}")) + "\n" + string.Join("\n", _vm.T.Vaults.Concat(_vm.T.Hunts).Select(v => $"shown {v.Label}: {v.About} {v.Where}")) + "\n" + string.Join("\n", _vm.A.List.Select(a => $"array {a.Label} {a.Info.Id} {a.KindText}: {a.State}. {a.About} {a.Where} {a.Folder} {a.Status}")) + "\n" + (_demo ? "" : "Linux: " + (Sticky.Windows.WslHost.Distro() ?? "none"));
            var places = _vm.T.Rows.Select(r => r.Place).ToList();
            await Task.Run(() => File.WriteAllText(path, (_demo ? "Demo mode" : Sticky.Windows.Diagnostics.Report()) + "\n\nVault page\n" + page + "\n\nOn the sticks\n" + OnSticks(places) + "\n\nLog\n" + (_logPath != null && File.Exists(_logPath) ? string.Join("\n", File.ReadLines(_logPath).TakeLast(600)) : "")));
            _vm.T.Say($"Report saved on your Desktop as {Path.GetFileName(path)}. It lists names of sticks, vaults and top-level files on the sticks, and serial numbers. It never includes your password or what's inside vaults.");
        }
        catch (Exception x) { _vm.T.Say("Could not save the report: " + x.Message, false); }
    }

    void SaveLog(object? s, RoutedEventArgs e) => _ = SaveText("sticky-log.txt", () => _logPath != null && File.Exists(_logPath) ? File.ReadAllText(_logPath) : string.Join("\n", _vm.Events.Reverse().Select(x => x.Time + "  " + x.Text)));
    void SaveDiagnostics(object? s, RoutedEventArgs e) => _ = SaveText("sticky-diagnostics.txt", () => _demo ? "Demo mode" : Sticky.Windows.Diagnostics.Report());
    async Task SaveText(string name, Func<string> make)
    {
        try
        {
            var f = await StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions { SuggestedFileName = name, DefaultExtension = "txt" });
            if (f == null) return;
            var text = await Task.Run(make);
            await using var w = new StreamWriter(await f.OpenWriteAsync()); await w.WriteAsync(text);
        }
        catch (Exception x) { _vm.Notice = "Could not save the file: " + x.Message; }
    }
}
