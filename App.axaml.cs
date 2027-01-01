using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Platform;
using Avalonia.Threading;
using System;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using Microsoft.Extensions.DependencyInjection;
using NetPresence.Models;
using NetPresence.Services;
using NetPresence.Services.Input;
using NetPresence.Services.Notifications;
using NetPresence.Services.Presence;
using NetPresence.ViewModels;

namespace NetPresence;

public partial class App : Application
{
    private readonly ServiceProvider _services = new ServiceCollection().AddNetPresence().BuildServiceProvider();
    private PresenceEngine _engine = null!;
    private INotificationService _notifications = null!;
    private readonly WindowIcon _runningIcon = LoadIcon("icon.ico");
    private readonly WindowIcon _pausedIcon = LoadIcon("icon-paused.ico");
    private TrayIcon? _trayIcon;
    private NativeMenuItem? _toggleItem;

    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (OperatingSystem.IsMacOS())
            HideDockIcon();

        _engine = _services.GetRequiredService<PresenceEngine>();
        _notifications = _services.GetRequiredService<INotificationService>();

        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            desktop.ShutdownMode = Avalonia.Controls.ShutdownMode.OnExplicitShutdown;
            desktop.Exit += (_, _) => _services.Dispose();

            var config = _services.GetRequiredService<AppConfig>();
            _engine.UpdateConfig(config);
            desktop.MainWindow = new MainWindow { DataContext = _services.GetRequiredService<MainWindowViewModel>() };

            if (config.ShouldStartRunning())
                StartEngine();
        }

        BuildTrayMenu();
        base.OnFrameworkInitializationCompleted();
    }

    private static WindowIcon LoadIcon(string fileName)
        => new(AssetLoader.Open(new Uri($"avares://NetPresence/Assets/{fileName}")));

    private void StartEngine()
    {
        if (_engine.Start())
            return;

        _notifications.ShowNotification("Net Presence",
            "Accessibility permission is required to keep presence. Grant it and press Start.");
        _services.GetRequiredService<IInputPermission>().OpenSettings();
    }

    [SupportedOSPlatform("macos")]
    private static void HideDockIcon()
    {
        var nsAppClass = objc_getClass("NSApplication");
        var sharedApp = objc_msgSend_retval(nsAppClass, sel_registerName("sharedApplication"));
        objc_msgSend(sharedApp, sel_registerName("setActivationPolicy:"), 2); // NSApplicationActivationPolicyAccessory = 2
    }

    [DllImport("/System/Library/Frameworks/AppKit.framework/AppKit")]
    private static extern IntPtr objc_getClass(string name);

    [DllImport("/System/Library/Frameworks/AppKit.framework/AppKit")]
    private static extern IntPtr sel_registerName(string name);

    [DllImport("/System/Library/Frameworks/AppKit.framework/AppKit", EntryPoint = "objc_msgSend")]
    private static extern IntPtr objc_msgSend_retval(IntPtr receiver, IntPtr selector);

    [DllImport("/System/Library/Frameworks/AppKit.framework/AppKit")]
    private static extern void objc_msgSend(IntPtr receiver, IntPtr selector, int policy);

    private void BuildTrayMenu()
    {
        var trayIcons = TrayIcon.GetIcons(this);
        if (trayIcons == null || trayIcons.Count == 0) return;

        _trayIcon = trayIcons[0];

        _toggleItem = new NativeMenuItem();
        _toggleItem.Click += Toggle_Click;

        var showWindowItem = new NativeMenuItem("Show window");
        showWindowItem.Click += ShowWindow_Click;

        var checkNotificationItem = new NativeMenuItem("Check notification");
        checkNotificationItem.Click += CheckNotification_Click;

        var aboutItem = new NativeMenuItem("About");
        aboutItem.Click += About_Click;

        var exitItem = new NativeMenuItem("Exit");
        exitItem.Click += Exit_Click;

        var menu = new NativeMenu();

        menu.Items.Add(_toggleItem);
        menu.Items.Add(new NativeMenuItemSeparator());
        menu.Items.Add(showWindowItem);
        menu.Items.Add(checkNotificationItem);
        menu.Items.Add(aboutItem);

        menu.Items.Add(new NativeMenuItemSeparator());

        menu.Items.Add(exitItem);

        _trayIcon.Menu = menu;

        _engine.StateChanged += (_, _) => Dispatcher.UIThread.Post(UpdateTrayState);
        UpdateTrayState();
    }

    private void UpdateTrayState()
    {
        if (_trayIcon is null || _toggleItem is null) return;

        var isRunning = _engine.IsRunning;
        _toggleItem.Header = isRunning ? "Pause" : "Start";
        _trayIcon.Icon = isRunning ? _runningIcon : _pausedIcon;
        _trayIcon.ToolTipText = isRunning ? "Net Presence: running" : "Net Presence: paused";
    }

    private void Toggle_Click(object? sender, System.EventArgs e)
    {
        if (_engine.IsRunning)
            _engine.Stop();
        else
            StartEngine();
    }

    private void CheckNotification_Click(object? sender, System.EventArgs e)
    {
        var currentTime = DateTime.Now.ToString("HH:mm:ss");
        _notifications.ShowNotification("Hello World", currentTime);
    }

    private void About_Click(object? sender, System.EventArgs e)
    {
        new AboutWindow().Show();
    }

    private void ShowWindow_Click(object? sender, System.EventArgs e)
    {
        ShowMainWindow();
    }

    private void ShowMainWindow()
    {
        if (ApplicationLifetime is not IClassicDesktopStyleApplicationLifetime desktop)
            return;

        var window = desktop.MainWindow;
        if (window == null) return;

        window.Show();
        window.WindowState = WindowState.Normal;
        window.Activate();
    }

    private void Exit_Click(object? sender, System.EventArgs e)
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            desktop.Shutdown();
        }
    }
}