using System;
using System.IO;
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

    public bool TrySave(AppConfig config, out string? error)
    {
        try
        {
            ConfigManager.Save(config, _configPath);
            error = null;
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            error = ex.Message;
            return false;
        }
    }
}
