using System.Buffers.Binary;
using System.Runtime.InteropServices;
using Concentus;
namespace Sticky.UI;

/// <summary>
/// Reads one lab's captions aloud, from recordings inside the app. Each line starts a moment after its part does.
/// Nothing is ever recorded or sent, and if the PC has no sound the animation just carries on.
/// </summary>
public sealed class Narrator
{
    public const int Rate = 48000; public const double Lead = 0.6, Tail = 0.35;
    readonly short[]?[] _said; readonly string _key; public IReadOnlyList<double> Lengths { get; }
    /// <summary>What was last asked for, in seconds. Only the tests read this.</summary>
    public static double LastPlayed { get; private set; } public static int Plays { get; private set; } public static int Stops { get; private set; }

    public Narrator(string key)
    {
        _key = key; Lengths = Lines.Where(l => l.Key == key).Select(l => l.Seconds).ToList(); _said = new short[Lengths.Count][];
    }
    public sealed record Line(string Key, int Part, double Seconds, string Caption);
    public static readonly IReadOnlyList<Line> Lines = ReadLines();
    static List<Line> ReadLines()
    {
        using var s = Open("lines.txt"); using var r = new StreamReader(s);
        return r.ReadToEnd().Split('\n', StringSplitOptions.RemoveEmptyEntries).Select(l => l.TrimEnd('\r').Split('|', 4)).Select(p => new Line(p[0], int.Parse(p[1]), double.Parse(p[2], System.Globalization.CultureInfo.InvariantCulture), p[3])).ToList();
    }
    static Stream Open(string name) => typeof(Narrator).Assembly.GetManifestResourceStream("voices/" + name) ?? throw new FileNotFoundException("voices/" + name);

    /// <summary>Speaks from one moment of the animation to another. <paramref name="starts"/> says when each part begins.</summary>
    public void Play(IReadOnlyList<double> starts, double from, double until)
    {
        Stop(); int n = Math.Max(0, (int)((until - from) * Rate)); var all = new short[n];
        // Some speakers sleep in silence and miss the start of the next sentence. A very soft, low sound keeps them awake.
        for (int i = 0; i < n; i++) { double t = i / (double)Rate, a = 16 * Math.Min(1, t * 20); all[i] = (short)Math.Round(a * (Math.Sin(t * 283) + Math.Sin(t * 364) + Math.Sin(t * 440) + Math.Sin(t * 521) + Math.Sin(t * 609))); }
        for (int p = 0; p < _said.Length; p++)
        {
            int at = (int)((starts[p] + Lead - from) * Rate); if (at >= n || at + (int)(Lengths[p] * Rate) < 0) continue;
            var x = _said[p] ??= Decode($"{_key}-{p + 1}.opus"); for (int i = Math.Max(0, -at); i < x.Length && at + i < n; i++) all[at + i] = (short)Math.Clamp(all[at + i] + x[i], short.MinValue, short.MaxValue);
        }
        LastPlayed = n / (double)Rate; Plays++; Speaker.Play(all, Rate);
    }
    public void Stop() { Stops++; Speaker.Stop(); }

    /// <summary>Unpacks one Opus recording.</summary>
    public static short[] Decode(string name)
    {
        using var s = Open(name); var b = new byte[s.Length]; s.ReadExactly(b); OpusCodecFactory.AttemptToUseNativeLibrary = false;
        var d = OpusCodecFactory.CreateDecoder(Rate, 1); var o = new List<short>(); var buffer = new short[5760]; int skip = 0, packet = 0; long end = long.MaxValue; var part = new List<byte>();
        for (int at = 0; at + 27 <= b.Length && b.AsSpan(at, 4).SequenceEqual("OggS"u8);)
        {
            int count = b[at + 26], data = at + 27 + count; bool last = (b[at + 5] & 4) != 0; if (last) end = BinaryPrimitives.ReadInt64LittleEndian(b.AsSpan(at + 6));
            for (int i = 0; i < count; i++)
            {
                int size = b[at + 27 + i]; part.AddRange(b.AsSpan(data, size)); data += size; if (size == 255) continue; // a packet ends with a piece shorter than 255
                var whole = CollectionsMarshal.AsSpan(part); if (packet == 0) skip = BinaryPrimitives.ReadUInt16LittleEndian(whole[10..]); else if (packet > 1) { int got = d.Decode(whole, buffer, buffer.Length); o.AddRange(buffer.AsSpan(0, got)); }
                packet++; part.Clear();
            }
            at = data;
        }
        int stop = (int)Math.Min(end, o.Count); return stop <= skip ? [] : o.GetRange(skip, stop - skip).ToArray();
    }
}

/// <summary>Plays one sound at a time with the part of Windows that every version has. Elsewhere it does nothing.</summary>
static class Speaker
{
    [DllImport("winmm")] static extern bool PlaySoundW(nint sound, nint module, uint flags);
    const uint Async = 1, NoDefault = 2, Memory = 4; static GCHandle _held; // Windows reads the sound from memory while it plays, so it must stay put
    public static byte[] Wav(short[] x, int rate)
    {
        var b = new byte[44 + x.Length * 2]; "RIFF"u8.CopyTo(b); "WAVEfmt "u8.CopyTo(b.AsSpan(8)); "data"u8.CopyTo(b.AsSpan(36)); void I(int at, int v) => BinaryPrimitives.WriteInt32LittleEndian(b.AsSpan(at), v);
        I(4, 36 + x.Length * 2); I(16, 16); I(20, 1 | 1 << 16); I(24, rate); I(28, rate * 2); I(32, 2 | 16 << 16); I(40, x.Length * 2); for (int i = 0; i < x.Length; i++) BinaryPrimitives.WriteInt16LittleEndian(b.AsSpan(44 + i * 2), x[i]); return b;
    }
    public static void Play(short[] x, int rate) { Stop(); if (!OperatingSystem.IsWindows() || x.Length == 0) return; _held = GCHandle.Alloc(Wav(x, rate), GCHandleType.Pinned); if (!PlaySoundW(_held.AddrOfPinnedObject(), 0, Async | NoDefault | Memory)) Stop(); }
    public static void Stop() { if (!_held.IsAllocated) return; PlaySoundW(0, 0, 0); _held.Free(); }
}
