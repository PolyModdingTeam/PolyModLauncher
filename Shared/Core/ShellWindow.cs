using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Platform;
using Material.Icons;
using PolyModLauncher.Views;

namespace PolyModLauncher.Core;

public sealed class ShellWindow : Window
{
    private readonly Navigator _navigator;
    private readonly ContentControl _contentHost = new()
    {
        HorizontalContentAlignment = HorizontalAlignment.Stretch,
        VerticalContentAlignment = VerticalAlignment.Stretch,
    };

    private Panel? _contentLayer;

    public ShellWindow(Navigator navigator)
    {
        _navigator = navigator;

        Icon = new WindowIcon(AssetLoader.Open(new Uri("avares://PolyModLauncher/Assets/icon.ico")));
        Title = Localization.Get("app.title");
        Width = 960;
        Height = 640;
        MinWidth = 640;
        MinHeight = 400;

        navigator.AttachHost(_contentHost);
        navigator.Navigated += _ => Build();
        AppTheme.Changed += OnThemeChanged;

        Build();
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
            _ => new HomeView(_navigator),
        };
    }

    private void Build()
    {
        Background = AppTheme.Base100Brush;

        _contentLayer?.Children.Remove(_contentHost);
        _contentLayer = new Panel();
        _contentLayer.Children.Add(_contentHost);

        if (_navigator.CanGoBack)
            _contentLayer.Children.Add(BuildBackButton());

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

    private Button BuildBackButton()
    {
        Button backButton = new()
        {
            Content = Localization.Get("back"),
            Classes = { "outline" },
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Top,
            Margin = new Avalonia.Thickness(16, 16, 0, 0),
        };
        backButton.Click += (_, _) => _navigator.GoBack();
        return backButton;
    }

    private Control BuildNavigationBar()
    {
        StackPanel bar = new()
        {
            Orientation = Orientation.Horizontal,
            Spacing = 8,
            HorizontalAlignment = HorizontalAlignment.Center,
            Margin = new Avalonia.Thickness(0, 8, 0, 20),
        };

        bar.Children.Add(CreateNavigationButton(
            Localization.Get("home"), MaterialIconKind.Home,
            typeof(HomeView), () => new HomeView(_navigator)));
        bar.Children.Add(CreateNavigationButton(
            Localization.Get("catalogue"), MaterialIconKind.PuzzleOutline,
            typeof(CatalogueView), () => new CatalogueView(_navigator)));
        bar.Children.Add(CreateNavigationButton(
            Localization.Get("library"), MaterialIconKind.Archive,
            typeof(LibraryView), () => new LibraryView(_navigator)));
        bar.Children.Add(CreateNavigationButton(
            Localization.Get("settings"), MaterialIconKind.Cog,
            typeof(SettingsView), () => new SettingsView(_navigator)));

        return bar;
    }

    private Button CreateNavigationButton(string text, MaterialIconKind icon, Type viewType, Func<IView> createView)
    {
        bool isActive = _navigator.Current?.GetType() == viewType;

        return ViewsHelper.CreateNavButton(text, icon, isActive, () =>
        {
            if (_navigator.Current?.GetType() != viewType)
                _navigator.NavigateTo(createView());
        });
    }
}
