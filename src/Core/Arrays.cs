using System.Diagnostics;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
namespace Sticky.Core;

/// <summary>One way of joining sticks together.</summary>
public sealed record ArrayKind(string Level, string Name, string Raid, int Min, string Blurb)
{
    public static readonly ArrayKind[] All =
    [
        new("5", "Shared safety", "RAID 5", 3, "Keeps working if any one stick is lost. The best all-rounder."),
        new("1", "Mirror", "RAID 1", 2, "The same files on every stick. The safest, with the least space."),
        new("6", "Double safety", "RAID 6", 4, "Keeps working if any two sticks are lost."),
        new("0", "Stripe", "RAID 0", 2, "All the space, spread for speed. Lose one stick and everything is gone."),
        new("linear", "Spanned volume", "JBOD", 2, "All the space, joined end to end. Lose one stick and everything is gone."),
    ];
    public static ArrayKind Of(string level) => All.First(k => k.Level == level);
    public int CanLose(int n) => Level switch { "1" => n - 1, "5" => 1, "6" => 2, _ => 0 };
    public int Needed(int n) => n - CanLose(n);
    public bool Safe => Level is "1" or "5" or "6";
    public long Usable(int n, long piece) => Level switch { "1" => piece, "5" => (n - 1) * piece, "6" => (n - 2) * piece, _ => n * piece };
}

public sealed record ArrayPiece(int Index, Place Place, string Path);

public sealed class ArrayInfo
{
    public required string Id; public required string Name; public required ArrayKind Kind; public required int N; public required long PieceBytes; public required DateTime Created;
    public List<ArrayPiece> Pieces = new();
    public bool CanStart => Pieces.Count >= Kind.Needed(N);
    /// <summary>Name of the folder Linux shows the array under.</summary>
    public string FolderName => "sticky-" + (Regex.Replace(Name, "[^A-Za-z0-9]+", "-").Trim('-') is { Length: > 0 } s ? s[..Math.Min(30, s.Length)].TrimEnd('-') + "-" : "") + Id[..4];
}

/// <summary>The files an array keeps on each stick: one large piece and a small description beside it.</summary>
public static class ArrayFiles
{
    public const string Folder = "StickyArray"; public const long Reserve = 16L << 20, MinPiece = 64L << 20, MaxPiece = 3072L << 20; public const int MaxSticks = 16;
    sealed record Label(int Format, string Id, string Name, string Level, int Sticks, int Piece, long Bytes, DateTime Created);
    static string Stem(string id, int i) => $"array-{id}-{i}";

    public static List<ArrayInfo> Scan(IEnumerable<Place> places, List<string>? problems = null)
    {
        var found = new Dictionary<string, ArrayInfo>();
        foreach (var p in places)
            try
            {
                var d = Path.Combine(p.Root, Folder); if (!Directory.Exists(d)) continue;
                foreach (var f in Directory.GetFiles(d, "array-*.json"))
                {
                    Label? l; try { l = JsonSerializer.Deserialize<Label>(File.ReadAllText(f)); } catch (JsonException) { problems?.Add($"An array label on {p.Name} is damaged."); continue; }
                    if (l == null || l.Format != 1 || !Regex.IsMatch(l.Id ?? "", "^[0-9a-f]{32}$") || ArrayKind.All.All(k => k.Level != l.Level) || l.Sticks is < 2 or > MaxSticks || l.Piece < 1 || l.Piece > l.Sticks) { problems?.Add($"An array label on {p.Name} makes no sense."); continue; }
                    var img = Path.Combine(d, Stem(l.Id!, l.Piece) + ".img"); if (!File.Exists(img)) { problems?.Add($"{p.Name} has an array label but its piece is missing."); continue; }
                    if (!found.TryGetValue(l.Id!, out var a)) found[l.Id!] = a = new() { Id = l.Id!, Name = Clean(l.Name), Kind = ArrayKind.Of(l.Level), N = l.Sticks, PieceBytes = l.Bytes, Created = l.Created };
                    if (a.Pieces.All(x => x.Index != l.Piece)) a.Pieces.Add(new(l.Piece, p, img));
                }
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException) { problems?.Add($"{p.Name} could not be read: {e.Message}"); }
        foreach (var a in found.Values) a.Pieces.Sort((x, y) => x.Index - y.Index);
        return found.Values.OrderBy(a => a.Name, StringComparer.CurrentCultureIgnoreCase).ToList();
    }
    static string Clean(string? s) => new((s ?? "").Where(c => !char.IsControl(c) && c is not ('\u202E' or '\u202D')).Take(60).ToArray());

