using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Interactivity;
using Avalonia.Themes.Fluent;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Microsoft.Extensions.Time.Testing;
using NetPresence.Models;
using NetPresence.Services;
using NetPresence.Services.Presence;
using NetPresence.Services.Startup;
using NetPresence.ViewModels;
using Xunit;

namespace NetPresence.Tests;

// Same theme as the real App, but without its tray icon and services
public class HeadlessTestApp : Application
{
    public override void Initialize() => Styles.Add(new FluentTheme());

    // Real text rendering: the headless text stub never finishes laying out the license texts
    public static AppBuilder BuildAvaloniaApp()
        => AppBuilder.Configure<HeadlessTestApp>()
            .UseSkia()
            .UseHarfBuzz()
            .WithInterFont()
            .UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = false });
}

public sealed class HeadlessFixture : IDisposable
{
    private readonly HeadlessUnitTestSession _session = HeadlessUnitTestSession.StartNew(typeof(HeadlessTestApp));

    // Runs the test body on the headless UI thread
    public Task Run(Action test) => _session.Dispatch(test, CancellationToken.None);

    public void Dispose() => _session.Dispose();
}

public class WindowTests : IClassFixture<HeadlessFixture>
{
    private readonly HeadlessFixture _ui;

    public WindowTests(HeadlessFixture ui)
    {
        _ui = ui;
    }

    private static T Find<T>(Window window, Func<T, bool>? predicate = null) where T : Control
    {
        Dispatcher.UIThread.RunJobs();
        return window.GetVisualDescendants().OfType<T>().First(predicate ?? (_ => true));
    }

    private static void Click(Window window, string content)
    {
        var button = Find<Button>(window, b => Equals(b.Content, content));
        button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        button.Command?.Execute(button.CommandParameter);
        Dispatcher.UIThread.RunJobs();
    }

    // ── About / Licenses ────────────────────────────────────────────────────

    [Fact]
    public Task About_ShowsLicense() => _ui.Run(() =>
    {
        var window = new AboutWindow();
        window.Show();

        Assert.NotNull(Find<TextBlock>(window, t => t.Text?.Contains("MIT License") == true));

        window.Close();
    });

    [Fact]
    public Task About_ShowOrActivate_ReusesOpenWindow() => _ui.Run(() =>
    {
        var first = AboutWindow.ShowOrActivate();
        Assert.Same(first, AboutWindow.ShowOrActivate());

        first.Close();
        var second = AboutWindow.ShowOrActivate();

        Assert.NotSame(first, second);
        second.Close();
    });

    [Fact]
    public Task About_LicensesButton_OpensLicensesWindow() => _ui.Run(() =>
    {
        var window = new AboutWindow();
        window.Show();

        Click(window, "Licenses");

        Assert.IsType<LicensesWindow>(Assert.Single(window.OwnedWindows));
        window.OwnedWindows[0].Close();
        window.Close();
    });

    [Fact]
    public Task Licenses_SelectingName_ShowsItsText() => _ui.Run(() =>
    {
        var window = new LicensesWindow();
        window.Show();
        var textBox = Find<TextBox>(window, t => t.Name == "LicenseTextBox");
        Assert.Equal(LicenseTexts.Read("LICENSE"), textBox.Text);

        Find<ComboBox>(window).SelectedItem = "LGPL-3.0.txt";

        Assert.Equal(LicenseTexts.Read("LGPL-3.0.txt"), textBox.Text);
        window.Close();
    });

    // ── Settings ────────────────────────────────────────────────────────────

    private static (MainWindow Window, MainWindowViewModel ViewModel, FakeConfigStore Store) ShowSettings()
    {
        var permission = new FakeInputPermission();
        var engine = new PresenceEngine(new FakeIdleTimeStrategy(), new FakeInputSimulator(), new FakeTimeProvider(),
            permission, new FakeNotificationService());
        var store = new FakeConfigStore();
        var viewModel = new MainWindowViewModel(engine, new AppConfig { IdleIntervalSeconds = 120 }, store,
            new StartupService(new FakeStartupStrategy(), () => "/opt/net-presence"), permission, new ImmediateDispatcher());
        var window = new MainWindow { DataContext = viewModel };
        window.Show();
        return (window, viewModel, store);
    }

    [Fact]
    public Task Settings_SaveButton_StoresEditedValuesAndHides() => _ui.Run(() =>
    {
        var (window, _, store) = ShowSettings();
        Find<ComboBox>(window).SelectedItem = PresenceMode.Scroll;
        Find<NumericUpDown>(window, n => n.Value == 120).Value = 30;

        Click(window, "Save");

        var saved = Assert.Single(store.Saved);
        Assert.Equal(PresenceMode.Scroll, saved.Mode);
        Assert.Equal(30, saved.IdleIntervalSeconds);
        Assert.False(window.IsVisible);
    });

    [Fact]
    public Task Settings_SaveError_IsVisibleAndKeepsWindowOpen() => _ui.Run(() =>
    {
        var (window, _, store) = ShowSettings();
        store.SaveError = "disk full";

        Click(window, "Save");

        Assert.True(window.IsVisible);
        Assert.True(Find<TextBlock>(window, t => t.Text?.Contains("disk full") == true).IsVisible);
    });

    [Fact]
    public Task Settings_ClosingWindow_HidesItAndDiscardsEdits() => _ui.Run(() =>
    {
        var (window, viewModel, store) = ShowSettings();
        viewModel.IdleIntervalSeconds = 999;

        window.Close();

        Assert.False(window.IsVisible);
        Assert.Equal(120, viewModel.IdleIntervalSeconds);
        Assert.Empty(store.Saved);
        window.Show(); // only hidden, so it can be shown again
        Assert.True(window.IsVisible);
    });
}
