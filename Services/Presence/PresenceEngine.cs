using System;
using System.Diagnostics;
using System.Threading;
using NetPresence.Models;
using NetPresence.Services.Idle;
using NetPresence.Services.Input;
using NetPresence.Services.Notifications;

namespace NetPresence.Services.Presence;

public sealed class PresenceEngine : IDisposable
{
    private const int CircleSteps = 8;

    // Lower bound for re-checks, idle time reported by the OS may lag a few milliseconds behind the timer
    private static readonly TimeSpan MinDelay = TimeSpan.FromMilliseconds(100);

    private readonly IIdleTimeStrategy _idleTime;
    private readonly IInputSimulator _input;
    private readonly TimeProvider _timeProvider;
    private readonly IInputPermission _inputPermission;
    private readonly INotificationService _notifications;
    private readonly object _lock = new();

    private ITimer? _timer;
    private Settings _settings = Settings.From(new AppConfig());

    public PresenceEngine(
        IIdleTimeStrategy idleTime,
        IInputSimulator input,
        TimeProvider timeProvider,
        IInputPermission inputPermission,
        INotificationService notifications)
    {
        _idleTime = idleTime;
        _input = input;
        _timeProvider = timeProvider;
        _inputPermission = inputPermission;
        _notifications = notifications;
    }

    public bool IsRunning
    {
        get { lock (_lock) return _timer is not null; }
    }

    // Raised on the thread that called Start/Stop
    public event EventHandler? StateChanged;

    // Raised on a timer thread
    public event EventHandler<PresenceMode>? ActionPerformed;

    public void UpdateConfig(AppConfig config)
    {
        lock (_lock)
        {
            _settings = Settings.From(config);
            _timer?.Change(_settings.Interval, Timeout.InfiniteTimeSpan);
        }
    }

    // Returns false when the OS does not allow simulating input (macOS Accessibility)
    public bool Start()
    {
        if (!_inputPermission.IsGranted())
            return false;

        lock (_lock)
        {
            if (_timer is not null)
                return true;

            _timer = _timeProvider.CreateTimer(_ => Tick(), null, _settings.Interval, Timeout.InfiniteTimeSpan);
        }

        StateChanged?.Invoke(this, EventArgs.Empty);
        return true;
    }

    public void Stop()
    {
        lock (_lock)
        {
            if (_timer is null)
                return;

            _timer.Dispose();
            _timer = null;
        }

        StateChanged?.Invoke(this, EventArgs.Empty);
    }

    // Silent stop: no StateChanged, so shutting down does not persist is_running = false.
    // The input simulator is owned (and disposed) by the DI container.
    public void Dispose()
    {
        lock (_lock)
        {
            _timer?.Dispose();
            _timer = null;
        }
    }

    // The timer is one-shot and re-armed after every tick. A fixed period would skip every other
    // interval: our own input resets the idle time, so the next tick would come slightly too early.
    private void Tick()
    {
        ITimer timer;
        Settings settings;
        lock (_lock)
        {
            if (_timer is null)
                return;
            timer = _timer;
            settings = _settings;
        }

        var delay = settings.Interval;
        try
        {
            // User was active: check again when the interval since the last input is over.
            // Unknown idle time means: act on every interval.
            if (_idleTime.GetIdleTime() is { } idle && idle < settings.Interval)
                delay = settings.Interval - idle;
            else
                Act(settings);
        }
        catch (Exception ex)
        {
            // An exception on a timer thread would terminate the process
            Trace.TraceError($"Presence action failed: {ex}");
        }

        lock (_lock)
        {
            // Stopped or restarted in the meantime: this timer is no longer ours to arm
            if (!ReferenceEquals(_timer, timer))
                return;

            // Settings changed in the meantime: count the new interval from now
            if (!ReferenceEquals(_settings, settings))
                delay = _settings.Interval;

            timer.Change(delay < MinDelay ? MinDelay : delay, Timeout.InfiniteTimeSpan);
        }
    }

    private void Act(Settings settings)
    {
        Perform(settings);
        ActionPerformed?.Invoke(this, settings.Mode);

        if (settings.ShowNotification)
            _notifications.ShowNotification("Net Presence", $"Presence kept ({settings.Mode.ToString().ToLowerInvariant()}) at {_timeProvider.GetLocalNow():HH:mm:ss}");
    }

    private void Perform(Settings settings)
    {
        switch (settings.Mode)
        {
            case PresenceMode.Mouse:
                MoveMouse(settings);
                break;
            case PresenceMode.Keyboard:
                _input.PressKey();
                break;
            case PresenceMode.Both:
                MoveMouse(settings);
                _input.PressKey();
                break;
            case PresenceMode.Scroll:
                _input.Scroll();
                break;
        }
    }

    // Every movement returns the cursor to where it started
    private void MoveMouse(Settings settings)
    {
        if (!settings.Circular)
        {
            _input.MoveMouse(settings.Pixels, 0);
            _input.MoveMouse(-settings.Pixels, 0);
            return;
        }

        var (prevX, prevY) = PointOnCircle(settings.Pixels, 0);
        for (var step = 1; step <= CircleSteps; step++)
        {
            var (x, y) = PointOnCircle(settings.Pixels, step);
            _input.MoveMouse(x - prevX, y - prevY);
            (prevX, prevY) = (x, y);
        }
    }

    private static (int X, int Y) PointOnCircle(int radius, int step)
    {
        var angle = 2 * Math.PI * step / CircleSteps;
        return ((int)Math.Round(radius * Math.Cos(angle)), (int)Math.Round(radius * Math.Sin(angle)));
    }

    // Immutable snapshot, AppConfig is mutated by the UI
    private sealed record Settings(PresenceMode Mode, TimeSpan Interval, int Pixels, bool Circular, bool ShowNotification)
    {
        public static Settings From(AppConfig config) => new(
            config.Mode,
            TimeSpan.FromSeconds(Math.Max(1, config.IdleIntervalSeconds)),
            Math.Max(1, config.MousePixels),
            config.CircularMouseMovement,
            config.ShowNotification);
    }
}
