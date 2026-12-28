using System;
using System.IO;
using System.Security;

namespace NetPresence.Services.Startup;

public class StartupService : IStartupService
{
    private readonly IStartupStrategy _strategy;
    private readonly Func<string?> _getExecutablePath;

    public StartupService(IStartupStrategy strategy, Func<string?>? getExecutablePath = null)
    {
        _strategy = strategy;
        _getExecutablePath = getExecutablePath ?? (() => Environment.ProcessPath);
    }

    public bool IsEnabled() => _strategy.IsEnabled();

    public bool TryApply(bool enable, out string? error)
    {
        try
        {
            if (enable)
            {
                var exePath = _getExecutablePath()
                    ?? throw new InvalidOperationException("Cannot determine executable path.");
                _strategy.Enable(exePath);
            }
            else
            {
                _strategy.Disable();
            }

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