    /// <summary>Writes the pieces, all sticks at once. They must be real zeros: the array relies on that to skip its first sync.</summary>
    public static ArrayInfo Create(string name, ArrayKind kind, IReadOnlyList<Place> places, long piece, IProgress<double>? progress = null, CancellationToken ct = default)
    {
        if (places.Count < kind.Min || places.Count > MaxSticks) throw new ArgumentException($"{kind.Name} needs {kind.Min} to {MaxSticks} sticks.");
        piece = piece >> 20 << 20; if (piece is < MinPiece or > MaxPiece) throw new ArgumentException("Choose a piece size from 64 MB to 3 GB.");
        if (places.FirstOrDefault(p => p.FreeBytes < piece + Reserve) is { } small) throw new IOException($"{small.Name} doesn't have room.");
        var a = new ArrayInfo { Id = Guid.NewGuid().ToString("N"), Name = Clean(name), Kind = kind, N = places.Count, PieceBytes = piece, Created = DateTime.UtcNow };
        for (int i = 0; i < places.Count; i++) a.Pieces.Add(new(i + 1, places[i], Path.Combine(places[i].Root, Folder, Stem(a.Id, i + 1) + ".img")));
        long done = 0, all = piece * places.Count; using var stop = CancellationTokenSource.CreateLinkedTokenSource(ct);
        try
        {
            Task.WaitAll(a.Pieces.Select(p => Task.Factory.StartNew(() =>
            {
                try
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(p.Path)!); var zero = new byte[1 << 20];
                    using (var f = new FileStream(p.Path, FileMode.CreateNew, FileAccess.Write, FileShare.None, 1, FileOptions.WriteThrough))
                    {
                        for (long w = 0; w < piece; w += zero.Length) { stop.Token.ThrowIfCancellationRequested(); f.Write(zero); progress?.Report((double)Interlocked.Add(ref done, zero.Length) / all); }
                        f.Flush(true);
                    }
                    var label = JsonSerializer.SerializeToUtf8Bytes(new Label(1, a.Id, a.Name, kind.Level, a.N, p.Index, piece, a.Created));
                    using var j = new FileStream(Path.ChangeExtension(p.Path, ".json"), FileMode.CreateNew); j.Write(label); j.Flush(true);
                }
                catch (Exception e) when (e is IOException or UnauthorizedAccessException) { stop.Cancel(); throw new IOException($"{p.Place.Name} stopped accepting data: {e.Message}"); }
            }, TaskCreationOptions.LongRunning)).ToArray());
            return a;
        }
        catch (AggregateException e)
        {
            Remove(a); ct.ThrowIfCancellationRequested();
            throw e.Flatten().InnerExceptions.FirstOrDefault(x => x is IOException) ?? e.InnerException!;
        }
    }

    /// <summary>Deletes this array's own files from the sticks present and confirms they are gone. Returns how many pieces went.</summary>
    public static int Delete(ArrayInfo a)
    {
        Remove(a); var left = a.Pieces.Where(p => File.Exists(p.Path)).ToList();
        if (left.Count > 0) throw new IOException($"The array piece on {string.Join(" and ", left.Select(p => p.Place.Name))} could not be deleted. Another program may be using it.");
        return a.Pieces.Count;
    }
    static void Remove(ArrayInfo a)
    {
        foreach (var p in a.Pieces)
            try
            {
                // The label goes last, so a piece that can't be deleted still shows up in the app.
                File.Delete(p.Path); File.Delete(Path.ChangeExtension(p.Path, ".json"));
                var d = Path.GetDirectoryName(p.Path)!; if (Directory.Exists(d) && !Directory.EnumerateFileSystemEntries(d).Any()) Directory.Delete(d);
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
    }
}

public enum PieceState { Out, Ok, Rebuilding, Failed }
public sealed record ArrayStatus(bool Rebuilding, bool Checking, int Percent, long Mismatches, long Used, long Total, PieceState[] Pieces);

/// <summary>Linux refused or could not do something. Code is the helper's short reason.</summary>
public sealed class ArrayException(string code, string message) : IOException(message) { public string Code => code; }

/// <summary>Drive letters for running arrays.</summary>
public interface IArrayDrives { string? Show(string id, string name, string folder, long total); void Hide(string? id); }

public interface IArrayHost : IDisposable
{
    /// <summary>Gives a running array a drive letter if Windows allows it. Returns "Z:", or null if it stays a folder.</summary>
    string? ShowDrive(ArrayInfo a, long total);
    void HideDrive(string? id);
    /// <summary>Checks Linux has what arrays need. Returns the level names it supports.</summary>
    HashSet<string> Check();
    void Create(ArrayInfo a); void Start(ArrayInfo a, bool force);
    /// <summary>Returns false if the array could not carry on without that piece and was closed.</summary>
    bool Drop(string id, int piece);
    void Join(string id, ArrayPiece p); ArrayStatus Status(string id, int n); void Verify(string id); void Stop(string id, bool force);
    void InstallTool(); string FolderFor(ArrayInfo a);
    void Close();
}

