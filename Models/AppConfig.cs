using System;
using System.Text.Json.Serialization;

namespace NetPresence.Models;

public class AppConfig
{
    [JsonPropertyName("mode")]
    public PresenceMode Mode { get; set; } = PresenceMode.Mouse;

    [JsonPropertyName("idle_interval_seconds")]
    public int IdleIntervalSeconds { get; set; } = 60;

    [JsonPropertyName("mouse_pixels")]
    public int MousePixels { get; set; } = 1;

    [JsonPropertyName("circular_mouse_movement")]
    public bool CircularMouseMovement { get; set; } = false;

    [JsonPropertyName("start_immediately_on_launch")]
    public bool StartImmediatelyOnLaunch { get; set; } = true;

    [JsonPropertyName("show_notification")]
    public bool ShowNotification { get; set; } = false;

    [JsonPropertyName("launch_on_startup")]
    public bool LaunchOnStartup { get; set; } = false;

    [JsonPropertyName("is_running")]
    public bool IsRunning { get; set; } = false;

    // Brings hand-edited values back to the ranges offered by the settings window (MainWindow.axaml)
    public void Normalize()
    {
        if (!Enum.IsDefined(Mode))
            Mode = PresenceMode.Mouse;
        IdleIntervalSeconds = Math.Clamp(IdleIntervalSeconds, 5, 3600);
        MousePixels = Math.Clamp(MousePixels, 1, 100);
    }

    // StartImmediatelyOnLaunch wins; otherwise restore the state from the last session
    public bool ShouldStartRunning() => StartImmediatelyOnLaunch || IsRunning;
}
