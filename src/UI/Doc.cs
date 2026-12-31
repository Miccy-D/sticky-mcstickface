using System.Text.RegularExpressions;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
namespace Sticky.UI;

/// <summary>Shows the parts of Markdown that the manual and the lessons use. The files and pictures are built into the app.</summary>
public static class Doc
{
    public static readonly FontFamily Mono = new("Consolas,DejaVu Sans Mono,monospace");
    static readonly IBrush Ink = Brush.Parse("#D9DEE5"), Amber = Brush.Parse("#F2B84B"), Edge = Brush.Parse("#29303A"), Panel = Brush.Parse("#181D24");
    public static Stream Resource(string n) => typeof(Doc).Assembly.GetManifestResourceStream("manual/" + n) ?? throw new FileNotFoundException(n);
    public static string Read(string n) { using var r = new StreamReader(Resource(n)); return r.ReadToEnd().Replace("\r", ""); }

    /// <summary>Adds the text to a panel. Calls section for each ## heading.</summary>
    public static void Fill(StackPanel to, string md, Action<string, Control>? section = null)
    {
        // GitHub shows the same files. Parts marked for GitHub, such as its contents list, are left out here.
        md = Regex.Replace(Regex.Replace(md.Replace("\r", ""), @"<!-- github -->.*?<!-- /github -->", "", RegexOptions.Singleline), "<!--.*?-->", ""); Grid? table = null;
        foreach (var raw in md.Split('\n'))
        {
            var l = raw.TrimEnd(); if (!l.StartsWith('|')) table = null; if (l == "") continue;
            if (l.StartsWith("# ")) to.Children.Add(Line(l[2..], 27, FontWeight.Bold));
            else if (l.StartsWith("## ")) { var h = Line(l[3..], 21, FontWeight.Bold); h.Margin = new(0, 26, 0, 0); section?.Invoke(l[3..], h); to.Children.Add(h); }
            else if (l.StartsWith("#### ")) { var h = Line(l[5..], 14.5, FontWeight.SemiBold); h.Margin = new(0, 4, 0, 0); to.Children.Add(h); }
            else if (l.StartsWith("### ")) { var h = Line(l[4..], 16, FontWeight.SemiBold); h.Margin = new(0, 8, 0, 0); to.Children.Add(h); }
            else if (l.StartsWith("> ")) to.Children.Add(new Border { BorderBrush = Amber, BorderThickness = new(3, 0, 0, 0), Padding = new(14, 2), Child = Line(l[2..], 14.5, FontWeight.Normal) });
            else if (l.StartsWith('|')) Row(to, l, ref table);
            else if (Regex.Match(l, @"^!\[(.*)\]\((.+)\)$") is { Success: true } m)
            {
                using var s = Resource(Path.GetFileName(m.Groups[2].Value)); var pic = new Image { Source = new Bitmap(s), Stretch = Stretch.Uniform, StretchDirection = StretchDirection.DownOnly, HorizontalAlignment = HorizontalAlignment.Left };
                Avalonia.Automation.AutomationProperties.SetName(pic, m.Groups[1].Value);
                to.Children.Add(new Border { BorderBrush = Edge, BorderThickness = new(1), CornerRadius = new(8), ClipToBounds = true, Child = pic, HorizontalAlignment = HorizontalAlignment.Left }); to.Children.Add(new TextBlock { Text = m.Groups[1].Value, Foreground = Brush.Parse("#9BA5B3"), FontSize = 12.5, TextWrapping = TextWrapping.Wrap, Margin = new(0, -6, 0, 6) });
            }
            else if (Regex.Match(l, @"^(-|\d+\.) (.*)$") is { Success: true } b)
            {
                var g = new Grid { ColumnDefinitions = new("26,*"), Margin = new(4, -4, 0, 0) }; g.Children.Add(new TextBlock { Text = b.Groups[1].Value == "-" ? "•" : b.Groups[1].Value, Foreground = Amber, FontSize = 14.5 });
                var t = Line(b.Groups[2].Value, 14.5, FontWeight.Normal); Grid.SetColumn(t, 1); g.Children.Add(t); to.Children.Add(g);
            }
            else if (l.StartsWith("    ")) to.Children.Add(new Border { Background = Panel, CornerRadius = new(8), Padding = new(12, 9), Child = new SelectableTextBlock { Text = l.Trim(), FontFamily = Mono, FontSize = 13.5, Foreground = Ink, TextWrapping = TextWrapping.Wrap } });
            else to.Children.Add(Line(l, 14.5, FontWeight.Normal));
        }
    }
    static void Row(StackPanel to, string l, ref Grid? table)
    {
        var cells = l.Trim('|').Split('|').Select(c => c.Trim()).ToArray(); if (cells.All(c => c.Trim('-', ':') == "")) return; bool head = table == null;
        if (table == null) { table = new Grid { ColumnDefinitions = new(string.Join(",", cells.Select(_ => "*"))) }; to.Children.Add(new Border { BorderBrush = Edge, BorderThickness = new(1), CornerRadius = new(8), ClipToBounds = true, Child = table }); }
        int r = table.RowDefinitions.Count; table.RowDefinitions.Add(new(GridLength.Auto));
        for (int i = 0; i < cells.Length && i < table.ColumnDefinitions.Count; i++) { var c = new Border { Background = head ? Edge : r % 2 == 0 ? Panel : null, Padding = new(12, 8), Child = Line(cells[i], 13.5, head ? FontWeight.SemiBold : FontWeight.Normal) }; Grid.SetRow(c, r); Grid.SetColumn(c, i); table.Children.Add(c); }
    }
    /// <summary>Web links in the text, in order, without repeats.</summary>
    public static List<(string Text, string Url)> Links(string md) => Regex.Matches(md, @"(?<!!)\[([^\]]+)\]\((https?://[^)\s]+)\)").Select(m => (m.Groups[1].Value, m.Groups[2].Value)).DistinctBy(x => x.Item2).ToList();
    public static SelectableTextBlock Line(string s, double size, FontWeight w)
    {
        s = Regex.Replace(s, @"(?<!!)\[([^\]]+)\]\([^)]+\)", "$1"); // links are listed separately
        var t = new SelectableTextBlock { FontSize = size, FontWeight = w, TextWrapping = TextWrapping.Wrap, Foreground = Ink, LineHeight = Math.Round(size * 1.5) };
        foreach (var part in Regex.Split(s, @"(\*\*.+?\*\*|`.+?`)")) if (part != "")
            t.Inlines!.Add(part.StartsWith("**") ? new Run(part[2..^2]) { FontWeight = FontWeight.SemiBold, Foreground = Brushes.White } : part.StartsWith('`') ? new Run(part[1..^1]) { FontFamily = Mono } : new Run(part));
        return t;
    }
}
