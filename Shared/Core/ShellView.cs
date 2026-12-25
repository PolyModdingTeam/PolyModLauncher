using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Material.Icons;
using PolyModLauncher.Views;

namespace PolyModLauncher.Core;

public sealed class ShellView : UserControl
{
    private readonly Navigator _navigator;
    private readonly ContentControl _contentHost = new()
    {
        HorizontalContentAlignment = HorizontalAlignment.Stretch,
        VerticalContentAlignment = VerticalAlignment.Stretch,
    };

    private Panel? _contentLayer;

    public ShellView(Navigator navigator)
    {
        _navigator = navigator;

        navigator.AttachHost(_contentHost);
        navigator.Navigated += _ => Build();
        AppTheme.Changed += OnThemeChanged;

        Build();
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);

        TopLevel? topLevel = TopLevel.GetTopLevel(this);
        if (!Platforms.Current.IsMobile || topLevel is null)
            return;

        topLevel.BackRequested += OnBackRequested;
        if (topLevel.InsetsManager is not null)
            topLevel.InsetsManager.DisplayEdgeToEdge = true;
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        TopLevel? topLevel = TopLevel.GetTopLevel(this);
        if (topLevel is not null)
            topLevel.BackRequested -= OnBackRequested;

        base.OnDetachedFromVisualTree(e);
    }

    private void OnBackRequested(object? sender, RoutedEventArgs e)
    {
        if (!_navigator.CanGoBack)
            return;

        _navigator.GoBack();
        e.Handled = true;
    }

    private void OnThemeChanged()
    {
        _navigator.Reset(CreateFreshView(_navigator.Current));
    }

    private IView CreateFreshView(IView? current)
    {
        return current switch
        {
            SettingsView => new SettingsView(_navigator),
            CatalogueView => new CatalogueView(_navigator),
            LibraryView => new LibraryView(_navigator),
            AccountView => new AccountView(_navigator),
            _ => new HomeView(_navigator),
        };
    }

    private void Build()
    {
        Background = AppTheme.Base100Brush;
        Foreground = AppTheme.BaseContentBrush;

        _contentLayer?.Children.Remove(_contentHost);
        _contentLayer = new Panel();
        _contentLayer.Children.Add(_contentHost);

        Grid root = new()
        {
            RowDefinitions = new RowDefinitions("*, Auto"),
        };

        Control navigationBar = BuildNavigationBar();
        navigationBar.IsVisible = _navigator.Current is not IChromeless;

        Grid.SetRow(_contentLayer, 0);
        Grid.SetRow(navigationBar, 1);
        root.Children.Add(_contentLayer);
        root.Children.Add(navigationBar);

        Content = root;
    }

    private Control BuildNavigationBar()
    {
        Button[] buttons =
        {
            CreateNavigationButton(
                Localization.Get("home"), MaterialIconKind.Home,
                typeof(HomeView), () => new HomeView(_navigator)),
            CreateNavigationButton(
                Localization.Get("catalogue"), MaterialIconKind.PuzzleOutline,
                typeof(CatalogueView), () => new CatalogueView(_navigator)),
            CreateNavigationButton(
                Localization.Get("library"), MaterialIconKind.Archive,
                typeof(LibraryView), () => new LibraryView(_navigator)),
            CreateNavigationButton(
                Localization.Get("account"), MaterialIconKind.AccountCircle,
                typeof(AccountView), () => new AccountView(_navigator)),
            CreateNavigationButton(
                Localization.Get("settings"), MaterialIconKind.Cog,
                typeof(SettingsView), () => new SettingsView(_navigator)),
        };

        if (Platforms.Current.IsMobile)
            return BuildMobileNavigationBar(buttons);

        StackPanel bar = new()
        {
            Orientation = Orientation.Horizontal,
            Spacing = 8,
            HorizontalAlignment = HorizontalAlignment.Center,
            Margin = new Thickness(0, 8, 0, 20),
        };
        bar.Children.AddRange(buttons);

        return bar;
    }

    private static Control BuildMobileNavigationBar(Button[] buttons)
    {
        Grid bar = new()
        {
            ColumnDefinitions = new ColumnDefinitions("*, *, *, *, *"),
            MaxWidth = 600,
            Margin = new Thickness(8, 4, 8, 8),
        };

        for (int index = 0; index < buttons.Length; index++)
        {
            Grid.SetColumn(buttons[index], index);
            bar.Children.Add(buttons[index]);
        }

        return bar;
    }

    private Button CreateNavigationButton(string text, MaterialIconKind icon, Type viewType, Func<IView> createView)
    {
        bool isActive = _navigator.Current?.GetType() == viewType;

        return ViewsHelper.CreateNavButton(text, icon, isActive, () =>
        {
            if (_navigator.Current?.GetType() != viewType)
                _navigator.Reset(createView());
        });
    }
}
