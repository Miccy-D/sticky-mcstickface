using System.Runtime.InteropServices;
using System.Text;
using Sticky.Core;
namespace Sticky.Windows;

/// <summary>
/// Gives a running array a drive letter, so Windows shows its size and free space in This PC.
/// Windows can map a Linux folder in two ways, and which one works depends on the version. Each is tried, and is kept only
/// if Windows then reports the array's own size. Otherwise it could show the size of the whole Linux disk, which would mislead.
/// </summary>
public sealed class ArrayDrives(Action<string> log, string mine = @"\mnt\wsl\sticky-") : IArrayDrives
{
    readonly object _gate = new(); readonly Dictionary<string, (char Letter, bool Net)> _shown = new(); bool _cleaned;

    public string? Show(string id, string name, string folder, long total)
    {
        lock (_gate)
        {
            if (_shown.TryGetValue(id, out var now)) return now.Letter + ":";
            if (!_cleaned) Clean();
            foreach (bool net in new[] { false, true }) // the first is the one that worked on Windows Server 2025 with WSL 2
            {
                if (Free() is not { } l) { log($"{name}: no drive letter is free, so it stays a folder"); return null; }
                int e = net ? Map(l, folder) : DefineDosDeviceW(0, l + ":", folder) ? 0 : Marshal.GetLastWin32Error(); var way = net ? "network drive" : "folder drive";
                if (e != 0) { log($"{name}: Windows refused a {way} (error {e})"); continue; }
                bool read = GetDiskFreeSpaceExW(l + @":\", out _, out ulong size, out _); int why = Marshal.GetLastWin32Error();
                if (read && Math.Abs((double)size - total) <= total * 0.05) { _shown[id] = (l, net); Tell(l, true); log($"{name} is drive {l}: ({way})"); return l + ":"; }
                Unmap(l, net); log(read ? $"{name}: a {way} showed {size} bytes instead of {total}, so it wasn't used" : $"{name}: a {way} could not be read (error {why})");
            }
            return null;
        }
    }
    public void Hide(string? id)
    {
        lock (_gate) foreach (var k in _shown.Keys.Where(k => id == null || k == id).ToList()) { var (l, net) = _shown[k]; _shown.Remove(k); Unmap(l, net); }
    }
    /// <summary>Removes letters left behind if the app was closed by force. Only ones that point at this app's arrays.</summary>
    public void Clean()
    {
        lock (_gate)
        {
            _cleaned = true; uint used = GetLogicalDrives();
            for (char l = 'D'; l <= 'Z'; l++)
            {
                if ((used >> (l - 'A') & 1) == 0 || _shown.Values.Any(s => s.Letter == l)) continue; var b = new StringBuilder(1024); int n = b.Capacity;
                if (WNetGetConnectionW(l + ":", b, ref n) == 0 && b.ToString().Contains(mine, StringComparison.OrdinalIgnoreCase)) { Unmap(l, true); continue; }
                b.Clear(); if (QueryDosDeviceW(l + ":", b, b.Capacity) != 0 && b.ToString() is var t && t.StartsWith(@"\??\UNC\", StringComparison.OrdinalIgnoreCase) && t.Contains(mine, StringComparison.OrdinalIgnoreCase)) Unmap(l, false);
            }
        }
    }
    // From Z downwards, well away from the letters Windows hands to sticks.
    static char? Free() { uint used = GetLogicalDrives(); for (char l = 'Z'; l >= 'H'; l--) if ((used >> (l - 'A') & 1) == 0) return l; return null; }
    static int Map(char l, string folder) { var r = new NETRESOURCE { Type = 1, Local = l + ":", Remote = folder }; return WNetAddConnection2W(ref r, null, null, 4 /* this session only */); }
    static void Unmap(char l, bool net) { if (net) WNetCancelConnection2W(l + ":", 0, true); else DefineDosDeviceW(2, l + ":", null); Tell(l, false); }
    static void Tell(char l, bool added) => SHChangeNotify(added ? 0x100 : 0x80, 5, l + @":\", 0); // so open Explorer windows update

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)] struct NETRESOURCE { public int Scope, Type, Display, Usage; public string? Local, Remote, Comment, Provider; }
    [DllImport("mpr", CharSet = CharSet.Unicode)] static extern int WNetAddConnection2W(ref NETRESOURCE r, string? password, string? user, int flags);
    [DllImport("mpr", CharSet = CharSet.Unicode)] static extern int WNetCancelConnection2W(string name, int flags, bool force);
    [DllImport("mpr", CharSet = CharSet.Unicode)] static extern int WNetGetConnectionW(string local, StringBuilder remote, ref int length);
    [DllImport("kernel32", CharSet = CharSet.Unicode, SetLastError = true)] static extern bool DefineDosDeviceW(int flags, string device, string? target);
    [DllImport("kernel32", CharSet = CharSet.Unicode, SetLastError = true)] static extern int QueryDosDeviceW(string device, StringBuilder target, int max);
    [DllImport("kernel32", CharSet = CharSet.Unicode, SetLastError = true)] static extern bool GetDiskFreeSpaceExW(string root, out ulong mine, out ulong total, out ulong free);
    [DllImport("kernel32")] static extern uint GetLogicalDrives();
    [DllImport("shell32", CharSet = CharSet.Unicode)] static extern void SHChangeNotify(int what, int flags, string path, nint none);
}
