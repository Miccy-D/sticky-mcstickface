using System.Diagnostics;
using System.Globalization;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
namespace Sticky.UI;

/// <summary>
/// A short, captioned animation, drawn by the app so it is sharp at any size and works offline. Each caption is one beat.
/// A scene asks how far each beat has got (0 before it, 1 after it) and draws itself, so any moment can be shown.
/// </summary>
public sealed class Explainer : Control
{
    public const double W = 680, H = 300, Scene = 238; const double Move = 1.5;
    readonly Action<Stage> _scene; readonly DispatcherTimer _tick = new() { Interval = TimeSpan.FromMilliseconds(33) }; readonly Stopwatch _clock = new(); double _from; public readonly IReadOnlyList<string> Captions; readonly double[] _starts;
    public double Length { get; private set; } public double Now { get; private set; } public bool Playing => _tick.IsEnabled; public event Action? Changed, Moved; double _until;
    public Explainer(string key, IReadOnlyList<string> captions)
    {
        _scene = Scenes.All[key]; Captions = captions; Width = W; Height = H; _starts = new double[captions.Count];
        Time(); Now = Length;
        AutomationProperties.SetName(this, "Animation. " + string.Join(" ", captions)); _tick.Tick += (_, _) => { if (this.IsAttachedToVisualTree() && !IsEffectivelyVisible) Pause(); else Go(_from + _clock.Elapsed.TotalSeconds); }; // another tab was opened
        DetachedFromVisualTree += (_, _) => Pause();
    }
    // Long enough to watch it move, then read the caption without rushing.
    static double Seconds(string c) => Math.Max(3.6, 1.6 + c.Split(' ').Length * 0.34);
    void Time() { double at = 0; for (int i = 0; i < _starts.Length; i++) { _starts[i] = at; at += Math.Max(Seconds(Captions[i]), Spoken(i)); } Length = at; }
    /// <summary>How long a part needs so that its line can be read out, or 0 without a voice.</summary>
    double Spoken(int i) => _voice == null ? 0 : Narrator.Lead + _voice.Lengths[i] + Narrator.Tail;
    Narrator? _voice;
    /// <summary>Reads the captions aloud while it plays, or stops doing so. A part that is playing starts again, so its line is heard in full.</summary>
    public Narrator? Voice { get => _voice; set { if (value == _voice) return; bool auto = Auto, on = Playing; int beat = Beat; _tick.Stop(); _voice?.Stop(); _voice = value; Time(); if (on && auto) Run(_starts[beat], Length); else if (on) PlayPart(beat); else { Go(_starts[beat] + Move); Changed?.Invoke(); } } }
    public int Beat { get { int b = 0; for (int i = 0; i < _starts.Length; i++) if (Now >= _starts[i]) b = i; return b; } }
    /// <summary>Stops telling anyone, once its page has gone.</summary>
    public void Detach() { Changed = null; Moved = null; }
    public bool Finished => Beat == Captions.Count - 1 && Now >= _starts[^1] + Move - 0.01;
    /// <summary>Carries on by itself to the end, or from the start if it has finished.</summary>
    public void Play()
    {
        if (_voice == null) { Run(Finished ? 0 : Now, Length); return; }
        int b = Beat; if (Now >= _starts[b] + Spoken(b) - 0.05) b++; Run(b < _starts.Length ? _starts[b] : 0, Length); // starts at the beginning of a line, never in the middle
    }
    /// <summary>Plays one part, then waits.</summary>
    public void PlayPart(int beat) { beat = Math.Clamp(beat, 0, _starts.Length - 1); Run(_starts[beat], _starts[beat] + Math.Max(Move, Spoken(beat) - 0.02)); }
    void Run(double from, double until) { (_from, _until) = (from, until); _clock.Restart(); _tick.Start(); _voice?.Play(_starts, from, until); Go(from); Changed?.Invoke(); }
    /// <summary>True while it moves from part to part by itself.</summary>
    public bool Auto => Playing && _until >= Length;
    /// <summary>How much of a part has been shown, from 0 to 1.</summary>
    public double Seen(int i) => i < Beat ? 1 : i > Beat ? 0 : Auto ? Math.Clamp((Now - _starts[i]) / ((i + 1 < _starts.Length ? _starts[i + 1] : Length) - _starts[i]), 0, 1) : 1;
    public void Pause() { if (!_tick.IsEnabled) return; _tick.Stop(); _voice?.Stop(); Changed?.Invoke(); }
    /// <summary>Shows one beat, finished, without playing.</summary>
    public void Show(int beat) { Pause(); Go(_starts[Math.Clamp(beat, 0, _starts.Length - 1)] + Move); }
    public void Go(double t) { int was = Beat; Now = Math.Clamp(t, 0, _tick.IsEnabled ? _until : Length); bool end = _tick.IsEnabled && Now >= _until; if (end) _tick.Stop(); if (end || was != Beat) Changed?.Invoke(); Moved?.Invoke(); InvalidateVisual(); }
    double Done(int beat) { if (beat == 0) return 1; if (beat >= _starts.Length) return 0; double x = Math.Clamp((Now - _starts[beat]) / Move, 0, 1); return x * x * (3 - 2 * x); }
    public override void Render(DrawingContext c)
    {
        c.DrawRectangle(Brush.Parse("#10151B"), null, new Rect(0, 0, W, H), 12, 12); var s = new Stage(c, Done); _scene(s);
        c.DrawRectangle(Brush.Parse("#1B2129"), null, new RoundedRect(new Rect(0, Scene, W, H - Scene), 0, 0, 12, 12));
        s.Text(W / 2, Scene + (H - Scene) / 2, Captions[Beat], 16.5, Stage.White, max: W - 60, bold: true);
    }
}

