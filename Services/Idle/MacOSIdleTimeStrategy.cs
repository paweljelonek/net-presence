using System;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;

namespace NetPresence.Services.Idle;

[SupportedOSPlatform("macos")]
public class MacOSIdleTimeStrategy : IIdleTimeStrategy
{
    private const int CombinedSessionState = 0;  // kCGEventSourceStateCombinedSessionState
    private const uint AnyInputEventType = ~0u;  // kCGAnyInputEventType

    public TimeSpan? GetIdleTime()
        => TimeSpan.FromSeconds(CGEventSourceSecondsSinceLastEventType(CombinedSessionState, AnyInputEventType));

    [DllImport("/System/Library/Frameworks/CoreGraphics.framework/CoreGraphics")]
    private static extern double CGEventSourceSecondsSinceLastEventType(int stateId, uint eventType);
}
