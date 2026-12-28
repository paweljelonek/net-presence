using System;
using System.IO;
using Microsoft.Extensions.DependencyInjection;
using NetPresence.Models;
using NetPresence.Services;
using NetPresence.Services.Notifications;
using NetPresence.Services.Presence;
using NetPresence.Services.Startup;
using NetPresence.ViewModels;
using Xunit;

namespace NetPresence.Tests;

public class ThrowingNotificationStrategy : INotificationStrategy
{
    public void ShowNotification(string title, string message) => throw new InvalidOperationException("boom");
}

public class FakeStartupStrategy : IStartupStrategy
{
    public bool Enabled { get; set; }
    public string? EnabledPath { get; private set; }
    public Exception? ThrowOnChange { get; set; }

    public bool IsEnabled() => Enabled;

    public void Enable(string executablePath)
    {
        if (ThrowOnChange is not null) throw ThrowOnChange;
        Enabled = true;
        EnabledPath = executablePath;
    }

    public void Disable()
    {
        if (ThrowOnChange is not null) throw ThrowOnChange;
        Enabled = false;
    }
}

public class NotificationServiceTests
{
    [Fact]
    public void ShowNotification_ForwardsToStrategy()
    {
        var runner = new FakeProcessRunner();
        var service = new NotificationService(new LinuxNotificationStrategy(runner));

        service.ShowNotification("Title", "Message");

        Assert.Equal(new[] { "Title", "Message" }, runner.LastArguments);
    }

    [Fact]
    public void ShowNotification_WhenStrategyThrows_DoesNotThrow()
    {
        var service = new NotificationService(new ThrowingNotificationStrategy());

        var ex = Record.Exception(() => service.ShowNotification("Title", "Message"));

        Assert.Null(ex);
    }
}

public class StartupServiceTests
{
    private readonly FakeStartupStrategy _strategy = new();

    [Fact]
    public void TryApply_Enable_PassesExecutablePath()
    {
        var service = new StartupService(_strategy, () => "/opt/net-presence");

        Assert.True(service.TryApply(true, out var error));

        Assert.Null(error);
        Assert.True(service.IsEnabled());
        Assert.Equal("/opt/net-presence", _strategy.EnabledPath);
    }

    [Fact]
    public void TryApply_Disable_DisablesEntry()
    {
        _strategy.Enabled = true;
        var service = new StartupService(_strategy, () => "/opt/net-presence");

        Assert.True(service.TryApply(false, out _));

        Assert.False(service.IsEnabled());
    }

    [Fact]
    public void TryApply_WhenExecutablePathUnknown_ReturnsError()
    {
        var service = new StartupService(_strategy, () => null);

        Assert.False(service.TryApply(true, out var error));

        Assert.Contains("executable path", error);
        Assert.False(_strategy.Enabled);
    }

    [Theory]
    [InlineData(typeof(IOException))]
    [InlineData(typeof(UnauthorizedAccessException))]
    public void TryApply_WhenStrategyFails_ReturnsErrorInsteadOfThrowing(Type exceptionType)
    {
        _strategy.ThrowOnChange = (Exception)Activator.CreateInstance(exceptionType, "denied")!;
        var service = new StartupService(_strategy, () => "/opt/net-presence");

        Assert.False(service.TryApply(true, out var error));

        Assert.Equal("denied", error);
    }
}

public class ServiceRegistrationTests : IDisposable
{
    private readonly string _testDir = Path.Combine(Path.GetTempPath(), $"NetPresenceDi_{Guid.NewGuid()}");

    public void Dispose()
    {
        if (Directory.Exists(_testDir))
            Directory.Delete(_testDir, recursive: true);
    }

    [Fact]
    public void AddNetPresence_ResolvesViewModelAndSharesSingletons()
    {
        var configPath = Path.Combine(_testDir, "config.json");
        ConfigManager.Save(new AppConfig { Mode = PresenceMode.Scroll }, configPath);

        using var services = new ServiceCollection().AddNetPresence(configPath).BuildServiceProvider();

        var viewModel = services.GetRequiredService<MainWindowViewModel>();

        Assert.Equal(PresenceMode.Scroll, viewModel.Mode);
        Assert.Same(services.GetRequiredService<PresenceEngine>(), services.GetRequiredService<PresenceEngine>());
        Assert.Same(services.GetRequiredService<AppConfig>(), services.GetRequiredService<AppConfig>());
    }
}
