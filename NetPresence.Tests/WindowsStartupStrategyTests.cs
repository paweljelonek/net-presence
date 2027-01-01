using System;
using System.Runtime.Versioning;
using Microsoft.Win32;
using NetPresence.Services.Startup;
using Xunit;

namespace NetPresence.Tests;

// The registry exists only on Windows; elsewhere the tests are reported as skipped
public sealed class WindowsFactAttribute : FactAttribute
{
    public WindowsFactAttribute()
    {
        if (!OperatingSystem.IsWindows())
            Skip = "Windows only";
    }
}

[SupportedOSPlatform("windows")]
public class WindowsStartupStrategyTests : IDisposable
{
    private const string ValueName = "NetPresence";

    // A throwaway key, so the tests never touch the real autostart entries
    private sealed class TestStrategy(string keyPath) : WindowsStartupStrategy
    {
        protected override string RunKeyPath => keyPath;
    }

    private readonly string _keyPath = $@"Software\NetPresenceTests\{Guid.NewGuid()}";
    private readonly WindowsStartupStrategy _strategy;

    public WindowsStartupStrategyTests()
    {
        _strategy = new TestStrategy(_keyPath);
    }

    public void Dispose()
    {
        if (OperatingSystem.IsWindows())
            Registry.CurrentUser.DeleteSubKeyTree(_keyPath, throwOnMissingSubKey: false);
    }

    private object? ReadValue()
    {
        using var key = Registry.CurrentUser.OpenSubKey(_keyPath);
        return key?.GetValue(ValueName);
    }

    [WindowsFact]
    public void IsEnabled_WhenKeyIsMissing_ReturnsFalse()
        => Assert.False(_strategy.IsEnabled());

    [WindowsFact]
    public void Enable_WhenKeyIsMissing_CreatesItWithQuotedPath()
    {
        _strategy.Enable(@"C:\My Apps\NetPresence.exe");

        Assert.True(_strategy.IsEnabled());
        Assert.Equal("\"C:\\My Apps\\NetPresence.exe\"", ReadValue());
    }

    [WindowsFact]
    public void Enable_CalledTwice_UpdatesPath()
    {
        _strategy.Enable(@"C:\old.exe");
        _strategy.Enable(@"C:\new.exe");

        Assert.Equal("\"C:\\new.exe\"", ReadValue());
    }

    [WindowsFact]
    public void Disable_RemovesEntry()
    {
        _strategy.Enable(@"C:\app.exe");

        _strategy.Disable();

        Assert.False(_strategy.IsEnabled());
    }

    [WindowsFact]
    public void Disable_WhenKeyIsMissing_DoesNotThrow()
        => Assert.Null(Record.Exception(_strategy.Disable));
}
