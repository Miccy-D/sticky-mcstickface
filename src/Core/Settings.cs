using System.Text.Json;
namespace Sticky.Core;

public sealed class StickRecord
{
    public string Nickname { get; set; } = "";
    /// <summary>Submissions since the last success that failed or were never confirmed.</summary>
    public int Failures { get; set; }
    /// <summary>Auto-unlock stays off for this stick until the user acts.</summary>
    public bool Paused { get; set; }
    public HealthResult? Health { get; set; }
    /// <summary>It has been unlocked here before, so it may hold files and is never set up automatically.</summary>
    public bool Used { get; set; }
}

/// <summary>A stick kept ready to take over in one array.</summary>
public sealed record SpareStick(string Array, string Key, string Name);

public sealed class SettingsData
{
    public bool AutoUnlock { get; set; } = true;
    public bool StayInFront { get; set; } = true;
    /// <summary>On only after the user agrees to Kingston's licence being accepted for them.</summary>
    public bool AutoSetup { get; set; }
    public bool AskedSetup { get; set; }
    public bool AutoReplace { get; set; }
    public List<SpareStick> Spares { get; set; } = new();
    /// <summary>When each replaced array piece was made, by "array/piece", so an older copy is never taken for the current one.</summary>
    public Dictionary<string, DateTime> Replaced { get; set; } = new();
    public Dictionary<string, StickRecord> Sticks { get; set; } = new();
    public HashSet<string> TrustedLaunchers { get; set; } = new();
}

public sealed class Settings
{
    readonly string? _path;
    public SettingsData Data { get; }
    public Settings(string? path)
    {
        _path = path;
        // A damaged file is an error, not a reset: it holds the failure counts that protect against lockout.
        Data = path != null && File.Exists(path)
            ? JsonSerializer.Deserialize<SettingsData>(File.ReadAllText(path)) ?? throw new InvalidDataException("Settings file is empty.")
            : new SettingsData();
    }
    public StickRecord For(string key)
    {
        if (!Data.Sticks.TryGetValue(key, out var r)) Data.Sticks[key] = r = new StickRecord();
        return r;
    }
    public void Save()
    {
        if (_path == null) return;
        Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
        var tmp = _path + ".tmp";
        using (var f = new FileStream(tmp, FileMode.Create))
        {
            JsonSerializer.Serialize(f, Data, new JsonSerializerOptions { WriteIndented = true });
            f.Flush(true);
        }
        File.Move(tmp, _path, true);
    }
}
