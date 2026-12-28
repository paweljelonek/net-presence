using System;
using System.Threading;
using NetPresence.Models;
using NetPresence.Services.Idle;
using NetPresence.Services.Input;
using NetPresence.Services.Notifications;

namespace NetPresence.Services.Presence;

public sealed class PresenceEngine : IDisposable
{
    private const int CircleSteps = 8;

    private readonly IIdleTimeStrategy _idleTime;
    private readonly IInputSimulator _input;
    private readonly TimeProvider _timeProvider;
    private readonly Func<bool> _hasInputPermission;
    private readonly Action<string, string> _notify;
    private readonly object _lock = new();

    private ITimer? _timer;
    private Settings _settings = Settings.From(new AppConfig());

    public PresenceEngine(
        IIdleTimeStrategy? idleTime = null,
        IInputSimulator? input = null,
        TimeProvider? timeProvider = null,
        Func<bool>? hasInputPermission = null,
        Action<string, string>? notify = null)
    {
        _idleTime = idleTime ?? IdleTimeManager.Strategy;
        _input = input ?? new SharpHookInputSimulator();
        _timeProvider = timeProvider ?? TimeProvider.System;
        _hasInputPermission = hasInputPermission ?? InputPermission.IsGranted;
        _notify = notify ?? NotificationManager.ShowNotification;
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
            _timer?.Change(_settings.Interval, _settings.Interval);
        }
    }

    // Returns false when the OS does not allow simulating input (macOS Accessibility)
    public bool Start()
    {
        if (!_hasInputPermission())
            return false;

        lock (_lock)
        {
            if (_timer is not null)
                return true;

            _timer = _timeProvider.CreateTimer(_ => Tick(), null, _settings.Interval, _settings.Interval);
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

    public void Dispose()
    {
        Stop();
        (_input as IDisposable)?.Dispose();
    }

    private void Tick()
    {
        Settings settings;
        lock (_lock)
        {
            if (_timer is null)
                return;
            settings = _settings;
        }

        // User is active, nothing to do. Unknown idle time means: act on every interval.
        if (_idleTime.GetIdleTime() is { } idle && idle < settings.Interval)
            return;

        Perform(settings);
        ActionPerformed?.Invoke(this, settings.Mode);

        if (settings.ShowNotification)
            _notify("Net Presence", $"Presence kept ({settings.Mode.ToString().ToLowerInvariant()}) at {_timeProvider.GetLocalNow():HH:mm:ss}");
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
