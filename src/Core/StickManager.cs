namespace Sticky.Core;

public sealed class Stick
{
    public required StickInfo Info { get; set; }
    public StickState State { get; set; } = StickState.Settling;
    public string Detail { get; set; } = "";
    public bool AutoTried { get; set; }
    public bool Requested { get; set; }
    public int ScansSeen { get; set; }
    public string? Fingerprint { get; set; }
    public int Missed { get; set; }   // scans in a row it was not seen
    public int Relocks { get; set; }
    public bool SetUpHere { get; set; } // set up since it was plugged in, so never put through setup again
}

/// <summary>
/// Decides when a password may be submitted. Rules:
///  - one automatic try per insert, never a blind retry;
///  - a failed or unconfirmed try pauses that stick, and the pause survives re-plugging and restarts;
///  - the failure is written to disk before the password is submitted, so a crash cannot hide it;
///  - after MaxFailures the app refuses to submit at all (the DT5000 locks itself at 10).
/// </summary>
public sealed class StickManager
{
    public const int MaxFailures = 5;
    // SHA-256 of DT5000_Launcher.exe + ":" + DT5000.zip , January 2010 release.
    public const string KnownLauncher =
        "60c57b122db456a0285d84e48f5f09312b5a3aafc756a427be152fa42c6cffbe:9bb3a710d92071a3ec14db6bea8ee56b218a58d21b7416d7d183715c78a5e680";

    readonly IStickScanner _scanner; readonly IUnlocker _unlocker; readonly ILauncherTrust _trust;
    readonly IPasswordStore _passwords; readonly Settings _settings;
    readonly object _gate = new();
    readonly Dictionary<string, Stick> _sticks = new();
    long _scan; readonly Dictionary<string, long> _moved = new(); // when each stick last came or went

    public event Action<string>? Log;
    public event Action? Changed;

    public StickManager(IStickScanner scanner, IUnlocker unlocker, ILauncherTrust trust, IPasswordStore passwords, Settings settings)
    {
        (_scanner, _unlocker, _trust, _passwords, _settings) = (scanner, unlocker, trust, passwords, settings);
        HasPassword = passwords.Load() != null; _unlocker.Note = (i, t) => Write($"{Name(i)}: {t}");
    }

    public bool HasPassword { get; private set; }
    public bool AutoUnlock
    {
        get => _settings.Data.AutoUnlock;
        set { lock (_gate) { _settings.Data.AutoUnlock = value; _settings.Save(); } Write(value ? "Auto-unlock on" : "Auto-unlock off"); }
    }

    /// <summary>Sticks that were brand new when this run of the app first saw them.</summary>
    readonly HashSet<string> _fresh = new();
    public bool IsFresh(string key) { lock (_gate) return _fresh.Contains(key); }
    public T Read<T>(Func<SettingsData, T> f) { lock (_gate) return f(_settings.Data); }
    public void Edit(Action<SettingsData> f) { lock (_gate) { f(_settings.Data); _settings.Save(); } }
    public bool AutoSetup { get => Read(d => d.AutoSetup); set { Edit(d => { d.AutoSetup = value; d.AskedSetup = true; }); Write(value ? "New sticks will be set up automatically" : "New sticks won't be set up automatically"); } }

    /// <summary>Why the app won't set this stick up by itself, or null if it may.</summary>
    string? NoSetup(Stick s, string pw)
    {
        var r = Rec(s);
        if (!_settings.Data.AutoSetup) return "New stick. Click Set it up, or finish Kingston's window yourself using your shared password.";
        if (s.Fingerprint != KnownLauncher) return "This stick has a Kingston software version the app hasn't been taught to set up. Finish Kingston's window yourself using your shared password.";
        if (r.Used || r.Failures > 0 || r.Health != null) return "Kingston's setup window has opened, but this stick has been used here before, so the app won't touch it. Setting it up again may erase it.";
        if (s.SetUpHere) return "Kingston's setup window opened a second time, so the app has left it to you.";
        return PasswordRules.Problem(pw) is { } p ? "Your saved password can't be used to set up a stick. " + p : null;
    }

