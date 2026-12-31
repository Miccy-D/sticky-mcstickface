namespace Sticky.Core;

/// <summary>What the scanner sees for one physical DT5000.</summary>
public sealed record StickInfo(
    string Key,              // USB device instance id: identifies the stick across re-plugs
    string Serial,
    string? CdRoot,          // e.g. "G:\"; null if Windows gave the CD partition no letter
    string? DataRoot,        // e.g. "H:\"
    bool DataReady,          // true once the encrypted partition is readable, i.e. unlocked
    long SizeBytes = 0,
    long FreeBytes = 0,
    string? FileSystem = null);

public enum StickState { Settling, Locked, Queued, Unlocking, Unlocked, Paused, NeedsSetup, NeedsTrust, NoLetter, Problem }

public enum UnlockKind { Unlocked, Rejected, Unconfirmed, NoWindow, NeedsSetup, SetUp, Ambiguous, Error }

public sealed record UnlockOutcome(UnlockKind Kind, string Detail = "", int? AttemptsLeft = null);

public interface IStickScanner { IReadOnlyList<StickInfo> Scan(); }

public interface IUnlocker
{
    /// <param name="beforeSubmit">Runs immediately before the password is submitted. If it throws, nothing is submitted.</param>
    UnlockOutcome Unlock(StickInfo stick, string password, int lockedStickCount, Func<bool> isUnlocked, Action beforeSubmit);
    /// <summary>Works through Kingston's setup window on a brand new stick. Returns Unlocked, SetUp if it is done but still locked, or NeedsSetup if the window was left to the user.</summary>
    UnlockOutcome SetUp(StickInfo stick, string password, string reminder, Func<bool> isUnlocked) => new(UnlockKind.NeedsSetup, "New stick. Finish Kingston's setup window using your shared password.");
    void StickRemoved(string key);
    /// <summary>Told about anything worth logging while a stick unlocks.</summary>
    Action<StickInfo, string>? Note { get => null; set { } }
}

public interface ILauncherTrust { string? Fingerprint(StickInfo stick); }

public interface IPasswordStore { string? Load(); void Save(string password); void Delete(); }

public static class PasswordRules
{
    /// <summary>Kingston insists on a password reminder. It is a fixed line that says nothing about the password, and Kingston refuses one that resembles it.</summary>
    public static string Reminder(string password)
    {
        string[] lines = ["Set up with Sticky McStickface", "My usual one", "Ask the owner"];
        bool Like(string l) { for (int i = 0; i + 3 <= password.Length; i++) if (l.Contains(password.Substring(i, 3), StringComparison.OrdinalIgnoreCase)) return true; return false; }
        return lines.FirstOrDefault(l => !Like(l)) ?? "- - - - - -";
    }

    // From the DT5000 manual, section 2.2.
    public static string? Problem(string p)
    {
        if (p.Length is < 6 or > 128) return "DT5000 passwords are 6 to 128 characters long.";
        int kinds = (p.Any(char.IsUpper) ? 1 : 0) + (p.Any(char.IsLower) ? 1 : 0)
                  + (p.Any(char.IsDigit) ? 1 : 0) + (p.Any(c => !char.IsLetterOrDigit(c)) ? 1 : 0);
        return kinds < 3 ? "DT5000 passwords need three of: capitals, lower case, digits, symbols." : null;
    }
}
