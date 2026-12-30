using System.Security.Cryptography;
namespace Sticky.Core;

/// <summary>Arithmetic in GF(2^8), polynomial 0x11D. Used to split keys and to rebuild missing pieces.</summary>
public static class Gf
{
    static readonly byte[] Exp = new byte[512], Log = new byte[256];
    static readonly byte[][] Rows = new byte[256][];
    static Gf()
    {
        int x = 1;
        for (int i = 0; i < 255; i++) { Exp[i] = Exp[i + 255] = (byte)x; Log[x] = (byte)i; x <<= 1; if (x > 255) x ^= 0x11D; }
        for (int a = 0; a < 256; a++) { Rows[a] = new byte[256]; for (int b = 0; b < 256; b++) Rows[a][b] = Mul((byte)a, (byte)b); }
    }
    public static byte Mul(byte a, byte b) => a == 0 || b == 0 ? (byte)0 : Exp[Log[a] + Log[b]];
    public static byte Inv(byte a) => a == 0 ? throw new DivideByZeroException() : Exp[255 - Log[a]];
    /// <summary>dst ^= c * src</summary>
    public static void MulAdd(byte c, ReadOnlySpan<byte> src, Span<byte> dst)
    {
        if (c == 0) return;
        var row = Rows[c];
        for (int i = 0; i < src.Length; i++) dst[i] ^= row[src[i]];
    }
}

/// <summary>Shamir's secret sharing. Fewer than k shares say nothing about the secret.</summary>
public static class Shamir
{
    public static byte[][] Split(byte[] secret, int k, int n)
    {
        var shares = Enumerable.Range(0, n).Select(_ => new byte[secret.Length]).ToArray();
        var coef = new byte[k];
        for (int b = 0; b < secret.Length; b++)
        {
            RandomNumberGenerator.Fill(coef); coef[0] = secret[b];
            for (int s = 0; s < n; s++) { byte y = 0; for (int j = k - 1; j >= 0; j--) y = (byte)(Gf.Mul(y, (byte)(s + 1)) ^ coef[j]); shares[s][b] = y; }
        }
        CryptographicOperations.ZeroMemory(coef);
        return shares;
    }
    /// <summary>The value at x: 0 gives the secret, 1..n gives that numbered share.</summary>
    public static byte[] At(int x, IReadOnlyList<(int Index, byte[] Share)> k)
    {
        var r = new byte[k[0].Share.Length];
        foreach (var (xi, y) in k)
        {
            byte num = 1, den = 1;
            foreach (var (xj, _) in k) if (xj != xi) { num = Gf.Mul(num, (byte)(x ^ xj)); den = Gf.Mul(den, (byte)(xi ^ xj)); }
            Gf.MulAdd(Gf.Mul(num, Gf.Inv(den)), y, r);
        }
        return r;
    }
}

/// <summary>Reed-Solomon erasure code: k data shards plus n-k parity shards; any k rebuild the rest.</summary>
public sealed class Erasure(int k, int n)
{
    // Identity on top, Cauchy matrix below, so every choice of k rows can be inverted.
    byte Coef(int row, int col) => row < k ? (byte)(row == col ? 1 : 0) : Gf.Inv((byte)(row ^ col));

    public void Encode(byte[][] shards)
    {
        for (int r = k; r < n; r++) { Array.Clear(shards[r]); for (int c = 0; c < k; c++) Gf.MulAdd(Coef(r, c), shards[c], shards[r]); }
    }
    /// <summary>Fills in every shard not marked good. Returns false if fewer than k are good.</summary>
    public bool Rebuild(byte[][] shards, bool[] good, bool parityToo)
    {
        var have = Enumerable.Range(0, n).Where(i => good[i]).Take(k).ToArray();
        if (have.Length < k) return false;
        if (Enumerable.Range(0, k).Any(i => !good[i]))
        {
            var m = new byte[k, 2 * k];
            for (int r = 0; r < k; r++) { for (int c = 0; c < k; c++) m[r, c] = Coef(have[r], c); m[r, k + r] = 1; }
            for (int c = 0; c < k; c++)
            {
                int p = c; while (m[p, c] == 0) p++;
                if (p != c) for (int j = 0; j < 2 * k; j++) (m[p, j], m[c, j]) = (m[c, j], m[p, j]);
                byte inv = Gf.Inv(m[c, c]); for (int j = 0; j < 2 * k; j++) m[c, j] = Gf.Mul(m[c, j], inv);
                for (int r = 0; r < k; r++) if (r != c && m[r, c] is var f && f != 0) for (int j = 0; j < 2 * k; j++) m[r, j] ^= Gf.Mul(f, m[c, j]);
            }
            for (int d = 0; d < k; d++) if (!good[d]) { Array.Clear(shards[d]); for (int j = 0; j < k; j++) Gf.MulAdd(m[d, k + j], shards[have[j]], shards[d]); }
        }
        if (parityToo) for (int r = k; r < n; r++) if (!good[r]) { Array.Clear(shards[r]); for (int c = 0; c < k; c++) Gf.MulAdd(Coef(r, c), shards[c], shards[r]); }
        return true;
    }
}
