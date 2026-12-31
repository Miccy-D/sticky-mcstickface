using System.Text;
using Sticky.Core;
static class CryptoLabTests
{
    static void Must(bool b, string m) { if (!b) throw new Exception(m); }
    public static void Run(Action<string, Action> test)
    {
        test("crypto lab: one key locks and opens; a wrong one, or one changed bit, is refused", () => { var a = CryptoLab.Lock("Meet at é", "right"); var b = CryptoLab.Lock("Meet at é", "right"); Must(CryptoLab.Open(a, "right") == "Meet at é" && CryptoLab.Open(a, "Right") == null, "open"); Must(!a.Data.SequenceEqual(b.Data), "same text looked the same"); foreach (int bit in new[] { 0, 9, 41 }) Must(CryptoLab.Open(a with { Data = CryptoLab.FlipBit(a.Data, bit) }, "right") == null, "bit"); Must(CryptoLab.Open(a with { Tag = CryptoLab.FlipBit(a.Tag, 3) }, "right") == null, "tag"); });
        test("crypto lab: only the matching private key opens; signatures catch changes and other people", () =>
        {
            using var ann = CryptoLab.NewSealPair(); using var ben = CryptoLab.NewSealPair(); var s = CryptoLab.Seal("hello", ann.ExportSubjectPublicKeyInfo()); Must(CryptoLab.Unseal(s, ann) == "hello" && CryptoLab.Unseal(s, ben) == null && ann.KeySize == 384, "seal");
            using var a = CryptoLab.NewSignPair(); using var b = CryptoLab.NewSignPair(); var g = CryptoLab.Sign("I agree", a); Must(CryptoLab.Check("I agree", g, a) && !CryptoLab.Check("I agree.", g, a) && !CryptoLab.Check("I agree", g, b), "sign"); Must(CryptoLab.SharedKeys(2) == 1 && CryptoLab.SharedKeys(100) == 4950, "keys");
        });
        test("crypto lab: six-digit codes match the published examples", () =>
        {
            var k = Encoding.ASCII.GetBytes("12345678901234567890"); foreach (var (t, c) in new[] { (59L, "94287082"), (1111111109L, "07081804"), (1111111111L, "14050471"), (1234567890L, "89005924"), (2000000000L, "69279037"), (20000000000L, "65353130") }) Must(CryptoLab.Code(k, DateTimeOffset.FromUnixTimeSeconds(t), 8) == c, t.ToString());
            Must(CryptoLab.Base32(k) == "GEZDGNBVGY3TQOJQGEZDGNBVGY3TQOJQ" && CryptoLab.Base32(Encoding.ASCII.GetBytes("foob")) == "MZXW6YQ", "base32"); var now = DateTimeOffset.FromUnixTimeSeconds(1000000); Must(CryptoLab.CodeFits(k, CryptoLab.Code(k, now.AddSeconds(-30)), now) && !CryptoLab.CodeFits(k, CryptoLab.Code(k, now.AddSeconds(-120)), now), "window");
        });
        test("crypto lab: a ledger shows where it was changed, and other copies catch a rewrite", () =>
        {
            foreach (int z in new[] { 0, 3 }) { var a = new LedgerLab(["one", "two", "three", "four"], z); var other = a.Copy(); Must(a.FirstBad() == -1 && other.Tip == a.Tip && a.Blocks.All(b => b.Hash.StartsWith(new string('0', z))), "made"); a.Blocks[1].Text = "2"; Must(a.FirstBad() == 1 && other.FirstBad() == -1, "found"); Must(a.Redo() >= 3 && a.FirstBad() == -1 && a.Tip != other.Tip && a.Blocks[0].Hash == other.Blocks[0].Hash, "rewrite"); }
        });
        test("crypto lab: someone who knows always passes, a bluffer about half the time", () =>
        {
            var p = new ProofLab(); Must(p.Secret * p.Secret % ProofLab.N == p.V, "secret"); Must(Enumerable.Range(0, 2000).All(_ => p.Honest().Passed), "honest failed"); double luck = Enumerable.Range(0, 6000).Count(_ => p.Bluff().Passed) / 6000.0; Must(luck is > 0.46 and < 0.54, "luck " + luck);
            var coins = Enumerable.Range(0, 2000).Average(_ => p.Honest().Coin); Must(coins is > 0.44 and < 0.56, "coin");
        });
    }
}
