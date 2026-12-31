using Avalonia;
namespace Sticky;

static class Program
{
    public static bool Demo; public static bool TryLabs, Failed, FromApp, LabDone; public const int DoneCode = 10; public static string? Shots, Lab, Films;
    [STAThread]
    static int Main(string[] args)
    {
        if (args is ["--screenshots", var dir]) Shots = dir; // makes the manual's pictures
        if (args is ["--explainers", var films]) Films = films; // makes the videos
        TryLabs = args.Contains("--try-labs"); // presses everything on the Learn page
        FromApp = args.Contains("--from-app"); // opened by the normal app, which has its own Learn tab
        if (Array.IndexOf(args, "--lab") is >= 0 and var at && at + 1 < args.Length) Lab = args[at + 1];
        Demo = args.Contains("--simulation") || args.Contains("--demo") || Shots != null || Films != null || TryLabs;
        if (!Demo && !OperatingSystem.IsWindows()) { Console.Error.WriteLine("Windows only. Use --simulation to try the interface."); return 1; }
        using var once = new Mutex(true, "StickyMcStickface" + (Demo ? "Demo" : ""), out bool first);
        if (!first) return 0; // two copies could each submit a password
        AppBuilder.Configure<UI.App>().UsePlatformDetect().WithInterFont().StartWithClassicDesktopLifetime(args);
        return Failed ? 1 : LabDone ? DoneCode : 0;
    }
}
