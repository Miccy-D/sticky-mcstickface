using System.Buffers.Binary;
using System.Diagnostics;
using System.Security.Cryptography;
namespace Sticky.Core;

public sealed class HealthResult
{
    public DateTime When { get; set; } public bool Full { get; set; } public long Tested { get; set; }
    public double WriteMBs { get; set; } public double ReadMBs { get; set; } public long BadBlocks { get; set; } public string Error { get; set; } = "";
    public bool Passed => BadBlocks == 0 && Error == "";
}

/// <summary>Fills free space with a pattern and reads it back from the device. Existing files are never opened or changed.</summary>
public static class HealthCheck
{
    public const string Folder = "StickyHealthCheck"; public const long QuickBytes = 128L << 20;
    const int Block = 1 << 20; const long PerFile = 256, Reserve = 8L << 20, Minimum = 16L << 20;

    static void Pattern(byte[] b, ulong seed, long block)
    {
        ulong x = seed ^ (ulong)block * 0x9E3779B97F4A7C15;
        for (int i = 0; i < b.Length; i += 8) { x += 0x9E3779B97F4A7C15; ulong z = x; z = (z ^ z >> 30) * 0xBF58476D1CE4E5B9; z = (z ^ z >> 27) * 0x94D049BB133111EB; BinaryPrimitives.WriteUInt64LittleEndian(b.AsSpan(i), z ^ z >> 31); }
    }
    static string FileFor(string dir, long block) => Path.Combine(dir, $"check-{block / PerFile:000}.bin");
    static bool IsFull(IOException e) => (e.HResult & 0xFFFF) is 112 or 39 or 28;

    public static HealthResult Run(string root, long free, bool full, IProgress<double>? progress = null, CancellationToken ct = default, Action<string>? afterWrite = null)
    {
        var dir = Path.Combine(root, Folder); free += Clean(dir);
        long blocks = (free - Reserve) / Block; if (!full) blocks = Math.Min(blocks, QuickBytes / Block);
        if (blocks * Block < Minimum) throw new IOException("There isn't enough free space to test. At least 24 MB is needed.");
        var r = new HealthResult { When = DateTime.UtcNow, Full = full }; var seed = BitConverter.ToUInt64(RandomNumberGenerator.GetBytes(8)); var want = new byte[Block]; var got = new byte[Block];
        long written = 0;
        try
        {
            Directory.CreateDirectory(dir); var sw = new Stopwatch(); FileStream? f = null;
            try
            {
                for (long b = 0; b < blocks; b++)
                {
                    ct.ThrowIfCancellationRequested(); Pattern(want, seed, b); sw.Start();
                    if (b % PerFile == 0) { f?.Flush(true); f?.Dispose(); f = null; f = new FileStream(FileFor(dir, b), FileMode.Create, FileAccess.Write, FileShare.Read, 1, FileOptions.WriteThrough); }
                    f!.Write(want); sw.Stop(); written++; progress?.Report(0.5 * written / blocks);
                }
                sw.Start(); f?.Flush(true); sw.Stop();
            }
            catch (IOException e) when (IsFull(e) && written * Block >= Minimum) { sw.Stop(); }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException) { Gone(root); r.Error = "It stopped accepting data: " + e.Message; }
            finally { try { f?.Dispose(); } catch (IOException) { } }
            if (sw.Elapsed.TotalSeconds > 0) r.WriteMBs = written / sw.Elapsed.TotalSeconds * Block / 1e6;
            afterWrite?.Invoke(dir);

            sw.Reset(); RawReader? rr = null; int inARow = 0;
            try
            {
                for (long b = 0; b < written; b++)
                {
                    ct.ThrowIfCancellationRequested(); Pattern(want, seed, b); bool ok = false; sw.Start();
                    try { if (b % PerFile == 0 || rr == null) { rr?.Dispose(); rr = null; rr = new RawReader(FileFor(dir, b)); } ok = rr.ReadAt(b % PerFile * Block, got) == Block; inARow = 0; }
                    catch (Exception e) when (e is IOException or UnauthorizedAccessException) { Gone(root); if (++inARow >= 8) { r.BadBlocks++; r.Error = "It stopped responding: " + e.Message; break; } }
                    sw.Stop();
                    if (!ok || !want.AsSpan().SequenceEqual(got)) r.BadBlocks++;
                    r.Tested += Block; progress?.Report(0.5 + 0.5 * (b + 1) / written);
                }
            }
            finally { sw.Stop(); rr?.Dispose(); }
            if (sw.Elapsed.TotalSeconds > 0) r.ReadMBs = r.Tested / 1e6 / sw.Elapsed.TotalSeconds;
            return r;
        }
        finally { Clean(dir); }
    }
    static void Gone(string root) { if (!Directory.Exists(root)) throw new IOException("The stick was unplugged or locked, so the check stopped."); }

    /// <summary>Removes this tool's own test files, including any left by an interrupted check. Returns the bytes freed.</summary>
    static long Clean(string dir)
    {
        long freed = 0;
        try
        {
            if (!Directory.Exists(dir)) return 0;
            foreach (var f in Directory.GetFiles(dir, "check-*.bin")) { long n = new FileInfo(f).Length; File.Delete(f); freed += n; }
            if (!Directory.EnumerateFileSystemEntries(dir).Any()) Directory.Delete(dir);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
        return freed;
    }
}
