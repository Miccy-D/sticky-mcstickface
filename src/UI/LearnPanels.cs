using System.Security.Cryptography;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using Sticky.Core;
namespace Sticky.UI;

/// <summary>The working examples inside the labs. They use real cryptography on made-up messages, and save nothing.</summary>
public static class LearnPanels
{
    static readonly IBrush Amber = Brush.Parse("#F2B84B"), Dim = Brush.Parse("#9BA5B3"), Cell = Brush.Parse("#29303A"), Red = Brush.Parse("#FF9C9C"), Green = Brush.Parse("#4CCB8F"), Blue = Brush.Parse("#7DB5FF"), Ink = Brush.Parse("#EEF1F5");
    static SelectableTextBlock Code(string t = "") => new() { Text = t, FontFamily = Doc.Mono, FontSize = 13, TextWrapping = TextWrapping.Wrap };
    static TextBlock Say(string t = "", IBrush? k = null) => new() { Text = t, Foreground = k ?? Dim, FontSize = 14, TextWrapping = TextWrapping.Wrap, LineHeight = 21 };
    static TextBlock Verdict() { var t = new TextBlock { FontSize = 15, FontWeight = FontWeight.SemiBold, TextWrapping = TextWrapping.Wrap, MinHeight = 23 }; AutomationProperties.SetLiveSetting(t, AutomationLiveSetting.Polite); return t; }
    static void Tell(TextBlock t, bool good, string s) { t.Text = s; t.Foreground = good ? Green : Red; }
    static Button Do(string text, Action go, bool main = false) { var b = new Button { Content = text }; b.Classes.Add(main ? "main" : "quiet"); b.Click += (_, _) => go(); return b; }
    static WrapPanel Row(params Control[] c) { var w = new WrapPanel { ItemSpacing = 8, LineSpacing = 8 }; w.Children.AddRange(c); return w; }
    static StackPanel Stack(params Control[] c) { var s = new StackPanel { Spacing = 11 }; s.Children.AddRange(c); return s; }
    static TextBox Input(string name, string text, int max = 120) { var t = new TextBox { Text = text, MaxLength = max }; AutomationProperties.SetName(t, name); return t; }
    static Control Named(string name, Control c) => new StackPanel { Spacing = 5, Children = { new TextBlock { Text = name, FontSize = 13, FontWeight = FontWeight.SemiBold, Foreground = Dim }, c } };
    public static Border Section(string head, params Control[] inside) { var s = Stack(); if (head != "") s.Children.Add(new TextBlock { Text = head, FontSize = 16, FontWeight = FontWeight.SemiBold }); s.Children.AddRange(inside); var b = new Border { Child = s, Padding = new(18, 16) }; b.Classes.Add("section"); return b; }
    static string Hex(byte[] b) => Convert.ToHexStringLower(b);
    static string Short(byte[] b, int n = 64) { var h = Hex(b); return h.Length > n ? h[..n] + "…" : h; }

    public static Control? For(Lesson l) => l.Key switch { "avalanche" => Avalanche(), "collision" => Collisions(), "symmetric" => Symmetric(), "pairs" => Pairs(), "proof" => Proof(), "mfa" => Mfa(), "ledger" => Ledger(), "kn" => KofN(), _ when l.Cards.Count > 0 => Cards(l), _ => null };

