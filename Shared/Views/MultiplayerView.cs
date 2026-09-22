using Avalonia.Controls;
using PolyModLauncher.Core;

namespace PolyModLauncher.Views;

public sealed class MultiplayerView : ViewBase
{

    public MultiplayerView(Navigator navigator) : base(navigator)
    {
    }

    public override Control Build()
    {

        TextBlock title = new() { Text = Localization.Get("navigation.multiplayer"), Classes = { "page-title" } };

        StackPanel content = new()
        {
            Spacing = 14,
            Children = { title },
        };

        return new ScrollViewer { Content = ViewsHelper.CreateCard(new Control[] { content }, 620) };
    }
}
