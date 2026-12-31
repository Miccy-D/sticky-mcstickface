using System.Security.Cryptography;
using Sticky.Core;
static class HashLabTests
{
    static void Must(bool b, string m) { if (!b) throw new Exception(m); }
    public static void Run(Action<string, Action> test)
    {
        test("hash lab: a small change flips about half the bits", () => { Must(HashLab.Differ([0xFF, 0], [0, 1]) == 9, "count"); Must(HashLab.Differ(HashLab.Sha256("a"), HashLab.Sha256("a")) == 0, "same"); var avg = Enumerable.Range(0, 2000).Average(i => HashLab.Differ(HashLab.Sha256("x" + i), HashLab.Sha256("y" + i))); Must(avg is > 126 and < 130, "average " + avg); });
        test("hash lab: collisions found in a shortened hash are real", () => { foreach (int bits in new[] { 8, 13, 16, 24, 32 }) { var c = HashLab.Find(bits); var (a, b) = (Convert.FromHexString(c.HashA), Convert.FromHexString(c.HashB)); Must(c.A != c.B && !a.SequenceEqual(b) && HashLab.Sha256(c.A).SequenceEqual(a) && HashLab.Sha256(c.B).SequenceEqual(b), "not two messages"); for (int i = 0; i < bits; i++) Must((a[i / 8] >> 7 - i % 8 & 1) == (b[i / 8] >> 7 - i % 8 & 1), $"bit {i} of {bits}"); } });
        test("hash lab: the average number of tries follows the birthday sum", () => { var avg = Enumerable.Range(0, 400).Average(i => HashLab.Find(16, $"run {i} note ").Tries); Must(Math.Abs(avg / HashLab.Expected(16) - 1) < 0.15, $"{avg} against {HashLab.Expected(16)}"); });
        test("hash lab: the MD5 pair differs, collides in MD5 and not in SHA-256", () => { var (a, b) = HashLab.Md5Pair(); Must(!a.SequenceEqual(b) && MD5.HashData(a).SequenceEqual(MD5.HashData(b)) && !SHA256.HashData(a).SequenceEqual(SHA256.HashData(b)), "pair"); });
    }
}
