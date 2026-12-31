using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32.SafeHandles;
namespace Sticky.Windows;

static unsafe class Native
{
    // ---- devices ----
    public static readonly Guid DiskInterface = new("53f56307-b6bf-11d0-94f2-00a0c91efb8b");
    public static readonly Guid CdInterface = new("53f56308-b6bf-11d0-94f2-00a0c91efb8b");
    [StructLayout(LayoutKind.Sequential)] public struct DEVPROPKEY { public Guid Fmt; public uint Pid; }
    static DEVPROPKEY InstanceIdKey = new() { Fmt = new("78c34fc8-104a-4aca-9ea4-524d52996e57"), Pid = 256 };

    [DllImport("cfgmgr32", CharSet = CharSet.Unicode)] static extern int CM_Get_Device_Interface_List_SizeW(out int len, ref Guid g, string? id, uint flags);
    [DllImport("cfgmgr32", CharSet = CharSet.Unicode)] static extern int CM_Get_Device_Interface_ListW(ref Guid g, string? id, char[] buf, int len, uint flags);
    [DllImport("cfgmgr32", CharSet = CharSet.Unicode)] static extern int CM_Get_Device_Interface_PropertyW(string path, ref DEVPROPKEY key, out uint type, byte[] buf, ref int size, uint flags);
    [DllImport("cfgmgr32", CharSet = CharSet.Unicode)] static extern int CM_Locate_DevNodeW(out uint dev, string id, uint flags);
    [DllImport("cfgmgr32")] static extern int CM_Get_Parent(out uint parent, uint dev, uint flags);
    [DllImport("cfgmgr32", CharSet = CharSet.Unicode)] static extern int CM_Get_Device_IDW(uint dev, char[] buf, int len, uint flags);

