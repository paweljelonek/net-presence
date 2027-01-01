using System;

namespace NetPresence.Services.Idle;

public static class IdleTimeManager
{
    public static IIdleTimeStrategy Strategy { get; } = CreateStrategy();

    private static IIdleTimeStrategy CreateStrategy()
    {
        if (OperatingSystem.IsMacOS())   return new MacOSIdleTimeStrategy();
        if (OperatingSystem.IsWindows()) return new WindowsIdleTimeStrategy();
        return new LinuxIdleTimeStrategy();
    }

    public static TimeSpan? GetIdleTime() => Strategy.GetIdleTime();
}
