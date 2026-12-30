namespace Sticky.Core;

/// <summary>Temporary read-only copies of files opened from a vault. Removed when the vault can no longer be opened, and when the app closes or starts.</summary>
public sealed class OpenedFiles(string root)
{
    // Opening these would run them. They can still be restored with Open.
    static readonly HashSet<string> Runs = new(StringComparer.OrdinalIgnoreCase) { ".exe", ".com", ".scr", ".pif", ".bat", ".cmd", ".ps1", ".psm1", ".vbs", ".vbe", ".js", ".jse", ".wsf", ".wsh", ".hta", ".msi", ".msp", ".msix", ".appx", ".cpl", ".lnk", ".url", ".reg", ".jar", ".dll", ".sys", ".inf", ".scf", ".chm", ".msc", ".application", ".gadget", ".iso", ".vhd", ".vhdx", ".settingcontent-ms", ".library-ms", ".search-ms", ".py", ".pyw", ".sh" };
    public static bool WouldRun(string name) => Runs.Contains(Path.GetExtension(name.TrimEnd(' ', '.')));

    readonly Dictionary<Guid, List<string>> _open = new();
    public IReadOnlyCollection<Guid> Vaults { get { lock (_open) return _open.Keys.ToList(); } }

    public string NewFolder(Guid vault)
    {
        var d = Path.Combine(root, Guid.NewGuid().ToString("N")); Directory.CreateDirectory(d);
        lock (_open) { if (!_open.TryGetValue(vault, out var l)) _open[vault] = l = new(); l.Add(d); } return d;
    }
    /// <summary>Returns false if a program still has a copy open; call again later.</summary>
    public bool Close(Guid vault)
    {
        List<string> dirs; lock (_open) { if (!_open.TryGetValue(vault, out var l)) return true; dirs = l.ToList(); }
        foreach (var d in dirs) if (Delete(d)) lock (_open) _open[vault].Remove(d);
        lock (_open) { if (_open[vault].Count > 0) return false; _open.Remove(vault); return true; }
    }
    public void CloseAll() { if (Directory.Exists(root)) { foreach (var d in Directory.GetDirectories(root)) Delete(d); Delete(root, onlyIfEmpty: true); } }
    static bool Delete(string d, bool onlyIfEmpty = false)
    {
        try
        {
            if (!Directory.Exists(d)) return true;
            if (!onlyIfEmpty) foreach (var f in Directory.GetFiles(d)) File.SetAttributes(f, FileAttributes.Normal);
            Directory.Delete(d, !onlyIfEmpty); return true;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return false; }
    }
}
