using System;
using System.Collections.Generic;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using NetPresence.Models;
using NetPresence.Services;
using NetPresence.Services.Input;
using NetPresence.Services.Presence;
using NetPresence.Services.Startup;

namespace NetPresence.ViewModels;

public partial class MainWindowViewModel : ObservableObject
{
    public const string PermissionRequiredMessage =
        "Net Presence needs the Accessibility permission to simulate input. " +
        "Enable it in System Settings → Privacy & Security → Accessibility, then press Start again.";

    private readonly PresenceEngine _engine;
    private readonly AppConfig _config;
    private readonly IConfigStore _configStore;
    private readonly IStartupService _startup;
    private readonly IInputPermission _inputPermission;

    [ObservableProperty]
    private PresenceMode _mode;

    [ObservableProperty]
    private decimal? _idleIntervalSeconds;

    [ObservableProperty]
    private decimal? _mousePixels;

    [ObservableProperty]
    private bool _circularMouseMovement;

    [ObservableProperty]
    private bool _startImmediatelyOnLaunch;

    [ObservableProperty]
    private bool _showNotification;

    [ObservableProperty]
    private bool _launchOnStartup;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(StartButtonText), nameof(StatusText))]
    private bool _isRunning;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasError))]
    private string? _errorMessage;

    public MainWindowViewModel(
        PresenceEngine engine,
        AppConfig config,
        IConfigStore configStore,
        IStartupService startup,
        IInputPermission inputPermission,
        IUiDispatcher dispatcher)
    {
        _engine = engine;
        _config = config;
        _configStore = configStore;
        _startup = startup;
        _inputPermission = inputPermission;

        _engine.StateChanged += (_, _) => dispatcher.Post(OnEngineStateChanged);
        Reload();
    }

    public IReadOnlyList<PresenceMode> Modes { get; } = Enum.GetValues<PresenceMode>();

    public string StartButtonText => IsRunning ? "Pause" : "Start";

    public string StatusText => IsRunning ? "Status: running" : "Status: stopped";

    public bool HasError => ErrorMessage is not null;

    // Raised when the window should hide (after Save or Cancel)
    public event EventHandler? CloseRequested;

    // Discards unsaved edits and shows the stored configuration
    public void Reload()
    {
        Mode = _config.Mode;
        IdleIntervalSeconds = _config.IdleIntervalSeconds;
        MousePixels = _config.MousePixels;
        CircularMouseMovement = _config.CircularMouseMovement;
        StartImmediatelyOnLaunch = _config.StartImmediatelyOnLaunch;
        ShowNotification = _config.ShowNotification;
        LaunchOnStartup = _startup.IsEnabled();
        ErrorMessage = null;
        IsRunning = _engine.IsRunning;
    }

    [RelayCommand]
    private void ToggleRunning()
    {
        if (_engine.IsRunning)
        {
            _engine.Stop();
            return;
        }

        if (!_engine.Start())
        {
            ErrorMessage = PermissionRequiredMessage;
            _inputPermission.OpenSettings();
        }
    }

    [RelayCommand]
    private void Save()
    {
        _config.Mode = Mode;
        _config.IdleIntervalSeconds = (int)(IdleIntervalSeconds ?? 60);
        _config.MousePixels = (int)(MousePixels ?? 1);
        _config.CircularMouseMovement = CircularMouseMovement;
        _config.StartImmediatelyOnLaunch = StartImmediatelyOnLaunch;
        _config.ShowNotification = ShowNotification;
        _engine.UpdateConfig(_config);

        if (!_startup.TryApply(LaunchOnStartup, out var error))
        {
            _config.LaunchOnStartup = _startup.IsEnabled();
            LaunchOnStartup = _config.LaunchOnStartup;
            var startupError = $"Could not update launch on startup: {error}";
            ErrorMessage = SaveConfig() is { } saveError ? $"{startupError}\n{saveError}" : startupError;
            return;
        }

        _config.LaunchOnStartup = LaunchOnStartup;
        ErrorMessage = SaveConfig();
        if (HasError)
            return;

        CloseRequested?.Invoke(this, EventArgs.Empty);
    }

    [RelayCommand]
    private void Cancel()
    {
        Reload();
        CloseRequested?.Invoke(this, EventArgs.Empty);
    }

    private void OnEngineStateChanged()
    {
        _config.IsRunning = _engine.IsRunning;
        IsRunning = _engine.IsRunning;
        // Also clears an outdated error, e.g. the missing permission after a successful start
        ErrorMessage = SaveConfig();
    }

    // Returns the error to show, or null on success
    private string? SaveConfig()
        => _configStore.TrySave(_config, out var error) ? null : $"Could not save settings: {error}";
}
