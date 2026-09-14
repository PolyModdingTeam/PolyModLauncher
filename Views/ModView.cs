using Avalonia.Controls;
using Avalonia.Layout;
using PolyModLauncher.Core;
using PolyModLauncher.Net;

namespace PolyModLauncher.Views;

public sealed class ModView : ViewBase
{
    public ModView(Navigator navigator, Mod mod) : base(navigator)
    {
        this.mod = mod;
    }

    private Mod mod;

    public override Control Build()
    {
        var title = new TextBlock
        {
            Text = $"{mod.Name}",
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
