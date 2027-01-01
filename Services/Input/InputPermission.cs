using System;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using NetPresence.Services.Notifications;

namespace NetPresence.Services.Input;

// macOS ignores synthetic input from apps without the Accessibility permission;
// other platforms need no extra permission.
public static class InputPermission
{
    private const string AccessibilitySettingsUrl =
        "x-apple.systempreferences:com.apple.preference.security?Privacy_Accessibility";

    public static bool IsGranted() => !OperatingSystem.IsMacOS() || AXIsProcessTrusted();

    public static void OpenSettings()
    {
        if (OperatingSystem.IsMacOS())
            new ProcessRunner().Run("open", AccessibilitySettingsUrl);
    }

    [SupportedOSPlatform("macos")]
    [DllImport("/System/Library/Frameworks/ApplicationServices.framework/ApplicationServices")]
    [return: MarshalAs(UnmanagedType.U1)]
    private static extern bool AXIsProcessTrusted();
}