/// <summary>What scenes draw with. Every shape is placed by its centre.</summary>
public sealed class Stage(DrawingContext c, Func<int, double> done)
{
    public static readonly Color White = Color.Parse("#EEF1F5"), Grey = Color.Parse("#8D98A7"), Amber = Color.Parse("#F2B84B"), Green = Color.Parse("#4CCB8F"), Red = Color.Parse("#FF7F7F"), Blue = Color.Parse("#7DB5FF"), Dark = Color.Parse("#232B35"), Edge = Color.Parse("#465160");
    static readonly FontFamily Sans = new("fonts:Inter#Inter, $Default");
    static IBrush B(Color x) => new SolidColorBrush(x); static Pen P(Color x, double w = 2) => new(new SolidColorBrush(x), w, lineCap: PenLineCap.Round, lineJoin: PenLineJoin.Round);
    /// <summary>How far a beat has got. The first beat is number 0 and is always complete.</summary>
    public double At(int beat) => done(beat);
    public static double Mix(double a, double b, double p) => a + (b - a) * p;
    public static Color Mix(Color a, Color b, double p) => Color.FromRgb((byte)Mix(a.R, b.R, p), (byte)Mix(a.G, b.G, p), (byte)Mix(a.B, b.B, p));
    public void Fade(double a, Action draw) { if (a <= 0.01) return; using (c.PushOpacity(Math.Min(1, a))) draw(); }
    public void Text(double x, double y, string s, double size, Color k, double max = 400, bool bold = false, bool mono = false)
    {
        var f = new FormattedText(s, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, new Typeface(mono ? Doc.Mono : Sans, weight: bold ? FontWeight.SemiBold : FontWeight.Normal), size, B(k)) { MaxTextWidth = max, TextAlignment = TextAlignment.Center }; c.DrawText(f, new Point(x - max / 2, y - f.Height / 2));
    }
    public void Stick(double x, double y, string label = "", Color? k = null, double turn = 0)
    {
        var e = k ?? Amber; using (c.PushTransform(Matrix.CreateRotation(turn) * Matrix.CreateTranslation(x, y)))
        { c.DrawRectangle(B(Dark), P(e), new Rect(-15, -24, 30, 46), 6, 6); c.DrawRectangle(null, P(e), new Rect(-9, -38, 18, 14), 2, 2); c.DrawRectangle(B(e), null, new Rect(-5, -33, 3, 4)); c.DrawRectangle(B(e), null, new Rect(2, -33, 3, 4)); c.DrawRectangle(B(e), null, new Rect(-7, -10, 14, 4), 2, 2); }
        if (label != "") Text(x, y + 37, label, 12.5, Grey);
    }
    public void Person(double x, double y, string name, Color k) { c.DrawEllipse(B(k), null, new Point(x, y - 17), 12, 12); var g = new StreamGeometry(); using (var o = g.Open()) { o.BeginFigure(new(x - 23, y + 24), true); o.CubicBezierTo(new(x - 23, y - 8), new(x + 23, y - 8), new(x + 23, y + 24)); o.EndFigure(true); } c.DrawGeometry(B(k), null, g); Text(x, y + 38, name, 13.5, White, bold: true); }
    public void Page(double x, double y, Color k, int mark = -1, double red = 1, string label = "") { c.DrawRectangle(B(Dark), P(k), new Rect(x - 25, y - 33, 50, 66), 5, 5); for (int i = 0; i < 4; i++) c.DrawRectangle(B(i == mark ? Mix(k, Red, red) : k), null, new Rect(x - 16, y - 21 + i * 13, i == 3 ? 18 : 32, 4), 2, 2); if (label != "") Text(x, y + 46, label, 12.5, Grey); }
    public void Key(double x, double y, Color k, string label = "") { c.DrawEllipse(null, P(k, 4), new Point(x - 12, y), 8, 8); c.DrawLine(P(k, 4), new(x - 4, y), new(x + 20, y)); c.DrawLine(P(k, 4), new(x + 19, y), new(x + 19, y + 7)); c.DrawLine(P(k, 4), new(x + 11, y), new(x + 11, y + 6)); if (label != "") Text(x + 2, y + 23, label, 12.5, k); }
    public void Lock(double x, double y, Color k, double open = 0) { using (c.PushTransform(Matrix.CreateTranslation(0, -7 * open))) { var g = new StreamGeometry(); using (var o = g.Open()) { o.BeginFigure(new(x - 10, y - 4 + 7 * open * 0.6), false); o.LineTo(new(x - 10, y - 14)); o.CubicBezierTo(new(x - 10, y - 27), new(x + 10, y - 27), new(x + 10, y - 14)); if (open < 0.5) o.LineTo(new(x + 10, y - 4)); o.EndFigure(false); } c.DrawGeometry(null, P(k, 4), g); } c.DrawRectangle(B(k), null, new Rect(x - 17, y - 5, 34, 26), 5, 5); c.DrawEllipse(B(Dark), null, new Point(x, y + 7), 3.5, 3.5); }
    public void Box(double x, double y, double w, double h, string s, Color k, double size = 13.5, bool mono = false, bool fill = false) { c.DrawRectangle(B(fill ? k : Dark), P(k), new Rect(x - w / 2, y - h / 2, w, h), 8, 8); Text(x, y, s, size, fill ? Color.Parse("#14181E") : White, w - 8, true, mono); }
    public void Line(double x1, double y1, double x2, double y2, Color k, double w = 2) => c.DrawLine(P(k, w), new(x1, y1), new(x2, y2));
    public void Arrow(double x1, double y1, double x2, double y2, double p, Color k) { if (p <= 0.02) return; double x = Mix(x1, x2, p), y = Mix(y1, y2, p), a = Math.Atan2(y2 - y1, x2 - x1); var q = P(k, 2.5); c.DrawLine(q, new(x1, y1), new(x, y)); foreach (var d in new[] { 2.6, -2.6 }) c.DrawLine(q, new(x, y), new(x + 9 * Math.Cos(a + d), y + 9 * Math.Sin(a + d))); }
    public void Cross(double x, double y, double p, double r = 13) => Fade(p, () => { c.DrawEllipse(B(Color.Parse("#10151B")), P(Red, 2.5), new Point(x, y), r + 3, r + 3); double d = r * 0.5; Line(x - d, y - d, x + d, y + d, Red, 3.5); Line(x + d, y - d, x - d, y + d, Red, 3.5); });
    public void Tick(double x, double y, double p, double r = 13) => Fade(p, () => { c.DrawEllipse(B(Color.Parse("#10151B")), P(Green, 2.5), new Point(x, y), r + 3, r + 3); Line(x - r * 0.5, y, x - r * 0.1, y + r * 0.45, Green, 3.5); Line(x - r * 0.1, y + r * 0.45, x + r * 0.55, y - r * 0.4, Green, 3.5); });
    public void Pc(double x, double y, Color k, string on = "") { c.DrawRectangle(B(Dark), P(k), new Rect(x - 46, y - 34, 92, 58), 6, 6); Line(x - 58, y + 31, x + 58, y + 31, k, 5); if (on != "") Text(x, y - 5, on, 13.5, White, 84, true); }
    public void Phone(double x, double y, Color k, string on) { c.DrawRectangle(B(Dark), P(k), new Rect(x - 30, y - 46, 60, 92), 9, 9); Text(x, y, on, 15, White, 56, true); Line(x - 7, y + 38, x + 7, y + 38, k); }
    public void Fire(double x, double y, double p) => Fade(p, () => { foreach (var (r, k) in new[] { (1.0, Red), (0.6, Amber) }) { var g = new StreamGeometry(); using (var o = g.Open()) { o.BeginFigure(new(x, y - 44 * r + 14), true); o.CubicBezierTo(new(x + 12 * r, y - 22 * r + 14), new(x + 30 * r, y - 12 * r + 14), new(x + 22 * r, y + 14)); o.CubicBezierTo(new(x + 14 * r, y + 26), new(x - 14 * r, y + 26), new(x - 22 * r, y + 14)); o.CubicBezierTo(new(x - 30 * r, y - 12 * r + 14), new(x - 12 * r, y - 18 * r + 14), new(x, y - 44 * r + 14)); o.EndFigure(true); } c.DrawGeometry(B(k), null, g); } });
    /// <summary>A fingerprint as a grid of bits. The second seed takes over from the first, showing which bits changed.</summary>
    public void Print(double x, double y, int seed, int next = 0, double p = 0, Color? k = null, int wide = 12, int high = 4, double s = 11)
    {
        var a = new Random(seed); var b = new Random(next); for (int j = 0; j < high; j++) for (int i = 0; i < wide; i++) { bool on = a.Next(2) == 1, then = b.Next(2) == 1; bool ch = next != 0 && on != then && p * wide > i; var col = ch ? then ? Amber : Color.Parse("#6B5426") : on ? k ?? Blue : Dark; c.DrawRectangle(B(col), null, new Rect(x - wide * s / 2 + i * s + 1, y - high * s / 2 + j * s + 1, s - 2, s - 2), 2, 2); }
    }
    public void Path2(string d, Color k, double w = 3) => c.DrawGeometry(null, P(k, w), Geometry.Parse(d));
}

