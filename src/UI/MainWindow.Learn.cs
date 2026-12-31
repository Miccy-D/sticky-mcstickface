using System.Diagnostics;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Sticky.Core;
namespace Sticky.UI;

/// <summary>The Learn tab, and the guide that stays on screen while a lab is done with the demo's sticks.</summary>
public partial class MainWindow
{
    LearnView _learn = null!; Lesson? _guided; int _guideStep; bool _guideDone, _wasUndone; readonly DispatcherTimer _guideTimer = new() { Interval = TimeSpan.FromMilliseconds(400) };
    void SetUpLearn()
    {
        var file = Program.Shots != null || Program.TryLabs ? null : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "StickyMcStickface", "learn.txt"); LearnHost.Child = _learn = new LearnView(_demo, file);
        _learn.OpenWeb = u => Try(() => Process.Start(new ProcessStartInfo(u) { UseShellExecute = true })); _learn.Practise = l => { if (_demo) StartGuide(l); else StartSimulation(l.Key); };
        _guideTimer.Tick += (_, _) => WatchGuide(); if (_demo && Program.FromApp) { TabLearn.IsVisible = false; if (_learn.Lessons.FirstOrDefault(l => l.Key == Program.Lab) is { } lab) Opened += (_, _) => StartGuide(lab); } else if (_demo && !Program.TryLabs && Program.Lab is { } key) { TabLearn.IsChecked = true; _learn.Open(key, 2); }
    }
    /// <summary>If something breaks while the Learn page is showing and no job is running, say so and carry on: nothing there touches files. (Where the error came from can't be used to decide, because a release build leaves that out.) Anything else still closes the app, because carrying on could do harm.</summary>
    internal void Trouble(DispatcherUnhandledExceptionEventArgs e)
    {
        OnLog("Unexpected error: " + string.Join(" / ", e.Exception.ToString().Split('\n').Take(8).Select(x => x.Trim()))); if (Program.TryLabs && !_breaking || Program.Shots != null || TabLearn.IsChecked != true || _vm.T.Busy || Sheets.Any(x => x.IsVisible)) return;
        e.Handled = true; LeaveGuide(null, null); _learn.Home(); _vm.T.Say("That lab stopped working, so you're back at the list. Your sticks and files aren't affected.", false);
    }
    bool _breaking, _offersWere; // questions about new sticks wait until the guide is closed
    internal void StartGuide(Lesson l) { if (!RecordSheet.IsVisible) { _record = null; _recordPath = null; _recordOf = null; } if (_guided == null) _offersWere = NoOffers; NoOffers = true; _guided = l; GuideTo(0); GuideBar.IsVisible = true; _guideTimer.Start(); var tab = l.Steps.Select(s => s.Show.Split('/')[0]).FirstOrDefault(t => t != ""); GoTab(tab ?? "vaults"); }
    void LeaveGuide(object? s, RoutedEventArgs? e) { if (_guided != null) NoOffers = _offersWere; _guided = null; _guideTimer.Stop(); GuideBar.IsVisible = false; GuideRing.IsVisible = false; LaySim(); }
    void GuideTo(int i)
    {
        _guideStep = i; LaySim(); _guideDone = _wasUndone = false; var l = _guided!; var step = l.Steps[i]; GuideWhere.Text = $"{l.Title}: step {i + 1} of {l.Steps.Count}"; GuideText.Children.Clear(); GuideText.Children.Add(Doc.Line(step.Text, 15.5, FontWeight.Normal)); _wasUndone = step.When != "" && !GuideMet(step.When); GuideShow.IsVisible = step.Show != ""; GuideHelp.IsVisible = step.Help == "sample"; GuideHelp.Content = "Add sample files"; GuideBack.IsEnabled = i > 0; GuideNext.Content = i == l.Steps.Count - 1 ? "See what happened" : "Next step"; TellGuide();
        GuideDots.Children.Clear(); for (int n = 0; n < l.Steps.Count; n++) GuideDots.Children.Add(new Border { Width = n == i ? 22 : 9, Height = 9, CornerRadius = new(5), Background = Brush.Parse(n == i ? "#F2B84B" : n < i ? "#4CCB8F" : "#3A4350") });
    }
    void TellGuide() { bool auto = _guided!.Steps[_guideStep].When != ""; GuideSaid.Text = _guideDone ? "✓ Done. Have a look at what changed, then go on." : auto ? "This ticks itself off when you've done it." : "Click Next step when you're ready."; GuideSaid.Foreground = Brush.Parse(_guideDone ? "#4CCB8F" : "#9BA5B3"); GuideNext.Classes.Set("main", _guideDone || !auto); GuideNext.Classes.Set("quiet", !_guideDone && auto); }
    void GuidePrev(object? s, RoutedEventArgs? e) => GuideTo(_guideStep - 1);
    void GuideGo(object? s, RoutedEventArgs? e) { var l = _guided!; if (_guideStep < l.Steps.Count - 1) { GuideTo(_guideStep + 1); return; } LeaveGuide(null, null); if (Program.FromApp) { Program.LabDone = true; Close(); return; } foreach (var x in Sheets) if (x == InsideSheet) CloseInside(null, null); else if (x == RecordSheet) CloseRecord(null, null); TabLearn.IsChecked = true; _learn.Open(l.Key, 3); }
    void GuideAct(object? s, RoutedEventArgs? e)
    {
        if (!MakeSheet.IsVisible) { GoTab("vaults"); NewVault(null, new()); if (!MakeSheet.IsVisible) return; } if (string.IsNullOrWhiteSpace(MakeName.Text)) MakeName.Text = "Family photos"; AddFiles(null, new());
    }
    /// <summary>True when the current step has been done, judged from what the app itself can see.</summary>
    internal bool GuideMet(string when)
    {
        var v = _vm.T.Vaults; var a = _vm.A.List; bool Short(int n) => v.Any(c => c.V.N - c.V.Present >= n);
        return when switch
        {
            "vault" => v.Count > 0, "four" => v.Any(c => c.V.N == 4), "opened" => InsideSheet.IsVisible, "short1" => Short(1), "short2" => Short(2), "stuck" => v.Any(c => c.Stuck), "unstuck" => v.Count > 0 && v.All(c => c.CanOpen), "whole" => v.Count > 0 && v.All(c => c.V.Present == c.V.N), "twice" => v.Any(c => c.Twice != null),
            "entries2" => _record is { Trouble: null, Entries.Count: >= 2 }, "entries3" => _record is { Trouble: null, Entries.Count: >= 3 }, "recordbad" => _record is { Trouble: not null },
            "array" => a.Any(c => c.Running), "arrayshort" => a.Any(c => c.Running && c.Status is { } s && s.Pieces.Any(p => p == PieceState.Out)), "arraywhole" => a.Any(c => c.Running && c.Status is { Rebuilding: false } s && s.Pieces.All(p => p == PieceState.Ok)), "arraydead" => a.Count > 0 && a.All(c => !c.Running), _ => false
        };
    }
    void WatchGuide()
    {
        if (_guided is not { } l || _guideDone) return; var when = l.Steps[_guideStep].When; if (when == "") return; bool met = GuideMet(when); if (!met) _wasUndone = true;
        // Putting something right only counts if it was wrong first. Anything else that is already true is fine as it is.
        if (met && (_wasUndone || when is not ("unstuck" or "whole" or "arraywhole"))) { _guideDone = true; TellGuide(); }
    }
    void GoTab(string t) { if (Sheets.Any(s => s.IsVisible)) return; (t switch { "sticks" => TabSticks, "arrays" => TabArrays, _ => TabVaults }).IsChecked = true; }
    void GuidePoint(object? s, RoutedEventArgs? e) { var at = _guided!.Steps[_guideStep].Show.Split('/'); GoTab(at[0]); Dispatcher.UIThread.Post(() => PointAt(at[1]), DispatcherPriority.Background); }
    int _ringing;
    /// <summary>Draws a ring round a button for a few seconds.</summary>
    internal bool PointAt(string text)
    {
        var b = this.GetVisualDescendants().OfType<Button>().FirstOrDefault(x => x.IsEffectivelyVisible && x.Content as string == text && !GuideBar.IsVisualAncestorOf(x)); if (b == null) { GuideSaid.Text = Sheets.Any(x => x.IsVisible) ? "Close or finish the window that's open first." : $"There's no \"{text}\" button to click yet. Do the step before this one first."; GuideSaid.Foreground = Brush.Parse("#F2B84B"); return false; }
        b.BringIntoView(); Dispatcher.UIThread.Post(async () => { if (b.TranslatePoint(new Point(0, 0), RingLayer) is not { } p) return; int me = ++_ringing; GuideRing.Width = b.Bounds.Width + 14; GuideRing.Height = b.Bounds.Height + 14; Canvas.SetLeft(GuideRing, p.X - 7); Canvas.SetTop(GuideRing, p.Y - 7); GuideRing.IsVisible = true; for (int i = 0; i < 24 && me == _ringing; i++) { GuideRing.Opacity = i % 6 < 3 ? 1 : 0.45; await Task.Delay(170); } if (me == _ringing) GuideRing.IsVisible = false; }, DispatcherPriority.Background); return true;
    }
}
