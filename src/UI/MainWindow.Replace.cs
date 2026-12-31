using Avalonia.Interactivity;
using Sticky.Core;
namespace Sticky.UI;

/// <summary>Setting up new sticks, and putting them to work in place of lost ones.</summary>
public partial class MainWindow
{
    readonly HashSet<string> _offered = new(); readonly Dictionary<string, long> _outSince = new(); internal bool NoOffers; bool _waiting;
    const int SpareWait = 30; // seconds a stick must be out before a spare takes over, so a quick re-plug doesn't trigger it

    void ShowClosing()
    {
        bool arrays = _vm.A.AnyRunning; ClosingTitle.Text = arrays ? "Stopping your arrays, then closing" : "Finishing up, then closing";
        ClosingText.Text = arrays ? "Leave the sticks plugged in until this window closes." : "The current job is stopping and tidying up. Leave the sticks plugged in until this window closes."; ClosingSheet.IsVisible = true;
    }

    // ---- setting up a new stick ----
    bool _behindAfter;
    void GoBehind() { if (!_demo && TryGetPlatformHandle() is { } h) { Release(); Sticky.Windows.LauncherUnlocker.GoBehindKingston(h.Handle); } }
    void AskSetup(string? key)
    {
        Topmost = true; Topmost = _holding; _behindAfter = true; // come out from under Kingston's window
        Ask("Set up new sticks for you?", $"A brand new stick needs Kingston's setup window finished once. The app can do that for every new stick you plug in. It will:\n\n•  accept Kingston's licence for you\n•  use your shared password\n•  leave the contact details blank\n•  set the password reminder to a fixed line that gives nothing away\n\nTo read the licence first, click Next in Kingston's window. If anything there looks unfamiliar, the app stops and leaves it to you. You can turn this off in Settings.", "Agree and set up", () =>
            Try(() => { _m.AutoSetup = true; if (_demo) Demo.Current!.Hurry(); foreach (var s in _m.Snapshot().Where(s => s.Stick.State == StickState.NeedsSetup && (key == null || s.Stick.Info.Key == key))) _m.RequestUnlock(s.Stick.Info.Key); }), no: "I'll do it myself");
    }
    void ToggleSetup(object? s, RoutedEventArgs e)
    {
        if (SetupSwitch.IsChecked != true) { Try(() => _m.AutoSetup = false); return; }
        SetupSwitch.IsChecked = false; CloseSettings(null, null); AskSetup(null);
    }

