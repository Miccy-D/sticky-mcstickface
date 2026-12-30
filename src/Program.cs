using Avalonia;
namespace Sticky;

static class Program
{
    public static bool Demo; public static string? Shots;
    [STAThread]
    static int Main(string[] args)
    {
        if (args is ["--screenshots", var dir]) Shots = dir; // makes the manual's pictures
        Demo = args.Contains("--demo") || Shots != null;
        if (!Demo && !OperatingSystem.IsWindows()) { Console.Error.WriteLine("Windows only. Use --demo to preview the interface."); return 1; }
        using var once = new Mutex(true, "StickyMcStickface" + (Demo ? "Demo" : ""), out bool first);
        if (!first) return 0; // two copies could each submit a password
        AppBuilder.Configure<UI.App>().UsePlatformDetect().WithInterFont().StartWithClassicDesktopLifetime(args);
        return 0;
    }
}
