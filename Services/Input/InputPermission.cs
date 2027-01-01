using System;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using NetPresence.Services.Notifications;

namespace NetPresence.Services.Input;

// macOS ignores synthetic input from apps without the Accessibility permission;
// other platforms need no extra permission.
public class InputPermission : IInputPermission
{
    private const string AccessibilitySettingsUrl =
        "x-apple.systempreferences:com.apple.preference.security?Privacy_Accessibility";

    private readonly IProcessRunner _processRunner;

    public InputPermission(IProcessRunner processRunner)
    {
        _processRunner = processRunner;
    }

    public bool IsGranted() => !OperatingSystem.IsMacOS() || AXIsProcessTrusted();

    public void OpenSettings()
    {
        if (OperatingSystem.IsMacOS())
            _processRunner.Run("/usr/bin/open", AccessibilitySettingsUrl);
    }

    [SupportedOSPlatform("macos")]
    [DllImport("/System/Library/Frameworks/ApplicationServices.framework/ApplicationServices")]
    [return: MarshalAs(UnmanagedType.U1)]
    private static extern bool AXIsProcessTrusted();
}
