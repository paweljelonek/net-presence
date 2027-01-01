using System;
using Avalonia.Controls;
using NetPresence.ViewModels;

namespace NetPresence;

public partial class MainWindow : Window
{
    private MainWindowViewModel? _viewModel;

    public MainWindow()
    {
        InitializeComponent();
    }

    protected override void OnDataContextChanged(EventArgs e)
    {
        base.OnDataContextChanged(e);

        if (_viewModel is not null)
            _viewModel.CloseRequested -= ViewModel_CloseRequested;

        _viewModel = DataContext as MainWindowViewModel;

        if (_viewModel is not null)
            _viewModel.CloseRequested += ViewModel_CloseRequested;
    }

    private void ViewModel_CloseRequested(object? sender, EventArgs e) => Hide();

    // The window only hides; the app keeps running in the tray
    protected override void OnClosing(WindowClosingEventArgs e)
    {
        e.Cancel = true;
        _viewModel?.Reload();
        Hide();
    }
}
