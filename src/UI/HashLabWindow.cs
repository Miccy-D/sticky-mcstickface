using System.Security.Cryptography;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Sticky.Core;
namespace Sticky.UI;

/// <summary>Try hashing by hand: what one changed letter does, and what a collision is.</summary>
public sealed class HashLabWindow : Window
{
    static readonly IBrush Amber = Brush.Parse("#F2B84B"), Dim = Brush.Parse("#9BA5B3"), Cell = Brush.Parse("#29303A"), Red = Brush.Parse("#FF9C9C");
    static readonly FontFamily Mono = new("Consolas,DejaVu Sans Mono,monospace");
    readonly TextBox _a = new() { Text = "Pay Ann £100", MaxLength = 200 }, _b = new() { Text = "Pay Ann £900", MaxLength = 200 };
    readonly SelectableTextBlock _ha = Code(), _hb = Code(), _found = Code(); readonly TextBlock _score = new() { FontWeight = FontWeight.SemiBold, Foreground = Amber, TextWrapping = TextWrapping.Wrap }, _about = Say("");
    readonly Border[] _cells = Enumerable.Range(0, 256).Select(_ => new Border { Width = 9, Height = 9, Margin = new(1), CornerRadius = new(2) }).ToArray();
    readonly ComboBox _bits = new() { ItemsSource = new[] { 16, 24, 32, 40 }.Select(b => $"First {b} bits ({b / 4} characters)").ToList(), SelectedIndex = 1, MinWidth = 230 }; readonly Button _go = new() { Content = "Find a collision" }; readonly CancellationTokenSource _stop = new();
    static SelectableTextBlock Code() => new() { FontFamily = Mono, FontSize = 12.5, TextWrapping = TextWrapping.Wrap };
    static TextBlock Say(string t) => new() { Text = t, Foreground = Dim, FontSize = 13, TextWrapping = TextWrapping.Wrap };
    static Border Section(string head, params Control[] inside) { var s = new StackPanel { Spacing = 8 }; s.Children.Add(new TextBlock { Text = head, FontSize = 16, FontWeight = FontWeight.SemiBold }); s.Children.AddRange(inside); return new Border { Background = Brush.Parse("#181D24"), BorderBrush = Brush.Parse("#29303A"), BorderThickness = new(1), CornerRadius = new(12), Padding = new(18, 14), Child = s }; }

    public HashLabWindow()
    {
        Title = "Hash lab"; Width = 780; Height = 780; MinWidth = 640; MinHeight = 420; Background = Brush.Parse("#0F1216"); WindowStartupLocation = WindowStartupLocation.CenterOwner; _go.Classes.Add("main");
        Avalonia.Automation.AutomationProperties.SetName(_a, "First text"); Avalonia.Automation.AutomationProperties.SetName(_b, "Second text"); Avalonia.Automation.AutomationProperties.SetName(_bits, "How much of the hash to compare");
        var grid = new WrapPanel { Width = 64 * 11, HorizontalAlignment = HorizontalAlignment.Left }; grid.Children.AddRange(_cells);
        var row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 }; row.Children.Add(_bits); row.Children.Add(_go);
        var (ma, mb) = HashLab.Md5Pair();
        var body = new StackPanel { Spacing = 14, Margin = new(22, 18, 22, 26) };
        body.Children.Add(Say("A hash turns any amount of data into a short, fixed fingerprint. Records in this app use one called SHA-256. Guess what will happen before you try each of these."));
        body.Children.Add(Section("1. Change one letter", _a, _ha, _b, _hb, _score, grid, Say("Each square is one of the 256 bits. Amber ones changed. Make the two texts the same, then change a single letter. This is called the avalanche effect.")));
        body.Children.Add(Section("2. Find a collision", Say("A collision is two different texts with the same hash. Nobody has found one for the whole of SHA-256, so compare only the start of it. How many tries will it take?"), row, _about, _found));
        body.Children.Add(Section("3. A hash that broke", Say("These two blocks of data are different (the changes are in red), yet their MD5 hashes are the same. That's why MD5 can't be trusted to spot tampering. Their SHA-256 hashes still differ."), Bytes(ma, mb), Bytes(mb, ma), new SelectableTextBlock { FontFamily = Mono, FontSize = 12.5, TextWrapping = TextWrapping.Wrap, Text = $"MD5 of both    {Hex(MD5.HashData(ma))}\n               {Hex(MD5.HashData(mb))}\nSHA-256 starts {Hex(SHA256.HashData(ma))[..32]}\n               {Hex(SHA256.HashData(mb))[..32]}" }));
        Content = new ScrollViewer { Content = body };
        _a.TextChanged += (_, _) => Compare(); _b.TextChanged += (_, _) => Compare(); _go.Click += async (_, _) => await Find(); _bits.SelectionChanged += (_, _) => Expect(); KeyDown += (_, e) => { if (e.Key == Key.Escape) Close(); }; Closed += (_, _) => _stop.Cancel(); Compare(); Expect();
    }
    static string Hex(byte[] b) => Convert.ToHexStringLower(b);
    int Bits => new[] { 16, 24, 32, 40 }[Math.Max(0, _bits.SelectedIndex)];
    static SelectableTextBlock Bytes(byte[] a, byte[] other) { var t = Code(); t.FontSize = 11.5; for (int i = 0; i < a.Length; i++) t.Inlines!.Add(new Run(a[i].ToString("x2") + (i % 32 == 31 && i < a.Length - 1 ? "\n" : "")) { Foreground = a[i] == other[i] ? Dim : Red, FontWeight = a[i] == other[i] ? FontWeight.Normal : FontWeight.Bold }); return t; }
    void Compare()
    {
        var (a, b) = (HashLab.Sha256(_a.Text ?? ""), HashLab.Sha256(_b.Text ?? "")); _ha.Text = Hex(a); _hb.Text = Hex(b); int n = HashLab.Differ(a, b);
        _score.Text = n == 0 ? "The same text always gives the same hash." : $"{n} of 256 bits changed ({100.0 * n / 256:0}%).";
        for (int i = 0; i < 256; i++) _cells[i].Background = ((a[i / 8] ^ b[i / 8]) >> (7 - i % 8) & 1) == 1 ? Amber : Cell;
    }
    void Expect() { _found.Text = ""; _about.Text = $"There are {Math.Pow(2, Bits):N0} possible values. Write down your guess, then find out."; }
    internal async Task Find()
    {
        int bits = Bits; _go.IsEnabled = _bits.IsEnabled = false; _found.Text = "Looking…"; var clock = System.Diagnostics.Stopwatch.StartNew();
        try
        {
            var start = $"Note {Random.Shared.Next(1000, 9999)}-"; var c = await Task.Run(() => HashLab.Find(bits, start, _stop.Token)); int n = bits / 4; _found.Text = ""; void Put(string t, IBrush? f = null) { var r = new Run(t); if (f != null) r.Foreground = f; _found.Inlines!.Add(r); }
            _found.Inlines!.Clear(); Put($"{c.A}\n"); Put(c.HashA[..n], Amber); Put(c.HashA[n..] + $"\n{c.B}\n"); Put(c.HashB[..n], Amber); Put(c.HashB[n..] + $"\n\n{c.Tries:N0} tries in {clock.Elapsed.TotalSeconds:0.0} seconds. The average for {bits} bits is about {HashLab.Expected(bits):N0}, because any two may match. Every 8 more bits takes about 16 times as many. For all 256 bits that is about 2 to the power of 128, far beyond any computer.");
        }
        catch (OperationCanceledException) { }
        finally { _go.IsEnabled = _bits.IsEnabled = true; }
    }
}
