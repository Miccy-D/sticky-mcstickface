using Sticky.Core;
namespace Sticky.UI;

/// <summary>Simulated sticks for --demo: sticks arrive over a few seconds, one rejects the password, one is new.</summary>
public sealed class Demo : IStickScanner, IUnlocker, ILauncherTrust, IPasswordStore
{
    readonly DateTime _t0 = DateTime.UtcNow; readonly HashSet<int> _open = new(), _out = new();
    public static Demo? Current; public Demo() => Current = this;
    public void Pull(int i) { lock (_open) { _out.Add(i); _open.Remove(i); } } public bool IsOut(int i) { lock (_open) return _out.Contains(i); } public void Replug(int i) { lock (_open) _out.Remove(i); _moved = true; } bool _moved; public void Hurry() => _moved = true;
    string? _pw = "Demo-123";
    public IReadOnlyList<StickInfo> Scan()
    {
        double t = (DateTime.UtcNow - _t0).TotalSeconds; var r = new List<StickInfo>();
        lock (_open)
            for (int i = 0; i < 9; i++)
                if (t > i * 0.5 && !_out.Contains(i))
                    r.Add(new("demo" + i, "001CC0EC34A" + (i * 7919 + 40961).ToString("X"), $"{(char)('G' + i * 2)}:\\", $"{(char)('H' + i * 2)}:\\", _open.Contains(i), 1922000000, 1922000000 - i * 160000000L, "FAT"));
        return r;
    }
    public UnlockOutcome Unlock(StickInfo s, string p, int n, Func<bool> u, Action before)
    {
        int i = s.Key[^1] - '0'; if (i == 8) { for (int w = 0; w < 250 && !_moved; w++) Thread.Sleep(100); return new(UnlockKind.NoWindow, "Kingston's login window did not open. Re-plug the stick, then try again."); } Thread.Sleep(1300);
        if (i == 3 && !_ready) return new(UnlockKind.NeedsSetup, "New stick. Finish Kingston's setup window using your shared password.");
        before();
        if (i == 2) return new(UnlockKind.Rejected, "Kingston's software did not accept the login.", 9);
        lock (_open) _open.Add(i);
        return new(UnlockKind.Unlocked);
    }
    bool _ready;
    public UnlockOutcome SetUp(StickInfo s, string p, string reminder, Func<bool> u) { Thread.Sleep(5000); lock (_open) { _ready = true; _open.Add(3); } return new(UnlockKind.Unlocked); }
    /// <summary>Demo sticks keep their files in a temporary folder.</summary>
    public static readonly string Temp = Path.Combine(Path.GetTempPath(), "StickyDemo-" + Guid.NewGuid().ToString("N")[..8]);
    public static string Sample()
    {
        var d = Path.Combine(Temp, "Family photos"); Directory.CreateDirectory(d);
        for (int i = 1; i <= 12; i++) File.WriteAllBytes(Path.Combine(d, $"photo {i:00}.jpg"), new byte[900000 + i * 12345]);
        var h = Directory.CreateDirectory(Path.Combine(d, "Holiday 2019")).FullName; File.WriteAllText(Path.Combine(h, "itinerary.txt"), "Day 1: beach"); File.WriteAllBytes(Path.Combine(h, "beach.jpg"), new byte[640000]);
        return d;
    }
    public static string Extra()
    {
        var d = Path.Combine(Temp, "More", "Summer 2026"); Directory.CreateDirectory(d); for (int i = 1; i <= 3; i++) File.WriteAllBytes(Path.Combine(d, $"garden {i}.jpg"), new byte[700000 + i * 34567]); return d;
    }
    public static void CleanUp() { try { if (Directory.Exists(Temp)) Directory.Delete(Temp, true); } catch (IOException) { } }
    public static string Folder(StickInfo i) { var d = Path.Combine(Temp, i.Key); Directory.CreateDirectory(d); return d; }
    public void StickRemoved(string key) { }
    public string? Fingerprint(StickInfo s) => s.Key == "demo4" ? "other" : StickManager.KnownLauncher;
    public string? Load() => _pw; public void Save(string p) => _pw = p; public void Delete() => _pw = null;
}

/// <summary>Pretend Linux for --demo. Rebuilds take a few seconds.</summary>
public sealed class DemoArrays : IArrayHost
{
    sealed class Run { public PieceState[] P = []; public DateTime Until; public bool Check; public ArrayInfo A = null!; }
    readonly Dictionary<string, Run> _run = new(); public static double Seconds = 12;
    public HashSet<string> Check() { Thread.Sleep(900); return ArrayKind.All.Select(k => k.Level).ToHashSet(); }
    public void Create(ArrayInfo a) => Start(a, false);
    public void Start(ArrayInfo a, bool force) { Thread.Sleep(700); var p = new PieceState[a.N]; foreach (var x in a.Pieces) p[x.Index - 1] = PieceState.Ok; lock (_run) _run[a.Id] = new() { A = a, P = p }; }
    public string? ShowDrive(ArrayInfo a, long total) => "Z:"; public void HideDrive(string? id) { }
    public bool Drop(string id, int i) { lock (_run) { var r = _run[id]; r.P[i - 1] = PieceState.Out; if (r.P.Count(x => x == PieceState.Ok) >= r.A.Kind.Needed(r.A.N)) return true; _run.Remove(id); return false; } }
    public void Join(string id, ArrayPiece p, int n) { lock (_run) { var r = _run[id]; Array.Resize(ref r.P, Math.Max(n, r.P.Length)); r.P[p.Index - 1] = PieceState.Rebuilding; r.Until = DateTime.UtcNow.AddSeconds(Seconds); } }
    public void Verify(string id) { lock (_run) { var r = _run[id]; r.Check = true; r.Until = DateTime.UtcNow.AddSeconds(Seconds); } }
    public ArrayStatus Status(string id, int n)
    {
        lock (_run)
        {
            var r = _run[id]; double left = (r.Until - DateTime.UtcNow).TotalSeconds; if (left <= 0) { r.Check = false; for (int i = 0; i < r.P.Length; i++) if (r.P[i] == PieceState.Rebuilding) r.P[i] = PieceState.Ok; }
            long total = r.A.Kind.Usable(n, r.A.PieceBytes) * 94 / 100; return new(left > 0 && !r.Check, r.Check, (int)Math.Clamp(100 - 100 * left / Seconds, 0, 100), 0, total * 31 / 100, total, r.P.ToArray());
        }
    }
    public void Stop(string id, bool force) { Thread.Sleep(500); lock (_run) _run.Remove(id); }
    public void InstallTool() => Thread.Sleep(2000); public string FolderFor(ArrayInfo a) => a.FolderName; public void Close() { } public void Dispose() { }
}
