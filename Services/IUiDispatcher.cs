using System;
using Avalonia.Threading;

namespace NetPresence.Services;

// Lets view models marshal engine events to the UI thread without depending on Avalonia in tests
public interface IUiDispatcher
{
    void Post(Action action);
}

public class AvaloniaUiDispatcher : IUiDispatcher
{
    public void Post(Action action) => Dispatcher.UIThread.Post(action);
}
