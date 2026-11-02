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
                    new Setter(Button.BorderBrushProperty, AppTheme.DangerBrush),
                    new Setter(Button.BorderThicknessProperty, new Thickness(1)),
                    new Setter(Button.ForegroundProperty, AppTheme.DangerBrush),
                }
            },
            new Style(x => x.OfType<Button>().Class("danger").Class(":pointerover"))
            {
                Setters =
                {
                    new Setter(Button.BackgroundProperty, new SolidColorBrush(AppTheme.Danger, 0.12)),
                }
            },

            // Bottom navigation pill — icon + label, fully rounded
            new Style(x => x.OfType<Button>().Class("navlink"))
            {
                Setters =
                {
                    new Setter(Button.BackgroundProperty, AppTheme.SurfaceBrush),
                    new Setter(Button.ForegroundProperty, AppTheme.BaseContentBrush),
                    new Setter(Button.BorderThicknessProperty, new Thickness(0)),
                    new Setter(Button.CornerRadiusProperty, new Avalonia.CornerRadius(999)),
                    new Setter(Button.PaddingProperty, new Thickness(18, 10)),
                    new Setter(Button.FontWeightProperty, FontWeight.SemiBold),
                }
            },
            new Style(x => x.OfType<Button>().Class("navlink").Class(":pointerover"))
            {
                Setters = { new Setter(Button.BackgroundProperty, AppTheme.Base300Brush) }
            },
            new Style(x => x.OfType<Button>().Class("navlink").Class("active"))
            {
                Setters =
                {
                    new Setter(Button.BackgroundProperty, AppTheme.PrimaryBrush),
                    new Setter(Button.ForegroundProperty, AppTheme.PrimaryContentBrush),
                }
            },

            // Search / text inputs — flat, dark, rounded, no default Fluent chrome
            new Style(x => x.OfType<TextBox>())
            {
                Setters =
                {
                    new Setter(TextBox.BackgroundProperty, AppTheme.Base300Brush),
                    new Setter(TextBox.BorderBrushProperty, AppTheme.BorderBrush),
                    new Setter(TextBox.BorderThicknessProperty, new Thickness(1)),
                    new Setter(TextBox.CornerRadiusProperty, new Avalonia.CornerRadius(8)),
                    new Setter(TextBox.ForegroundProperty, AppTheme.BaseContentBrush),
                    new Setter(TextBox.PaddingProperty, new Thickness(12, 8)),
                    new Setter(TextBox.CaretBrushProperty, AppTheme.PrimaryBrush),
                }
            },
            new Style(x => x.OfType<TextBox>().Class(":focus"))
            {
                Setters = { new Setter(TextBox.BorderBrushProperty, AppTheme.PrimaryBrush) }
            },

            // Dropdowns — match the dark surface instead of the default light popup
            new Style(x => x.OfType<ComboBox>())
            {
                Setters =
                {
                    new Setter(ComboBox.BackgroundProperty, AppTheme.Base300Brush),
                    new Setter(ComboBox.BorderBrushProperty, AppTheme.BorderBrush),
                    new Setter(ComboBox.BorderThicknessProperty, new Thickness(1)),
                    new Setter(ComboBox.CornerRadiusProperty, new Avalonia.CornerRadius(8)),
                    new Setter(ComboBox.ForegroundProperty, AppTheme.BaseContentBrush),
                    new Setter(ComboBox.PaddingProperty, new Thickness(10, 6)),
                }
            },

            // Dropdown items live in their own popup root, so they don't inherit the window's colours
            new Style(x => x.OfType<ComboBoxItem>())
            {
                Setters = { new Setter(ComboBoxItem.ForegroundProperty, AppTheme.BaseContentBrush) }
            },

            // Thin, flat progress bar instead of the chunky default one
            new Style(x => x.OfType<ProgressBar>())
            {
                Setters =
                {
                    new Setter(ProgressBar.BackgroundProperty, AppTheme.Base300Brush),
                    new Setter(ProgressBar.ForegroundProperty, AppTheme.PrimaryBrush),
                    new Setter(ProgressBar.CornerRadiusProperty, new Avalonia.CornerRadius(999)),
                    new Setter(ProgressBar.HeightProperty, 6d),
                }
            },

            // Filter / sort pill toggles (ToggleButton) — "All", "Gameplay", sort icons…
            new Style(x => x.OfType<ToggleButton>().Class("chip"))
            {
                Setters =
                {
                    new Setter(ToggleButton.BackgroundProperty, Brushes.Transparent),
                    new Setter(ToggleButton.BorderBrushProperty, AppTheme.BorderBrush),
                    new Setter(ToggleButton.BorderThicknessProperty, new Thickness(1)),
                    new Setter(ToggleButton.ForegroundProperty, AppTheme.MutedBrush),
                    new Setter(ToggleButton.CornerRadiusProperty, new Avalonia.CornerRadius(999)),
                    new Setter(ToggleButton.PaddingProperty, new Thickness(12, 6)),
                    new Setter(ToggleButton.FontSizeProperty, 12d),
                    new Setter(ToggleButton.FontWeightProperty, FontWeight.SemiBold),
                }
            },
            new Style(x => x.OfType<ToggleButton>().Class("chip").Class(":pointerover"))
            {
                Setters = { new Setter(ToggleButton.BorderBrushProperty, AppTheme.PrimaryBrush) }
            },
            new Style(x => x.OfType<ToggleButton>().Class("chip").Class(":checked"))
            {
                Setters =
                {
                    new Setter(ToggleButton.BorderBrushProperty, AppTheme.PrimaryBrush),
                    new Setter(ToggleButton.ForegroundProperty, AppTheme.PrimaryBrush),
                }
            },

            // Small square icon-only buttons — the sort row (flame / downloads / A-Z …)
            new Style(x => x.OfType<ToggleButton>().Class("icon-chip"))
            {
                Setters =
                {
                    new Setter(ToggleButton.BackgroundProperty, AppTheme.SurfaceBrush),
                    new Setter(ToggleButton.BorderBrushProperty, AppTheme.BorderBrush),
                    new Setter(ToggleButton.BorderThicknessProperty, new Thickness(1)),
                    new Setter(ToggleButton.ForegroundProperty, AppTheme.MutedBrush),
                    new Setter(ToggleButton.CornerRadiusProperty, new Avalonia.CornerRadius(8)),
                    new Setter(ToggleButton.PaddingProperty, new Thickness(10, 8)),
                }
            },
            new Style(x => x.OfType<ToggleButton>().Class("icon-chip").Class(":checked"))
            {
                Setters =
                {
                    new Setter(ToggleButton.BackgroundProperty, AppTheme.BaseContentBrush),
                    new Setter(ToggleButton.ForegroundProperty, AppTheme.Base100Brush),
                    new Setter(ToggleButton.BorderBrushProperty, AppTheme.BaseContentBrush),
                }
            },

            // Full-width banner/alert — e.g. the yellow "Could not load the version list" strip
            new Style(x => x.OfType<Border>().Class("banner-warning"))
            {
                Setters =
                {
                    new Setter(Border.BackgroundProperty, AppTheme.WarningBrush),
                    new Setter(Border.BorderThicknessProperty, new Thickness(0)),
                    new Setter(Border.CornerRadiusProperty, new Avalonia.CornerRadius(10)),
                    new Setter(Border.PaddingProperty, new Thickness(16, 12)),
                }
            },

            // Plain list row inside a card (Library's installed-mod rows)
            new Style(x => x.OfType<Border>().Class("row"))
            {
                Setters =
                {
                    new Setter(Border.BackgroundProperty, AppTheme.Base300Brush),
                    new Setter(Border.BorderBrushProperty, AppTheme.BorderBrush),
                    new Setter(Border.BorderThicknessProperty, new Thickness(1)),
                    new Setter(Border.PaddingProperty, new Thickness(14)),
                }
            },
        };
        return styles;
    }
}