    // ---- replacing a missing stick in an array ----
    static string Who(ArrayCard c, int i) => c.Sticks.TryGetValue(i, out var s) ? s.Name : $"Stick {i}";
    List<StickRow> Able(ArrayCard c) => _vm.T.Rows.Where(r => ArrayFiles.Fits(c.Info, r.Place)).ToList();
    void AskReplaceStick(object? s, RoutedEventArgs e)
    {
        if (ArrayOf(s) is not { } c) return; var missing = c.Info.Missing.ToList(); var able = Able(c); if (missing.Count == 0) return;
        if (able.Count == 0) { _vm.T.Say($"Plug in and unlock another stick with {VaultCard.Size(c.Info.PieceBytes + ArrayFiles.Reserve)} free first.", false); return; }
        PickPiece.ItemsSource = missing.Select(i => "Missing: " + Who(c, i)).ToList(); PickStick.ItemsSource = able.Select(r => "Use " + r.Name).ToList(); PickPiece.SelectedIndex = 0; PickStick.SelectedIndex = Math.Max(0, able.FindIndex(r => _m.IsFresh(r.Place.Key)));
        Ask($"Replace a missing stick in {c.Label}?", "The stick you choose takes over and is filled in from the others. Its own files are left alone. If the missing stick turns up later, what it holds of this array will be out of date and won't be used.", "Replace it", () =>
        {
            int i = PickPiece.SelectedIndex, j = PickStick.SelectedIndex; if (i >= 0 && j >= 0) _ = _vm.A.PutPiece(c, missing[i], able[j].Place);
        }, true);
    }
    void AskCopy(object? s, RoutedEventArgs e)
    {
        if (ArrayOf(s) is not { } c) return; var able = Able(c); if (able.Count == 0) { _vm.T.Say($"Plug in and unlock another stick with {VaultCard.Size(c.Info.PieceBytes + ArrayFiles.Reserve)} free first.", false); return; }
        PickPiece.ItemsSource = new[] { "One more copy" }; PickStick.ItemsSource = able.Select(r => "On " + r.Name).ToList(); PickPiece.SelectedIndex = PickStick.SelectedIndex = 0;
        Ask($"Add another copy to {c.Label}?", $"{c.Label} will keep its files on {c.Info.N + 1} sticks instead of {c.Info.N}, and any one of them is enough. This makes it safer, not bigger. It can't be undone without making the array again.", "Add it", () => { if (PickStick.SelectedIndex is >= 0 and var j) _ = _vm.A.PutPiece(c, c.Info.N + 1, able[j].Place); }, true);
    }
    void AskOld(object? s, RoutedEventArgs e) { if (ArrayOf(s) is { } c) AskOldStick(c); }
    void AskOldStick(ArrayCard c)
    {
        if (c.Info.Old.Select(p => p.Place).FirstOrDefault() is not { } at) return; int i = c.Info.Old.First(p => p.Place.Key == at.Key).Index; bool whole = c.CanCopy, mirror = c.Info.Kind.Level == "1";
        var now = c.Info.Pieces.FirstOrDefault(p => p.Index == i)?.Place.Name ?? "another stick";
        Ask($"{at.Name} has been replaced", $"{c.Label} uses {now} instead, so what {at.Name} holds of it is out of date and won't be used. Each choice deletes that old piece first. Other files on the stick are left alone.\n\n•  Keep as a spare: it takes over if another stick is missing for {SpareWait} seconds while the array runs.\n" + (mirror && whole ? "•  Add another copy: it joins as one more stick, which makes the mirror safer.\n" : "") + "•  Delete old piece: the stick is free for something else.", "Keep as a spare", () => _ = _vm.A.RetireOld(c, at, true),
            alt: mirror && whole ? "Add another copy" : "Delete old piece", altGo: () => { if (mirror && whole) _ = _vm.A.PutPiece(c, c.Info.N + 1, at); else _ = _vm.A.RetireOld(c, at, false); },
            alt2: mirror && whole ? "Delete old piece" : null, alt2Go: () => _ = _vm.A.RetireOld(c, at, false), no: "Not now");
    }
    void DropSpares(object? s, RoutedEventArgs e) { if (ArrayOf(s) is { } c) { _vm.A.DropSpares(c); _vm.T.Say($"{c.Label} no longer has a spare."); } }

    // ---- noticing by itself ----
    async void LookLater(int seconds) { if (_waiting) return; _waiting = true; await Task.Delay(seconds * 1000); _waiting = false; NextOffer(); }

