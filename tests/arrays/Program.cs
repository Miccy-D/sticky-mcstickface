using System.Diagnostics; using System.Security.Cryptography; using Sticky.Core;
// Real RAID tests. Run as root on a spare Linux machine, never on one you care about, from the folder holding the pretend sticks.
// It needs mdadm, a "mount.drvfs" stand-in, and a "stick in X" / "stick out X" command that plugs in and pulls out a pretend stick.
int bad = 0; string only = args.FirstOrDefault() ?? "";
void Sh(string c) { using var p = Process.Start(new ProcessStartInfo("bash", ["-c", c]))!; p.WaitForExit(); }
void In(string l) => Sh("stick in " + l); void Out(string l) => Sh("stick out " + l);
Place P(string l) => new(l, "Stick " + l, l + "/", 1L << 32); List<Place> Ps(string ls) => ls.Select(c => P(c.ToString())).ToList();
LinuxArrayHost Host() => new(() => new("bash", ["-s"]), a => "/mnt/wsl/" + a.FolderName, t => Console.WriteLine("      " + t));
void Eq<T>(T want, T got, string what) { if (!Equals(want, got)) throw new Exception($"{what}: wanted {want}, got {got}"); }
void True(bool b, string what) { if (!b) throw new Exception(what); }
string Code(Action a) { try { a(); return "none"; } catch (ArrayException e) { return e.Code; } }
string Put(string dir, string name, int mb) { var b = RandomNumberGenerator.GetBytes(mb << 20); File.WriteAllBytes(Path.Combine(dir, name), b); return Convert.ToHexString(SHA256.HashData(b)); }
string Sum(string dir, string name) { Sh("sync; echo 3 > /proc/sys/vm/drop_caches"); return Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(Path.Combine(dir, name)))); }
ArrayStatus Settle(IArrayHost h, ArrayInfo a) { for (int i = 0; i < 300; i++) { var s = h.Status(a.Id, a.N); if (!s.Rebuilding && !s.Checking) return s; Thread.Sleep(500); } throw new Exception("never settled"); }
void Clean(IArrayHost h) { h.Dispose(); Eq(false, File.ReadAllText("/proc/mdstat").Contains("active"), "array left running"); Eq("", Run("losetup -a"), "loops left"); Eq("", Run("grep sticky /proc/mounts"), "mounts left"); }
string Run(string c) { using var p = Process.Start(new ProcessStartInfo("bash", ["-c", c]) { RedirectStandardOutput = true })!; var t = p.StandardOutput.ReadToEnd(); p.WaitForExit(); return t.Trim(); }
void Test(string name, Action a) { if (!name.Contains(only)) return; var sw = Stopwatch.StartNew(); try { a(); Console.WriteLine($"pass  {name} ({sw.Elapsed.TotalSeconds:0} s)"); } catch (Exception e) { bad++; Console.WriteLine($"FAIL  {name}: {e.Message}"); Sh("cat /proc/mdstat; losetup -a; dmesg | tail -15"); Sh("for m in $(grep -o ' /mnt/wsl/sticky[^ ]*' /proc/mounts); do umount -l $m; done; mdadm --stop --scan; losetup -D"); } foreach (var c in "JKLM") Sh($"rm -rf {c}/StickyArray"); }

