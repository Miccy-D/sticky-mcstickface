// Checks that a Linux folder gets a drive letter showing its own size. Needs real Windows with WSL:
//   dotnet run --project tests/drives -- \\wsl.localhost\Ubuntu\mnt\wsl\sticky-test <size in bytes, from df>
using Sticky.Windows;
var (folder, total) = (args[0], long.Parse(args[1])); int bad = 0;
void Is(bool ok, string what) { if (!ok) bad++; Console.WriteLine((ok ? "pass  " : "FAIL  ") + what); }
var d = new ArrayDrives(l => Console.WriteLine("      " + l)); int before = DriveInfo.GetDrives().Length;
Is(d.Show("a", "Wrong size", folder, total * 3) == null && DriveInfo.GetDrives().Length == before, "refused, and nothing left behind, when the size is wrong");
var l = d.Show("a", "Array", folder, total); Is(l != null, "has a drive letter: " + l); if (l == null) return bad;
var v = new DriveInfo(l); Console.WriteLine($"      {l} {v.DriveType}, {v.TotalSize} bytes, {v.AvailableFreeSpace} free");
var i = new Shell.Info(); Shell.SHGetFileInfoW(l + "\\", 0, ref i, System.Runtime.InteropServices.Marshal.SizeOf<Shell.Info>(), 0x600); Is(i.Type == "Network Drive", $"Windows calls it: {i.Name}, {i.Type}");
File.WriteAllBytes(l + @"\test.bin", new byte[20_000_000]); long after = new DriveInfo(l).AvailableFreeSpace; Is(after <= v.TotalSize - 20_000_000, $"free space goes down as files are added: {after}");
Is(new ArrayDrives(_ => { }) is var other && Clean(other), "a letter left by a crash is found and removed");
bool Clean(ArrayDrives o) { o.Clean(); return !Directory.Exists(l + "\\"); }
d.Hide("a"); l = d.Show("a", "Array", folder, total); Is(l != null && File.Exists(l + @"\test.bin"), "comes back after being removed"); d.Hide(null); Is(!Directory.Exists(l + "\\") && DriveInfo.GetDrives().Length == before, "gone when the array stops");
Console.WriteLine(bad == 0 ? "All passed" : bad + " failed"); return bad;

static class Shell
{
    [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential, CharSet = System.Runtime.InteropServices.CharSet.Unicode)]
    public struct Info { public nint Icon; public int Index; public uint Attr; [System.Runtime.InteropServices.MarshalAs(System.Runtime.InteropServices.UnmanagedType.ByValTStr, SizeConst = 260)] public string Name; [System.Runtime.InteropServices.MarshalAs(System.Runtime.InteropServices.UnmanagedType.ByValTStr, SizeConst = 80)] public string Type; }
    [System.Runtime.InteropServices.DllImport("shell32", CharSet = System.Runtime.InteropServices.CharSet.Unicode)] public static extern nint SHGetFileInfoW(string path, uint attr, ref Info i, int size, uint flags);
}
