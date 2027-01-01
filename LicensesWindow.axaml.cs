using Avalonia.Controls;
using NetPresence.Services;

namespace NetPresence;

public partial class LicensesWindow : Window
{
    public LicensesWindow()
    {
        InitializeComponent();
        LicenseComboBox.ItemsSource = LicenseTexts.Names;
        LicenseComboBox.SelectedIndex = 0;
    }

    private void LicenseComboBox_SelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (LicenseComboBox.SelectedItem is not string name)
            return;

        LicenseTextBox.Text = LicenseTexts.Read(name);
        LicenseTextBox.CaretIndex = 0;
    }

    private void Close_Click(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        Close();
    }
}
