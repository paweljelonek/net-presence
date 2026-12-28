using System;
using System.Diagnostics;
using SharpHook;
using SharpHook.Data;
using SharpHook.Simulation;

namespace NetPresence.Services.Input;

public sealed class SharpHookInputSimulator : IInputSimulator, IDisposable
{
    // Shift alone does not type anything nor trigger shortcuts
    private const KeyCode NeutralKey = KeyCode.VcLeftShift;

    private readonly Lazy<EventSimulator?> _simulator = new(CreateSimulator);

    public void MoveMouse(int dx, int dy)
        => Simulate(s => s.SimulateMouseMovementRelative(ClampToShort(dx), ClampToShort(dy)));

    public void PressKey()
    {
        Simulate(s => s.SimulateKeyPress(NeutralKey));
        Simulate(s => s.SimulateKeyRelease(NeutralKey));
    }

    // One notch down and back up, so the scroll position does not drift
    public void Scroll()
    {
        Simulate(s => s.SimulateMouseWheel(-1, MouseWheelScrollDirection.Vertical, MouseWheelScrollType.UnitScroll));
        Simulate(s => s.SimulateMouseWheel(1, MouseWheelScrollDirection.Vertical, MouseWheelScrollType.UnitScroll));
    }

    public void Dispose()
    {
        if (_simulator.IsValueCreated)
            _simulator.Value?.Dispose();
    }

    private void Simulate(Func<EventSimulator, UioHookResult> action)
    {
        if (_simulator.Value is not { } simulator)
            return;

        var result = action(simulator);
        if (result != UioHookResult.Success)
            Trace.TraceWarning($"Input simulation failed: {result}");
    }

    private static EventSimulator? CreateSimulator()
    {
        try
        {
            return EventSimulator.Create("net-presence");
        }
        catch (HookException ex)
        {
            // Linux uinput backend may fail without access to /dev/uinput
            Trace.TraceWarning($"Cannot initialize input simulation: {ex.Message}");
            return null;
        }
    }

    private static short ClampToShort(int value) => (short)Math.Clamp(value, short.MinValue, short.MaxValue);
}
