using Avalonia;
using System;
using NetPresence.Services;

namespace NetPresence;

class Program
{
    [STAThread]
    public static void Main(string[] args)
    {
        using var instanceLock = SingleInstanceLock.TryAcquire();
        if (instanceLock is null)
            return; // another instance is already running

        BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
    }

    public static AppBuilder BuildAvaloniaApp()
        => AppBuilder.Configure<App>()
            .UsePlatformDetect()
#if DEBUG
            .WithDeveloperTools()
#endif
            .WithInterFont()
            .LogToTrace();
}