    static readonly IBrush Faded = Brush.Parse("#6B5426");
    static Control Avalanche()
    {
        TextBox a = Input("First text", "Pay Ann £100", 200), b = Input("Second text", "Pay Ann £100", 200); var (ha, hb, score) = (Code(), Code(), Verdict()); score.Foreground = Amber; ha.MinHeight = hb.MinHeight = 36;
        static (Border[], Control) Pattern(string name) { var cells = Enumerable.Range(0, 256).Select(_ => new Border { Width = 9, Height = 11, Margin = new(0.75), CornerRadius = new(2.5) }).ToArray(); var g = new WrapPanel { Width = 32 * 10.5, HorizontalAlignment = HorizontalAlignment.Left }; g.Children.AddRange(cells); AutomationProperties.SetName(g, name); return (cells, g); }
        var (first, one) = Pattern("Pattern of the first fingerprint"); var (second, two) = Pattern("Pattern of the second fingerprint, with changes in amber");
        void Compare()
        {
            var (x, y) = (HashLab.Sha256(a.Text ?? ""), HashLab.Sha256(b.Text ?? "")); string hx = Hex(x), hy = Hex(y); ha.Text = hx; hb.Inlines!.Clear(); for (int i = 0; i < hy.Length; i++) hb.Inlines.Add(new Run(hy[i].ToString()) { Foreground = hx[i] == hy[i] ? Ink : Amber }); int n = HashLab.Differ(x, y); score.Text = n == 0 ? "The two patterns match. Now change one digit in the second text." : $"{n} of 256 bits changed. That's {100.0 * n / 256:0}%.";
            for (int i = 0; i < 256; i++) { bool was = (x[i / 8] >> (7 - i % 8) & 1) == 1, now = (y[i / 8] >> (7 - i % 8) & 1) == 1; first[i].Background = was ? Blue : Cell; second[i].Background = was == now ? now ? Blue : Cell : now ? Amber : Faded; }
        }
        a.TextChanged += (_, _) => Compare(); b.TextChanged += (_, _) => Compare(); Compare(); var sides = new Grid { ColumnDefinitions = new("*,*"), ColumnSpacing = 24 }; sides.Children.Add(Stack(Named("First text", a), ha, one)); var right = Stack(Named("Second text. Change this one", b), hb, two); Grid.SetColumn(right, 1); sides.Children.Add(right);
        Control Key(IBrush k, IBrush? k2, string t) { var r = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 5, Margin = new(0, 0, 8, 0) }; foreach (var c in new[] { k, k2 }) if (c != null) r.Children.Add(new Border { Width = 12, Height = 12, CornerRadius = new(3), Background = c, VerticalAlignment = VerticalAlignment.Center }); r.Children.Add(new TextBlock { Text = t, FontSize = 13, Foreground = Dim }); return r; }
        return Section("", score, sides, Row(Key(Blue, Cell, "same as before (1 or 0)"), Key(Amber, Faded, "changed (to 1 or to 0)")));
    }
    static Control Collisions()
    {
        int[] sizes = [16, 24, 32]; var pick = new ComboBox { ItemsSource = sizes.Select(b => $"First {b} bits ({b / 4} characters)").ToList(), SelectedIndex = 0, MinWidth = 230 }; AutomationProperties.SetName(pick, "How much of the hash to compare"); var (said, found) = (Verdict(), Code()); said.Foreground = Amber; var stop = new CancellationTokenSource(); Button go = null!;
        go = Do("Find a collision", async () =>
        {
            int bits = sizes[Math.Max(0, pick.SelectedIndex)], n = bits / 4; go.IsEnabled = pick.IsEnabled = false; said.Text = "Looking…"; found.Inlines!.Clear();
            try
            {
                var from = $"Note {Random.Shared.Next(1000, 9999)}-"; var c = await Task.Run(() => HashLab.Find(bits, from, stop.Token)); void Put(string t, IBrush? f = null) => found.Inlines!.Add(new Run(t) { Foreground = f ?? Ink });
                said.Text = $"Found after {c.Tries:N0} tries, out of {Math.Pow(2, bits):N0} possible values."; Put(c.A + "\n", Blue); Put(c.HashA[..n], Amber); Put(c.HashA[n..] + "\n", Dim); Put(c.B + "\n", Blue); Put(c.HashB[..n], Amber); Put(c.HashB[n..], Dim);
            }
            catch (OperationCanceledException) { }
            finally { go.IsEnabled = pick.IsEnabled = true; }
        }, true);
        var (ma, mb) = HashLab.Md5Pair(); Control Bytes(byte[] a, byte[] other) { var t = Code(); t.FontSize = 12; for (int i = 0; i < a.Length; i++) t.Inlines!.Add(new Run(a[i].ToString("x2")) { Foreground = a[i] == other[i] ? Dim : Red, FontWeight = a[i] == other[i] ? FontWeight.Normal : FontWeight.Bold }); return t; }
        var all = Stack(Section("Find one", Row(pick, go), said, found), Section("A hash that broke", Say("These two blocks are different. The changes are in red."), Bytes(ma, mb), Bytes(mb, ma), Say("Yet their MD5 fingerprints are the same:"), Code($"{Hex(MD5.HashData(ma))}\n{Hex(MD5.HashData(mb))}"), Say("Their SHA-256 fingerprints still differ:"), Code($"{Hex(SHA256.HashData(ma))[..32]}…\n{Hex(SHA256.HashData(mb))[..32]}…"))); all.DetachedFromVisualTree += (_, _) => stop.Cancel(); return all;
    }
    static Control Symmetric()
    {
        TextBox text = Input("Message", "Meet at the old mill"), pass = Input("Passphrase", "correct horse"); var (out1, out2, said) = (Code(), Code(), Verdict()); LockedText? now = null; Button open = null!, flip = null!; int times = 0; out2.Foreground = Dim;
        void Lay(string what) { out1.Text = now == null ? "" : what + Short(now.Data.Concat(now.Tag).ToArray(), 72); open.IsEnabled = flip.IsEnabled = now != null; }
        var lockIt = Do("Lock it", () => { if (now != null) out2.Text = "Before: " + Short(now.Data.Concat(now.Tag).ToArray(), 72); now = CryptoLab.Lock(text.Text ?? "", pass.Text ?? ""); times++; Lay("Now:    "); Tell(said, true, times == 1 ? "Locked. Now lock the same message again." : "Locked again. Same message, same passphrase, different result."); }, true);
        open = Do("Open it", () => { var r = CryptoLab.Open(now!, pass.Text ?? ""); Tell(said, r != null, r != null ? $"Opened: {r}" : "Refused. The passphrase is wrong, or the message was changed. It can't tell which."); }); flip = Do("Flip one bit", () => { now = now! with { Data = now.Data.Length == 0 ? now.Data : CryptoLab.FlipBit(now.Data, 3), Tag = now.Data.Length == 0 ? CryptoLab.FlipBit(now.Tag, 3) : now.Tag }; Lay("Now:    "); Tell(said, false, "One bit changed on the way. Now try to open it."); }); open.IsEnabled = flip.IsEnabled = false;
        return Section("", Named("Message", text), Named("Passphrase", pass), Row(lockIt, open, flip), out1, out2, said);
    }
    static Control Pairs()
    {
        var annOpen = CryptoLab.NewSealPair(); var benOpen = CryptoLab.NewSealPair(); var annSign = CryptoLab.NewSignPair(); SealedText? sealedMsg = null; byte[]? sig = null;
        TextBox secret = Input("Secret message", "The spare key is under the blue pot"), deal = Input("Message to sign", "I agree to pay £100"); var (o1, s1, o2, s2) = (Code(), Verdict(), Code(), Verdict()); o1.Foreground = o2.Foreground = Dim; Button asBen = null!, asAnn = null!, check = null!;
        var seal = Do("Lock for Ann", () => { sealedMsg = CryptoLab.Seal(secret.Text ?? "", annOpen.ExportSubjectPublicKeyInfo()); o1.Text = Short(sealedMsg.Data.Concat(sealedMsg.Tag).ToArray(), 72); asBen.IsEnabled = asAnn.IsEnabled = true; Tell(s1, true, "Locked with Ann's public key. Who can open it?"); }, true);
        void Try(string who, System.Security.Cryptography.ECDiffieHellman k) { var r = CryptoLab.Unseal(sealedMsg!, k); Tell(s1, r != null, r != null ? $"{who} opened it: {r}" : $"{who}'s private key can't open it."); } asBen = Do("Open as Ben", () => Try("Ben", benOpen)); asAnn = Do("Open as Ann", () => Try("Ann", annOpen)); asBen.IsEnabled = asAnn.IsEnabled = false;
        var sign = Do("Sign as Ann", () => { sig = CryptoLab.Sign(deal.Text ?? "", annSign); o2.Text = "Signature: " + Short(sig, 60); check.IsEnabled = true; Tell(s2, true, "Signed with Ann's private key. Now check it."); }, true); check = Do("Check it", () => { bool ok = CryptoLab.Check(deal.Text ?? "", sig!, annSign); Tell(s2, ok, ok ? "It checks out. Ann's key signed exactly this message." : "It doesn't match. The message isn't the one that was signed."); }); check.IsEnabled = false;
        var slide = new Slider { Minimum = 2, Maximum = 50, Value = 10, IsSnapToTickEnabled = true, TickFrequency = 1 }; AutomationProperties.SetName(slide, "Number of people"); TextBlock head = Say("", Ink), left = Say("", Amber), right = Say("", Green); void Count() { int n = (int)slide.Value; head.Text = $"{n} people want to talk in pairs."; left.Text = $"Shared keys: {CryptoLab.SharedKeys(n):N0}, and each has to be handed over in secret."; right.Text = $"Key pairs: {n}, and the public halves can be printed in a newspaper."; } slide.ValueChanged += (_, _) => Count(); Count();
        var all = Stack(Section("Keep a secret", Named("Message", secret), Row(seal, asBen, asAnn), o1, s1), Section("Sign something", Named("Message", deal), Row(sign, check), o2, s2), Section("How many keys?", head, slide, left, right)); return all;
    }
    static Control Proof()
    {
        var p = new ProofLab(); bool honest = true; var (said, sum, dots) = (Verdict(), Code(), new WrapPanel { ItemSpacing = 5, LineSpacing = 5 }); sum.Foreground = Dim;
        RadioButton ann = new() { Content = "Ann, who knows the secret", IsChecked = true, GroupName = "who" }, bluff = new() { Content = "A bluffer", GroupName = "who", Margin = new(14, 0, 0, 0) }; void Clear() { dots.Children.Clear(); sum.Text = said.Text = ""; } ann.IsCheckedChanged += (_, _) => { honest = ann.IsChecked == true; Clear(); };
        void Dot(bool ok) => dots.Children.Add(new Border { Width = 24, Height = 24, CornerRadius = new(12), Background = ok ? Green : Red, Child = new TextBlock { Text = ok ? "✓" : "✕", Foreground = Brush.Parse("#14181E"), FontWeight = FontWeight.Bold, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center } });
        var one = Do("One round", () => { if (dots.Children.Count >= 20) dots.Children.Clear(); var r = honest ? p.Honest() : p.Bluff(); Dot(r.Passed); Tell(said, r.Passed, r.Passed ? "Passed this round." : "Caught. They prepared for the other question."); sum.Text = $"1. They send     {r.Sent:N0}\n2. You ask       question {(r.Coin == 0 ? "A" : "B")}, picked at random\n3. They answer   {r.Answer:N0}\n4. You check     {r.Left:N0} {(r.Passed ? "=" : "is not")} {r.Right:N0}"; }, true);
        var many = Do("20 rounds", () => { Clear(); int ok = 0; for (int i = 0; i < 20; i++) { bool y = (honest ? p.Honest() : p.Bluff()).Passed; if (y) ok++; Dot(y); } Tell(said, ok == 20, ok == 20 ? "20 out of 20. You're convinced, and you still don't know the secret." : $"{ok} out of 20. One miss is enough to know they're bluffing."); });
        return Section("", Say("Who is trying to convince you?", Ink), Row(ann, bluff), Row(one, many), said, dots, sum, Expand("How the check works", "Everyone knows two numbers: N and V. Only Ann knows the secret, whose square leaves V when you divide it by N.\n\nIn step 3 she answers one of two questions. In step 4 you square her answer, divide by N and look at what's left. For question A it should be what she sent. For question B, it should be what she sent times V.\n\n" + $"Here N is {ProofLab.N:N0} and V is {p.V:N0}."));
    }
    public static Expander Expand(string head, string text) => new() { Header = new TextBlock { Text = head, FontSize = 14 }, Content = Say(text, Ink), HorizontalAlignment = HorizontalAlignment.Stretch };
    static Control Mfa()
    {
        var secret = RandomNumberGenerator.GetBytes(20); var code = new TextBlock { FontFamily = Doc.Mono, FontSize = 38, FontWeight = FontWeight.Bold, Foreground = Amber }; AutomationProperties.SetName(code, "Six-digit code"); var bar = new ProgressBar { Maximum = 30, Height = 6, MinHeight = 6, CornerRadius = new(3) }; var left = Say(); var typed = Input("Code", "", 7); typed.Watermark = "Type the code"; typed.Width = 150; var s1 = Verdict(); var s2 = Verdict();
        void Now() { var t = DateTimeOffset.UtcNow; var c = CryptoLab.Code(secret, t); code.Text = c[..3] + " " + c[3..]; double r = 30 - t.ToUnixTimeMilliseconds() / 1000.0 % 30; bar.Value = r; left.Text = $"Changes in {Math.Ceiling(r):0} seconds"; } Now(); var tick = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(500) }; tick.Tick += (_, _) => Now();
        var check = Do("Check it", () => { bool ok = CryptoLab.CodeFits(secret, typed.Text ?? "", DateTimeOffset.UtcNow); Tell(s1, ok, ok ? "Correct. The bank worked out the same code from the same secret and the time." : "Wrong or too old. Each code lasts about a minute."); }, true);
        var key = CryptoLab.Base32(secret); var spaced = string.Join(" ", key.Chunk(4).Select(c => new string(c)));
        using var _ = CryptoLab.NewSignPair(); var pass = CryptoLab.NewSignPair(); bool usePass = false;
        RadioButton rc = new() { Content = "With a six-digit code", IsChecked = true, GroupName = "how" }, rp = new() { Content = "With a passkey", GroupName = "how", Margin = new(14, 0, 0, 0) }; rc.IsCheckedChanged += (_, _) => { usePass = rc.IsChecked != true; s2.Text = ""; };
        void SignIn(string site) { bool real = site == "bank.example"; if (!usePass) { bool ok = CryptoLab.CodeFits(secret, CryptoLab.Code(secret, DateTimeOffset.UtcNow), DateTimeOffset.UtcNow); Tell(s2, real, real ? "You're signed in to the real bank." : ok ? "The lookalike passed your code to the real bank. The thief is now signed in as you." : ""); return; } /* the passkey signs the name of the site that is asking; the bank checks it against its own */ var g = CryptoLab.Sign("sign in to " + site, pass); bool fits = CryptoLab.Check("sign in to bank.example", g, pass); Tell(s2, true, fits ? "You're signed in to the real bank." : "Nothing the thief can use. The passkey answered for bank-login.example, and the real bank refused it."); }
        var all = Stack(Section("The code", code, bar, left, Row(typed, check), s1, Expand("Add it to an authenticator app", $"Choose to enter a key by hand. Use any name, and this practice key:\n\n{spaced}\n\nIt works only here, and only until you leave this page. Delete it from your phone afterwards.")), Section("Sign in", Row(rc, rp), Row(Do("Sign in to bank.example", () => SignIn("bank.example")), Do("Sign in to bank-login.example", () => SignIn("bank-login.example"))), Say("The first is the real bank. The second is a lookalike run by a thief."), s2)); all.AttachedToVisualTree += (_, _) => tick.Start(); all.DetachedFromVisualTree += (_, _) => tick.Stop(); return all;
    }
    static Control Ledger()
    {
        string[] start = ["Ann pays Ben £20", "Ben pays Cara £100", "Cara pays Dan £40", "Dan pays Ann £5"]; LedgerLab mine = null!, ben = null!, cara = null!; var said = Verdict(); var list = Stack(); list.Spacing = 7; var puzzle = new CheckBox { Content = "Turn on the puzzle: every fingerprint must start with 0000" }; var shown = new List<(Border B, TextBlock H)>(); Button fix = null!;
        void Lay() { int bad = mine.FirstBad(); for (int i = 0; i < shown.Count; i++) { bool wrong = bad >= 0 && i >= bad; shown[i].B.BorderBrush = wrong ? Red : Cell; shown[i].H.Text = $"after {mine.Before(i)[..8]}   print {mine.Blocks[i].Hash[..12]}{(wrong ? i == bad ? "   doesn't match its contents" : "   follows a broken block" : "")}"; shown[i].H.Foreground = wrong ? Red : Dim; } fix.IsEnabled = bad >= 0; }
        void Reset() { mine = new(start, puzzle.IsChecked == true ? 4 : 0); ben = mine.Copy(); cara = mine.Copy(); shown.Clear(); list.Children.Clear(); for (int i = 0; i < start.Length; i++) { int n = i; var t = Input($"Block {i + 1}", start[i], 60); var h = Code(); h.FontSize = 12.5; t.TextChanged += (_, _) => { if (mine.Blocks[n].Text == t.Text) return; mine.Blocks[n].Text = t.Text ?? ""; Lay(); if (mine.FirstBad() >= 0) Tell(said, false, $"Block {n + 1} no longer matches its fingerprint, so everything after it is broken too."); else said.Text = ""; }; var b = new Border { BorderThickness = new(2), CornerRadius = new(9), Padding = new(12, 9), Background = Brush.Parse("#10151B"), Child = new StackPanel { Spacing = 5, Children = { Named($"Block {i + 1}", t), h } } }; shown.Add((b, h)); list.Children.Add(b); } said.Text = ""; Lay(); }
        fix = Do("Repair my copy", () => { var c = System.Diagnostics.Stopwatch.StartNew(); long n = mine.Redo(); Lay(); Tell(said, true, $"Your copy looks perfect again. It took {n:N0} {(n == 1 ? "try" : "tries")}{(puzzle.IsChecked == true ? $" and {c.Elapsed.TotalSeconds:0.0} seconds" : "")}. Do the others agree?"); }, true); puzzle.IsCheckedChanged += (_, _) => Reset(); Reset();
        void Ask() { bool b = ben.Tip == mine.Tip && mine.FirstBad() < 0, c = cara.Tip == mine.Tip && mine.FirstBad() < 0; int n = 1 + (b ? 1 : 0) + (c ? 1 : 0); Tell(said, n == 3, n == 3 ? "All three copies agree." : n == 2 ? "Two of three agree with you. The false story now has the most votes, and Cara looks wrong." : "Ben and Cara both have a different last block. You've been caught."); }
        return Section("Your copy of the ledger", list, Row(fix, Do("Ask the others", Ask), Do("Win Ben over", () => { if (mine.FirstBad() >= 0) { Tell(said, false, "Repair your copy first. Ben won't take a broken one."); return; } ben = mine.Copy(); Tell(said, false, "Ben has replaced his copy with yours. Now ask the others."); }), Do("Start again", Reset)), said, puzzle);
    }
    static Control KofN()
    {
        int k = 3, n = 5; var state = new int[7]; var row = new WrapPanel { ItemSpacing = 8, LineSpacing = 8 }; var (can, thief, title) = (Verdict(), Verdict(), new TextBlock { FontSize = 26, FontWeight = FontWeight.Bold, Foreground = Amber, VerticalAlignment = VerticalAlignment.Center }); var odds = Say();
        void Lay()
        {
            title.Text = $"{k} of {n}"; row.Children.Clear(); for (int i = 0; i < n; i++) { int j = i; var (word, tint) = state[i] switch { 0 => ("Safe", Green), 1 => ("Lost", Dim), _ => ("Stolen", Red) }; var b = new Button { Width = 82, HorizontalContentAlignment = HorizontalAlignment.Center, Content = new StackPanel { Spacing = 3, Children = { new TextBlock { Text = $"Stick {i + 1}", FontSize = 13, HorizontalAlignment = HorizontalAlignment.Center }, new TextBlock { Text = word, Foreground = tint, FontWeight = FontWeight.Bold, HorizontalAlignment = HorizontalAlignment.Center } } } }; b.Classes.Add("quiet"); AutomationProperties.SetName(b, $"Stick {i + 1}, {word}. Click to change"); b.Click += (_, _) => { state[j] = (state[j] + 1) % 3; Lay(); (row.Children[j] as Button)?.Focus(); }; row.Children.Add(b); }
            int have = state.Take(n).Count(s => s == 0), took = state.Take(n).Count(s => s == 2); Tell(can, have >= k, have >= k ? $"You can open it. You have {have} and need {k}." : $"You're locked out. You have {have} and need {k}."); Tell(thief, took < k, took < k ? $"The thief can't open it. They have {took}." : $"The thief can open it. They have {took}.");
            odds.Text = $"If each stick has a 1 in 10 chance of being missing, you can open it {Pc(Odds.AtLeast(k, n, 0.9))} of the time. If each has a 1 in 10 chance of being stolen, a thief can {Pc(Odds.AtLeast(k, n, 0.1))} of the time.";
        }
        static string Pc(double p) => p >= 0.01 ? $"{p * 100:0.#}%" : $"{p * 100:0.###}%"; void Set(int kk, int nn) { (k, n) = (kk, nn); Array.Clear(state); Lay(); } void Clamp() { n = Math.Clamp(n, 1, 7); k = Math.Clamp(k, 1, n); Lay(); } Lay();
        return Section("", Row(title, Do("1 of 1", () => Set(1, 1)), Do("2 of 3", () => Set(2, 3)), Do("3 of 5", () => Set(3, 5)), Do("5 of 5", () => Set(5, 5))), Row(Do("Need fewer", () => { k--; Clamp(); }), Do("Need more", () => { k++; Clamp(); }), Do("Fewer sticks", () => { n--; Clamp(); }), Do("More sticks", () => { n++; Clamp(); })), Say("Click a stick to lose it. Click again for stolen, and again to get it back."), row, can, thief, Row(Do("Fire in the office", () => { for (int i = 0; i < Math.Min(3, n); i++) state[i] = 1; Lay(); }), Do("Put everything back", () => Set(k, n))), odds);
    }
    static Control Cards(Lesson l)
    {
        int at = 0; bool shown = false; var step = Say(); var q = new StackPanel(); var a = new StackPanel(); Button show = null!, next = null!, back = null!; bool answers = l.Cards.Any(c => c.Answer != ""); string what = answers ? "Stage" : "Surprise";
        void Lay() { step.Text = $"{what} {at + 1} of {l.Cards.Count}"; q.Children.Clear(); q.Children.Add(Doc.Line(l.Cards[at].Question, 21, FontWeight.SemiBold)); a.Children.Clear(); if (shown) a.Children.Add(Doc.Line(l.Cards[at].Answer, 15.5, FontWeight.Normal)); show.IsVisible = answers && !shown; back.IsEnabled = at > 0; next.IsEnabled = at < l.Cards.Count - 1; }
        back = Do("Back", () => { at--; shown = false; Lay(); }); show = Do("Show one answer", () => { shown = true; Lay(); }); next = Do("Next " + what.ToLowerInvariant(), () => { at++; shown = false; Lay(); }, true); Lay(); var s = Section("", step, q, a, Row(back, show, next)); s.MinHeight = 190; return s;
    }
}
