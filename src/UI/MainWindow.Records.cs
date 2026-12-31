using System.Text;
using Avalonia.Controls;
using Avalonia.Input.Platform;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using Sticky.Core;
namespace Sticky.UI;

/// <summary>One entry of a record, as shown in the list.</summary>
public sealed record RecordRow(string Head, string Body, IBrush Tint);

/// <summary>A record of what happened to a vault: what went in, who handled it, and whether it still matches.</summary>
public partial class MainWindow
{
    static readonly (string Name, string Hint)[] Actions =
    [
        ("Deposit", "Reads every file in the vault and records its SHA-256, so any later change can be spotted."),
        ("Check", "Reads the vault again and compares every file with the last deposit."),
        ("Handover", "Someone passes on a stick, a bag or the whole set. Say what, to whom and why."),
        ("Release", "The vault was opened or its contents were given out. Say why, and who agreed."),
        ("Note", "Anything else worth keeping, such as where a stick is stored."),
    ];
    VaultInfo? _recordOf; string? _recordPath; RecordRead? _record; IStorageFolder? _recordFolder;
    void ShowRecord(object? s, RoutedEventArgs e) => OpenRecordSheet(VaultCardOf(s)?.V);
    void ShowRecords(object? s, RoutedEventArgs e) => OpenRecordSheet(null);
    void OpenRecordSheet(VaultInfo? v)
    {
        // Editing a vault or changing its key gives it a new id, so its name and sticks are compared too.
        bool same = v != null && _recordOf is { } o && (o.Id == v.Id || o.Label == v.Label && o.Pieces.Any(p => v.Pieces.Any(x => x.Place.Key == p.Place.Key))); if (!same) { _recordPath = null; _record = null; } _recordOf = v; RecordTitle.Text = v == null ? "Records" : $"Record for {v.Label}"; RecordAction.ItemsSource = Actions.Select(a => a.Name).ToList(); RecordAction.SelectedIndex = v?.CanOpen == true ? 0 : 4;
        RecordBy.Text = RecordWith.Text = RecordNote.Text = RecordKept.Text = ""; RecordSay("", true); if (File.Exists(_recordPath)) LoadRecord(_recordPath); else LayRecord(); RecordSheet.IsVisible = true;
    }
    void CloseRecord(object? s, RoutedEventArgs? e) => RecordSheet.IsVisible = false;
    void RecordSay(string t, bool good) { RecordSaid.Text = t; RecordSaid.Foreground = Brush.Parse(good ? "#9BE3BF" : "#FF9C9C"); RecordSaid.IsVisible = t != ""; }
    List<Place> VouchPlaces => _vm.T.Rows.Select(r => r.Place).Where(p => _recordOf == null || _recordOf.Pieces.Any(x => x.Place.Key == p.Key)).ToList();

    void LayRecord()
    {
        bool open = _record != null; RecordFile.Text = _recordPath == null ? "None open yet." : Path.GetFileName(_recordPath) + (File.Exists(_recordPath) ? "" : " (new)"); ToolTip.SetTip(RecordFile, _recordPath);
        RecordEntryBox.IsVisible = open && _record!.Trouble == null; RecordHistoryBox.IsVisible = open && _record!.Entries.Count > 0; RecordStart.IsVisible = !open; RecordShow.IsVisible = open && File.Exists(_recordPath); RecordCopies.IsVisible = open && _record!.Entries.Count > 0; if (!open) return;
        RecordList.ItemsSource = _record!.Entries.AsEnumerable().Reverse().Select(e => new RecordRow($"{e.Number}. {e.Action}, {e.When.ToLocalTime():d MMM yyyy HH:mm}", string.Join("\n", new[] { "By " + e.By + (e.With == "" ? "" : ", with " + e.With), e.Result, e.Note }.Where(x => x != "")), Brush.Parse(e.Result.StartsWith("DIFFERENT") ? "#FF9C9C" : "#E8EBEF"))).ToList();
        RecordPrint.Text = RecordBook.Spaced(_record.Fingerprint); ShowVouched(); RecordActionChanged(null, null);
    }
    /// <summary>Compares the record with what the sticks here remember of it.</summary>
    WitnessReport Vouched() { var bad = new List<string>(); var w = Witness.Check(_record!, Witness.Read(VouchPlaces, bad)); foreach (var b in bad) OnLog("Record: " + b); return w; }
    void ShowVouched()
    {
        var r = _record!; RecordVouch.Text = ""; if (r.Trouble != null) { RecordSay(r.Trouble + " Find an earlier copy of this file. Don't delete this one: it may show what happened.", false); return; } if (r.Entries.Count == 0) { RecordVouch.Text = ""; return; }
        WitnessReport w; try { w = Vouched(); } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { RecordVouch.Text = "The sticks couldn't be read: " + e.Message; return; }
        static string N(List<string> l) => string.Join(", ", l); var t = w.Bad ? (w.Conflict.Count > 0 ? $"{N(w.Conflict)} {(w.Conflict.Count == 1 ? "remembers" : "remember")} a different history. This record has been rewritten, or it isn't the one those sticks were vouching for." : $"{N(w.Ahead)} {(w.Ahead.Count == 1 ? "remembers" : "remember")} later entries. This is an old copy, or entries have been cut off the end.") + " Nothing can be added to it here."
            : w.Agree.Count > 0 ? $"{N(w.Agree)} {(w.Agree.Count == 1 ? "agrees" : "agree")} with this record." : w.Other.Count > 0 ? "The sticks here vouch for a different record, not this one." : "No stick here vouches for this record yet.";
        RecordVouch.Text = t; RecordVouch.Foreground = Brush.Parse(w.Bad ? "#FF9C9C" : w.Agree.Count > 0 ? "#9BE3BF" : "#F2B84B"); RecordEntryBox.IsVisible = !w.Bad;
    }
    void RecordActionChanged(object? s, SelectionChangedEventArgs? e)
    {
        if (RecordAction.SelectedIndex is not (>= 0 and var i)) return; bool reads = i < 2; RecordHint.Text = Actions[i].Hint + (!reads ? "" : _recordOf == null ? " Open the record from a vault's More menu to use this." : !_recordOf.CanOpen ? " Plug in enough of its sticks first." : i == 1 && _record != null && RecordBook.LastDeposit(_record) == null ? " Add a Deposit first." : "");
        RecordWith.Watermark = i switch { 2 => "Who received it", 3 => "Who agreed to it, or was present", _ => "Who was with you (optional)" }; RecordTyped(null, null);
    }
    void RecordTyped(object? s, TextChangedEventArgs? e)
    {
        int i = RecordAction.SelectedIndex; bool ready = _record is { Trouble: null } && (RecordBy.Text ?? "").Trim() != "" && (i >= 2 || _recordOf?.CanOpen == true) && (i != 1 || RecordBook.LastDeposit(_record) != null) && (i is not (2 or 3) || (RecordWith.Text ?? "").Trim() != "") && (i < 2 || (RecordNote.Text ?? "").Trim() != "");
        RecordAdd.IsEnabled = ready && _vm.T.Idle;
    }

