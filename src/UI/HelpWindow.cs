using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
namespace Sticky.UI;

/// <summary>Shows manual/manual.md, which is built into the app with its pictures. Works offline.</summary>
public sealed class HelpWindow : Window
{
    readonly Dictionary<string, Control> _sections = new(); readonly ScrollViewer _scroll; readonly ListBox _list; bool _jumping;

    public HelpWindow()
    {
        Title = "Sticky McStickface manual"; Width = 980; Height = 780; MinWidth = 640; MinHeight = 420; Background = Brush.Parse("#0F1216"); WindowStartupLocation = WindowStartupLocation.CenterOwner;
        var body = new StackPanel { Spacing = 12, Margin = new(34, 26, 34, 60), MaxWidth = 700, HorizontalAlignment = HorizontalAlignment.Left };
        Doc.Fill(body, Doc.Read("manual.md").Replace("Pictures show", $"For version {MainModel.AppVersion}. Pictures show"), (t, h) => _sections[t] = h);
        _scroll = new ScrollViewer { Content = body };
        _list = new ListBox { ItemsSource = _sections.Keys.ToList(), Background = Brushes.Transparent, Margin = new(12, 22, 0, 12) };
        _list.SelectionChanged += (_, _) => { if (!_jumping && _list.SelectedItem is string t) Jump(t); };
        _scroll.ScrollChanged += (_, _) => { if (_jumping) return; var t = _sections.LastOrDefault(s => s.Value.Bounds.Y <= _scroll.Offset.Y + 60).Key ?? _sections.Keys.First(); if (!t.Equals(_list.SelectedItem)) { _jumping = true; _list.SelectedItem = t; _jumping = false; } };
        var grid = new Grid { ColumnDefinitions = new("210,*") }; var side = new Border { Background = Brush.Parse("#14181E"), Child = _list }; Grid.SetColumn(_scroll, 1); grid.Children.Add(side); grid.Children.Add(_scroll); Content = grid;
        KeyDown += (_, e) => { if (e.Key == Key.Escape) Close(); };
    }
    public void GoTo(string section) => Dispatcher.UIThread.Post(() => { if (_sections.ContainsKey(section)) { _list.SelectedItem = section; Jump(section); } }, DispatcherPriority.Background);
    void Jump(string t) { _jumping = true; _scroll.Offset = new Vector(0, Math.Max(0, _sections[t].Bounds.Y - 8)); Dispatcher.UIThread.Post(() => _jumping = false, DispatcherPriority.Background); }
}
