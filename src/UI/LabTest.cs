using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using Sticky.Core;
namespace Sticky.UI;

/// <summary>Runs with --try-labs. Goes through every lab forwards, backwards and at random, pressing everything, as an impatient person would.</summary>
public partial class MainWindow
{
    /// <summary>Opened by the normal app for one lab: no Learn tab, the guide starts at once, and finishing it closes the window with a code the app understands.</summary>
    internal async Task TryFromApp() { await Task.Delay(1500); if (TabLearn.IsVisible || !GuideBar.IsVisible || _guided?.Key != Program.Lab || LearnHost.IsVisible) { Console.WriteLine("FAIL from the app"); Program.Failed = true; Close(); return; } if (Environment.GetEnvironmentVariable("STICKY_WAIT") != null) await Task.Delay(8000); GuideTo(_guided!.Steps.Count - 1); GuideGo(null, null); }
    internal async Task TryLabs()
    {
        NoOffers = true; int opened = 0, clicks = 0; string at = "the list"; _learn.OpenWeb = _ => opened++; _learn.Practise = _ => { }; TabLearn.IsChecked = true; await Task.Delay(300);
        List<Button> Buttons() => _learn.GetVisualDescendants().OfType<Button>().Where(b => b.IsEffectivelyVisible && b.IsEffectivelyEnabled).ToList();
        void Press(Button b) { clicks++; if (b is ToggleButton t) t.IsChecked = true; else b.RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); }
        try
        {
            // The voices: every line matches its caption, unpacks to the right length, and is heard in full.
            at = "the voices"; if (!Narrator.Lines.Select(l => l.Caption).SequenceEqual(_learn.Lessons.SelectMany(l => l.Watch))) throw new Exception("a caption has changed, so its line must be read again: docs/video/narrate.py --app"); foreach (var v in Narrator.Lines) { at = $"the voice for {v.Key}, part {v.Part}"; var x = Narrator.Decode($"{v.Key}-{v.Part}.opus"); if (Math.Abs(x.Length / (double)Narrator.Rate - v.Seconds) > 0.05 || x.Max() < 6000) throw new Exception($"{x.Length / (double)Narrator.Rate:0.00} seconds, not {v.Seconds}"); }
            at = "sound on"; _learn.Open("raid", 1); var film = _learn.Movie!; Button Find(string s) => Buttons().First(b => b.Content as string == s); double Whole(int p) => Narrator.Lead + film.Voice!.Lengths[p]; await Task.Delay(50); int heard = Narrator.Plays; Press(Find("Start")); if (film.Beat != 0 || Narrator.Plays != heard + 1 || Narrator.LastPlayed < Whole(0)) throw new Exception("part 1 wasn't read in full"); Press(Find("Next")); if (film.Beat != 1 || Narrator.LastPlayed < Whole(1)) throw new Exception("part 2 wasn't read in full"); Press(Find("Auto play")); if (film.Beat != 1 || Math.Abs(Narrator.LastPlayed - film.Length + film.Now) > 0.2) throw new Exception("auto play didn't start at the line"); int halts = Narrator.Stops; TabVaults.IsChecked = true; await Task.Delay(300); if (film.Playing || Narrator.Stops == halts) throw new Exception("still talking on another tab"); TabLearn.IsChecked = true; await Task.Delay(50);
            at = "sound off"; Press(Find("Turn sound off")); heard = Narrator.Plays; Press(Find("Next")); Press(Find("Auto play")); if (Narrator.Plays != heard || !film.Playing) throw new Exception("it still talks"); _learn.Open("pairs", 1); if (_learn.Movie!.Voice != null) throw new Exception("forgot that sound was off"); await Task.Delay(50); Press(Find("Turn sound on")); _learn.Open("quorum", 1); if (_learn.Movie!.Voice == null) throw new Exception("sound didn't come back"); Console.WriteLine($"voices: {Narrator.Lines.Count} lines match");
            if (Program.Lab == null) foreach (var l in _learn.Lessons)
            {
                _learn.Open(l); foreach (int step in new[] { 0, 1, 2, 3, 4, 3, 2, 1, 0, 2, 2, 4, 2 })
                {
                    at = $"{l.Key}, step {step + 1}"; _learn.GoTo(step); await Task.Delay(15);
                    foreach (var b in _learn.Scroll!.GetVisualDescendants().OfType<Button>().ToList()) if (b.IsEffectivelyVisible && b.IsEffectivelyEnabled) Press(b); // on this page only
                    foreach (var big in new[] { "Larger text", "Normal text" }) { Press(Buttons().First(b => b.Content as string == big)); await Task.Delay(5); }
                }
            }
            var dice = new Random(8); for (int i = 0; i < 4000 && Program.Lab == null; i++) { var all = Buttons(); var b = all[dice.Next(all.Count)]; at = $"random press {i}, {b.Content}, in {_learn.Current?.Key ?? "the list"}"; Press(b); if (i % 4 == 0) await Task.Delay(1); }
            if (_learn.Current == null) _learn.Open(_learn.Lessons[0]); at = "the end"; _learn.Home();
            Console.WriteLine($"labs: {clicks} presses, {opened} links, no trouble");
            // Break something on purpose: the app should say so and carry on.
            at = "the safety net"; _breaking = true; _learn.OpenWeb = _ => throw new InvalidOperationException("on purpose"); _learn.Open("raid", 4); await Task.Delay(100); Avalonia.Threading.Dispatcher.UIThread.Post(() => { foreach (var b in _learn.Scroll!.GetVisualDescendants().OfType<Button>().ToList()) Press(b); }); await Task.Delay(300); _breaking = false; if (_learn.Current != null || !_vm.T.Said.StartsWith("That lab stopped working")) throw new Exception("it didn't recover"); Console.WriteLine("safety net: recovered"); _learn.OpenWeb = _ => { };
            at = "the guided labs"; await TryGuides(x => at = x, Program.Lab); Console.WriteLine($"guides: {(Program.Lab ?? "all six")} done from start to finish");
        }
        catch (Exception x) { Console.WriteLine($"FAIL at {at}: {x.GetType().Name}: {x.Message}"); Program.Failed = true; }
    }

    /// <summary>Does the six labs that use the app, with the app's own buttons, and expects the guide to tick off each step that it says it will.</summary>
    async Task TryGuides(Action<string> say, string? only)
    {
        var t = _vm.T; string at = ""; void At(string x) => say(at = x);
        async Task Until(Func<bool> f, string what) { for (int i = 0; i < 100; i++) { if (f()) return; await Task.Delay(200); } throw new Exception("never happened: " + what + ". The app says: " + t.Said); }
        async Task Idle() { do await Task.Delay(300); while (t.Busy); }
        async Task Ticked() { try { await Until(() => _guideDone, "the tick"); } catch (Exception x) { throw new Exception($"{x.Message} Record: {_record?.Entries.Count} entries, {_record?.Trouble}, \"{RecordSaid.Text}\". Open windows: {string.Join(", ", Sheets.Where(w => w.IsVisible).Select(w => w.Name))}"); } }
        async Task Next() { if (_guided!.Steps[_guideStep].When != "") await Ticked(); GuideGo(null, null); if (_guided != null) At($"{_guided.Key}, guide step {_guideStep + 1}"); await Task.Delay(50); }
        var d = Demo.Current!; void Is(bool ok, string what) { if (!ok) throw new Exception(what); }
        void Press(Button b) => b.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Button On() => new() { DataContext = t.Vaults[0] };
        async Task Start(string key) { TabLearn.IsChecked = true; _learn.Open(key, 2); StartGuide(_learn.Current!); At(key + ", guide step 1"); await Task.Delay(50); }
        async Task MakeIt(int sticks) { Is(!_guideDone, "ticked before anything was done"); Is(PointAt("New vault"), "nothing to point at"); GuideAct(null, null); await Task.Delay(300); Is(MakeSheet.IsVisible, "Add sample files didn't open the window"); Is(_sources.Count > 0, "Add sample files added nothing"); int n = 0; if (sticks > 0) foreach (var r in t.Rows) r.On = n++ < sticks; await Task.Delay(200); Make(null, new()); await Task.Delay(200); if (AskSheet.IsVisible) AskGo(null, new()); await Until(() => t.Vaults.Count == 1, "the vault"); await Idle(); }
        async Task End(string key) { Is(_learn.Current?.Key == key && _learn.Step == 3 && !GuideBar.IsVisible, "didn't come back to the Check step"); TabVaults.IsChecked = true; for (int n = 0; n < 3 && t.Vaults.Count > 0; n++) { int was = t.Vaults.Count; AskDelete(On(), new()); await Task.Delay(100); AskGo(null, new()); await Until(() => t.Vaults.Count < was, "tidy up"); await Idle(); } Is(t.Vaults.Count == 0, "a vault was left behind"); await Idle(); }
        async Task Entry(int what, string by, string with) { RecordAction.SelectedIndex = what; RecordBy.Text = by; RecordWith.Text = with; RecordNote.Text = "test"; RecordActionChanged(null, null); await Task.Delay(50); Is(RecordAdd.IsEnabled, "can't add an entry"); int had = _record!.Entries.Count; await AddToRecord(); Is(_record?.Entries.Count == had + 1, "not added: " + RecordSaid.Text); }
        int[] Held() => t.Vaults[0].V.Pieces.Select(p => p.Place.Key[^1] - '0').Distinct().ToArray();
        NoOffers = true; Is(SimBar.IsVisible && SimGlow.IsVisible && Title!.StartsWith("SIMULATION"), "it isn't obvious that this is the simulation"); Is(!Pretend(Path.GetTempPath()) && !Pretend(Demo.Temp + "2/x") && Pretend(Path.Combine(Demo.Temp, "x")), "real files"); DemoArrays.Seconds = 3; await Until(() => t.Rows.Count >= 5, "five sticks"); Is(t.Rows.All(r => Pretend(r.Place.Root)), "a real drive is on the list"); await Until(() => SimSticks.Count() == 9, "nine pretend sticks");
        foreach (var b in SimSticks.ToList()) Press(b); await Until(() => t.Rows.Count == 0, "all unplugged"); PlugAllIn(null, new()); await Until(() => t.Rows.Count >= 5, "all plugged in again");

        if (only is null or "switches")
        {
            // The switches for real sticks, tried on pretend ones: a vault, then an array that survives one and stops at two.
            At("switches"); _chips.Clear(); SimRow.Children.Clear(); _tryReal = true; LaySim(); Is(SimSticks.Count() == 9 && !SimTitle.IsVisible && SwitchFoot.IsVisible, "no switches"); Button Of(string key) => _chips[key].B; TabVaults.IsChecked = true;
            NewVault(null, new()); MakeName.Text = "Switch"; AddFiles(null, new()); await Task.Delay(400); Make(null, new()); await Until(() => t.Vaults.Count == 1, "the vault"); await Idle(); 
            // "Check sticks again" always says what it found.
            async Task Said(string x) { var c = t.LookAgain(); Is(!t.CanCheck && t.CheckLabel.StartsWith("Checking"), "doesn't show that it's checking"); await c; Is(t.CanCheck && t.Said.Contains(x), $"check again should say: {x}"); } var piece = t.Vaults[0].V.Pieces[0].Path;
            await Said("Nothing has changed."); File.Move(piece, piece + ".away"); await Said("1 piece of Switch is no longer there."); File.WriteAllText(piece, "junk"); await Said("won't mend"); Is(!t.CheckNeeded, "amber for something checking can't fix"); File.Delete(piece); File.Move(piece + ".away", piece); await Said("Found 1 more piece of Switch."); await Said("Nothing has changed."); t.Say("");
            var keys = t.Vaults[0].V.Pieces.Select(p => p.Place.Key).ToList(); int need = t.Vaults[0].V.K; foreach (var k in keys.Take(keys.Count - need + 1)) Press(Of(k)); await Until(() => t.Vaults[0].Stuck, "stuck"); ToggleSwitches(null, new()); Is(SimBar.IsVisible, "hid the switches with sticks off"); PlugAllIn(null, new()); await Until(() => t.Vaults[0].V.Present == keys.Count, "whole"); await Idle(); AskDelete(On(), new()); await Task.Delay(100); AskGo(null, new()); await Until(() => t.Vaults.Count == 0, "tidy up"); await Idle();
            TabArrays.IsChecked = true; await Until(() => _vm.A.Ready, "arrays"); NewArray(null, new()); int c = 0; foreach (var r in t.Rows) r.On = c++ < 4; ArrayName.Text = "Switch"; ((RadioButton)ArrayKinds.Children.First(b => ((ArrayKind)b.Tag!).Level == "5")).IsChecked = true; await Task.Delay(200); MakeArray(null, new()); await Until(() => _vm.A.List.Any(a => a.Running && a.Status != null), "the array"); await Idle(); var a = _vm.A.List[0]; var on = a.Info.Pieces.Select(p => p.Place.Key).ToList();
            Press(Of(on[0])); Is(AskSheet.IsVisible, "didn't ask"); CloseAsk(null, new()); Is(!_m.AnyOff, "switched off anyway"); Press(Of(on[0])); AskGo(null, new()); await Until(() => a.Running && a.Status!.Pieces.Contains(PieceState.Out), "running short"); await Idle(); Press(Of(on[0])); await Until(() => a.Status is { Rebuilding: false } u && u.Pieces.All(p => p == PieceState.Ok), "rebuilt"); await Idle();
            Press(Of(on[0])); AskGo(null, new()); await Until(() => a.Status!.Pieces.Contains(PieceState.Out), "short again"); await Idle(); Press(Of(on[1])); Is(AskSheet.IsVisible, "didn't warn"); AskGo(null, new()); await Until(() => !a.Running, "stopped"); PlugAllIn(null, new()); await Until(() => a.Info.Pieces.Count == 4 && t.Rows.Count >= 5, "all on"); await Idle(); AskDeleteArray(new Button { DataContext = a }, new()); await Task.Delay(100); AskGo(null, new()); await Until(() => _vm.A.List.Count == 0, "array gone"); await Idle(); _tryReal = false; _chips.Clear(); SimRow.Children.Clear(); LaySim(); Console.WriteLine("switches: work");
        }
        if (only is null or "quorum") { await Start("quorum"); await MakeIt(5); await Next(); ShowInside(On(), new()); await Ticked(); CloseInside(null, null); await Next(); var h = Held(); foreach (int i in h.Take(2)) Press(SimSticks.ElementAt(i)); await Next(); d.Pull(h[2]); await Next(); d.Replug(h[2]); await Ticked(); d.Replug(h[0]); d.Replug(h[1]); while (_guided != null) await Next(); await Until(() => t.Vaults[0].V.Present == 5 && t.Rows.Count >= 5, "all back"); await End("quorum"); }

        if (only is null or "thief") { await Start("thief"); await MakeIt(3); await Next(); Is(PointAt("Open"), "nothing to point at"); await Next(); var pieces = Directory.GetFiles(Demo.Temp, "*", SearchOption.AllDirectories).Where(f => f.Contains("StickyVault")).ToList(); Is(pieces.Count > 0, "no StickyVault folder to look in"); var raw = System.Text.Encoding.Latin1.GetString(File.ReadAllBytes(pieces[0])); Is(raw.Contains(t.Vaults[0].V.Label) && !raw.Contains("itinerary"), "the piece doesn't show what the lab says"); await Next(); await End("thief"); }

        if (only is null or "history") { await Start("history"); await MakeIt(0); await Next(); ShowRecord(On(), new()); NewRecord(null, new()); await Task.Delay(300); Is(_recordPath != null, "no record"); await Next(); await Entry(0, "Ann", "Ben"); await Entry(2, "Ann", "Cara"); await Entry(4, "Ann", ""); await Ticked(); await Next(); var good = File.ReadAllText(_recordPath!); CloseRecord(null, null); File.WriteAllText(_recordPath!, good.Replace("Cara", "Dara")); ShowRecord(On(), new()); await Ticked(); await Next(); CloseRecord(null, null); File.WriteAllText(_recordPath!, good[..(good.TrimEnd().LastIndexOf('\n') + 1)]); ShowRecord(On(), new()); await Task.Delay(300); Is(RecordVouch.Text!.Contains("later entries"), "the sticks didn't notice the missing entry"); await Next(); await End("history"); }

        if (only is null or "integrity") { await Start("integrity"); await MakeIt(0); await Next(); ShowRecord(On(), new()); NewRecord(null, new()); await Task.Delay(300); await Entry(0, "Ann", "Ben"); await Entry(1, "Ann", ""); await Next(); CloseRecord(null, null); EditVault(On(), new()); await Until(() => _edit != null, "editing"); _edit!.Remove([_edit.Entries.First(x => x.Name.EndsWith("photo 02.jpg"))]); FilterInside(null, null); Is(InsideSave.IsEnabled, "can't save"); SaveEdit(null, new()); await Task.Delay(200); if (AskSheet.IsVisible) AskGo(null, new()); await Idle(); await Next(); ShowRecord(On(), new()); await Task.Delay(200); await Entry(1, "Ann", ""); await Ticked(); Is(RecordSaid.Text!.StartsWith("DIFFERENT"), "the check didn't notice: " + RecordSaid.Text); await Next(); await End("integrity"); }

        if (only is null or "leaver") { await Start("leaver"); await MakeIt(4); await Next(); int gone = Held()[0]; d.Pull(gone); await Next(); await Until(() => t.Vaults[0].CanReplace, "a spare"); Is(PointAt("Replace missing stick"), "nothing to point at"); AskReplace(On(), new()); await Task.Delay(100); AskGo(null, new()); await Idle(); await Next(); d.Replug(gone); await Ticked(); await Idle(); await Next(); d.Pull(gone); await Until(() => t.Vaults[0].Twice == null && t.Rows.Count >= 4, "it's gone again"); AskNewKey(On(), new()); await Task.Delay(100); AskGo(null, new()); await Idle(); await Next(); d.Replug(gone); await Until(() => t.Rows.Count >= 5, "the old stick"); await Task.Delay(1500); Is(t.Vaults.Any(v => v.V.Present == 4 && v.CanOpen), "the vault isn't whole");  await Next(); await End("leaver"); }

        if (only is null or "raid") { await Start("raid"); await Until(() => _vm.A.Ready, "arrays"); Is(PointAt("New array"), "nothing to point at"); NewArray(null, new()); int c = 0; foreach (var r in t.Rows) r.On = c++ < 4; ArrayName.Text = "Lab"; ((RadioButton)ArrayKinds.Children.First(b => ((ArrayKind)b.Tag!).Level == "5")).IsChecked = true; await Task.Delay(200); MakeArray(null, new()); await Ticked(); await Idle(); await Next(); var on = _vm.A.List[0].Info.Pieces.Select(p => p.Place.Key[^1] - '0').ToArray(); d.Pull(on[0]); await Next(); d.Replug(on[0]); await Next(); d.Pull(on[0]); await Task.Delay(1500); d.Pull(on[1]); await Next(); d.Replug(on[0]); d.Replug(on[1]); Is(_learn.Current?.Key == "raid" && _learn.Step == 3, "didn't come back"); }
    }
}
