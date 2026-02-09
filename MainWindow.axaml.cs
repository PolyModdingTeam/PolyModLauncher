using Avalonia.Controls;
using Avalonia.Interactivity;

namespace PolyModLauncher;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        System.Console.WriteLine("--- CONSOLE INITIALIZED ---");
    }

    private void OnPlayCategoryClick(object sender, RoutedEventArgs e)
    {
        MainContentArea.Content = new PlayView();
    }

    private void OnModsCategoryClick(object sender, RoutedEventArgs e)
    {
        MainContentArea.Content = new ModsView();
    }

    private void OnSettingsCategoryClick(object sender, RoutedEventArgs e)
    {
        MainContentArea.Content = new SettingsView();
    }
}