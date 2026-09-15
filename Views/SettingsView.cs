using Avalonia.Controls;
using Avalonia.Layout;
using PolyModLauncher.Core;

namespace PolyModLauncher.Views;

public sealed class SettingsView : ViewBase
{
    public SettingsView(Navigator navigator) : base(navigator)
    {
    }

    public override Control Build()
    {
        var title = new TextBlock
        {
            Text = "Settings",
            FontSize = 28,
            FontWeight = Avalonia.Media.FontWeight.Bold,
        };

        var panel = new StackPanel
        {
            Orientation = Orientation.Vertical,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            Spacing = 4,
        };
        panel.Children.Add(title);

        return new Panel { Children = { panel } };
    }
}
