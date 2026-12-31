using System.Numerics;
using System.Security.Cryptography;
using System.Text;
namespace Sticky.Core;

public sealed record Collision(string A, string B, int Bits, long Tries, string HashA, string HashB);

/// <summary>Small demonstrations of how hashes behave. For learning only: nothing else in the app uses this.</summary>
public static class HashLab
{
    public static byte[] Sha256(string text) => SHA256.HashData(Encoding.UTF8.GetBytes(text));
    public static int Differ(byte[] a, byte[] b) => a.Zip(b).Sum(x => BitOperations.PopCount((uint)(x.First ^ x.Second)));

    /// <summary>Hashes numbered notes until two share the first bits of their SHA-256. A hash cut that short is easy to collide; the whole one isn't.</summary>
    public static Collision Find(int bits, string start = "Note ", CancellationToken ct = default)
    {
        if (bits is < 8 or > 40) throw new ArgumentOutOfRangeException(nameof(bits));
        var seen = new Dictionary<ulong, int>(); Span<byte> h = stackalloc byte[32];
        for (int i = 1; ; i++)
        {
            if ((i & 4095) == 0) ct.ThrowIfCancellationRequested();
            SHA256.HashData(Encoding.UTF8.GetBytes(start + i), h); ulong k = System.Buffers.Binary.BinaryPrimitives.ReadUInt64BigEndian(h) >> (64 - bits);
            if (seen.TryGetValue(k, out int was)) return new(start + was, start + i, bits, i, Convert.ToHexStringLower(Sha256(start + was)), Convert.ToHexStringLower(h)); seen[k] = i;
        }
    }
    /// <summary>About how many tries a collision takes, on average: the birthday sum.</summary>
    public static double Expected(int bits) => Math.Sqrt(Math.PI / 2 * Math.Pow(2, bits));

    /// <summary>Two different 128-byte blocks with the same MD5, published by Xiaoyun Wang and colleagues.</summary>
    public static (byte[] A, byte[] B) Md5Pair()
    {
        var a = Convert.FromHexString("d131dd02c5e6eec4693d9a0698aff95c2fcab58712467eab4004583eb8fb7f8955ad340609f4b30283e488832571415a085125e8f7cdc99fd91dbdf280373c5bd8823e3156348f5bae6dacd436c919c6dd53e2b487da03fd02396306d248cda0e99f33420f577ee8ce54b67080a80d1ec69821bcb6a8839396f9652b6ff72a70");
        var b = (byte[])a.Clone(); foreach (int i in new[] { 19, 45, 59, 83, 109, 123 }) b[i] ^= 0x80; return (a, b);
    }
}
