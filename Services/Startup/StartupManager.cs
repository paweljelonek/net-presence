using System;
using System.IO;
using System.Security;

namespace NetPresence.Services.Startup;

public static class StartupManager
{
    private static readonly IStartupStrategy _strategy = CreateStrategy();

    private static IStartupStrategy CreateStrategy()
    {
        if (OperatingSystem.IsMacOS())   return new MacOSStartupStrategy();
        if (OperatingSystem.IsWindows()) return new WindowsStartupStrategy();
        return new LinuxStartupStrategy();
    }

    public static bool IsEnabled() => _strategy.IsEnabled();

    public static void Apply(bool enable)
    {
        var exePath = Environment.ProcessPath
            ?? throw new InvalidOperationException("Cannot determine executable path.");

        if (enable)
            _strategy.Enable(exePath);
        else
            _strategy.Disable();
    }

    public static bool TryApply(bool enable, out string? error)
    {
        try
        {
            Apply(enable);
            error = null;
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException
                                       or SecurityException or InvalidOperationException)
        {
            error = ex.Message;
            return false;
        }
    }
}
