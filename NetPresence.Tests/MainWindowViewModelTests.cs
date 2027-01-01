using System;
using System.Collections.Generic;
using System.ComponentModel;
using Microsoft.Extensions.Time.Testing;
using NetPresence.Models;
using NetPresence.Services;
using NetPresence.Services.Presence;
using NetPresence.Services.Startup;
using NetPresence.ViewModels;
using Xunit;

namespace NetPresence.Tests;

public class FakeConfigStore : IConfigStore
{
    public List<AppConfig> Saved { get; } = new();

    public AppConfig Load() => new();

    public string? SaveError { get; set; }

    public bool TrySave(AppConfig config, out string? error)
    {
        error = SaveError;
        if (error is not null)
            return false;

        // Snapshot the values at the time of saving
        Saved.Add(new AppConfig
        {
            Mode = config.Mode,
            IdleIntervalSeconds = config.IdleIntervalSeconds,
            MousePixels = config.MousePixels,
            CircularMouseMovement = config.CircularMouseMovement,
            StartImmediatelyOnLaunch = config.StartImmediatelyOnLaunch,
            ShowNotification = config.ShowNotification,
            LaunchOnStartup = config.LaunchOnStartup,
            IsRunning = config.IsRunning
        });
        return true;
    }
}

public class ImmediateDispatcher : IUiDispatcher
{
    public void Post(Action action) => action();
}

public class MainWindowViewModelTests : IDisposable
{
    private readonly FakeInputSimulator _input = new();
    private readonly FakeTimeProvider _time = new();
    private readonly FakeInputPermission _permission = new();
    private readonly FakeStartupStrategy _startupStrategy = new();
    private readonly FakeConfigStore _store = new();
    private readonly PresenceEngine _engine;
    private readonly AppConfig _config = new()
    {
        Mode = PresenceMode.Keyboard,
        IdleIntervalSeconds = 120,
        MousePixels = 7,
        CircularMouseMovement = true,
        StartImmediatelyOnLaunch = false,
        ShowNotification = true
    };

    public MainWindowViewModelTests()
    {
        _engine = new PresenceEngine(new FakeIdleTimeStrategy(), _input, _time, _permission, new FakeNotificationService());
    }

    public void Dispose() => _engine.Dispose();

    private MainWindowViewModel CreateViewModel()
        => new(_engine, _config, _store, new StartupService(_startupStrategy, () => "/opt/net-presence"),
               _permission, new ImmediateDispatcher());

    // ── Loading ─────────────────────────────────────────────────────────────

    [Fact]
    public void Constructor_LoadsValuesFromConfig()
    {
        _startupStrategy.Enabled = true;

        var vm = CreateViewModel();

        Assert.Equal(PresenceMode.Keyboard, vm.Mode);
        Assert.Equal(120, vm.IdleIntervalSeconds);
        Assert.Equal(7, vm.MousePixels);
        Assert.True(vm.CircularMouseMovement);
        Assert.False(vm.StartImmediatelyOnLaunch);
        Assert.True(vm.ShowNotification);
        Assert.True(vm.LaunchOnStartup); // from the system, not the config
        Assert.False(vm.IsRunning);
        Assert.False(vm.HasError);
    }

    [Fact]
    public void Modes_ContainsAllPresenceModes()
        => Assert.Equal(Enum.GetValues<PresenceMode>(), CreateViewModel().Modes);

    // ── Start / Pause ───────────────────────────────────────────────────────

    [Fact]
    public void ToggleRunning_StartsEngineAndPersistsState()
    {
        var vm = CreateViewModel();

        vm.ToggleRunningCommand.Execute(null);

        Assert.True(_engine.IsRunning);
        Assert.True(vm.IsRunning);
        Assert.Equal("Pause", vm.StartButtonText);
        Assert.Equal("Status: running", vm.StatusText);
        Assert.True(_store.Saved[^1].IsRunning);
    }

    [Fact]
    public void ToggleRunning_WhenRunning_StopsEngine()
    {
        var vm = CreateViewModel();
        vm.ToggleRunningCommand.Execute(null);

        vm.ToggleRunningCommand.Execute(null);

        Assert.False(_engine.IsRunning);
        Assert.Equal("Start", vm.StartButtonText);
        Assert.False(_store.Saved[^1].IsRunning);
    }

    [Fact]
    public void ToggleRunning_WithoutPermission_ShowsErrorAndOpensSettings()
    {
        _permission.Granted = false;
        var vm = CreateViewModel();

        vm.ToggleRunningCommand.Execute(null);

        Assert.False(vm.IsRunning);
        Assert.True(vm.HasError);
        Assert.Equal(MainWindowViewModel.PermissionRequiredMessage, vm.ErrorMessage);
        Assert.Equal(1, _permission.OpenSettingsCalls);
    }

