using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;

namespace NetPresence.Services;

// License texts embedded in the assembly, so they are available offline
public static class LicenseTexts
{
    private const string ResourcePrefix = "licenses/";
    private const string AppLicense = "LICENSE";
    private const string ThirdPartyNotices = "THIRD-PARTY-NOTICES.txt";

    private static readonly Assembly Assembly = typeof(LicenseTexts).Assembly;

    // The app's own license first, then the third-party summary, then the rest
    public static IReadOnlyList<string> Names { get; } = Assembly.GetManifestResourceNames()
        .Where(name => name.StartsWith(ResourcePrefix, StringComparison.Ordinal))
        .Select(name => name[ResourcePrefix.Length..])
        .OrderBy(name => name switch { AppLicense => 0, ThirdPartyNotices => 1, _ => 2 })
        .ThenBy(name => name, StringComparer.Ordinal)
        .ToList();

    public static string Read(string name)
    {
        using var stream = Assembly.GetManifestResourceStream(ResourcePrefix + name)
            ?? throw new ArgumentException($"Unknown license text: {name}", nameof(name));
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }
}
