using NetPresence.Models;

namespace NetPresence.Services;

public class ConfigStore : IConfigStore
{
    private readonly string _configPath;

    public ConfigStore(string? configPath = null)
    {
        _configPath = configPath ?? ConfigManager.GetConfigPath();
    }

    public AppConfig Load() => ConfigManager.Load(_configPath);

    public void Save(AppConfig config) => ConfigManager.Save(config, _configPath);
}
