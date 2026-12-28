using System;
using System.Diagnostics;

namespace NetPresence.Services.Notifications;

public class NotificationService : INotificationService
{
    private readonly INotificationStrategy _strategy;

    public NotificationService(INotificationStrategy strategy)
    {
        _strategy = strategy;
    }

    public void ShowNotification(string title, string message)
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