    public bool StayInFront { get => _settings.Data.StayInFront; set { lock (_gate) { _settings.Data.StayInFront = value; _settings.Save(); } } }

    public List<(Stick Stick, StickRecord Record)> Snapshot()
    {
        lock (_gate) return _sticks.Values.OrderBy(s => s.Info.CdRoot).ThenBy(s => s.Info.Key)
            .Select(s => (new Stick { Info = s.Info, State = s.State, Detail = s.Detail },
                          new StickRecord { Nickname = Rec(s).Nickname, Failures = Rec(s).Failures, Paused = Rec(s).Paused, Health = Rec(s).Health })).ToList();
    }

    public string Name(StickInfo i) => _settings.Data.Sticks.TryGetValue(i.Key, out var r) && r.Nickname != "" ? r.Nickname : "Stick " + Tail(i.Serial);
    static string Tail(string s) => s.Length > 6 ? s[^6..] : s;
    StickRecord Rec(Stick s) => _settings.For(s.Info.Key);
    void Write(string m) => Log?.Invoke(m);

    // ---- switched off in the app ----
    // A stick that is switched off is left out of everything, as if it were unplugged. Nothing is sent to it, and Windows still sees it.
    readonly Dictionary<string, (StickInfo Info, int Missed)> _off = new();
    public bool AnyOff { get { lock (_gate) return _off.Count > 0; } }
    public bool IsOff(string key) { lock (_gate) return _off.ContainsKey(key); }
    public List<(string Key, string Name, bool Off)> Switches() { lock (_gate) return _sticks.Values.Select(s => (s.Info, false)).Concat(_off.Values.Select(o => (o.Info, true))).OrderBy(x => x.Item1.CdRoot).ThenBy(x => x.Item1.Key).Select(x => (x.Item1.Key, Name(x.Item1), x.Item2)).ToList(); }
    /// <summary>False if the stick is being unlocked or isn't here.</summary>
    public bool SwitchOff(string key)
    {
        lock (_gate) { if (!_sticks.TryGetValue(key, out var s) || s.State is StickState.Unlocking or StickState.Queued) return false; _off[key] = (s.Info, 0); _sticks.Remove(key); Write($"{Name(s.Info)} switched off in the app. It is still plugged in"); }
        Changed?.Invoke(); return true;
    }
    /// <summary>It comes back as if it had just been plugged in, so the usual password rules apply. A paused stick stays paused.</summary>
    public void SwitchOn(string key) { lock (_gate) { if (!_off.Remove(key, out var o)) return; Write($"{Name(o.Info)} switched on in the app"); } Refresh(); }

