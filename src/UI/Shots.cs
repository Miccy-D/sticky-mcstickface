using Avalonia;
using Avalonia.Controls;
using Avalonia.Media.Imaging;
using Sticky.Core;
namespace Sticky.UI;

public partial class MainWindow
{
    /// <summary>Walks through the demo and saves the pictures used in the manual, so they always match the version being built.</summary>
    internal async Task TakeShots(string dir)
    {
        Directory.CreateDirectory(dir); var t = _vm.T; Width = 1080; Height = 800;
        async Task Shot(string name, Window? w = null) { await Task.Delay(700); w ??= this; using var b = new RenderTargetBitmap(new PixelSize((int)w.Bounds.Width, (int)w.Bounds.Height), new Vector(96, 96)); b.Render(w); b.Save(Path.Combine(dir, name + ".png")); Console.WriteLine(name); }
        async Task Idle() { do await Task.Delay(400); while (t.Busy); }
        for (int i = 0; i < 80 && t.Rows.Count < 5; i++) await Task.Delay(500);
        _vm.Notice = ""; await Shot("sticks");
        OpenSettings(null, new()); await Shot("settings"); CloseSettings(null, null);

        TabVaults.IsChecked = true; await Shot("_novaults"); NewVault(null, new()); await Shot("_empty"); MakeName.Text = "Family photos"; AddPaths([Demo.Sample()]); await Count(); await Shot("new-vault"); Make(null, new()); await Idle(); await Shot("vaults");
        var card = new Button { DataContext = t.Vaults[0] }; ShowInside(card, new()); await Idle(); await Shot("inside");
        EditFromInside(null, new()); Entry E(string n) => _edit!.Entries.First(x => x.Name == "Family photos/" + n); await EditAdd([Demo.Extra()], "Family photos"); _edit!.Remove([E("photo 02.jpg")]); _edit.Move([E("photo 01.jpg")], "Family photos/Holiday 2019"); FilterInside(null, null); await Shot("edit-vault");
        _lastOver = long.MaxValue - 5; Aim("Add to Family photos/Holiday 2019", ((List<InsideRow>)InsideList.ItemsSource!).First(r => r.Entry.Leaf == "Holiday 2019")); for (int i = 0; i < 2; i++) await Task.Delay(100); await Shot("_drop"); Aim(null, null); SaveEdit(null, new()); await Shot("_warn"); AskGo(null, new()); await Idle(); await Shot("_saved"); if (t.Vaults is not [{ CanOpen: true }]) throw new Exception("not saved");
        ShowRestore(t.Vaults[0].V); await Shot("save-copies"); CloseRestore(null, null);

        TabArrays.IsChecked = true; for (int i = 0; i < 40 && !_vm.A.Ready; i++) await Task.Delay(300);
        NewArray(null, new()); ArrayName.Text = "Big folder"; t.Rows[3].On = t.Rows[4].On = false; ArraySize.SelectedIndex = 1; await Shot("new-array"); MakeArray(null, new()); await Idle(); await Task.Delay(1200); await Shot("arrays");
        Demo.Current!.Pull(1); await Task.Delay(6000); await Shot("array-short"); Demo.Current.Replug(1); for (int i = 0; i < 60 && _vm.A.List[0].Status is not { Rebuilding: true }; i++) await Task.Delay(300); await Task.Delay(2500); await Shot("array-rebuild");
        for (int i = 0; i < 60 && _vm.A.List[0].Status is { Rebuilding: true }; i++) await Task.Delay(300);

        TabHunt.IsChecked = true; NewHunt(null, new()); MakeName.Text = "Birthday hunt"; MakeMessage.Text = "Look in the shed, behind the blue bike."; string[] clues = ["Where the homework gets done", "Ask grandma nicely", "Next to the spoons"]; for (int i = 0; i < 3; i++) t.Rows[i].Clue = clues[i]; t.Rows[3].On = t.Rows[4].On = false; await Shot("new-hunt"); Make(null, new()); await Idle(); await Shot("hunt");
        TabHealth.IsChecked = true; foreach (var r in t.Rows.Take(2)) r.On = true; CheckHealth(new Button { Tag = "quick" }, new()); await Idle(); await Shot("health");
        ShowNeeds(null, new()); await Shot("needs"); CloseNeeds(null, new()); TabSticks.IsChecked = true; t.Say(""); await Shot("sticks-in-use");
        OpenReport(null, null); ReportWhat.Text = "I pulled a stick out of an array and put it back, but it stayed locked."; await Shot("report"); CloseReport(null, null);
        ShowHelp(null, null); await Task.Delay(800); await Shot("_help", _help); _help!.GoTo("Arrays"); await Shot("_help2", _help); _help.Close(); // for checking only
        Width = 980; Height = 600; TabArrays.IsChecked = true; await Shot("_small"); NewArray(null, new()); await Shot("_small2"); CloseArraySheet(null, new()); await LookInside(t.Vaults[0].V); StartEdit(); await Shot("_small3"); CloseInside(null, null); OpenReport(null, null); await Shot("_small4"); CloseReport(null, null);
        await _vm.A.Stop(_vm.A.List[0]);
    }
}
