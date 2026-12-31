using System.Buffers.Binary;
using System.Numerics;
using System.Security.Cryptography;
using System.Text;
namespace Sticky.Core;

public sealed record LockedText(byte[] Salt, byte[] Nonce, byte[] Data, byte[] Tag);
public sealed record SealedText(byte[] Sender, byte[] Nonce, byte[] Data, byte[] Tag);

/// <summary>Small, working examples of common cryptography. For learning only: nothing else in the app uses this.</summary>
public static class CryptoLab
{
    // ---- one shared key ----
    static byte[] KeyFrom(string pass, byte[] salt) => Rfc2898DeriveBytes.Pbkdf2(pass, salt, 600_000, HashAlgorithmName.SHA256, 32);
    public static LockedText Lock(string text, string pass)
    {
        var (salt, nonce, data) = (RandomNumberGenerator.GetBytes(16), RandomNumberGenerator.GetBytes(12), Encoding.UTF8.GetBytes(text)); var (made, tag) = (new byte[data.Length], new byte[16]);
        using var a = new AesGcm(KeyFrom(pass, salt), 16); a.Encrypt(nonce, data, made, tag); return new(salt, nonce, made, tag);
    }
    /// <summary>Returns null if the passphrase is wrong or anything was changed. It can't tell which.</summary>
    public static string? Open(LockedText l, string pass) => Decrypt(KeyFrom(pass, l.Salt), l.Nonce, l.Data, l.Tag);
    static string? Decrypt(byte[] key, byte[] nonce, byte[] data, byte[] tag) { var o = new byte[data.Length]; using var a = new AesGcm(key, 16); try { a.Decrypt(nonce, data, tag, o); return Encoding.UTF8.GetString(o); } catch (AuthenticationTagMismatchException) { return null; } }
    public static byte[] FlipBit(byte[] b, int bit) { var c = (byte[])b.Clone(); c[bit / 8] ^= (byte)(1 << bit % 8); return c; }

    // ---- key pairs, on the P-384 curve ----
    public static ECDiffieHellman NewSealPair() => ECDiffieHellman.Create(ECCurve.NamedCurves.nistP384);
    public static ECDsa NewSignPair() => ECDsa.Create(ECCurve.NamedCurves.nistP384);
    /// <summary>Locks text so only the owner of the matching private key can open it. A throwaway key pair is made for each message.</summary>
    public static SealedText Seal(string text, byte[] publicKey)
    {
        using var to = ECDiffieHellman.Create(); to.ImportSubjectPublicKeyInfo(publicKey, out _); using var once = NewSealPair(); var key = once.DeriveKeyFromHash(to.PublicKey, HashAlgorithmName.SHA256);
        var (nonce, data) = (RandomNumberGenerator.GetBytes(12), Encoding.UTF8.GetBytes(text)); var (made, tag) = (new byte[data.Length], new byte[16]); using var a = new AesGcm(key, 16); a.Encrypt(nonce, data, made, tag); return new(once.ExportSubjectPublicKeyInfo(), nonce, made, tag);
    }
    public static string? Unseal(SealedText s, ECDiffieHellman mine) { using var from = ECDiffieHellman.Create(); from.ImportSubjectPublicKeyInfo(s.Sender, out _); return Decrypt(mine.DeriveKeyFromHash(from.PublicKey, HashAlgorithmName.SHA256), s.Nonce, s.Data, s.Tag); }
    public static byte[] Sign(string text, ECDsa mine) => mine.SignData(Encoding.UTF8.GetBytes(text), HashAlgorithmName.SHA384);
    public static bool Check(string text, byte[] signature, ECDsa theirs) => theirs.VerifyData(Encoding.UTF8.GetBytes(text), signature, HashAlgorithmName.SHA384);
    /// <summary>How many shared keys a group needs if every two people have their own.</summary>
    public static int SharedKeys(int people) => people * (people - 1) / 2;

