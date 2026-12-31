using System.Runtime.InteropServices;
using System.Text;
using Sticky.Core;
namespace Sticky.Windows;

/// <summary>
/// Gives a running array a drive letter, so Windows shows its size and free space in This PC.
/// Windows' own mapping only accepts a whole Linux system, not a folder in it. So this maps the whole system for a moment to learn
/// the form Windows uses, then gives the letter that form with the array's folder on the end. Windows shows it as a normal network drive.
/// If that isn't possible, a plain folder mapping also works, but Windows wrongly labels it "Disconnected Network Drive".
/// Either is kept only if Windows then reports the array's own size. Otherwise it could show the size of the whole Linux disk.
/// </summary>
public sealed class ArrayDrives(Action<string> log, string mine = @"\mnt\wsl\sticky-") : IArrayDrives
{
    readonly object _gate = new(); readonly Dictionary<string, (char Letter, string Target)> _shown = new(); bool _cleaned;

    public string? Show(string id, string name, string folder, long total)
    {
        lock (_gate)
        {
            if (_shown.TryGetValue(id, out var now)) return now.Letter + ":";
            if (!_cleaned) Clean();
            if (Free() is not { } l) { log($"{name}: no drive letter is free, so it stays a folder"); return null; }
            foreach (var target in new[] { NetworkForm(l, folder), @"\??\UNC\" + folder.TrimStart('\\') })
            {
                if (target == null) { log($"{name}: Windows didn't give a network form for {l}:"); continue; }
                if (!DefineDosDeviceW(Raw, l + ":", target)) { log($"{name}: Windows refused {l}: (error {Marshal.GetLastWin32Error()})"); continue; }
                bool read = GetDiskFreeSpaceExW(l + @":\", out _, out ulong size, out _); int why = Marshal.GetLastWin32Error();
                if (read && Math.Abs((double)size - total) <= total * 0.05) { _shown[id] = (l, target); Tell(l, true); log($"{name} is drive {l}:"); return l + ":"; }
                Unmap(l, target); log(read ? $"{name}: {l}: showed {size} bytes instead of {total}, so it wasn't used" : $"{name}: {l}: could not be read (error {why})");
            }
            return null;
        }
    }
    public void Hide(string? id)
    {
        lock (_gate) foreach (var k in _shown.Keys.Where(k => id == null || k == id).ToList()) { var (l, target) = _shown[k]; _shown.Remove(k); Unmap(l, target); }
    }
    /// <summary>Removes letters left behind if the app was closed by force. Only ones that point at this app's arrays.</summary>
    public void Clean()
    {
        lock (_gate)
        {
            _cleaned = true; uint used = GetLogicalDrives();
            for (char l = 'D'; l <= 'Z'; l++)
                if ((used >> (l - 'A') & 1) != 0 && _shown.Values.All(s => s.Letter != l) && Target(l) is { } t && (t.StartsWith(@"\??\UNC\", StringComparison.OrdinalIgnoreCase) || t.StartsWith(@"\Device\", StringComparison.OrdinalIgnoreCase)) && t.Contains(mine, StringComparison.OrdinalIgnoreCase)) Unmap(l, t);
        }
    }
    // From Z downwards, well away from the letters Windows hands to sticks.
    static char? Free() { uint used = GetLogicalDrives(); for (char l = 'Z'; l >= 'H'; l--) if ((used >> (l - 'A') & 1) == 0) return l; return null; }
    /// <summary>For \\wsl.localhost\Ubuntu\mnt\x this is something like \Device\P9Rdr\;Z:1\wsl.localhost\Ubuntu\mnt\x</summary>
    static string? NetworkForm(char l, string folder)
    {
        var w = folder.TrimStart('\\').Split('\\', 3); if (w.Length < 3) return null; var share = $@"{w[0]}\{w[1]}";
        var r = new NETRESOURCE { Type = 1, Local = l + ":", Remote = @"\\" + share }; if (WNetAddConnection2W(ref r, null, null, 4 /* this session only */) != 0) return null;
        try { return Target(l) is { } t && t.StartsWith(@"\Device\") && t.EndsWith('\\' + share, StringComparison.OrdinalIgnoreCase) ? t + '\\' + w[2] : null; }
        finally { WNetCancelConnection2W(l + ":", 0, true); }
    }
    static string? Target(char l) { var b = new StringBuilder(2048); return QueryDosDeviceW(l + ":", b, b.Capacity) != 0 ? b.ToString() : null; }
    const int Raw = 1, Remove = 2, Exact = 4;
    static void Unmap(char l, string target) { DefineDosDeviceW(Raw | Remove | Exact, l + ":", target); Tell(l, false); }
    static void Tell(char l, bool added) => SHChangeNotify(added ? 0x100 : 0x80, 5, l + @":\", 0); // so open Explorer windows update

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)] struct NETRESOURCE { public int Scope, Type, Display, Usage; public string? Local, Remote, Comment, Provider; }
    [DllImport("mpr", CharSet = CharSet.Unicode)] static extern int WNetAddConnection2W(ref NETRESOURCE r, string? password, string? user, int flags);
    [DllImport("mpr", CharSet = CharSet.Unicode)] static extern int WNetCancelConnection2W(string name, int flags, bool force);
    [DllImport("kernel32", CharSet = CharSet.Unicode, SetLastError = true)] static extern bool DefineDosDeviceW(int flags, string device, string? target);
    [DllImport("kernel32", CharSet = CharSet.Unicode, SetLastError = true)] static extern int QueryDosDeviceW(string device, StringBuilder target, int max);
    [DllImport("kernel32", CharSet = CharSet.Unicode, SetLastError = true)] static extern bool GetDiskFreeSpaceExW(string root, out ulong mine, out ulong total, out ulong free);
    [DllImport("kernel32")] static extern uint GetLogicalDrives();
    [DllImport("shell32", CharSet = CharSet.Unicode)] static extern void SHChangeNotify(int what, int flags, string path, nint none);
}
