using System;
using System.IO;

namespace NetPresence.Services;

// Exclusive lock on a file in the config directory. The OS releases it when the
// process exits (even on a crash), so a stale lock file never blocks a new start.
public sealed class SingleInstanceLock : IDisposable
{
    private const string LockFileName = "net-presence.lock";

    private readonly FileStream _stream;

    private SingleInstanceLock(FileStream stream)
    {
        _stream = stream;
    }

    public static SingleInstanceLock? TryAcquire()
        => TryAcquire(Path.Combine(ConfigManager.GetConfigDirectory(), LockFileName));

    public static SingleInstanceLock? TryAcquire(string lockPath)
    {
        var dir = Path.GetDirectoryName(lockPath)!;
        if (!Directory.Exists(dir))
            Directory.CreateDirectory(dir);

        try
        {
            return new SingleInstanceLock(
                new FileStream(lockPath, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None));
        }
        catch (IOException)
        {
            return null;
        }
    }

    public void Dispose() => _stream.Dispose();
}
