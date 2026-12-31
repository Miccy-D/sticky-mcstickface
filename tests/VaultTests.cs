using System.Security.Cryptography;
using Sticky.Core;
static class VaultTests
{
    static readonly string Base = Path.Combine(Path.GetTempPath(), "sticky-tests-" + Guid.NewGuid().ToString("N"));
    static List<Place> Sticks(int n, long free = 1L << 40) { var b = Path.Combine(Base, Guid.NewGuid().ToString("N")); return Enumerable.Range(1, n).Select(i => { var d = Path.Combine(b, "s" + i); Directory.CreateDirectory(d); return new Place("k" + i, "Stick " + i, d, free); }).ToList(); }
    static string Source(params int[] sizes)
    {
        var d = Path.Combine(Base, "src" + Guid.NewGuid().ToString("N"), "Photos"); Directory.CreateDirectory(Path.Combine(d, "empty")); Directory.CreateDirectory(Path.Combine(d, "sub é"));
        for (int i = 0; i < sizes.Length; i++) File.WriteAllBytes(Path.Combine(d, i % 2 == 0 ? $"f{i}.bin" : $"sub é/f{i}.bin"), RandomNumberGenerator.GetBytes(sizes[i])); return d;
    }
    static string Digest(string d) => string.Join("\n", Directory.GetFileSystemEntries(d, "*", SearchOption.AllDirectories).OrderBy(x => x, StringComparer.Ordinal).Select(p => Path.GetRelativePath(d, p) + (File.Exists(p) ? Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(p))) + File.GetLastWriteTimeUtc(p).Ticks : "")));
    static VaultInfo Make(string src, List<Place> s, int k) => Vault.Create("Test", Archive.Collect([src]).Items, s, k);
    static void Must(bool b, string m) { if (!b) throw new Exception(m); }
    static void Throws<T>(Action a, string m) where T : Exception { try { a(); } catch (T) { return; } throw new Exception("expected an error: " + m); }
    static string Restore(VaultInfo v) { var d = Path.Combine(Base, Guid.NewGuid().ToString("N")); Directory.CreateDirectory(d); return Path.Combine(Vault.Open(v, d).Folder, "Photos"); }
    static int All(List<Place> s) { var f = Vault.Files(s); return f.Vaults.Count + f.Hunts.Count + f.Unknown.Count; }
    static void NoneLeft(IEnumerable<Place> s) => Must(s.All(p => !Directory.Exists(Path.Combine(p.Root, Vault.Folder)) || Directory.GetFiles(Path.Combine(p.Root, Vault.Folder)).Length == 0), "files left behind");
    static void Flip(string path, long at) { using var f = new FileStream(path, FileMode.Open); f.Position = at; int b = f.ReadByte(); f.Position = at; f.WriteByte((byte)(b ^ 0x5A)); }

    static void ArrayTests(Action<string, Action> test)
    {
        void True(bool b, string w) { if (!b) throw new Exception(w); }
        List<Place> Sticks(int n) => Enumerable.Range(0, n).Select(i => { var d = Directory.CreateTempSubdirectory("arr").FullName; return new Place("k" + i, "S" + i, d, 1L << 30); }).ToList();
        test("array files: made, found, one missing, deleted, neighbours untouched", () =>
        {
            var p = Sticks(3); File.WriteAllText(Path.Combine(p[0].Root, "mine.txt"), "x"); var a = ArrayFiles.Create("A\u202Eb", ArrayKind.Of("5"), p, ArrayFiles.MinPiece); var f = ArrayFiles.Scan(p).Single();
            True(f is { Name: "Ab", N: 3, CanStart: true } && f.Pieces.Count == 3 && f.Id == a.Id, "scan"); True(ArrayFiles.Scan(p.Take(2)).Single().CanStart && !ArrayFiles.Scan(p.Take(1)).Single().CanStart, "can start");
            True(System.Text.RegularExpressions.Regex.IsMatch(new ArrayInfo { Id = a.Id, Name = "../ $(rm) x", Kind = a.Kind, N = 3, PieceBytes = 1, Created = default }.FolderName, "^sticky-[A-Za-z0-9-]+$"), "folder name");
            True(ArrayFiles.Delete(f) == 3 && ArrayFiles.Scan(p).Count == 0 && File.Exists(Path.Combine(p[0].Root, "mine.txt")) && !Directory.Exists(Path.Combine(p[0].Root, ArrayFiles.Folder)), "delete"); foreach (var x in p) Directory.Delete(x.Root, true);
        });
        test("array files: damaged or hostile labels are ignored and named", () =>
        {
            var p = Sticks(1); var d = Directory.CreateDirectory(Path.Combine(p[0].Root, ArrayFiles.Folder)).FullName; File.WriteAllText(Path.Combine(d, "array-1.json"), "{"); File.WriteAllText(Path.Combine(d, "array-2.json"), "{\"Format\":1,\"Id\":\"a; rm\",\"Level\":\"5\",\"Sticks\":3,\"Piece\":1}"); File.WriteAllText(Path.Combine(d, "array-3.json"), "null");
            var bad = new List<string>(); True(ArrayFiles.Scan(p, bad).Count == 0 && bad.Count == 3, "bad " + bad.Count); Directory.Delete(p[0].Root, true);
        });
        test("array files: a replacement takes over and the old piece is set aside", () =>
        {
            var p = Sticks(5); var a = ArrayFiles.Create("R", ArrayKind.Of("5"), p.Take(3).ToList(), ArrayFiles.MinPiece); var two = ArrayFiles.Scan(p.Take(2)).Single(); True(two.Missing.Single() == 3, "missing");
            foreach (var bad in new Action[] { () => ArrayFiles.Replace(two, 1, p[3]), () => ArrayFiles.Replace(two, 3, p[0]), () => ArrayFiles.Replace(two, 4, p[3]), () => ArrayFiles.Replace(two, 3, p[3] with { FreeBytes = 9 << 20 }) }) { bool threw = false; try { bad(); } catch (Exception e) when (e is ArgumentException or InvalidOperationException or IOException) { threw = true; } True(threw, "allowed a bad replacement"); }
            var made = ArrayFiles.Replace(two, 3, p[3]); var now = ArrayFiles.Scan(p.Take(4)).Single(); True(now.Pieces.Count == 3 && now.Pieces[2].Place.Key == "k3" && now.Old.Single().Place.Key == "k2" && !now.Missing.Any(), "new one not used");
            // The new stick is out and the old one is in: only this PC's memory can tell that it is old.
            var parts = p.Take(3).SelectMany(x => ArrayFiles.Scan([x])).ToList(); var m = ArrayFiles.Merge(parts, i => i == 3 ? made.Made : default); True(m.Pieces.Count == 2 && m.Old.Count == 1 && m.Missing.Single() == 3, "old one trusted"); True(ArrayFiles.Merge(parts).Pieces.Count == 3, "no memory");
            var back = ArrayFiles.Replace(m, 3, p[2]); True(back.Made > made.Made && ArrayFiles.Scan(p.Take(4)).Single() is { } s && s.Pieces[2].Place.Key == "k2" && s.Old.Single().Place.Key == "k3", "could not go back");
            var w = ArrayFiles.Scan(p.Take(4)).Single(); True(ArrayFiles.DeleteOld(w) == 1 && ArrayFiles.Scan(p.Take(4)).Single().Old.Count == 0 && !Directory.Exists(Path.Combine(p[3].Root, ArrayFiles.Folder)), "old not deleted");
            var c = new CancellationTokenSource(); c.Cancel(); try { ArrayFiles.Replace(two, 3, p[4], null, c.Token); True(false, "not cancelled"); } catch (OperationCanceledException) { } True(!Directory.Exists(Path.Combine(p[4].Root, ArrayFiles.Folder)), "left something"); foreach (var x in p) Directory.Delete(x.Root, true);
        });
        test("array files: a mirror can have one more copy", () =>
        {
            var p = Sticks(3); ArrayFiles.Create("M", ArrayKind.Of("1"), p.Take(2).ToList(), ArrayFiles.MinPiece); ArrayFiles.Replace(ArrayFiles.Scan(p.Take(2)).Single(), 3, p[2]);
            True(ArrayFiles.Scan(p).Single() is { N: 3, Pieces.Count: 3 }, "all"); True(ArrayFiles.Scan(p.Take(2)).Single() is { N: 3, Pieces.Count: 2 }, "others not told"); foreach (var x in p) Directory.Delete(x.Root, true);
        });
        test("array status is read correctly", () => { var s = LinuxArrayHost.Parse("recover 42 0 1024 4096 1=ok 2=rebuilding 3=out", 3); True(s is { Rebuilding: true, Checking: false, Percent: 42, Total: 4 << 20 } && s.Pieces[2] == PieceState.Out, "status"); });
        test("array space and safety sums", () => { long g = 1 << 30; True(ArrayKind.Of("5").Usable(4, g) == 3 * g && ArrayKind.Of("6").CanLose(5) == 2 && ArrayKind.Of("1").Needed(3) == 1 && ArrayKind.Of("linear").Usable(3, g) == 3 * g && ArrayKind.Of("0").CanLose(3) == 0, "sums"); });
    }

    public static void Run(Action<string, Action> test)
    {
        ArrayTests(test);
        test("vault: every 3-of-5 combination opens, every 2 fails", () =>
        {
            var src = Source(3_000_001, 10, 0, 1 << 20); var want = Digest(src); var s = Sticks(5); Make(src, s, 3); int ok = 0, no = 0;
            for (int m = 1; m < 32; m++)
            {
                var some = s.Where((_, i) => (m >> i & 1) == 1).ToList(); var v = Vault.Scan(some).Single();
                if (some.Count >= 3) { Must(Digest(Restore(v)) == want, "wrong contents"); ok++; } else { Must(!v.CanOpen, "CanOpen"); Throws<InvalidOperationException>(() => Restore(v), "too few"); no++; }
            }
            Must(ok == 16 && no == 15, $"{ok} {no}");
        });
        test("vault: sizes around block edges, many k and n", () =>
        {
            foreach (var (k, n) in new[] { (2, 2), (2, 3), (5, 5), (3, 7), (7, 11), (16, 16) }) foreach (var z in new[] { 0, 1, (1 << 20) - 60, 1 << 20, (1 << 20) + 1, 2 << 20 })
                { var src = Source(z); var s = Sticks(n); Make(src, s, k); var v = Vault.Scan(s.TakeLast(k)).Single(); Must(Digest(Restore(v)) == Digest(src), $"{k}/{n} size {z}"); foreach (var p in v.Pieces) Must(new FileInfo(p.Path).Length <= Vault.PieceSize(v.Length, k), "size estimate too small"); }
        });
        test("vault: Shamir shares, k-1 fit every possible secret", () =>
        {
            for (int secret = 0; secret < 256; secret++) { var sh = Shamir.Split([(byte)secret], 3, 5); Must(Shamir.At(0, [(1, sh[0]), (3, sh[2]), (5, sh[4])])[0] == secret, "recover"); Must(Shamir.At(4, [(1, sh[0]), (3, sh[2]), (5, sh[4])])[0] == sh[3][0], "regrow share"); }
            var two = Shamir.Split([77], 3, 5); var seen = new HashSet<byte>(); for (int y = 0; y < 256; y++) seen.Add(Shamir.At(0, [(1, two[0]), (2, two[1]), (3, [(byte)y])])[0]); Must(seen.Count == 256, "two shares narrowed the secret");
        });
        test("vault: names and contents are not readable on a stick", () =>
        {
            var d = Path.Combine(Base, "plain", "Photos"); Directory.CreateDirectory(d); File.WriteAllText(Path.Combine(d, "SECRETNAME.txt"), string.Concat(Enumerable.Repeat("SECRETBODY", 9000))); var s = Sticks(3); var v = Make(d, s, 2);
            foreach (var p in v.Pieces) { var t = System.Text.Encoding.Latin1.GetString(File.ReadAllBytes(p.Path)); Must(!t.Contains("SECRET"), "leak"); }
        });
        test("vault: damage is survived, reported and mended", () =>
        {
            var src = Source(5_000_000); var s = Sticks(5); var v = Make(src, s, 3); Flip(v.Pieces[0].Path, 5000); Flip(v.Pieces[1].Path, 900_000); using (var f = new FileStream(v.Pieces[1].Path, FileMode.Open)) f.SetLength(f.Length - 10);
            v = Vault.Scan(s).Single(); Must(Digest(Restore(v)) == Digest(src), "open"); var r = Vault.Check(v, false); Must(r.Pieces[0].BadBlocks == 1 && r.Pieces[1].BadBlocks == 2 && r.Pieces[2].BadBlocks == 0 && r.Fixed == 0, "report");
            Must(Vault.Check(v, true).Fixed == 3, "fixed"); Must(Vault.Check(Vault.Scan(s).Single(), false).Clean, "still bad"); Must(Digest(Restore(Vault.Scan(s.Take(3)).Single())) == Digest(src), "after mend");
        });
        test("vault: too much damage fails cleanly", () =>
        {
            var s = Sticks(3); var v = Make(Source(100_000), s, 2); Flip(v.Pieces[0].Path, 5000); Flip(v.Pieces[1].Path, 5000); var d = Path.Combine(Base, "fail"); Directory.CreateDirectory(d);
            Throws<IOException>(() => Vault.Open(v, d), "damage"); Must(!Directory.EnumerateFileSystemEntries(d).Any(), "partial folder left");
        });
        test("vault: broken header is reported; forged share is worked around", () =>
        {
            var src = Source(100_000); var s = Sticks(5); var v = Make(src, s, 3); Flip(v.Pieces[4].Path, 60); var problems = new List<string>(); v = Vault.Scan(s, problems).Single(); Must(problems.Count == 1 && v.Present == 4, "problem list");
            v.Pieces[0].Share[3] ^= 1; Must(Digest(Restore(v)) == Digest(src), "forged share"); v.Pieces[1].Share[3] ^= 7; Throws<InvalidDataException>(() => Restore(v), "two forged");
        });
        test("vault: contents list is right, needs enough pieces, restores nothing", () =>
        {
            var src = Source(5_000_000, 0, 7, (3 << 20) - 5, 1 << 20, 1); var items = Archive.Collect([src]).Items; var s = Sticks(3); Make(src, s, 2);
            foreach (var pair in new[] { s.Take(2), s.Skip(1), s }) { var l = Vault.List(Vault.Scan(pair).Single()); Must(l.Select(i => (i.Name, i.Size, i.IsFolder, i.Modified)).SequenceEqual(items.Select(i => (i.Name, i.Size, i.IsFolder, i.Modified))), "list differs: " + string.Join("; ", l.Zip(items).Where(x => (x.First.Name, x.First.Size, x.First.Modified) != (x.Second.Name, x.Second.Size, x.Second.Modified)).Select(x => $"{x.First.Name} {x.First.Size} {x.First.Modified:O} / {x.Second.Name} {x.Second.Size} {x.Second.Modified:O}"))); }
            Throws<InvalidOperationException>(() => Vault.List(Vault.Scan(s.Take(1)).Single()), "one piece"); Must(s.All(p => Directory.GetFileSystemEntries(p.Root, "*", SearchOption.AllDirectories).Length == 2), "extra files");
            for (int z = (1 << 20) - 140; z < (1 << 20) + 5; z += 3) { var one = Vault.Create("e", [new("a", null, z, DateTime.UtcNow, false, new byte[z]), new("b", null, 2, DateTime.UtcNow, false, [1, 2])], Sticks(2), 2); Must(string.Join(",", Vault.List(one).Select(i => i.Name + i.Size)) == $"a{z},b2", "block edge " + z); }
        });
        test("vault: one file can be taken out exactly, and only with enough pieces", () =>
        {
            var src = Source(5_000_000, 0, 7, (3 << 20) - 5, 1); var s = Sticks(3); Make(src, s, 2); var v = Vault.Scan(s.Skip(1)).Single(); var o = new OpenedFiles(Path.Combine(Base, "opened"));
            foreach (var i in Vault.List(v).Where(i => !i.IsFolder)) { var p = Vault.Extract(v, i.Name, o.NewFolder(v.Id)); Must(File.ReadAllBytes(p).AsSpan().SequenceEqual(File.ReadAllBytes(Path.Combine(Path.GetDirectoryName(src)!, i.Name))), i.Name); File.SetAttributes(p, FileAttributes.ReadOnly); }
            Throws<FileNotFoundException>(() => Vault.Extract(v, "nope", o.NewFolder(v.Id)), "missing name"); Throws<InvalidOperationException>(() => Vault.Extract(Vault.Scan(s.Take(1)).Single(), "Photos/f0.bin", Base), "one piece");
            Must(o.Close(v.Id) && Directory.GetDirectories(Path.Combine(Base, "opened")).Length == 0 && o.Vaults.Count == 0, "copies left"); var again = o.NewFolder(v.Id); File.WriteAllText(Path.Combine(again, "x"), ""); new OpenedFiles(Path.Combine(Base, "opened")).CloseAll(); Must(!Directory.Exists(Path.Combine(Base, "opened")), "left after restart");
            foreach (var bad in new[] { "a.EXE", "b.lnk", "c.js", "d.pdf.exe", "e.bat. " }) Must(OpenedFiles.WouldRun(bad), bad); Must(!OpenedFiles.WouldRun("photo.jpg"), "jpg");
        });
        test("vault: delete really removes files; clear removes strays but not the user's files", () =>
        {
            var s = Sticks(3); var a = Make(Source(5), s, 2); Vault.Create("h", Vault.Message("m"), s, 2, true); Must(All(s) == 6, "count"); Must(Vault.Delete(a) == 3 && All(s) == 3, "delete"); Must(Vault.Delete(a) == 0, "deleting nothing must not claim success");
            Make(Source(5), s, 2); Make(Source(2_000_000), s, 2); var big = Vault.Files(s).Vaults.OrderByDescending(x => new FileInfo(x).Length).First(); Flip(big, 60); // a damaged vault header is still recognised
            var f = Path.Combine(s[0].Root, Vault.Folder); File.WriteAllText(Path.Combine(f, "junk.piece"), "x"); File.WriteAllText(Path.Combine(f, "vault-half.piece.tmp"), "x"); File.WriteAllText(Path.Combine(f, "mine.txt"), "x"); File.WriteAllText(Path.Combine(s[1].Root, "other.piece"), "x");
            Must(Vault.DeleteAll(s, false) == 7, "vaults only"); var left = Vault.Files(s); Must(left.Vaults.Count == 0 && left.Hunts.Count == 3 && left.Unknown.Count == 1, "hunts touched"); Must(Vault.ReadMessage(Vault.Scan(s).Single(v => v.IsHunt)) == "m", "hunt broken");
            Make(Source(5), s, 2); Must(Vault.DeleteAll(s, true) == 3 && Vault.Files(s).Vaults.Count == 3 && Vault.DeleteAll(s, false) == 3, "hunts only"); File.Delete(Path.Combine(f, "junk.piece")); Must(File.Exists(Path.Combine(f, "mine.txt")) && File.Exists(Path.Combine(s[1].Root, "other.piece")) && !Directory.Exists(Path.Combine(s[2].Root, Vault.Folder)), "wrong files touched");
            var own = Make(Source(5), s, 2); Throws<InvalidOperationException>(() => Vault.Open(own, s[1].Root), "restore to own stick"); Vault.Delete(own);
            if (OperatingSystem.IsWindows()) { var b = Make(Source(5), s, 2); using (var h = new FileStream(b.Pieces[0].Path, FileMode.Open, FileAccess.Read, FileShare.Read)) Throws<IOException>(() => Vault.Delete(b), "file in use"); Must(Vault.DeleteAll(s, false) == 1, "after closing"); }
        });
        test("vault: lost stick can be replaced", () =>
        {
            var src = Source(2_500_000, 70); var s = Sticks(6); var v = Make(src, s.Take(5).ToList(), 3); var orig = File.ReadAllBytes(v.Pieces[1].Path);
            File.Delete(v.Pieces[1].Path); v = Vault.Scan(s).Single(); Must(v.Missing.Single() == 2, "missing"); Vault.Check(v, false, (2, s[5])); var all = Vault.Scan(s).Single(); Must(all.Present == 5, "present");
            Must(orig.AsSpan().SequenceEqual(File.ReadAllBytes(all.Pieces.Single(p => p.Index == 2).Path)), "piece differs"); Must(Digest(Restore(Vault.Scan([s[5], s[0], s[4]]).Single())) == Digest(src), "open with new");
            Throws<InvalidOperationException>(() => Vault.Check(all, false, (2, s[5])), "not missing");
        });
        test("vault: says which stick failed and why; an unreadable stick is reported, not ignored", () =>
        {
            var s = Sticks(3); Make(Source(400_000), s, 2); var v = Vault.Scan(s.Take(2)).Single(); File.Delete(v.Pieces[0].Path);
            try { Vault.List(v); throw new Exception("no error"); } catch (IOException e) { Must(e.Message.Contains("Stick 1: its piece is no longer there"), e.Message); }
            Flip(v.Pieces[1].Path, 5000); try { Vault.List(v); throw new Exception("no error"); } catch (IOException e) { Must(e.Message.Contains("Stick 2: its piece is damaged"), e.Message); }
            var bad = new List<string>(); Vault.Scan([s[2] with { Root = Path.Combine(s[2].Root, "gone") }], bad); Must(bad.Count == 1, "unreadable stick ignored");
        });
        test("vault: a stick vanishing while opening is survived", () =>
        {
            var src = Source(4_000_000); var s = Sticks(4); Make(src, s, 3); var v = Vault.Scan(s).Single(); File.Delete(v.Pieces[0].Path); Must(Digest(Restore(v)) == Digest(src), "contents");
        });
        test("vault: cancel, full stick and vanished file leave nothing", () =>
        {
            var src = Source(6_000_000); var s = Sticks(3); var c = new CancellationTokenSource(); var items = Archive.Collect([src]).Items;
            Throws<OperationCanceledException>(() => Vault.Create("x", items, s, 2, progress: new Now(p => { if (p > 0.3) c.Cancel(); }), ct: c.Token), "cancel"); NoneLeft(s);
            Throws<IOException>(() => Make(src, Sticks(3, 2_000_000), 2), "space"); File.WriteAllText(Path.Combine(src, "f0.bin"), "changed"); Throws<IOException>(() => Vault.Create("x", items, s, 2), "changed"); NoneLeft(s);
        });
        test("vault: bad choices are refused", () => { var s = Sticks(3); var i = Archive.Collect([Source(5)]).Items; Throws<ArgumentException>(() => Vault.Create("x", i, s, 1), "k=1"); Throws<ArgumentException>(() => Vault.Create("x", i, s, 4), "k>n"); Throws<ArgumentException>(() => Vault.Create("", i, s, 2), "no name"); Throws<ArgumentException>(() => Vault.Create("x", i, [s[0], s[0]], 2), "same stick"); });
        test("vault: hostile file names can't escape the folder", () =>
        {
            foreach (var n in new[] { "../evil", "a/../../evil", "/abs", "C:\\x", "a\\..\\b", "x:stream" }) { var s = Sticks(2); var v = Vault.Create("x", [new(n, null, 1, DateTime.UtcNow, false, [1])], s, 2); Throws<InvalidDataException>(() => Restore(v), n); }
        });
        test("vault: restoring twice never overwrites; odd labels are safe", () => { var s = Sticks(2); var v = Vault.Create("a/b: ?", Archive.Collect([Source(5)]).Items, s, 2); var d = Path.Combine(Base, "twice"); Directory.CreateDirectory(d); var a = Vault.Open(v, d).Folder; var b = Vault.Open(v, d).Folder; Must(a != b && Path.GetDirectoryName(a) == d, a + b); });
        test("vault: new sticks can't make up for too few originals, but one at a time works", () =>
        {
            var src = Source(2_500_000); var s = Sticks(6); Make(src, s.Take(4).ToList(), 3);
            Throws<InvalidOperationException>(() => Vault.Check(Vault.Scan([s[0], s[1], s[4], s[5]]).Single(), false, (3, s[4])), "rebuilt from two"); Must(!Vault.Scan([s[0], s[1], s[4], s[5]]).Single().CanOpen && Vault.Scan([s[4], s[5]]).Count == 0, "opened or left something");
            Vault.Check(Vault.Scan([s[0], s[1], s[2], s[4]]).Single(), false, (4, s[4])); Vault.Check(Vault.Scan([s[0], s[1], s[4], s[5]]).Single(), false, (3, s[5]));
            Must(Digest(Restore(Vault.Scan([s[1], s[4], s[5]]).Single())) == Digest(src), "after two swaps"); Must(Vault.Scan([s[2], s[3], s[0]]).Single().CanOpen, "old sticks still count");
            // An old stick comes back: one piece is on two sticks, and either copy can go.
            var v = Vault.Scan(s).Single(); Must(v.Present == 4 && v.Pieces.Count == 6, "copies"); Piece At(int i, Place p) => v.Pieces.Single(x => x.Index == i && x.Place.Key == p.Key);
            Throws<InvalidOperationException>(() => Vault.DropExtra(v, At(1, s[0]), At(2, s[1])), "different pieces"); Flip(At(4, s[4]).Path, 60_000 + 200); Throws<IOException>(() => Vault.DropExtra(v, At(4, s[3]), At(4, s[4])), "kept a damaged one"); Must(File.Exists(At(4, s[3]).Path), "deleted anyway");
            Vault.DropExtra(v, At(4, s[4]), At(4, s[3])); Vault.DropExtra(v, At(3, s[2]), At(3, s[5])); v = Vault.Scan(s).Single(); Must(v.Present == 4 && v.Pieces.Count == 4 && Vault.Check(v, false).Clean, "tidied");
        });
        test("vault: a new key makes pieces on lost sticks useless with the new version", () =>
        {
            var src = Source(2_500_000, 0, 7); var s = Sticks(5); var v = Make(src, s.Take(4).ToList(), 3); string Lost(int i) => v.Pieces.Single(p => p.Index == i).Path; var kept = new[] { 3, 4 }.ToDictionary(Lost, i => File.ReadAllBytes(Lost(i))); // two old pieces that got away
            var (n, warn) = Vault.NewKey(v, s); Must(warn == null && n.Id != v.Id && !n.Check.SequenceEqual(v.Check) && n.K == 3 && n.N == 4 && n.Label == v.Label, "not a new version"); Must(Digest(Restore(Vault.Scan(s.Skip(1)).Single())) == Digest(src), "contents");
            foreach (var (path, bytes) in kept) File.WriteAllBytes(path, bytes); var mixed = Vault.Scan([s[2], s[3]]); Must(mixed.Count == 2 && mixed.All(m => m.Present == 2 && !m.CanOpen), "old and new were mixed");
            var all = Vault.Scan(s); Must(all.Single(x => x.Id == v.Id) is { Present: 2, CanOpen: false } && all.Single(x => x.Id == n.Id) is { Present: 4 }, "old still opens"); Throws<InvalidOperationException>(() => Vault.NewKey(Vault.Scan(s.Take(3)).Single(x => x.Id == n.Id), s), "with a stick missing");
        });
        test("vault: two vaults share sticks, delete removes one", () => { var s = Sticks(3); var a = Make(Source(5), s, 2); Make(Source(6), s, 2); Must(Vault.Scan(s).Count == 2, "two"); Must(Vault.Delete(a) == 3, "deleted"); Must(Vault.Scan(s).Count == 1, "one"); });
        test("edit: add, replace, remove, move, rename; the rest is untouched", () =>
        {
            var src = Source(3_500_000, 1_200_000, 900_000, 50, 2_000_000, 0); var s = Sticks(4); Make(src, s, 3); var v = Vault.Scan(s).Single(); var oldRoot = Path.GetDirectoryName(Restore(v))!;
            var all = Vault.List(v); var ed = new VaultEdit(v.Label, all); Must(!ed.Dirty && ed.Summary == "No changes yet.", ed.Summary); var files = all.Where(i => !i.IsFolder).ToList(); Must(files.Count >= 3, "need files");
            Entry E(string n) => ed.Entries.Single(e => e.Name == n && !e.Removed); var data = Path.Combine(Base, "editnew"); Directory.CreateDirectory(Path.Combine(data, "Box", "In")); var big = new byte[2_300_000]; new Random(4).NextBytes(big); File.WriteAllBytes(Path.Combine(data, "Box", "In", "big.bin"), big); File.WriteAllText(Path.Combine(data, "Box", "a.txt"), "hello");
            var swap = Path.Combine(data, Path.GetFileName(files[0].Name)); File.WriteAllText(swap, "replaced"); var dir = files[0].Name[..files[0].Name.LastIndexOf('/')];
            ed.Add(Archive.Collect([Path.Combine(data, "Box")]).Items, "", false); var inc = Archive.Collect([swap]).Items; Must(ed.Clashes(inc, dir).Count == 1, "clash"); ed.Add(inc, dir, true);
            ed.Remove([E(files[1].Name)]); ed.Move([E(files[2].Name)], "Box/In"); ed.Label = "New name"; Must(ed is { Added: 2, Replaced: 1, Removed: 1, Moved: 1 }, ed.Summary);
            var (n, warn) = Vault.Edit(v, ed.Label, ed.Final, s); Must(warn == null, warn ?? ""); var now = Vault.Scan(s).Single(); Must(now.Id == n.Id && now.Id != v.Id && now.Label == "New name" && now.K == 3 && now.Present == 4, "new version");
            Must(!now.Common.SequenceEqual(v.Common) && Vault.Check(now, false).Clean, "check"); var outRoot = Path.GetDirectoryName(Restore(now))!; string At(string d, string p) => Path.Combine(d, p);
            var expect = Vault.List(now).Where(i => !i.IsFolder).Select(i => i.Name).ToHashSet(); Must(expect.SetEquals(ed.Final.Where(e => !e.IsFolder).Select(e => e.Name)), "names");
            Must(File.ReadAllBytes(At(outRoot, "Box/In/big.bin")).AsSpan().SequenceEqual(big), "big"); Must(File.ReadAllText(At(outRoot, files[0].Name)) == "replaced", "replaced"); Must(!File.Exists(At(outRoot, files[1].Name)), "removed");
            Must(File.ReadAllBytes(At(outRoot, "Box/In/" + Path.GetFileName(files[2].Name))).AsSpan().SequenceEqual(File.ReadAllBytes(At(oldRoot, files[2].Name))), "moved");
            foreach (var f in files.Skip(3)) Must(File.ReadAllBytes(At(outRoot, f.Name)).AsSpan().SequenceEqual(File.ReadAllBytes(At(oldRoot, f.Name))), f.Name);
        });
        test("edit: every kind of interruption leaves a whole vault", () =>
        {
            foreach (var stop in new[] { 0.01, 0.3, 0.59, 0.61, 0.9 })
            {
                var src = Source(4_000_000); var s = Sticks(3); Make(src, s, 2); var v = Vault.Scan(s).Single(); var ed = new VaultEdit(v.Label, Vault.List(v)); ed.Label = "Second"; var c = new CancellationTokenSource();
                Throws<OperationCanceledException>(() => Vault.Edit(v, "Second", ed.Final, s, new Now(p => { if (p >= stop) c.Cancel(); }), c.Token), "cancel " + stop); var left = Vault.Scan(s).Single(); Must(left.Id == v.Id && left.Present == 3 && Digest(Restore(left)) == Digest(src), "old " + stop);
                Must(s.All(p => Directory.GetFiles(Path.Combine(p.Root, Vault.Folder)).Length == 1), "leftovers " + stop);
            }
            {   // power cut after the new version is complete, before the old one is deleted
                var src = Source(1_000_000); var s = Sticks(3); Make(src, s, 2); var v = Vault.Scan(s).Single(); Throws<ApplicationException>(() => Vault.Edit(v, v.Label, new VaultEdit(v.Label, Vault.List(v)).Final, s, saved: () => throw new ApplicationException()), "cut");
                var both = Vault.Scan(s); Must(both.Count == 2 && both.All(b => Digest(Restore(b)) == Digest(src)), "both open");
            }
            {   // power cut while writing: half-written pieces are ignored, then cleared by the next save
                var src = Source(1_000_000); var s = Sticks(3); Make(src, s, 2); var v = Vault.Scan(s).Single(); File.WriteAllBytes(Path.Combine(s[0].Root, Vault.Folder, "vault-x-1.piece.tmp"), new byte[5000]); Must(Vault.Scan(s).Single().Id == v.Id, "ignored");
                Vault.Edit(v, "Again", new VaultEdit(v.Label, Vault.List(v)).Final, s); Must(s.All(p => Directory.GetFiles(Path.Combine(p.Root, Vault.Folder)).Length == 1), "cleared");
            }
            {   // a stick lost part way
                var src = Source(6_000_000); var s = Sticks(3); Make(src, s, 2); var v = Vault.Scan(s).Single(); bool gone = false;
                try { Vault.Edit(v, "x", new VaultEdit(v.Label, Vault.List(v)).Final, s, new Now(p => { if (p > 0.62 && !gone) { gone = true; foreach (var f in Directory.GetFiles(Path.Combine(s[1].Root, Vault.Folder), "*.tmp")) File.WriteAllText(f, ""); } })); throw new Exception("no error"); } catch (IOException e) { Must(e.Message.Contains("Stick 2"), e.Message); }
                var left = Vault.Scan(s).Single(); Must(left.Id == v.Id && Digest(Restore(left)) == Digest(src), "old");
            }
        });
        test("edit: refuses when a stick is missing or full, or nothing is left", () =>
        {
            var s = Sticks(3); Make(Source(3_000_000), s, 2); var v = Vault.Scan(s).Single(); var f = new VaultEdit(v.Label, Vault.List(v)).Final;
            Throws<InvalidOperationException>(() => Vault.Edit(Vault.Scan(s.Take(2)).Single(), "x", f, s), "missing"); Throws<IOException>(() => Vault.Edit(v, "x", f, s.Take(2).ToList()), "unplugged"); Throws<IOException>(() => Vault.Edit(v, "x", f, s.Select(p => p with { FreeBytes = 1_000_000 }).ToList()), "full"); Throws<InvalidOperationException>(() => Vault.Edit(v, "x", [], s), "empty"); Must(Vault.Scan(s).Single().Id == v.Id, "old kept");
        });
        test("edit: a damaged piece is healed by saving", () => { var src = Source(3_000_000); var s = Sticks(3); Make(src, s, 2); var v = Vault.Scan(s).Single(); Flip(v.Pieces[0].Path, 9000); Vault.Edit(v, v.Label, new VaultEdit(v.Label, Vault.List(v)).Final, s); var n = Vault.Scan(s).Single(); Must(Vault.Check(n, false).Clean && Digest(Restore(n)) == Digest(src), "healed"); });
        test("edit list: undo, put back, clashes and moves", () =>
        {
            SourceItem F(string n) => new(n, "p", 1, DateTime.UtcNow); SourceItem D(string n) => new(n, null, 0, DateTime.UtcNow, true); string Show(VaultEdit x) => string.Join("|", x.Entries.Select(e => (e.Removed ? "-" : e.From == null ? "+" : "") + e.Name));
            var e = new VaultEdit("v", [D("A"), F("A/1.txt"), D("A/B"), F("A/B/2.txt"), F("A b.txt"), F("z.txt")]); var start = Show(e); Must(start == "A|A/1.txt|A/B|A/B/2.txt|A b.txt|z.txt", start); Entry G(string n) => e.Entries.First(x => x.Name == n);
            e.Remove([G("A")]); Must(Show(e) == "-A|-A/1.txt|-A/B|-A/B/2.txt|A b.txt|z.txt" && e.Removed == 2, Show(e)); e.PutBack(G("A/B/2.txt")); Must(Show(e) == "A|-A/1.txt|A/B|A/B/2.txt|A b.txt|z.txt", Show(e)); e.Undo(); e.Undo(); Must(Show(e) == start && !e.Dirty && !e.CanUndo, "undo");
            e.Add([F("Z.TXT")], "", false); Must(Show(e).EndsWith("|+Z (2).TXT|z.txt"), Show(e)); e.Undo(); e.Add([F("Z.TXT")], "", true); Must(e.Replaced == 1 && Show(e).EndsWith("+Z.TXT") && !Show(e).Contains("z.txt"), Show(e)); e.Remove([G("Z.TXT")]); Must(Show(e).EndsWith("-z.txt"), Show(e)); e.PutBack(G("z.txt")); Must(Show(e) == start && !e.Dirty, "back");
            e = new("v", [D("A"), F("A/1.txt"), D("A/B"), F("A/B/2.txt"), F("A b.txt"), F("z.txt")]); Must(!e.CanMove([G("A")], "A/B") && !e.CanMove([G("A")], "A") && !e.CanMove([G("z.txt")], "") && !e.CanMove([G("z.txt")], "A b.txt"), "bad moves"); e.Move([G("A/B"), G("A/B/2.txt")], ""); Must(Show(e) == "A|A/1.txt|A b.txt|B|B/2.txt|z.txt" && e.Moved == 1, Show(e)); e.Undo();
            e.Add([D("A"), F("A/1.txt"), F("A/new.txt"), D("z.txt"), F("z.txt/in.txt")], "", true); Must(Show(e) == "A|+A/1.txt|A/B|A/B/2.txt|+A/new.txt|A b.txt|+z (2).txt|+z (2).txt/in.txt|z.txt", Show(e)); e.Remove([G("A")]); e.Add([F("q")], "A/B", false); Must(e.Entries.Any(x => x.Name == "q"), "into a removed folder");
            var n = new VaultEdit("v", [F("a")]); n.Remove([]); n.Move([n.Entries[0]], ""); Must(!n.CanUndo, "no-ops aren't steps");
        });
        test("public report: names, serials, paths and emails are removed, even old ones", () =>
        {
            var r = new PublicReport(); r.Hide("stick", "Mum's house"); r.Hide("stick", "Desk"); r.Hide("vault", "Tax 2025"); r.Hide("vault", "Tax"); r.Hide("serial", "02000000A000A1B2"); r.Hide("array", "Garden R6");
            var t = r.Clean("Tax 2025: 3 pieces deleted. Desk, mum's house (E:) Desktop\nReading the list for Tax: Could not find 'C:\\Users\\bob smith\\Tax 2025\\p60.pdf' now\nsaved in D:\\My Files\\x y. These\nGarden R6 at \\\\wsl.localhost\\Ubuntu\\mnt\nStick 00A1B2: unlocking 02000000A000A1B2 a.b@c.co.uk /home/bob/x\nsee https://github.com/a/b/issues\nStick 00A1B2 (K:)");
            foreach (var bad in new[] { "Tax", "mum", "bob", "p60", "00A1B2", "Garden", "My Files", "@c", "Ubuntu" }) Must(!t.Contains(bad, StringComparison.OrdinalIgnoreCase), bad + " in " + t);
            Must(t.Contains("Desktop") && t.Contains("(E:)") && t.Contains("https://github.com/a/b/issues") && t.Contains("(K:)") && t.Contains("3 pieces deleted"), t);
            var d = r.Details("- v1", Enumerable.Range(0, 500).Select(i => $"line {i} ```" + new string('é', 60))); var u = r.Address("It broke & burned on Desk", d); var b = Uri.UnescapeDataString(u); Must(u.Length <= PublicReport.MaxUrl && b.Contains("line 0 ") && !b.Contains("line 59 ") && b.Split("```").Length == 3 && b.Contains("burned on [stick 2]"), "size"); Must(r.Address("x", new string('a', 90000)).Length <= PublicReport.MaxUrl, "huge"); Must(PublicReport.Title("The stick would not rejoin. Then more") == "The stick would not rejoin", "title");
        });
        test("hunt: clues readable, message needs enough finds, one port is enough", () =>
        {
            var s = Sticks(5); Vault.Create("Hunt", Vault.Message("The cake is in the oven ✓"), s, 3, true, ["under the stairs", "b", "c", "d", "e"]); var m = new HuntMemory(); var one = m.Merge(Vault.Scan([s[0]])).Single(); Must(one.Pieces[0].Clue == "under the stairs", "clue");
            m.Merge(Vault.Scan([s[1]])); Throws<InvalidOperationException>(() => Vault.ReadMessage(m.Merge([]).Single()), "2 of 3"); m.Merge(Vault.Scan([s[1]])); m.Merge(Vault.Scan([s[4]])); foreach (var p in s) Directory.Delete(p.Root, true); Must(Vault.ReadMessage(m.Merge([]).Single()) == "The cake is in the oven ✓", "message");
        });
        test("health: good stick passes, files untouched, space returned", () => { var p = Sticks(1)[0]; File.WriteAllText(Path.Combine(p.Root, "mine.txt"), "keep"); var r = HealthCheck.Run(p.Root, 40 << 20, true); Must(r.Passed && r.Tested == 32 << 20 && r.WriteMBs > 0 && r.ReadMBs > 0, "result " + r.Tested); Must(Directory.GetFileSystemEntries(p.Root).Length == 1 && File.ReadAllText(Path.Combine(p.Root, "mine.txt")) == "keep", "leftovers"); });
        test("health: corruption and lost data are caught", () => { var p = Sticks(1)[0]; var r = HealthCheck.Run(p.Root, 40 << 20, true, afterWrite: d => { var f = Path.Combine(d, "check-000.bin"); Flip(f, 5_000_000); using var x = new FileStream(f, FileMode.Open); x.SetLength(x.Length - 100); }); Must(!r.Passed && r.BadBlocks == 2, r.BadBlocks + ""); });
        test("health: quick is capped, low space refused, cancel cleans up", () => { var p = Sticks(1)[0]; Must(HealthCheck.Run(p.Root, 1L << 30, false).Tested == HealthCheck.QuickBytes, "cap"); Throws<IOException>(() => HealthCheck.Run(p.Root, 10 << 20, true), "space"); var c = new CancellationTokenSource(); Throws<OperationCanceledException>(() => HealthCheck.Run(p.Root, 60 << 20, true, new Now(x => { if (x > .3) c.Cancel(); }), c.Token), "cancel"); Must(!Directory.EnumerateFileSystemEntries(p.Root).Any(), "leftovers"); });
        test("health: a result survives a restart", () => { var f = Path.Combine(Base, "set.json"); var s = new Settings(f); s.For("A").Health = new HealthResult { Tested = 5, WriteMBs = 2.5 }; s.Save(); Must(new Settings(f).For("A").Health!.WriteMBs == 2.5, "lost"); });
        try { Directory.Delete(Base, true); } catch (IOException) { }
    }
    sealed class Now(Action<double> a) : IProgress<double> { public void Report(double v) => a(v); }
}
