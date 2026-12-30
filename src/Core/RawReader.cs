using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;
namespace Sticky.Core;

/// <summary>Reads a file from the device itself. Ordinary reads may be answered from Windows' memory, which would hide a bad stick.</summary>
public sealed class RawReader : IDisposable
{
    const int Window = 1 << 20, Align = 4096;
    const FileOptions NoBuffering = (FileOptions)0x20000000;
    readonly SafeFileHandle? _h; readonly byte[] _buf; readonly int _pad; long _start = -1; int _len;
    public RawReader(string path)
    {
        _h = File.OpenHandle(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete, OperatingSystem.IsWindows() ? NoBuffering : 0);
        _buf = GC.AllocateUninitializedArray<byte>(Window + Align, pinned: true);
        _pad = (int)((Align - (Marshal.UnsafeAddrOfPinnedArrayElement(_buf, 0) & (Align - 1))) & (Align - 1));
    }
    public RawReader(byte[] memory) { _buf = memory; _start = 0; _len = memory.Length; }
    /// <summary>Returns how many bytes were read; fewer than asked for only at the end of the file.</summary>
    public int ReadAt(long offset, Span<byte> to)
    {
        int done = 0;
        while (done < to.Length)
        {
            long at = offset + done;
            if (_start < 0 || at < _start || at >= _start + _len)
            {
                if (_h == null) break;
                long start = at & ~(long)(Align - 1);
                _start = -1; _len = RandomAccess.Read(_h, _buf.AsSpan(_pad, Window), start); _start = start;
                if (at >= start + _len) break;
            }
            int o = (int)(at - _start), n = Math.Min(to.Length - done, _len - o);
            _buf.AsSpan(_pad + o, n).CopyTo(to[done..]); done += n;
        }
        return done;
    }
    public void Dispose() => _h?.Dispose();
}
