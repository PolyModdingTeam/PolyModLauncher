using System;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Media;

namespace PolyModLauncher;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        System.Console.WriteLine("--- CONSOLE INITIALIZED ---");
    }

    protected override void OnOpened(EventArgs e)
    {
        base.OnOpened(e);
        MainContentArea.Content = new PlayView();
        SetSelectedButton("Play");
    }

    private void OnPlayCategoryClick(object sender, RoutedEventArgs e)
    {
        MainContentArea.Content = new PlayView();
        SetSelectedButton("Play");
    }

    private void OnModsCategoryClick(object sender, RoutedEventArgs e)
    {
        MainContentArea.Content = new ModsView();
        SetSelectedButton("Mods");
    }

    private void OnSettingsCategoryClick(object sender, RoutedEventArgs e)
    {
        MainContentArea.Content = new SettingsView();
        SetSelectedButton("Settings");
    }

    private void SetSelectedButton(string selected)
    {
        var activeBrush = new SolidColorBrush(Color.Parse("#484EC0"));
        var normalBrush = new SolidColorBrush(Color.Parse("#3d3d3d"));

        if (PlayBtn != null) PlayBtn.Background = selected == "Play" ? activeBrush : normalBrush;
        if (ModsBtn != null) ModsBtn.Background = selected == "Mods" ? activeBrush : normalBrush;
        if (SettingsBtn != null) SettingsBtn.Background = selected == "Settings" ? activeBrush : normalBrush;
    }
}