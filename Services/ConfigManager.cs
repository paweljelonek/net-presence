using System;
using System.Diagnostics;
using System.IO;
using System.Text.Json;
using NetPresence.Models;

namespace NetPresence.Services;

public static class ConfigManager
{
    private const string AppName = "net-presence";
    private const string ConfigFileName = "config.json";

    public static string GetConfigDirectory()
    {
        // Linux:   ~/.config/net-presence/
        // macOS:   ~/Library/Application Support/net-presence/
        // Windows: %APPDATA%\net-presence\
        var configDir = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        return Path.Combine(configDir, AppName);
    }

    public static string GetConfigPath() => Path.Combine(GetConfigDirectory(), ConfigFileName);

    public static AppConfig Load(string configPath)
    {
        if (!File.Exists(configPath))
            return new AppConfig();

        try
        {
            var json = File.ReadAllText(configPath);
            var config = JsonSerializer.Deserialize<AppConfig>(json) ?? new AppConfig();
            config.Normalize();
            return config;
        }
        catch (JsonException ex)
        {
            // The next save overwrites the file, so keep a copy of what the user had
            Trace.TraceWarning($"Invalid config '{configPath}', using defaults: {ex.Message}");
            BackUp(configPath);
            return new AppConfig();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Trace.TraceWarning($"Cannot read config '{configPath}', using defaults: {ex.Message}");
            return new AppConfig();
        }
    }

    private static void BackUp(string configPath)
    {
        try
        {
            File.Copy(configPath, configPath + ".bak", overwrite: true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Trace.TraceWarning($"Cannot back up config '{configPath}': {ex.Message}");
        }
    }

    public static void Save(AppConfig config, string configPath)
    {
        var dir = Path.GetDirectoryName(configPath)!;
        if (!Directory.Exists(dir))
            Directory.CreateDirectory(dir);

        var json = JsonSerializer.Serialize(config, new JsonSerializerOptions { WriteIndented = true });

        // Write to a temp file first so a crash mid-write never leaves a truncated config
        var tempPath = configPath + ".tmp";
        File.WriteAllText(tempPath, json);
        File.Move(tempPath, configPath, overwrite: true);
    }
}
