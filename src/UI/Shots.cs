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
        Directory.CreateDirectory(dir); var t = _vm.T; NoOffers = true; Width = 1080; Height = 800;
        async Task Shot(string name, Window? w = null) { await Task.Delay(700); w ??= this; using var b = new RenderTargetBitmap(new PixelSize((int)w.Bounds.Width, (int)w.Bounds.Height), new Vector(96, 96)); b.Render(w); b.Save(Path.Combine(dir, name + ".png")); Console.WriteLine(name); }
        async Task Until(Func<bool> f, string what) { for (int i = 0; i < 150; i++) { if (f()) return; await Task.Delay(300); } throw new Exception("never happened: " + what); }
        async Task Idle() { do await Task.Delay(400); while (t.Busy); }
        for (int i = 0; i < 80 && t.Rows.Count < 5; i++) await Task.Delay(500);
        _vm.Notice = ""; await Shot("sticks");
        OpenSettings(null, new()); await Shot("settings"); CloseSettings(null, null);

        TabVaults.IsChecked = true; await Shot("_novaults"); NewVault(null, new()); await Shot("_empty"); MakeName.Text = "Family photos"; AddPaths([Demo.Sample()]); await Count(); await Shot("new-vault"); for (int i = 0; i < 2; i++) StepK(new Button { Tag = "1" }, new()); Make(null, new()); if (!AskSheet.IsVisible || t.Busy) throw new Exception("made it without asking"); await Shot("_allneeded"); CloseAsk(null, new()); for (int i = 0; i < 2; i++) StepK(new Button { Tag = "-1" }, new()); Make(null, new()); await Idle(); await Shot("vaults");
        var card = new Button { DataContext = t.Vaults[0] }; ShowInside(card, new()); await Idle(); await Shot("inside");
        EditFromInside(null, new()); Entry E(string n) => _edit!.Entries.First(x => x.Name == "Family photos/" + n); await EditAdd([Demo.Extra()], "Family photos"); _edit!.Remove([E("photo 02.jpg")]); _edit.Move([E("photo 01.jpg")], "Family photos/Holiday 2019"); FilterInside(null, null); await Shot("edit-vault");
        _lastOver = long.MaxValue - 5; Aim("Add to Family photos/Holiday 2019", ((List<InsideRow>)InsideList.ItemsSource!).First(r => r.Entry.Leaf == "Holiday 2019")); for (int i = 0; i < 2; i++) await Task.Delay(100); await Shot("_drop"); Aim(null, null); SaveEdit(null, new()); await Shot("_warn"); AskGo(null, new()); await Idle(); await Shot("_saved"); if (t.Vaults is not [{ CanOpen: true }]) throw new Exception("not saved");
        // A record: put the contents in it, pass a stick on, check it, then tamper with it.
        OpenRecordSheet(t.Vaults[0].V); await Shot("_record0"); NewRecord(null, new()); async Task Entry(int what, string by, string with, string note) { RecordAction.SelectedIndex = what; RecordBy.Text = by; RecordWith.Text = with; RecordNote.Text = note; RecordActionChanged(null, null); await Task.Delay(100); if (!RecordAdd.IsEnabled) throw new Exception("can't add"); await AddToRecord(); }
        await Entry(0, "Ann", "Ben", "First deposit, version 2.1"); if (_record is not { Entries.Count: 1 } || !RecordSaid.Text!.Contains("5 sticks vouch")) throw new Exception("not recorded: " + RecordSaid.Text); var old = File.ReadAllBytes(_recordPath!); await Entry(2, "Ann", "Cara", "Kitchen drawer stick, bag 104, to the office safe"); await Entry(1, "Ben", "", "Quarterly check"); if (!RecordSaid.Text!.StartsWith("All ")) throw new Exception("check: " + RecordSaid.Text); await Shot("record");
        RecordKept.Text = RecordBook.Spaced(_record!.Hashes[0]); FindKept(null, new()); if (!RecordSaid.Text!.StartsWith("It matches entry 1.")) throw new Exception("find"); SaveReadable(null, new()); if (Directory.GetFiles(Demo.Temp, "*record*.txt").Length != 1) throw new Exception("no readable copy"); var full = File.ReadAllBytes(_recordPath!); File.WriteAllBytes(_recordPath!, old); LoadRecord(_recordPath!); if (RecordEntryBox.IsVisible || !RecordVouch.Text!.Contains("later entries")) throw new Exception("cut short: " + RecordVouch.Text); await Shot("record-cut");
        File.WriteAllText(_recordPath!, System.Text.Encoding.UTF8.GetString(full).Replace("Cara", "Dave")); LoadRecord(_recordPath!); if (RecordEntryBox.IsVisible || _record!.Trouble == null || RecordVouch.Text != "") throw new Exception("changed"); await Shot("_changed"); CloseRecord(null, null); File.WriteAllBytes(_recordPath!, full); OpenRecordSheet(t.Vaults[0].V); if (_record is not { Trouble: null, Entries.Count: 3 }) throw new Exception("not read again"); CloseRecord(null, null);

        ShowRestore(t.Vaults[0].V); await Shot("save-copies"); CloseRestore(null, null);
        // Pull the vault's sticks out until it has no spare, then until it won't open.
        DemoMenu(); Demo.Current!.Pull(5); await Until(() => t.Vaults[0].V.Present == 4, "one out"); if (t.HasSaidAction) throw new Exception("warned too early"); Demo.Current.Pull(6); await Until(() => t.Vaults[0].OnTheEdge && t.SaidAction == "What to do", "warned: no spare"); await Shot("vault-edge"); t.SaidGo(); await Shot("_edgehelp"); CloseAsk(null, new());
        Demo.Current.Pull(7); await Until(() => t.Vaults[0].Stuck && t.Said.Contains("won't open now"), "warned: too few"); await Shot("vault-stuck"); _vm.Notice = "Demo mode. These sticks are simulated. Unplug some to see what happens."; var menu = DemoMenu(); if (menu.Items.OfType<MenuItem>().Count(m => ((TextBlock)m.Header!).Text!.StartsWith("Plug in")) != 3 || menu.Items.Count != 9) throw new Exception("demo menu"); await Shot("demo-lab"); _vm.Notice = ""; t.SaidGo(); await Shot("vault-help"); CloseAsk(null, new());
        foreach (int i in new[] { 5, 6, 7 }) Demo.Current.Replug(i); await Until(() => t.Vaults[0].V.Present == 5, "all back"); if (t.HasSaid) throw new Exception("old warning stayed"); await Shot("_allback");

        TabArrays.IsChecked = true; for (int i = 0; i < 40 && !_vm.A.Ready; i++) await Task.Delay(300);
        NewArray(null, new()); ArrayName.Text = "Big folder"; t.Rows[3].On = t.Rows[4].On = false; ArraySize.SelectedIndex = 1; await Shot("new-array"); MakeArray(null, new()); await Idle(); await Task.Delay(1200); await Shot("arrays");
        Demo.Current.Pull(1); await Task.Delay(6000); await Shot("array-short"); Demo.Current.Replug(1); for (int i = 0; i < 60 && _vm.A.List[0].Status is not { Rebuilding: true }; i++) await Task.Delay(300); await Task.Delay(2500); await Shot("array-rebuild");
        for (int i = 0; i < 60 && _vm.A.List[0].Status is { Rebuilding: true }; i++) await Task.Delay(300);

        TabHunt.IsChecked = true; NewHunt(null, new()); MakeName.Text = "Birthday hunt"; MakeMessage.Text = "Look in the shed, behind the blue bike."; string[] clues = ["Where the homework gets done", "Ask grandma nicely", "Next to the spoons"]; for (int i = 0; i < 3; i++) t.Rows[i].Clue = clues[i]; t.Rows[3].On = t.Rows[4].On = false; await Shot("new-hunt"); Make(null, new()); await Idle(); await Shot("hunt");
        TabHealth.IsChecked = true; foreach (var r in t.Rows.Take(2)) r.On = true; CheckHealth(new Button { Tag = "quick" }, new()); await Idle(); await Shot("health");
        ShowNeeds(null, new()); await Shot("needs"); CloseNeeds(null, new()); TabSticks.IsChecked = true; t.Say(""); await Shot("sticks-in-use");
        TabHealth.IsChecked = true; OpenReport(null, null); ReportWhat.Text = "I pulled a stick out of an array and put it back, but it stayed locked."; await Shot("report"); CloseReport(null, null); TabSticks.IsChecked = true;
        // A new stick sets itself up, takes over from a lost one, and then the lost one comes back.
        NoOffers = false; NextOffer(); await Until(() => AskSheet.IsVisible, "offer to set up"); await Shot("new-stick"); AskGo(null, new()); await Until(() => _vm.Cards.Any(c => c.StateText == "Setting up"), "setup"); t.Say(""); await Shot("setting-up");
        await Until(() => t.Rows.Count == 6, "set up"); await Task.Delay(1500); if (AskSheet.IsVisible) throw new Exception("offered with nothing missing");
        TabArrays.IsChecked = true; Demo.Current.Pull(1); await Until(() => AskSheet.IsVisible, "offer to replace"); await Shot("replace-offer"); AskGo(null, new()); await Until(() => _vm.A.List[0].Status is { Rebuilding: true }, "filled in"); await Task.Delay(2500); await Shot("replace-rebuild");
        await Until(() => _vm.A.List[0].Status is { Rebuilding: false } u && u.Pieces.All(p => p == PieceState.Ok), "whole"); await Idle(); await Shot("_whole");
        // The same stick held a vault piece too, so that is offered next. When it comes back, one piece is on two sticks.
        TabVaults.IsChecked = true; await Until(() => AskSheet.IsVisible, "vault offer"); await Shot("vault-offer"); AskGo(null, new()); await Idle(); await Shot("_vaultwhole"); if (t.Vaults[0].V.Present != 5) throw new Exception("vault not whole"); TabArrays.IsChecked = true; Demo.Current.Replug(1); await Until(() => t.HasSaidAction && t.SaidAction == "Choose what to do", "old stick noticed"); await Shot("_back"); t.SaidGo(); await Shot("old-stick"); AskGo(null, new()); await Until(() => _vm.A.List[0].HasSpare, "spare"); await Idle(); await Shot("_spare");
        TabVaults.IsChecked = true; await Until(() => t.Vaults[0].CanTidy, "extra piece"); await Shot("_extra"); AskTidy(new Button { DataContext = t.Vaults[0] }, new()); await Shot("_tidy"); AskGo(null, new()); await Idle(); if (t.Vaults[0] is not { Twice: null, V.Present: 5 }) throw new Exception("extra piece still there"); await Shot("_tidied");
        Demo.Current.Pull(7); await Until(() => t.Vaults[0].CanReplace, "one out again"); AskReplace(new Button { DataContext = t.Vaults[0] }, new()); await Shot("vault-replace"); CloseAsk(null, new()); Demo.Current.Replug(7); await Until(() => t.Vaults[0].V.Present == 5 && t.Rows.Count == 6, "back again"); var was = t.Vaults[0].V.Id; AskNewKey(new Button { DataContext = t.Vaults[0] }, new()); await Shot("_newkey"); AskGo(null, new()); await Idle(); if (t.Vaults is not [{ V.Present: 5 } nk] || nk.V.Id == was) throw new Exception("key not changed"); await Shot("_newkeyed");
        TabSticks.IsChecked = true; await Shot("_sparecard"); TabArrays.IsChecked = true; Demo.Current.Pull(0); for (int i = 0; i < 15; i++) await Task.Delay(1000); if (t.Busy) throw new Exception("spare did not wait"); await Until(() => !_vm.A.List[0].HasSpare && _vm.A.List[0].Info.Pieces.Count == 3, "spare took over"); await Until(() => _vm.A.List[0].Status is { Rebuilding: false } u && u.Pieces.All(p => p == PieceState.Ok), "whole with the spare"); await Shot("_sparein");
        NoOffers = true; var three = t.Rows.Where(r => _vm.A.List[0].Info.Pieces.All(p => p.Place.Key != r.Place.Key)).Select(r => r.Place).ToList(); var m = (await _vm.A.Create("Mirror", ArrayKind.Of("1"), three.Take(2).ToList(), ArrayFiles.MinPiece))!; await Until(() => m.CanCopy, "mirror"); await Shot("_mirror"); AskCopy(new Button { DataContext = m }, new()); await Shot("_copy"); AskGo(null, new()); await Until(() => m.Info.N == 3 && m.Status is { Rebuilding: false, Pieces.Length: 3 } u && u.Pieces.All(p => p == PieceState.Ok), "mirror of three"); await Shot("_mirror3"); await _vm.A.Stop(m);
        ShowClosing(); await Shot("_closing"); ClosingSheet.IsVisible = false; NoOffers = true;
        ShowHashLab(null, null); await _hash!.Find(); await Shot("hash-lab", _hash); _hash.Close();
        ShowHelp(null, null); await Task.Delay(800); await Shot("_help", _help); _help!.GoTo("Arrays"); await Shot("_help2", _help); _help.Close(); // for checking only
        Width = 980; Height = 600; TabArrays.IsChecked = true; await Shot("_small"); OpenSettings(null, new()); await Shot("_small0"); CloseSettings(null, null); NewArray(null, new()); await Shot("_small2"); CloseArraySheet(null, new()); await LookInside(t.Vaults[0].V); StartEdit(); await Shot("_small3"); CloseInside(null, null); OpenReport(null, null); await Shot("_small4"); CloseReport(null, null); TabHealth.IsChecked = true; await Shot("_small5");
        await _vm.A.Stop(_vm.A.List[0]);
    }
}
