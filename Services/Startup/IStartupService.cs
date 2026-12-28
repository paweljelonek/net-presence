namespace NetPresence.Services.Startup;

public interface IStartupService
{
    bool IsEnabled();

    // Returns false with a user-facing error when the system entry cannot be written
    bool TryApply(bool enable, out string? error);
}
