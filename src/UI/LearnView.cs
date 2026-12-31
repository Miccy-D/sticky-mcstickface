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
public sealed partial class LearnView : UserControl
{
    const string Web = "https://github.com/Miccy-D/sticky-mcstickface/blob/main/";
    static readonly IBrush Amber = Brush.Parse("#F2B84B"), Dim = Brush.Parse("#9BA5B3"), Green = Brush.Parse("#4CCB8F"), Red = Brush.Parse("#FF9C9C"), Edge = Brush.Parse("#29303A"), Dark = Brush.Parse("#14181E");
    string _kind = ""; static readonly string[] Steps = ["Guess", "Watch", "Try it", "Check", "Real world"];
    public readonly List<Lesson> Lessons; readonly string _teachers; readonly LabProgress _done; readonly bool _demo; readonly LayoutTransformControl _zoom = new(); bool _large;
    readonly Dictionary<string, int> _guess = []; Lesson? _at; int _step; Control? _panel; public ScrollViewer? Scroll; public Explainer? Movie; public Lesson? Current => _at; public int Step => _step;
    /// <summary>Starts a practical lab's guide in the demo, or opens the demo from the normal app.</summary>
    public Action<Lesson>? Practise; public Action<string>? OpenWeb;

    public LearnView(bool demo, string? progress)
    {
        _demo = demo; _done = new(progress); var md = Doc.Read("LABS.md"); Lessons = Lesson.Read(md); _teachers = md[md.IndexOf("## For teachers", StringComparison.Ordinal)..];
        Content = _zoom; Home();
    }
    /// <summary>Shows progress made in the other window.</summary>
    public void Refresh() { if (_at == null && _quiz == null) Home(); }
    Control Tally(int n)
    {
        var g = new Grid { ColumnDefinitions = new("*,Auto,Auto"), ColumnSpacing = 8 }; var s = new StackPanel { Spacing = 7, VerticalAlignment = VerticalAlignment.Center, Margin = new(0, 0, 14, 0), Children = { T($"Your progress: {n} of {Lessons.Count} labs finished", 14, true), new ProgressBar { Maximum = Lessons.Count, Value = n, Height = 8, MinHeight = 8, CornerRadius = new(4), Foreground = Green, Background = Edge } } }; g.Children.Add(s);
        Button copy = null!, clear = null!; copy = B("Copy progress", async () => { if (TopLevel.GetTopLevel(this)?.Clipboard is { } c) try { await c.SetTextAsync(_done.Readable(Lessons)); copy.Content = "Copied"; } catch (Exception) { copy.Content = "Couldn't copy"; } }); ToolTip.SetTip(copy, "Copies a list you can paste into a message. Nothing is sent."); Grid.SetColumn(copy, 1); g.Children.Add(copy);
        bool sure = false; clear = B("Clear progress", () => { if (sure) { _done.Clear(); Home(); return; } sure = true; clear.Content = "Clear it all?"; clear.Classes.Set("quiet", false); clear.Classes.Set("danger", true); }); Grid.SetColumn(clear, 2); g.Children.Add(clear); return LearnPanels.Section("", g);
    }
    static TextBlock T(string t, double size = 14.5, bool bold = false, IBrush? k = null) => new() { Text = t, FontSize = size, FontWeight = bold ? FontWeight.SemiBold : FontWeight.Normal, Foreground = k ?? Brushes.White, TextWrapping = TextWrapping.Wrap };
    static Button B(string text, Action go, bool main = false) { var b = new Button { Content = text, VerticalAlignment = VerticalAlignment.Center }; b.Classes.Add(main ? "main" : "quiet"); b.Click += (_, _) => go(); return b; }
    Button Larger() => B(_large ? "Normal text" : "Larger text", () => { _large = !_large; _zoom.LayoutTransform = _large ? new ScaleTransform(1.3, 1.3) : null; if (_quiz != null) LayQuiz(); else if (_at == null) Home(); else Lay(); });
    void Focus(Control c) => Dispatcher.UIThread.Post(() => c.Focus(), DispatcherPriority.Loaded);

    void Leave() { _told = null; _go = _first = null; var old = Movie; Movie = null; if (old != null) { old.Detach(); old.Pause(); } _at = null; _panel = null; _quiz = null; }

