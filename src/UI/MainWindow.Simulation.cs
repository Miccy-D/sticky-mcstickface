using System.Diagnostics;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using Sticky.Core;
namespace Sticky.UI;

/// <summary>Simulation mode: a glowing edge, a banner, and a row of pretend sticks to unplug. It runs as a separate copy of the app that is never given the code that finds real sticks, logs in to them or starts Linux.</summary>
public partial class MainWindow
{
    static readonly IBrush Violet = Brush.Parse("#B79CFF"), Quiet = Brush.Parse("#8E97A5");
    sealed record Chip(Button B, Border Body, TextBlock Name, TextBlock Does, TextBlock Holds);
    readonly Dictionary<string, Chip> _chips = []; readonly HashSet<string> _simHolds = []; internal IEnumerable<Button> SimSticks => _chips.Values.Select(c => c.B);
    void SetUpSimulation() { if (!_demo) { SimOpen.IsVisible = SimEmpty.IsVisible = true; _m.Changed += () => Dispatcher.UIThread.Post(() => { SwitchOpen.IsVisible = _m.Switches().Count > 0; if (SimBar.IsVisible) LaySim(); }); SizeChanged += (_, _) => FitRow(); return; } _m.Changed += () => Dispatcher.UIThread.Post(LaySim); if (Program.Shots == null) { ShowSim(true); Height = 920; Opened += (_, _) => { if (Screens.ScreenFromWindow(this) is { } on) { double room = on.WorkingArea.Height / on.Scaling - 40; if (Height > room) { Height = Math.Max(MinHeight, room); Position = new(Position.X, on.WorkingArea.Y); } } }; } foreach (var sheet in Sheets) sheet.PropertyChanged += (_, e) => { if (e.Property == IsVisibleProperty) FitSim(); }; SizeChanged += (_, _) => { FitSim(); FitRow(); }; }
    /// <summary>In a short window, the pretend sticks make way for whatever is open.</summary>
    void FitSim() { if (Real) return; bool tight = Bounds.Height < 880; SimDock.IsVisible = !tight || Sheets.All(s => !s.IsVisible); MakeIcon.MaxHeight = tight ? 0 : double.PositiveInfinity; }
    internal void ShowSim(bool on)
    {
        if (Program.FromApp) SimLeave.Content = "Back to the app";         SimBar.IsVisible = SimGlow.IsVisible = on; MinHeight = on ? 720 : 600; Title = (on ? "SIMULATION: " : "") + "Sticky McStickface Learner's Edition " + MainModel.AppVersion; LaySim(); if (!on) return;
        SimGlow.Classes.Set("pulse", true); // a few seconds only, then it stays still
    }
    bool Real => !_demo || _tryReal; internal bool _tryReal; // the robot also tries the real switches, on pretend sticks
    void LaySim()
    {
        List<(string Key, string Name, bool Gone)> all;
        if (Real) all = _m.Switches(); else { foreach (var c in _vm.Cards) _demoNames[c.Key] = c.Name; all = _demoNames.Select(n => (n.Key, n.Value, Demo.Current!.IsOut(n.Key[^1] - '0'))).ToList(); }
        foreach (var (k, _, gone) in all) if (!gone) { if (_vm.T.Vaults.Any(v => v.V.Pieces.Any(p => p.Place.Key == k)) || _vm.A.List.Any(a => a.Info.Pieces.Any(p => p.Place.Key == k))) _simHolds.Add(k); else _simHolds.Remove(k); }
        foreach (var k in _chips.Keys.Where(k => all.All(a => a.Key != k)).ToList()) { SimRow.Children.Remove(_chips[k].B); _chips.Remove(k); }
        for (int at = 0; at < all.Count; at++)
        {
            var (key, name, gone) = all[at]; if (!_chips.TryGetValue(key, out var c)) { _chips[key] = c = NewChip(key); SimRow.Children.Insert(at, c.B); } else if (SimRow.Children.IndexOf(c.B) != at) SimRow.Children.Move(SimRow.Children.IndexOf(c.B), at);
            bool holds = _simHolds.Contains(key); var act = Real ? gone ? "Switch on" : "Switch off" : gone ? "Plug in" : "Unplug"; c.Name.Text = name; c.Name.Foreground = gone ? Quiet : Brushes.White; c.Does.Text = !Real ? act : gone ? "Off" : "On"; c.Holds.IsVisible = holds; c.Body.BorderBrush = c.Does.Foreground = Shade; c.Body.Background = gone ? Brushes.Transparent : Shade; c.B.Classes.Set("gone", gone); c.B.Classes.Set("live", Real);
            AutomationProperties.SetName(c.B, $"{act} {(Real ? "" : "the pretend stick ")}{name}{(holds ? ", which holds a piece" : "")}"); ToolTip.SetTip(c.B, $"{name} is {(Real ? gone ? "off" : "on" : gone ? "unplugged" : "plugged in")}{(holds ? ", and holds a piece of a vault or array" : "")}. Click to {(Real ? gone ? "switch it on" : "switch it off" : gone ? "plug it back in" : "unplug it")}.");
        }
        FitRow(); SimAll.IsEnabled = SwitchAll.IsEnabled = all.Any(a => a.Gone); SimTitle.IsVisible = !Real; SwitchFoot.IsVisible = Real; SimBar.Background = Brush.Parse(Real ? "#151C25" : "#1E1833");
        bool now = !Real && _guided is { } l && l.Steps[_guideStep].Help == "unplug"; SimDock.BorderBrush = now ? Brush.Parse("#F2B84B") : Brushes.Transparent; SimHint.Text = Real ? "Your sticks. Switch one off and the app acts as if you'd pulled it out." : now ? "Do this step here. Click a stick to unplug it, or to plug it back in." : "Pretend sticks. Click one to unplug it, or to plug it back in."; SimHint.Foreground = now ? Brush.Parse("#F2B84B") : Brush.Parse("#C9C0E6");
    }
    /// <summary>The simulation has one row of nine. A real pile can be any size, so it wraps, then scrolls.</summary>
    void FitRow() { int n = SimRow.Children.Count; SimRow.Rows = Real ? 0 : 1; SimRow.Columns = Real ? Math.Max(6, Math.Min(n, (int)((Bounds.Width - 48) / 100))) : 0; foreach (var b in SimRow.Children) b.Margin = new(2, Real ? 2 : 0); }
    IBrush Shade => Real ? Brush.Parse("#8FC1FF") : Violet;
    Chip NewChip(string key)
    {
        var body = new Border { Width = 20, Height = 12, CornerRadius = new(3), BorderThickness = new(1.5) }; var stick = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center, Children = { body, new Border { Width = 6, Height = 8, Background = Quiet, CornerRadius = new(0, 2, 2, 0) } } };
        var does = new TextBlock { FontSize = 12, FontWeight = FontWeight.SemiBold, VerticalAlignment = VerticalAlignment.Center }; var holds = new TextBlock { Text = "●", FontSize = 11, Foreground = Brush.Parse("#F2B84B"), VerticalAlignment = VerticalAlignment.Center }; var name = new TextBlock { FontSize = 12.5, TextTrimming = TextTrimming.CharacterEllipsis };
        DockPanel.SetDock(holds, Dock.Right); var top = new DockPanel { Children = { holds, name } };
        var b = new Button { HorizontalAlignment = HorizontalAlignment.Stretch, Content = new StackPanel { Spacing = 3, Children = { top, new StackPanel { Orientation = Orientation.Horizontal, Spacing = 4, Children = { stick, does } } } } }; b.Classes.Add("vstick");
        b.Click += (_, _) => { if (Real) Switch(key); else { int i = key[^1] - '0'; if (Demo.Current!.IsOut(i)) Demo.Current.Replug(i); else Demo.Current.Pull(i); LaySim(); } }; return new(b, body, name, does, holds);
    }
    void PlugAllIn(object? s, RoutedEventArgs e) { if (Real) foreach (var x in _m.Switches().Where(x => x.Off)) _m.SwitchOn(x.Key); else foreach (var k in _demoNames.Keys) if (Demo.Current!.IsOut(k[^1] - '0')) Demo.Current.Replug(k[^1] - '0'); LaySim(); }

    // ---- switching real sticks off and on, without touching them ----
    void ToggleSwitches(object? s, RoutedEventArgs e) { bool on = !SimBar.IsVisible; if (!on && _m.AnyOff) { _vm.T.Say("Switch every stick back on before you hide the switches, so you don't forget one.", false); return; } SimBar.IsVisible = on; LaySim(); }
    void Switch(string key)
    {
        if (_m.IsOff(key)) { _m.SwitchOn(key); LaySim(); return; }
        if (_vm.T.Busy) { _vm.T.Say("Wait for the job that's running to finish, then switch the stick off.", false); return; } if (AskSheet.IsVisible) return;
        var name = _m.Switches().FirstOrDefault(x => x.Key == key).Name; void Off() { if (_vm.T.Busy || !_m.SwitchOff(key)) _vm.T.Say($"{name} is busy. Try again in a moment.", false); LaySim(); }
        var used = _vm.A.List.Where(a => a.Running && a.Sticks.Any(p => p.Value.Key == key && !a.Dropped.Contains(p.Key))).ToList(); if (used.Count == 0) { Off(); return; }
        var ends = used.Where(a => !a.Info.Kind.Safe || (a.Status?.Pieces.Count(p => p == PieceState.Ok) ?? 0) - 1 < a.Info.Kind.Needed(a.Info.N)).ToList();
        if (ends.Count > 0) Ask($"Switch {name} off and stop {ends[0].Label}?", $"{ends[0].Label} can't run without {name}, so it will stop straight away, just as if you'd pulled the stick out.\n\nAnything not yet saved in files that are open on it will be lost. To be safe, close those files first, or click Stop on the Arrays page instead.", "Switch off", Off, danger: true, no: "Leave it on");
        else Ask($"Switch {name} off?", $"{used[0].Label} keeps running without it, and your files still work.\n\nWhen you switch {name} back on, it has to be rebuilt. On real sticks that can take a while, and losing another stick before it finishes could close the array.", "Switch off", Off, no: "Leave it on");
    }
    void LeaveSimulation(object? s, RoutedEventArgs e) => Close();

    // ---- from the normal app ----
    Process? _sim;
    void OpenSimulation(object? s, RoutedEventArgs e) => StartSimulation(null);
    /// <summary>Opens the simulation as its own copy of the app. This window is minimised meanwhile, so the two can't be mixed up.</summary>
    void StartSimulation(string? lab)
    {
        if (_sim is { HasExited: false }) { _vm.T.Say("The simulation is already open. Look for the window with the glowing edge.", false); return; }
        Try(() =>
        {
            var i = new ProcessStartInfo(Environment.ProcessPath!) { UseShellExecute = false, ArgumentList = { "--simulation", "--from-app" } }; if (lab != null) { i.ArgumentList.Add("--lab"); i.ArgumentList.Add(lab); }
            _sim = Process.Start(i); if (_sim == null) return; var was = WindowState; _sim.EnableRaisingEvents = true; void Back() => Dispatcher.UIThread.Post(() => { if (WindowState == WindowState.Minimized) WindowState = was; Activate(); if (lab != null && _sim is { HasExited: true, ExitCode: Program.DoneCode }) { TabLearn.IsChecked = true; _learn.Open(lab, 3); } else _learn.Refresh(); }); _sim.Exited += (_, _) => Back(); WindowState = WindowState.Minimized; if (_sim.HasExited) Back();
        });
    }
    /// <summary>The simulation only ever works on its own temporary files.</summary>
    static bool Pretend(string path) => Path.GetFullPath(path).StartsWith(Path.GetFullPath(Demo.Temp) + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase);
}
