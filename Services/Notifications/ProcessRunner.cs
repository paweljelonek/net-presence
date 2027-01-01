using System;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;

namespace NetPresence.Services.Notifications;

public class ProcessRunner : IProcessRunner
{
    public void Run(string fileName, params string[] arguments)
    {
        var path = ResolvePath(fileName, Environment.GetEnvironmentVariable("PATH"));
        if (path is null)
        {
            // e.g. notify-send is not installed
            Trace.TraceWarning($"Cannot find '{fileName}' in PATH");
            return;
        }

        var psi = new ProcessStartInfo
        {
            FileName = path,
            UseShellExecute = false,
            CreateNoWindow = true
        };
        foreach (var arg in arguments)
            psi.ArgumentList.Add(arg);

        try
        {
            using var process = Process.Start(psi);
        }
        catch (Win32Exception ex)
        {
            Trace.TraceWarning($"Failed to start '{fileName}': {ex.Message}");
        }
    }

    // Process.Start also looks in the application and the current directory, before PATH. Anyone able to
    // put a file there could have it executed, so only absolute PATH entries are searched.
    public static string? ResolvePath(string fileName, string? searchPath)
    {
        if (Path.IsPathFullyQualified(fileName))
            return fileName;

        return (searchPath ?? string.Empty)
            .Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries)
            .Where(Path.IsPathFullyQualified)
            .Select(dir => Path.Combine(dir, fileName))
            .FirstOrDefault(IsExecutable);
    }

    private static bool IsExecutable(string path)
    {
        const UnixFileMode anyExecute = UnixFileMode.UserExecute | UnixFileMode.GroupExecute | UnixFileMode.OtherExecute;
        return File.Exists(path) && (OperatingSystem.IsWindows() || (File.GetUnixFileMode(path) & anyExecute) != 0);
    }
}
