using System;
using NetPresence.Services.Idle;
using Xunit;

namespace NetPresence.Tests;

public class IdleTimeStrategyTests
{
    // Runs against the real OS API; on a headless CI runner it must fall back to null instead of throwing
    [Fact]
    public void IdleTimeManager_GetIdleTime_DoesNotThrowAndIsNotNegative()
    {
        TimeSpan? idle = null;
        var ex = Record.Exception(() => idle = IdleTimeManager.GetIdleTime());

        Assert.Null(ex);
        if (idle is { } value)
            Assert.True(value >= TimeSpan.Zero);
    }

    [Fact]
    public void LinuxIdleTimeStrategy_OnWayland_ReturnsNull()
    {
        var previous = Environment.GetEnvironmentVariable("XDG_SESSION_TYPE");
        try
        {
            Environment.SetEnvironmentVariable("XDG_SESSION_TYPE", "wayland");

            Assert.Null(new LinuxIdleTimeStrategy().GetIdleTime());
        }
        finally
        {
            Environment.SetEnvironmentVariable("XDG_SESSION_TYPE", previous);
        }
    }
}
