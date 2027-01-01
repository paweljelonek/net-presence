using System.Runtime.Versioning;
using Microsoft.Win32;

namespace NetPresence.Services.Startup;

[SupportedOSPlatform("windows")]
public class WindowsStartupStrategy : IStartupStrategy
{
    private const string ValueName = "NetPresence";

    protected virtual string RunKeyPath => @"Software\Microsoft\Windows\CurrentVersion\Run";

    public bool IsEnabled()
    {
        using var key = Registry.CurrentUser.OpenSubKey(RunKeyPath);
        return key?.GetValue(ValueName) is not null;
    }

    public void Enable(string executablePath)
    {
        // Creates the key if it is missing and throws when access is denied, so a failure is never silent
        using var key = Registry.CurrentUser.CreateSubKey(RunKeyPath);
        key.SetValue(ValueName, $"\"{executablePath}\"");
    }

    public void Disable()
    {
        using var key = Registry.CurrentUser.OpenSubKey(RunKeyPath, writable: true);
        key?.DeleteValue(ValueName, throwOnMissingValue: false);
    }
}
