using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Sticky.Core;
namespace Sticky.UI;

/// <summary>Short quizzes: five questions, each explained as soon as it's answered.</summary>
public sealed partial class LearnView
{
    public const int QuizLength = 5; public readonly List<Question> Questions = Question.Read(Doc.Read("QUIZ.md")); readonly Random _dice = new();
    sealed class Round { public string Topic = ""; public List<Question> Asked = []; public List<int[]> Order = []; public List<int> Chose = []; public int At; public bool Over => At >= Asked.Count; }
    Round? _quiz; public Question? Asking => _quiz is { Over: false } q ? q.Asked[q.At] : null;

    Control QuizCard()
    {
        int right = Questions.Count(q => _done.Answer(q.Id)?.Right == true), missed = Questions.Count(q => _done.Answer(q.Id)?.Right == false); var words = new StackPanel { Spacing = 3, VerticalAlignment = VerticalAlignment.Center, Children = { T("Quick quiz", 16, true), T($"{QuizLength} questions, about two minutes. " + (right + missed == 0 ? "No marks are sent anywhere." : $"You know {right} of {Questions.Count} so far." + (missed > 0 ? $" {missed} to try again." : "")), 14, false, Dim) } };
        var g = new Grid { ColumnDefinitions = new("*,Auto"), ColumnSpacing = 14 }; g.Children.Add(words); var go = B("Start a quiz", () => StartQuiz("")); Grid.SetColumn(go, 1); g.Children.Add(go);
        var row = new WrapPanel { ItemSpacing = 6, LineSpacing = 6 }; foreach (var topic in Lessons.Select(l => l.Group).Distinct()) { var b = B(topic, () => StartQuiz(topic)); b.FontSize = 13; b.Padding = new(11, 5); AutomationProperties.SetName(b, "Quiz on " + topic); row.Children.Add(b); }
        var pick = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 10, Children = { T("Or one topic:", 13.5, false, Dim), row } }; ((TextBlock)pick.Children[0]).VerticalAlignment = VerticalAlignment.Center; return LearnPanels.Section("", new StackPanel { Spacing = 11, Children = { g, pick } });
    }
    public void StartQuiz(string topic)
    {
        Leave(); var labs = Lessons.Where(l => topic == "" || l.Group == topic).Select(l => l.Key).ToHashSet(); _done.Load(); var r = new Round { Topic = topic, Asked = Question.Pick(Questions.Where(q => labs.Contains(q.Lab)), _done, QuizLength, _dice) };
        foreach (var q in r.Asked) { r.Order.Add(Enumerable.Range(0, q.Options.Count).OrderBy(_ => _dice.Next()).ToArray()); r.Chose.Add(-1); } _quiz = r; LayQuiz();
    }
    void LayQuiz()
    {
        var z = _quiz!; var page = new Grid { RowDefinitions = new("Auto,Auto,*,Auto"), RowSpacing = 14 }; var head = new Grid { ColumnDefinitions = new("Auto,*,Auto"), ColumnSpacing = 16 }; head.Children.Add(B("‹ All labs", Home));
        var name = new StackPanel { Spacing = 1, Children = { T("Quick quiz", 20, true), T(z.Topic == "" ? "A mix from every topic" : z.Topic, 13, false, Dim) } }; Grid.SetColumn(name, 1); head.Children.Add(name); var big = Larger(); Grid.SetColumn(big, 2); head.Children.Add(big); page.Children.Add(head);
        var bar = new Grid { ColumnDefinitions = new(string.Join(",", z.Asked.Select(_ => "*"))), ColumnSpacing = 6 }; for (int i = 0; i < z.Asked.Count; i++) { int c = z.Chose[i]; var b = new Border { Height = 7, CornerRadius = new(4), Background = c < 0 ? i == z.At ? Amber : Edge : c == z.Asked[i].Right ? Green : Red }; Grid.SetColumn(b, i); bar.Children.Add(b); } Grid.SetRow(bar, 1); page.Children.Add(bar);
        var body = new StackPanel { Spacing = 14, MaxWidth = 760, Margin = new(0, 4, 14, 20) }; var foot = new Grid { ColumnDefinitions = new("Auto,*,Auto") }; Control? first = null; void Right(Control c) { Grid.SetColumn(c, 2); foot.Children.Add(c); }
        if (z.Over)
        {
            int ok = z.Asked.Where((q, i) => z.Chose[i] == q.Right).Count(); body.Children.Add(T($"{ok} of {z.Asked.Count}", 40, true, Amber)); body.Children.Add(T(ok == z.Asked.Count ? "All of them. Try again in a few days: remembering later is what makes it stick." : "The ones you missed will come up again next time. Looking again now helps too.", 15.5, false, Dim));
            for (int i = 0; i < z.Asked.Count; i++) { var q = z.Asked[i]; bool good = z.Chose[i] == q.Right; var s = new StackPanel { Spacing = 7, Children = { Doc.Line((good ? "✓ " : "✗ ") + q.Text, 15, FontWeight.SemiBold), T(q.Options[q.Right], 14.5, false, Green) } }; if (!good) s.Children.Add(LabButton(q)); body.Children.Add(LearnPanels.Section("", s)); }
            foot.Children.Add(B("Back to the labs", Home)); var more = B("Five more", () => StartQuiz(z.Topic), true); Right(more); first = more;
        }
        else
        {
            var q = z.Asked[z.At]; int chose = z.Chose[z.At]; bool done = chose >= 0; body.Children.Add(T($"Question {z.At + 1} of {z.Asked.Count}", 13, true, Amber)); body.Children.Add(Doc.Line(q.Text, 20, FontWeight.SemiBold)); int n = 0;
            foreach (int i in z.Order[z.At])
            {
                int me = i; bool right = i == q.Right, mine = i == chose; string mark = !done ? $"{(char)('A' + n)}" : right ? "✓" : mine ? "✗" : ""; var k = !done ? Dim : right ? Green : mine ? Red : Dim; var g = new Grid { ColumnDefinitions = new("26,*") }; var m = T(mark, 16, true, k); g.Children.Add(m); var t = T(q.Options[i], 16, done && right, done && !right && !mine ? Dim : Brushes.White); Grid.SetColumn(t, 1); g.Children.Add(t);
                var box = new Border { BorderBrush = done && (right || mine) ? k : Brush.Parse("#39434F"), BorderThickness = new(2), CornerRadius = new(10), Padding = new(16, 12), Child = g };
                if (done) { box.Background = Brush.Parse("#1B2129"); body.Children.Add(box); } else { var b = new Button { Content = box, HorizontalAlignment = HorizontalAlignment.Stretch }; b.Classes.Add("answer"); AutomationProperties.SetName(b, $"{(char)('A' + n)}: {q.Options[i]}"); b.Click += (_, _) => { if (_quiz != z || z.Chose[z.At] >= 0) return; z.Chose[z.At] = me; _done.Record(q.Id, me == q.Right); LayQuiz(); }; body.Children.Add(b); first ??= b; }
                n++;
            }
            if (done) { bool ok = chose == q.Right; var s = new StackPanel { Spacing = 9, Children = { T(ok ? "That's right" : "Not quite", 16, true, ok ? Green : Red), Doc.Line(q.Why, 15.5, FontWeight.Normal), LabButton(q) } }; AutomationProperties.SetLiveSetting(s.Children[0], AutomationLiveSetting.Polite); body.Children.Add(LearnPanels.Section("", s)); bool last = z.At == z.Asked.Count - 1; var next = B(last ? "See how you did" : "Next question", () => { z.At++; LayQuiz(); }, true); Right(next); first = next; }
            else foot.Children.Add(T("Choose an answer. You'll see why straight away.", 13.5, false, Dim));
        }
        Scroll = new ScrollViewer { Content = body }; Grid.SetRow(Scroll, 2); page.Children.Add(Scroll); var line = new Border { Child = foot, MinHeight = 50 }; line.Classes.Add("foot"); line.Margin = new(0); Grid.SetRow(line, 3); page.Children.Add(line); _zoom.Child = page; if (first != null) Focus(first);
    }
    Button LabButton(Question q) { var l = Lessons.First(l => l.Key == q.Lab); var b = B("Open the lab: " + l.Title, () => Open(l)); b.FontSize = 13.5; b.HorizontalAlignment = HorizontalAlignment.Left; return b; }
}
