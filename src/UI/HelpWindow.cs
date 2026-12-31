using System.Text.RegularExpressions;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
namespace Sticky.UI;

/// <summary>Shows manual/manual.md, which is built into the app with its pictures. Works offline.</summary>
public sealed class HelpWindow : Window
{
    readonly Dictionary<string, Control> _sections = new(); readonly ScrollViewer _scroll; readonly ListBox _list; bool _jumping;
    static Stream Resource(string n) => typeof(HelpWindow).Assembly.GetManifestResourceStream("manual/" + n) ?? throw new FileNotFoundException(n);
    static readonly IBrush Text = Brush.Parse("#D9DEE5"), Dim = Brush.Parse("#9BA5B3");

    public HelpWindow()
    {
        Title = "Sticky McStickface manual"; Width = 980; Height = 780; MinWidth = 640; MinHeight = 420; Background = Brush.Parse("#0F1216"); WindowStartupLocation = WindowStartupLocation.CenterOwner;
        var body = new StackPanel { Spacing = 12, Margin = new(34, 26, 34, 60), MaxWidth = 700, HorizontalAlignment = HorizontalAlignment.Left };
        using var r = new StreamReader(Resource("manual.md")); Fill(body, r.ReadToEnd());
        _scroll = new ScrollViewer { Content = body };
        _list = new ListBox { ItemsSource = _sections.Keys.ToList(), Background = Brushes.Transparent, Margin = new(12, 22, 0, 12) };
        _list.SelectionChanged += (_, _) => { if (!_jumping && _list.SelectedItem is string t) Jump(t); };
        _scroll.ScrollChanged += (_, _) => { if (_jumping) return; var t = _sections.LastOrDefault(s => s.Value.Bounds.Y <= _scroll.Offset.Y + 60).Key ?? _sections.Keys.First(); if (!t.Equals(_list.SelectedItem)) { _jumping = true; _list.SelectedItem = t; _jumping = false; } };
        var grid = new Grid { ColumnDefinitions = new("210,*") }; var side = new Border { Background = Brush.Parse("#14181E"), Child = _list }; Grid.SetColumn(_scroll, 1); grid.Children.Add(side); grid.Children.Add(_scroll); Content = grid;
        KeyDown += (_, e) => { if (e.Key == Key.Escape) Close(); };
    }
    public void GoTo(string section) => Dispatcher.UIThread.Post(() => { if (_sections.ContainsKey(section)) { _list.SelectedItem = section; Jump(section); } }, DispatcherPriority.Background);
    void Jump(string t) { _jumping = true; _scroll.Offset = new Vector(0, Math.Max(0, _sections[t].Bounds.Y - 8)); Dispatcher.UIThread.Post(() => _jumping = false, DispatcherPriority.Background); }

    void Fill(StackPanel to, string md)
    {
        // GitHub shows the same file. Its contents list and links back to it are for there: this window has its own list.
        md = Regex.Replace(md.Replace("\r", ""), @"<!-- github -->.*?<!-- /github -->", "", RegexOptions.Singleline); bool first = true;
        foreach (var raw in md.Split('\n'))
        {
            var l = raw.TrimEnd(); if (l == "") continue;
            if (l.StartsWith("Pictures show") && first) { l = $"For version {MainModel.AppVersion}. " + l; first = false; }
            if (l.StartsWith("# ")) to.Children.Add(Line(l[2..], 27, FontWeight.Bold));
            else if (l.StartsWith("## ")) { var h = Line(l[3..], 21, FontWeight.Bold); h.Margin = new(0, 26, 0, 0); _sections[l[3..]] = h; to.Children.Add(h); }
            else if (l.StartsWith("#### ")) { var h = Line(l[5..], 14.5, FontWeight.SemiBold); h.Margin = new(0, 4, 0, 0); to.Children.Add(h); }
            else if (l.StartsWith("### ")) { var h = Line(l[4..], 16, FontWeight.SemiBold); h.Margin = new(0, 8, 0, 0); to.Children.Add(h); }
            else if (Regex.Match(l, @"^!\[(.*)\]\((.+)\)$") is { Success: true } m)
            {
                using var s = Resource(m.Groups[2].Value); var pic = new Image { Source = new Bitmap(s), Stretch = Stretch.Uniform, StretchDirection = StretchDirection.DownOnly, HorizontalAlignment = HorizontalAlignment.Left };
                Avalonia.Automation.AutomationProperties.SetName(pic, m.Groups[1].Value);
                to.Children.Add(new Border { BorderBrush = Brush.Parse("#29303A"), BorderThickness = new(1), CornerRadius = new(8), ClipToBounds = true, Child = pic, HorizontalAlignment = HorizontalAlignment.Left }); to.Children.Add(new TextBlock { Text = m.Groups[1].Value, Foreground = Dim, FontSize = 12.5, TextWrapping = TextWrapping.Wrap, Margin = new(0, -6, 0, 4) });
            }
            else if (Regex.Match(l, @"^(-|\d+\.) (.*)$") is { Success: true } b)
            {
                var g = new Grid { ColumnDefinitions = new("26,*"), Margin = new(4, -4, 0, 0) }; g.Children.Add(new TextBlock { Text = b.Groups[1].Value == "-" ? "•" : b.Groups[1].Value, Foreground = Brush.Parse("#F2B84B"), FontSize = 14.5 });
                var t = Line(b.Groups[2].Value, 14.5, FontWeight.Normal); Grid.SetColumn(t, 1); g.Children.Add(t); to.Children.Add(g);
            }
            else if (l.StartsWith("    ")) to.Children.Add(new Border { Background = Brush.Parse("#181D24"), CornerRadius = new(8), Padding = new(12, 9), Child = new SelectableTextBlock { Text = l.Trim(), FontFamily = Mono, FontSize = 13.5, Foreground = Text, TextWrapping = TextWrapping.Wrap } });
            else to.Children.Add(Line(l, 14.5, FontWeight.Normal));
        }
    }
    static readonly FontFamily Mono = new("Consolas,DejaVu Sans Mono,monospace");
    static SelectableTextBlock Line(string s, double size, FontWeight w)
    {
        var t = new SelectableTextBlock { FontSize = size, FontWeight = w, TextWrapping = TextWrapping.Wrap, Foreground = Text, LineHeight = Math.Round(size * 1.5) };
        foreach (var part in Regex.Split(s, @"(\*\*.+?\*\*|`.+?`)")) if (part != "")
            t.Inlines!.Add(part.StartsWith("**") ? new Run(part[2..^2]) { FontWeight = FontWeight.SemiBold, Foreground = Brushes.White } : part.StartsWith('`') ? new Run(part[1..^1]) { FontFamily = Mono } : new Run(part));
        return t;
    }
}
