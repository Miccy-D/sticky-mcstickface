using System.Diagnostics;
using System.Numerics;
using System.Runtime.InteropServices;
using Microsoft.Win32;
using Sticky.Core;
namespace Sticky.Windows;

public static class NeedsCheck
{
    public static List<Need> Run() =>
    [
        Needs.Windows(Environment.OSVersion.Version, RuntimeInformation.OSArchitecture is Architecture.X64),
        Needs.Letters(23 - BitOperations.PopCount(Native.GetLogicalDrives() >> 3)), // D to Z
        Wsl(),
    ];
    // Looks at files and settings only. Running wsl.exe on a PC without WSL can offer to install it.
    static Need Wsl()
    {
        string? version = null; bool linux2 = false;
        try
        {
            var exe = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "WSL", "wsl.exe");
            if (File.Exists(exe)) version = FileVersionInfo.GetVersionInfo(exe) is { FileMajorPart: > 0 } v ? $"{v.FileMajorPart}.{v.FileMinorPart}.{v.FileBuildPart}" : "(version unknown)";
            using var k = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Lxss");
            foreach (var n in k?.GetSubKeyNames() ?? []) { using var d = k!.OpenSubKey(n); if (d?.GetValue("Version") is 2 && d.GetValue("DistributionName") is string name && !name.StartsWith("docker-desktop")) linux2 = true; }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or System.Security.SecurityException) { }
        return Needs.Wsl(version, linux2);
    }
}
