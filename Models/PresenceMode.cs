using System.Text.Json;
using System.Text.Json.Serialization;

namespace NetPresence.Models;

[JsonConverter(typeof(PresenceModeJsonConverter))]
public enum PresenceMode
{
    Mouse = 0,
    Keyboard = 1,
    Both = 2,
    Scroll = 3
}

// Writes "mouse", "keyboard", ...; still reads the numeric values used by older configs
public class PresenceModeJsonConverter() : JsonStringEnumConverter<PresenceMode>(JsonNamingPolicy.SnakeCaseLower);
