using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;
namespace Sticky.Core;

/// <summary>An unlocked stick that can hold a piece.</summary>
public sealed record Place(string Key, string Name, string Root, long FreeBytes);

public sealed class Piece
{
    public required int Index; public required byte[] Share; public required string Clue; public required int DataStart;
    public required Place Place; public required string Path; public byte[]? Memory;
}

public sealed class VaultInfo
{
    public required Guid Id; public required string Label; public required bool IsHunt; public required int K, N;
    public required DateTime Created; public required long Length; public required byte[] Common, Check;
    public List<Piece> Pieces = new();
    public int Present => Pieces.Select(p => p.Index).Distinct().Count();
    public bool CanOpen => Present >= K;
    public IEnumerable<int> Missing => Enumerable.Range(1, N).Except(Pieces.Select(p => p.Index));
}

public sealed record PieceReport(int Index, string Stick, long BadBlocks, bool Died);
public sealed record VaultReport(List<PieceReport> Pieces, long Fixed) { public bool Clean => Pieces.All(p => p.BadBlocks == 0 && !p.Died); }

/// <summary>
/// A scattered vault, format 1. One file per stick:
///   header  magic, vault id, k, n, sizes, label, key check | piece number, key share, clue | SHA-256 of the header
///   blocks  one shard of each encrypted 1 MiB block, each followed by a 16-byte keyed tag
/// The data is AES-256-GCM under a random key used for this vault only. The key is split with Shamir's scheme and
/// the ciphertext with Reed-Solomon, both k-of-n. The label, clues and sizes are readable by anyone who can open a stick.
/// </summary>
public static class Vault
{
    public const string Folder = "StickyVault"; public const int MaxPieces = 16, MaxLabel = 60, MaxClue = 500, MaxMessage = 20000;
    const int Block = 1 << 20, Tag = 16, MaxHeader = 8192;
    static readonly byte[] Magic = "STKYVLT1"u8.ToArray();

    static int ShardSize(long length, long block, int k) => (int)((Math.Min(Block, length - block * Block) + Tag + k - 1) / k);
    static long Blocks(long length) => (length + Block - 1) / Block;
    static long Offset(int start, long block, int k) => start + block * ((Block + Tag + k - 1) / k + Tag);
    public static long PieceSize(long length, int k) { long b = Blocks(length); return MaxHeader + Offset(0, b - 1, k) + ShardSize(length, b - 1, k) + Tag; }
    static string FileName(Guid id, int index, bool hunt) => $"{(hunt ? "hunt" : "vault")}-{id:N}-{index}.piece";

    // ---- headers ----
    static byte[] MakeCommon(Guid id, bool hunt, int k, int n, DateTime created, long length, string label)
    {
        var m = new MemoryStream(); var w = new BinaryWriter(m);
        w.Write(Magic); w.Write(id.ToByteArray()); w.Write((byte)(hunt ? 1 : 0)); w.Write((byte)k); w.Write((byte)n); w.Write(created.Ticks); w.Write(length);
        var l = Encoding.UTF8.GetBytes(label); w.Write((ushort)l.Length); w.Write(l); return m.ToArray();
    }
    static byte[] MakeHeader(byte[] common, byte[] check, int index, byte[] share, string clue)
    {
        var m = new MemoryStream(); var w = new BinaryWriter(m); var c = Encoding.UTF8.GetBytes(clue);
        w.Write((ushort)common.Length); w.Write(common); w.Write(check); w.Write((byte)index); w.Write(share); w.Write((ushort)c.Length); w.Write(c);
        w.Write(SHA256.HashData(m.ToArray())); return m.ToArray();
    }
    static (VaultInfo Vault, Piece Piece)? Parse(ReadOnlySpan<byte> h, Place place, string path)
    {
        try
        {
            int cl = BinaryPrimitives.ReadUInt16LittleEndian(h); var common = h.Slice(2, cl).ToArray(); int p = 2 + cl;
            var check = h.Slice(p, 32).ToArray(); p += 32; int index = h[p++]; var share = h.Slice(p, 32).ToArray(); p += 32;
            int cn = BinaryPrimitives.ReadUInt16LittleEndian(h[p..]); var clue = Encoding.UTF8.GetString(h.Slice(p + 2, cn)); p += 2 + cn;
            if (!SHA256.HashData(h[..p]).AsSpan().SequenceEqual(h.Slice(p, 32)) || !common.AsSpan(0, 8).SequenceEqual(Magic)) return null;
            var r = new BinaryReader(new MemoryStream(common)); r.ReadBytes(8); var id = new Guid(r.ReadBytes(16));
            bool hunt = r.ReadByte() == 1; int k = r.ReadByte(), n = r.ReadByte(); long ticks = r.ReadInt64(), length = r.ReadInt64(); var label = Encoding.UTF8.GetString(r.ReadBytes(r.ReadUInt16()));
            if (k < 2 || n < k || n > MaxPieces || index < 1 || index > n || length < 1 || length > 1L << 50) return null;
            return (new VaultInfo { Id = id, Label = label, IsHunt = hunt, K = k, N = n, Created = new DateTime(ticks, DateTimeKind.Utc), Length = length, Common = common, Check = check },
                    new Piece { Index = index, Share = share, Clue = clue, DataStart = p + 32, Place = place, Path = path });
        }
        catch (Exception e) when (e is ArgumentException or EndOfStreamException) { return null; }
    }

