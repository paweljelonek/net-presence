using System;
using Microsoft.Extensions.DependencyInjection;
using NetPresence.Models;
using NetPresence.Services.Idle;
using NetPresence.Services.Input;
using NetPresence.Services.Notifications;
using NetPresence.Services.Presence;
using NetPresence.Services.Startup;
using NetPresence.ViewModels;

namespace NetPresence.Services;

public static class ServiceCollectionExtensions
{
    // configPath overrides the default config location (used by tests)
    public static IServiceCollection AddNetPresence(this IServiceCollection services, string? configPath = null)
    {
        services.AddSingleton<IProcessRunner, ProcessRunner>();
        services.AddSingleton(sp => CreateNotificationStrategy(sp.GetRequiredService<IProcessRunner>()));
        services.AddSingleton<INotificationService, NotificationService>();
        services.AddSingleton(_ => CreateStartupStrategy());
        services.AddSingleton<IStartupService, StartupService>();
        services.AddSingleton(_ => CreateIdleTimeStrategy());
        services.AddSingleton<IInputSimulator, SharpHookInputSimulator>();
        services.AddSingleton<IInputPermission, InputPermission>();
        services.AddSingleton(TimeProvider.System);

        services.AddSingleton<IConfigStore>(_ => new ConfigStore(configPath));
        services.AddSingleton<AppConfig>(sp => sp.GetRequiredService<IConfigStore>().Load());

        services.AddSingleton<PresenceEngine>();
        services.AddSingleton<IUiDispatcher, AvaloniaUiDispatcher>();
        services.AddSingleton<MainWindowViewModel>();

        return services;
    }

    private static INotificationStrategy CreateNotificationStrategy(IProcessRunner processRunner)
    {
        if (OperatingSystem.IsMacOS())   return new MacOSNotificationStrategy(processRunner);
        if (OperatingSystem.IsWindows()) return new WindowsNotificationStrategy(processRunner);
        return new LinuxNotificationStrategy(processRunner);
    }

    private static IStartupStrategy CreateStartupStrategy()
    {
        if (OperatingSystem.IsMacOS())   return new MacOSStartupStrategy();
        if (OperatingSystem.IsWindows()) return new WindowsStartupStrategy();
        return new LinuxStartupStrategy();
    }

    private static IIdleTimeStrategy CreateIdleTimeStrategy()
    {
        if (OperatingSystem.IsMacOS())   return new MacOSIdleTimeStrategy();
        if (OperatingSystem.IsWindows()) return new WindowsIdleTimeStrategy();
        return new LinuxIdleTimeStrategy();
    }
}
