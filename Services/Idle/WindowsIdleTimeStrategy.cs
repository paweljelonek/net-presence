using System;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;

namespace NetPresence.Services.Idle;

[SupportedOSPlatform("windows")]
public class WindowsIdleTimeStrategy : IIdleTimeStrategy
{
    public TimeSpan? GetIdleTime()
    {
        var info = new LastInputInfo { cbSize = (uint)Marshal.SizeOf<LastInputInfo>() };
        if (!GetLastInputInfo(ref info))
            return null;

        // Both values are 32-bit tick counts, unsigned subtraction handles the ~49.7 day wrap-around
        var idleMs = unchecked((uint)Environment.TickCount - info.dwTime);
        return TimeSpan.FromMilliseconds(idleMs);
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct LastInputInfo
    {
        public uint cbSize;
        public uint dwTime;
    }

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetLastInputInfo(ref LastInputInfo plii);
}
