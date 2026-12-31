namespace Sticky.Core;

/// <summary>Says what "Check sticks again" found, by comparing what was there before and after.</summary>
public static class Checked
{
    /// <summary>One vault, array or hunt, and how many of its pieces are here.</summary>
    public sealed record Thing(string Id, string Kind, string Label, int Pieces);
    /// <summary>True if reading the stick again might help. A damaged piece stays damaged.</summary>
    public static bool MayPass(string trouble) => trouble.Contains("could not be read:") || trouble.Contains("isn't responding");
    public static string Describe(int sticks, IReadOnlyList<Thing> before, IReadOnlyList<Thing> after, IReadOnlyList<string> trouble, IReadOnlyList<string> retried)
    {
        if (sticks == 0) return "There are no unlocked sticks to check. Plug one in, or unlock it on the Sticks page.";
        var said = new List<string>();
        foreach (var now in after) { int was = before.FirstOrDefault(b => b.Id == now.Id)?.Pieces ?? -1; if (was < 0 && now.Pieces > 0) said.Add($"Found {(now.Kind == "array" ? "an" : "a")} {now.Kind}, {now.Label}, with {Count(now.Pieces)}."); else if (now.Pieces > was && was >= 0) said.Add($"Found {now.Pieces - was} more {(now.Pieces - was == 1 ? "piece" : "pieces")} of {now.Label}."); else if (now.Pieces < was) said.Add($"{Count(was - now.Pieces)} of {now.Label} {(was - now.Pieces == 1 ? "is" : "are")} no longer there."); }
        foreach (var gone in before.Where(b => b.Pieces > 0 && after.All(a => a.Id != b.Id))) said.Add($"{gone.Label} is no longer there.");
        if (said.Count > 3) { int more = said.Count - 3; said = [.. said.Take(3), $"There {(more == 1 ? "is 1 more change" : $"are {more} more changes")} below."]; }
        if (retried.Count > 0) said.Add($"Asking {string.Join(" and ", retried)} to rejoin.");
        if (trouble.Count > 0) { said.Add((trouble.FirstOrDefault(MayPass) ?? trouble[0]) + (trouble.Count > 1 ? $" {trouble.Count - 1} more had trouble too." : "")); said.Add(trouble.Any(MayPass) ? "Unplug it, wait a few seconds and plug it back in." : "Checking again won't mend that, but your other sticks may still be enough."); }
        if (said.Count == 0) said.Add("Nothing has changed.");
        return $"Checked {sticks} {(sticks == 1 ? "stick" : "sticks")}. {string.Join(" ", said)}";
    }
    static string Count(int n) => n == 1 ? "1 piece" : $"{n} pieces";
}
