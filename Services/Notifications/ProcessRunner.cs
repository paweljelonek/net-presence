using System.ComponentModel;
using System.Diagnostics;

namespace NetPresence.Services.Notifications;

public class ProcessRunner : IProcessRunner
{
    public void Run(string fileName, params string[] arguments)
    {
        var psi = new ProcessStartInfo
        {
            FileName = fileName,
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
            // e.g. notify-send is not installed
            Trace.TraceWarning($"Failed to start '{fileName}': {ex.Message}");
        }
    }
}
