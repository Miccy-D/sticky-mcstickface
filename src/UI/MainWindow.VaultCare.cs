using Avalonia.Interactivity;
using Sticky.Core;
namespace Sticky.UI;

/// <summary>Says what a missing stick means for a vault as it happens, and how to put it right.</summary>
public partial class MainWindow
{
    static VaultCard? VaultCardOf(object? s) => (s as Avalonia.Controls.Control)?.DataContext as VaultCard;
    readonly Dictionary<string, Dictionary<int, string>> _had = new(); string _vaultSaid = "";

    /// <summary>Speaks up when unplugging a stick leaves a vault unable to open, or one stick away from it.</summary>
    void WatchVaults()
    {
        var plugged = _m.Snapshot().Select(x => x.Stick.Info.Key).ToHashSet(); var hit = new List<VaultCard>();
        foreach (var c in _vm.T.Vaults)
        {
            var id = Vault.Identity(c.V); var now = c.V.Pieces.GroupBy(p => p.Index).ToDictionary(g => g.Key, g => g.First().Place.Key); var was = _had.GetValueOrDefault(id); _had[id] = now;
            if (was != null && was.Count >= c.V.K && now.Count > 0 && c.CanAdvise && was.Any(p => !now.ContainsKey(p.Key) && !plugged.Contains(p.Value))) hit.Add(c);
        }
        foreach (var k in _had.Keys.Except(_vm.T.Vaults.Select(c => Vault.Identity(c.V))).ToList()) _had.Remove(k);
        if (hit.Count == 0) { if (_vaultSaid != "" && _vm.T.Said == _vaultSaid && !_vm.T.Vaults.Any(c => c.CanAdvise)) _vm.T.Say(""); return; } // put right, or all put away
        var worst = hit.OrderBy(c => c.V.Present - c.V.K).First(); var before = _vm.T.JustSaid && _vm.T.Said != _vaultSaid && _vm.A.List.Any(a => _vm.T.Said.Contains(a.Label)) ? _vm.T.Said + " " : ""; // a message about an array and the same stick stays readable
        _vaultSaid = before + (worst.Stuck ? $"{worst.Label} won't open now: {worst.V.Present} of its sticks {(worst.V.Present == 1 ? "is" : "are")} here and it needs {worst.V.K}. A new stick can't replace the missing ones yet." : $"{worst.Label} still opens, but it can't manage without another stick.")
            + (hit.Count > 1 ? $" {hit.Count - 1} more {(hit.Count == 2 ? "vault is" : "vaults are")} affected too." : "");
        _vm.T.Say(_vaultSaid, !worst.Stuck, !worst.Stuck); _vm.T.Offer("What to do", () => Advise(worst.V)); OnLog($"{worst.Label}: {worst.V.Present} of {worst.V.N} pieces here, {worst.V.K} needed, after a stick was unplugged");
    }

    void AdviseVault(object? s, RoutedEventArgs e) { if (VaultCardOf(s) is { } c) Advise(c.V); }
    void Advise(VaultInfo of)
    {
        if (_vm.T.Vaults.FirstOrDefault(c => Vault.Identity(c.V) == Vault.Identity(of)) is not { } c) return; var v = c.V;
        var gone = string.Join("\n", v.Missing.Select(i => "•  " + c.MissingName(i)));
        if (c.Stuck) Ask($"{c.Label} won't open yet", $"{StuckWhy(v)}\n\nNot here:\n{gone}\n\nWhat to do:\n1.  Plug in and unlock {(v.K - v.Present == 1 ? "one" : $"{v.K - v.Present}")} of those sticks. It will open again.\n2.  If any are lost for good, plug in a new stick and choose Replace missing stick.\n3.  Wait for that to finish before you take out or replace another.\n\nIf fewer than {v.K} of its sticks still exist, nobody can open it. Use your other copy of the files.", null, null);
        else if (c.CanReplace) Ask($"{c.Label} needs every stick that's here", $"It still opens. But {(v.N - v.Present == 1 ? "a stick is" : $"{v.N - v.Present} sticks are")} missing, so if one more goes it won't, and new sticks can't fix it then.\n\nNot here:\n{gone}\n\n•  Just put away? There's nothing to do.\n•  Lost for good? Replace it now, while {v.K} pieces are here to rebuild it from.\n•  Swapping several sticks? Do one at a time, and wait for each to finish.", "Replace missing stick", () => AskReplaceIn(c), no: "Not now");
        else _vm.T.Say($"{c.Label} has enough sticks again.");
    }
    static string StuckWhy(VaultInfo v) => $"It needs any {v.K} of its {v.N} pieces, and {(v.Present == 1 ? "1 is" : $"{v.Present} are")} here.\n\nA new stick can't make up the difference. It has no piece of this vault, and a missing piece can only be rebuilt while {v.K} others are plugged in.";
    static string OldStillWorks(VaultInfo v) => $"•  Leave every stick plugged in until it finishes.\n•  Replacing more than one? Do them one at a time. With fewer than {v.K} of its pieces here, nothing can be rebuilt.\n•  The old stick keeps a working piece, and any {v.K} pieces open the vault. If you still have it, plug it in afterwards and choose Remove extra piece.";