    /// <summary>Finds vault pieces. Unreadable ones are listed in <paramref name="problems"/>, not silently dropped.</summary>
    public static List<VaultInfo> Scan(IEnumerable<Place> places, List<string>? problems = null)
    {
        var found = new List<(VaultInfo, Piece)>();
        foreach (var place in places)
        {
            try
            {
                // Directory.Exists says "no" when a stick can't be read at all, so list the stick itself: that reports an error instead.
                var dir = Directory.GetDirectories(place.Root).FirstOrDefault(d => Path.GetFileName(d).Equals(Folder, StringComparison.OrdinalIgnoreCase)); if (dir == null) continue;
                foreach (var path in Directory.GetFiles(dir, "*.piece"))
                {
                    byte[] h = new byte[MaxHeader]; int n;
                    try { using var f = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete); n = f.ReadAtLeast(h, h.Length, false); }
                    catch (IOException) { n = 0; }
                    if (Parse(h.AsSpan(0, n), place, path) is not { } x) { problems?.Add($"{place.Name} holds a vault piece that can't be read."); continue; }
                    if (x.Vault.IsHunt && new FileInfo(path).Length <= Block) x.Piece.Memory = File.ReadAllBytes(path);
                    found.Add(x);
                }
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException) { problems?.Add($"{place.Name} could not be read: {e.Message}"); }
        }
        return Group(found);
    }
    /// <summary>Combines separate scans, so one slow stick can't hold up the rest.</summary>
    public static List<VaultInfo> Merge(IEnumerable<VaultInfo> parts) => Group(parts.SelectMany(v => v.Pieces.Select(p => (v, p))).ToList());
    public static string Identity(VaultInfo v) => Convert.ToHexString(v.Common) + Convert.ToHexString(v.Check);
    public static VaultInfo WithoutPieces(VaultInfo v) => new() { Id = v.Id, Label = v.Label, IsHunt = v.IsHunt, K = v.K, N = v.N, Created = v.Created, Length = v.Length, Common = v.Common, Check = v.Check };
    static List<VaultInfo> Group(IEnumerable<(VaultInfo V, Piece P)> found) => found.GroupBy(x => Convert.ToHexString(x.V.Common) + Convert.ToHexString(x.V.Check))
        .Select(g => { var v = g.First().V; v.Pieces = g.Select(x => x.P).OrderBy(p => p.Index).ToList(); return v; }).OrderBy(v => v.Label, StringComparer.CurrentCultureIgnoreCase).ThenBy(v => v.Id).ToList();

    // ---- keys ----
    static byte[] Derive(byte[] key, string use) => HKDF.DeriveKey(HashAlgorithmName.SHA256, key, 32, null, Encoding.ASCII.GetBytes("sticky-vault-1 " + use));
    static byte[] KeyCheck(byte[] key, byte[] common) => HMACSHA256.HashData(Derive(key, "check"), common);

    sealed class Keys : IDisposable
    {
        public readonly AesGcm Data; readonly byte[] _tag; readonly byte[] _bind;
        public Keys(byte[] key, byte[] common) { Data = new AesGcm(Derive(key, "data"), Tag); _tag = Derive(key, "tag"); _bind = SHA256.HashData(common); }
        public void ShardTag(long block, int index, ReadOnlySpan<byte> shard, Span<byte> to)
        {
            using var h = IncrementalHash.CreateHMAC(HashAlgorithmName.SHA256, _tag); Span<byte> n = stackalloc byte[9];
            BinaryPrimitives.WriteInt64LittleEndian(n, block); n[8] = (byte)index; h.AppendData(_bind); h.AppendData(n); h.AppendData(shard);
            Span<byte> full = stackalloc byte[32]; h.GetHashAndReset(full); full[..Tag].CopyTo(to);
        }
        // The key belongs to one vault and each block number is used once, so a counter nonce never repeats.
        public static void Nonce(long block, Span<byte> to) { to.Clear(); BinaryPrimitives.WriteInt64LittleEndian(to, block); }
        public byte[] Bind => _bind;
        public void Dispose() => Data.Dispose();
    }

    /// <summary>Recovers the key. A forged or corrupted share is worked around if enough good ones are present.</summary>
    static (byte[] Key, List<(int, byte[])> Shares) Unlock(VaultInfo v)
    {
        var all = v.Pieces.Select(p => (p.Index, p.Share)).GroupBy(p => p.Index).Select(g => g.ToList()).ToList();
        if (all.Count < v.K) throw new InvalidOperationException($"This needs {v.K} pieces and only {all.Count} are here.");
        int tries = 0;
        (byte[], List<(int, byte[])>)? Pick(int from, List<(int, byte[])> chosen)
        {
            if (chosen.Count == v.K)
            {
                if (++tries > 20000) return null;
                var key = Shamir.At(0, chosen);
                return CryptographicOperations.FixedTimeEquals(KeyCheck(key, v.Common), v.Check) ? (key, chosen.ToList()) : null;
            }
            for (int i = from; i <= all.Count - (v.K - chosen.Count); i++)
                foreach (var s in all[i]) { chosen.Add(s); var r = Pick(i + 1, chosen); if (r != null) return r; chosen.RemoveAt(chosen.Count - 1); }
            return null;
        }
        return Pick(0, new()) ?? throw new InvalidDataException("These pieces don't fit together. At least one has been altered.");
    }

    // ---- reading ----
    sealed class Reader : IDisposable
    {
        readonly VaultInfo _v; public readonly Keys Keys; readonly Erasure _ec; readonly RawReader?[] _src; readonly Piece?[] _piece; readonly int[] _errors;
        public readonly long[] Bad; public readonly bool[] Dead; public readonly bool[] Good; public byte[][] Shards = []; readonly string?[] _why;
        public Reader(VaultInfo v, byte[] key)
        {
            _v = v; Keys = new Keys(key, v.Common); _ec = new Erasure(v.K, v.N); _src = new RawReader?[v.N]; _piece = new Piece?[v.N]; _errors = new int[v.N]; Bad = new long[v.N]; Dead = new bool[v.N]; Good = new bool[v.N]; _why = new string?[v.N];
            foreach (var p in v.Pieces)
            {
                int i = p.Index - 1; if (_src[i] != null) continue; Dead[i] = false; _why[i] = null;
                try { _src[i] = p.Memory != null ? new RawReader(p.Memory) : new RawReader(p.Path); _piece[i] = p; } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { Dead[i] = true; _piece[i] = p; _why[i] = e is FileNotFoundException or DirectoryNotFoundException ? "its piece is no longer there" : "it can't be read: " + e.Message; }
            }
        }
        string Reasons() => string.Concat(Enumerable.Range(0, _v.N).Where(i => _why[i] != null).Select(i => $" {_piece[i]!.Place.Name}: {_why[i]!.TrimEnd('.')}."));
        /// <summary>Reads one block, rebuilding what is missing. With all=false it stops once it has enough good shards.</summary>
        public int Read(long block, byte[] plain, bool all)
        {
            int size = ShardSize(_v.Length, block, _v.K), len = (int)Math.Min(Block, _v.Length - block * Block);
            if (Shards.Length == 0 || Shards[0].Length != size) Shards = Enumerable.Range(0, _v.N).Select(_ => new byte[size]).ToArray();
            Array.Clear(Good);
            var todo = Enumerable.Range(0, _v.N).Where(i => _src[i] != null && !Dead[i]).ToList();
            while (todo.Count > 0 && (all || Good.Count(g => g) < _v.K))
            {
                var now = all ? todo.ToList() : todo.Take(_v.K - Good.Count(g => g)).ToList();
                Parallel.ForEach(now, i => Good[i] = ReadShard(i, block, size)); todo.RemoveAll(now.Contains);
            }
            if (!_ec.Rebuild(Shards, Good, all)) throw new IOException("Too many pieces are missing or damaged to read this vault." + Reasons());
            var sealedData = new byte[size * _v.K]; for (int i = 0; i < _v.K; i++) Shards[i].CopyTo(sealedData, i * size);
            Span<byte> nonce = stackalloc byte[12]; Keys.Nonce(block, nonce);
            try { Keys.Data.Decrypt(nonce, sealedData.AsSpan(0, len), sealedData.AsSpan(len, Tag), plain.AsSpan(0, len), Keys.Bind); }
            catch (AuthenticationTagMismatchException) { throw new InvalidDataException("The vault's contents have been altered, so it was not opened."); }
            return len;
        }
        bool ReadShard(int i, long block, int size)
        {
            Span<byte> tag = stackalloc byte[Tag], want = stackalloc byte[Tag]; bool ok = false;
            try
            {
                long at = Offset(_piece[i]!.DataStart, block, _v.K);
                ok = _src[i]!.ReadAt(at, Shards[i]) == size && _src[i]!.ReadAt(at + size, tag) == Tag; _errors[i] = 0;
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException) { _why[i] = "it can't be read: " + e.Message; if (++_errors[i] >= 4) Dead[i] = true; }
            if (ok) { Keys.ShardTag(block, i + 1, Shards[i], want); ok = CryptographicOperations.FixedTimeEquals(tag, want); }
            if (!ok) { Interlocked.Increment(ref Bad[i]); _why[i] ??= "its piece is damaged"; }
            return ok;
        }
        public Piece? PieceAt(int i) => _piece[i];
        public void Dispose() { foreach (var s in _src) s?.Dispose(); Keys.Dispose(); }
    }

    sealed class PlainStream(Reader r, long length, IProgress<double>? progress, CancellationToken ct) : Stream
    {
        readonly byte[] _buf = new byte[Block]; int _at, _len; long _block;
        public override int Read(byte[] b, int o, int n)
        {
            if (_at == _len)
            {
                if (_block >= Blocks(length)) return 0;
                ct.ThrowIfCancellationRequested(); _len = r.Read(_block++, _buf, false); _at = 0; progress?.Report((double)_block / Blocks(length));
            }
            n = Math.Min(n, _len - _at); Array.Copy(_buf, _at, b, o, n); _at += n; return n;
        }
        /// <summary>Jumps ahead without reading the blocks in between.</summary>
        public void Skip(long n) { if (n <= _len - _at) _at += (int)n; else Seek((_block - 1) * Block + _at + n); }
        public void Seek(long to)
        {
            if (to < 0 || to > length) throw new InvalidDataException("The vault's file list is damaged.");
            if (_len > 0 && to / Block == _block - 1 && to % Block <= _len) { _at = (int)(to % Block); return; }
            _block = to / Block; _at = _len = 0; if (to % Block is var o && o > 0) { ct.ThrowIfCancellationRequested(); _len = r.Read(_block++, _buf, false); _at = (int)o; }
            progress?.Report((double)_block / Blocks(length));
        }
        public override bool CanRead => true; public override bool CanSeek => false; public override bool CanWrite => false; public override long Length => length;
        public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }
        public override void Flush() { } public override long Seek(long o, SeekOrigin s) => throw new NotSupportedException(); public override void SetLength(long v) => throw new NotSupportedException(); public override void Write(byte[] b, int o, int c) => throw new NotSupportedException();
    }

    // ---- actions ----
    static void Write(FileStream f, long at, ReadOnlySpan<byte> shard, ReadOnlySpan<byte> tag) { f.Position = at; f.Write(shard); f.Write(tag); }
    static void Quietly(Action a) { try { a(); } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { } }

    public static VaultInfo Create(string label, IReadOnlyList<SourceItem> items, IReadOnlyList<Place> places, int k, bool hunt = false, IReadOnlyList<string>? clues = null, IProgress<double>? progress = null, CancellationToken ct = default)
    {
        int n = places.Count; label = label.Trim();
        if (label == "" || label.Length > MaxLabel) throw new ArgumentException($"Give it a name of up to {MaxLabel} characters.");
        if (n < 2 || n > MaxPieces || k < 2 || k > n) throw new ArgumentException($"Choose 2 to {MaxPieces} sticks, needing at least 2 to open.");
        if (places.Select(p => p.Key).Distinct().Count() != n) throw new ArgumentException("Each piece needs its own stick.");
        if (clues != null && clues.Any(c => c.Length > MaxClue)) throw new ArgumentException($"Clues can be up to {MaxClue} characters.");
        long length = Archive.Length(items), need = PieceSize(length, k);
        foreach (var p in places) Quietly(() => { foreach (var f in PieceFiles(p.Root).Where(f => f.EndsWith(".tmp"))) File.Delete(f); }); // left by a power cut
        foreach (var p in places) if (p.FreeBytes < need + Block) throw new IOException($"{p.Name} doesn't have enough free space: each stick needs {need / 1048576.0 + 1:0} MB.");

        var id = Guid.NewGuid(); var key = RandomNumberGenerator.GetBytes(32);
        var common = MakeCommon(id, hunt, k, n, DateTime.UtcNow, length, label); var check = KeyCheck(key, common); var shares = Shamir.Split(key, k, n);
        var final = places.Select((p, i) => Path.Combine(p.Root, Folder, FileName(id, i + 1, hunt))).ToArray(); var temp = final.Select(f => f + ".tmp").ToArray();
        var files = new FileStream?[n]; bool done = false;
        try
        {
            var starts = new int[n];
            for (int i = 0; i < n; i++)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(final[i])!); files[i] = new FileStream(temp[i], FileMode.CreateNew, FileAccess.Write, FileShare.Read, 1);
                var h = MakeHeader(common, check, i + 1, shares[i], clues?[i] ?? ""); files[i]!.Write(h); starts[i] = h.Length;
            }
            using (var keys = new Keys(key, common))
            {
                var ec = new Erasure(k, n); long block = 0, blocks = Blocks(length); var plain = new byte[Block]; int fill = 0; byte[][] shards = [];
                void Seal()
                {
                    ct.ThrowIfCancellationRequested();
                    int size = ShardSize(length, block, k); if (shards.Length == 0 || shards[0].Length != size) shards = Enumerable.Range(0, n).Select(_ => new byte[size]).ToArray();
                    var sealedData = new byte[size * k]; Span<byte> nonce = stackalloc byte[12]; Keys.Nonce(block, nonce);
                    keys.Data.Encrypt(nonce, plain.AsSpan(0, fill), sealedData.AsSpan(0, fill), sealedData.AsSpan(fill, Tag), keys.Bind);
                    for (int i = 0; i < k; i++) Array.Copy(sealedData, i * size, shards[i], 0, size);
                    ec.Encode(shards); long b = block;
                    Each(n, i => { var tag = new byte[Tag]; keys.ShardTag(b, i + 1, shards[i], tag); Write(files[i]!, Offset(starts[i], b, k), shards[i], tag); }, i => places[i].Name);
                    block++; fill = 0; progress?.Report(0.6 * block / blocks);
                }
                foreach (var part in Archive.Pack(items))
                    for (int o = 0; o < part.Length;)
                    { int c = Math.Min(Block - fill, part.Length - o); part.Span.Slice(o, c).CopyTo(plain.AsSpan(fill)); fill += c; o += c; if (fill == Block) Seal(); }
                if (fill > 0) Seal();
                if (block != blocks) throw new IOException("Some files changed while they were being stored. Nothing was kept.");
                CryptographicOperations.ZeroMemory(plain);
            }
            Each(n, i => { files[i]!.Flush(true); files[i]!.Dispose(); }, i => places[i].Name);

            // Read everything back from the sticks before calling it a vault.
            var v = Group(temp.Select((t, i) => Header(t, places[i]) ?? throw new IOException($"{places[i].Name} did not store its piece correctly. Nothing was kept."))).Single();
            var report = Check(v, false, null, new Scaled(progress, 0.6, 0.4), ct);
            if (!report.Clean) throw new IOException($"{report.Pieces.First(p => p.BadBlocks > 0 || p.Died).Stick} did not store its piece correctly. Nothing was kept. Run a health check on it.");
            for (int i = 0; i < n; i++) File.Move(temp[i], final[i]);
            foreach (var p in v.Pieces) p.Path = final[p.Index - 1];
            done = true; return v;
        }
        finally
        {
            CryptographicOperations.ZeroMemory(key);
            foreach (var f in files) Quietly(() => f?.Dispose());
            if (!done) foreach (var f in temp.Concat(final)) Quietly(() => File.Delete(f));
        }
    }
    static (VaultInfo, Piece)? Header(string path, Place place) { using var r = new RawReader(path); var h = new byte[MaxHeader]; int n = r.ReadAt(0, h); return Parse(h.AsSpan(0, n), place, path); }
    static void Each(int n, Action<int> a, Func<int, string> name)
    {
        try { Parallel.For(0, n, i => { try { a(i); } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { throw new IOException($"Could not write to {name(i)}: {e.Message}", e); } }); }
        catch (AggregateException e) { throw e.InnerExceptions[0]; }
    }
    sealed class Scaled(IProgress<double>? p, double from, double span) : IProgress<double> { public void Report(double v) => p?.Report(from + v * span); }

    /// <summary>Restores into a new folder inside <paramref name="parent"/>. Existing files are never overwritten.</summary>
    public static (string Folder, int Files, List<int> Damaged) Open(VaultInfo v, string parent, IProgress<double>? progress = null, CancellationToken ct = default)
    {
        if (v.Pieces.Any(p => IsInside(parent, p.Place.Root))) throw new InvalidOperationException("That folder is on one of this vault's own sticks. Restoring there would leave readable copies on it. Choose a folder on your PC.");
        var (key, _) = Unlock(v); var name = SafeName(v.Label); var target = Path.Combine(parent, name);
        for (int i = 2; Directory.Exists(target) || File.Exists(target); i++) target = Path.Combine(parent, $"{name} ({i})");
        var part = target + ".partial-" + Guid.NewGuid().ToString("N")[..8];
        try
        {
            using var r = new Reader(v, key); Directory.CreateDirectory(part);
            int files = Archive.Unpack(new PlainStream(r, v.Length, progress, ct), part, ct);
            // Antivirus or cloud sync may still be looking at the new files.
            for (int i = 0; ; i++) try { Directory.Move(part, target); break; } catch (Exception e) when (i < 20 && (e is IOException || e is UnauthorizedAccessException)) { ct.ThrowIfCancellationRequested(); Thread.Sleep(250); }
            return (target, files, Enumerable.Range(0, v.N).Where(i => r.Bad[i] > 0 || r.Dead[i]).Select(i => i + 1).ToList());
        }
        catch { Quietly(() => { if (Directory.Exists(part)) Directory.Delete(part, true); }); throw; }
        finally { CryptographicOperations.ZeroMemory(key); }
    }
    /// <summary>Names, sizes and dates of what is inside. Needs enough pieces, like opening, but restores nothing.</summary>
    public static List<SourceItem> List(VaultInfo v, IProgress<double>? progress = null, CancellationToken ct = default)
    {
        var (key, _) = Unlock(v);
        try { using var r = new Reader(v, key); var s = new PlainStream(r, v.Length, progress, ct); return Archive.List(s, s.Skip, ct); }
        finally { CryptographicOperations.ZeroMemory(key); }
    }

    /// <summary>Reads every file in the vault and returns its SHA-256. Nothing is written anywhere.</summary>
    public static List<FileHash> Hashes(VaultInfo v, IProgress<double>? progress = null, CancellationToken ct = default)
    {
        var (key, _) = Unlock(v); var sums = new List<string>(); var buf = new byte[1 << 18];
        try
        {
            using var r = new Reader(v, key); var s = new PlainStream(r, v.Length, progress, ct);
            var items = Archive.List(s, size => { using var h = IncrementalHash.CreateHash(HashAlgorithmName.SHA256); while (size > 0) { int n = (int)Math.Min(buf.Length, size); s.ReadExactly(buf, 0, n); h.AppendData(buf, 0, n); size -= n; } sums.Add(Convert.ToHexStringLower(h.GetHashAndReset())); }, ct);
            return items.Zip(sums).Where(x => !x.First.IsFolder).Select(x => new FileHash(x.First.Name, x.First.Size, x.Second)).ToList();
        }
        finally { CryptographicOperations.ZeroMemory(key); CryptographicOperations.ZeroMemory(buf); }
    }

    /// <summary>
    /// Saves a changed vault as a complete new version with its own key, checks it, and only then deletes the old one.
    /// The old key is never used to write again. Unchanged files are copied stick to stick in memory, never through this PC's disk.
    /// Returns a warning if the new version is safe but some of the old one could not be deleted.
    /// </summary>
    public static (VaultInfo New, string? Warning) Edit(VaultInfo v, string label, IReadOnlyList<Entry> entries, IReadOnlyList<Place> places, IProgress<double>? progress = null, CancellationToken ct = default, Action? saved = null)
    {
        if (v.IsHunt) throw new InvalidOperationException("Treasure hunts can't be edited.");
        if (entries.All(e => e.IsFolder)) throw new InvalidOperationException("A vault needs at least one file. To get rid of it, use Delete this vault.");
        if (v.Present < v.N) throw new InvalidOperationException("Every stick holding this vault must be plugged in to change it.");
        var to = Enumerable.Range(1, v.N).Select(i => places.FirstOrDefault(p => v.Pieces.Any(x => x.Index == i && x.Place.Key == p.Key)) ?? throw new IOException($"The stick holding piece {i} is no longer plugged in.")).ToList();
        var (key, _) = Unlock(v); VaultInfo made;
        try
        {
            using var r = new Reader(v, key); var s = new PlainStream(r, v.Length, null, ct); var at = new Dictionary<string, (SourceItem Item, long Start)>(); long pos = 0;
            foreach (var i in Archive.List(s, s.Skip, ct)) { at[i.Name] = (i, pos); pos += Archive.Length([i]) - 1; }
            SourceItem From(Entry e)
            {
                if (e.From == null || e.IsFolder) return e.Item with { Name = e.Name };
                if (!at.TryGetValue(e.From, out var o)) throw new InvalidDataException("The vault has changed since it was opened. Open it again.");
                return o.Item with { Name = e.Name, Open = () => { s.Seek(o.Start); Archive.Enter(s, o.Item); return s; } };
            }
            made = Create(label, entries.Select(From).ToList(), to, v.K, false, null, progress, ct);
        }
        finally { CryptographicOperations.ZeroMemory(key); }
        saved?.Invoke();
        try { Delete(v); return (made, null); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return (made, "The new version is saved and checked, but some of the old one could not be deleted. " + e.Message); }
    }
    /// <summary>The same files under a new key. Pieces of the old version can't be combined with the new one.</summary>
    public static (VaultInfo New, string? Warning) NewKey(VaultInfo v, IReadOnlyList<Place> places, IProgress<double>? progress = null, CancellationToken ct = default) => Edit(v, v.Label, new VaultEdit(v.Label, List(v, null, ct)).Final, places, progress, ct);
    static bool IsInside(string path, string root) => (Path.GetFullPath(path).TrimEnd('\\', '/') + Path.DirectorySeparatorChar).StartsWith(Path.GetFullPath(root).TrimEnd('\\', '/') + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase);
    static string SafeName(string s)
    {
        s = new string(s.Select(c => c < 32 || "<>:\"/\\|?*".Contains(c) ? '-' : c).ToArray()).Trim(' ', '.'); if (s == "") return "Vault";
        var stem = s.Split('.')[0].ToUpperInvariant(); return stem is "CON" or "PRN" or "AUX" or "NUL" || stem.Length == 4 && (stem.StartsWith("COM") || stem.StartsWith("LPT")) ? "_" + s : s;
    }

    public static string ReadMessage(VaultInfo v)
    {
        var (key, _) = Unlock(v); if (v.Length > Block) throw new InvalidDataException("This treasure is too large.");
        using var r = new Reader(v, key); var b = new byte[Block]; int n = r.Read(0, b, false);
        int nl = BinaryPrimitives.ReadUInt16LittleEndian(b.AsSpan(1)); int size = (int)BinaryPrimitives.ReadInt64LittleEndian(b.AsSpan(11 + nl));
        return Encoding.UTF8.GetString(b.AsSpan(0, n).Slice(19 + nl, size));
    }
    public static List<SourceItem> Message(string text) { var b = Encoding.UTF8.GetBytes(text); return [new("message.txt", null, b.Length, DateTime.UtcNow, false, b)]; }

    /// <summary>Reads every block of every piece here. Optionally mends bad blocks in place and writes a missing piece to another stick.</summary>
    public static VaultReport Check(VaultInfo v, bool repair, (int Index, Place To)? replace = null, IProgress<double>? progress = null, CancellationToken ct = default)
    {
        var (key, shares) = Unlock(v); FileStream? spare = null; string final = "", temp = ""; var mend = new FileStream?[v.N]; int start = 0; long fixedCount = 0; bool done = false;
        try
        {
            using var r = new Reader(v, key);
            if (replace is { } x)
            {
                if (!v.Missing.Contains(x.Index)) throw new InvalidOperationException("That piece isn't missing.");
                if (v.Pieces.Any(p => p.Place.Key == x.To.Key)) throw new InvalidOperationException($"{x.To.Name} already holds a piece of this vault.");
                if (x.To.FreeBytes < PieceSize(v.Length, v.K) + Block) throw new IOException($"{x.To.Name} doesn't have enough free space.");
                final = Path.Combine(x.To.Root, Folder, FileName(v.Id, x.Index, v.IsHunt)); temp = final + ".tmp"; Directory.CreateDirectory(Path.GetDirectoryName(final)!);
                spare = new FileStream(temp, FileMode.Create, FileAccess.Write, FileShare.Read, 1); var h = MakeHeader(v.Common, v.Check, x.Index, Shamir.At(x.Index, shares), ""); spare.Write(h); start = h.Length;
            }
            var plain = new byte[Block]; var tag = new byte[Tag]; long blocks = Blocks(v.Length);
            for (long b = 0; b < blocks; b++)
            {
                ct.ThrowIfCancellationRequested(); r.Read(b, plain, true);
                if (spare != null) { int i = replace!.Value.Index; r.Keys.ShardTag(b, i, r.Shards[i - 1], tag); Write(spare, Offset(start, b, v.K), r.Shards[i - 1], tag); }
                if (repair) for (int i = 0; i < v.N; i++)
                    if (!r.Good[i] && !r.Dead[i] && r.PieceAt(i) is { Memory: null } p)
                        try { mend[i] ??= new FileStream(p.Path, FileMode.Open, FileAccess.Write, FileShare.ReadWrite, 1); r.Keys.ShardTag(b, i + 1, r.Shards[i], tag); Write(mend[i]!, Offset(p.DataStart, b, v.K), r.Shards[i], tag); fixedCount++; }
                        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { r.Dead[i] = true; }
                progress?.Report((double)(b + 1) / blocks);
            }
            for (int i = 0; i < v.N; i++) if (mend[i] != null) try { mend[i]!.Flush(true); } catch (IOException) { r.Dead[i] = true; }
            if (spare != null)
            {
                spare.Flush(true); spare.Dispose();
                var copy = Header(temp, replace!.Value.To) ?? throw new IOException($"{replace.Value.To.Name} did not store the piece correctly.");
                if (!VerifyOne(v, copy.Item2, r.Keys)) throw new IOException($"{replace.Value.To.Name} did not store the piece correctly. Run a health check on it.");
                File.Move(temp, final, true); done = true;
                // An unreadable copy of this piece may be here, possibly under the name used before 0.3.4.
                foreach (var old in PieceFiles(replace.Value.To.Root).Where(f => f != final && Path.GetFileName(f).EndsWith($"{v.Id:N}-{replace.Value.Index}.piece"))) Quietly(() => File.Delete(old));
            }
            return new(Enumerable.Range(0, v.N).Where(i => r.PieceAt(i) != null || r.Dead[i]).Select(i => new PieceReport(i + 1, v.Pieces.First(p => p.Index == i + 1).Place.Name, r.Bad[i], r.Dead[i])).ToList(), fixedCount);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(key); foreach (var f in mend) Quietly(() => f?.Dispose()); Quietly(() => spare?.Dispose());
            if (spare != null && !done) Quietly(() => File.Delete(temp));
        }
    }
    static bool VerifyOne(VaultInfo v, Piece p, Keys keys)
    {
        using var r = new RawReader(p.Path); Span<byte> tag = stackalloc byte[Tag], want = stackalloc byte[Tag];
        for (long b = 0; b < Blocks(v.Length); b++)
        {
            var s = new byte[ShardSize(v.Length, b, v.K)]; long at = Offset(p.DataStart, b, v.K);
            if (r.ReadAt(at, s) != s.Length || r.ReadAt(at + s.Length, tag) != Tag) return false;
            keys.ShardTag(b, p.Index, s, want); if (!tag.SequenceEqual(want)) return false;
        }
        return true;
    }

    static IEnumerable<string> PieceFiles(string root) { var d = Path.Combine(root, Folder); return Directory.Exists(d) ? Directory.GetFiles(d).Where(f => f.EndsWith(".piece") || f.EndsWith(".piece.tmp")).ToList() : []; }

    /// <summary>Deletes files and confirms they have really gone. On FAT a file stays until every program using it lets go.</summary>
    static int Remove(IReadOnlyCollection<string> files)
    {
        var there = files.Where(File.Exists).ToList(); string why = "";
        for (int i = 0; ; i++)
        {
            foreach (var f in there) try { if (File.Exists(f)) { File.SetAttributes(f, FileAttributes.Normal); File.Delete(f); } } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { why = e.Message; }
            // List the folder instead of asking about each file: a file waiting to be deleted is still listed.
            var left = there.GroupBy(f => Path.GetDirectoryName(f)!).Where(g => Directory.Exists(g.Key)).SelectMany(g => g.Intersect(Directory.GetFiles(g.Key))).ToList();
            foreach (var d in there.Select(f => Path.GetDirectoryName(f)!).Distinct()) Quietly(() => { if (Directory.Exists(d) && !Directory.EnumerateFileSystemEntries(d).Any()) Directory.Delete(d); });
            if (left.Count == 0) return there.Count;
            if (i == 12) throw new IOException($"{left.Count} of {there.Count} pieces would not delete ({string.Join(", ", left.Select(f => Path.GetPathRoot(f)).Distinct())}). Close any window or program using them, then try again. {why}".TrimEnd());
            Thread.Sleep(250);
        }
    }

    /// <summary>Deletes one of two copies of the same piece, after reading the other from start to end.</summary>
    public static void DropExtra(VaultInfo v, Piece drop, Piece keep, IProgress<double>? progress = null, CancellationToken ct = default)
    {
        if (drop.Index != keep.Index || drop.Place.Key == keep.Place.Key || drop.Memory != null || keep.Memory != null) throw new InvalidOperationException("Those aren't two copies of the same piece.");
        var rest = WithoutPieces(v); rest.Pieces = v.Pieces.Where(p => p.Index != drop.Index).Append(keep).OrderBy(p => p.Index).ToList();
        if (Check(rest, false, null, progress, ct).Pieces.FirstOrDefault(p => p.Index == keep.Index) is not { BadBlocks: 0, Died: false }) throw new IOException($"The piece on {keep.Place.Name} is damaged, so nothing was deleted. Keep the other one.");
        if (Remove([drop.Path]) != 1) throw new IOException($"The piece on {drop.Place.Name} couldn't be deleted. Check that the stick is plugged in and unlocked.");
    }

    /// <summary>Deletes the pieces on the sticks that are plugged in. Pieces elsewhere are untouched.</summary>
    public static int Delete(VaultInfo v) => Remove(v.Pieces.Select(p => p.Path).ToList());

    /// <summary>Sorts the piece files on these sticks into vaults, hunts, and damaged ones that could be either.</summary>
    public static (List<string> Vaults, List<string> Hunts, List<string> Unknown) Files(IEnumerable<Place> places)
    {
        var r = (Vaults: new List<string>(), Hunts: new List<string>(), Unknown: new List<string>());
        foreach (var p in places) foreach (var f in PieceFiles(p.Root))
        {
            bool? hunt = null; var name = Path.GetFileName(f);
            try
            {
                using var s = new FileStream(f, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete); var h = new byte[MaxHeader]; int n = s.ReadAtLeast(h, h.Length, false);
                hunt = Parse(h.AsSpan(0, n), p, f)?.Vault.IsHunt;
                if (hunt == null && s.Length > 100_000) hunt = false; // hunts are never this big
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
            hunt ??= name.StartsWith("vault-") ? false : name.StartsWith("hunt-") ? true : null;
            (hunt switch { true => r.Hunts, false => r.Vaults, _ => r.Unknown }).Add(f);
        }
        return r;
    }

    /// <summary>Folders inside StickyVault: readable copies restored onto a stick by versions before 0.3.5.</summary>
    public static List<string> Copies(IEnumerable<Place> places) => places.Select(p => Path.Combine(p.Root, Folder)).Where(Directory.Exists).SelectMany(d => Directory.GetDirectories(d)).ToList();

    /// <summary>Deletes every vault piece, or every hunt piece, on these sticks. Nothing else is touched.</summary>
    public static int DeleteAll(IEnumerable<Place> places, bool hunts) { var f = Files(places); return Remove(hunts ? f.Hunts : f.Vaults); }

    /// <summary>Takes one file out of a vault without restoring the rest.</summary>
    public static string Extract(VaultInfo v, string name, string folder, IProgress<double>? progress = null, CancellationToken ct = default)
    {
        var (key, _) = Unlock(v);
        try { using var r = new Reader(v, key); var s = new PlainStream(r, v.Length, progress, ct); return Archive.ExtractOne(s, s.Skip, name, folder, ct); }
        finally { CryptographicOperations.ZeroMemory(key); }
    }
}

/// <summary>Remembers hunt pieces already found, so players don't need every stick plugged in at once.</summary>
public sealed class HuntMemory
{
    readonly Dictionary<string, VaultInfo> _hunts = new();
    public List<VaultInfo> Merge(IEnumerable<VaultInfo> scanned)
    {
        foreach (var v in scanned.Where(v => v.IsHunt))
        {
            var key = Convert.ToHexString(v.Common) + Convert.ToHexString(v.Check);
            if (!_hunts.TryGetValue(key, out var h)) { _hunts[key] = v; continue; }
            h.Pieces = v.Pieces.Concat(h.Pieces.Where(o => v.Pieces.All(p => p.Index != o.Index))).OrderBy(p => p.Index).ToList();
        }
        return _hunts.Values.OrderBy(v => v.Label).ToList();
    }
    public void Clear() => _hunts.Clear();
    public void Forget(Guid id) { foreach (var k in _hunts.Where(h => h.Value.Id == id).Select(h => h.Key).ToList()) _hunts.Remove(k); }
}
