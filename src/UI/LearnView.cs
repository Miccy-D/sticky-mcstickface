using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using Sticky.Core;
namespace Sticky.UI;

/// <summary>The Learn tab: every lab as a card, then one lab at a time in five short steps.</summary>
public sealed class LearnView : UserControl
{
    const string Web = "https://github.com/Miccy-D/sticky-mcstickface/blob/main/";
    static readonly IBrush Amber = Brush.Parse("#F2B84B"), Dim = Brush.Parse("#9BA5B3"), Green = Brush.Parse("#4CCB8F"), Red = Brush.Parse("#FF9C9C"), Edge = Brush.Parse("#29303A"), Dark = Brush.Parse("#14181E");
    static readonly string[] Steps = ["Guess", "Watch", "Try it", "Check", "Real world"];
    public readonly List<Lesson> Lessons; readonly string _teachers; readonly HashSet<string> _done = []; readonly string? _file; readonly bool _demo; readonly LayoutTransformControl _zoom = new(); bool _large;
    readonly Dictionary<string, int> _guess = []; Lesson? _at; int _step; Control? _panel; public ScrollViewer? Scroll; public Explainer? Movie; public Lesson? Current => _at;
    /// <summary>Starts a practical lab's guide in the demo, or opens the demo from the normal app.</summary>
    public Action<Lesson>? Practise; public Action<string>? OpenWeb;

    public LearnView(bool demo, string? progress)
    {
        _demo = demo; _file = progress; var md = Doc.Read("LABS.md"); Lessons = Lesson.Read(md); _teachers = md[md.IndexOf("## For teachers", StringComparison.Ordinal)..];
        try { if (_file != null && File.Exists(_file)) _done.UnionWith(File.ReadAllLines(_file)); } catch (Exception x) when (x is IOException or UnauthorizedAccessException) { }
        Content = _zoom; Home();
    }
    void Save() { try { if (_file != null) { Directory.CreateDirectory(Path.GetDirectoryName(_file)!); File.WriteAllLines(_file, _done); } } catch (Exception x) when (x is IOException or UnauthorizedAccessException) { } }
    static TextBlock T(string t, double size = 14.5, bool bold = false, IBrush? k = null) => new() { Text = t, FontSize = size, FontWeight = bold ? FontWeight.SemiBold : FontWeight.Normal, Foreground = k ?? Brushes.White, TextWrapping = TextWrapping.Wrap };
    static Button B(string text, Action go, bool main = false) { var b = new Button { Content = text, VerticalAlignment = VerticalAlignment.Center }; b.Classes.Add(main ? "main" : "quiet"); b.Click += (_, _) => go(); return b; }
    Button Larger() => B(_large ? "Normal text" : "Larger text", () => { _large = !_large; _zoom.LayoutTransform = _large ? new ScaleTransform(1.3, 1.3) : null; if (_at == null) Home(); else Lay(); });
    void Focus(Control c) => Dispatcher.UIThread.Post(() => c.Focus(), DispatcherPriority.Loaded);

