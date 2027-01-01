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
- System tray icon with a context menu (Start/Pause, Show window, About, Exit). The icon and tooltip show whether the app is running or paused.
- Single instance: starting the app again while it is running exits immediately (lock file `net-presence.lock` in the config directory).
- Keeps you "present" while you are away: when no user input has been detected for the configured idle interval, the app simulates a tiny bit of activity (input is simulated with [SharpHook](https://github.com/TolikPylypchuk/SharpHook)). Modes:
  - **Mouse** – moves the cursor by *Mouse movement (px)* and back (or along a small circle with *Circular mouse movement*),
  - **Keyboard** – presses and releases Shift,
  - **Both** – mouse and keyboard,
  - **Scroll** – scrolls one notch down and back up.
- Idle time detection: Windows `GetLastInputInfo`, macOS CoreGraphics, Linux X11 (XScreenSaver extension, `libXss`).
- Launch at system startup (configurable via the settings window):
  - **macOS** – LaunchAgent plist: `~/Library/LaunchAgents/dev.jazzcat.net-presence.plist`
  - **Windows** – Registry key: `HKCU\Software\Microsoft\Windows\CurrentVersion\Run`
  - **Linux** – XDG autostart entry: `~/.config/autostart/net-presence.desktop`
  - The checkbox reflects the actual system state; if the entry cannot be written, an error is shown in the settings window.
- Native notifications (macOS `osascript`, Windows PowerShell balloon tip, Linux `notify-send`). On Linux, install `libnotify` (`notify-send`) to see them; if it is missing, notifications are skipped without crashing the app.
- Extensible, minimalistic base setup.

## Platform notes
- **macOS** – simulating input requires the **Accessibility** permission (System Settings → Privacy & Security → Accessibility). The app checks it before starting and opens the settings pane if it is missing. When running via `dotnet run`, the permission has to be granted to your terminal app.
- **Linux (Wayland)** – there is no portable way to read the idle time, so the app acts on every interval regardless of user activity. Input simulation may require access to `/dev/uinput`.
- **Linux (X11)** – install `libxss1` (Debian/Ubuntu) or `libXScrnSaver` (Fedora) for idle detection.

## Architecture
- **MVVM** – `ViewModels/MainWindowViewModel` (CommunityToolkit.Mvvm) holds the settings window logic; `MainWindow.axaml` uses compiled bindings and the code-behind only hides the window.
- **Dependency injection** – all services are registered in `Services/ServiceCollectionExtensions.AddNetPresence()` (Microsoft.Extensions.DependencyInjection). Platform-specific strategies (notifications, launch at startup, idle time) are chosen there once.
- **Core** – `PresenceEngine` runs the idle check timer and performs the presence actions; the tray menu and the settings window both observe its `StateChanged` event.

## Getting Started

### Prerequisites
- [.NET 10.0 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)

### Build and Run
To run the application locally:
```bash
dotnet run
```

To build a release version:
```bash
dotnet build -c Release
```

### Packaging
- Self-contained build (Windows / Linux). Native libraries stay next to the executable, so keep the whole directory together:
  ```bash
  dotnet publish NetPresence.csproj -c Release -r win-x64 --self-contained -p:PublishSingleFile=true
  ```
- macOS app bundle (`Net Presence.app`, tray-only via `LSUIElement`, ad-hoc signed):
  ```bash
  ./packaging/macos/build-app.sh osx-arm64 0.1.0
  ```

## Releases
Pushing a tag like `v0.1.0` runs the tests on all platforms and publishes a GitHub pre-release with builds for `win-x64`, `linux-x64`, `osx-arm64` and `osx-x64`. The app version (shown in *About*) is derived from git tags by [MinVer](https://github.com/adamralph/minver).

> [!NOTE]
> macOS builds are not notarized. After downloading, remove the quarantine flag: `xattr -dr com.apple.quarantine "Net Presence.app"`. Because the bundle is only ad-hoc signed, the Accessibility permission may need to be granted again after updating.

## Testing

To run the unit tests:
```bash
dotnet test
```

## Configuration
The application automatically saves user settings to a `config.json` file. Depending on your operating system, the configuration file is securely stored in your user's standard application data directory:
- **Linux:** `~/.config/net-presence/config.json`
- **macOS:** `~/Library/Application Support/net-presence/config.json`
- **Windows:** `%APPDATA%\net-presence\config.json` (usually `C:\Users\<User>\AppData\Roaming\net-presence\config.json`)

Notes:
- `mode` is stored as a string: `mouse`, `keyboard`, `both` or `scroll` (numeric values from older versions are still accepted).
- On launch the app starts running if `start_immediately_on_launch` is `true`; otherwise it restores the last state saved in `is_running`.
- Out-of-range values are corrected on load. If the file cannot be parsed, the app starts with defaults and keeps a copy as `config.json.bak`.

## License
This project is licensed under the MIT License - see the [LICENSE](LICENSE) file for details.

The builds include third-party components under their own licenses, among them [libuiohook](https://github.com/TolikPylypchuk/libuiohook) (LGPL-3.0, used through SharpHook). See [licenses/THIRD-PARTY-NOTICES.txt](licenses/THIRD-PARTY-NOTICES.txt). The same texts are shipped with every build and shown in the app under *About → Licenses*. Update them when adding or upgrading a dependency.