    void AskReplace(object? s, RoutedEventArgs e) { if (VaultCardOf(s) is { } c) AskReplaceIn(c); }
    void AskReplaceIn(VaultCard c)
    {
        var v = c.V; if (!c.CanReplace) { Advise(v); return; }
        var others = _vm.T.Rows.Where(r => v.Pieces.All(p => p.Place.Key != r.Place.Key)).ToList(); var spare = others.Where(r => Fits(v, r)).ToList(); var room = VaultCard.Size(Vault.PieceSize(v.Length, v.K) + (1 << 20));
        if (spare.Count == 0) { _vm.T.Say(others.Count == 0 ? $"Plug in and unlock another stick to take the missing one's place. It needs {room} free, and can't be one that already holds a piece of {c.Label}." : $"None of the other sticks has room. {c.Label} needs {room} free on the stick that takes over.", false); return; }
        var missing = v.Missing.ToList(); PickPiece.ItemsSource = missing.Select(i => "Missing: " + c.MissingName(i)).ToList(); PickStick.ItemsSource = spare.Select(r => "Use " + r.Name).ToList(); PickPiece.SelectedIndex = 0; PickStick.SelectedIndex = Math.Max(0, spare.FindIndex(r => _m.IsFresh(r.Place.Key)));
        Ask($"Replace a missing stick in {c.Label}?", "The app rebuilds the missing piece from the others and writes it to the stick you choose. Other files on that stick are left alone.\n\n" + OldStillWorks(v), "Replace it", () => { if (PickPiece.SelectedIndex is >= 0 and var i && PickStick.SelectedIndex is >= 0 and var j) RebuildPiece(v, missing[i], spare[j]); }, true);
    }
    static bool Fits(VaultInfo v, StickRow r) => r.Place.FreeBytes >= Vault.PieceSize(v.Length, v.K) + (1 << 20);
    void RebuildPiece(VaultInfo v, int piece, StickRow to) => _ = _vm.T.Job($"Rebuilding piece {piece} of {v.Label} on {to.Name}. Leave the sticks plugged in.", (p, ct) =>
    {
        Vault.Check(v, false, (piece, to.Place), p, ct); int left = v.N - v.Present - 1;
        return $"Piece {piece} of {v.Label} is now on {to.Name}. " + (left == 0 ? $"All {v.N} pieces are here, so it's safe to swap another stick if you need to." : $"{left} {(left == 1 ? "is" : "are")} still missing. If {(left == 1 ? "that stick is" : "those sticks are")} lost too, replace {(left == 1 ? "it" : "them")} before you take any others out.");
    });

