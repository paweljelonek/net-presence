using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Extensions.Time.Testing;
using NetPresence.Models;
using NetPresence.Services.Idle;
using NetPresence.Services.Input;
using NetPresence.Services.Notifications;
using NetPresence.Services.Presence;
using Xunit;

namespace NetPresence.Tests;

public class FakeIdleTimeStrategy : IIdleTimeStrategy
{
    public TimeSpan? IdleTime { get; set; } = TimeSpan.FromHours(1);

    // When set, replaces the constant IdleTime
    public Func<TimeSpan?>? Source { get; set; }

    public TimeSpan? GetIdleTime() => Source is null ? IdleTime : Source();
}

public class FakeInputSimulator : IInputSimulator
{
    public List<(int Dx, int Dy)> MouseMoves { get; } = new();
    public int KeyPresses { get; private set; }
    public int Scrolls { get; private set; }
    public Exception? ThrowOnPressKey { get; set; }

    public void MoveMouse(int dx, int dy) => MouseMoves.Add((dx, dy));
    public void PressKey()
    {
        if (ThrowOnPressKey is not null) throw ThrowOnPressKey;
        KeyPresses++;
    }

    public void Scroll() => Scrolls++;
}

public class FakeInputPermission : IInputPermission
{
    public bool Granted { get; set; } = true;
    public int OpenSettingsCalls { get; private set; }

    public bool IsGranted() => Granted;
    public void OpenSettings() => OpenSettingsCalls++;
}

public class FakeNotificationService : INotificationService
{
    public List<(string Title, string Message)> Notifications { get; } = new();

    public void ShowNotification(string title, string message) => Notifications.Add((title, message));
}

public class PresenceEngineTests : IDisposable
{
    private readonly FakeIdleTimeStrategy _idle = new();
    private readonly FakeInputSimulator _input = new();
    private readonly FakeTimeProvider _time = new();
    private readonly FakeInputPermission _permission = new();
    private readonly FakeNotificationService _notificationService = new();
    private readonly PresenceEngine _engine;

    public PresenceEngineTests()
    {
        _engine = new PresenceEngine(_idle, _input, _time, _permission, _notificationService);
        _engine.UpdateConfig(new AppConfig { IdleIntervalSeconds = 60 });
    }

    public void Dispose() => _engine.Dispose();

    // Small steps: within one Advance call, timer callbacks already see the final time
    private void AdvanceSeconds(int seconds)
    {
        for (var i = 0; i < seconds * 10; i++)
            _time.Advance(TimeSpan.FromMilliseconds(100));
    }

    // ── Start / Stop ────────────────────────────────────────────────────────

    [Fact]
    public void IsRunning_ByDefault_IsFalse()
        => Assert.False(_engine.IsRunning);

    [Fact]
    public void Start_WithPermission_StartsAndRaisesStateChanged()
    {
        var raised = 0;
        _engine.StateChanged += (_, _) => raised++;

        Assert.True(_engine.Start());

        Assert.True(_engine.IsRunning);
        Assert.Equal(1, raised);
    }

    [Fact]
    public void Start_WithoutPermission_ReturnsFalseAndDoesNotStart()
    {
        _permission.Granted = false;

        Assert.False(_engine.Start());
        Assert.False(_engine.IsRunning);

        AdvanceSeconds(120);
        Assert.Empty(_input.MouseMoves);
    }

    [Fact]
    public void Start_CalledTwice_RaisesStateChangedOnce()
    {
        var raised = 0;
        _engine.StateChanged += (_, _) => raised++;

        _engine.Start();
        _engine.Start();

        Assert.Equal(1, raised);
    }

    [Fact]
    public void Stop_StopsActions()
    {
        _engine.Start();
        _engine.Stop();

        AdvanceSeconds(300);

        Assert.False(_engine.IsRunning);
        Assert.Empty(_input.MouseMoves);
    }

    [Fact]
    public void Stop_WhenNotRunning_DoesNotRaiseStateChanged()
    {
        var raised = 0;
        _engine.StateChanged += (_, _) => raised++;

        _engine.Stop();

        Assert.Equal(0, raised);
    }

