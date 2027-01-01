using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Material.Icons;
using PolyModLauncher.Core;
using PolyModLauncher.Net;
using PolyModLauncher.UI;

namespace PolyModLauncher.Views.Components;

public static class ModReviews
{
    public static StackPanel Create(Mod mod)
    {
        StackPanel reviews = new() { Spacing = 10 };

        if (mod.Reviews.Count == 0)
            reviews.Children.Add(UiElements.CreateMutedText(Localization.Get("mods.noReviews")));

        foreach (ModReview review in mod.Reviews)
            reviews.Children.Add(CreateReview(review));

        return reviews;
    }

    private static Border CreateReview(ModReview review)
    {
        TextBlock name = new()
        {
            Text = review.UserId,
            FontWeight = FontWeight.SemiBold,
            TextTrimming = TextTrimming.CharacterEllipsis,
            VerticalAlignment = VerticalAlignment.Center,
        };

        StackPanel stars = new() { Orientation = Orientation.Horizontal };
        for (int star = 1; star <= 5; star++)
            stars.Children.Add(UiElements.CreateIcon(
                star <= review.Rating ? MaterialIconKind.Star : MaterialIconKind.StarOutline, 16, AppTheme.WarningBrush));

        Control avatar = review.UserIcon is null
            ? UiElements.CreateIcon(MaterialIconKind.AccountCircle, 32, AppTheme.MutedBrush)
            : UiElements.CreatePicture(review.UserIcon, 16);

        Grid header = new() { ColumnDefinitions = new ColumnDefinitions("Auto, 10, *, 10, Auto") };
        Grid.SetColumn(name, 2);
        Grid.SetColumn(stars, 4);
        header.Children.Add(avatar);
        header.Children.Add(name);
        header.Children.Add(stars);

        Border card = UiElements.CreateCard(header);
        if (!string.IsNullOrWhiteSpace(review.Comment))
            ((StackPanel)card.Child!).Children.Add(MarkdownText.Create(review.Comment));

        return card;
    }
}
