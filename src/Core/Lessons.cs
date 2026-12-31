using System.Text.RegularExpressions;
namespace Sticky.Core;

/// <summary>One thing to do. Show is "tab/button" to point at, Help is something the guide can do, and When is how the app knows it is done.</summary>
public sealed record LabStep(string Text, string Show, string Help, string When);
public sealed record QA(string Question, string Answer);

/// <summary>One lab, read from LABS.md. That file is also what people see on GitHub, so the words exist only once.</summary>
public sealed class Lesson
{
    public required int Number; public required string Title, Group, Key, Topic, Alt, Idea, Guess, See, InApp, Related, Scale, Breaks; public required int Minutes, Right;
    public required List<string> Options, Discuss, Watch; public required List<LabStep> Steps; public required List<QA> Check, Cards;
    /// <summary>It is done with the sticks, vaults and arrays in the demo, not in the lesson itself.</summary>
    public required bool Practical;

    /// <summary>What sort of lab it is, in words people see.</summary>
    public string Kind => Practical ? UseApp : Cards.Count > 0 ? Talk : Here; public const string UseApp = "Use the app", Here = "Try it here", Talk = "Talk it through";

    public static List<Lesson> Read(string md)
    {
        var all = new List<Lesson>();
        foreach (var part in Regex.Split(md.Replace("\r", ""), "(?m)^## ").Skip(1))
        {
            var m = Regex.Match(part, @"^(\d+)\. (.+)\n<!-- lesson: (.+?) \| (.+?) \| (\d+) \| (.+?) -->"); if (!m.Success) continue; string at = m.Groups[2].Value;
            string Need(string pattern) { var x = Regex.Match(part, pattern, RegexOptions.Singleline | RegexOptions.Multiline); return x.Success ? x.Groups[1].Value.Trim() : throw new InvalidDataException($"{at}: can't find {pattern}"); }
            string Para(string head) => Need($@"^\*\*{head}:\*\* (.+?)(?=\n|\z)");
            List<string> Items(string head, bool must = true) { var x = Regex.Match(part, $@"^\*\*{head}\*\*\n((?:(?:-|\d+\.) .+\n?)+)", RegexOptions.Multiline); if (!x.Success) return must ? throw new InvalidDataException($"{at}: no {head}") : []; return x.Groups[1].Value.Trim().Split('\n').Select(l => Regex.Replace(l, @"^(-|\d+\.) ", "").Trim()).ToList(); }
            QA Pair(string l) { var i = l.IndexOf(" **Answer:** ", StringComparison.Ordinal); return i < 0 ? new(l, "") : new(l[..i], l[(i + 13)..]); }
            var tries = Items("Try it"); LabStep Step(string l) { var c = Regex.Match(l, "<!--(.*?)-->"); string Of(string k) => Regex.Match(c.Groups[1].Value, $@"{k}: ([^|]+)").Groups[1].Value.Trim(); return new(Regex.Replace(l, " ?<!--.*?-->", ""), Of("show"), Of("do"), Of("when")); }
            all.Add(new()
            {
                Number = int.Parse(m.Groups[1].Value), Title = at, Group = m.Groups[3].Value, Key = m.Groups[4].Value, Minutes = int.Parse(m.Groups[5].Value), Topic = m.Groups[6].Value, Alt = Need(@"^!\[(.+?)\]"), Idea = Para("The idea"), Guess = Para("Guess first"),
                Options = Need(@"^\*\*Guess first:\*\* .+?\n((?:- .+?\n)+)").Split('\n').Select(x => x[2..].Trim()).ToList(), Right = int.Parse(Need(@"<!-- answer: (\d) -->")) - 1, Steps = tries.Select(Step).ToList(), Practical = tries.Any(t => t.Contains("<!--")),
                See = Para("What happened"), Check = Items("Check yourself").Select(Pair).ToList(), Cards = Items("Cards", false).Select(Pair).ToList(), Discuss = Items("Discuss"), Watch = Items("Watch"), InApp = Regex.Replace(Para("In this app"), " ?<!--.*?-->", ""), Related = Regex.Match(part, "<!-- lab: (.+?) -->").Groups[1].Value, Scale = Para("At full scale"), Breaks = Para("Where the model breaks")
            });
        }
        return all;
    }
}

/// <summary>Whether a vault can be opened or stolen, if sticks are lost or taken separately with the same chance.</summary>
public static class Odds
{
    public static double AtLeast(int k, int n, double p) { double sum = 0; for (int i = k; i <= n; i++) { double c = 1; for (int j = 0; j < i; j++) c = c * (n - j) / (j + 1); sum += c * Math.Pow(p, i) * Math.Pow(1 - p, n - i); } return sum; }
}
