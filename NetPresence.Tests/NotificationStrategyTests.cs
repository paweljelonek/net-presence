#pragma warning disable CA1416

using System;
using System.IO;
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

        Assert.Equal("/usr/bin/osascript", fakeRunner.LastFileName);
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

        Assert.EndsWith(Path.Combine("WindowsPowerShell", "v1.0", "powershell.exe"), fakeRunner.LastFileName);
        Assert.Contains("Hello World", fakeRunner.LastArguments?.Last());
        Assert.Contains("12:34:56", fakeRunner.LastArguments?.Last());
        Assert.Equal(1, fakeRunner.RunCount);
    }
}

public class ProcessRunnerTests : IDisposable
{
    private const string Tool = "net-presence-test-tool";

    private readonly string _testDir = Path.Combine(Path.GetTempPath(), $"NetPresenceRunner_{Guid.NewGuid()}");

    public ProcessRunnerTests() => Directory.CreateDirectory(_testDir);

    public void Dispose() => Directory.Delete(_testDir, recursive: true);

    private string CreateTool(string directory, bool executable = true)
    {
        Directory.CreateDirectory(directory);
        var path = Path.Combine(directory, Tool);
        File.WriteAllText(path, string.Empty);
        if (!OperatingSystem.IsWindows())
            File.SetUnixFileMode(path, UnixFileMode.UserRead | (executable ? UnixFileMode.UserExecute : 0));
        return path;
    }

    [Fact]
    public void ResolvePath_FindsToolInPath()
    {
        var expected = CreateTool(Path.Combine(_testDir, "bin"));
        var searchPath = string.Join(Path.PathSeparator, Path.Combine(_testDir, "missing"), Path.Combine(_testDir, "bin"));

        Assert.Equal(expected, ProcessRunner.ResolvePath(Tool, searchPath));
    }

    [Fact]
    public void ResolvePath_IgnoresApplicationAndCurrentDirectory()
    {
        // Process.Start would pick up both of these
        var planted = new[] { AppContext.BaseDirectory, Directory.GetCurrentDirectory() }
            .Select(Path.TrimEndingDirectorySeparator).Distinct()
            .Select(dir => CreateTool(dir)).ToList();
        try
        {
            Assert.Null(ProcessRunner.ResolvePath(Tool, _testDir));
            Assert.Null(ProcessRunner.ResolvePath(Tool, null));
            Assert.Null(ProcessRunner.ResolvePath(Tool, string.Join(Path.PathSeparator, ".", "", "bin")));
        }
        finally
        {
            planted.ForEach(File.Delete);
        }
    }

    [Fact]
    public void ResolvePath_SkipsNonExecutableFile()
    {
        if (OperatingSystem.IsWindows())
            return; // no execute permission there

        CreateTool(Path.Combine(_testDir, "first"), executable: false);
        var expected = CreateTool(Path.Combine(_testDir, "second"));
        var searchPath = string.Join(Path.PathSeparator, Path.Combine(_testDir, "first"), Path.Combine(_testDir, "second"));

        Assert.Equal(expected, ProcessRunner.ResolvePath(Tool, searchPath));
    }

    [Fact]
    public void ResolvePath_FullPath_IsUnchanged()
    {
        var path = Path.Combine(_testDir, "anything");

        Assert.Equal(path, ProcessRunner.ResolvePath(path, null));
    }

    [Fact]
    public void Run_WhenFullPathDoesNotExist_DoesNotThrow()
        => Assert.Null(Record.Exception(() => new ProcessRunner().Run(Path.Combine(_testDir, "missing"))));

    [Fact]
    public void Run_WhenExecutableDoesNotExist_DoesNotThrow()
    {
        var runner = new ProcessRunner();

        var ex = Record.Exception(() => runner.Run("net-presence-nonexistent-binary-1f3a", "arg"));

        Assert.Null(ex);
    }
}
