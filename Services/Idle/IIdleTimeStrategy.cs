using System;

namespace NetPresence.Services.Idle;

public interface IIdleTimeStrategy
{
    // Time since the last user input, or null when it cannot be determined (e.g. Wayland)
    TimeSpan? GetIdleTime();
}
