using System.Diagnostics;
using Avalonia.Controls;
using Avalonia.Input.Platform;
using Avalonia.Interactivity;
using Sticky.Core;
namespace Sticky.UI;

/// <summary>Activity, the log, and reporting a problem. The app itself never sends anything.</summary>
public partial class MainWindow
{
    readonly PublicReport _safe = new(); bool _onlyProblems;
    void KnowNames()
    {
        foreach (var (s, _) in _m.Snapshot()) { _safe.Hide("stick", _m.Name(s.Info)); if (s.Info.Serial.Length > 5) _safe.Hide("serial", s.Info.Serial); }
        foreach (var v in _vm.T.Vaults) _safe.Hide("vault", v.Label); foreach (var v in _vm.T.Hunts) _safe.Hide("hunt", v.Label); foreach (var a in _vm.A.List) _safe.Hide("array", a.Label);
    }

    void OpenReport(object? s, RoutedEventArgs? e) { ReportWhat.Text = ""; ReportNote.Text = ""; FillReport(); ReportSheet.IsVisible = true; FocusSoon(ReportWhat); }
    void CloseReport(object? s, RoutedEventArgs? e) => ReportSheet.IsVisible = false;
    void FillReport()
    {
        KnowNames(); var states = string.Join(", ", _m.Snapshot().GroupBy(x => x.Stick.State).Select(g => $"{g.Count()} {System.Text.RegularExpressions.Regex.Replace(g.Key.ToString(), "(?<=[a-z])[A-Z]", " $0").ToLowerInvariant()}"));
        var arrays = string.Join(", ", _vm.A.List.Select(a => $"{a.KindText} {a.State.ToLowerInvariant()}"));
        var facts = $"- Sticky McStickface {MainModel.AppVersion}{(_demo ? ", simulation" : "")}\n- {Environment.OSVersion.VersionString}\n- Sticks: {(states == "" ? "none" : states)}\n- Vaults: {_vm.T.Vaults.Count}, arrays: {(arrays == "" ? "none" : arrays)}";
        ReportText.Text = _safe.Details(facts, _vm.Events.Select(v => v.Time + "  " + v.Text));
    }
    void ReportTyped(object? s, TextChangedEventArgs e) { bool ok = (ReportWhat.Text ?? "").Trim().Length >= 10; ReportGo.IsEnabled = ok; ReportHint.IsVisible = !ok; }
    void SendReport(object? s, RoutedEventArgs e)
    {
        var url = _safe.Address(ReportWhat.Text ?? "", ReportText.Text ?? "");
        try { Release(); Process.Start(new ProcessStartInfo(url) { UseShellExecute = true })?.Dispose(); ReportNote.Text = "GitHub is opening in your browser. Read it through, then click Create there. Nothing is posted until you do."; }
        catch (Exception x) { ReportNote.Text = $"Your browser didn't open: {x.Message} Click Copy, then paste it at {PublicReport.Issues}"; }
    }
    async void CopyReport(object? s, RoutedEventArgs e) { try { await Clipboard!.SetTextAsync($"{_safe.Clean(ReportWhat.Text ?? "")}\n\n{ReportText.Text}"); ReportNote.Text = "Copied."; } catch (Exception x) { ReportNote.Text = "Could not copy it: " + x.Message; } }

    async void SaveFullReport(object? s, RoutedEventArgs e)
    {
        try
        {
            var path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), $"sticky-report-{DateTime.Now:yyyyMMdd-HHmmss}.txt"); var what = ReportWhat.Text ?? "";
            var page = string.Join("\n", _vm.T.Rows.Select(r => $"stick {r.Name} {r.Place.Root}")) + "\n" + string.Join("\n", _vm.T.Vaults.Concat(_vm.T.Hunts).Select(v => $"shown {v.Label}: {v.About} {v.Where}")) + "\n" + string.Join("\n", _vm.A.List.Select(a => $"array {a.Label} {a.Info.Id} {a.KindText}: {a.State}. {a.About} {a.Where} {a.Folder} {a.Status}")) + "\n" + (_demo ? "" : "Linux: " + (Sticky.Windows.WslHost.Distro() ?? "none"));
            var places = _vm.T.Rows.Select(r => r.Place).ToList();
            await Task.Run(() => File.WriteAllText(path, $"What went wrong\n{what}\n\n" + (_demo ? "Simulation mode" : Sticky.Windows.Diagnostics.Report()) + "\n\nVault page\n" + page + "\n\nOn the sticks\n" + OnSticks(places) + "\n\nLog\n" + (_logPath != null && File.Exists(_logPath) ? string.Join("\n", File.ReadLines(_logPath).TakeLast(600)) : "")));
            ReportNote.Text = $"Saved on your Desktop as {Path.GetFileName(path)}. It includes names and serial numbers, so send it only to someone you trust.";
        }
        catch (Exception x) { ReportNote.Text = "Could not save the report: " + x.Message; }
    }

    // ---- activity ----
    void ToggleProblems(object? s, RoutedEventArgs e) { _onlyProblems = ProblemsOnly.IsChecked == true; ShowEvents(); }
    void ShowEvents() { var list = _vm.Events.Where(v => !_onlyProblems || v.IsProblem).ToList(); EventList.ItemsSource = _onlyProblems ? list : _vm.Events; NoProblems.IsVisible = _onlyProblems && list.Count == 0; }
    void OpenLog(object? s, RoutedEventArgs e)
    {
        try { if (_logPath != null && File.Exists(_logPath)) { Release(); Process.Start(new ProcessStartInfo(_logPath) { UseShellExecute = true })?.Dispose(); } else _vm.T.Say("There is no saved log yet.", false); }
        catch (Exception x) { _vm.T.Say($"The log couldn't be opened: {x.Message} It is at {_logPath}", false); }
        CloseSettings(null, null);
    }
    /// <summary>Keeps the newest half once the log passes 2 MB.</summary>
    static void TrimLog(string? path)
    {
        try { if (path == null || !File.Exists(path) || new FileInfo(path).Length < 2 << 20) return; var l = File.ReadAllLines(path); File.WriteAllLines(path + ".new", l.Skip(l.Length / 2)); File.Move(path + ".new", path, true); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
    }
}
