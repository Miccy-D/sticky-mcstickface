using System.Diagnostics;
using System.Text.RegularExpressions;
using Sticky.Core;
namespace Sticky.Windows;

/// <summary>
/// Works through Kingston's setup window on a brand new stick. Rules:
///  - it only acts on a page whose controls are exactly the ones it knows, and only in order;
///  - the window must belong to this stick, and its program must match the copy on the stick;
///  - anything else on screen (a message, a new kind of page, a format window) stops it, and the window is left for the user.
/// Control numbers come from the dialog layouts in HTTB_UI.dll.
/// </summary>
public sealed partial class LauncherUnlocker
{
    const string NewStick = "New stick. Finish Kingston's setup window using your shared password.";
    enum SetupPage { None, Language, Licence, Password, Contact }
    static readonly int[] Foreign = [LoginButton, PasswordBox, 2051, 2049, 2060]; // login, forgotten password, format and progress windows
    public TimeSpan PageTimeout = TimeSpan.FromSeconds(30), FinishTimeout = TimeSpan.FromMinutes(4), OddAfter = TimeSpan.FromSeconds(4);

    /// <summary>Kingston runs each stick's program from a folder named after its serial number.</summary>
    static bool Owns(StickInfo stick, nint h) { Native.GetWindowThreadProcessId(h, out uint pid); return IsLeftover(stick, Native.ProcessPath(pid)); }

    static SetupPage PageOf(nint h)
    {
        nint Item(int id) => Native.GetDlgItem(h, id); bool Is(int id, string kind) => Item(id) is var c && c != 0 && Native.ClassName(c).Equals(kind, StringComparison.OrdinalIgnoreCase);
        if (!Is(SetupNext, "Button") || Foreign.Any(i => Item(i) != 0)) return SetupPage.None;
        int boxes = Native.Children(h).Count(c => Native.ClassName(c).Equals("Edit", StringComparison.OrdinalIgnoreCase));
        if (boxes == 3 && Is(2011, "Edit") && Is(2007, "Edit") && Is(2008, "Edit")) return SetupPage.Password;
        if (boxes == 3 && Is(2034, "Edit") && Is(2030, "Edit") && Is(2102, "Edit")) return SetupPage.Contact;
        if (boxes == 1 && Is(2040, "Edit") && Is(2043, "Button") && Is(2044, "Button")) return SetupPage.Licence;
        return boxes == 0 && Is(2019, "ComboBox") && Item(2043) == 0 ? SetupPage.Language : SetupPage.None;
    }