    public static string[] Interfaces(Guid g)
    {
        for (int i = 0; i < 3; i++) // the list can grow between the two calls
        {
            if (CM_Get_Device_Interface_List_SizeW(out int len, ref g, null, 0) != 0) return [];
            var buf = new char[len];
            if (CM_Get_Device_Interface_ListW(ref g, null, buf, len, 0) == 0)
                return new string(buf).Split('\0', StringSplitOptions.RemoveEmptyEntries);
        }
        throw new IOException("Windows is still working out what is plugged in."); // not the same as "nothing plugged in"
    }
    public static string? InstanceId(string iface)
    {
        var b = new byte[1024]; int n = b.Length;
        return CM_Get_Device_Interface_PropertyW(iface, ref InstanceIdKey, out _, b, ref n, 0) == 0
            ? Encoding.Unicode.GetString(b, 0, n).TrimEnd('\0') : null;
    }
    /// <summary>The USB device a disk or CD partition belongs to; partitions of one stick share it.</summary>
    public static string? UsbDevice(string instanceId)
    {
        if (CM_Locate_DevNodeW(out uint d, instanceId, 0) != 0) return null;
        var buf = new char[512];
        for (int i = 0; i < 6 && CM_Get_Parent(out d, d, 0) == 0; i++)
        {
            Array.Clear(buf);
            if (CM_Get_Device_IDW(d, buf, buf.Length, 0) != 0) return null;
            var id = new string(buf).TrimEnd('\0');
            if (id.StartsWith(@"USB\", StringComparison.OrdinalIgnoreCase) && !id.Contains("&MI_", StringComparison.OrdinalIgnoreCase)) return id;
        }
        return null;
    }

    [DllImport("kernel32", CharSet = CharSet.Unicode, SetLastError = true)]
    static extern SafeFileHandle CreateFileW(string name, uint access, uint share, nint sec, uint disp, uint flags, nint tmpl);
    [DllImport("kernel32", SetLastError = true)]
    static extern bool DeviceIoControl(SafeFileHandle h, uint code, void* i, int il, void* o, int ol, out int ret, nint ov);
    [DllImport("kernel32", CharSet = CharSet.Unicode)] public static extern bool GetVolumeInformationW(string root, char[]? name, int n, out uint serial, out uint max, out uint flags, char[]? fs, int fn);
    [DllImport("kernel32")] public static extern uint GetLogicalDrives();
    [DllImport("kernel32", CharSet = CharSet.Unicode)] public static extern uint GetDriveTypeW(string root);
    [DllImport("kernel32")] public static extern bool SetThreadErrorMode(uint mode, out uint old);

    public static SafeFileHandle Query(string path) => CreateFileW(path, 0, 3, 0, 3, 0, 0); // no read or write access requested
    public static (int Type, int Number)? DeviceNumber(SafeFileHandle h)
    {
        int* o = stackalloc int[3];
        return !h.IsInvalid && DeviceIoControl(h, 0x2D1080, null, 0, o, 12, out _, 0) ? (o[0], o[1]) : null;
    }
    public static long DiskSize(SafeFileHandle h)
    {
        byte* o = stackalloc byte[256];
        return !h.IsInvalid && DeviceIoControl(h, 0x700A0, null, 0, o, 256, out _, 0) ? *(long*)(o + 24) : 0;
    }

    // ---- windows ----
    public delegate bool EnumProc(nint h, nint l);
    [DllImport("user32")] static extern bool EnumWindows(EnumProc p, nint l);
    [DllImport("user32")] static extern bool EnumChildWindows(nint h, EnumProc p, nint l);
    [DllImport("user32")] public static extern bool IsWindowVisible(nint h);
    [DllImport("user32")] public static extern bool SetWindowPos(nint h, nint after, int x, int y, int w, int t, uint flags);
    [DllImport("user32")] public static extern bool IsWindow(nint h);
    [DllImport("user32")] public static extern bool ShowWindow(nint h, int how);
    [DllImport("user32")] public static extern bool IsWindowEnabled(nint h);
    [DllImport("user32")] public static extern int GetDlgCtrlID(nint h);
    [DllImport("user32")] public static extern nint GetDlgItem(nint h, int id);
    [DllImport("user32")] public static extern uint GetWindowThreadProcessId(nint h, out uint pid);
    [DllImport("user32", CharSet = CharSet.Unicode)] static extern int GetClassNameW(nint h, char[] b, int n);
    [DllImport("user32", CharSet = CharSet.Unicode)] static extern nint SendMessageTimeoutW(nint h, uint m, nint w, [In, Out] char[] l, uint fl, uint ms, out nint r);
    [DllImport("user32", CharSet = CharSet.Unicode)] static extern bool PostMessageW(nint h, uint m, nint w, nint l);

    public static List<nint> TopWindows() { var r = new List<nint>(); EnumWindows((h, _) => { if (IsWindowVisible(h)) r.Add(h); return true; }, 0); return r; }
    public static List<nint> Children(nint p) { var r = new List<nint>(); EnumChildWindows(p, (h, _) => { r.Add(h); return true; }, 0); return r; }
    public static string ClassName(nint h) { var b = new char[128]; return new string(b, 0, GetClassNameW(h, b, 128)); }
    public static string Text(nint h)
    {
        var b = new char[1024];
        SendMessageTimeoutW(h, 0x000D, b.Length, b, 2, 500, out nint n);
        return new string(b, 0, (int)Math.Clamp(n, 0, b.Length));
    }
    public static bool SetText(nint h, string t)
    {
        var b = (t + "\0").ToCharArray();
        try { return SendMessageTimeoutW(h, 0x000C, 0, b, 2, 3000, out nint ok) != 0 && ok == 1; }
        finally { Array.Clear(b); }
    }
    [DllImport("user32", EntryPoint = "SendMessageTimeoutW")] static extern nint SendPlain(nint h, uint m, nint w, nint l, uint fl, uint ms, out nint r);
    static nint Send(nint h, uint m) => SendPlain(h, m, 0, 0, 2, 3000, out nint r) != 0 ? r : -1;
    public static int TextLength(nint h) => (int)Send(h, 0x000E);
    public static void Press(nint button) => Send(button, 0x00F5);   // BM_CLICK, which also moves a round button's dot
    public static bool IsPressed(nint button) => Send(button, 0x00F0) == 1; // BM_GETCHECK
    public static bool Click(nint dialog, int id, nint button) => PostMessageW(dialog, 0x0111, id, button); // WM_COMMAND / BN_CLICKED

    [DllImport("kernel32")] static extern nint OpenProcess(uint a, bool i, uint pid);
    [DllImport("kernel32")] static extern bool CloseHandle(nint h);
    [DllImport("kernel32", CharSet = CharSet.Unicode)] static extern bool QueryFullProcessImageNameW(nint p, uint f, char[] b, ref int n);
    public static string? ProcessPath(uint pid)
    {
        var h = OpenProcess(0x1000, false, pid); if (h == 0) return null;
        try { var b = new char[1024]; int n = b.Length; return QueryFullProcessImageNameW(h, 0, b, ref n) ? new string(b, 0, n) : null; }
        finally { CloseHandle(h); }
    }

    [DllImport("ntdll")] static extern int NtQueryInformationProcess(nint p, int what, nint* data, int size, out int got);
    /// <summary>The program that started this one, or 0. Windows reuses numbers, so also check that it is the older of the two.</summary>
    public static uint ParentOf(uint pid)
    {
        var h = OpenProcess(0x1000, false, pid); if (h == 0) return 0;
        try { nint* d = stackalloc nint[6]; return NtQueryInformationProcess(h, 0, d, 6 * sizeof(nint), out _) == 0 ? (uint)d[5] : 0; }
        finally { CloseHandle(h); }
    }

    // ---- credential manager ----
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    struct CREDENTIAL
    {
        public uint Flags, Type; public string TargetName; public string? Comment; public long LastWritten;
        public int BlobSize; public nint Blob; public uint Persist, AttributeCount; public nint Attributes; public string? Alias; public string UserName;
    }
    [DllImport("advapi32", CharSet = CharSet.Unicode, SetLastError = true)] static extern bool CredWriteW(ref CREDENTIAL c, uint f);
    [DllImport("advapi32", CharSet = CharSet.Unicode, SetLastError = true)] static extern bool CredReadW(string t, uint type, uint f, out nint c);
    [DllImport("advapi32", CharSet = CharSet.Unicode)] static extern bool CredDeleteW(string t, uint type, uint f);
    [DllImport("advapi32")] static extern void CredFree(nint c);

    public static void CredSave(string target, string secret)
    {
        var p = Marshal.StringToHGlobalUni(secret);
        try
        {
            var c = new CREDENTIAL { Type = 1, TargetName = target, BlobSize = secret.Length * 2, Blob = p, Persist = 2, UserName = "DT5000" };
            if (!CredWriteW(ref c, 0)) throw new System.ComponentModel.Win32Exception();
        }
        finally { Marshal.ZeroFreeGlobalAllocUnicode(p); }
    }
    public static string? CredLoad(string target)
    {
        if (!CredReadW(target, 1, 0, out nint p)) return null;
        try { var c = Marshal.PtrToStructure<CREDENTIAL>(p); return Marshal.PtrToStringUni(c.Blob, c.BlobSize / 2); }
        finally { CredFree(p); }
    }
    public static void CredRemove(string target) => CredDeleteW(target, 1, 0);
}
