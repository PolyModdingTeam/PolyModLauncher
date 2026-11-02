using System.Globalization;
using System.Diagnostics;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Material.Icons;
using PolyModLauncher.Core;
using PolyModLauncher.Net;

namespace PolyModLauncher.Views;

public sealed class ModView : ViewBase
{
    private const int PreviewSize = 600;

    private readonly Mod _mod;

    public ModView(Navigator navigator, Mod mod) : base(navigator)
    {
        _mod = mod;
    }

    public override Control Build()
    {
        Image preview = new()
        {
            Height = 260,
            Stretch = Stretch.UniformToFill,
        };
        ViewsHelper.FetchImage(preview, _mod.PreviewUrl, PreviewSize);

        StackPanel content = new()
        {
            Spacing = 14,
            Children =
            {
                preview,
                new TextBlock { Text = _mod.Name, Classes = { "page-title" } },
                BuildAuthorLine(),
                ViewsHelper.CreateTagRow(_mod.Tags),
                BuildStatsRow(),
                new TextBlock
                {
                    Text = string.IsNullOrWhiteSpace(_mod.Description)
                        ? Localization.Get("mods.noDescription")
                        : _mod.Description,
                    TextWrapping = TextWrapping.Wrap,
                    Foreground = AppTheme.MutedBrush,
                },
            },
        };

        Control? versions = BuildVersionsSection();
        if (versions is not null)
            content.Children.Add(versions);

        Control? links = BuildLinksRow();
        if (links is not null)
            content.Children.Add(links);

        content.Children.Add(ViewsHelper.CreateButton(
            Localization.Get("mods.backToCatalogue"),
            () => Nav.GoBack()));

        return new ScrollViewer { Content = ViewsHelper.CreateCard(new Control[] { content }, 620) };
    }

    private Control BuildAuthorLine()
    {
        string authors = _mod.Authors.Count > 0
            ? string.Join(", ", _mod.Authors.Select(author => author.Name))
            : _mod.OwnerId ?? Localization.Get("mods.communityOwner");

        return new TextBlock
        {
            Text = Localization.Get("mods.byAuthors", authors),
            Foreground = AppTheme.MutedBrush,
            FontSize = 13,
            TextWrapping = TextWrapping.Wrap,
        };
    }

    private Control BuildStatsRow()
    {
        WrapPanel row = new() { Orientation = Orientation.Horizontal };

        AddStat(row, MaterialIconKind.Download, Localization.Get("mods.downloads", _mod.DownloadsCount));

        ModFileVersion? latest = _mod.LatestVerifiedVersion;
        if (latest is not null)
        {
            AddStat(row, MaterialIconKind.Tag, latest.Version);
            if (latest.FileSize.HasValue)
                AddStat(row, MaterialIconKind.FileOutline, ViewsHelper.FormatFileSize(latest.FileSize.Value));
        }

        if (_mod.Reviews.Count > 0)
            AddStat(row, MaterialIconKind.Star, Localization.Get("mods.rating", _mod.AverageRating, _mod.Reviews.Count));

        if (_mod.UpdatedAt.HasValue)
            AddStat(row, MaterialIconKind.Update, Localization.Get("mods.updatedAt", _mod.UpdatedAt.Value.ToString("d MMM yyyy", CultureInfo.CurrentCulture)));

        if (_mod.CreatedAt.HasValue)
            AddStat(row, MaterialIconKind.CalendarPlus, Localization.Get("mods.createdAt", _mod.CreatedAt.Value.ToString("d MMM yyyy", CultureInfo.CurrentCulture)));

        return row;
    }

    private static void AddStat(WrapPanel row, MaterialIconKind icon, string text)
    {
        row.Children.Add(new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 5,
            Margin = new Avalonia.Thickness(0, 0, 16, 6),
            Children =
            {
                ViewsHelper.CreateIcon(icon, 14, AppTheme.MutedBrush),
                new TextBlock { Text = text, Foreground = AppTheme.MutedBrush, FontSize = 12, VerticalAlignment = VerticalAlignment.Center },
            },
        });
    }

    private Control? BuildVersionsSection()
    {
        List<ModFileVersion> verified = _mod.Versions.Where(version => version.IsVerified).ToList();
        if (verified.Count == 0)
            return null;

        StackPanel list = new()
        {
            Spacing = 6,
            Children = { new TextBlock { Text = Localization.Get("mods.versions"), FontWeight = FontWeight.SemiBold } },
        };

        foreach (ModFileVersion version in verified.Take(5))
        {
            string details = version.CreatedAt.HasValue
                ? $"{version.Version} · {version.CreatedAt.Value:d MMM yyyy}"
                : version.Version;

            list.Children.Add(new TextBlock
            {
                Text = details,
                Foreground = AppTheme.MutedBrush,
                FontSize = 12,
            });
        }

        return list;
    }

    private Control? BuildLinksRow()
    {
        StackPanel row = new() { Orientation = Orientation.Horizontal, Spacing = 8 };

        if (!string.IsNullOrWhiteSpace(_mod.SourceCodeUrl))
            row.Children.Add(ViewsHelper.CreateButton(
                Localization.Get("settings.source"), () => OpenUrl(_mod.SourceCodeUrl)));

        if (!string.IsNullOrWhiteSpace(_mod.DiscordLink))
            row.Children.Add(ViewsHelper.CreateButton(
                Localization.Get("settings.discord"), () => OpenUrl(_mod.DiscordLink)));

        return row.Children.Count == 0 ? null : row;
    }

    private static void OpenUrl(string? url)
    {
        if (string.IsNullOrWhiteSpace(url))
            return;

        try
        {
            Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
        }
        catch (Exception exception)
        {
            Console.WriteLine($"[ModView] Couldn't open '{url}': {exception.Message}");
        }
    }
}
