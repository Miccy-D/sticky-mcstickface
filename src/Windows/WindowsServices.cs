using System.ComponentModel;
using System.Diagnostics;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using Sticky.Core;
namespace Sticky.Windows;

public sealed class CredentialStore(string target = "StickyMcStickface/DT5000") : IPasswordStore
{
    public string? Load() => Native.CredLoad(target);
    public void Save(string password) => Native.CredSave(target, password);
    public void Delete() => Native.CredRemove(target);
}

public sealed class StickScanner : IStickScanner
{
    const string Launcher = "DT5000_Launcher.exe";
    readonly HashSet<string> _confirmed = new(); // CD partitions already checked, so the disc isn't read every second

    public IReadOnlyList<StickInfo> Scan()
    {
        Native.SetThreadErrorMode(1, out _); // no "insert a disk" pop-ups for locked partitions
        var letters = new Dictionary<(int, int), string>();
        uint mask = Native.GetLogicalDrives();
        for (int i = 2; i < 26; i++)
        {
            if ((mask >> i & 1) == 0) continue;
            var l = (char)('A' + i);
            if (Native.GetDriveTypeW($@"{l}:\") is not (2 or 3 or 5)) continue; // removable, fixed, CD
            using var h = Native.Query($@"\\.\{l}:");
            if (Native.DeviceNumber(h) is { } n) letters.TryAdd(n, $@"{l}:\");
        }

        var disks = new Dictionary<string, (string? Root, long Size)>();
        foreach (var d in Native.Interfaces(Native.DiskInterface))
        {
            if (Native.InstanceId(d) is not { } id || Native.UsbDevice(id) is not { } usb) continue;
            using var h = Native.Query(d);
            var n = Native.DeviceNumber(h);
            disks[usb] = (n is { } k ? letters.GetValueOrDefault(k) : null, Native.DiskSize(h));
        }

        var result = new List<StickInfo>(); var present = new HashSet<string>();
        foreach (var c in Native.Interfaces(Native.CdInterface))
        {
            if (Native.InstanceId(c) is not { } id || Native.UsbDevice(id) is not { } usb) continue;
            string? root;
            using (var h = Native.Query(c)) root = Native.DeviceNumber(h) is { } k ? letters.GetValueOrDefault(k) : null;
            var tag = usb + "|" + root; 
            bool ours = root == null ? id.Contains("DT5000", StringComparison.OrdinalIgnoreCase)
                                     : _confirmed.Contains(tag) || File.Exists(root + Launcher);
            if (!ours) continue;
            present.Add(tag);
            disks.TryGetValue(usb, out var disk);
            long free = 0; string? fs = null;
            if (disk is { Size: > 0, Root: not null })
                try { var v = new DriveInfo(disk.Root); if (v.IsReady) { free = v.TotalFreeSpace; fs = v.DriveFormat; } } catch (IOException) { } catch (UnauthorizedAccessException) { }
            result.Add(new StickInfo(usb, usb[(usb.LastIndexOf('\\') + 1)..], root, disk.Root, disk.Size > 0, disk.Size, free, fs));
        }
        _confirmed.Clear(); _confirmed.UnionWith(present);
        return result;
    }
}

public sealed class LauncherTrust : ILauncherTrust
{
    public string? Fingerprint(StickInfo s)
    {
        try { return Hash(s.CdRoot + "DT5000_Launcher.exe") + ":" + Hash(s.CdRoot + "DT5000.zip"); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return null; }
    }
    public static string Hash(string path) { using var f = File.OpenRead(path); return Convert.ToHexStringLower(SHA256.HashData(f)); }
}

/// <summary>Fills in Kingston's own login window. Control numbers come from the dialog layout in HTTB_UI.dll.</summary>
public sealed partial class LauncherUnlocker : IUnlocker
{
    const int PasswordBox = 2002, LoginButton = 2048, SetupNext = 2018;
    public TimeSpan WindowTimeout = TimeSpan.FromSeconds(40), ResultTimeout = TimeSpan.FromSeconds(30), RetryAfter = TimeSpan.FromSeconds(25);
    public Action<StickInfo, string>? Note { get; set; }

    /// <summary>Puts this app's window just behind Kingston's, for when the user has to deal with Kingston's window.</summary>
    public static bool GoBehindKingston(nint own)
    {
        var k = Native.TopWindows().FirstOrDefault(IsKingston);
        return k != 0 && own != 0 && Native.SetWindowPos(own, k, 0, 0, 0, 0, 0x0001 | 0x0002 | 0x0010); // keep size and position, don't activate
    }

    static bool IsKingston(nint h)
    {
        Native.GetWindowThreadProcessId(h, out uint pid);
        return Path.GetFileName(Native.ProcessPath(pid) ?? "").ToLowerInvariant() is "dt5000svc.exe" or "dt5000_launcher.exe";
    }
    // The format window also has a box numbered 2002, so the Login button is what identifies this one.
    static bool IsLogin(nint h) => Native.GetDlgItem(h, LoginButton) != 0 && Native.GetDlgItem(h, PasswordBox) is var e && e != 0 && Native.ClassName(e) == "Edit" && IsKingston(h);
    static bool IsSetup(nint h) => Native.GetDlgItem(h, SetupNext) != 0 && Native.GetDlgItem(h, LoginButton) == 0 && IsKingston(h);

    public UnlockOutcome Unlock(StickInfo stick, string password, int lockedSticks, Func<bool> isUnlocked, Action beforeSubmit)
    {
        if (Native.TopWindows().Any(h => IsSetup(h) && Owns(stick, h))) return new(UnlockKind.NeedsSetup, NewStick);
        ClearLeftovers(stick);
        var before = Native.TopWindows().Where(IsLogin).ToHashSet();
        nint login = 0;
        if (before.Count > 0)
        {
            // An already-open login window can only be matched to a stick if there is one of each.
            if (before.Count == 1 && lockedSticks == 1) login = before.First();
            else return new(UnlockKind.Ambiguous, "Kingston login windows are already open. Cancel them, then click Unlock.");
        }
        else
        {
            try { Process.Start(new ProcessStartInfo(stick.CdRoot + "DT5000_Launcher.exe") { UseShellExecute = false, WorkingDirectory = stick.CdRoot })?.Dispose(); }
            catch (Win32Exception e) { return new(UnlockKind.Error, "Kingston's launcher would not start: " + e.Message); }
        }

        var sw = Stopwatch.StartNew(); bool retried = false;
        while (login == 0)
        {
            if (isUnlocked()) return new(UnlockKind.Unlocked);
            var top = Native.TopWindows();
            var fresh = top.Where(IsLogin).ToList();
            if (fresh.Count > 1) return new(UnlockKind.Ambiguous, "More than one Kingston login window opened. Cancel them, then click Unlock.");
            if (fresh.Count == 1) { login = fresh[0]; break; }
            if (top.Any(h => IsSetup(h) && Owns(stick, h))) return new(UnlockKind.NeedsSetup, NewStick);
            if (!retried && sw.Elapsed > RetryAfter)
            {
                // Kingston's program sometimes starts but never shows its window. Starting it afresh once is safe: no password has been entered yet.
                retried = true; Note?.Invoke(stick, "Kingston's login window did not open, so its program is being started again"); ClearLeftovers(stick, true);
                try { Process.Start(new ProcessStartInfo(stick.CdRoot + "DT5000_Launcher.exe") { UseShellExecute = false, WorkingDirectory = stick.CdRoot })?.Dispose(); }
                catch (Win32Exception e) { return new(UnlockKind.Error, "Kingston's launcher would not start: " + e.Message); }
                sw.Restart(); continue;
            }
            if (sw.Elapsed > WindowTimeout && !top.Any(IsSetup)) Note?.Invoke(stick, Describe(stick));
            if (sw.Elapsed > WindowTimeout) return top.Any(IsSetup) ? new(UnlockKind.NeedsSetup, NewStick) : new(UnlockKind.NoWindow, "Kingston's login window did not open. Re-plug the stick, then try again.");
            Thread.Sleep(300);
        }
        Thread.Sleep(600); // let the dialog finish setting itself up

        Native.GetWindowThreadProcessId(login, out uint pid);
        if (!IsGenuine(stick, pid)) return new(UnlockKind.Error, "The login window did not come from this stick's software, so no password was entered.");

        var box = Native.GetDlgItem(login, PasswordBox); var button = Native.GetDlgItem(login, LoginButton);
        if (!Native.SetText(box, password)) return new(UnlockKind.Error, "The password box did not accept input, so nothing was submitted.");
        Thread.Sleep(150);
        if (!Native.IsWindowEnabled(button) || !Native.IsWindowEnabled(login))
        { Native.SetText(box, ""); return new(UnlockKind.Error, "Kingston's Login button was not available, so nothing was submitted."); }

        try { beforeSubmit(); } catch { Native.SetText(box, ""); throw; }
        if (!Native.Click(login, LoginButton, button)) return new(UnlockKind.Unconfirmed, "Kingston's window did not respond.");

        sw.Restart(); TimeSpan? popupSince = null;
        while (sw.Elapsed < ResultTimeout)
        {
            if (isUnlocked()) return new(UnlockKind.Unlocked);
            var message = PopupText(pid, login);
            if (message == null) popupSince = null;
            else if ((popupSince ??= sw.Elapsed) + TimeSpan.FromSeconds(3) < sw.Elapsed)
            {
                var m = Regex.Match(message, @"(\d+)\s+Attempts? left", RegexOptions.IgnoreCase);
                return new(UnlockKind.Rejected, "Kingston's software did not accept the login.", m.Success ? int.Parse(m.Groups[1].Value) : null);
            }
            Thread.Sleep(400);
        }
        return new(UnlockKind.Unconfirmed, "The stick did not unlock in time. Check Kingston's window.");
    }

    static string? PopupText(uint pid, nint login)
    {
        var popups = Native.TopWindows().Where(h => h != login && Native.GetWindowThreadProcessId(h, out uint p) != 0 && p == pid).ToList();
        return popups.Count == 0 ? null : string.Join(" ", popups.SelectMany(h => Native.Children(h).Where(c => Native.ClassName(c) != "Edit").Select(Native.Text)));
    }

    static bool IsGenuine(StickInfo stick, uint pid)
    {
        if (Native.ProcessPath(pid) is not { } path) return false;
        var hash = LauncherTrust.Hash(path);
        using var zip = ZipFile.OpenRead(stick.CdRoot + "DT5000.zip");
        var entry = zip.Entries.FirstOrDefault(e => e.Name.Equals("DT5000Svc.exe", StringComparison.OrdinalIgnoreCase));
        if (entry == null) return false;
        using var s = entry.Open();
        return Convert.ToHexStringLower(SHA256.HashData(s)) == hash;
    }

    public void StickRemoved(string key) { }

    /// <summary>Serial numbers of the sticks plugged in now.</summary>
    public Func<IEnumerable<string>> Connected = () => new StickScanner().Scan().Select(s => s.Serial);

    /// <summary>
    /// Kingston's programs can stay running after their stick is pulled out. Then no window opens when that stick comes back, or when a different stick is given
    /// the same drive letter. This only runs for a stick that is locked, so nothing still running for it, or from its drive letter, is doing anything useful.
    /// Programs belonging to other sticks that are plugged in are never touched.
    /// </summary>
    /// <param name="settled">True once Windows has had time to list every stick, so a stick it can't see really has gone.</param>
    void ClearLeftovers(StickInfo stick, bool settled = false)
    {
        // A login or setup window that is still open is in use, not left over.
        foreach (var h in Native.TopWindows()) { Native.GetWindowThreadProcessId(h, out uint o); if (IsLeftover(stick, Native.ProcessPath(o)) && (IsLogin(h) || IsSetup(h))) return; }
        var all = Running(); var end = all.Where(p => IsLeftover(stick, p.Path)).ToList();
        // The stick that was in this drive letter before: its launcher, and the helper that launcher started.
        end.AddRange(all.Where(p => p.IsHelper && end.Any(l => !l.IsHelper && l.Id == p.Parent && l.Started <= p.Started)));
        if (settled && stick.Serial != "")
            try
            {
                var here = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { stick.Serial }; for (int i = 0; i < 3; i++) { if (i > 0) Thread.Sleep(700); here.UnionWith(Connected()); }
                end.AddRange(all.Where(p => p.IsHelper && p.Serial != "" && !here.Contains(p.Serial)));
            }
            catch (Exception e) when (e is Win32Exception or IOException or UnauthorizedAccessException) { }
        end = end.Distinct().ToList(); if (end.Count == 0) return;
        if (end.Any(p => p.IsHelper && !p.Serial.Equals(stick.Serial, StringComparison.OrdinalIgnoreCase))) Note?.Invoke(stick, "closing Kingston programs left behind by a stick that was unplugged");
        foreach (var p in end.OrderBy(p => p.IsHelper)) // launchers first, so they can't start their helper again
            try { using var x = Process.GetProcessById(p.Id); if (x.StartTime == p.Started) { x.Kill(); x.WaitForExit(3000); } }
            catch (Exception e) when (e is Win32Exception or InvalidOperationException or ArgumentException) { }
    }

    sealed record Program(int Id, uint Parent, DateTime Started, string? Path)
    {
        public bool IsHelper => System.IO.Path.GetFileName(Path ?? "").Equals("DT5000Svc.exe", StringComparison.OrdinalIgnoreCase);
        public string Serial => IsHelper ? System.IO.Path.GetFileName(System.IO.Path.GetDirectoryName(Path!) ?? "") : "";
    }
    static List<Program> Running()
    {
        var r = new List<Program>();
        foreach (var name in new[] { "DT5000Svc", "DT5000_Launcher" })
            foreach (var p in Process.GetProcessesByName(name))
                using (p)
                    try { r.Add(new(p.Id, Native.ParentOf((uint)p.Id), p.StartTime, StartedFrom(p))); }
                    catch (Exception e) when (e is Win32Exception or InvalidOperationException) { }
        return r;
    }
    /// <summary>Where a program was started from. Once its stick is unplugged Windows can no longer work this out, but the program still remembers.</summary>
    static string? StartedFrom(Process p)
    {
        try { if (p.MainModule?.FileName is { Length: > 0 } f) return f; } catch (Exception e) when (e is Win32Exception or InvalidOperationException) { }
        return Native.ProcessPath((uint)p.Id);
    }

    /// <summary>For the log when no window appears: what of Kingston's is running, without serial numbers.</summary>
    static string Describe(StickInfo stick)
    {
        var all = Running(); var open = Native.TopWindows().Where(IsKingston).Select(h => $"\"{Native.Text(h)}\" with controls {string.Join(",", Native.Children(h).Select(Native.GetDlgCtrlID).Where(i => i is > 0 and < 65535).Take(12))}").ToList();
        return $"Kingston programs running: {all.Count(p => p.IsHelper && p.Serial.Equals(stick.Serial, StringComparison.OrdinalIgnoreCase))} for this stick, {all.Count(p => p.IsHelper && !p.Serial.Equals(stick.Serial, StringComparison.OrdinalIgnoreCase))} for others, {all.Count(p => !p.IsHelper)} launchers. Windows: {(open.Count == 0 ? "none" : string.Join("; ", open))}";
    }
    public static bool IsLeftover(StickInfo stick, string? path) => path != null && stick.Serial != "" && (Path.GetFileName(path).Equals("DT5000Svc.exe", StringComparison.OrdinalIgnoreCase)
        ? Path.GetFileName(Path.GetDirectoryName(path) ?? "").Equals(stick.Serial, StringComparison.OrdinalIgnoreCase)
        : path.Equals(stick.CdRoot + "DT5000_Launcher.exe", StringComparison.OrdinalIgnoreCase)); // the launcher of whatever was in this drive before
}

public static class Diagnostics
{
    public static string VolumeId(string root) => OperatingSystem.IsWindows() && Native.GetVolumeInformationW(root, null, 0, out uint serial, out _, out _, null, 0) ? serial.ToString("X8") : "unknown";

    /// <summary>Plain-text report for troubleshooting. Never includes the password or the contents of any text box.</summary>
    public static string Report()
    {
        var b = new StringBuilder($"Sticky McStickface {typeof(Diagnostics).Assembly.GetName().Version?.ToString(3)} diagnostics {DateTime.Now:u}\n{Environment.OSVersion}\n\nSticks\n");
        try { foreach (var s in new StickScanner().Scan()) b.AppendLine(s.ToString()); } catch (Exception e) { b.AppendLine(e.ToString()); }
        foreach (var (n, g) in new[] { ("Disks", Native.DiskInterface), ("CD drives", Native.CdInterface) })
        {
            b.AppendLine($"\n{n}");
            foreach (var i in Native.Interfaces(g))
            {
                var id = Native.InstanceId(i); if (id == null || Native.UsbDevice(id) is not { } usb) continue; // USB only
                using var h = Native.Query(i);
                b.AppendLine($"{id}\n  parent {usb}\n  number {Native.DeviceNumber(h)} size {Native.DiskSize(h)}");
            }
        }
        b.AppendLine("\nKingston programs");
        foreach (var p in Process.GetProcesses().Where(p => p.ProcessName.StartsWith("DT5000", StringComparison.OrdinalIgnoreCase))) using (p) try { b.AppendLine($"{p.Id} since {p.StartTime:HH:mm:ss} {Native.ProcessPath((uint)p.Id)}"); } catch (Exception e) when (e is Win32Exception or InvalidOperationException) { }
        b.AppendLine("\nKingston windows");
        foreach (var h in Native.TopWindows())
        {
            Native.GetWindowThreadProcessId(h, out uint pid);
            var path = Native.ProcessPath(pid) ?? ""; if (!Path.GetFileName(path).StartsWith("DT5000", StringComparison.OrdinalIgnoreCase)) continue;
            b.AppendLine($"\"{Native.Text(h)}\" from {path}");
            foreach (var c in Native.Children(h))
                b.AppendLine($"  {Native.GetDlgCtrlID(c)} {Native.ClassName(c)}" + (Native.ClassName(c) == "Edit" ? "" : $" \"{Native.Text(c)}\""));
        }
        return b.ToString();
    }
}
