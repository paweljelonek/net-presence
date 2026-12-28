#pragma warning disable CA1416

using System.Linq;
using NetPresence.Services.Notifications;
using Xunit;

namespace NetPresence.Tests;

public class FakeProcessRunner : IProcessRunner
{
    public string? LastFileName { get; private set; }
    public string[]? LastArguments { get; private set; }
    public int RunCount { get; private set; }

    public void Run(string fileName, params string[] arguments)
    {
        LastFileName = fileName;
        LastArguments = arguments;
        RunCount++;
    }
}

public class NotificationStrategyTests
{
    [Fact]
    public void LinuxNotificationStrategy_CallsProcessRunnerWithCorrectArguments()
    {
        var fakeRunner = new FakeProcessRunner();
        var strategy = new LinuxNotificationStrategy(fakeRunner);

        strategy.ShowNotification("Hello World", "12:34:56");

        Assert.Equal("notify-send", fakeRunner.LastFileName);
        Assert.Equal(new[] { "Hello World", "12:34:56" }, fakeRunner.LastArguments);
        Assert.Equal(1, fakeRunner.RunCount);
    }

    [Fact]
    public void MacOSNotificationStrategy_CallsProcessRunnerWithCorrectArguments()
    {
        var fakeRunner = new FakeProcessRunner();
        var strategy = new MacOSNotificationStrategy(fakeRunner);

        strategy.ShowNotification("Hello World", "12:34:56");

        Assert.Equal("osascript", fakeRunner.LastFileName);
        Assert.Equal("-e", fakeRunner.LastArguments?[0]);
        Assert.Contains("Hello World", fakeRunner.LastArguments?[1]);
        Assert.Contains("12:34:56", fakeRunner.LastArguments?[1]);
        Assert.Equal(1, fakeRunner.RunCount);
    }

    [Fact]
    public void WindowsNotificationStrategy_CallsProcessRunnerWithCorrectArguments()
    {
        var fakeRunner = new FakeProcessRunner();
        var strategy = new WindowsNotificationStrategy(fakeRunner);

        strategy.ShowNotification("Hello World", "12:34:56");

        Assert.Equal("powershell", fakeRunner.LastFileName);
        Assert.Contains("Hello World", fakeRunner.LastArguments?.Last());
        Assert.Contains("12:34:56", fakeRunner.LastArguments?.Last());
        Assert.Equal(1, fakeRunner.RunCount);
    }
}

public class ProcessRunnerTests
{
    [Fact]
    public void Run_WhenExecutableDoesNotExist_DoesNotThrow()
    {
        var runner = new ProcessRunner();

        var ex = Record.Exception(() => runner.Run("net-presence-nonexistent-binary-1f3a", "arg"));

        Assert.Null(ex);
    }
}
