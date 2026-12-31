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
                Must(l.Related == "" || all.Any(x => x.Key == l.Related && x != l), l.Title + ": related lab"); Must(l.Number == all.IndexOf(l) + 1, l.Title + ": number"); Must(l.Options.Count == 3 && l.Right is >= 0 and < 3, l.Title + ": guess"); Must(l.Steps.Count >= 2 && l.Check.Count == 2 && l.Check.All(c => c.Answer != ""), l.Title + ": steps or check");
                foreach (var s in l.Steps) Must(!s.Text.Contains("<!--") && helps.Contains(s.Help) && whens.Contains(s.When) && (s.Show == "" || tabs.Contains(s.Show.Split('/')[0])), l.Title + ": " + s);
            }
            Must(all.Select(l => l.Right).Distinct().Count() == 3, "the answer is always in the same place");
        });
        test("labs: progress is kept, shared by two windows, and reads the old file", () =>
        {
            var f = Path.Combine(Path.GetTempPath(), "learn-" + Guid.NewGuid().ToString("N") + ".txt");
            try
            {
                File.WriteAllLines(f, ["quorum", "bad|x|y|z", "", "a|999|77|"]); var a = new LabProgress(f); a.Load(); Must(a["quorum"]!.Done && a.DoneCount == 1 && a["bad"] == null, "the old file"); Must(a["a"]!.Count == 3 && a["a"]!.Last == 4, "numbers out of range");
                var b = new LabProgress(f); b.Load(); a.See("raid", 0); b.See("mfa", 2); a.See("raid", 3); a.Load(); Must(a["mfa"]!.Saw(2) && a["raid"]!.Count == 2 && !a["raid"]!.Saw(1) && a.Latest!.Key == "raid", "one window lost the other's");
                b.Finish("raid"); a.Load(); Must(a["raid"]!.Done && a.Latest!.Key == "mfa", "finished"); a.See("raid", 1); Must(a["raid"]!.Done, "looking again un-finished it"); a.Clear(); b.Load(); Must(!b.Any, "cleared");
            }
            finally { File.Delete(f); }
        });
        test("quiz: every lab has questions, and the ones missed come back first", () =>
        {
            var dir = AppContext.BaseDirectory; while (!File.Exists(Path.Combine(dir, "QUIZ.md"))) dir = Path.GetDirectoryName(dir) ?? throw new Exception("QUIZ.md not found"); var md = File.ReadAllText(Path.Combine(dir, "QUIZ.md")); var all = Question.Read(md); var labs = Lesson.Read(File.ReadAllText(Path.Combine(dir, "LABS.md")));
            Must(all.Count == System.Text.RegularExpressions.Regex.Matches(md, @"(?m)^\*\*Q\d").Count, "one was not read"); Must(all.All(q => q.Options.Count == 3 && q.Options.Distinct().Count() == 3 && q.Why.Length > 20), "a part is missing"); Must(labs.All(l => all.Count(q => q.Lab == l.Key) >= 2) && all.All(q => labs.Any(l => l.Key == q.Lab)), "a lab has none"); Must(all.Select(q => q.Id).Distinct().Count() == all.Count, "two share a name");
            var f = Path.Combine(Path.GetTempPath(), "quiz-" + Guid.NewGuid().ToString("N") + ".txt");
            try
            {
                var p = new LabProgress(f); var d = new Random(3); Must(Question.Pick(all, p, 5, d) is { Count: 5 } five && five.Select(q => q.Lab).Distinct().Count() == 5, "not five different labs"); foreach (var q in all) p.Record(q.Id, q.Id != "raid-2"); p.See("raid", 1); var again = new LabProgress(f); again.Load(); Must(again.Answer("raid-2") is { Right: false } && again.Answer("raid-1") is { Right: true } && again["raid"]!.Saw(1), "not kept");
                for (int i = 0; i < 20; i++) Must(Question.Pick(all, again, 5, d).Any(q => q.Id == "raid-2"), "the missed one didn't come back"); Must(Question.Pick(all.Take(3), again, 5, d).Count == 3, "a short list"); again.Record("raid-2", true); Must(again.Answer("raid-2")!.Right, "still wrong"); again.Clear(); Must(!again.Any, "cleared");
            }
            finally { File.Delete(f); }
        });
        test("labs: the K of N sums match working them out by hand", () => { void Near(double a, double b) => Must(Math.Abs(a - b) < 0.00006, $"{a} not {b}"); Near(Odds.AtLeast(1, 1, 0.9), 0.9); Near(Odds.AtLeast(2, 3, 0.9), 0.972); Near(Odds.AtLeast(3, 5, 0.9), 0.99144); Near(Odds.AtLeast(3, 5, 0.1), 0.00856); Near(Odds.AtLeast(5, 5, 0.9), 0.59049); });
    }
}
