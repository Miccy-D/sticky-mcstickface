using Sticky.Core;
int bad = 0;
void Test(string name, Action a) { try { a(); Console.WriteLine("pass  " + name); } catch (Exception e) { bad++; Console.WriteLine("FAIL  " + name + ": " + e.Message); } }
void Eq<T>(T want, T got, string what = "") { if (!Equals(want, got)) throw new Exception($"{what} wanted {want}, got {got}"); }
var A = new StickInfo("A", "AAA", "G:\\", "H:\\", false); var B = A with { Key = "B", Serial = "BBB", CdRoot = "I:\\", DataRoot = "J:\\" };

Test("correct password unlocks once", () => { var f = new Fake(A); f.Pump(5); Eq(1, f.Submits); Eq(StickState.Unlocked, f.State("A")); Eq(0, f.Rec("A").Failures); });
Test("each re-plug unlocks again", () => { var f = new Fake(A); f.Pump(3); f.Unplug("A"); f.Pump(1); f.Plug(A); f.Pump(3); Eq(2, f.Submits); Eq(StickState.Unlocked, f.State("A")); });
Test("wrong password: one submission across 12 re-plugs", () => { var f = new Fake(A) { Right = false }; for (int i = 0; i < 12; i++) { f.Pump(4); f.Unplug("A"); f.Pump(1); f.Plug(A); } f.Pump(3); Eq(1, f.Submits); Eq(StickState.Paused, f.State("A")); });
Test("pause survives restart", () => { var p = Path.GetTempFileName(); File.Delete(p); var f = new Fake(A) { Right = false }; f.Build(p); f.Pump(3); f.Build(p); f.Pump(5); Eq(1, f.Submits); Eq(StickState.Paused, f.State("A")); });
Test("crash after submit still counts", () => { var p = Path.GetTempFileName(); File.Delete(p); var f = new Fake(A) { CrashAfterSubmit = true }; f.Build(p); f.Pump(3); f.CrashAfterSubmit = false; f.Build(p); f.Pump(5); Eq(1, f.Submits); });
Test("manual retries stop at the cap", () => { var f = new Fake(A) { Right = false }; f.Pump(3); for (int i = 0; i < 20; i++) { f.M.RequestUnlock("A"); f.Pump(2); } Eq(StickManager.MaxFailures, f.Submits); });
Test("changing password cannot bypass the cap", () => { var f = new Fake(A) { Right = false }; for (int i = 0; i < 20; i++) { f.M.SetPassword("Abc123" + i); f.Pump(3); } Eq(StickManager.MaxFailures, f.Submits); });
Test("success in Kingston's window clears the count", () => { var f = new Fake(A) { Right = false }; f.Pump(3); f.Open("A"); f.Pump(1); Eq(0, f.Rec("A").Failures); Eq(StickState.Unlocked, f.State("A")); });
Test("no submission if the failure can't be recorded", () => { var d = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString()); File.WriteAllText(d, ""); var f = new Fake(A); f.Build(Path.Combine(d, "s.json")); f.Pump(4); Eq(0, f.Submits); });
Test("unknown launcher never gets the password until trusted", () => { var f = new Fake(A) { Print = "other" }; f.Pump(5); Eq(0, f.Calls); Eq(StickState.NeedsTrust, f.State("A")); f.M.Trust("A"); f.Pump(2); Eq(1, f.Submits); });
Test("auto-unlock off means no tries", () => { var f = new Fake(A); f.M.AutoUnlock = false; f.Pump(5); Eq(0, f.Calls); f.M.RequestUnlock("A"); f.Pump(2); Eq(1, f.Submits); });
Test("locked by the user: not reopened", () => { var f = new Fake(A); f.Pump(3); f.Close("A"); f.Pump(5); Eq(1, f.Submits); Eq(StickState.Locked, f.State("A")); });
Test("a one-scan blip changes nothing", () => { var f = new Fake(A, B); f.Pump(4); f.Blink(); f.M.Refresh(); f.Blink(); f.Pump(4); Eq(2, f.Submits); Eq(StickState.Unlocked, f.State("A")); Eq(0, f.Removed); });
Test("sticks locked by a neighbour's re-plug are unlocked again, once", () => { var f = new Fake(A, B); f.Pump(4); for (int i = 1; i <= 3; i++) { f.Unplug("B"); f.Pump(3); f.Plug(B); f.Close("A"); f.Pump(5); Eq(i == 1 ? StickState.Unlocked : StickState.Locked, f.State("A")); Eq(StickState.Unlocked, f.State("B")); } Eq(6, f.Submits); });
Test("two sticks, one failing, stay independent", () => { var f = new Fake(A, B) { WrongFor = "B" }; f.Pump(6); Eq(StickState.Unlocked, f.State("A")); Eq(StickState.Paused, f.State("B")); Eq(2, f.Submits); });
Test("no window is not counted as a failure, nor retried by itself", () => { var f = new Fake(A) { NoWindow = true }; f.Pump(6); Eq(1, f.Calls); Eq(0, f.Rec("A").Failures); Eq(StickState.Problem, f.State("A")); });
Test("new stick: setup by hand, then recognised", () => { var f = new Fake(A) { Setup = true }; f.Pump(5); Eq(StickState.NeedsSetup, f.State("A")); f.Open("A"); f.Pump(1); Eq(StickState.Unlocked, f.State("A")); Eq(0, f.Submits); });
Test("new stick: nothing is set up until the user agrees", () => { var f = new Fake(A) { Setup = true }; f.Pump(5); Eq(0, f.SetUps); f.M.AutoSetup = true; f.M.RequestUnlock("A"); f.Pump(3); Eq(1, f.SetUps); Eq(StickState.Unlocked, f.State("A")); Eq(true, f.M.IsFresh("A")); Eq(0, f.Rec("A").Failures); });
Test("new stick: set up, then logged in if it is still locked", () => { var f = new Fake(A) { Setup = true, SetupLogin = true }; f.M.AutoSetup = true; f.Pump(6); Eq(1, f.SetUps); Eq(1, f.Submits); Eq(StickState.Unlocked, f.State("A")); Eq(true, f.M.IsFresh("A")); });
Test("a stick used before is never set up automatically", () => { var f = new Fake(A); f.M.AutoSetup = true; f.Pump(3); f.Unplug("A"); f.Pump(3); f.Plug(A); f.Setup = true; f.Pump(4); Eq(0, f.SetUps); Eq(StickState.NeedsSetup, f.State("A")); f.M.RequestUnlock("A"); f.Pump(3); Eq(0, f.SetUps); Eq(false, f.M.IsFresh("A")); });
Test("setup: only with known software, a valid password, and once", () =>
{
    var f = new Fake(A) { Setup = true, Print = "other" }; f.M.AutoSetup = true; f.M.Refresh(); f.M.Refresh(); f.M.Trust("A"); f.Pump(3); Eq(0, f.SetUps, "unknown"); f = new Fake(A) { Setup = true, Pw = "weak" }; f.M.AutoSetup = true; f.Pump(4); Eq(0, f.SetUps, "weak");
    f = new Fake(A) { Setup = true, SetupLogin = true, SetupAgain = true }; f.M.AutoSetup = true; f.Pump(12); Eq(1, f.SetUps, "loop"); Eq(StickState.NeedsSetup, f.State("A"));
});
Test("setup finished by hand counts as a new stick", () => { var f = new Fake(A) { Setup = true }; f.Pump(4); f.Open("A"); f.Pump(1); Eq(true, f.M.IsFresh("A")); });
Test("the reminder never resembles the password", () => { foreach (var p in new[] { "Sticky99!", "Usual1!aB", "Bob411", "xSETup1McS usual owner" }) { var h = PasswordRules.Reminder(p); for (int i = 0; i + 3 <= p.Length; i++) if (h.Contains(p.Substring(i, 3), StringComparison.OrdinalIgnoreCase)) throw new Exception(p + " / " + h); } Eq("Set up with Sticky McStickface", PasswordRules.Reminder("Bob411")); });
Test("no password saved: no tries", () => { var f = new Fake(A) { Pw = null }; f.Build(null); f.Pump(4); Eq(0, f.Calls); f.M.SetPassword("Abc123"); f.Pump(3); Eq(1, f.Submits); });
Test("password rules match the manual", () => { Eq(null, PasswordRules.Problem("Bob411")); Eq(null, PasswordRules.Problem("ABC$123")); Eq(false, PasswordRules.Problem("abcdef1") == null); Eq(false, PasswordRules.Problem("Ab1") == null); });
Test("switched off in the app: gone until switched on, and no password is sent", () =>
{
    var f = new Fake(A); f.Pump(3); Eq(1, f.Submits); Eq(true, f.M.SwitchOff("A")); Eq(0, f.M.Snapshot().Count); f.Pump(5); Eq(0, f.M.Snapshot().Count); Eq(true, f.M.IsOff("A")); Eq(0, f.Removed); Eq(false, f.M.SwitchOff("A")); Eq(false, f.M.SwitchOff("none"));
    f.M.SwitchOn("A"); f.Pump(3); Eq(StickState.Unlocked, f.State("A")); Eq(1, f.Submits); Eq(false, f.M.AnyOff);
});
Test("switched off, then really unplugged: it's on again when it comes back", () => { var f = new Fake(A); f.Pump(3); f.M.SwitchOff("A"); f.Unplug("A"); f.Pump(3); Eq(false, f.M.AnyOff); Eq(1, f.Removed); f.Plug(A); f.Pump(3); Eq(StickState.Unlocked, f.State("A")); });
Test("switching off and on doesn't get round a paused password", () => { var f = new Fake(A) { Right = false }; f.Pump(3); Eq(1, f.Submits); for (int i = 0; i < 6; i++) { f.M.SwitchOff("A"); f.Pump(2); f.M.SwitchOn("A"); f.Pump(3); } Eq(1, f.Submits); Eq(StickState.Paused, f.State("A")); });
Test("a locked stick that's switched off still counts as plugged in", () => { var f = new Fake(A); f.Pw = null; f.Build(null); f.Pump(3); f.M.SwitchOff("A"); f.Plug(A with { Key = "Z" }); f.M.SetPassword("Abc123"); f.Pump(3); Eq(2, f.LockedSeen); });
Test("check again: always says what it found", () =>
{
    Checked.Thing V(int n, string l = "Family photos") => new("v" + l, "vault", l, n); Checked.Thing A(int n) => new("a", "array", "Big folder", n); string Say(Checked.Thing[] was, Checked.Thing[] now, string[]? bad = null, string[]? back = null, int sticks = 6) => Checked.Describe(sticks, was, now, bad ?? [], back ?? []);
    Eq("Checked 6 sticks. Nothing has changed.", Say([V(5), A(4)], [V(5), A(4)])); Eq("Checked 1 stick. Nothing has changed.", Say([], [], sticks: 1)); Eq("Checked 6 sticks. Found 1 more piece of Family photos.", Say([V(4)], [V(5)])); Eq("Checked 6 sticks. 2 pieces of Family photos are no longer there.", Say([V(5)], [V(3)]));
    Eq("Checked 6 sticks. Found an array, Big folder, with 4 pieces.", Say([], [A(4)])); Eq("Checked 6 sticks. Big folder is no longer there.", Say([A(4)], [])); Eq("Checked 6 sticks. Asking Desk to rejoin.", Say([A(4)], [A(4)], back: ["Desk"]));
    Eq("Checked 6 sticks. Desk isn't responding. Unplug it, wait a few seconds and plug it back in.", Say([V(5)], [V(5)], bad: ["Desk isn't responding."])); Eq(true, Say([V(5)], [V(5)], bad: ["Desk holds a vault piece that can't be read."]).Contains("won't mend")); Eq(false, Checked.MayPass("Desk holds a vault piece that can't be read.")); Eq(true, Say([], [], sticks: 0).StartsWith("There are no unlocked sticks")); Eq(true, Say([], [V(1, "a"), V(1, "b"), V(1, "c"), V(1, "d")]).EndsWith("There is 1 more change below."));
});
Test("requirements: right advice for each WSL state", () => { Eq("wsl --install", Needs.Wsl(null, false).Command); Eq("wsl --update", Needs.Wsl(null, true).Command); Eq("wsl --install -d Ubuntu", Needs.Wsl("3.0.1", false).Command); Eq(Needs.MdadmCommand, Needs.Wsl("3.0.1", true).Command); foreach (var n in new[] { Needs.Wsl(null, false), Needs.Wsl(null, true), Needs.Wsl("3", false) }) Eq(NeedState.Optional, n.State); Eq(NeedState.Missing, Needs.Letters(1).State); Eq(NeedState.Ok, Needs.Windows(new(10, 0, 19045), true).State); });
VaultTests.Run(Test); RecordTests.Run(Test); HashLabTests.Run(Test); CryptoLabTests.Run(Test); LessonTests.Run(Test);
Console.WriteLine(bad == 0 ? "All passed" : bad + " failed"); return bad;