    // ---- every lab ----
    public void Home()
    {
        Leave(); _done.Load(); bool Done(Lesson l) => _done[l.Key]?.Done == true; int n = Lessons.Count(Done); var on = Lessons.FirstOrDefault(l => l.Key == _done.Latest?.Key); var next = on ?? Lessons.FirstOrDefault(l => !Done(l)); var body = new StackPanel { Spacing = 18, Margin = new(0, 0, 14, 20) };
        var top = new Grid { ColumnDefinitions = new("*,Auto,Auto,Auto"), ColumnSpacing = 8 }; var words = new StackPanel { Spacing = 3 }; words.Children.Add(T("Learn", 18, true)); words.Children.Add(T("Security ideas you can try for yourself. Each lab takes a few minutes, and nothing here can harm your files.", 14, false, Dim)); top.Children.Add(words); void Put(Control c, int i) { Grid.SetColumn(c, i); top.Children.Add(c); }  Put(B("For teachers", Teachers), 2); Put(Larger(), 3);
        if (next != null)
        {
            var g = new Grid { ColumnDefinitions = new("Auto,*,Auto"), ColumnSpacing = 20 }; g.Children.Add(Thumb(next, 200)); var s = new StackPanel { Spacing = 5, VerticalAlignment = VerticalAlignment.Center }; s.Children.Add(T(on != null ? "Carry on where you left off" : n == 0 ? "Start here" : "Next up", 13, true, Amber)); s.Children.Add(T(next.Title, 21, true)); s.Children.Add(T(on != null ? $"You were on step {_done[on.Key]!.Last + 1} of {Steps.Length}: {Name(on, _done[on.Key]!.Last)}." : $"{next.Topic}. About {next.Minutes} minutes.", 14, false, Dim)); Grid.SetColumn(s, 1); g.Children.Add(s); var go = B(on != null ? "Continue" : "Start", () => { if (on != null) Open(on.Key, _done[on.Key]!.Last); else Open(next); }, true); Grid.SetColumn(go, 2); g.Children.Add(go);
            body.Children.Add(new Border { Background = Brush.Parse("#1D1B16"), BorderBrush = Brush.Parse("#5C4A24"), BorderThickness = new(1), CornerRadius = new(14), Padding = new(16), Child = g });
        }
        else body.Children.Add(LearnPanels.Section("You've finished every lab", T("Come back in a week and try the Check step again. Remembering later is what makes it stick.", 14.5, false, Dim)));
        if (_done.Any) body.Children.Add(Tally(n)); body.Children.Add(QuizCard()); body.Children.Add(Kinds()); foreach (var group in Lessons.Where(l => _kind == "" || l.Kind == _kind).GroupBy(l => l.Group)) { body.Children.Add(T(group.Key, 16, true)); var w = new WrapPanel { ItemSpacing = 12, LineSpacing = 12, Margin = new(0, -8, 0, 4) }; foreach (var l in group) w.Children.Add(CardFor(l)); body.Children.Add(w); }
        var page = new Grid { RowDefinitions = new("Auto,*"), RowSpacing = 14 }; page.Children.Add(top); Scroll = new ScrollViewer { Content = body }; Grid.SetRow(Scroll, 1); page.Children.Add(Scroll); _zoom.Child = page;
    }
    static Control Thumb(Lesson l, double width) { var e = new Explainer(l.Key, l.Watch) { IsHitTestVisible = false }; AutomationProperties.SetAccessibilityView(e, AccessibilityView.Raw); e.Show(0); double k = width / Explainer.W; return new Border { Width = width, Height = Explainer.Scene * k, ClipToBounds = true, CornerRadius = new(8), Child = new Viewbox { Width = width, Height = Explainer.H * k, VerticalAlignment = VerticalAlignment.Top, Child = e } }; }
    Control CardFor(Lesson l)
    {
        var so = _done[l.Key]; bool done = so?.Done == true; var s = new StackPanel { Spacing = 7 }; s.Children.Add(Thumb(l, 167)); s.Children.Add(Badge(l.Kind)); s.Children.Add(new TextBlock { Text = l.Title, FontSize = 14.5, FontWeight = FontWeight.SemiBold, TextWrapping = TextWrapping.Wrap, Height = 40 }); s.Children.Add(new TextBlock { Text = l.Topic, FontSize = 13, Foreground = Dim, TextWrapping = TextWrapping.Wrap, Height = 36 });
        var foot = new Grid { ColumnDefinitions = new("*,Auto") }; foot.Children.Add(T($"{l.Minutes} min", 12.5, false, Dim)); if (so != null) { var d = T(done ? "✓ Done" : $"{so.Count} of {Steps.Length} steps", 12.5, true, done ? Green : Amber); Grid.SetColumn(d, 1); foot.Children.Add(d); } s.Children.Add(foot);
        var bits = new Grid { ColumnDefinitions = new("*,*,*,*,*"), ColumnSpacing = 3 }; for (int i = 0; i < Steps.Length; i++) { var x = new Border { Height = 4, CornerRadius = new(2), Background = done || so?.Saw(i) == true ? done ? Green : Amber : Edge }; Grid.SetColumn(x, i); bits.Children.Add(x); } s.Children.Add(bits);
        var b = new Button { Width = 191, Padding = new(11), Content = s, HorizontalContentAlignment = HorizontalAlignment.Stretch }; b.Classes.Add("lab"); AutomationProperties.SetName(b, $"{l.Title}. {l.Topic}. {l.Kind}. {l.Minutes} minutes{(done ? ". Done" : so != null ? $". {so.Count} of {Steps.Length} steps seen" : "")}"); b.Click += (_, _) => Open(l); return b;
    }
    void Teachers()
    {
        var body = new StackPanel { Spacing = 12, MaxWidth = 760, HorizontalAlignment = HorizontalAlignment.Left, Margin = new(0, 0, 14, 30) }; Doc.Fill(body, _teachers); body.Children.Add(ReadMore(_teachers)); var page = new Grid { RowDefinitions = new("Auto,*"), RowSpacing = 14 }; page.Children.Add(new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, Children = { B("‹ All labs", Home), Larger() } }); Scroll = new ScrollViewer { Content = body }; Grid.SetRow(Scroll, 1); page.Children.Add(Scroll); _zoom.Child = page;
    }

    // ---- one lab ----
    public void Open(string key, int step) { if (Lessons.FirstOrDefault(l => l.Key == key) is { } l) { Open(l); GoTo(step); } }
    public void Open(Lesson l) { Leave(); _at = l; _step = 0; _panel = null; Lay(); }
    public void GoTo(int step) { _step = Math.Clamp(step, 0, Steps.Length - 1); Lay(); }
    void Lay()
    {
        var l = _at!; _done.See(l.Key, _step); if (Movie is { } old) { old.Detach(); old.Pause(); }  Movie = null; _go = _first = null; _told = null; var page = new Grid { RowDefinitions = new("Auto,Auto,*,Auto"), RowSpacing = 14 };
        var head = new Grid { ColumnDefinitions = new("Auto,*,Auto"), ColumnSpacing = 16 }; head.Children.Add(B("‹ All labs", Home)); var name = new StackPanel { Spacing = 1, Children = { T(l.Title, 20, true), new StackPanel { Orientation = Orientation.Horizontal, Spacing = 9, Children = { Badge(l.Kind), T($"{l.Topic}. About {l.Minutes} minutes.", 13, false, Dim) } } } }; Grid.SetColumn(name, 1); head.Children.Add(name); var big = Larger(); Grid.SetColumn(big, 2); head.Children.Add(big); page.Children.Add(head);
        // Where you are, and where you can go.
        var bar = new Grid { ColumnDefinitions = new(string.Join(",", Steps.Select(_ => "*"))), ColumnSpacing = 6 }; for (int i = 0; i < Steps.Length; i++) { int n = i; bool on = i == _step, past = !on && _done[l.Key]?.Saw(i) == true; var b = new Button { HorizontalAlignment = HorizontalAlignment.Stretch, Content = new StackPanel { Spacing = 6, Children = { new Border { Height = 5, CornerRadius = new(3), Background = on ? Amber : past ? Green : Edge }, new TextBlock { Text = $"{i + 1}. {Name(i)}", FontSize = 13, FontWeight = on ? FontWeight.SemiBold : FontWeight.Normal, Foreground = on ? Brushes.White : Dim } } } }; b.Classes.Add("step"); AutomationProperties.SetName(b, $"Step {i + 1}, {Name(i)}{(on ? ", you are here" : "")}"); b.Click += (_, _) => GoTo(n); Grid.SetColumn(b, i); bar.Children.Add(b); }
        Grid.SetRow(bar, 1); page.Children.Add(bar);
        var body = new StackPanel { Spacing = 16, MaxWidth = 760, Margin = new(0, 4, 14, 20) }; switch (_step) { case 0: Guess(l, body); break; case 1: Watch(l, body); break; case 2: TryIt(l, body); break; case 3: Check(l, body); break; default: Real(l, body); break; } Scroll = new ScrollViewer { Content = body }; Grid.SetRow(Scroll, 2); page.Children.Add(Scroll);
        var foot = new Grid { ColumnDefinitions = new("Auto,*,Auto") }; if (_step > 0) foot.Children.Add(B("Back", () => GoTo(_step - 1))); bool last = _step == Steps.Length - 1; var go = B(last ? "Finish" : "Next: " + Name(_step + 1), () => { if (!last) { GoTo(_step + 1); return; } _done.Finish(l.Key); Home(); }, true); Grid.SetColumn(go, 2); foot.Children.Add(go); var line = new Border { Child = foot }; line.Classes.Add("foot"); line.Margin = new(0); Grid.SetRow(line, 3); page.Children.Add(line); _zoom.Child = page; _go = go; _told?.Invoke(); Focus(_first ?? go);
    }
    string Name(int step) => Name(_at!, step); static string Name(Lesson l, int step) => step == 2 && l.Kind == Lesson.Talk ? "Talk" : Steps[step];
    static readonly Dictionary<string, (string Back, string Text, string About)> Looks = new() { [Lesson.UseApp] = ("#17332A", "#6FDDAA", "Done in simulation mode, with pretend sticks, vaults and arrays. A guide shows you where to click."), [Lesson.Here] = ("#1B2E47", "#9CC4FF", "A working example on the page. It doesn't use the rest of the app."), [Lesson.Talk] = ("#33293F", "#D3B4F5", "For discussion, alone or in a group. There is nothing to test.") };
    static Border Badge(string kind) => new() { Background = Brush.Parse(Looks[kind].Back), CornerRadius = new(6), Padding = new(8, 2), HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Center, Child = new TextBlock { Text = kind, FontSize = 12, FontWeight = FontWeight.SemiBold, Foreground = Brush.Parse(Looks[kind].Text) } };
    Control Kinds()
    {
        var row = new WrapPanel { ItemSpacing = 6, LineSpacing = 6 }; void Add(string kind, string label) { var b = new Button { Content = label }; b.Classes.Add("quiet"); if (_kind == kind) { b.BorderBrush = Amber; b.BorderThickness = new(2); } AutomationProperties.SetName(b, label + (_kind == kind ? ", showing" : "")); b.Click += (_, _) => { _kind = kind; Home(); }; row.Children.Add(b); }
        Add("", $"All labs ({Lessons.Count})"); foreach (var k in Looks.Keys) Add(k, $"{k} ({Lessons.Count(l => l.Kind == k)})"); return new StackPanel { Spacing = 7, Children = { row, T(_kind == "" ? "The coloured label on each lab says how you do it. Choose one to see only those." : Looks[_kind].About, 13.5, false, Dim) } };
    }
    void Guess(Lesson l, StackPanel body)
    {
        body.Children.Add(Doc.Line(l.Idea, 17, FontWeight.Normal)); var s = new StackPanel { Spacing = 9 }; s.Children.Add(T("Your guess", 13, true, Amber)); s.Children.Add(Doc.Line(l.Guess, 19, FontWeight.SemiBold)); var said = T("", 14, false, Dim); void Tell() => said.Text = _guess.ContainsKey(l.Key) ? "Noted. Watch and try it, then see how you did." : "No marks here. A wrong guess helps you remember the right answer."; Tell();
        for (int i = 0; i < l.Options.Count; i++) { int n = i; var r = new RadioButton { GroupName = "guess", IsChecked = _guess.TryGetValue(l.Key, out int g) && g == i, Content = T(l.Options[i], 15.5), HorizontalAlignment = HorizontalAlignment.Stretch }; r.Classes.Add("option"); r.IsCheckedChanged += (_, _) => { if (r.IsChecked == true) { _guess[l.Key] = n; Tell(); } }; s.Children.Add(r); } s.Children.Add(said); body.Children.Add(LearnPanels.Section("", s));
    }
    void Watch(Lesson l, StackPanel body)
    {
        // With sound, the first part has a line to hear before going on.
        var m = Movie = new Explainer(l.Key, l.Watch) { Voice = _done.Quiet ? null : new(l.Key) }; m.Show(0); bool begun = false; int n = m.Captions.Count; body.Children.Add(new Viewbox { Child = m, Stretch = Stretch.Uniform, MaxWidth = 760 });
        // One bar for each part. The current one fills up during auto play, so it's clear that more is coming.
        var bars = new Grid { ColumnDefinitions = new(string.Join(",", Enumerable.Repeat("*", n))), ColumnSpacing = 6 }; var fills = new List<ProgressBar>(); for (int i = 0; i < n; i++) { int at = i; var p = new ProgressBar { Maximum = 1, Height = 8, MinHeight = 8, MinWidth = 0, CornerRadius = new(4), Background = Edge, Foreground = Amber }; fills.Add(p); var b = new Button { HorizontalAlignment = HorizontalAlignment.Stretch, Content = p }; b.Classes.Add("step"); AutomationProperties.SetName(b, $"Part {i + 1} of {n}"); ToolTip.SetTip(b, $"Part {i + 1}"); b.Click += (_, _) => m.PlayPart(at); Grid.SetColumn(b, i); bars.Children.Add(b); }
        var where = T("", 14, true); where.VerticalAlignment = VerticalAlignment.Center; where.MinWidth = 84; Button back = B("Previous", () => m.PlayPart(m.Beat - 1)), next = B("Next", () => m.PlayPart(begun || m.Voice == null ? m.Beat + 1 : 0)), auto = B("Auto play", () => { if (m.Auto) m.Pause(); else m.Play(); }); foreach (var b in new[] { back, next, auto }) { b.MinWidth = 100; b.HorizontalContentAlignment = HorizontalAlignment.Center; }
        void Fill() { for (int i = 0; i < n; i++) fills[i].Value = m.Seen(i); }
        void Tell() { bool last = m.Beat == n - 1; where.Text = $"Part {m.Beat + 1} of {n}"; back.IsEnabled = m.Beat > 0; next.IsEnabled = !last; next.Classes.Set("main", !last); next.Classes.Set("quiet", last); begun |= m.Playing || m.Beat > 0; next.Content = begun || m.Voice == null ? "Next" : "Start"; auto.Content = m.Auto ? "Pause" : m.Finished ? "Play again" : "Auto play"; if (_go != null) { _go.Content = (last ? "Next: " : "Skip to: ") + Name(2); _go.Classes.Set("main", last); _go.Classes.Set("quiet", !last); } Fill(); }
        m.Changed += Tell; m.Moved += Fill; _told = Tell; var row = new WrapPanel { ItemSpacing = 10, LineSpacing = 8 }; Button sound = null!; var tip = T("", 13.5, false, Dim); void Label() { sound.Content = m.Voice == null ? "Turn sound on" : "Turn sound off"; tip.Text = m.Voice == null ? "Click Next to go at your own speed, or Auto play to sit back. The words are in the picture." : "Each part is read aloud by a computer-made voice. Go one part at a time, or click Auto play to sit back."; }
        sound = B("", () => { m.Voice = m.Voice == null ? new(l.Key) : null; _done.SetQuiet(m.Voice == null); Label(); Tell(); }); Label(); row.Children.AddRange([back, next, auto, sound, where]); body.Children.Add(new StackPanel { Spacing = 8, Children = { bars, row } }); body.Children.Add(tip); body.Children.Add(LearnPanels.Expand("Read the words instead", string.Join("\n", l.Watch.Select((w, i) => $"{i + 1}. {w}")))); _first = next;
    }
    Button? _go, _first; Action? _told;
    static Control Numbered(IEnumerable<string> list) { var s = new StackPanel { Spacing = 8 }; int n = 0; foreach (var t in list) { var g = new Grid { ColumnDefinitions = new("34,*") }; g.Children.Add(new Border { Width = 24, Height = 24, CornerRadius = new(12), Background = Brush.Parse("#3A2F18"), VerticalAlignment = VerticalAlignment.Top, HorizontalAlignment = HorizontalAlignment.Left, Child = new TextBlock { Text = $"{++n}", FontSize = 13, FontWeight = FontWeight.Bold, Foreground = Amber, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center } }); var l = Doc.Line(t, 15, FontWeight.Normal); Grid.SetColumn(l, 1); g.Children.Add(l); s.Children.Add(g); } return s; }
    void TryIt(Lesson l, StackPanel body)
    {
        body.Children.Add(Numbered(l.Steps.Select(s => s.Text)));
        if (l.Practical) { var go = B(_demo ? "Start, with a guide" : "Open in simulation mode", () => Practise?.Invoke(l), true); go.FontSize = 15.5; go.HorizontalAlignment = HorizontalAlignment.Left; body.Children.Add(LearnPanels.Section(_demo ? "Do this one in the app" : "Do this one with pretend sticks", T(_demo ? "A guide stays at the bottom of the window. It shows you where to click, and ticks off each step as you do it. The sticks are simulated, so nothing real can be lost." : "It opens in a second window, with a glowing edge, so your own sticks and files aren't touched. A guide starts straight away, and you come back here when you've finished.", 14.5, false, Dim), go)); }
        else { _panel ??= LearnPanels.For(l) ?? T("Talk it through."); (_panel.Parent as Panel)?.Children.Remove(_panel); body.Children.Add(_panel); } // kept, so going back finds it as it was left
    }
    void Check(Lesson l, StackPanel body)
    {
        var s = new StackPanel { Spacing = 9 }; if (_guess.TryGetValue(l.Key, out int g)) { bool ok = g == l.Right; s.Children.Add(T(ok ? "You guessed it" : "A useful surprise", 13, true, ok ? Green : Amber)); if (!ok) s.Children.Add(T("You guessed: " + l.Options[g], 14.5, false, Dim)); } else s.Children.Add(T("The answer", 13, true, Amber)); s.Children.Add(T(l.Guess, 14.5, false, Dim)); s.Children.Add(T(l.Options[l.Right], 20, true)); s.Children.Add(Doc.Line(l.See, 15.5, FontWeight.Normal)); body.Children.Add(LearnPanels.Section("What happened", s));
        body.Children.Add(T("Check yourself", 16, true)); body.Children.Add(T("Say your answer first, then look.", 14, false, Dim)); foreach (var q in l.Check) { var a = Doc.Line(q.Answer, 15.5, FontWeight.Normal); a.IsVisible = false; Button b = null!; b = B("Show the answer", () => { a.IsVisible = true; b.IsVisible = false; }); b.HorizontalAlignment = HorizontalAlignment.Left; body.Children.Add(LearnPanels.Section("", Doc.Line(q.Question, 16, FontWeight.SemiBold), a, b)); }
    }
    void Real(Lesson l, StackPanel body)
    {
        var app = new StackPanel { Spacing = 10, Children = { Doc.Line(l.InApp, 15, FontWeight.Normal) } }; if (Lessons.FirstOrDefault(x => x.Key == l.Related) is { } next) { var b = B($"Open the lab: {next.Title}", () => Open(next)); b.HorizontalAlignment = HorizontalAlignment.Left; app.Children.Add(b); } body.Children.Add(LearnPanels.Section("In this app", app));
        body.Children.Add(LearnPanels.Section("At full scale", Doc.Line(l.Scale, 15, FontWeight.Normal))); body.Children.Add(LearnPanels.Section("Where this model breaks", Doc.Line(l.Breaks, 15, FontWeight.Normal))); var d = new StackPanel { Spacing = 8 }; Doc.Fill(d, string.Join("\n", l.Discuss.Select(x => "- " + x))); body.Children.Add(LearnPanels.Section("Talk about it", d)); var more = ReadMore(l.InApp + l.Scale + string.Join(" ", l.Discuss) + l.Idea + l.See + string.Join(" ", l.Cards.Select(c => c.Question))); if (more.IsVisible) body.Children.Add(more);
    }
    Control ReadMore(string md)
    {
        var w = new StackPanel { Spacing = 4 }; var links = System.Text.RegularExpressions.Regex.Matches(md, @"(?<!!)\[([^\]]+)\]\(([^)\s]+)\)").Select(m => (Text: m.Groups[1].Value, Url: m.Groups[2].Value)).DistinctBy(x => x.Url).ToList(); foreach (var (t, u) in links) { var url = u.StartsWith("http") ? u : Web + u; var b = new Button { Content = new TextBlock { Text = $"{char.ToUpper(t[0])}{t[1..]} ({new Uri(url).Host.Replace("www.", "")})", TextWrapping = TextWrapping.Wrap, Foreground = Brush.Parse("#9CC4FF"), TextDecorations = TextDecorations.Underline }, Background = Brushes.Transparent, Padding = new(4, 5), Cursor = new(StandardCursorType.Hand) }; ToolTip.SetTip(b, url); b.Click += (_, _) => OpenWeb?.Invoke(url); w.Children.Add(b); } var s = LearnPanels.Section("Read more, in your browser", w); s.IsVisible = links.Count > 0; return s;
    }
}
