using System.Text.RegularExpressions;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Input;
using Avalonia.Media;
using PolyModLauncher.Platforms;
using PolyModLauncher.UI;

namespace PolyModLauncher.Views.Components;

public static class MarkdownText
{
    private static readonly Regex HeadingPattern = new(@"^#{1,6}\s+(?<text>.+)$");
    private static readonly Regex BulletPattern = new(@"^\s*[-*+]\s+(?<text>.+)$");
    private static readonly Regex InlinePattern = new(
        @"\*\*(?<bold>.+?)\*\*" +
        @"|\*(?<italic>[^*\s][^*]*)\*" +
        @"|`(?<code>[^`]+)`" +
        @"|\[(?<label>[^\]]+)\]\((?<target>https?://[^)\s]+)\)" +
        @"|(?<link>https?://[^\s)]+)");

    public static Control Create(string text)
    {
        StackPanel lines = new() { Spacing = 6 };

        foreach (string line in text.Replace("\r", "").Split('\n'))
        {
            if (!string.IsNullOrWhiteSpace(line))
                lines.Children.Add(CreateLine(line));
        }

        return lines;
    }

    private static Control CreateLine(string line)
    {
        Match heading = HeadingPattern.Match(line);
        if (heading.Success)
        {
            TextBlock title = CreateText(heading.Groups["text"].Value);
            title.FontWeight = FontWeight.Bold;
            title.FontSize = 17;
            return title;
        }

        Match bullet = BulletPattern.Match(line);
        if (!bullet.Success)
            return CreateText(line.Trim());

        TextBlock dot = new() { Text = "•", Margin = new Thickness(6, 0, 10, 0) };
        DockPanel.SetDock(dot, Dock.Left);
        return new DockPanel { Children = { dot, CreateText(bullet.Groups["text"].Value) } };
    }

    private static TextBlock CreateText(string text)
    {
        TextBlock block = new() { TextWrapping = TextWrapping.Wrap, Inlines = new InlineCollection() };
        int position = 0;

        foreach (Match match in InlinePattern.Matches(text))
        {
            block.Inlines.Add(new Run(text[position..match.Index]));
            block.Inlines.Add(CreateInline(match));
            position = match.Index + match.Length;
        }

        block.Inlines.Add(new Run(text[position..]));
        return block;
    }

    private static Inline CreateInline(Match match)
    {
        if (match.Groups["bold"].Success)
            return new Run(match.Groups["bold"].Value) { FontWeight = FontWeight.Bold };

        if (match.Groups["italic"].Success)
            return new Run(match.Groups["italic"].Value) { FontStyle = FontStyle.Italic };

        if (match.Groups["code"].Success)
            return new Run(match.Groups["code"].Value) { FontFamily = FontFamily.Parse("monospace") };

        if (match.Groups["label"].Success)
            return CreateLink(match.Groups["label"].Value, match.Groups["target"].Value);

        return CreateLink(match.Value, match.Value);
    }

    private static InlineUIContainer CreateLink(string label, string url)
    {
        TextBlock link = new()
        {
            Text = label,
            Foreground = AppTheme.PrimaryBrush,
            TextDecorations = TextDecorations.Underline,
            TextWrapping = TextWrapping.Wrap,
            Cursor = new Cursor(StandardCursorType.Hand),
        };
        link.Tapped += (_, _) => WebLinks.Open(url);

        return new InlineUIContainer(link);
    }
}
