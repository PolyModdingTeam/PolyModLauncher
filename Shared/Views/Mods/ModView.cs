using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using PolyModLauncher.Core;
using PolyModLauncher.Net;

namespace PolyModLauncher.Views;

public sealed class ModView : ViewBase
{
    private readonly int previewSize = 600;

    public ModView(Navigator navigator, Mod mod) : base(navigator)
    {
        this.mod = mod;
    }

    private readonly Mod mod;

    public override Control Build()
    {
        Image preview = new()
        {
            Height = 260,
            Stretch = Stretch.UniformToFill,
        };
        ViewsHelper.FetchImage(preview, mod.PreviewUrl, previewSize);

        TextBlock title = new() { Text = mod.Name, Classes = { "page-title" } };
        TextBlock description = new() { Text = mod.Description ?? Localization.Get("navigation.mods.noDescription"), TextWrapping = TextWrapping.Wrap, Foreground = AppTheme.MutedBrush };
        StackPanel tags = ViewsHelper.CreateTagRow(mod.Tags);
        Button backButton = ViewsHelper.CreateButton(Localization.Get("navigation.mods.backToCatalogue"), () => Nav.NavigateTo(new ModListView(Nav)));

        StackPanel content = new()
        {
            Spacing = 14,
            Children = { preview, title, tags, description, backButton },
        };

        return new ScrollViewer { Content = ViewsHelper.CreateCard(new Control[] { content }, 620) };
    }
}