/// <summary>Talks to array-helper.sh running inside Linux. One request at a time; closing the pipe makes the helper stop every array.</summary>
public sealed class LinuxArrayHost(Func<ProcessStartInfo> linux, Func<ArrayInfo, string> folder, Action<string> log, IArrayDrives? drives = null) : IArrayHost
{
    readonly object _gate = new(); Process? _p; StreamWriter _in = null!; int _next; readonly Dictionary<int, string> _replies = new(); bool _ended; string _errors = "";
    static string Script() { using var s = typeof(LinuxArrayHost).Assembly.GetManifestResourceStream("array-helper.sh")!; return new StreamReader(s).ReadToEnd().Replace("\r\n", "\n"); }

    void Open()
    {
        if (_p is { HasExited: false } && !_ended) return;
        _p?.Dispose(); var i = linux(); i.RedirectStandardInput = i.RedirectStandardOutput = i.RedirectStandardError = true; i.UseShellExecute = false; i.CreateNoWindow = true;
        i.StandardInputEncoding = i.StandardOutputEncoding = i.StandardErrorEncoding = new UTF8Encoding(false);
        lock (_replies) { _replies.Clear(); _ended = false; _errors = ""; }
        Process p; try { p = Process.Start(i)!; } catch (System.ComponentModel.Win32Exception e) { throw new ArrayException("nowsl", "Linux could not be started: " + e.Message); }
        _p = p; _in = p.StandardInput; _in.NewLine = "\n"; _in.AutoFlush = true;
        p.ErrorDataReceived += (_, e) => { if (!string.IsNullOrWhiteSpace(e.Data)) { log("Linux: " + e.Data); _errors = e.Data; } }; p.BeginErrorReadLine();
        _ = Task.Factory.StartNew(() =>
        {
            try
            {
                while (p.StandardOutput.ReadLine() is { } l)
                {
                    if (l.StartsWith("= ") && l.Split(' ', 3) is { Length: 3 } r && int.TryParse(r[1], out int id)) lock (_replies) { _replies[id] = r[2]; Monitor.PulseAll(_replies); }
                    else if (l.Trim('\0', ' ') is { Length: > 0 } t) { log("Linux: " + t.TrimStart('#', ' ')); if (!l.StartsWith('#')) _errors = t; }
                }
            }
            catch (Exception e) when (e is IOException or ObjectDisposedException) { }
            lock (_replies) { if (_p == p) _ended = true; Monitor.PulseAll(_replies); }
        }, TaskCreationOptions.LongRunning);
        _next = 0; try { _in.Write(Script() + "\n"); } catch (IOException) { }
        Wait(0, 90);
    }
    string Wait(int id, int seconds)
    {
        long end = Environment.TickCount64 + seconds * 1000L;
        lock (_replies)
            while (true)
            {
                if (_replies.Remove(id, out var r)) return r;
                if (_ended) throw new ArrayException("ended", "Linux stopped unexpectedly." + (_errors != "" ? " It said: " + _errors : ""));
                int left = (int)Math.Min(1000, end - Environment.TickCount64); if (left <= 0) throw new ArrayException("slow", "Linux isn't answering. If this carries on, close your Linux windows and run  wsl --shutdown  in PowerShell.");
                Monitor.Wait(_replies, left);
            }
    }
    string Ask(int seconds, params object[] words)
    {
        lock (_gate)
        {
            Open(); int id = ++_next;
            try { _in.WriteLine($"{id} {string.Join(' ', words)}"); } catch (IOException) { } // Wait explains why
            var r = Wait(id, seconds); if (r == "ok" || r.StartsWith("ok ")) return r.Length > 3 ? r[3..] : "";
            var e = r.StartsWith("err ") ? r[4..].Split(' ', 2) : [r]; throw new ArrayException(e[0], Explain(e[0]));
        }
    }
    static string Explain(string code) => code switch
    {
        "nomdadm" => "Linux is here but its RAID tool is missing.", "nomdadm-noapt" => "Your Linux system doesn't have mdadm, its RAID tool. Install it with that system's own package manager.",
        "nomkfs" => "Your Linux system is missing mkfs.ext4.", "noraid" => "This version of WSL has no RAID support. Run  wsl --update  in PowerShell.",
        "attach" => "Linux could not open the array's file on one of the sticks. Check they are all unlocked.", "create" => "Linux could not build the array.",
        "few" => "Too few of the array's pieces are usable.", "stale" => "The pieces don't agree with each other.", "mount" => "The array started, but the files on it could not be opened.",
        "busy" => "A file on the array is still open in another program.", "held" => "Your files are saved, but another program is still holding on to the array. Close it, then click Stop array again before unplugging anything.", "lingering" => "A program still has a file open from the last time this array ran. Close it, then click Start again.", "join" => "The stick could not rejoin the array.", "running" => "This array is already running.", "notrunning" => "This array isn't running.",
        _ => "Linux reported a problem (" + code + ").",
    };
    static string List(ArrayInfo a) => string.Join(',', a.Pieces.Select(p => $"{p.Index}:{p.Place.Root[0]}"));