public static class Scenes
{
    static readonly Color White = Stage.White, Grey = Stage.Grey, Amber = Stage.Amber, Green = Stage.Green, Red = Stage.Red, Blue = Stage.Blue, Edge = Stage.Edge; static double Mix(double a, double b, double p) => Stage.Mix(a, b, p); static Color Mix(Color a, Color b, double p) => Stage.Mix(a, b, p);
    static void Five(Stage s, double y, Func<int, Color> k, Func<int, double>? up = null, int n = 5, double gap = 74, double mid = 340) { for (int i = 0; i < n; i++) s.Stick(mid + (i - (n - 1) / 2.0) * gap, y + (up?.Invoke(i) ?? 0), "", k(i)); }
    public static readonly Dictionary<string, Action<Stage>> All = new()
    {
        ["avalanche"] = s =>
        {
            s.Page(120, 105, White, 1, s.At(1), "Document"); s.Arrow(170, 105, 232, 105, 1, Grey); s.Box(290, 105, 96, 58, "Hash", Amber, 17); s.Arrow(350, 105, 410, 105, 1, Grey);
            s.Print(500, 105, 7, 21, s.At(2)); s.Text(500, 150, "Fingerprint", 12.5, Grey); s.Fade(s.At(1), () => s.Text(120, 46, "one letter changed", 13, Red, bold: true)); s.Fade(s.At(2), () => s.Text(500, 58, "about half changed", 13, Amber, bold: true));
        },
        ["collision"] = s =>
        {
            double b = s.At(3), m = s.At(1); s.Page(110, 62, White, -1, 0, "The real file"); s.Page(110, 170, Mix(White, Red, b), 1, b); s.Arrow(155, 62, 310, 62, 1, Grey); s.Arrow(155, 170, 310, 170, 1, Grey);
            s.Print(400, 62, 5); s.Print(400, 170, b > 0.5 ? 5 : 9, 0, 0, b > 0.5 ? Red : Blue); s.Fade(m * (1 - s.At(2)), () => s.Text(570, 116, "There must be a match somewhere", 15, Amber, 150, true)); s.Fade(s.At(2) * (1 - b), () => s.Text(570, 116, "Too many to search", 15, Green, 150, true)); s.Fade(b, () => { s.Text(400, 116, "same fingerprint", 13.5, Red, bold: true); s.Text(570, 116, "A forgery that passes the check", 15, Red, 150, true); });
        },
        ["symmetric"] = s =>
        {
            double g = s.At(1), o = s.At(2), x = Mix(190, 490, (g + o) / 2 * 1.0); s.Person(80, 110, "Ann", Amber); s.Person(600, 110, "Ben", Blue); s.Key(80, 190, Green, "same key"); s.Fade(0.25 + 0.75 * o, () => s.Key(600, 190, Green, "same key"));
            s.Line(135, 100, 545, 100, Edge); s.Page(x, 100, o > 0.9 ? White : Grey); s.Fade(1 - o, () => s.Lock(x, 102, Green)); s.Fade(g * (1 - o), () => s.Text(x, 160, "x9#Kq!7z", 14, Grey, mono: true)); s.Tick(x + 32, 66, o); s.Fade(s.At(3), () => s.Text(340, 190, "How did the key get there?", 17, Amber, bold: true));
        },
        ["pairs"] = s =>
        {
            double l = s.At(1), t = s.At(2), o = s.At(3), x = Mix(190, 340, t); x = Mix(x, 490, o); s.Person(80, 110, "Ben", Blue); s.Person(600, 110, "Ann", Amber); s.Key(600, 190, Red, "private: only Ann"); s.Key(Mix(455, 80, s.At(1)), 190, Green, "public: anyone");
            s.Line(135, 100, 545, 100, Edge); s.Page(x, 100, o > 0.9 ? White : Grey); s.Fade(l * (1 - o), () => s.Lock(x, 102, Green)); s.Fade(t * (1 - o), () => { s.Text(340, 38, "can't open it", 13.5, Red, bold: true); s.Cross(372, 66, 1); }); s.Tick(x + 32, 66, o);
        },
        ["proof"] = s =>
        {
            // The two paths of the cave meet at a door.
            s.Path2("M 250,200 C 90,190 100,40 332,40", Edge, 26); s.Path2("M 430,200 C 590,190 580,40 348,40", Edge, 26); s.Text(228, 226, "Path A", 13, Grey); s.Text(452, 226, "Path B", 13, Grey); s.Line(340, 22, 340, 58, Amber, 7); s.Fade(1, () => s.Lock(340, 88, Amber));
            double i = s.At(1), a = s.At(3); s.Person(340, 185, "You", Blue);
            double u = i - 0; var (x, y) = a <= 0 ? On(false, u * 0.75) : a < 0.5 ? On(false, 0.75 + a * 0.5) : On(true, 1 - (a - 0.5) * 2); s.Fade(1, () => s.Text(x, y, "Ann", 13, White, bold: true)); s.Fade(0.35 + 0.65 * i, () => s.Box(x, y, 46, 24, "Ann", Amber, 13, fill: true)); s.Fade(s.At(2) * (1 - s.At(4)), () => s.Text(340, 136, "\"Come out of B!\"", 14.5, White, bold: true)); s.Fade(s.At(4), () => s.Text(340, 136, "20 times out of 20", 16, Green, bold: true));
            static (double, double) On(bool right, double t) { double q = 1 - t, X = q * q * q * 250 + 3 * q * q * t * 90 + 3 * q * t * t * 100 + t * t * t * 332, Y = q * q * q * 200 + 3 * q * q * t * 190 + 3 * q * t * t * 40 + t * t * t * 40; return (right ? 680 - X : X, Y); }
        },
        ["mfa"] = s =>
        {
            double f = s.At(1), r = s.At(2), k = s.At(3); s.Phone(90, 112, Blue, k > 0.5 ? "Pass\nkey" : "482\n913"); s.Pc(590, 105, Green, k > 0.5 ? "Bank" : "482 913"); s.Text(590, 158, "bank.example", 13, Green, bold: true);
            s.Fade(f, () => { s.Pc(340, 105, Red, "Bank?"); s.Text(340, 158, "bank-login.example", 13, Red, bold: true); }); s.Fade(1 - f, () => s.Text(340, 105, "no message between them", 13.5, Grey)); double c1 = f * (1 - k); s.Arrow(130, 105, 275, 105, c1, Red); s.Fade(c1, () => s.Text(203, 84, "482 913", 14, White, bold: true)); double c2 = r * (1 - k); s.Arrow(405, 105, 525, 105, c2, Red); s.Fade(c2, () => { s.Text(465, 84, "482 913", 14, White, bold: true); s.Text(590, 46, "signed in", 13.5, Red, bold: true); }); s.Arrow(130, 105, 200, 105, k, Grey); s.Cross(225, 105, k); s.Fade(k, () => s.Text(203, 62, "wrong site name", 13.5, Green, bold: true));
        },
        ["history"] = s =>
        {
            double ch = s.At(1), br = s.At(2), cut = s.At(3); string[] t = ["Ann to Ben", "Ben to Cara", "Cara to Dan", "Dan to Eve"]; for (int i = 0; i < 4; i++) { int j = i; double x = 95 + i * 163; var k = i == 1 ? Mix(Edge, Red, ch * (1 - cut)) : i > 1 ? Mix(Edge, Red, br * (1 - cut)) : Edge; s.Fade(i == 3 ? 1 - cut : 1, () => { s.Box(x, 80, 122, 62, (j == 1 && ch > 0.5 && cut < 0.5 ? "Ben to Zoe" : t[j]), k, 15); s.Text(x, 128, "print " + (j == 1 && ch > 0.5 && cut < 0.5 ? "e07" : new[] { "a41", "7c9", "b52", "d18" }[j]), 13, j == 1 && ch > 0.5 && cut < 0.5 ? Red : Grey, mono: true); if (j > 0) s.Line(x - 101, 80, x - 63, 80, j > 1 ? Mix(Green, Red, br * (1 - cut)) : Green, 4); if (j == 2) s.Cross(x - 82, 80, br * (1 - cut), 9); }); }
            s.Fade(cut, () => { s.Text(584, 80, "gone", 15, Red, bold: true); for (int i = 0; i < 3; i++) s.Stick(230 + i * 60, 196); s.Text(505, 190, "\"There were four entries.\"", 15, Amber, 240, true); });
        },
        ["integrity"] = s =>
        {
            double ch = s.At(1), co = s.At(2), r = s.At(3); for (int i = 0; i < 4; i++) { double y = 105, x = 130 + i * 140; bool odd = i == 2; s.Page(x, y - 38, odd ? Mix(White, Amber, ch) : White, odd ? 2 : -1, ch); s.Print(x, y + 34, 30 + i, 0, 0, Blue, 8, 2); s.Fade(co, () => s.Print(x, y + 74, odd ? 77 : 30 + i, 0, 0, odd ? Red : Blue, 8, 2)); if (odd) s.Cross(x + 58, y + 54, r, 10); else s.Tick(x + 58, y + 54, r, 10); }
            s.Text(38, 139, "Before", 13, Grey, 70); s.Fade(co, () => s.Text(38, 179, "Now", 13, Grey, 70));
        },
        ["ledger"] = s =>
        {
            double ch = s.At(1), co = s.At(2), w = s.At(3); string[] n = ["Ann", "Ben", "Cara"]; Color[] pc = [Amber, Blue, Green]; for (int i = 0; i < 3; i++) { double y = 42 + i * 74; bool bad = i == 0 && ch > 0.4 || i == 1 && w > 0.5; s.Fade(1, () => s.Text(70, y, n[i], 16, pc[i], bold: true)); for (int b = 0; b < 4; b++) { double x = 170 + b * 100; if (b > 0) s.Line(x - 58, y, x - 42, y, Grey, 3); s.Box(x, y, 82, 40, b == 1 ? bad ? "£900" : "£100" : "£" + (b * 7 + 20), b >= 1 && bad ? Red : Edge, 15); } if (i == 0) s.Cross(585, y, co * (1 - w)); else if (i == 1) { s.Tick(585, y, co * (1 - w)); } else s.Tick(585, y, co * (1 - w)); if (w > 0) s.Fade(w, () => s.Text(585, y, i < 2 ? "false" : "true", 15, i < 2 ? Red : Green, bold: true)); }
        },
        ["quorum"] = s =>
        {
            double l = s.At(1), o = s.At(2), t = s.At(3); s.Lock(340, 48, o > 0.5 && t < 0.5 ? Green : Amber, o * (1 - t)); Five(s, 160, i => i is 1 or 3 ? t > 0.5 ? Red : Mix(Amber, Edge, l) : t > 0.5 ? Edge : o > 0.5 ? Green : Amber, i => i is 1 or 3 ? 0 : -8 * o * (1 - t)); foreach (int i in new[] { 1, 3 }) s.Cross(340 + (i - 2) * 74, 160, l * (1 - t)); s.Fade(o * (1 - t), () => s.Text(560, 50, "3 of 5: open", 16, Green, bold: true)); s.Fade(t, () => s.Text(560, 50, "2 of 5: nothing", 16, Red, bold: true));
        },
        ["thief"] = s =>
        {
            double h = s.At(1), n = s.At(2), l = s.At(3); s.Person(100, 110, "Thief", Red); s.Stick(200, 118); s.Arrow(240, 110, 300, 110, 1, Grey); s.Box(450, 108, 260, 150, "", Edge); s.Fade(h, () => { for (int i = 0; i < 4; i++) s.Text(450, 88 + i * 24, new[] { "k#9x!Qe2@vLs0pZ", "7&dU4w*Rb1^mTj8", "Yc$5nGf%3hKo6?a", "e2!Xq9#Wz7@Lp0s" }[i], 14.5, Edge, mono: true); }); s.Fade(1 - n, () => s.Box(450, 56, 190, 28, "?", Edge)); s.Fade(n, () => s.Box(450, 56, 190, 28, "Q3 redundancies", Amber, 14.5, fill: true)); s.Fade(l, () => s.Text(200, 205, "\"Interesting...\"", 15, Red, bold: true)); s.Fade(h, () => s.Text(450, 204, "file names and contents: hidden", 13, Green, bold: true));
        },
        ["leaver"] = s =>
        {
            double r = s.At(1), c = s.At(2), k = s.At(3); for (int i = 0; i < 3; i++) s.Stick(110 + i * 70, 125, "", k > 0.5 ? Green : Amber); s.Stick(Mix(320, 560, 1), 125, "the leaver's", k > 0.5 ? Edge : Red); s.Fade(r, () => s.Stick(320, Mix(60, 125, r), "", k > 0.5 ? Green : Amber)); s.Lock(215, 44, k > 0.5 ? Green : Amber); s.Fade(k, () => s.Text(345, 46, "new key", 15, Green, bold: true)); s.Fade(c * (1 - k), () => { s.Text(560, 48, "still counts", 15, Red, bold: true); s.Arrow(520, 125, 365, 125, c, Red); }); s.Cross(560, 125, k); s.Fade(k, () => s.Text(560, 48, "useless", 15, Green, bold: true));
        },
        ["raid"] = s =>
        {
            double f = s.At(1), r = s.At(2), d = s.At(3); s.Box(340, 38, 420, 34, d > 0.5 ? "Files: lost" : "Files: available", d > 0.5 ? Red : Green, 15); Five(s, 135, i => i == 1 ? d > 0.5 ? Red : r > 0.05 ? Mix(Blue, Green, r) : Mix(Green, Red, f) : i == 2 && d > 0.5 ? Red : Green, null, 4, 100); if (r <= 0) s.Cross(290, 135, f); if (r > 0 && d <= 0) foreach (double x in new[] { 190.0, 390, 490 }) s.Arrow(x, 196, 290 + Math.Sign(x - 290) * 12, 184, r, Blue); s.Cross(290, 135, d); s.Cross(390, 135, d); s.Fade(r * (1 - d), () => s.Text(340, 218, "rebuilding: no safety net", 13.5, Amber, bold: true));
        },
        ["call"] = s =>
        {
            double v = s.At(1), p = s.At(2), g = s.At(3); s.Fade(1 - v, () => { s.Phone(340, 105, Red, "02:00"); s.Text(210, 100, "Ring", 20, Grey, bold: true); s.Text(470, 100, "Ring", 20, Grey, bold: true); }); s.Fade(v, () => { for (int i = 0; i < 5; i++) { var k = i == 1 ? Mix(Blue, Edge, p) : i == 3 ? Mix(Blue, Red, p * (1 - g)) : Blue; s.Person(120 + i * 110, 135, "", k); } s.Lock(340, 38, g > 0.5 ? Green : Amber, g); }); s.Fade(p * (1 - g), () => { s.Text(230, 80, "on a plane", 13.5, Grey, bold: true); s.Text(450, 80, "\"take my stick\"", 13.5, Red, bold: true); }); s.Fade(g, () => { s.Tick(120, 192, 1, 11); s.Tick(340, 192, 1, 11); s.Tick(560, 192, 1, 11); s.Text(505, 40, "three who came in person", 13.5, Green, bold: true); });
        },
        ["kn"] = s =>
        {
            double m = s.At(1), b = s.At(2), f = s.At(3); double lean = Mix(Mix(-24, 24, m), 0, b); s.Line(170, 82 - lean, 510, 82 + lean, White, 5); s.Line(340, 82, 340, 118, White, 5); s.Box(170, 56 - lean, 130, 36, "Easy to steal", Mix(Red, Green, m), 14); s.Box(510, 56 + lean, 130, 36, "Easy to lose", Mix(Mix(Green, Red, m), Green, b), 14); string t = b > 0.5 ? "3 of 5" : m > 0.5 ? "5 of 5" : "1 of 5"; s.Text(340, 38, t, 22, Amber, bold: true); int need = b > 0.5 ? 3 : m > 0.5 ? 5 : 1; Five(s, 180, i => f > 0.5 && i < 3 ? Red : i < need ? Amber : Edge); s.Fire(192, 180, f); s.Fire(266, 180, f); s.Fire(340, 180, f);
        },
        ["gap"] = s =>
        {
            double i = s.At(1), m = s.At(2), g = s.At(3); s.Pc(120, 110, Blue, "Online"); s.Pc(560, 110, Green, m > 0.6 && g < 0.5 ? "?!" : "Secret"); for (int y = 30; y < 220; y += 16) s.Line(340, y, 340, y + 7, Edge, 3); s.Text(340, 226, "no network", 13, Grey, bold: true); double x = Mix(215, 465, m); s.Fade(i, () => s.Stick(Mix(x, 340, g), 118, "", g > 0.5 ? Green : m > 0.1 ? Red : Amber)); s.Fade(i * (1 - m), () => s.Arrow(245, 60, 435, 60, i, Amber)); s.Fade(m * (1 - g), () => s.Text(465, 52, "files, and a stowaway", 13.5, Red, bold: true)); s.Fade(g, () => { s.Lock(340, 48, Green); s.Text(210, 45, "own it, label it", 13.5, Green, 170, true); s.Text(470, 45, "lock it up, scan it", 13.5, Green, 170, true); });
        },
    };
}