    /// <summary>With a brand new stick here, offers it to a vault that is missing one, or explains why it can't help yet.</summary>
    bool OfferVault(Dictionary<string, StickState> states)
    {
        var fresh = _vm.T.Rows.Where(r => _m.IsFresh(r.Place.Key)).ToList(); if (fresh.Count == 0) return false;
        bool Gone(VaultCard c, int i) => _vm.T.KeyOf(c.V, i) is not { } k || !states.ContainsKey(k);
        foreach (var c in _vm.T.Vaults)
        {
            var v = c.V; if (v.Present == 0 || v.Missing.FirstOrDefault(i => Gone(c, i)) is not (> 0 and var piece)) continue;
            if (fresh.FirstOrDefault(r => v.Pieces.All(p => p.Place.Key != r.Place.Key) && Fits(v, r) && !_offered.Contains($"vault/{r.Place.Key}/{v.Id}")) is not { } r) continue;
            if (_vm.A.List.Any(a => a.Status is { Rebuilding: true })) { LookLater(5); return false; } // one thing at a time on slow sticks
            if (c.Stuck)
            {
                if (!_offered.Add("stuck/" + v.Id)) continue;
                Ask($"{r.Name} can't open {c.Label}", $"{StuckWhy(v)}\n\nPlug in {(v.K - v.Present == 1 ? "one more of its original sticks" : $"{v.K - v.Present} more of its original sticks")} first. Then the app can rebuild a missing piece on {r.Name}.", null, null); return true;
            }
            _offered.Add($"vault/{r.Place.Key}/{v.Id}");
            Ask($"Put a piece of {c.Label} on {r.Name}?", $"{c.Label} is missing {c.MissingName(piece)}. The app can rebuild it on {r.Name}.\n\nIf the missing stick is only kept somewhere else, choose Not now. If it's lost for good, go ahead:\n\n{OldStillWorks(v)}", "Rebuild it here", () => RebuildPiece(v, piece, r), no: "Not now"); return true;
        }
        return false;
    }

    // ---- a new key, so pieces on old or lost sticks stop counting ----
    void AskNewKey(object? s, RoutedEventArgs e)
    {
        if (VaultCardOf(s) is not { } c || !AllHere(c.V)) return; var v = c.V;
        Ask($"Change the key for {c.Label}?", $"The app writes a complete new version with a new random key, checks it, then deletes the old one. Your files stay the same. Do this after losing or replacing a stick, or when someone hands theirs back.\n\n•  Old pieces on other sticks won't count towards the new version.\n•  Someone who already has {v.K} old pieces, or a copy of the files, can still read them. If a secret inside may have been seen, change that too.\n•  Each stick needs room for both versions. Leave them all plugged in until it finishes.", "Change the key", () =>
        {
            var places = _vm.T.Rows.Select(r => r.Place).ToList(); string? warning = null;
            _ = _vm.T.Job($"Changing the key for {v.Label}. Leave the sticks plugged in.", (p, ct) => { (var n, warning) = Vault.NewKey(v, places, p, ct); _vm.T.Forget(v.Id); return $"{v.Label}: " + (warning ?? $"the key has been changed and checked on {n.N} sticks. Old pieces elsewhere no longer count."); });
        });
    }

    // ---- a replaced stick that has come back ----
    void AskTidy(object? s, RoutedEventArgs e)
    {
        if (VaultCardOf(s) is not { CanTidy: true, Twice: { } two } c) return; Piece a = two[0], b = two[1]; string A = NameOf(a), B = NameOf(b);
        Ask($"Remove the extra piece {a.Index}?", $"{A} and {B} both hold piece {a.Index} of {c.Label}. It only counts once, so having both doesn't make the vault safer, and the extra one could be used by someone who finds it.\n\nChoose the stick you no longer want in the vault. The app checks the piece you're keeping first. Other files are left alone.", $"Delete from {A}", () => Tidy(c.V, a, b), alt: $"Delete from {B}", altGo: () => Tidy(c.V, b, a), no: "Keep both");
    }
    string NameOf(Piece p) => _vm.T.Rows.FirstOrDefault(r => r.Place.Key == p.Place.Key)?.Name ?? p.Place.Name;
    void Tidy(VaultInfo v, Piece drop, Piece keep) { string from = NameOf(drop), on = NameOf(keep); _ = _vm.T.Job($"Checking the piece on {on} first", (p, ct) => { Vault.DropExtra(v, drop, keep, p, ct); return $"Piece {drop.Index} of {v.Label} was deleted from {from}. {on} holds it now."; }); }
}