    public void Refresh()
    {
        var seen = _scanner.Scan().GroupBy(i => i.Key).ToDictionary(g => g.Key, g => g.First());
        var removed = new List<string>();
        lock (_gate)
        {
            _scan++;
            foreach (var (key, o) in _off.ToList())
            {
                if (seen.Remove(key, out var now)) _off[key] = (now, 0);
                else if (o.Missed > 0) { _off.Remove(key); _moved[key] = _scan; removed.Add(key); Write($"{Name(o.Info)} removed"); } // really unplugged, so it is on again next time
                else _off[key] = (o.Info, 1);
            }
            foreach (var key in _sticks.Keys.Except(seen.Keys).ToList())
            {
                if (_sticks[key].State == StickState.Unlocking) continue; // the unlock worker owns it
                // Windows can lose sight of a stick for a moment while another one is plugged in.
                if (++_sticks[key].Missed < 2) continue;
                _moved[key] = _scan;
                Write($"{Name(_sticks[key].Info)} removed");
                _sticks.Remove(key); removed.Add(key);
            }
            foreach (var (key, info) in seen)
            {
                if (_sticks.TryGetValue(key, out var s) && s.Missed > 0)
                {
                    if (info.DataReady || s.State == StickState.Unlocking) { Write($"{Name(info)} was out of sight for a moment"); s.Missed = 0; }
                    else { Write($"{Name(info)} removed"); _sticks.Remove(key); s = null; } // a quick re-plug
                }
                if (s == null)
                {
                    _moved[key] = _scan;
                    _sticks[key] = s = new Stick { Info = info };
                    Write($"{Name(info)} inserted" + (info.CdRoot != null ? $" ({info.CdRoot[..2]})" : ""));
                }
                bool wasUnlocked = s.State == StickState.Unlocked;
                s.Info = info; s.ScansSeen++;
                if (s.State == StickState.Unlocking) continue; // the unlock worker owns it
                if (info.DataReady)
                {
                    if (!wasUnlocked) { if (s.State == StickState.NeedsSetup) _fresh.Add(key); Set(s, StickState.Unlocked); Cleared(s); Write($"{Name(info)} is unlocked"); }
                    s.AutoTried = true; s.Requested = false;
                    continue;
                }
                if (wasUnlocked) 
                {
                    Set(s, StickState.Locked, "Locked again without being unplugged.");
                    // Another stick coming or going can make Kingston's software lock this one. The password worked before, so allow one more automatic try.
                    var cause = _moved.Where(m => m.Key != key && _scan - m.Value <= 45).Select(m => m.Key).FirstOrDefault();
                    if (cause != null && s.Relocks < 1) { s.Relocks++; s.AutoTried = false; Write($"{Name(info)} was locked when another stick was plugged in or removed. Unlocking it again."); }
                    else Write($"{Name(info)} locked");
                }
                Evaluate(s);
            }
        }
        foreach (var k in removed) _unlocker.StickRemoved(k);
        Changed?.Invoke();
    }

    void Cleared(Stick s)
    {
        var r = Rec(s);
        if (r.Failures != 0 || r.Paused || !r.Used) { r.Failures = 0; r.Paused = false; r.Used = true; _settings.Save(); }
    }

    static void Set(Stick s, StickState st, string detail = "") { s.State = st; s.Detail = detail; }

    void Evaluate(Stick s)
    {
        if (s.State is StickState.Queued or StickState.NeedsSetup or StickState.Problem && !s.Requested) return;
        if (s.ScansSeen < 2) { Set(s, StickState.Settling); return; }           // let both partitions appear
        if (s.Info.CdRoot == null)
        { Set(s, StickState.NoLetter, "Windows gave this stick no drive letter. Free one up, then re-plug it."); return; }
        if (s.Fingerprint == null)
        {
            s.Fingerprint = _trust.Fingerprint(s.Info);
            if (s.Fingerprint == null) { Set(s, StickState.Problem, "Kingston's launcher could not be read from this stick."); return; }
        }
        if (s.Fingerprint != KnownLauncher && !_settings.Data.TrustedLaunchers.Contains(s.Fingerprint))
        { Set(s, StickState.NeedsTrust, "This stick has a Kingston software version this app does not know. Trust it only if you know where the stick came from."); return; }

        var r = Rec(s);
        if (r.Paused && !s.Requested)
        { Set(s, StickState.Paused, s.State == StickState.Paused && s.Detail != "" ? s.Detail : "The last try failed, so auto-unlock is paused for this stick."); return; }
        bool auto = AutoUnlock && !s.AutoTried;
        if (HasPassword && (auto || s.Requested)) { s.AutoTried = true; Set(s, StickState.Queued); }
        else if (s.State != StickState.Locked) Set(s, StickState.Locked);
    }

