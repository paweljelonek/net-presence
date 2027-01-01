using System;
using System.IO;
using System.Linq;

namespace NetPresence.Services.Startup;

public class LinuxStartupStrategy : IStartupStrategy
{
    protected virtual string GetDesktopFilePath() => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "autostart", "net-presence.desktop");

    public bool IsEnabled() => File.Exists(GetDesktopFilePath());

    public void Enable(string executablePath)
    {
        // A line break would end the Exec entry and let the rest of the path add its own keys
        if (executablePath.Any(char.IsControl))
            throw new InvalidOperationException("The application path contains control characters.");

        var path = GetDesktopFilePath();
        var dir = Path.GetDirectoryName(path)!;
        if (!Directory.Exists(dir))
            Directory.CreateDirectory(dir);

        var content = $"""
            [Desktop Entry]
            Type=Application
            Name=Net Presence
            Exec={QuoteExecArgument(executablePath)}
            Hidden=false
            NoDisplay=false
            X-GNOME-Autostart-enabled=true
            """;

        File.WriteAllText(path, content);
    }

    // Desktop Entry spec: quote the argument, escape reserved characters inside quotes,
    // then apply the string-level backslash escape; '%' is a field code prefix.
    private static string QuoteExecArgument(string value)
    {
        var quoted = value
            .Replace("\\", "\\\\")
            .Replace("\"", "\\\"")
            .Replace("`", "\\`")
            .Replace("$", "\\$");

        return "\"" + quoted.Replace("\\", "\\\\").Replace("%", "%%") + "\"";
    }

    public void Disable()
    {
        var path = GetDesktopFilePath();
        if (File.Exists(path))
            File.Delete(path);
    }
}
