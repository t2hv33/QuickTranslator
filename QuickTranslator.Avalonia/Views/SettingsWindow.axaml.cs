using Avalonia.Controls;
using Avalonia.Interactivity;
using QuickTranslator.Avalonia.ViewModels;

namespace QuickTranslator.Avalonia.Views;

public partial class SettingsWindow : Window
{
    public SettingsWindow()
    {
        InitializeComponent();
        DataContext = new SettingsViewModel();
    }

    private void CloseButton_Click(object? sender, RoutedEventArgs e)
    {
        Close();
    }
}
