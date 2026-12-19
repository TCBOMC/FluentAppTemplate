using FluentAppTemplate.Services;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace FluentAppTemplate.Pages;

public sealed partial class HomePage : Page
{
    public LocalizationService Loc => LocalizationService.Instance;

    public HomePage()
    {
        InitializeComponent();
    }

    private void GoDemo_Click(object sender, RoutedEventArgs e)
    {
        (App.MainWindow as MainWindow)?.RootFrame.Navigate(typeof(DemoPage));
    }

    private void GoSettings_Click(object sender, RoutedEventArgs e)
    {
        (App.MainWindow as MainWindow)?.RootFrame.Navigate(typeof(SettingsPage));
    }
}
