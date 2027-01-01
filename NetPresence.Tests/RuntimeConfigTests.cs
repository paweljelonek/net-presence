using System;
using System.IO;
using System.Text.Json;
using Xunit;

namespace NetPresence.Tests;

public class RuntimeConfigTests
{
    // Checks the built application: the setting only works when it ends up in runtimeconfig.json
    [Fact]
    public void StartupHooks_AreDisabled()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "NetPresence.runtimeconfig.json");
        using var json = JsonDocument.Parse(File.ReadAllText(path));

        var supported = json.RootElement.GetProperty("runtimeOptions").GetProperty("configProperties")
            .GetProperty("System.StartupHookProvider.IsSupported").GetBoolean();

        Assert.False(supported);
    }
}
