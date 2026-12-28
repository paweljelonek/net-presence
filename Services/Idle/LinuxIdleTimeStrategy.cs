using System;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace NetPresence.Services.Idle;

// X11 only (XScreenSaver extension). On Wayland there is no portable idle API,
// so null is returned and the engine falls back to acting on every interval.
public class LinuxIdleTimeStrategy : IIdleTimeStrategy
{
    private IntPtr _display;
    private bool _unavailable;

    public TimeSpan? GetIdleTime()
    {
        if (_unavailable || IsWayland())
            return null;

        try
        {
            if (_display == IntPtr.Zero)
            {
                _display = XOpenDisplay(IntPtr.Zero);
                if (_display == IntPtr.Zero)
                {
                    _unavailable = true;
                    return null;
                }
            }

            var info = new XScreenSaverInfo();
            if (XScreenSaverQueryInfo(_display, XDefaultRootWindow(_display), ref info) == 0)
                return null;

            return TimeSpan.FromMilliseconds(info.idle);
        }
        catch (Exception ex) when (ex is DllNotFoundException or EntryPointNotFoundException)
        {
            Trace.TraceWarning($"Idle time detection unavailable: {ex.Message}");
            _unavailable = true;
            return null;
        }
    }

    private static bool IsWayland()
        => string.Equals(Environment.GetEnvironmentVariable("XDG_SESSION_TYPE"), "wayland", StringComparison.OrdinalIgnoreCase);

    [StructLayout(LayoutKind.Sequential)]
    private struct XScreenSaverInfo
    {
        public nuint window;
        public int state;
        public int kind;
        public nuint tilOrSince;
        public nuint idle;
        public nuint eventMask;
    }

    [DllImport("libX11.so.6")]
    private static extern IntPtr XOpenDisplay(IntPtr displayName);

    [DllImport("libX11.so.6")]
    private static extern IntPtr XDefaultRootWindow(IntPtr display);

    [DllImport("libXss.so.1")]
    private static extern int XScreenSaverQueryInfo(IntPtr display, IntPtr drawable, ref XScreenSaverInfo info);
}