foreach (var c in "JKLM") In(c.ToString());
if (only == "install") // removes mdadm, then lets the app add it back; needs to be online
{
    Sh("DEBIAN_FRONTEND=noninteractive apt-get remove -y -q mdadm >/dev/null 2>&1"); var hi = Host(); Test("install", () => { Eq("nomdadm", Code(() => hi.Check()), "before"); hi.InstallTool(); True(hi.Check().Contains("5"), "after"); Clean(hi); }); return bad;
}
using (var h = Host()) Console.WriteLine("Levels here: " + string.Join(",", h.Check()));
var levels = Host() is var h0 ? h0.Check() : null!; h0.Dispose();
foreach (var kind in ArrayKind.All)
{
    if (!levels.Contains(kind.Level)) { Console.WriteLine($"skip  {kind.Raid}: not in this kernel"); continue; }
    Test($"{kind.Raid}: make, save, stop, start again", () =>
    {
        var h = Host(); var a = ArrayFiles.Create("Mum's photos!", kind, Ps("JKLM"[..kind.Min]), ArrayFiles.MinPiece); h.Create(a); var f = h.FolderFor(a);
        var s = h.Status(a.Id, a.N); True(s.Pieces.All(p => p == PieceState.Ok), "not all pieces ok"); True(s.Total > kind.Usable(a.N, a.PieceBytes) * 0.75, $"only {s.Total >> 20} MB usable"); Eq("running", Code(() => h.Start(a, false)), "double start");
        var sum = Put(f, "a.bin", 20); h.Stop(a.Id, false); Eq(false, Directory.Exists(f), "folder left");
        var again = ArrayFiles.Scan(Ps("JKLM")).Single(); Eq("Mum's photos!", again.Name, "name"); h.Start(again, false); Eq(sum, Sum(f, "a.bin"), "file");
        if (kind.Safe) { h.Verify(a.Id); Thread.Sleep(300); Eq(0L, Settle(h, a).Mismatches, "mismatches"); }
        h.Stop(a.Id, false); Eq(a.N, ArrayFiles.Delete(again), "deleted"); Eq(false, Directory.Exists("J/StickyArray"), "folder on stick left"); Clean(h);
    });
}
foreach (var (level, pull) in new[] { ("5", "K"), ("1", "J"), ("6", "KM") })
    Test($"RAID {level}: pull {pull} while in use, save more, put back, rebuild", () =>
    {
        var kind = ArrayKind.Of(level); var h = Host(); var a = ArrayFiles.Create("Test", kind, Ps("JKLM"[..Math.Max(3, kind.Min)]), ArrayFiles.MinPiece); h.Create(a); var f = h.FolderFor(a); var s1 = Put(f, "a", 20);
        foreach (var c in pull) { Out(c.ToString()); True(h.Drop(a.Id, a.Pieces.First(p => p.Place.Key == c.ToString()).Index), "array was lost"); }
        Eq(s1, Sum(f, "a"), "file while short"); var s2 = Put(f, "b", 15); Eq(s2, Sum(f, "b"), "new file while short"); Eq(pull.Length, h.Status(a.Id, a.N).Pieces.Count(p => p == PieceState.Out), "out");
        foreach (var c in pull) { In(c.ToString()); h.Join(a.Id, a.Pieces.First(p => p.Place.Key == c.ToString()), a.N); }
        var s = Settle(h, a); True(s.Pieces.All(p => p == PieceState.Ok), "rebuild: " + string.Join(",", s.Pieces)); h.Verify(a.Id); Thread.Sleep(300); Eq(0L, Settle(h, a).Mismatches, "mismatches");
        // The rebuilt sticks must really hold the data: drop different ones and read again.
        foreach (var p in a.Pieces.Where(p => !pull.Contains(p.Place.Key)).Take(kind.CanLose(a.N))) True(h.Drop(a.Id, p.Index), "lost");
        Eq(s1, Sum(f, "a"), "file from rebuilt sticks"); Eq(s2, Sum(f, "b"), "second file from rebuilt sticks"); h.Stop(a.Id, false); Clean(h);
    });
foreach (var level in new[] { "5", "1", "6" })
    Test($"RAID {level}: replace a lost stick with a new one, then the old one returns", () =>
    {
        var kind = ArrayKind.Of(level); int n = level == "6" ? 4 : level == "5" ? 3 : 2; var used = "JKLM"[..n]; var fresh = "KLMN"[n - 1].ToString(); if (level == "6") In("N"); var h = Host(); var a = ArrayFiles.Create("Rep", kind, Ps(used), ArrayFiles.MinPiece); h.Create(a); var f = h.FolderFor(a); var s1 = Put(f, "a", 20);
        Out("K"); True(h.Drop(a.Id, 2), "lost"); var s2 = Put(f, "b", 10); var left = ArrayFiles.Scan(Ps(used.Replace("K", ""))).Single(); var made = ArrayFiles.Replace(left, 2, P(fresh)); h.Join(a.Id, made, a.N);
        True(Settle(h, a).Pieces.All(p => p == PieceState.Ok), "not whole"); h.Verify(a.Id); Thread.Sleep(300); Eq(0L, Settle(h, a).Mismatches, "mismatches"); True(h.Drop(a.Id, 1), "lost 1"); Eq(s1, Sum(f, "a"), "a from the new stick"); Eq(s2, Sum(f, "b"), "b from the new stick"); h.Stop(a.Id, false);
        In("K"); var all = ArrayFiles.Scan(Ps(used + fresh)).Single(); Eq("K", all.Old.Single().Place.Key, "old one"); h.Start(all, false); True(Settle(h, a).Pieces.All(p => p == PieceState.Ok), "not whole after restart"); Eq(s1, Sum(f, "a"), "a"); Eq(s2, Sum(f, "b"), "b"); h.Stop(a.Id, false); ArrayFiles.Delete(all); Clean(h);
    });