    /// <summary>Handles one queued stick. Called from a single worker, so sticks unlock one at a time.</summary>
    public bool ProcessNext()
    {
        Stick? s; string? pw; int locked;
        lock (_gate)
        {
            s = _sticks.Values.FirstOrDefault(x => x.State == StickState.Queued);
            if (s == null) return false;
            s.Requested = false;
            pw = _passwords.Load();
            if (pw == null) { HasPassword = false; Set(s, StickState.Locked); return true; }
            if (Rec(s).Failures >= MaxFailures)
            {
                Rec(s).Paused = true; _settings.Save();
                Set(s, StickState.Paused, $"{MaxFailures} failed tries. Use Kingston's own window for this one: the stick locks itself at 10.");
                return true;
            }
            locked = _sticks.Values.Count(x => !x.Info.DataReady) + _off.Values.Count(o => !o.Info.DataReady);
            Set(s, StickState.Unlocking);
        }
        Changed?.Invoke();
        var key = s.Info.Key; var name = Name(s.Info);
        Write($"{name}: unlocking");
        bool submitted = false;
        UnlockOutcome o; bool Open() => _scanner.Scan().Any(i => i.Key == key && i.DataReady);
        try
        {
            o = _unlocker.Unlock(s.Info, pw, locked,
                Open,
                () =>
                {
                    lock (_gate)
                    {
                        var r = Rec(s); r.Failures++; r.Paused = true;
                        _settings.Save(); // throws if it cannot be recorded, which stops the submission
                        submitted = true;
                    }
                });
            if (o.Kind == UnlockKind.NeedsSetup && !submitted)
            {
                string? no; lock (_gate) { no = NoSetup(s, pw); if (no == null) Set(s, StickState.Unlocking, "Setting up this new stick with your shared password. Leave Kingston's window alone and don't unplug it."); }
                if (no != null) o = o with { Detail = no };
                else { Changed?.Invoke(); Write($"{name}: new stick, setting it up"); o = _unlocker.SetUp(s.Info, pw, PasswordRules.Reminder(pw), Open); }
            }
        }
        catch (Exception e) { o = new(UnlockKind.Error, e.Message); }

        lock (_gate)
        {
            if (o.Kind == UnlockKind.SetUp) { _fresh.Add(key); s.SetUpHere = s.Requested = true; Set(s, StickState.Locked, "Set up. Unlocking it now."); }
            else if (o.Kind == UnlockKind.Unlocked) { if (s.State == StickState.Unlocking && s.Detail != "") _fresh.Add(key); Cleared(s); Set(s, StickState.Unlocked); }
            else if (submitted || o.Kind == UnlockKind.Rejected)
                Set(s, StickState.Paused, o.Detail + (o.AttemptsLeft is int n ? $" {n} attempts left before the stick locks." : ""));
            else Set(s, o.Kind == UnlockKind.NeedsSetup ? StickState.NeedsSetup : StickState.Problem, o.Detail);
        }
        Write(o.Kind == UnlockKind.Unlocked ? $"{name} unlocked" : $"{name}: {s.Detail}");
        Changed?.Invoke();
        return true;
    }

    public void RequestUnlock(string key) { lock (_gate) if (_sticks.TryGetValue(key, out var s) && s.State is not (StickState.Unlocking or StickState.Unlocked or StickState.Queued)) { s.Requested = true; Evaluate(s); } Changed?.Invoke(); }

    public void Trust(string key)
    {
        lock (_gate)
        {
            if (!_sticks.TryGetValue(key, out var s) || s.Fingerprint == null) return;
            _settings.Data.TrustedLaunchers.Add(s.Fingerprint); _settings.Save();
            Write($"{Name(s.Info)}: launcher trusted"); Evaluate(s);
        }
        Changed?.Invoke();
    }

    public void Rename(string key, string name) { lock (_gate) { _settings.For(key).Nickname = name.Trim(); _settings.Save(); } }

    public void SaveHealth(string key, HealthResult h) { lock (_gate) { _settings.For(key).Health = h; _settings.Save(); } Changed?.Invoke(); }

    public void SetPassword(string? pw)
    {
        lock (_gate)
        {
            if (pw == null) _passwords.Delete(); else _passwords.Save(pw);
            HasPassword = pw != null;
            // A new password earns a fresh try, but the failure counts stay: the stick still remembers them.
            if (pw != null)
            {
                foreach (var r in _settings.Data.Sticks.Values) r.Paused = false;
                foreach (var s in _sticks.Values) if (s.State is StickState.Paused or StickState.Locked) { s.AutoTried = false; Set(s, StickState.Locked); }
                _settings.Save();
            }
        }
        Write(pw == null ? "Saved password removed" : "Password saved in Windows Credential Manager");
        Changed?.Invoke();
    }
}