    /// <summary>Looks for one useful thing to do or offer after sticks change. Each offer is made once.</summary>
    void NextOffer()
    {
        if (NoOffers || _leaving || _left || _vm.T.Busy || Sheets.Any(x => x.IsVisible)) return;
        var snap = _m.Snapshot(); var states = snap.ToDictionary(x => x.Stick.Info.Key, x => x.Stick.State);
        if (states.Values.Contains(StickState.NeedsSetup) && !_m.Read(d => d.AskedSetup)) { Try(() => _m.Edit(d => d.AskedSetup = true)); AskSetup(null); return; }

        // How long has each piece of a running array been out?
        long now = Environment.TickCount64; var outs = new HashSet<string>();
        foreach (var c in _vm.A.List.Where(c => c.Running)) foreach (int i in c.Info.Missing) { var k = $"{c.Info.Id}/{i}"; outs.Add(k); _outSince.TryAdd(k, now); }
        foreach (var k in _outSince.Keys.Where(k => !outs.Contains(k)).ToList()) _outSince.Remove(k);

        // Missing, and not just waiting to be unlocked.
        List<int> Lost(ArrayCard c) => !c.CanReplace ? [] : c.Info.Missing.Where(i => !(c.Sticks.TryGetValue(i, out var s) && states.ContainsKey(s.Key))).ToList();
        foreach (var c in _vm.A.List.Where(c => c.Running && c.HasSpare))
            foreach (int i in Lost(c))
            {
                if (_vm.T.Rows.FirstOrDefault(r => c.Spares.Any(s => s.Key == r.Place.Key) && ArrayFiles.Fits(c.Info, r.Place)) is not { } r) break;
                int wait = SpareWait - (int)((now - _outSince.GetValueOrDefault($"{c.Info.Id}/{i}", now)) / 1000); if (wait > 0) { LookLater(wait + 1); continue; }
                OnLog($"{c.Label}: {Who(c, i)} is missing, so the spare {r.Name} is taking over"); _ = _vm.A.PutPiece(c, i, r.Place); return;
            }

        // Sticks still arriving may be the very ones that look missing.
        if (states.Values.Any(s => s is StickState.Settling or StickState.Queued or StickState.Unlocking)) return;
        foreach (var r in _vm.T.Rows.Where(r => _m.IsFresh(r.Place.Key) && !_offered.Contains(r.Place.Key) && _vm.T.Holds(r.Place.Key) == "").ToList())
        {
            if (_vm.A.List.FirstOrDefault(c => Lost(c).Count > 0 && ArrayFiles.Fits(c.Info, r.Place)) is { } c)
            {
                int i = Lost(c)[0]; _offered.Add(r.Place.Key);
                if (_vm.AutoReplace && c.Running) { OnLog($"{c.Label}: the new stick {r.Name} is taking the place of {Who(c, i)}"); _ = _vm.A.PutPiece(c, i, r.Place); return; }
                Ask($"Use {r.Name} in {c.Label}?", $"{Who(c, i)} is missing from {c.Label}. {r.Name} is new and empty, so it can take over and be filled in from the others.\n\nIf {Who(c, i)} is only somewhere else for now, choose Not now. Once it is replaced, what it holds of this array will be out of date and won't be used.", "Replace it", () => _ = _vm.A.PutPiece(c, i, r.Place), no: "Not now"); return;
            }
            if (_vm.T.Vaults.FirstOrDefault(v => v.CanReplace && r.Place.FreeBytes > v.V.Length / v.V.K + (32L << 20)) is { } v)
            {
                var piece = v.V.Missing.First(); _offered.Add(r.Place.Key);
                Ask($"Put a piece of {v.Label} on {r.Name}?", $"Piece {piece} of {v.Label} isn't plugged in. If its stick is lost or broken, the app can rebuild that piece on {r.Name}, which is new and empty.\n\nOnly do this if the old stick is gone for good. Someone who finds it still has a working piece of this vault. If the stick is just kept somewhere else, choose Not now.", "Rebuild it here", () =>
                    _ = _vm.T.Job($"Rebuilding piece {piece} on {r.Name}", (p, ct) => { Vault.Check(v.V, false, (piece, r.Place), p, ct); return $"Piece {piece} of {v.Label} is now on {r.Name}."; }), no: "Not now"); return;
            }
        }
        foreach (var c in _vm.A.List.Where(c => c.HasOld)) if (_offered.Add("old/" + c.Info.Old[0].Path + c.Info.Old[0].Place.Key) && !_vm.T.HasSaidAction) { _vm.T.Say($"{c.Info.Old[0].Place.Name} is back, but it has been replaced in {c.Label}. Its old piece won't be used."); _vm.T.Offer("Choose what to do", () => AskOldStick(c)); return; }
    }
}