    // ---- six-digit codes (RFC 6238) ----
    public static string Code(byte[] secret, DateTimeOffset at, int digits = 6)
    {
        Span<byte> c = stackalloc byte[8]; BinaryPrimitives.WriteInt64BigEndian(c, at.ToUnixTimeSeconds() / 30); var h = HMACSHA1.HashData(secret, c); int o = h[^1] & 15;
        return ((BinaryPrimitives.ReadInt32BigEndian(h.AsSpan(o)) & int.MaxValue) % (int)Math.Pow(10, digits)).ToString().PadLeft(digits, '0');
    }
    public static bool CodeFits(byte[] secret, string typed, DateTimeOffset now) => new[] { -30, 0, 30 }.Any(s => Code(secret, now.AddSeconds(s)) == typed.Replace(" ", ""));
    public static string Base32(byte[] b) { var s = new StringBuilder(); int bits = 0, v = 0; foreach (var x in b) { v = v << 8 | x; bits += 8; while (bits >= 5) { s.Append("ABCDEFGHIJKLMNOPQRSTUVWXYZ234567"[v >> (bits -= 5) & 31]); v &= (1 << bits) - 1; } } if (bits > 0) s.Append("ABCDEFGHIJKLMNOPQRSTUVWXYZ234567"[v << (5 - bits) & 31]); return s.ToString(); }
}

/// <summary>A tiny ledger. Each block's hash covers the block before it, and must start with a chosen number of zeros.</summary>
public sealed class LedgerLab
{
    public sealed class Block { public string Text = "", Hash = ""; public long Nonce; }
    public readonly List<Block> Blocks = []; public int Zeros;
    public LedgerLab(IEnumerable<string> texts, int zeros) { Zeros = zeros; Blocks.AddRange(texts.Select(t => new Block { Text = t })); Redo(); }
    public string Before(int i) => i == 0 ? new('0', 64) : Blocks[i - 1].Hash;
    static string HashOf(string before, long nonce, string text) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes($"{before}\n{nonce}\n{text}")));
    bool Good(int i) => Blocks[i].Hash == HashOf(Before(i), Blocks[i].Nonce, Blocks[i].Text) && Blocks[i].Hash.StartsWith(new string('0', Zeros));
    /// <summary>The first block that doesn't add up, or -1.</summary>
    public int FirstBad() => Enumerable.Range(0, Blocks.Count).FirstOrDefault(i => !Good(i), -1);
    /// <summary>Works out every hash again from the first bad block. Returns how many tries it took.</summary>
    public long Redo() { long tries = 0; int from = FirstBad(); if (from < 0) return 0; var want = new string('0', Zeros); for (int i = from; i < Blocks.Count; i++) { var b = Blocks[i]; for (b.Nonce = 0; ; b.Nonce++) { tries++; b.Hash = HashOf(Before(i), b.Nonce, b.Text); if (b.Hash.StartsWith(want)) break; } } return tries; }
    public LedgerLab Copy() { var c = new LedgerLab([], Zeros); c.Blocks.AddRange(Blocks.Select(b => new Block { Text = b.Text, Hash = b.Hash, Nonce = b.Nonce })); return c; }
    public string Tip => Blocks[^1].Hash;
}

public sealed record ProofRound(long Sent, int Coin, long Answer, long Left, long Right) { public bool Passed => Left == Right; }

/// <summary>
/// Proving you know a secret without showing it: the Fiat-Shamir square root protocol, with numbers small enough to check by hand.
/// Everyone knows N and V. Only the prover knows Secret, where Secret × Secret leaves V when divided by N.
/// </summary>
public sealed class ProofLab
{
    public const long N = 1009L * 1013; public long Secret { get; } public long V { get; }
    public ProofLab() { do Secret = Pick(); while (Secret < 1000); V = Secret * Secret % N; }
    static long Pick() { long r; do r = RandomNumberGenerator.GetInt32(2, (int)N); while (BigInteger.GreatestCommonDivisor(r, N) != 1); return r; }
    ProofRound Judge(long sent, int coin, long answer) => new(sent, coin, answer, answer * answer % N, coin == 0 ? sent : sent * V % N);
    /// <summary>Someone who knows the secret can answer either question.</summary>
    public ProofRound Honest() { long r = Pick(), sent = r * r % N; int coin = RandomNumberGenerator.GetInt32(2); return Judge(sent, coin, coin == 0 ? r : r * Secret % N); }
    /// <summary>A bluffer has to guess the question first and prepare for only that one.</summary>
    public ProofRound Bluff()
    {
        int guess = RandomNumberGenerator.GetInt32(2); long y = Pick(), sent = guess == 0 ? y * y % N : y * y % N * (long)Inverse(V) % N; int coin = RandomNumberGenerator.GetInt32(2); return Judge(sent, coin, y);
    }
    static BigInteger Inverse(long a) => BigInteger.ModPow(a, 1008 * 1012 - 1, N);
}