    [Fact]
    public void EngineStartedElsewhere_UpdatesViewModel()
    {
        var vm = CreateViewModel();
        var changed = new List<string?>();
        vm.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

        _engine.Start(); // e.g. from the tray menu

        Assert.True(vm.IsRunning);
        Assert.Contains(nameof(vm.StartButtonText), changed);
        Assert.Contains(nameof(vm.StatusText), changed);
    }

    // ── Save / Cancel ───────────────────────────────────────────────────────

    [Fact]
    public void Save_WritesConfigAppliesStartupAndRequestsClose()
    {
        var vm = CreateViewModel();
        var closeRequested = false;
        vm.CloseRequested += (_, _) => closeRequested = true;

        vm.Mode = PresenceMode.Scroll;
        vm.IdleIntervalSeconds = 30;
        vm.MousePixels = 3;
        vm.LaunchOnStartup = true;
        vm.SaveCommand.Execute(null);

        var saved = Assert.Single(_store.Saved);
        Assert.Equal(PresenceMode.Scroll, saved.Mode);
        Assert.Equal(30, saved.IdleIntervalSeconds);
        Assert.Equal(3, saved.MousePixels);
        Assert.True(saved.LaunchOnStartup);
        Assert.True(_startupStrategy.Enabled);
        Assert.True(closeRequested);
    }

    [Fact]
    public void Save_PushesNewSettingsToEngine()
    {
        var vm = CreateViewModel();
        vm.Mode = PresenceMode.Scroll;
        vm.IdleIntervalSeconds = 10;
        vm.SaveCommand.Execute(null);
        vm.ToggleRunningCommand.Execute(null);

        _time.Advance(TimeSpan.FromSeconds(10));

        Assert.Equal(1, _input.Scrolls);
    }

    [Fact]
    public void Save_WhenStartupFails_KeepsWindowOpenAndShowsError()
    {
        _startupStrategy.ThrowOnChange = new UnauthorizedAccessException("denied");
        var vm = CreateViewModel();
        var closeRequested = false;
        vm.CloseRequested += (_, _) => closeRequested = true;

        vm.LaunchOnStartup = true;
        vm.SaveCommand.Execute(null);

        Assert.False(closeRequested);
        Assert.Equal("Could not update launch on startup: denied", vm.ErrorMessage);
        Assert.False(vm.LaunchOnStartup); // reverted to the real system state
        Assert.False(_store.Saved[^1].LaunchOnStartup);
    }

    [Fact]
    public void Save_WhenConfigCannotBeWritten_KeepsWindowOpenAndShowsError()
    {
        _store.SaveError = "disk full";
        var vm = CreateViewModel();
        var closeRequested = false;
        vm.CloseRequested += (_, _) => closeRequested = true;

        vm.SaveCommand.Execute(null);

        Assert.False(closeRequested);
        Assert.Equal("Could not save settings: disk full", vm.ErrorMessage);
    }

    [Fact]
    public void Save_WhenStartupAndConfigFail_ShowsBothErrors()
    {
        _store.SaveError = "disk full";
        _startupStrategy.ThrowOnChange = new UnauthorizedAccessException("denied");
        var vm = CreateViewModel();

        vm.SaveCommand.Execute(null);

        Assert.Contains("denied", vm.ErrorMessage);
        Assert.Contains("disk full", vm.ErrorMessage);
    }

    [Fact]
    public void ToggleRunning_WhenStateCannotBeSaved_StartsAndShowsError()
    {
        _store.SaveError = "disk full";
        var vm = CreateViewModel();

        vm.ToggleRunningCommand.Execute(null);

        Assert.True(vm.IsRunning);
        Assert.Equal("Could not save settings: disk full", vm.ErrorMessage);
    }

    [Fact]
    public void ToggleRunning_AfterPermissionGranted_ClearsError()
    {
        _permission.Granted = false;
        var vm = CreateViewModel();
        vm.ToggleRunningCommand.Execute(null);
        Assert.True(vm.HasError);

        _permission.Granted = true;
        vm.ToggleRunningCommand.Execute(null);

        Assert.True(vm.IsRunning);
        Assert.False(vm.HasError);
    }

    [Fact]
    public void Cancel_DiscardsEditsAndRequestsClose()
    {
        var vm = CreateViewModel();
        var closeRequested = false;
        vm.CloseRequested += (_, _) => closeRequested = true;

        vm.Mode = PresenceMode.Both;
        vm.IdleIntervalSeconds = 999;
        vm.CancelCommand.Execute(null);

        Assert.Equal(PresenceMode.Keyboard, vm.Mode);
        Assert.Equal(120, vm.IdleIntervalSeconds);
        Assert.Empty(_store.Saved);
        Assert.True(closeRequested);
    }

    [Fact]
    public void Reload_ClearsError()
    {
        _permission.Granted = false;
        var vm = CreateViewModel();
        vm.ToggleRunningCommand.Execute(null);

        vm.Reload();

        Assert.False(vm.HasError);
    }
}
