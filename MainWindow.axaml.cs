using System;
using Avalonia.Controls;
using Avalonia.Threading;
using NetPresence.Models;
using NetPresence.Services;
using NetPresence.Services.Input;
using NetPresence.Services.Presence;
using NetPresence.Services.Startup;

namespace NetPresence;

public partial class MainWindow : Window
{
    private readonly PresenceEngine _engine;
    private readonly AppConfig _config;

    // Used by the XAML previewer
    public MainWindow() : this(new PresenceEngine(), new AppConfig())
    {
    }

    public MainWindow(PresenceEngine engine, AppConfig config)
    {
        InitializeComponent();
        _engine = engine;
        _config = config;
        _engine.StateChanged += Engine_StateChanged;
        ApplyConfigToUI();
    }

    private void Engine_StateChanged(object? sender, EventArgs e)
    {
        Dispatcher.UIThread.Post(() =>
        {
            _config.IsRunning = _engine.IsRunning;
            ConfigManager.Save(_config);
            UpdateRunningState();
        });
    }

    private void UpdateRunningState()
    {
        var isRunning = _engine.IsRunning;
        StartButton.Content = isRunning ? "Pause" : "Start";
        StatusText.Text = isRunning ? "Status: running" : "Status: stopped";
    }

    private void ShowError(string message)
    {
        ErrorText.Text = message;
        ErrorText.IsVisible = true;
    }

    private void ApplyConfigToUI()
    {
        ModeComboBox.SelectedIndex = (int)_config.Mode;
        IntervalNumeric.Value = _config.IdleIntervalSeconds;
        PixelsNumeric.Value = _config.MousePixels;
        CircularCheckBox.IsChecked = _config.CircularMouseMovement;
        StartImmediatelyCheckBox.IsChecked = _config.StartImmediatelyOnLaunch;
        NotificationCheckBox.IsChecked = _config.ShowNotification;
        StartupCheckBox.IsChecked = StartupManager.IsEnabled();
        ErrorText.IsVisible = false;
        UpdateRunningState();
    }

    private void StartButton_Click(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        if (_engine.IsRunning)
        {
            _engine.Stop();
            return;
        }

        if (!_engine.Start())
        {
            ShowError("Net Presence needs the Accessibility permission to simulate input. " +
                      "Enable it in System Settings → Privacy & Security → Accessibility, then press Start again.");
            InputPermission.OpenSettings();
        }
    }

    private void SaveButton_Click(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        _config.Mode = (PresenceMode)ModeComboBox.SelectedIndex;
        _config.IdleIntervalSeconds = (int)(IntervalNumeric.Value ?? 60);
        _config.MousePixels = (int)(PixelsNumeric.Value ?? 1);
        _config.CircularMouseMovement = CircularCheckBox.IsChecked ?? false;
        _config.StartImmediatelyOnLaunch = StartImmediatelyCheckBox.IsChecked ?? true;
        _config.ShowNotification = NotificationCheckBox.IsChecked ?? false;
        var launchOnStartup = StartupCheckBox.IsChecked ?? false;
        _engine.UpdateConfig(_config);

        if (!StartupManager.TryApply(launchOnStartup, out var error))
        {
            _config.LaunchOnStartup = StartupManager.IsEnabled();
            StartupCheckBox.IsChecked = _config.LaunchOnStartup;
            ConfigManager.Save(_config);
            ShowError($"Could not update launch on startup: {error}");
            return;
        }

        _config.LaunchOnStartup = launchOnStartup;
        ConfigManager.Save(_config);
        this.Hide();
    }

    private void CancelButton_Click(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        ApplyConfigToUI();
        this.Hide();
    }

    protected override void OnClosing(Avalonia.Controls.WindowClosingEventArgs e)
    {
        e.Cancel = true;
        ApplyConfigToUI();
        this.Hide();
    }
}