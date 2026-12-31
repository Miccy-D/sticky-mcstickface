using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using Avalonia.Media;
using Sticky.Core;
namespace Sticky.UI;

public abstract class Notifier : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;
    protected void Raise([CallerMemberName] string? n = null) => PropertyChanged?.Invoke(this, new(n));
}

public sealed class NeedRow(Need n)
{
    public string Name => n.Name; public string Detail => n.Detail; public string? Command => n.Command; public bool HasCommand => n.Command != null;
    public string State => n.State switch { NeedState.Ok => "Ready", NeedState.Optional => "Optional", _ => "Needs attention" };
    public IBrush Tint => Brush.Parse(n.State switch { NeedState.Ok => "#4CCB8F", NeedState.Optional => "#A9B3C0", _ => "#FF7F7F" });
    public IBrush Back => Brush.Parse(n.State switch { NeedState.Ok => "#17332A", NeedState.Optional => "#262D36", _ => "#3B2024" });
}

/// <summary>One line of activity. Anything after a tab is technical detail that only the log file needs.</summary>
public sealed record EventLine(string Time, string Raw)
{
    static readonly System.Text.RegularExpressions.Regex Bad = new(@"\b(could not|couldn't|can't|did not|didn't|failed|isn't responding|unexpectedly|would not|damaged|stopped responding|not accept|has gone|^Linux: Error)\b", System.Text.RegularExpressions.RegexOptions.IgnoreCase), Good = new(@"(\bunlocked|\bis unlocked|checked on|perfect|No problems found|finished|is running|is ready|saved)", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
    public string Text => Raw.Split('\t')[0]; public bool IsProblem => Raw.Contains('\t') || Bad.IsMatch(Raw); public bool IsGood => !IsProblem && Good.IsMatch(Raw);
    public string Sign => IsProblem ? "!" : IsGood ? "✓" : ""; public Avalonia.Media.IBrush Tint => Avalonia.Media.Brush.Parse(IsProblem ? "#FF9C9C" : IsGood ? "#4CCB8F" : "#9BA5B3");
    public string Kind => IsProblem ? "Problem" : IsGood ? "Done" : "";
}

public sealed class Card : Notifier
{
    static readonly IBrush Green = Brush.Parse("#4CCB8F"), Amber = Brush.Parse("#F2B84B"), Red = Brush.Parse("#FF7F7F"), Grey = Brush.Parse("#A9B3C0");
    static readonly IBrush GreenB = Brush.Parse("#17332A"), AmberB = Brush.Parse("#352A15"), RedB = Brush.Parse("#3B2024"), GreyB = Brush.Parse("#262D36");
    StickInfo _i; StickState _s; string _d = ""; bool _hasPw;
    public string Key { get; }
    public string Name { get; set; } = "";
    public Card(StickInfo i) { _i = i; Key = i.Key; }
    public void Update(StickInfo i, StickState s, string detail, string name, bool hasPw)
    {
        if (_i == i && _s == s && _d == detail && _hasPw == hasPw && Name != "") return;
        (_i, _s, _d, _hasPw) = (i, s, detail, hasPw);
        if (Name == "") Name = name;
        Raise(""); // refresh every binding on this card
    }
    public string? DataRoot => _i.DataRoot;
    public string Serial => "Serial " + _i.Serial;
    string _holds = "", _array = "";
    public string Holds => _array != "" ? $"In use by {_array}. Stop it before unplugging." : _holds; public bool HasHolds => ShowSpace && Holds != "";
    public IBrush HoldsTint => _array != "" ? Amber : Grey;
    public void SetHolds(string holds, string array) { if (_holds == holds && _array == array) return; (_holds, _array) = (holds, array); Raise(nameof(Holds)); Raise(nameof(HasHolds)); Raise(nameof(HoldsTint)); }
    public string StateText => _s switch
    {
        StickState.Unlocking when _d != "" => "Setting up", StickState.Settling => "Detecting", StickState.Queued => "Waiting", StickState.NeedsSetup => "Needs setup",
        StickState.NeedsTrust => "Check needed", StickState.NoLetter => "No drive letter", _ => _s.ToString()
    };
    (IBrush, IBrush) Colours => _s switch
    {
        StickState.Unlocked => (Green, GreenB),
        StickState.Paused or StickState.Problem => (Red, RedB),
        StickState.Locked or StickState.Settling => (Grey, GreyB),
        _ => (Amber, AmberB)
    };
    public IBrush Tint => Colours.Item1;
    public IBrush PillBack => Colours.Item2;
    public string Where => (_i.DataRoot is { } d && _i.DataReady ? $"Data {d[..2]}   " : "") + (_i.CdRoot is { } c ? $"Launcher {c[..2]}   " : "") + (_i.Serial.Length > 10 ? "…" + _i.Serial[^8..] : _i.Serial);
    public bool ShowSpace => _s == StickState.Unlocked;
    static string Gb(long b) => (b / 1073741824.0).ToString("0.00") + " GB";
    public string Space => _i.FileSystem == null ? $"{Gb(_i.SizeBytes)}, no readable volume" : $"{Gb(_i.FreeBytes)} free of {Gb(_i.SizeBytes)}, {_i.FileSystem}";
    public double UsedPercent => _i.SizeBytes > 0 && _i.FileSystem != null ? 100.0 * (_i.SizeBytes - _i.FreeBytes) / _i.SizeBytes : 0;
    public string Detail => _d != "" ? _d : _s switch
    {
        StickState.Settling => "Waiting for Windows to finish loading it.",
        StickState.Locked => _hasPw ? "Ready to unlock." : "Set your shared password to unlock this stick.",
        StickState.Queued => "Next in line. Sticks unlock one at a time.",
        StickState.Unlocking => "Kingston's window will open briefly. Leave it to finish.",
        _ => ""
    };
    public bool Busy => _s == StickState.Unlocking;
    public bool CanOpen => _s == StickState.Unlocked && _i.DataRoot != null;
    public string ActionText => _s switch { StickState.NeedsTrust => "Trust this software", StickState.NeedsSetup => "Set it up", StickState.Paused or StickState.Problem => "Try again", _ => "Unlock" };
    public bool HasAction => _s == StickState.NeedsTrust || _hasPw && _s is StickState.Locked or StickState.Paused or StickState.Problem or StickState.NeedsSetup;
    public bool IsSetup => _s == StickState.NeedsSetup;
    public bool IsTrust => _s == StickState.NeedsTrust;
}

public sealed class MainModel : Notifier
{
    public ToolsModel T { get; }
    public ArraysModel A { get; }
    public static string AppVersion { get; } = typeof(MainModel).Assembly.GetName().Version!.ToString(3);
    public string VersionText => "Version " + AppVersion;
    readonly StickManager _m; string _notice = "";
    public ObservableCollection<Card> Cards { get; } = new();
    public ObservableCollection<EventLine> Events { get; } = new();
    public MainModel(StickManager m, Func<StickInfo, string> root, long cap, Action<string> log, IArrayHost arrays) { _m = m; T = new(m, root, cap, log); A = new(m, T, arrays, log); Sync(); }
    public void ShowHolds() { foreach (var c in Cards) c.SetHolds(T.Holds(c.Key), A.Using(c.Key)); }
    public bool AutoUnlock { get => _m.AutoUnlock; set { if (_m.AutoUnlock != value) { _m.AutoUnlock = value; Raise(); } } }
    public bool StayInFront { get => _m.StayInFront; set { if (_m.StayInFront != value) { _m.StayInFront = value; Raise(); } } }
    public bool AutoReplace { get => _m.Read(d => d.AutoReplace); set { if (AutoReplace != value) { _m.Edit(d => d.AutoReplace = value); Raise(); } } }
    public string PasswordButton => _m.HasPassword ? "Change password" : "Set password";
    public string Notice { get => _notice; set { _notice = value; Raise(); } }
    public bool IsEmpty => Cards.Count == 0;
    public string Summary { get; private set; } = "";
    public void Sync()
    {
        var snap = _m.Snapshot();
        foreach (var c in Cards.Where(c => snap.All(s => s.Stick.Info.Key != c.Key)).ToList()) Cards.Remove(c);
        for (int i = 0; i < snap.Count; i++)
        {
            var s = snap[i].Stick;
            var card = Cards.FirstOrDefault(c => c.Key == s.Info.Key);
            if (card == null) Cards.Insert(Math.Min(i, Cards.Count), card = new Card(s.Info));
            card.Update(s.Info, s.State, s.Detail, _m.Name(s.Info), _m.HasPassword);
        }
        int un = snap.Count(s => s.Stick.State == StickState.Unlocked);
        Summary = snap.Count == 0 ? "Waiting for sticks" : $"{snap.Count} plugged in, {un} unlocked";
        Raise(nameof(Summary)); Raise(nameof(IsEmpty)); Raise(nameof(PasswordButton)); T.Sync(); ShowHolds();
    }
    public void AddEvent(string t) { Events.Insert(0, new(DateTime.Now.ToString("HH:mm:ss"), t)); while (Events.Count > 300) Events.RemoveAt(300); }
}
