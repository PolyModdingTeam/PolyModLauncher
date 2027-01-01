using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Material.Icons;
using PolyModLauncher.Core;
using PolyModLauncher.Mods;
using PolyModLauncher.Net;
using PolyModLauncher.UI;

namespace PolyModLauncher.Views.Components;

public static class ModReleaseDetails
{
    public static StackPanel Create(ModFileVersion version, Action<string> openMod)
    {
        StackPanel details = new() { Spacing = 10 };
        details.Children.Add(new Border { Height = 1, Background = AppTheme.BorderBrush });

        if (!string.IsNullOrWhiteSpace(version.Changelog))
        {
            details.Children.Add(UiElements.CreateHeading(MaterialIconKind.FormatListBulleted, Localization.Get("mods.changelog"), 15));
            details.Children.Add(MarkdownText.Create(version.Changelog));
        }

        if (version.Dependencies.Count > 0)
        {
            details.Children.Add(UiElements.CreateHeading(MaterialIconKind.CubeUnfolded, Localization.Get("mods.dependencies"), 15));
            foreach (ModDependency dependency in version.Dependencies)
                details.Children.Add(CreateDependency(dependency, openMod));
        }

        if (details.Children.Count == 1)
            details.Children.Add(UiElements.CreateMutedText(Localization.Get("mods.noReleaseDetails")));

        return details;
    }

    public static string DescribeGameRange(ModFileVersion version)
    {
        ModDependency? game = version.Dependencies.FirstOrDefault(dependency => dependency.Id == ModManifest.GameId);
        return game is null ? "" : DescribeRange(game);
    }

    private static Border CreateDependency(ModDependency dependency, Action<string> openMod)
    {
        bool isGame = dependency.Id == ModManifest.GameId;
        bool canOpen = dependency.Preview is not null;

        Control icon = UiElements.CreateIcon(
            isGame ? MaterialIconKind.GamepadVariant : MaterialIconKind.Puzzle, 24, AppTheme.PrimaryBrush);
        if (dependency.Preview?.PreviewUrl is not null)
            icon = UiElements.CreatePicture(dependency.Preview.PreviewUrl, 8);

        StackPanel text = new()
        {
            VerticalAlignment = VerticalAlignment.Center,
            Children =
            {
                new TextBlock
                {
                    Text = isGame ? "Polytopia" : dependency.Preview?.Name ?? dependency.Id,
                    FontWeight = FontWeight.SemiBold,
                    TextWrapping = TextWrapping.Wrap,
                },
                UiElements.CreateMutedText(DescribeRange(dependency)),
            },
        };

        Border label = UiElements.CreateLabel(
            Localization.Get(dependency.Required ? "mods.required" : "mods.optional"),
            dependency.Required ? AppTheme.PrimaryBrush : AppTheme.MutedBrush);

        Grid content = new() { ColumnDefinitions = new ColumnDefinitions("32, 12, *, 12, Auto") };
        Grid.SetColumn(text, 2);
        Grid.SetColumn(label, 4);
        content.Children.Add(icon);
        content.Children.Add(text);
        content.Children.Add(label);

        Border card = new() { Classes = { "row" }, Padding = new Thickness(12, 8), Child = content };
        if (canOpen)
        {
            card.Cursor = new Cursor(StandardCursorType.Hand);
            card.Tapped += (_, _) =>
            {
                if (!TouchScrolling.LastPressStoppedGlide)
                    openMod(dependency.Id);
            };
        }

        return card;
    }

    private static string DescribeRange(ModDependency dependency)
    {
        if (dependency.Min is not null && dependency.Max is not null)
            return dependency.Min == dependency.Max ? dependency.Min : $"{dependency.Min} - {dependency.Max}";
        if (dependency.Min is not null)
            return Localization.Get("mods.versionOrLater", dependency.Min);
        if (dependency.Max is not null)
            return Localization.Get("mods.versionOrEarlier", dependency.Max);

        return Localization.Get("mods.anyVersion");
    }
}
