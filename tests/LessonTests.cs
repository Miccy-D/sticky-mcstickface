using Sticky.Core;
static class LessonTests
{
    static void Must(bool b, string m) { if (!b) throw new Exception(m); }
    public static void Run(Action<string, Action> test)
    {
        test("labs: every one in LABS.md has all of its parts", () =>
        {
            var dir = AppContext.BaseDirectory; while (!File.Exists(Path.Combine(dir, "LABS.md"))) dir = Path.GetDirectoryName(dir) ?? throw new Exception("LABS.md not found");
            var md = File.ReadAllText(Path.Combine(dir, "LABS.md")); var all = Lesson.Read(md); Must(all.Count == System.Text.RegularExpressions.Regex.Matches(md, @"(?m)^## \d+\.").Count && all.Count > 0, "one was not read"); Must(all.Select(l => l.Key).Distinct().Count() == all.Count, "two share a key");
            string[] tabs = ["sticks", "vaults", "arrays"], helps = ["", "sample", "unplug"], whens = ["", "vault", "four", "opened", "short1", "short2", "stuck", "unstuck", "whole", "twice", "entries2", "entries3", "recordbad", "array", "arrayshort", "arraywhole", "arraydead"];
            foreach (var l in all)
            {
                Must(l.Number == all.IndexOf(l) + 1, l.Title + ": number"); Must(l.Options.Count == 3 && l.Right is >= 0 and < 3, l.Title + ": guess"); Must(l.Steps.Count >= 2 && l.Check.Count == 2 && l.Check.All(c => c.Answer != ""), l.Title + ": steps or check");
                foreach (var s in l.Steps) Must(!s.Text.Contains("<!--") && helps.Contains(s.Help) && whens.Contains(s.When) && (s.Show == "" || tabs.Contains(s.Show.Split('/')[0])), l.Title + ": " + s);
            }
            Must(all.Select(l => l.Right).Distinct().Count() == 3, "the answer is always in the same place");
        });
        test("labs: the K of N sums match working them out by hand", () => { void Near(double a, double b) => Must(Math.Abs(a - b) < 0.00006, $"{a} not {b}"); Near(Odds.AtLeast(1, 1, 0.9), 0.9); Near(Odds.AtLeast(2, 3, 0.9), 0.972); Near(Odds.AtLeast(3, 5, 0.9), 0.99144); Near(Odds.AtLeast(3, 5, 0.1), 0.00856); Near(Odds.AtLeast(5, 5, 0.9), 0.59049); });
    }
}
