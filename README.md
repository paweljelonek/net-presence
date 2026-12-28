# Net Presence

![Status: Unstable](https://img.shields.io/badge/status-unstable-red)
![Work in progress](https://img.shields.io/badge/work%20in%20progress-%F0%9F%9A%A7-orange)

> [!WARNING]
> **Disclaimer:** This project is highly unstable and represents a very early version of the application. Use at your own risk.

> [!NOTE]
> This application is being developed in our free time purely for fun. We don't have a planned release date, and we can't promise that a stable version will ever see the light of day. Above all, this is a collaborative, hobbyist project meant for experimenting, learning, and helping us grow as developers.

A multi-platform .NET desktop application with a system tray icon, designed as a template/starting point for a keep-presence or similar tool. 

## Inspiration
This project draws heavy inspiration from the following open-source projects:
- https://github.com/carrot69/keep-presence
- https://github.com/paweljelonek/keep-presence-gui

## Features
- Built with [Avalonia UI](https://avaloniaui.net/) for cross-platform support (Windows, macOS, Linux).
- System tray icon with basic context menu.
- Launch at system startup (configurable via the settings window):
  - **macOS** – LaunchAgent plist: `~/Library/LaunchAgents/dev.jazzcat.net-presence.plist`
  - **Windows** – Registry key: `HKCU\Software\Microsoft\Windows\CurrentVersion\Run`
  - **Linux** – XDG autostart entry: `~/.config/autostart/net-presence.desktop`
  - The checkbox reflects the actual system state; if the entry cannot be written, an error is shown in the settings window.
- Native notifications (macOS `osascript`, Windows PowerShell balloon tip, Linux `notify-send`). On Linux, install `libnotify` (`notify-send`) to see them; if it is missing, notifications are skipped without crashing the app.
- Extensible, minimalistic base setup.

## Getting Started

### Prerequisites
- [.NET 8.0 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)

### Build and Run
To run the application locally:
```bash
dotnet run
```

To build a release version:
```bash
dotnet build -c Release
```

## Testing

To run the unit tests:
```bash
dotnet test
```

## Configuration
The application automatically saves user settings to a `config.json` file. Depending on your operating system, the configuration file is securely stored in your user's standard application data directory:
- **Linux:** `~/.config/net-presence/config.json`
- **macOS:** `~/.config/net-presence/config.json`
- **Windows:** `%APPDATA%\net-presence\config.json` (usually `C:\Users\<User>\AppData\Roaming\net-presence\config.json`)

Notes:
- `mode` is stored as a string: `mouse`, `keyboard`, `both` or `scroll` (numeric values from older versions are still accepted).
- On launch the app starts running if `start_immediately_on_launch` is `true`; otherwise it restores the last state saved in `is_running`.

## License
This project is licensed under the MIT License - see the [LICENSE](LICENSE) file for details.
