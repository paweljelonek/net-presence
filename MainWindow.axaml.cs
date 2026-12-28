using Avalonia.Controls;
using NetPresence.Models;
using NetPresence.Services;
using NetPresence.Services.Startup;

namespace NetPresence;

public partial class MainWindow : Window
{
    private AppConfig _config;
    private bool _isRunning = false;

    public MainWindow()
    {
        InitializeComponent();
        _config = ConfigManager.Load();
        _config.IsRunning = _config.ShouldStartRunning();
        ApplyConfigToUI();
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
        _isRunning = _config.IsRunning;
        StartButton.Content = _isRunning ? "Pause" : "Start";
        StatusText.Text = _isRunning ? "Status: running" : "Status: stopped";
    }

    private void StartButton_Click(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        _isRunning = !_isRunning;
        StartButton.Content = _isRunning ? "Pause" : "Start";
        StatusText.Text = _isRunning ? "Status: running" : "Status: stopped";
        _config.IsRunning = _isRunning;
        ConfigManager.Save(_config);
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

        if (!StartupManager.TryApply(launchOnStartup, out var error))
        {
            _config.LaunchOnStartup = StartupManager.IsEnabled();
            StartupCheckBox.IsChecked = _config.LaunchOnStartup;
            ConfigManager.Save(_config);
            ErrorText.Text = $"Could not update launch on startup: {error}";
            ErrorText.IsVisible = true;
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