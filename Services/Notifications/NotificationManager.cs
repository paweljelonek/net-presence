using System;
using System.Diagnostics;

namespace NetPresence.Services.Notifications;

public static class NotificationManager
{
    private static readonly INotificationStrategy _strategy = CreateStrategy();

    private static INotificationStrategy CreateStrategy()
    {
        if (OperatingSystem.IsMacOS())   return new MacOSNotificationStrategy();
        if (OperatingSystem.IsWindows()) return new WindowsNotificationStrategy();
        return new LinuxNotificationStrategy();
    }

    public static void ShowNotification(string title, string message)
    {
        try
        {
            _strategy.ShowNotification(title, message);
        }
        catch (Exception ex)
        {
            Trace.TraceWarning($"Failed to show notification: {ex.Message}");
        }
    }
}
