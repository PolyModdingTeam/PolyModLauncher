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
        Styles styles = new()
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
            new Style(x => x.OfType<TextBlock>().Class("eyebrow"))
            {
                Setters =
                {
                    new Setter(TextBlock.ForegroundProperty, AppTheme.PrimaryBrush),
                    new Setter(TextBlock.FontSizeProperty, 11d),
                    new Setter(TextBlock.FontWeightProperty, FontWeight.Bold),
                }
            },
            new Style(x => x.OfType<TextBlock>().Class("page-title"))
            {
                Setters =
                {
                    new Setter(TextBlock.FontSizeProperty, 34d),
                    new Setter(TextBlock.FontWeightProperty, FontWeight.Bold),
                }
            },
            new Style(x => x.OfType<TextBlock>().Class("page-subtitle"))
            {
                Setters =
                {
                    new Setter(TextBlock.ForegroundProperty, AppTheme.MutedBrush),
                    new Setter(TextBlock.FontSizeProperty, 15d),
                    new Setter(TextBlock.MarginProperty, new Thickness(0, 0, 0, 18)),
                }
            },
            new Style(x => x.OfType<Border>())
            {
                Setters = { new Setter(Border.CornerRadiusProperty, new Avalonia.CornerRadius(10)) }
            },
            new Style(x => x.OfType<Border>().Class("card"))
            {
                Setters =
                {
                    new Setter(Border.BackgroundProperty, AppTheme.SurfaceBrush),
                    new Setter(Border.BorderBrushProperty, AppTheme.BorderBrush),
                    new Setter(Border.BorderThicknessProperty, new Thickness(1)),
                }
            },
            new Style(x => x.OfType<Border>().Class("card").Class(":pointerover"))
            {
                Setters =
                {
                    new Setter(Border.BorderBrushProperty, AppTheme.PrimaryBrush),
                }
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
            new Style(x => x.OfType<Button>().Class(":disabled"))
            {
                Setters =
                {
                    new Setter(TemplatedControl.OpacityProperty, 0.55),
                }
            },
            new Style(x => x.OfType<Button>().Class("danger"))
            {
                Setters =
                {
                    new Setter(Button.BackgroundProperty, Brushes.Transparent),
                    new Setter(Button.BorderBrushProperty, Brushes.OrangeRed),
                    new Setter(Button.BorderThicknessProperty, new Thickness(1)),
                    new Setter(Button.ForegroundProperty, Brushes.OrangeRed),
                }
            },
        };
        return styles;
    }
}