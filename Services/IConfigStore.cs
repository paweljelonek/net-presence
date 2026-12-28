using NetPresence.Models;

namespace NetPresence.Services;

public interface IConfigStore
{
    AppConfig Load();
    void Save(AppConfig config);
}
