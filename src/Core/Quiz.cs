using System.Text.RegularExpressions;
namespace Sticky.Core;

/// <summary>One multiple-choice question, read from QUIZ.md. Every one belongs to a lab.</summary>
public sealed record Question(string Id, string Lab, string Text, List<string> Options, int Right, string Why)
{
    public static List<Question> Read(string md)
    {
        var all = new List<Question>();
        foreach (var part in Regex.Split(md.Replace("\r", ""), "(?m)^## ").Skip(1))
        {
            var lab = Regex.Match(part, "<!-- quiz: (.+?) -->").Groups[1].Value; if (lab == "") continue; int n = 0;
            foreach (Match m in Regex.Matches(part, @"^\*\*Q\d+\. (.+)\*\*\n\n((?:- \[[ x]\] .+\n)+)\n> (.+)", RegexOptions.Multiline))
            {
                var o = m.Groups[2].Value.Trim().Split('\n'); if (o.Count(x => x[3] == 'x') != 1) throw new InvalidDataException($"\"{m.Groups[1].Value}\" needs exactly one right answer");
                all.Add(new($"{lab}-{++n}", lab, m.Groups[1].Value, o.Select(x => x[6..].Trim()).ToList(), Array.FindIndex(o, x => x[3] == 'x'), m.Groups[3].Value.Trim()));
            }
        }
        return all;
    }

    /// <summary>Chooses a short quiz: first what was missed last time, then new questions from labs already started, then other new ones, then whatever was answered longest ago. No lab comes up twice until every lab has had a turn.</summary>
    public static List<Question> Pick(IEnumerable<Question> from, LabProgress p, int count, Random dice)
    {
        (int, DateTime) Rank(Question q) => p.Answer(q.Id) is not { } a ? (p[q.Lab] != null ? 1 : 2, default) : a.Right ? (3, a.When) : (0, default);
        var line = from.OrderBy(_ => dice.Next()).OrderBy(Rank).ToList(); var got = new List<Question>(); // sorting keeps the shuffled order among equals
        while (got.Count < count && line.Count > 0) { var labs = new HashSet<string>(); foreach (var q in line.ToList()) if (got.Count < count && labs.Add(q.Lab)) { got.Add(q); line.Remove(q); } }
        return got.OrderBy(_ => dice.Next()).ToList();
    }
}
