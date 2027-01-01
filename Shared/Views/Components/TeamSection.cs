using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using PolyModLauncher.Core;
using PolyModLauncher.UI;

namespace PolyModLauncher.Views.Components;

public static class TeamSection
{
    private const int SpriteSize = 96;
    private const int MemberWidth = 180;
    private const int Columns = 3;

    public static Control Create()
    {
        StackPanel team = new()
        {
            Spacing = 14,
            MaxWidth = MemberWidth * Columns,
            HorizontalAlignment = HorizontalAlignment.Center,
            Margin = new Thickness(0, 14, 0, 0),
            Children =
            {
                CreateHeading(Localization.Get("settings.team")),
                CreateRow(
                    CreateMember("head_exploit.png", "___exploit___", Localization.Get("settings.teamFounder")),
                    CreateMember("head_johnklipi.png", "johnklipi", Localization.Get("settings.teamDeveloper")),
                    CreateMember("head_paranoia.png", "Paranoia", Localization.Get("settings.teamMultiplayer"))),
                CreateHeading(Localization.Get("settings.teamModders")),
                CreateRow(
                    CreateMember("head_fapingvin.png", "Fapingvin", null),
                    CreateMember("head_bananique.png", "Bananique", null),
                    CreateMember("head_sol.png", "Sol", null)),
                CreateHeading(Localization.Get("settings.teamHelpers")),
                CreateRow(
                    CreateMember("head_highflyer.png", "highflyer", null),
                    CreateMember("head_incompletetree.png", "incompletetree", null),
                    CreateMember("head_mrb.png", "MRB", null)),
            },
        };

        return team;
    }

    private static Control CreateHeading(string text)
    {
        return new TextBlock
        {
            Text = text,
            FontWeight = FontWeight.SemiBold,
            Foreground = AppTheme.BaseContentBrush,
            TextAlignment = TextAlignment.Center,
            TextWrapping = TextWrapping.Wrap,
        };
    }

    private static Control CreateRow(params Control[] members)
    {
        WrapPanel row = new()
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Center,
        };
        foreach (Control member in members)
            row.Children.Add(member);

        return row;
    }

    private static Control CreateMember(string asset, string name, string? role)
    {
        Image sprite = new()
        {
            Height = SpriteSize,
            Stretch = Stretch.Uniform,
            HorizontalAlignment = HorizontalAlignment.Center,
        };
        AssetImages.Show(sprite, asset, SpriteSize * 2);
        RenderOptions.SetBitmapInterpolationMode(sprite, BitmapInterpolationMode.HighQuality);

        StackPanel member = new()
        {
            Width = MemberWidth,
            Spacing = 6,
            Margin = new Thickness(0, 0, 0, 24),
            Children =
            {
                new Border
                {
                    Height = SpriteSize,
                    Child = sprite,
                },
                new TextBlock
                {
                    Text = name,
                    FontWeight = FontWeight.SemiBold,
                    FontSize = 14,
                    TextAlignment = TextAlignment.Center,
                    Foreground = AppTheme.BaseContentBrush,
                },
            },
        };

        if (!string.IsNullOrWhiteSpace(role))
            member.Children.Add(new TextBlock
            {
                Text = role,
                Foreground = AppTheme.MutedBrush,
                FontSize = 12,
                TextAlignment = TextAlignment.Center,
                TextWrapping = TextWrapping.Wrap,
            });

        return member;
    }
}