    public UnlockOutcome SetUp(StickInfo stick, string password, string reminder, Func<bool> isUnlocked)
    {
        static UnlockOutcome Leave(string why) => new(UnlockKind.NeedsSetup, why + " Finish Kingston's window yourself using your shared password.");
        var start = Native.TopWindows().FirstOrDefault(h => IsSetup(h) && Owns(stick, h)); if (start == 0) return Leave("This stick's setup window could not be told apart from another's.");
        Native.GetWindowThreadProcessId(start, out uint pid);
        if (!IsGenuine(stick, pid)) return new(UnlockKind.Error, "The setup window did not come from this stick's software, so nothing was entered.");

        var sw = Stopwatch.StartNew(); TimeSpan? odd = null, login = null, gone = null; nint done = 0; var last = SetupPage.None;
        while (sw.Elapsed < (last >= SetupPage.Password ? FinishTimeout : PageTimeout))
        {
            if (isUnlocked()) return new(UnlockKind.Unlocked);
            if (Native.ProcessPath(pid) == null)
            {
                if (last < SetupPage.Password) return Leave("Kingston's setup window was closed before it finished.");
                if ((gone ??= sw.Elapsed) + TimeSpan.FromSeconds(6) < sw.Elapsed) return new(UnlockKind.SetUp);
                Thread.Sleep(300); continue;
            }
            var mine = Native.TopWindows().Where(h => Native.GetWindowThreadProcessId(h, out uint p) != 0 && p == pid).ToList();
            if (last >= SetupPage.Password && mine.Any(IsLogin)) { if ((login ??= sw.Elapsed) + TimeSpan.FromSeconds(6) < sw.Elapsed) return new(UnlockKind.SetUp); Thread.Sleep(300); continue; }
            login = null;

            var ready = mine.Where(Native.IsWindowEnabled).ToList(); var pages = ready.Select(h => (Window: h, Page: PageOf(h))).Where(p => p.Page != SetupPage.None).ToList(); // each looked at once, as a page can close at any moment
            // Something that wants an answer and isn't the page just dealt with. A page behind a message is disabled, so it doesn't count as ready.
            var asks = ready.Where(h => h != done && pages.All(p => p.Window != h) && Native.GetDlgItem(h, 2060) == 0 && Native.Children(h).Any(c => Native.ClassName(c) == "Button" && Native.IsWindowVisible(c) && Native.IsWindowEnabled(c))).ToList();
            if (asks.Count > 0)
            {
                if ((odd ??= sw.Elapsed) + OddAfter < sw.Elapsed)
                {
                    var says = Regex.Replace(string.Join(" ", asks.SelectMany(Native.Children).Where(c => Native.ClassName(c) == "Static" && Native.IsWindowVisible(c)).Select(Native.Text)), @"\s+", " ").Trim();
                    Note?.Invoke(stick, "setup stopped at a window the app doesn't know: " + (says == "" ? "no text" : says[..Math.Min(200, says.Length)]));
                    return Leave("Kingston's setup is showing something the app doesn't recognise, so it stopped there.");
                }
                Thread.Sleep(300); continue;
            }
            odd = null;
            if (pages.Count == 0 || pages.Count == 1 && pages[0] == (done, last)) { Thread.Sleep(300); continue; }
            if (pages.Count > 1) return Leave("Kingston's setup opened more than one page.");
            var (window, page) = pages[0]; if (page <= last) return Leave("Kingston's setup went back a page.");
            Thread.Sleep(500); if (PageOf(window) != page || !Native.IsWindowEnabled(window)) continue; // still settling
            if (DoPage(window, page, password, reminder) is { } problem) return Leave(problem);
            (done, last) = (window, page); sw.Restart(); gone = null;
        }
        return Leave(last >= SetupPage.Password ? "The stick took too long to finish setting itself up." : "Kingston's setup window stopped responding.");
    }

    /// <summary>Fills in one page and presses Next. Returns what went wrong, or null.</summary>
    static string? DoPage(nint h, SetupPage page, string password, string reminder)
    {
        nint next = Native.GetDlgItem(h, SetupNext); bool Ready() { for (int i = 0; i < 15 && !Native.IsWindowEnabled(next); i++) Thread.Sleep(200); return Native.IsWindowEnabled(next) && Native.IsWindowEnabled(h); }
        if (page == SetupPage.Licence)
        {
            var accept = Native.GetDlgItem(h, 2043); Native.Press(accept); Thread.Sleep(150);
            if (!Native.IsPressed(accept) || Native.IsPressed(Native.GetDlgItem(h, 2044))) return "The licence could not be accepted.";
        }
        if (page == SetupPage.Password)
        {
            var boxes = new[] { 2011, 2007, 2008 }.Select(i => Native.GetDlgItem(h, i)).ToArray(); var want = new[] { password, password, reminder };
            bool ok = true; for (int i = 0; i < 3; i++) ok = ok && Native.SetText(boxes[i], want[i]) && Native.TextLength(boxes[i]) == want[i].Length;
            Thread.Sleep(150);
            if (!ok || !Ready()) { foreach (var b in boxes) Native.SetText(b, ""); return "Kingston's window did not accept the password."; }
        }
        if (!Ready()) return "Kingston's Next button was not available.";
        return Native.Click(h, SetupNext, next) ? null : "Kingston's window did not respond.";
    }
}
