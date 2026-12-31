using System.Text;
using Sticky.Core;
static class RecordTests
{
    static void Must(bool b, string m) { if (!b) throw new Exception(m); }
    static void Throws<T>(Action a, string m) where T : Exception { try { a(); } catch (T) { return; } throw new Exception("expected an error: " + m); }
    public static void Run(Action<string, Action> test)
    {
        var d = Directory.CreateTempSubdirectory("rec").FullName; int n = 0; string New() => Path.Combine(d, $"r{++n}{RecordBook.Extension}");
        List<Place> Sticks(int c) => Enumerable.Range(1, c).Select(i => new Place("k" + i, "S" + i, Directory.CreateDirectory(Path.Combine(d, $"p{n}-{i}-{Guid.NewGuid():N}")).FullName, 1L << 30)).ToList();
        string Five() { var p = New(); for (int i = 1; i <= 5; i++) RecordBook.Add(p, new() { Action = i == 1 ? "Deposit" : "Note", By = "Ann", Note = "line\none \"é\" " + i, Files = i == 1 ? [new("a.txt", 1, new('a', 64))] : null }); return p; }
        test("record: entries read back, and a kept fingerprint finds its entry", () =>
        {
            var p = Five(); var r = RecordBook.Read(p); Must(r is { Trouble: null, Entries.Count: 5 } && r.Entries[4].Note == "line\none \"é\" 5" && r.Entries.Select(e => e.Number).SequenceEqual([1, 2, 3, 4, 5]), "read"); Must(RecordBook.LastDeposit(r)!.Number == 1, "deposit");
            Must(RecordBook.Find(r, RecordBook.Spaced(r.Hashes[2]).ToUpperInvariant()) == 3 && RecordBook.Find(r, new('b', 64)) == 0 && RecordBook.Find(r, "abc") == 0, "find"); Must(RecordBook.Readable(r, "X").Contains(r.Fingerprint) && !File.Exists(p + ".tmp"), "readable");
        });
        test("record: any single changed byte is caught, and good entries before it are kept", () =>
        {
            var p = Five(); var b = File.ReadAllBytes(p); var r = RecordBook.Read(p); for (int i = 0; i < b.Length; i++) { var c = (byte[])b.Clone(); c[i] ^= 1; RecordRead? x = null; try { x = RecordBook.Parse(new UTF8Encoding(false, true).GetString(c)); } catch (Exception e) when (e is InvalidDataException or DecoderFallbackException) { } Must(x == null || x.Trouble != null && x.Hashes.SequenceEqual(r.Hashes.Take(x.Hashes.Count)), "missed byte " + i); }
        });
        test("record: removed, swapped, repeated or added lines are caught, and nothing is added to a bad record", () =>
        {
            var p = Five(); var l = File.ReadAllText(p).Split('\n').ToList(); void Bad(Action<List<string>> change, string m) { var c = l.ToList(); change(c); Must(RecordBook.Parse(string.Join("\n", c)).Trouble != null, m); }
            Bad(c => c.RemoveAt(3), "removed"); Bad(c => (c[2], c[3]) = (c[3], c[2]), "swapped"); Bad(c => c.Insert(3, c[3]), "repeated"); Bad(c => c.RemoveAt(1), "first removed"); Bad(c => c.Insert(6, "x"), "junk"); Bad(c => c.RemoveAt(6), "no ending");
            File.WriteAllText(p, string.Join("\n", l).Replace("Ann", "Bob")); var was = File.ReadAllText(p); Throws<InvalidDataException>(() => RecordBook.Add(p, new() { Action = "Note" }), "added to a bad one"); Must(File.ReadAllText(p) == was, "touched");
            var q = Five(); var seen = RecordBook.Read(q).Fingerprint; RecordBook.Add(q, new() { Action = "Note" }, seen); Throws<IOException>(() => RecordBook.Add(q, new() { Action = "Note" }, seen), "changed underneath"); File.WriteAllText(q, "hello"); Throws<InvalidDataException>(() => RecordBook.Read(q), "not a record");
        });
        test("record: sticks catch a rewritten or shortened record, and keep only hashes", () =>
        {
            var p = Five(); var s = Sticks(3); var r = RecordBook.Read(p); Must(Witness.Keep(r, s).Count == 0, "keep"); var r6 = RecordBook.Add(p, new() { Action = "Note" }); Must(Witness.Keep(r6, s.Take(2)).Count == 0, "keep 6"); WitnessReport C(RecordRead x) => Witness.Check(x, Witness.Read(s));
            Must(C(r6) is { Bad: false, Agree.Count: 3, Other.Count: 0 }, "agree"); Must(C(r) is { Bad: true, Ahead.Count: 2, Agree.Count: 1 }, "two entries cut off");
            // The same first entry, then a different history with every hash worked out again.
            var forged = New(); File.WriteAllText(forged, string.Join("\n", File.ReadAllText(p).Split('\n').Take(2)) + "\n"); RecordRead f = RecordBook.Read(forged); for (int i = 0; i < 5; i++) f = RecordBook.Add(forged, new() { Action = "Note", Note = "nothing happened" });
            Must(f.Trouble == null && C(f) is { Conflict.Count: 3 }, "forgery missed"); var before = s.Select(x => File.ReadAllText(Directory.GetFiles(Path.Combine(x.Root, Witness.Folder)).Single())).ToList(); Must(Witness.Keep(f, s).Count == 3, "vouched for a forgery"); Must(before.SequenceEqual(s.Select(x => File.ReadAllText(Directory.GetFiles(Path.Combine(x.Root, Witness.Folder)).Single()))), "evidence changed");
            Must(C(RecordBook.Read(Five())) is { Bad: false, Agree.Count: 0, Other.Count: 3 }, "unknown record"); Must(before.All(t => !t.Contains("Ann") && !t.Contains("a.txt")), "more than hashes");
            File.WriteAllText(Directory.GetFiles(Path.Combine(s[0].Root, Witness.Folder)).Single(), "junk"); var bad = new List<string>(); Must(Witness.Read(s, bad).Count == 2 && bad.Count == 1, "damaged one not named");
        });
        test("record: vault contents are hashed without writing them out, and changes are named", () =>
        {
            var src = Directory.CreateDirectory(Path.Combine(d, "code")).FullName; File.WriteAllText(Path.Combine(src, "a.txt"), "abc"); File.WriteAllText(Path.Combine(src, "empty"), ""); File.WriteAllBytes(Path.Combine(src, "big"), new byte[3_000_000]); Directory.CreateDirectory(Path.Combine(src, "none"));
            var s = Sticks(3); var v = Vault.Create("Code", Archive.Collect([src]).Items, s, 2); var h = Vault.Hashes(v); Must(h.Count == 3 && h.Single(x => x.Name == "code/a.txt").Sha256 == "ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad" && h.Single(x => x.Name == "code/empty").Sha256.StartsWith("e3b0c442"), "hashes");
            Must(h.Single(x => x.Name == "code/big").Sha256 == Convert.ToHexStringLower(System.Security.Cryptography.SHA256.HashData(new byte[3_000_000])), "big"); var (k, _) = Vault.NewKey(v, s); var again = Vault.Hashes(Vault.Scan(s.Take(2)).Single()); Must(RecordBook.Compare(h, again).Count == 0 && RecordBook.ContentsOf(h) == RecordBook.ContentsOf(again), "same after a key change");
            var diff = RecordBook.Compare(h, again.Where(x => x.Name != "code/empty").Select(x => x.Name == "code/a.txt" ? x with { Sha256 = new('0', 64) } : x).Append(new("new", 1, new('1', 64)))); Must(diff.SequenceEqual(["Missing: code/empty", "Changed: code/a.txt", "Added: new"]), string.Join("|", diff));
        });
        Directory.Delete(d, true);
    }
}