    public HashSet<string> Check() => Ask(90, "check").Split(' ').First(w => w.StartsWith("levels=")).Substring(7).Split(',').ToHashSet();
    public void Create(ArrayInfo a) => Ask(300, "create", a.Id, a.Kind.Level, a.N, a.FolderName, List(a));
    public void Start(ArrayInfo a, bool force) => Ask(300, "start", a.Id, a.Kind.Level, a.N, a.FolderName, List(a), force ? "force" : "");
    public string? ShowDrive(ArrayInfo a, long total) => drives?.Show(a.Id, a.Name, folder(a), total);
    public void HideDrive(string? id) => drives?.Hide(id);
    public bool Drop(string id, int piece) { if (Ask(90, "drop", id, piece) != "lost") return true; HideDrive(id); return false; }
    public void Join(string id, ArrayPiece p) => Ask(120, "join", id, p.Index, p.Place.Root[0]);
    public void Verify(string id) => Ask(30, "verify", id);
    public void Stop(string id, bool force) { HideDrive(id); Ask(300, "stop", id, force ? "force" : ""); } // the letter goes first, so it can't hold the array open
    public ArrayStatus Status(string id, int n) => Parse(Ask(45, "status", id), n);
    public static ArrayStatus Parse(string line, int n)
    {
        var w = line.Split(' ', StringSplitOptions.RemoveEmptyEntries); var p = new PieceState[n];
        foreach (var x in w.Skip(5)) { var kv = x.Split('='); p[int.Parse(kv[0]) - 1] = kv[1] switch { "ok" => PieceState.Ok, "rebuilding" => PieceState.Rebuilding, "failed" => PieceState.Failed, _ => PieceState.Out }; }
        return new(w[0] is "recover" or "resync" || p.Contains(PieceState.Rebuilding), w[0] == "check", int.Parse(w[1]), long.Parse(w[2]), long.Parse(w[3]) << 10, long.Parse(w[4]) << 10, p);
    }
    public string FolderFor(ArrayInfo a) => folder(a);

    /// <summary>Adds the RAID tool from Ubuntu's own package store. Only called after the user agrees.</summary>
    public void InstallTool()
    {
        lock (_gate)
        {
            Close(); var i = linux(); i.RedirectStandardInput = i.RedirectStandardOutput = i.RedirectStandardError = true; i.UseShellExecute = false; i.CreateNoWindow = true;
            i.StandardInputEncoding = i.StandardOutputEncoding = i.StandardErrorEncoding = new UTF8Encoding(false);
            using var p = Process.Start(i)!; string last = ""; void Line(string? l) { if (!string.IsNullOrWhiteSpace(l)) last = l; } p.OutputDataReceived += (_, e) => Line(e.Data); p.ErrorDataReceived += (_, e) => Line(e.Data); p.BeginOutputReadLine(); p.BeginErrorReadLine();
            p.StandardInput.Write("{ export DEBIAN_FRONTEND=noninteractive; apt-get update -q </dev/null; apt-get install -y -q --no-install-recommends mdadm </dev/null; command -v mdadm >/dev/null; exit; }\n"); p.StandardInput.Close();
            if (!p.WaitForExit(600000)) { p.Kill(true); throw new ArrayException("slow", "Ubuntu took too long to add the RAID tool."); }
            if (p.ExitCode != 0) throw new ArrayException("install", "Ubuntu could not add the RAID tool. Check you are online, then try again. " + last);
        }
    }

    /// <summary>Lets Linux go. Any array still running is stopped cleanly by the helper.</summary>
    public void Close()
    {
        lock (_gate)
        {
            if (_p == null) return; HideDrive(null);
            try { _in.Close(); } catch (Exception e) when (e is IOException or ObjectDisposedException) { }
            if (!_p.WaitForExit(30000)) { log("Linux: the array helper did not finish in time"); }
            _p.Dispose(); _p = null; lock (_replies) _ended = true;
        }
    }
    public void Dispose() => Close();
}