    async void NewRecord(object? s, RoutedEventArgs e)
    {
        try
        {
            var name = string.Concat((_recordOf?.Label ?? "Custody").Select(c => Path.GetInvalidFileNameChars().Contains(c) || "<>:\"/\\|?*".Contains(c) ? '-' : c)) + " record";
            var f = _demo ? null : await StorageProvider.SaveFilePickerAsync(new() { Title = "Where should the record be kept?", SuggestedFileName = name + RecordBook.Extension, DefaultExtension = RecordBook.Extension.TrimStart('.'), SuggestedStartLocation = _recordFolder ?? await StorageProvider.TryGetWellKnownFolderAsync(WellKnownFolder.Documents), ShowOverwritePrompt = false });
            var path = _demo ? Path.Combine(Demo.Temp, name + RecordBook.Extension) : f?.TryGetLocalPath(); if (path == null) return; if (_demo) { Directory.CreateDirectory(Demo.Temp); for (int n = 2; File.Exists(path); n++) path = Path.Combine(Demo.Temp, $"{name} {n}{RecordBook.Extension}"); }
            // Some systems make an empty file when a name is chosen. Anything else there is left alone.
            if (new FileInfo(path) is { Exists: true, Length: > 0 }) { RecordSay("There is already a file with that name. Choose Open to add to it, or pick another name.", false); return; } if (File.Exists(path)) File.Delete(path);
            _recordPath = path; _record = new([], [], null); RecordSay("", true); LayRecord();
        }
        catch (Exception x) when (x is IOException or UnauthorizedAccessException) { RecordSay(x.Message, false); }
    }
    async void OpenRecord(object? s, RoutedEventArgs e)
    {
        try
        {
            if (_demo && Directory.Exists(Demo.Temp)) _recordFolder ??= await StorageProvider.TryGetFolderFromPathAsync(Demo.Temp);
            var got = await StorageProvider.OpenFilePickerAsync(new() { Title = "Open a record", SuggestedStartLocation = _recordFolder ?? await StorageProvider.TryGetWellKnownFolderAsync(WellKnownFolder.Documents), FileTypeFilter = [new("Sticky McStickface record") { Patterns = ["*" + RecordBook.Extension] }] });
            if (got.Count > 0 && got[0].TryGetLocalPath() is { } p) { if (_demo && !Pretend(p)) { RecordSay("That's a real record, so the simulation has left it alone. Open it in the normal app.", false); return; } try { _recordFolder = await got[0].GetParentAsync(); } catch (Exception) { } LoadRecord(p); }
        }
        catch (Exception x) { RecordSay(x.Message, false); }
    }
    void LoadRecord(string path) { try { _record = RecordBook.Read(path); _recordPath = path; RecordKept.Text = ""; RecordSay("", true); LayRecord(); } catch (Exception x) when (x is IOException or UnauthorizedAccessException or InvalidDataException) { _record = null; _recordPath = null; LayRecord(); RecordSay(x.Message, false); } }