    [Fact]
    public void Dispose_StopsSilently()
    {
        _engine.Start();
        var raised = 0;
        _engine.StateChanged += (_, _) => raised++;

        _engine.Dispose();
        AdvanceSeconds(300);

        Assert.False(_engine.IsRunning);
        Assert.Equal(0, raised);
        Assert.Empty(_input.MouseMoves);
    }

    // ── Idle detection ──────────────────────────────────────────────────────

    [Fact]
    public void Tick_WhenUserIsActive_DoesNothing()
    {
        _idle.IdleTime = TimeSpan.FromSeconds(10);
        _engine.Start();

        AdvanceSeconds(60);

        Assert.Empty(_input.MouseMoves);
    }

    [Fact]
    public void Tick_WhenIdleLongEnough_PerformsAction()
    {
        _idle.IdleTime = TimeSpan.FromSeconds(60);
        var performed = new List<PresenceMode>();
        _engine.ActionPerformed += (_, mode) => performed.Add(mode);
        _engine.Start();

        AdvanceSeconds(60);

        Assert.NotEmpty(_input.MouseMoves);
        Assert.Equal(new[] { PresenceMode.Mouse }, performed);
    }

    [Fact]
    public void Tick_WhenIdleTimeUnknown_ActsEveryInterval()
    {
        _idle.IdleTime = null;
        _engine.Start();

        AdvanceSeconds(60);
        AdvanceSeconds(60);

        Assert.Equal(4, _input.MouseMoves.Count); // two ticks, there and back
    }

    [Fact]
    public void Tick_BeforeIntervalElapsed_DoesNothing()
    {
        _engine.Start();

        AdvanceSeconds(59);

        Assert.Empty(_input.MouseMoves);
    }

    [Fact]
    public void Tick_WhenOwnInputResetsIdleTime_StillActsEveryInterval()
    {
        // Like a real OS: simulated input counts as user input and is registered a moment after the tick
        var lastInput = _time.GetUtcNow();
        _idle.Source = () => _time.GetUtcNow() - lastInput;
        var actions = new List<DateTimeOffset>();
        _engine.ActionPerformed += (_, _) =>
        {
            actions.Add(_time.GetUtcNow());
            lastInput = _time.GetUtcNow() + TimeSpan.FromMilliseconds(20);
        };
        _engine.Start();

        AdvanceSeconds(605);

        Assert.Equal(10, actions.Count);
        Assert.All(actions.Zip(actions.Skip(1), (a, b) => b - a),
            gap => Assert.InRange(gap, TimeSpan.FromSeconds(60), TimeSpan.FromSeconds(60.5)));
    }

    [Fact]
    public void Tick_AfterUserActivity_ActsOneIntervalAfterLastInput()
    {
        var start = _time.GetUtcNow();
        var lastInput = start + TimeSpan.FromSeconds(50);
        _idle.Source = () => _time.GetUtcNow() - lastInput;
        DateTimeOffset? action = null;
        _engine.ActionPerformed += (_, _) => action ??= _time.GetUtcNow();
        _engine.Start();

        AdvanceSeconds(115);

        Assert.Equal(TimeSpan.FromSeconds(110), action - start);
    }

    [Fact]
    public void Tick_WhenActionThrows_KeepsRunningAndRetries()
    {
        _engine.UpdateConfig(new AppConfig { Mode = PresenceMode.Keyboard });
        _input.ThrowOnPressKey = new DllNotFoundException("uiohook");
        _engine.Start();

        AdvanceSeconds(60);
        Assert.True(_engine.IsRunning);

        _input.ThrowOnPressKey = null;
        AdvanceSeconds(60);
        Assert.Equal(1, _input.KeyPresses);
    }

