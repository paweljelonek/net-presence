using System.Reflection;
using System.Runtime.InteropServices;
using Avalonia.Controls;

namespace NetPresence;

public partial class AboutWindow : Window
{
    private static AboutWindow? _current;

    // Repeated clicks in the tray menu bring the open window to the front instead of adding another one
    public static AboutWindow ShowOrActivate()
    {
        if (_current is null)
        {
            _current = new AboutWindow();
            _current.Closed += (_, _) => _current = null;
            _current.Show();
        }

        _current.Activate();
        return _current;
    }

    public AboutWindow()
    {
        InitializeComponent();
        SetInfo();
    }

    private void SetInfo()
    {
        // Informational version is the full SemVer from MinVer, e.g. 0.2.0 or 0.2.1-alpha.0.3+<commit>
        var version = Assembly.GetExecutingAssembly()
            .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
        VersionText.Text = version != null
            ? $"Version {version.Split('+')[0]}"
            : "unknown build";

        string platform;
        if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
            platform = "Windows";
        else if (RuntimeInformation.IsOSPlatform(OSPlatform.OSX))
            platform = "macOS";
        else
            platform = "Linux/Unix";

        PlatformText.Text = $"Platform: {platform}";
    }

    private void Licenses_Click(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        new LicensesWindow().ShowDialog(this);
    }

    private void Close_Click(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        Close();
    }
}