Test("RAID 5: a replacement prepared while stopped is filled in at the next start", () =>
{
    var h = Host(); var a = ArrayFiles.Create("Rep", ArrayKind.Of("5"), Ps("JKL"), ArrayFiles.MinPiece); h.Create(a); var f = h.FolderFor(a); var s1 = Put(f, "a", 20); h.Stop(a.Id, false);
    ArrayFiles.Replace(ArrayFiles.Scan(Ps("JK")).Single(), 3, P("M")); h.Start(ArrayFiles.Scan(Ps("JKM")).Single(), false); True(Settle(h, a).Pieces.All(p => p == PieceState.Ok), "not whole"); True(h.Drop(a.Id, 1), "lost"); Eq(s1, Sum(f, "a"), "a"); h.Stop(a.Id, false); ArrayFiles.Delete(ArrayFiles.Scan(Ps("JKLM")).Single()); Clean(h);
});
Test("mirror: add another copy while it runs, and again while stopped", () =>
{
    var h = Host(); var a = ArrayFiles.Create("Mir", ArrayKind.Of("1"), Ps("JK"), ArrayFiles.MinPiece); h.Create(a); var f = h.FolderFor(a); var s1 = Put(f, "a", 20);
    var p3 = ArrayFiles.Replace(ArrayFiles.Scan(Ps("JK")).Single(), 3, P("L")); var three = ArrayFiles.Scan(Ps("JKL")).Single(); Eq(3, three.N, "n"); h.Join(a.Id, p3, 3); var s = Settle(h, three); True(s.Pieces.Length == 3 && s.Pieces.All(p => p == PieceState.Ok), "three: " + string.Join(",", s.Pieces));
    True(h.Drop(a.Id, 1) && h.Drop(a.Id, 2), "lost"); Eq(s1, Sum(f, "a"), "from the third alone"); h.Stop(a.Id, false); h.Start(three, false); True(Settle(h, three).Pieces.All(p => p == PieceState.Ok), "restart"); h.Stop(a.Id, false);
    ArrayFiles.Replace(ArrayFiles.Scan(Ps("JKL")).Single(), 4, P("M")); var four = ArrayFiles.Scan(Ps("JKLM")).Single(); h.Start(four, false); s = Settle(h, four); True(s.Pieces.Length == 4 && s.Pieces.All(p => p == PieceState.Ok), "four: " + string.Join(",", s.Pieces)); True(h.Drop(a.Id, 1) && h.Drop(a.Id, 2) && h.Drop(a.Id, 3), "lost"); Eq(s1, Sum(f, "a"), "from the fourth alone"); h.Stop(a.Id, false); ArrayFiles.Delete(four); Clean(h);
});
Test("RAID 5: start with one stick missing, then add the out-of-date one", () =>
{
    var h = Host(); var a = ArrayFiles.Create("Test", ArrayKind.Of("5"), Ps("JKL"), ArrayFiles.MinPiece); h.Create(a); var f = h.FolderFor(a); var s1 = Put(f, "a", 10); h.Stop(a.Id, false);
    var two = ArrayFiles.Scan(Ps("JK")).Single(); True(two.CanStart, "two should do"); h.Start(two, false); Eq(s1, Sum(f, "a"), "file"); var s2 = Put(f, "b", 10); h.Stop(a.Id, false);
    h.Start(ArrayFiles.Scan(Ps("JKL")).Single(), false); True(Settle(h, a).Pieces.All(p => p == PieceState.Ok), "stale stick not rebuilt"); h.Drop(a.Id, 1); Eq(s1, Sum(f, "a"), "a"); Eq(s2, Sum(f, "b"), "b"); h.Stop(a.Id, false); Clean(h);
});
Test("RAID 5: two sticks pulled closes it, then it can be recovered", () =>
{
    var h = Host(); var a = ArrayFiles.Create("Test", ArrayKind.Of("5"), Ps("JKL"), ArrayFiles.MinPiece); h.Create(a); var f = h.FolderFor(a); var s1 = Put(f, "a", 10); h.Verify(a.Id); Settle(h, a); Sh("sync"); Thread.Sleep(6000);
    Out("J"); True(h.Drop(a.Id, 1), "first"); Put(f, "b", 5); Out("K"); Eq(false, h.Drop(a.Id, 2), "second"); Eq("notrunning", Code(() => h.Status(a.Id, 3)), "status"); Eq(false, Directory.Exists(f), "folder left");
    In("J"); In("K"); var all = ArrayFiles.Scan(Ps("JKL")).Single(); var c = Code(() => h.Start(all, false)); Console.WriteLine("      plain start: " + c); if (c == "stale") h.Start(all, true); else Eq("none", c, "start");
    Eq(s1, Sum(f, "a"), "file after recovery"); True(Settle(h, a).Pieces.All(p => p == PieceState.Ok), "not whole"); h.Stop(a.Id, false); Clean(h);
});
Test("RAID 5: two very stale pieces are refused without asking", () =>
{
    var h = Host(); var a = ArrayFiles.Create("Test", ArrayKind.Of("5"), Ps("JKL"), ArrayFiles.MinPiece); h.Create(a); h.Drop(a.Id, 1); Put(h.FolderFor(a), "b", 5); h.Stop(a.Id, false);
    Eq("stale", Code(() => h.Start(ArrayFiles.Scan(Ps("JK")).Single(), false)), "start"); Clean(h);
});
Test("stripe: pulling one stick closes it", () => { var h = Host(); var a = ArrayFiles.Create("S", ArrayKind.Of("0"), Ps("JK"), ArrayFiles.MinPiece); h.Create(a); Put(h.FolderFor(a), "a", 5); Out("K"); Eq(false, h.Drop(a.Id, 2), "drop"); Clean(h); In("K"); });
Test("an open file blocks a gentle stop, and is reported honestly when forced", () => { var h = Host(); var a = ArrayFiles.Create("S", ArrayKind.Of("1"), Ps("JK"), ArrayFiles.MinPiece); h.Create(a); using (var o = File.Create(Path.Combine(h.FolderFor(a), "open"))) { Eq("busy", Code(() => h.Stop(a.Id, false)), "stop"); h.Status(a.Id, 2); Eq("held", Code(() => h.Stop(a.Id, true)), "forced stop"); Eq("held", Code(() => h.Stop(a.Id, true)), "again"); } h.Stop(a.Id, false); Eq("notrunning", Code(() => h.Status(a.Id, 2)), "after"); Clean(h); });
Test("an open file when an array breaks is explained, then it starts again", () => { var h = Host(); var a = ArrayFiles.Create("S", ArrayKind.Of("0"), Ps("JK"), ArrayFiles.MinPiece); h.Create(a); var s = Put(h.FolderFor(a), "a", 5); Sh("sync"); using (var o = File.OpenRead(Path.Combine(h.FolderFor(a), "a"))) { Out("K"); Eq(false, h.Drop(a.Id, 2), "drop"); In("K"); Eq("lingering", Code(() => h.Start(ArrayFiles.Scan(Ps("JK")).Single(), false)), "start while held"); } h.Start(ArrayFiles.Scan(Ps("JK")).Single(), false); Eq(s, Sum(h.FolderFor(a), "a"), "file"); h.Stop(a.Id, false); Clean(h); });
Test("closing the app's pipe stops arrays cleanly", () => { var h = Host(); var a = ArrayFiles.Create("S", ArrayKind.Of("5"), Ps("JKL"), ArrayFiles.MinPiece); h.Create(a); var s = Put(h.FolderFor(a), "a", 10); Clean(h); var h2 = Host(); h2.Start(ArrayFiles.Scan(Ps("JKL")).Single(), false); True(h2.Status(a.Id, 3).Pieces.All(p => p == PieceState.Ok), "not clean"); Eq(s, Sum(h2.FolderFor(a), "a"), "file"); Clean(h2); });
Test("two arrays at once, beside other files", () => { File.WriteAllText("J/mine.txt", "hello"); var h = Host(); var a = ArrayFiles.Create("One", ArrayKind.Of("5"), Ps("JKL"), ArrayFiles.MinPiece); var b = ArrayFiles.Create("Two", ArrayKind.Of("1"), Ps("LM"), ArrayFiles.MinPiece); h.Create(a); h.Create(b); var s = Put(h.FolderFor(a), "a", 5); var t = Put(h.FolderFor(b), "a", 5); h.Stop(a.Id, false); Eq(t, Sum(h.FolderFor(b), "a"), "b"); ArrayFiles.Delete(a); h.Stop(b.Id, false); h.Start(b, false); Eq(t, Sum(h.FolderFor(b), "a"), "b again"); Eq("hello", File.ReadAllText("J/mine.txt"), "other file"); Clean(h); });
Test("cancel leaves nothing behind", () => { var c = new CancellationTokenSource(); try { ArrayFiles.Create("C", ArrayKind.Of("1"), Ps("JK"), ArrayFiles.MinPiece, new Stop(c), c.Token); throw new Exception("not cancelled"); } catch (OperationCanceledException) { } Eq(false, Directory.Exists("J/StickyArray") || Directory.Exists("K/StickyArray"), "files left"); });
Console.WriteLine(bad == 0 ? "All passed" : bad + " failed"); return bad;
sealed class Stop(CancellationTokenSource c) : IProgress<double> { public void Report(double v) { if (v > 0.3) c.Cancel(); } }
