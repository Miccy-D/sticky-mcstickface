using System.Diagnostics;
using Microsoft.Win32;
using Sticky.Core;
namespace Sticky.Windows;

public static class WslHost
{
    /// <summary>The Linux system to use: the user's default if it is suitable, otherwise the first WSL 2 one.</summary>
    public static string? Distro()
    {
        using var k = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Lxss"); if (k == null) return null;
        string? first = null, preferred = k.GetValue("DefaultDistribution") as string;
        foreach (var n in k.GetSubKeyNames())
        {
            using var d = k.OpenSubKey(n); if (d?.GetValue("Version") is not 2 || d.GetValue("DistributionName") is not string name || name.StartsWith("docker-desktop") || name.StartsWith("rancher-desktop")) continue;
            if (n.Equals(preferred, StringComparison.OrdinalIgnoreCase)) return name; first ??= name;
        }
        return first;
    }
    static string Need() => Distro() ?? throw new ArrayException("nolinux", "Arrays need Windows Subsystem for Linux with a Linux system such as Ubuntu. This PC doesn't have one yet.");
    // Runs as Linux's administrator, which needs no Ubuntu password. It needs no Windows administrator rights.
    static ProcessStartInfo Linux()
    {
        var i = new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "wsl.exe"), ["-d", Need(), "-u", "root", "--exec", "bash", "-s"]) { WorkingDirectory = Environment.SystemDirectory };
        i.Environment["WSL_UTF8"] = "1"; return i;
    }
    public static LinuxArrayHost Create(Action<string> log)
    {
        var drives = new ArrayDrives(log); _ = Task.Run(() => { try { drives.Clean(); } catch (Exception e) { log("Drive letters: " + e.Message); } });
        return new(Linux, a => $@"\\wsl.localhost\{Need()}\mnt\wsl\{a.FolderName}", log, drives);
    }
}
