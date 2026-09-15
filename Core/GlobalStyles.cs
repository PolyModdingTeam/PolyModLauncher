using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Media;
using Avalonia.Styling;

namespace PolyModLauncher.Core;

public static class GlobalStyles
{
    public static Styles Create()
    {
        var styles = new Styles
        {
            new Style(x => x.OfType<Window>())
            {
                Setters =
                {
                    new Setter(TemplatedControl.BackgroundProperty, AppTheme.Base100Brush),
                    new Setter(TemplatedControl.ForegroundProperty, AppTheme.BaseContentBrush),
                }
            },
            new Style(x => x.OfType<TextBlock>())
            {
                Setters = { new Setter(TextBlock.ForegroundProperty, AppTheme.BaseContentBrush) }
            },
            new Style(x => x.OfType<Border>())
            {
                Setters = { new Setter(Border.CornerRadiusProperty, new Avalonia.CornerRadius(10)) }
            },
            new Style(x => x.OfType<Button>())
            {
                Setters =
                {
                    new Setter(Button.CornerRadiusProperty, new Avalonia.CornerRadius(8)),
                    new Setter(Button.PaddingProperty, new Avalonia.Thickness(14, 8)),
                }
            },
            // Outline style — for secondary/nav buttons like Home, Mods, Account, Choose…
            new Style(x => x.OfType<Button>().Class("outline"))
            {
                Setters =
                {
                    new Setter(Button.BackgroundProperty, Brushes.Transparent),
                    new Setter(Button.BorderBrushProperty, AppTheme.Base300Brush),
                    new Setter(Button.BorderThicknessProperty, new Thickness(1)),
                    new Setter(Button.ForegroundProperty, AppTheme.BaseContentBrush),
                }
            },
            new Style(x => x.OfType<Button>().Class("outline").Class(":pointerover"))
            {
                Setters =
                {
                    new Setter(Button.BackgroundProperty, AppTheme.Base200Brush),
                    new Setter(Button.BorderBrushProperty, AppTheme.PrimaryBrush),
                }
            },

            // Active nav tab — the currently-open page
            new Style(x => x.OfType<Button>().Class("outline").Class("active"))
            {
                Setters =
                {
                    new Setter(Button.BackgroundProperty, AppTheme.Base200Brush),
                    new Setter(Button.BorderBrushProperty, AppTheme.PrimaryBrush),
                    new Setter(Button.ForegroundProperty, AppTheme.PrimaryBrush),
                }
            },

            // Filled/primary style — for the main CTA, e.g. Install / Play
            new Style(x => x.OfType<Button>().Class("primary"))
            {
                Setters =
                {
                    new Setter(Button.BackgroundProperty, AppTheme.PrimaryBrush),
                    new Setter(Button.ForegroundProperty, AppTheme.PrimaryContentBrush),
                    new Setter(Button.BorderThicknessProperty, new Thickness(0)),
                    new Setter(Button.FontWeightProperty, FontWeight.SemiBold),
                }
            },
            new Style(x => x.OfType<Button>().Class("primary").Class(":pointerover"))
            {
                Setters =
                {
                    new Setter(Button.BackgroundProperty,
                        new SolidColorBrush(AppTheme.Mix(AppTheme.Primary, Colors.White, 0.15))),
                }
            },
        };
        return styles;
    }
}