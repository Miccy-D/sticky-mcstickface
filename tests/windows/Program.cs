using Sticky.Core; using Sticky.Windows; using System.Diagnostics;
// Run on Windows (or Wine) with the folder of mock launcher files as the only argument.
var dir = args[0].TrimEnd('\\') + "\\"; int bad = 0;
void Clean() { foreach (var p in Process.GetProcessesByName("DT5000_Launcher").Concat(Process.GetProcessesByName("DT5000Svc"))) { p.Kill(); p.WaitForExit(); } foreach (var f in new[] { "submits.txt", "setup.txt", "unlocked.flag", "setup.flag", "linger.flag", "stall.flag", "slow.flag", "stay.flag", "serial.txt" }) File.Delete(dir + f); }
void Case(string name, string pw, UnlockKind want, int submits, int? left = null, Action? prep = null, int locked = 1, int notes = 0, int retry = 60)
{
    Clean(); prep?.Invoke(); int recorded = 0, noted = 0;
    var o = new LauncherUnlocker { Note = (_, _) => noted++, RetryAfter = TimeSpan.FromSeconds(retry), ResultTimeout = TimeSpan.FromSeconds(8), WindowTimeout = TimeSpan.FromSeconds(12) }
        .Unlock(new("k", "s1", dir, null, false), pw, locked, () => File.Exists(dir + "unlocked.flag"), () => recorded++);
    int n = File.Exists(dir + "submits.txt") ? File.ReadAllText(dir + "submits.txt").Length : 0;
    bool ok = o.Kind == want && n == submits && recorded == submits && o.AttemptsLeft == left && noted == notes; if (!ok) bad++;
    Console.WriteLine($"{(ok ? "pass" : "FAIL")}  {name}: {o} submits={n} recorded={recorded} retries={noted}");
}
void Start() { Process.Start(dir + "DT5000_Launcher.exe")!.WaitForExit(); Thread.Sleep(1500); }
Case("right password", "Bob411", UnlockKind.Unlocked, 1);
Case("wrong password", "Wrong99!", UnlockKind.Rejected, 1, 9);
Case("new stick shows setup", "Bob411", UnlockKind.NeedsSetup, 0, prep: () => File.WriteAllText(dir + "setup.flag", ""));
Case("window already open, one stick", "Bob411", UnlockKind.Unlocked, 1, prep: Start);
Case("window already open, two sticks", "Bob411", UnlockKind.Ambiguous, 0, prep: Start, locked: 2);
Case("window never opens the first time", "Bob411", UnlockKind.Unlocked, 1, prep: () => File.WriteAllText(dir + "stall.flag", "1"), notes: 1, retry: 4);
Case("window never opens at all: one retry, nothing submitted", "Bob411", UnlockKind.NoWindow, 0, prep: () => File.WriteAllText(dir + "stall.flag", "5"), notes: 2, retry: 4); // the second note says what was running
Case("window opens late, after the retry began", "Bob411", UnlockKind.Unlocked, 1, prep: () => File.WriteAllText(dir + "slow.flag", ""), notes: 1, retry: 3);
Case("wrong password is never retried", "Wrong99!", UnlockKind.Rejected, 1, 9, retry: 1, notes: 0, prep: Start);
// Kingston's setup window on a new stick. "typed" is what the mock saw.
void Setup(string how, UnlockKind want, string typed, string pw = "Bob411", string serial = "s1", bool finish = true)
{
    Clean(); File.WriteAllText(dir + "setup.flag", how); var stick = new StickInfo("k", "s1", dir, null, false); bool Open() => File.Exists(dir + "unlocked.flag"); string note = "";
    var u = new LauncherUnlocker { Note = (_, t) => note = t, WindowTimeout = TimeSpan.FromSeconds(12), PageTimeout = TimeSpan.FromSeconds(8), FinishTimeout = TimeSpan.FromSeconds(12), OddAfter = TimeSpan.FromSeconds(2) };
    var first = u.Unlock(stick, pw, 1, Open, () => throw new Exception("submitted")); var o = u.SetUp(stick with { Serial = serial }, pw, PasswordRules.Reminder(pw), Open); Thread.Sleep(300);
    var saw = File.Exists(dir + "setup.txt") ? File.ReadAllText(dir + "setup.txt") : ""; bool ok = first.Kind == UnlockKind.NeedsSetup && o.Kind == want && saw == typed; if (!ok) bad++;
    Console.WriteLine($"{(ok ? "pass" : "FAIL")}  setup, {how}{(serial == "s1" ? "" : ", another stick's window")}: {o.Kind} {o.Detail} saw={saw} {note}");
}
const string Hint = "Set up with Sticky McStickface";
Setup("ok", UnlockKind.Unlocked, $"language;licence;password:{Hint};blank;");
Setup("login", UnlockKind.SetUp, $"language;licence;password:{Hint};blank;");
Setup("popup", UnlockKind.NeedsSetup, $"language;licence;password:{Hint};");
Setup("odd", UnlockKind.NeedsSetup, $"language;licence;password:{Hint};");
Setup("extra", UnlockKind.NeedsSetup, "language;licence;");
Setup("format", UnlockKind.NeedsSetup, "language;");
Setup("closes", UnlockKind.NeedsSetup, "language;licence;");
Setup("dead", UnlockKind.NeedsSetup, $"language;licence;password:{Hint};");
Setup("stays", UnlockKind.NeedsSetup, $"language;licence;password:{Hint};blank;");
Setup("ok", UnlockKind.NeedsSetup, "", serial: "s2");
File.Move(dir + "DT5000.zip", dir + "good.zip"); File.Move(dir + "other.zip", dir + "DT5000.zip");
Case("impostor login program", "Bob411", UnlockKind.Error, 0);
Setup("ok", UnlockKind.Error, "");
File.Move(dir + "DT5000.zip", dir + "other.zip"); File.Move(dir + "good.zip", dir + "DT5000.zip");
Clean();
// What happened on real sticks: the app is restarted, a stick is pulled out, and Kingston's old helper is still running when it comes back.
{
    Clean(); File.WriteAllText(dir + "linger.flag", ""); Directory.CreateDirectory(dir + "temp\\s2"); File.Copy(dir + "temp\\s1\\DT5000Svc.exe", dir + "temp\\s2\\DT5000Svc.exe", true);
    UnlockOutcome Go() => new LauncherUnlocker { ResultTimeout = TimeSpan.FromSeconds(8), WindowTimeout = TimeSpan.FromSeconds(12) }.Unlock(new("k", "s1", dir, null, false), "Bob411", 1, () => File.Exists(dir + "unlocked.flag"), () => { });
    var one = Go(); int old = Process.GetProcessesByName("DT5000Svc").Single().Id; File.Move(dir + "linger.flag", dir + "x.flag");
    using var other = Process.Start(dir + "temp\\s2\\DT5000Svc.exe", dir + "temp\\s2")!; Thread.Sleep(1500); foreach (var h in Native.TopWindows()) { Native.GetWindowThreadProcessId(h, out uint o); if (o == other.Id) Native.ShowWindow(h, 0); } // another stick's helper, hidden as usual
    File.Delete(dir + "unlocked.flag"); var two = Go(); File.Delete(dir + "x.flag");
    bool ok = one.Kind == UnlockKind.Unlocked && two.Kind == UnlockKind.Unlocked && !other.HasExited && Process.GetProcesses().All(p => p.Id != old); if (!ok) bad++;
    Console.WriteLine($"{(ok ? "pass" : "FAIL")}  stick comes back while its old helper is still running: {one.Kind}, {two.Kind}, other stick's helper {(other.HasExited ? "was closed" : "left alone")}");
    if (!other.HasExited) other.Kill(); Clean();
}
// What happened on a real PC with 0.6.1: a stick is pulled out, and a brand new one is given its drive letter while the old one's programs are still running.
// Pass a drive letter and a PowerShell script to also do this with a drive that is really detached. The script swaps it for one whose serial.txt says s2.
void Swap(string name, string cd, Action swap)
{
    Clean(); foreach (var s in new[] { "s1", "s2", "s3" }) { Directory.CreateDirectory(dir + "temp\\" + s); if (s != "s1") File.Copy(dir + "temp\\s1\\DT5000Svc.exe", dir + $"temp\\{s}\\DT5000Svc.exe", true); }
    File.WriteAllText(dir + "stay.flag", ""); File.WriteAllText(dir + "linger.flag", ""); var log = new List<string>(); bool Open() => File.Exists(dir + "unlocked.flag");
    LauncherUnlocker U() => new() { Note = (_, t) => log.Add(t), Connected = () => ["s2", "s3"], ResultTimeout = TimeSpan.FromSeconds(8), WindowTimeout = TimeSpan.FromSeconds(12), RetryAfter = TimeSpan.FromSeconds(6) };
    var one = U().Unlock(new("a", "s1", cd, null, false), "Bob411", 1, Open, () => { }); var old = Process.GetProcessesByName("DT5000Svc").Concat(Process.GetProcessesByName("DT5000_Launcher")).Select(p => p.Id).ToList();
    using var other = Process.Start(new ProcessStartInfo(dir + "temp\\s3\\DT5000Svc.exe", dir + "temp\\s3") { UseShellExecute = false })!; Thread.Sleep(1500); foreach (var h in Native.TopWindows()) { Native.GetWindowThreadProcessId(h, out uint o); if (o == other.Id) Native.ShowWindow(h, 0); } // a stick still plugged in
    File.Delete(dir + "linger.flag"); File.Delete(dir + "unlocked.flag"); File.WriteAllText(dir + "setup.flag", "ok"); swap(); bool blocked = Process.GetProcessesByName("DT5000_Launcher").Length == 1;
    var fresh = new StickInfo("b", "s2", cd, null, false); var u = U(); var two = u.Unlock(fresh, "Bob411", 1, Open, () => throw new Exception("submitted")); int tries = log.Count(l => l.Contains("started again")); var done = two.Kind == UnlockKind.NeedsSetup ? u.SetUp(fresh, "Bob411", PasswordRules.Reminder("Bob411"), Open) : two;
    bool ok = one.Kind == UnlockKind.Unlocked && blocked && old.Count == 2 && done.Kind == UnlockKind.Unlocked && tries == 0 && !other.HasExited; ok &= Process.GetProcesses().All(p => !old.Contains(p.Id)); if (!ok) bad++;
    Console.WriteLine($"{(ok ? "pass" : "FAIL")}  {name}: {one.Kind}, {two.Kind}, {done.Kind} {done.Detail} old={old.Count} blocked={blocked} retries={tries} other={(other.HasExited ? "closed" : "left alone")} [{string.Join("; ", log)}]");
    if (!other.HasExited) other.Kill(); Clean();
}
{
    Clean(); File.WriteAllText(dir + "stall.flag", "1"); foreach (var s in new[] { "gone", "s3" }) { Directory.CreateDirectory(dir + "temp\\" + s); File.Copy(dir + "temp\\s1\\DT5000Svc.exe", dir + $"temp\\{s}\\DT5000Svc.exe", true); }
    File.WriteAllText(dir + "stall.flag", "3"); var gone = Process.Start(dir + "temp\\gone\\DT5000Svc.exe", dir)!; Thread.Sleep(800); var here = Process.Start(dir + "temp\\s3\\DT5000Svc.exe", dir)!; Thread.Sleep(800); // both start without a window, and so does the first try
    var o = new LauncherUnlocker { Connected = () => ["s1", "s3"], RetryAfter = TimeSpan.FromSeconds(4), ResultTimeout = TimeSpan.FromSeconds(8), WindowTimeout = TimeSpan.FromSeconds(12) }.Unlock(new("k", "s1", dir, null, false), "Bob411", 1, () => File.Exists(dir + "unlocked.flag"), () => { });
    bool ok = o.Kind == UnlockKind.Unlocked && gone.HasExited && !here.HasExited; if (!ok) bad++; Console.WriteLine($"{(ok ? "pass" : "FAIL")}  a helper whose stick has gone is closed before the retry, others are left: {o.Kind} gone={gone.HasExited} here={!here.HasExited}"); Clean();
}
Swap("new stick takes over a drive letter whose old programs are still running", dir, () => File.WriteAllText(dir + "serial.txt", "s2"));
if (args.Length > 1) { Environment.SetEnvironmentVariable("MOCK_HOME", dir.TrimEnd('\\')); Swap("the same, with a drive that is really detached", args[1] + ":\\", () => { using var p = Process.Start(new ProcessStartInfo("powershell", ["-File", args[2]]) { UseShellExecute = false })!; p.WaitForExit(); }); }
var c = new CredentialStore("StickyTest"); c.Save("Pä$$1"); bool cred = c.Load() == "Pä$$1"; c.Delete(); cred &= c.Load() == null; if (!cred) bad++;
Console.WriteLine((cred ? "pass" : "FAIL") + "  credential store round trip");
Console.WriteLine(new StickScanner().Scan().Count + " sticks scanned without error\n" + (bad == 0 ? "All passed" : bad + " failed")); return bad;