    [Fact]
    public void Stop_DuringAction_DoesNotRearmTimer()
    {
        var actions = 0;
        _engine.ActionPerformed += (_, _) =>
        {
            actions++;
            _engine.Stop();
        };
        _engine.Start();

        AdvanceSeconds(300);

        Assert.False(_engine.IsRunning);
        Assert.Equal(1, actions);
    }

    // ── Modes ───────────────────────────────────────────────────────────────

    [Fact]
    public void MouseMode_MovesThereAndBack()
    {
        _engine.UpdateConfig(new AppConfig { Mode = PresenceMode.Mouse, MousePixels = 5 });
        _engine.Start();

        AdvanceSeconds(60);

        Assert.Equal(new[] { (5, 0), (-5, 0) }, _input.MouseMoves);
        Assert.Equal(0, _input.KeyPresses);
    }

    [Fact]
    public void MouseMode_Circular_ReturnsToStartingPoint()
    {
        _engine.UpdateConfig(new AppConfig { MousePixels = 10, CircularMouseMovement = true });
        _engine.Start();

        AdvanceSeconds(60);

        Assert.Equal(8, _input.MouseMoves.Count);
        Assert.Equal(0, _input.MouseMoves.Sum(m => m.Dx));
        Assert.Equal(0, _input.MouseMoves.Sum(m => m.Dy));
        Assert.Contains(_input.MouseMoves, m => m.Dy != 0);
    }

    [Fact]
    public void KeyboardMode_PressesKeyOnly()
    {
        _engine.UpdateConfig(new AppConfig { Mode = PresenceMode.Keyboard });
        _engine.Start();

        AdvanceSeconds(60);

        Assert.Equal(1, _input.KeyPresses);
        Assert.Empty(_input.MouseMoves);
        Assert.Equal(0, _input.Scrolls);
    }

    [Fact]
    public void BothMode_MovesMouseAndPressesKey()
    {
        _engine.UpdateConfig(new AppConfig { Mode = PresenceMode.Both });
        _engine.Start();

        AdvanceSeconds(60);

        Assert.NotEmpty(_input.MouseMoves);
        Assert.Equal(1, _input.KeyPresses);
    }

    [Fact]
    public void ScrollMode_ScrollsOnly()
    {
        _engine.UpdateConfig(new AppConfig { Mode = PresenceMode.Scroll });
        _engine.Start();

        AdvanceSeconds(60);

        Assert.Equal(1, _input.Scrolls);
        Assert.Empty(_input.MouseMoves);
        Assert.Equal(0, _input.KeyPresses);
    }

    // ── Config updates ──────────────────────────────────────────────────────

    [Fact]
    public void UpdateConfig_WhileRunning_AppliesNewIntervalAndMode()
    {
        _engine.Start();
        _engine.UpdateConfig(new AppConfig { IdleIntervalSeconds = 10, Mode = PresenceMode.Keyboard });

        AdvanceSeconds(10);

        Assert.Equal(1, _input.KeyPresses);
        Assert.Empty(_input.MouseMoves);
    }

    [Fact]
    public void UpdateConfig_MutatingConfigAfterwards_DoesNotAffectEngine()
    {
        var config = new AppConfig { Mode = PresenceMode.Scroll };
        _engine.UpdateConfig(config);
        config.Mode = PresenceMode.Keyboard;
        _engine.Start();

        AdvanceSeconds(60);

        Assert.Equal(1, _input.Scrolls);
        Assert.Equal(0, _input.KeyPresses);
    }

    // ── Notifications ───────────────────────────────────────────────────────

    [Fact]
    public void Tick_WithNotificationsEnabled_Notifies()
    {
        _engine.UpdateConfig(new AppConfig { ShowNotification = true });
        _engine.Start();

        AdvanceSeconds(60);

        var notification = Assert.Single(_notificationService.Notifications);
        Assert.Equal("Net Presence", notification.Title);
        Assert.Contains("mouse", notification.Message);
    }

    [Fact]
    public void Tick_WithNotificationsDisabled_DoesNotNotify()
    {
        _engine.Start();

        AdvanceSeconds(60);

        Assert.Empty(_notificationService.Notifications);
    }
}
