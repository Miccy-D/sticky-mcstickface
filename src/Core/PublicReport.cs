using System.Text.RegularExpressions;
namespace Sticky.Core;

/// <summary>
/// Makes a report that is safe to post in public. Names the user chose, serial numbers and file paths are replaced.
/// Names are remembered from the moment they are first used, so ones deleted or changed later are still caught.
/// </summary>
public sealed class PublicReport
{
    public const string Issues = "https://github.com/Miccy-D/sticky-mcstickface/issues/new"; public const int MaxUrl = 7000;
    readonly Dictionary<string, string> _names = new(StringComparer.OrdinalIgnoreCase); readonly Dictionary<string, int> _count = new();

    public string Hide(string kind, string name)
    {
        name = name.Trim(); if (name == "") return kind;
        lock (_names) { if (_names.TryGetValue(name, out var a)) return a; int n = _count[kind] = _count.GetValueOrDefault(kind) + 1; return _names[name] = $"[{kind} {n}]"; }
    }

    static readonly Regex Paths = new(@"(?:[A-Za-z]:[\\/](?=[^\s,;)])|\\\\[^\s\\]|(?<![\w:/])/(?:home|mnt|tmp|root|Users)/).*?(?=['""\r\n]|$)", RegexOptions.Compiled);
    static readonly Regex Mail = new(@"[\w.+-]+@[\w-]+\.[\w.-]+", RegexOptions.Compiled), Long = new(@"\b[0-9A-Fa-f]{8,}\b", RegexOptions.Compiled);
    public string Clean(string text)
    {
        List<KeyValuePair<string, string>> names; lock (_names) names = _names.OrderByDescending(n => n.Key.Length).ToList();
        if (names.Count > 0) { var map = names.ToDictionary(n => n.Key, n => n.Value, StringComparer.OrdinalIgnoreCase); text = Regex.Replace(text, @"(?<!\w)(?:" + string.Join("|", names.Select(n => Regex.Escape(n.Key))) + @")(?!\w)", m => map[m.Value], RegexOptions.IgnoreCase); }
        text = Regex.Replace(text, @"\bStick [0-9A-F]{6}\b", m => Hide("stick", m.Value)); // sticks without a nickname show part of their serial number
        text = Regex.Replace(text, @"https://\S+", m => m.Value.Replace("https://", "https:\u0001\u0001")); text = Paths.Replace(text, "[path]").Replace("https:\u0001\u0001", "https://");
        return Long.Replace(Mail.Replace(text, "[email]"), "[id]");
    }

    /// <summary>What is shared along with the user's own words. They can edit it first.</summary>
    public string Details(string facts, IEnumerable<string> newestFirst) => $"**About this PC**\n\n{Clean(facts.Trim())}\n\n**Recent activity**, oldest first. Names, serial numbers and paths were removed by the app.\n\n{Fence}\n{string.Join("\n", newestFirst.Take(60).Select(Clean).Reverse()).Replace(Fence, "'''")}\n{Fence}\n";
    const string Fence = "```";
    /// <summary>The address of a filled-in issue. Browsers and GitHub limit its length, so the oldest activity goes first if it won't fit.</summary>
    public string Address(string what, string details)
    {
        details = details.Replace("\r\n", "\n"); string Make() => Url(Clean(Title(what)), $"**What went wrong**\n\n{Clean(what.Trim())}\n\n{details}"); int at = details.IndexOf(Fence + "\n");
        while (at >= 0 && Make().Length > MaxUrl) { int from = at + Fence.Length + 1, end = details.IndexOf('\n', from); if (end < 0 || details.AsSpan(from).StartsWith(Fence)) break; details = details.Remove(from, end + 1 - from); }
        while (Make().Length > MaxUrl && details.Length > 0) details = details[..(details.Length * 3 / 4)]; return Make();
    }
    public static string Title(string what) { var t = Regex.Replace(what.Trim(), @"\s+", " "); int stop = t.IndexOfAny(['.', '?', '!']); if (stop > 15) t = t[..stop]; return t.Length > 80 ? t[..79].TrimEnd() + "…" : t; }
    public static string Url(string title, string body) => $"{Issues}?title={Uri.EscapeDataString(title)}&body={Uri.EscapeDataString(body)}";
}
