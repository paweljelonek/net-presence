using NetPresence.Models;

namespace NetPresence.Services;

public interface IConfigStore
{
    AppConfig Load();

    // Returns false with a user-facing error when the file cannot be written
    bool TrySave(AppConfig config, out string? error);
}
