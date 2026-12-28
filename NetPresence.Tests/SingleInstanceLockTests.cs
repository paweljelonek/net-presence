using System;
using System.IO;
using NetPresence.Services;
using Xunit;

namespace NetPresence.Tests;

public class SingleInstanceLockTests : IDisposable
{
    private readonly string _testDir;
    private readonly string _lockPath;

    public SingleInstanceLockTests()
    {
        _testDir = Path.Combine(Path.GetTempPath(), $"NetPresenceLock_{Guid.NewGuid()}");
        _lockPath = Path.Combine(_testDir, "net-presence.lock");
    }

    public void Dispose()
    {
        if (Directory.Exists(_testDir))
            Directory.Delete(_testDir, recursive: true);
    }

    [Fact]
    public void TryAcquire_WhenFree_ReturnsLockAndCreatesDirectory()
    {
        using var instanceLock = SingleInstanceLock.TryAcquire(_lockPath);

        Assert.NotNull(instanceLock);
        Assert.True(File.Exists(_lockPath));
    }

    [Fact]
    public void TryAcquire_WhenAlreadyHeld_ReturnsNull()
    {
        using var first = SingleInstanceLock.TryAcquire(_lockPath);

        using var second = SingleInstanceLock.TryAcquire(_lockPath);

        Assert.NotNull(first);
        Assert.Null(second);
    }

    [Fact]
    public void TryAcquire_AfterRelease_Succeeds()
    {
        SingleInstanceLock.TryAcquire(_lockPath)!.Dispose();

        using var again = SingleInstanceLock.TryAcquire(_lockPath);

        Assert.NotNull(again);
    }

    [Fact]
    public void TryAcquire_WhenStaleLockFileExists_Succeeds()
    {
        Directory.CreateDirectory(_testDir);
        File.WriteAllText(_lockPath, string.Empty);

        using var instanceLock = SingleInstanceLock.TryAcquire(_lockPath);

        Assert.NotNull(instanceLock);
    }
}
