using Avalonia.Controls;
using Avalonia.Layout;
using PolyModLauncher.Core;

namespace PolyModLauncher.Views;

public sealed class HomeView : ViewBase
{
    public HomeView(Navigator navigator) : base(navigator) { }

    public override Control Build()
    {
        var title = new TextBlock
        {
            Text = $"PolyMod Launcher v{App.Version}",
            FontSize = 28,
            FontWeight = Avalonia.Media.FontWeight.Bold,
        };

        var subtitle = new TextBlock
        {
            Text = "Welcome!",
            Margin = new Avalonia.Thickness(0, 4, 0, 24),
            Foreground = Avalonia.Media.Brushes.Gray,
        };

        var panel = new StackPanel
        {
            Orientation = Orientation.Vertical,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            Spacing = 4,
        };
        panel.Children.Add(title);
        panel.Children.Add(subtitle);

        return new Panel { Children = { panel } };
    }
}
