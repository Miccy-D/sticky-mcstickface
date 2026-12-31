using Avalonia;
namespace Sticky;

static class Program
{
    public static bool Demo; public static string? Shots, Lab, Films;
    [STAThread]
    static int Main(string[] args)
    {
        if (args is ["--screenshots", var dir]) Shots = dir; // makes the manual's pictures
        if (args is ["--explainers", var films]) Films = films; // makes the videos
        if (Array.IndexOf(args, "--lab") is >= 0 and var at && at + 1 < args.Length) Lab = args[at + 1];
        Demo = args.Contains("--demo") || Shots != null || Films != null;
        if (!Demo && !OperatingSystem.IsWindows()) { Console.Error.WriteLine("Windows only. Use --demo to preview the interface."); return 1; }
        using var once = new Mutex(true, "StickyMcStickface" + (Demo ? "Demo" : ""), out bool first);
        if (!first) return 0; // two copies could each submit a password
        AppBuilder.Configure<UI.App>().UsePlatformDetect().WithInterFont().StartWithClassicDesktopLifetime(args);
        return 0;
    }
}