class Fake : IStickScanner, IUnlocker, ILauncherTrust, IPasswordStore
{
    readonly Dictionary<string, StickInfo> _in = new(); Settings _s = null!; public StickManager M = null!;
    public bool Right = true, CrashAfterSubmit, NoWindow, Setup, SetupLogin, SetupAgain; public string? WrongFor, Pw = "Abc123", Print = StickManager.KnownLauncher; public int Submits, Calls, SetUps, LockedSeen;
    public Fake(params StickInfo[] s) { foreach (var i in s) Plug(i); Build(null); }
    public void Build(string? path) { _s = new Settings(path); M = new StickManager(this, this, this, this, _s); }
    public void Pump(int n) { for (int i = 0; i < n; i++) { M.Refresh(); while (M.ProcessNext()) { } } }
    public void Plug(StickInfo i) => _in[i.Key] = i; public void Unplug(string k) => _in.Remove(k);
    public void Open(string k) => _in[k] = _in[k] with { DataReady = true, SizeBytes = 1 }; public void Close(string k) => _in[k] = _in[k] with { DataReady = false };
    public StickState State(string k) => M.Snapshot().First(x => x.Stick.Info.Key == k).Stick.State; public StickRecord Rec(string k) => _s.For(k);
    public IReadOnlyList<StickInfo> Scan() => _blink ? [] : _in.Values.ToList();
    public UnlockOutcome Unlock(StickInfo s, string p, int n, Func<bool> u, Action before)
    {
        Calls++; LockedSeen = n; if (NoWindow) return new(UnlockKind.NoWindow, "none"); if (Setup) return new(UnlockKind.NeedsSetup, "new");
        before(); Submits++; if (CrashAfterSubmit) throw new Exception("crash");
        if (!Right || WrongFor == s.Key) return new(UnlockKind.Rejected, "no", 9); Open(s.Key); return new(UnlockKind.Unlocked);
    }
    public UnlockOutcome SetUp(StickInfo s, string p, string hint, Func<bool> u) { SetUps++; Setup = SetupAgain; if (SetupLogin) return new(UnlockKind.SetUp); Open(s.Key); return new(UnlockKind.Unlocked); }
    public int Removed; bool _blink; public void Blink() => _blink = !_blink; public void StickRemoved(string k) => Removed++; public string? Fingerprint(StickInfo s) => Print;
    public string? Load() => Pw; public void Save(string p) => Pw = p; public void Delete() => Pw = null;
}
