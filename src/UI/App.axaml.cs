using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Sticky.Core;
using Sticky.Windows;
namespace Sticky.UI;

public partial class App : Application
{
    public override void Initialize() => AvaloniaXamlLoader.Load(this);
    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime d)
        {
            if (Program.Demo)
            {
                var sim = new Demo();
                var names = new Settings(null); foreach (var (i, n) in new[] { (0, "Desk"), (1, "Mum's house"), (5, "Kitchen drawer"), (6, "Glovebox"), (7, "Office") }) names.For("demo" + i).Nickname = n;
                var w = new MainWindow(new StickManager(sim, sim, sim, sim, names), null, true); d.MainWindow = w;
                if (Program.TryLabs && Program.FromApp) w.Opened += async (_, _) => await w.TryFromApp(); else if (Program.TryLabs) w.Opened += async (_, _) => { await w.TryLabs(); Demo.CleanUp(); Environment.Exit(Program.Failed ? 1 : 0); };
                if (Program.Films is { } films) w.Opened += async (_, _) => { try { await w.TakeFilms(films); } catch (Exception e) { Console.Error.WriteLine(e); } w.Close(); };
                if (Program.Shots is { } dir) w.Opened += async (_, _) => { try { await w.TakeShots(dir); } catch (Exception e) { Console.Error.WriteLine(e); } w.Close(); };
            }
            else
            {
                var dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "StickyMcStickface");
                Directory.CreateDirectory(dir);
                d.MainWindow = new MainWindow(new StickManager(new StickScanner(), new LauncherUnlocker(), new LauncherTrust(), new CredentialStore(), new Settings(Path.Combine(dir, "settings.json"))), Path.Combine(dir, "events.log"), false);
            }
        }
        base.OnFrameworkInitializationCompleted();
    }
}
