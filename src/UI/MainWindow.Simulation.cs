using System.Diagnostics;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
namespace Sticky.UI;

/// <summary>Simulation mode: a glowing edge, a banner, and a row of pretend sticks to unplug. It runs as a separate copy of the app that is never given the code that finds real sticks, logs in to them or starts Linux.</summary>
public partial class MainWindow
{
    static readonly IBrush Violet = Brush.Parse("#B79CFF"), Quiet = Brush.Parse("#8E97A5");
    sealed record Chip(Button B, Border Body, TextBlock Name, TextBlock Does, TextBlock Holds);
    readonly Dictionary<string, Chip> _chips = []; readonly HashSet<string> _simHolds = []; internal IEnumerable<Button> SimSticks => _chips.Values.Select(c => c.B);
    void SetUpSimulation() { if (!_demo) { SimOpen.IsVisible = SimEmpty.IsVisible = true; return; } _m.Changed += () => Dispatcher.UIThread.Post(LaySim); if (Program.Shots == null) { ShowSim(true); Height = 920; Opened += (_, _) => { if (Screens.ScreenFromWindow(this) is { } on) { double room = on.WorkingArea.Height / on.Scaling - 40; if (Height > room) { Height = Math.Max(MinHeight, room); Position = new(Position.X, on.WorkingArea.Y); } } }; } foreach (var sheet in Sheets) sheet.PropertyChanged += (_, e) => { if (e.Property == IsVisibleProperty) FitSim(); }; SizeChanged += (_, _) => FitSim(); }
    /// <summary>In a short window, the pretend sticks make way for whatever is open.</summary>
    void FitSim() { bool tight = Bounds.Height < 880; SimDock.IsVisible = !tight || Sheets.All(s => !s.IsVisible); MakeIcon.MaxHeight = tight ? 0 : double.PositiveInfinity; }
    internal void ShowSim(bool on)
    {
        if (Program.FromApp) SimLeave.Content = "Back to the app";         SimBar.IsVisible = SimGlow.IsVisible = on; MinHeight = on ? 720 : 600; Title = (on ? "SIMULATION: " : "") + "Sticky McStickface Learner's Edition " + MainModel.AppVersion; LaySim(); if (!on) return;
        SimGlow.Classes.Set("pulse", true); // a few seconds only, then it stays still
    }
    void LaySim()
    {
        if (!_demo) return; foreach (var c in _vm.Cards) _demoNames[c.Key] = c.Name;
        foreach (var k in _demoNames.Keys) if (!Demo.Current!.IsOut(k[^1] - '0')) { if (_vm.T.Vaults.Any(v => v.V.Pieces.Any(p => p.Place.Key == k)) || _vm.A.List.Any(a => a.Info.Pieces.Any(p => p.Place.Key == k))) _simHolds.Add(k); else _simHolds.Remove(k); }
        foreach (var (key, name) in _demoNames)
        {
            if (!_chips.TryGetValue(key, out var c)) { _chips[key] = c = NewChip(key); SimRow.Children.Insert(_demoNames.Keys.ToList().IndexOf(key), c.B); }
            bool gone = Demo.Current!.IsOut(key[^1] - '0'), holds = _simHolds.Contains(key); c.Name.Text = name; c.Name.Foreground = gone ? Quiet : Brushes.White; c.Does.Text = gone ? "Plug in" : "Unplug"; c.Holds.IsVisible = holds; c.Body.Background = gone ? Brushes.Transparent : Violet; c.B.Classes.Set("gone", gone);
            AutomationProperties.SetName(c.B, $"{(gone ? "Plug in" : "Unplug")} the pretend stick {name}{(holds ? ", which holds a piece" : "")}"); ToolTip.SetTip(c.B, $"{name} is {(gone ? "unplugged" : "plugged in")}{(holds ? ", and holds a piece of a vault or array" : "")}. Click to {(gone ? "plug it back in" : "unplug it")}.");
        }
        SimAll.IsEnabled = _demoNames.Keys.Any(k => Demo.Current!.IsOut(k[^1] - '0'));
        bool now = _guided is { } l && l.Steps[_guideStep].Help == "unplug"; SimDock.BorderBrush = now ? Brush.Parse("#F2B84B") : Brushes.Transparent; SimHint.Text = now ? "Do this step here. Click a stick to unplug it, or to plug it back in." : "Pretend sticks. Click one to unplug it, or to plug it back in."; SimHint.Foreground = now ? Brush.Parse("#F2B84B") : Brush.Parse("#C9C0E6");
    }
    Chip NewChip(string key)
    {
        var body = new Border { Width = 20, Height = 12, CornerRadius = new(3), BorderBrush = Violet, BorderThickness = new(1.5) }; var stick = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center, Children = { body, new Border { Width = 6, Height = 8, Background = Quiet, CornerRadius = new(0, 2, 2, 0) } } };
        var does = new TextBlock { FontSize = 12, Foreground = Violet, FontWeight = FontWeight.SemiBold, VerticalAlignment = VerticalAlignment.Center }; var holds = new TextBlock { Text = "●", FontSize = 11, Foreground = Brush.Parse("#F2B84B"), VerticalAlignment = VerticalAlignment.Center }; var name = new TextBlock { FontSize = 12.5, TextTrimming = TextTrimming.CharacterEllipsis };
        var b = new Button { HorizontalAlignment = HorizontalAlignment.Stretch, Content = new StackPanel { Spacing = 3, Children = { name, new StackPanel { Orientation = Orientation.Horizontal, Spacing = 4, Children = { stick, does, holds } } } } }; b.Classes.Add("vstick");
        b.Click += (_, _) => { int i = key[^1] - '0'; if (Demo.Current!.IsOut(i)) Demo.Current.Replug(i); else Demo.Current.Pull(i); LaySim(); }; return new(b, body, name, does, holds);
    }
    void PlugAllIn(object? s, RoutedEventArgs e) { foreach (var k in _demoNames.Keys) if (Demo.Current!.IsOut(k[^1] - '0')) Demo.Current.Replug(k[^1] - '0'); LaySim(); }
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
