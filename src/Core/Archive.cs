using System.Buffers.Binary;
using System.Text;
namespace Sticky.Core;

public sealed record SourceItem(string Name, string? Path, long Size, DateTime Modified, bool IsFolder = false, byte[]? Memory = null, Func<Stream>? Open = null);

/// <summary>A minimal file list + contents stream. It only ever exists encrypted on the sticks.</summary>
public static class Archive
{
    /// <summary>Lists files and folders. Links are not followed; they are returned separately so the user can be told.</summary>
    public static (List<SourceItem> Items, List<string> Skipped) Collect(IEnumerable<string> paths)
    {
        var items = new List<SourceItem>(); var skipped = new List<string>(); var used = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        void Add(FileSystemInfo f, string name)
        {
            f.Refresh(); // Windows can list a folder with slightly old sizes and times
            if (f.LinkTarget != null) { skipped.Add(f.FullName); return; }
            if (f is DirectoryInfo d)
            {
                items.Add(new(name, d.FullName, 0, d.LastWriteTimeUtc, true));
                foreach (var c in d.EnumerateFileSystemInfos("*", new EnumerationOptions { AttributesToSkip = 0, IgnoreInaccessible = false }).OrderBy(c => c.Name, StringComparer.Ordinal)) Add(c, name + "/" + c.Name);
            }
            else items.Add(new(name, f.FullName, ((FileInfo)f).Length, f.LastWriteTimeUtc));
        }
        foreach (var p in paths.Distinct(StringComparer.OrdinalIgnoreCase))
        {
            FileSystemInfo f = Directory.Exists(p) ? new DirectoryInfo(p) : new FileInfo(p);
            if (!f.Exists) throw new FileNotFoundException("No longer there: " + p);
            var name = f.Name.TrimEnd('\\', '/').Replace(":", ""); if (name == "") name = "Files";
            var unique = name; for (int i = 2; !used.Add(unique); i++) unique = $"{Path.GetFileNameWithoutExtension(name)} ({i}){Path.GetExtension(name)}";
            Add(f, unique);
        }
        return (items, skipped);
    }

    static byte[] Head(SourceItem i)
    {
        var n = Encoding.UTF8.GetBytes(i.Name); if (n.Length > ushort.MaxValue) throw new PathTooLongException(i.Name);
        var h = new byte[19 + n.Length]; h[0] = (byte)(i.IsFolder ? 2 : 1);
        BinaryPrimitives.WriteUInt16LittleEndian(h.AsSpan(1), (ushort)n.Length); n.CopyTo(h, 3);
        BinaryPrimitives.WriteInt64LittleEndian(h.AsSpan(3 + n.Length), i.Modified.Ticks); BinaryPrimitives.WriteInt64LittleEndian(h.AsSpan(11 + n.Length), i.Size);
        return h;
    }
    public static long Length(IEnumerable<SourceItem> items) => items.Sum(i => 19L + Encoding.UTF8.GetByteCount(i.Name) + i.Size) + 1;

    /// <summary>Yields the archive as a sequence of buffers.</summary>
    public static IEnumerable<ReadOnlyMemory<byte>> Pack(IEnumerable<SourceItem> items)
    {
        var buf = new byte[1 << 18];
        foreach (var i in items)
        {
            yield return Head(i);
            if (i.IsFolder) continue;
            if (i.Memory != null) { yield return i.Memory; continue; }
            using var f = i.Open?.Invoke() ?? new FileStream(i.Path!, FileMode.Open, FileAccess.Read, FileShare.Read);
            if (i.Open == null && f.Length != i.Size) throw new IOException("This file changed while it was being stored: " + i.Path);
            for (long left = i.Size; left > 0;)
            {
                int n = f.Read(buf, 0, (int)Math.Min(buf.Length, left)); if (n == 0) throw new IOException("This file changed while it was being stored: " + i.Path);
                left -= n; yield return buf.AsMemory(0, n);
            }
        }
        yield return new byte[] { 0 };
    }

