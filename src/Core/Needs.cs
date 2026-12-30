namespace Sticky.Core;

public enum NeedState { Ok, Optional, Missing }

/// <summary>One thing the app needs, whether this PC has it, and how to get it.</summary>
public sealed record Need(string Name, NeedState State, string Detail, string? Command = null);

public static class Needs
{
    public const string MdadmCommand = "sudo apt update && sudo apt install -y --no-install-recommends mdadm";

    public static Need Windows(Version v, bool x64) => x64 && v.Major >= 10
        ? new("Windows 10 or 11, 64-bit", NeedState.Ok, $"You have Windows {(v.Build >= 22000 ? "11" : "10")}, build {v.Build}.")
        : new("Windows 10 or 11, 64-bit", NeedState.Missing, "This PC has something else, so the app may not work properly.");

    public static Need Letters(int free) => free >= 2
        ? new("Free drive letters", NeedState.Ok, $"{free} free. Each stick uses two, so there is room for {free / 2} more.")
        : new("Free drive letters", NeedState.Missing, "Each stick uses two. Unplug other drives to free some up.");

    /// <summary>WSL is only for arrays, so it is never reported as missing.</summary>
    public static Need Wsl(string? version, bool hasLinux2)
    {
        const string name = "Windows Subsystem for Linux (WSL)", why = "Only needed for arrays. Everything else works without it. ";
        if (version == null && !hasLinux2) return new(name, NeedState.Optional, why + "To get it, run this in PowerShell as administrator, restart, then open Ubuntu once to choose a name and password.", "wsl --install");
        if (version == null) return new(name, NeedState.Optional, why + "You have an older version. Update it by running this in PowerShell.", "wsl --update");
        if (!hasLinux2) return new(name, NeedState.Optional, why + $"WSL {version} is installed, but it has no Linux system yet. Add one by running this in PowerShell.", "wsl --install -d Ubuntu");
        return new(name, NeedState.Ok, $"WSL {version} is ready with Linux installed. " + why + "Arrays also need the RAID tool inside it. The Arrays page can add it for you, or open Ubuntu and run this.", MdadmCommand);
    }
}