    // ---- every lab ----
    public void Home()
    {
        _at = null; _panel = null; Movie = null; int n = Lessons.Count(l => _done.Contains(l.Key)); var next = Lessons.FirstOrDefault(l => !_done.Contains(l.Key)); var body = new StackPanel { Spacing = 18, Margin = new(0, 0, 14, 20) };
        var top = new Grid { ColumnDefinitions = new("*,Auto,Auto,Auto"), ColumnSpacing = 8 }; var words = new StackPanel { Spacing = 3 }; words.Children.Add(T("Learn", 18, true)); words.Children.Add(T("Security ideas you can try for yourself. Each lab takes a few minutes, and nothing here can harm your files.", 14, false, Dim)); top.Children.Add(words); void Put(Control c, int i) { Grid.SetColumn(c, i); top.Children.Add(c); } if (n > 0) Put(B("Start over", () => { _done.Clear(); Save(); Home(); }), 1); Put(B("For teachers", Teachers), 2); Put(Larger(), 3);
        if (next != null)
        {
            var g = new Grid { ColumnDefinitions = new("Auto,*,Auto"), ColumnSpacing = 20 }; g.Children.Add(Thumb(next, 200)); var s = new StackPanel { Spacing = 5, VerticalAlignment = VerticalAlignment.Center }; s.Children.Add(T(n == 0 ? "Start here" : $"Next up. {n} of {Lessons.Count} done", 13, true, Amber)); s.Children.Add(T(next.Title, 21, true)); s.Children.Add(T($"{next.Topic}. About {next.Minutes} minutes.", 14, false, Dim)); if (n > 0) s.Children.Add(new ProgressBar { Maximum = Lessons.Count, Value = n, Height = 6, MinHeight = 6, CornerRadius = new(3), MaxWidth = 320, HorizontalAlignment = HorizontalAlignment.Left, Width = 320 }); Grid.SetColumn(s, 1); g.Children.Add(s); var go = B(n == 0 ? "Start" : "Continue", () => Open(next), true); Grid.SetColumn(go, 2); g.Children.Add(go);
            body.Children.Add(new Border { Background = Brush.Parse("#1D1B16"), BorderBrush = Brush.Parse("#5C4A24"), BorderThickness = new(1), CornerRadius = new(14), Padding = new(16), Child = g });
        }
        else body.Children.Add(LearnPanels.Section("You've finished every lab", T("Come back in a week and try the Check step again. Remembering later is what makes it stick.", 14.5, false, Dim)));
        foreach (var group in Lessons.GroupBy(l => l.Group)) { body.Children.Add(T(group.Key, 16, true)); var w = new WrapPanel { ItemSpacing = 12, LineSpacing = 12, Margin = new(0, -8, 0, 4) }; foreach (var l in group) w.Children.Add(CardFor(l)); body.Children.Add(w); }
        var page = new Grid { RowDefinitions = new("Auto,*"), RowSpacing = 14 }; page.Children.Add(top); Scroll = new ScrollViewer { Content = body }; Grid.SetRow(Scroll, 1); page.Children.Add(Scroll); _zoom.Child = page;
    }
    static Control Thumb(Lesson l, double width) { var e = new Explainer(l.Key, l.Watch) { IsHitTestVisible = false }; AutomationProperties.SetAccessibilityView(e, AccessibilityView.Raw); e.Show(0); double k = width / Explainer.W; return new Border { Width = width, Height = Explainer.Scene * k, ClipToBounds = true, CornerRadius = new(8), Child = new Viewbox { Width = width, Height = Explainer.H * k, VerticalAlignment = VerticalAlignment.Top, Child = e } }; }
    Control CardFor(Lesson l)
    {
        bool done = _done.Contains(l.Key); var s = new StackPanel { Spacing = 7 }; s.Children.Add(Thumb(l, 167)); s.Children.Add(new TextBlock { Text = l.Title, FontSize = 14.5, FontWeight = FontWeight.SemiBold, TextWrapping = TextWrapping.Wrap, Height = 40 }); s.Children.Add(new TextBlock { Text = l.Topic, FontSize = 13, Foreground = Dim, TextWrapping = TextWrapping.Wrap, Height = 36 });
        var foot = new Grid { ColumnDefinitions = new("*,Auto") }; foot.Children.Add(T($"{l.Minutes} min" + (l.Practical ? ", with sticks" : ""), 12.5, false, Dim)); if (done) { var d = T("✓ Done", 12.5, true, Green); Grid.SetColumn(d, 1); foot.Children.Add(d); } s.Children.Add(foot);
        var b = new Button { Width = 191, Padding = new(11), Content = s, HorizontalContentAlignment = HorizontalAlignment.Stretch }; b.Classes.Add("lab"); AutomationProperties.SetName(b, $"{l.Title}. {l.Topic}. {l.Minutes} minutes{(done ? ". Done" : "")}"); b.Click += (_, _) => Open(l); return b;
    }
    void Teachers()
    {
        var body = new StackPanel { Spacing = 12, MaxWidth = 760, HorizontalAlignment = HorizontalAlignment.Left, Margin = new(0, 0, 14, 30) }; Doc.Fill(body, _teachers); body.Children.Add(ReadMore(_teachers)); var page = new Grid { RowDefinitions = new("Auto,*"), RowSpacing = 14 }; page.Children.Add(new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, Children = { B("‹ All labs", Home), Larger() } }); Scroll = new ScrollViewer { Content = body }; Grid.SetRow(Scroll, 1); page.Children.Add(Scroll); _zoom.Child = page;
    }

    // ---- one lab ----
    public void Open(string key, int step) { if (Lessons.FirstOrDefault(l => l.Key == key) is { } l) { Open(l); GoTo(step); } }
    public void Open(Lesson l) { _at = l; _step = 0; _panel = null; Lay(); }
    public void GoTo(int step) { _step = Math.Clamp(step, 0, Steps.Length - 1); Lay(); }
    void Lay()
    {
        var l = _at!; Movie = null; var page = new Grid { RowDefinitions = new("Auto,Auto,*,Auto"), RowSpacing = 14 };
        var head = new Grid { ColumnDefinitions = new("Auto,*,Auto"), ColumnSpacing = 16 }; head.Children.Add(B("‹ All labs", Home)); var name = new StackPanel { Spacing = 1, Children = { T(l.Title, 20, true), T($"{l.Topic}. About {l.Minutes} minutes.", 13, false, Dim) } }; Grid.SetColumn(name, 1); head.Children.Add(name); var big = Larger(); Grid.SetColumn(big, 2); head.Children.Add(big); page.Children.Add(head);
        // Where you are, and where you can go.
        var bar = new Grid { ColumnDefinitions = new(string.Join(",", Steps.Select(_ => "*"))), ColumnSpacing = 6 }; for (int i = 0; i < Steps.Length; i++) { int n = i; bool on = i == _step, past = i < _step; var b = new Button { HorizontalAlignment = HorizontalAlignment.Stretch, Content = new StackPanel { Spacing = 6, Children = { new Border { Height = 5, CornerRadius = new(3), Background = on ? Amber : past ? Green : Edge }, new TextBlock { Text = $"{i + 1}. {Steps[i]}", FontSize = 13, FontWeight = on ? FontWeight.SemiBold : FontWeight.Normal, Foreground = on ? Brushes.White : Dim } } } }; b.Classes.Add("step"); AutomationProperties.SetName(b, $"Step {i + 1}, {Steps[i]}{(on ? ", you are here" : "")}"); b.Click += (_, _) => GoTo(n); Grid.SetColumn(b, i); bar.Children.Add(b); }
        Grid.SetRow(bar, 1); page.Children.Add(bar);
        var body = new StackPanel { Spacing = 16, MaxWidth = 760, Margin = new(0, 4, 14, 20) }; switch (_step) { case 0: Guess(l, body); break; case 1: Watch(l, body); break; case 2: TryIt(l, body); break; case 3: Check(l, body); break; default: Real(l, body); break; } Scroll = new ScrollViewer { Content = body }; Grid.SetRow(Scroll, 2); page.Children.Add(Scroll);
        var foot = new Grid { ColumnDefinitions = new("Auto,*,Auto") }; if (_step > 0) foot.Children.Add(B("Back", () => GoTo(_step - 1))); bool last = _step == Steps.Length - 1; var go = B(last ? "Finish" : "Next: " + Steps[_step + 1], () => { if (!last) { GoTo(_step + 1); return; } _done.Add(l.Key); Save(); Home(); }, true); Grid.SetColumn(go, 2); foot.Children.Add(go); var line = new Border { Child = foot }; line.Classes.Add("foot"); line.Margin = new(0); Grid.SetRow(line, 3); page.Children.Add(line); _zoom.Child = page; Focus(go);
    }
    void Guess(Lesson l, StackPanel body)
    {
        body.Children.Add(Doc.Line(l.Idea, 17, FontWeight.Normal)); var s = new StackPanel { Spacing = 9 }; s.Children.Add(T("Your guess", 13, true, Amber)); s.Children.Add(Doc.Line(l.Guess, 19, FontWeight.SemiBold)); var said = T("", 14, false, Dim); void Tell() => said.Text = _guess.ContainsKey(l.Key) ? "Noted. Watch and try it, then see how you did." : "No marks here. A wrong guess helps you remember the right answer."; Tell();
        for (int i = 0; i < l.Options.Count; i++) { int n = i; var r = new RadioButton { GroupName = "guess", IsChecked = _guess.TryGetValue(l.Key, out int g) && g == i, Content = T(l.Options[i], 15.5), HorizontalAlignment = HorizontalAlignment.Stretch }; r.Classes.Add("option"); r.IsCheckedChanged += (_, _) => { if (r.IsChecked == true) { _guess[l.Key] = n; Tell(); } }; s.Children.Add(r); } s.Children.Add(said); body.Children.Add(LearnPanels.Section("", s));
    }
    void Watch(Lesson l, StackPanel body)
    {
        var m = Movie = new Explainer(l.Key, l.Watch); m.Show(0); m.Go(0); var frame = new Viewbox { Child = m, Stretch = Stretch.Uniform, MaxWidth = 760 }; var dots = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 7, VerticalAlignment = VerticalAlignment.Center }; Button play = null!, back = null!, next = null!;
        void Tell() { play.Content = m.Playing ? "Pause" : m.Now >= m.Length ? "Play again" : "Play"; back.IsEnabled = m.Beat > 0; next.IsEnabled = m.Beat < m.Captions.Count - 1; dots.Children.Clear(); for (int i = 0; i < m.Captions.Count; i++) dots.Children.Add(new Border { Width = i == m.Beat ? 22 : 9, Height = 9, CornerRadius = new(5), Background = i == m.Beat ? Amber : i < m.Beat ? Green : Edge }); }
        play = B("Play", () => { if (m.Playing) m.Pause(); else m.Play(); }, true); play.MinWidth = 104; play.HorizontalContentAlignment = HorizontalAlignment.Center; back = B("Previous", () => { m.Show(m.Beat - 1); Tell(); }); next = B("One step", () => { m.Show(m.Beat + 1); Tell(); }); m.Changed += Tell; Tell();
        var row = new WrapPanel { ItemSpacing = 10, LineSpacing = 8 }; row.Children.AddRange([play, back, next, dots]); body.Children.Add(frame); body.Children.Add(row); body.Children.Add(T($"{Math.Round(m.Length):0} seconds. No sound: the words are in the picture.", 13, false, Dim)); body.Children.Add(LearnPanels.Expand("Read the words instead", string.Join("\n", l.Watch.Select((w, i) => $"{i + 1}. {w}"))));
    }
    static Control Numbered(IEnumerable<string> list) { var s = new StackPanel { Spacing = 8 }; int n = 0; foreach (var t in list) { var g = new Grid { ColumnDefinitions = new("34,*") }; g.Children.Add(new Border { Width = 24, Height = 24, CornerRadius = new(12), Background = Brush.Parse("#3A2F18"), VerticalAlignment = VerticalAlignment.Top, HorizontalAlignment = HorizontalAlignment.Left, Child = new TextBlock { Text = $"{++n}", FontSize = 13, FontWeight = FontWeight.Bold, Foreground = Amber, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center } }); var l = Doc.Line(t, 15, FontWeight.Normal); Grid.SetColumn(l, 1); g.Children.Add(l); s.Children.Add(g); } return s; }
    void TryIt(Lesson l, StackPanel body)
    {
        body.Children.Add(Numbered(l.Steps.Select(s => s.Text)));
        if (l.Practical) { var go = B(_demo ? "Start, with a guide" : "Open the practice demo", () => Practise?.Invoke(l), true); go.FontSize = 15.5; go.HorizontalAlignment = HorizontalAlignment.Left; body.Children.Add(LearnPanels.Section(_demo ? "Do this one in the app" : "Do this one with pretend sticks", T(_demo ? "A guide stays at the bottom of the window. It shows you where to click, and ticks off each step as you do it. The sticks are simulated, so nothing real can be lost." : "It opens in a second window, so your own sticks and files aren't touched. If the demo is already open, switch to it and choose this lab there.", 14.5, false, Dim), go)); }
        else body.Children.Add(_panel ??= LearnPanels.For(l) ?? T("Talk it through."));
    }
    void Check(Lesson l, StackPanel body)
    {
        var s = new StackPanel { Spacing = 9 }; if (_guess.TryGetValue(l.Key, out int g)) { bool ok = g == l.Right; s.Children.Add(T(ok ? "You guessed it" : "A useful surprise", 13, true, ok ? Green : Amber)); if (!ok) s.Children.Add(T("You guessed: " + l.Options[g], 14.5, false, Dim)); } else s.Children.Add(T("The answer", 13, true, Amber)); s.Children.Add(T(l.Guess, 14.5, false, Dim)); s.Children.Add(T(l.Options[l.Right], 20, true)); s.Children.Add(Doc.Line(l.See, 15.5, FontWeight.Normal)); body.Children.Add(LearnPanels.Section("What happened", s));
        body.Children.Add(T("Check yourself", 16, true)); body.Children.Add(T("Say your answer first, then look.", 14, false, Dim)); foreach (var q in l.Check) { var a = Doc.Line(q.Answer, 15.5, FontWeight.Normal); a.IsVisible = false; Button b = null!; b = B("Show the answer", () => { a.IsVisible = true; b.IsVisible = false; }); b.HorizontalAlignment = HorizontalAlignment.Left; body.Children.Add(LearnPanels.Section("", Doc.Line(q.Question, 16, FontWeight.SemiBold), a, b)); }
    }
    void Real(Lesson l, StackPanel body)
    {
        body.Children.Add(LearnPanels.Section("At full scale", Doc.Line(l.Scale, 15, FontWeight.Normal))); body.Children.Add(LearnPanels.Section("Where this model breaks", Doc.Line(l.Breaks, 15, FontWeight.Normal))); var d = new StackPanel { Spacing = 8 }; Doc.Fill(d, string.Join("\n", l.Discuss.Select(x => "- " + x))); body.Children.Add(LearnPanels.Section("Talk about it", d)); var more = ReadMore(l.Scale + string.Join(" ", l.Discuss) + l.Idea + l.See + string.Join(" ", l.Cards.Select(c => c.Question))); if (more.IsVisible) body.Children.Add(more);
    }
    Control ReadMore(string md)
    {
        var w = new StackPanel { Spacing = 4 }; var links = System.Text.RegularExpressions.Regex.Matches(md, @"(?<!!)\[([^\]]+)\]\(([^)\s]+)\)").Select(m => (Text: m.Groups[1].Value, Url: m.Groups[2].Value)).DistinctBy(x => x.Url).ToList(); foreach (var (t, u) in links) { var url = u.StartsWith("http") ? u : Web + u; var b = new Button { Content = new TextBlock { Text = $"{char.ToUpper(t[0])}{t[1..]} ({new Uri(url).Host.Replace("www.", "")})", TextWrapping = TextWrapping.Wrap, Foreground = Brush.Parse("#9CC4FF"), TextDecorations = TextDecorations.Underline }, Background = Brushes.Transparent, Padding = new(4, 5), Cursor = new(StandardCursorType.Hand) }; ToolTip.SetTip(b, url); b.Click += (_, _) => OpenWeb?.Invoke(url); w.Children.Add(b); } var s = LearnPanels.Section("Read more, in your browser", w); s.IsVisible = links.Count > 0; return s;
    }
}