    /// <summary>Reads names and sizes only. <paramref name="skip"/> moves past a file's contents.</summary>
    public static List<SourceItem> List(Stream s, Action<long> skip, CancellationToken ct, Func<string, long, bool, bool>? each = null)
    {
        var items = new List<SourceItem>(); var buf = new byte[ushort.MaxValue + 16];
        while (true)
        {
            ct.ThrowIfCancellationRequested(); int type = s.ReadByte(); if (type == 0) return items;
            if (type is not (1 or 2)) throw new InvalidDataException("The vault's file list is damaged.");
            s.ReadExactly(buf, 0, 2); int nl = BinaryPrimitives.ReadUInt16LittleEndian(buf); s.ReadExactly(buf, 0, nl + 16);
            long ticks = BinaryPrimitives.ReadInt64LittleEndian(buf.AsSpan(nl)), size = BinaryPrimitives.ReadInt64LittleEndian(buf.AsSpan(nl + 8));
            if (size < 0) throw new InvalidDataException("The vault's file list is damaged.");
            if (each != null && each(Encoding.UTF8.GetString(buf, 0, nl), size, type == 2)) return items;
            items.Add(new(Encoding.UTF8.GetString(buf, 0, nl), null, size, new DateTime(Math.Clamp(ticks, 0, DateTime.MaxValue.Ticks), DateTimeKind.Utc), type == 2)); skip(size);
        }
    }

    /// <summary>Writes one file into <paramref name="folder"/> under its own name and returns the path.</summary>
    public static string ExtractOne(Stream s, Action<long> skip, string name, string folder, CancellationToken ct)
    {
        string? path = null;
        List(s, skip, ct, (n, size, isFolder) =>
        {
            if (isFolder || n != name) return false;
            path = Safe(folder, n[(n.LastIndexOf('/') + 1)..]); var buf = new byte[1 << 18];
            using var f = new FileStream(path, FileMode.CreateNew, FileAccess.Write);
            for (long left = size; left > 0;) { ct.ThrowIfCancellationRequested(); int c = (int)Math.Min(buf.Length, left); s.ReadExactly(buf, 0, c); f.Write(buf, 0, c); left -= c; }
            return true;
        });
        return path ?? throw new FileNotFoundException("That file is no longer in the vault.");
    }

    /// <summary>Checks that a file starts at this point in the stream, and leaves the stream at its contents.</summary>
    public static void Enter(Stream s, SourceItem i)
    {
        var h = new byte[Head(i).Length]; s.ReadExactly(h); int n = BinaryPrimitives.ReadUInt16LittleEndian(h.AsSpan(1));
        if (h[0] != 1 || n != h.Length - 19 || Encoding.UTF8.GetString(h, 3, n) != i.Name || BinaryPrimitives.ReadInt64LittleEndian(h.AsSpan(11 + n)) != i.Size) throw new InvalidDataException("The vault's file list is damaged.");
    }

    static string Safe(string root, string name)
    {
        foreach (var part in name.Split('/'))
            if (part is "" or "." or ".." || part.Any(c => c < 32 || "\\:*?\"<>|".Contains(c))) throw new InvalidDataException("The vault contains an unsafe file name, so it was not opened: " + name);
        var full = Path.GetFullPath(Path.Combine(root, name));
        return full.StartsWith(Path.GetFullPath(root) + Path.DirectorySeparatorChar, StringComparison.Ordinal) ? full : throw new InvalidDataException("Unsafe file name in vault.");
    }

    public static int Unpack(Stream s, string root, CancellationToken ct)
    {
        var buf = new byte[1 << 18]; int files = 0; var times = new List<(string, DateTime)>();
        while (true)
        {
            int type = s.ReadByte(); if (type == 0) break;
            if (type is not (1 or 2)) throw new InvalidDataException("The vault's file list is damaged.");
            s.ReadExactly(buf, 0, 2); int nl = BinaryPrimitives.ReadUInt16LittleEndian(buf);
            s.ReadExactly(buf, 0, nl + 16); var name = Encoding.UTF8.GetString(buf, 0, nl);
            long ticks = BinaryPrimitives.ReadInt64LittleEndian(buf.AsSpan(nl)), size = BinaryPrimitives.ReadInt64LittleEndian(buf.AsSpan(nl + 8));
            var when = new DateTime(Math.Clamp(ticks, new DateTime(1980, 1, 1).Ticks, new DateTime(2107, 1, 1).Ticks), DateTimeKind.Utc);
            var path = Safe(root, name);
            if (type == 2) { Directory.CreateDirectory(path); times.Add((path, when)); continue; }
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            using (var f = new FileStream(path, FileMode.CreateNew, FileAccess.Write))
                for (long left = size; left > 0;)
                { ct.ThrowIfCancellationRequested(); int n = (int)Math.Min(buf.Length, left); s.ReadExactly(buf, 0, n); f.Write(buf, 0, n); left -= n; }
            File.SetLastWriteTimeUtc(path, when); files++;
        }
        for (int i = times.Count - 1; i >= 0; i--) Directory.SetLastWriteTimeUtc(times[i].Item1, times[i].Item2);
        return files;
    }
}