    async void AddRecord(object? s, RoutedEventArgs? e) => await AddToRecord();
    async Task AddToRecord()
    {
        if (_record is not { Trouble: null } was || _recordPath is not { } path || !RecordAdd.IsEnabled) return; int i = RecordAction.SelectedIndex; var v = _recordOf; var places = VouchPlaces; string said = "", trouble = ""; bool good = true; RecordRead? now = null;
        var e = new RecordEntry { Action = Actions[i].Name, By = RecordBy.Text ?? "", With = RecordWith.Text ?? "", Note = RecordNote.Text ?? "", Vault = v?.Label ?? "", VaultId = v?.Id.ToString() ?? "", Needed = v?.K ?? 0, Sticks = v?.N ?? 0, App = MainModel.AppVersion };
        RecordSheet.IsVisible = false; // the page underneath shows the progress bar
        bool ok = await _vm.T.Job($"{(i < 2 ? "Reading " + v!.Label + " for its" : "Adding to the")} record. Leave the sticks plugged in.", (p, ct) =>
        {
            try
            {
                if (Witness.Check(was, Witness.Read(places)).Bad) throw new InvalidDataException("The sticks here remember a different history, so nothing was added.");
                if (i < 2)
                {
                    var files = Vault.Hashes(v!, p, ct); e = e with { Contents = RecordBook.ContentsOf(files) };
                    if (i == 0) e = e with { Files = files, Result = $"{files.Count} {(files.Count == 1 ? "file" : "files")} recorded" };
                    else
                    {
                        var d = RecordBook.LastDeposit(was)!; var diff = RecordBook.Compare(d.Files!, files); good = diff.Count == 0;
                        e = e with { Result = good ? $"All {files.Count} files match entry {d.Number}" : $"DIFFERENT from entry {d.Number}. {string.Join(". ", diff.Take(20).Select(InsideRow.Show))}{(diff.Count > 20 ? $". And {diff.Count - 20} more" : "")}" };
                    }
                    ct.ThrowIfCancellationRequested();
                }
                now = RecordBook.Add(path, e, was.Hashes.Count == 0 ? null : was.Fingerprint); var not = Witness.Keep(now, places);
                said = (e.Result == "" ? "" : e.Result + ". ") + $"Entry {now.Entries.Count} is in the record" + (places.Count == 0 ? ". No sticks were here to vouch for it." : not.Count < places.Count ? $", and {places.Count - not.Count} {(places.Count - not.Count == 1 ? "stick vouches" : "sticks vouch")} for it." : ".") + (not.Count > 0 ? $" These couldn't: {string.Join("; ", not)}" : ""); return "";
            }
            catch (OperationCanceledException) { trouble = "Cancelled. Nothing was added."; throw; }
            catch (Exception x) { trouble = x.Message; throw; }
        });
        _vm.T.Say(""); if (now != null) { _record = now; RecordNote.Text = RecordWith.Text = ""; OnLog($"{v?.Label ?? "Record"}: entry {now.Entries.Count} added to its record ({e.Action.ToLowerInvariant()}{(good ? "" : ", files differ")})"); }
        LayRecord(); RecordSay(ok ? said : trouble, ok && good); RecordSheet.IsVisible = true;
    }

    void FindKept(object? s, RoutedEventArgs e)
    {
        if (_record == null) return; int n = RecordBook.Find(_record, RecordKept.Text ?? ""); int all = _record.Entries.Count;
        RecordSay(n == 0 ? "That fingerprint isn't in this record. Check that you copied all 64 characters. If you did, this record isn't the one it came from, or its history has been changed." : n == all ? $"It matches entry {n}, the newest one. Everything here is as it was when that fingerprint was taken." : $"It matches entry {n}. Everything up to there is as it was. {all - n} {(all - n == 1 ? "entry has" : "entries have")} been added since.", n > 0);
    }
    async void CopyPrint(object? s, RoutedEventArgs e) { try { await Clipboard!.SetTextAsync($"{Path.GetFileName(_recordPath)}, entry {_record!.Entries.Count}: {_record.Fingerprint}"); RecordSay("Copied. Send it to someone else, or write it down away from this PC.", true); } catch (Exception x) { RecordSay("Could not copy it: " + x.Message, false); } }
    void ShowRecordFile(object? s, RoutedEventArgs e) { Release(); try { System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("explorer.exe", $"/select,\"{_recordPath}\""))?.Dispose(); } catch (Exception x) { RecordSay("Could not open the folder: " + x.Message, false); } }
    void SaveReadable(object? s, RoutedEventArgs e)
    {
        try { var to = Path.ChangeExtension(_recordPath!, null) + $" {DateTime.Now:yyyyMMdd-HHmmss}.txt"; File.WriteAllText(to, RecordBook.Readable(_record!, Path.GetFileName(_recordPath!)).Replace("\n", Environment.NewLine), new UTF8Encoding(true)); RecordSay($"Saved beside the record as {Path.GetFileName(to)}. It includes the names you typed and the file names.", true); }
        catch (Exception x) when (x is IOException or UnauthorizedAccessException) { RecordSay("Could not save it: " + x.Message, false); }
    }
}
