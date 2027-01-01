using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Material.Icons;
using PolyModLauncher.Core;
using PolyModLauncher.Platforms;
using PolyModLauncher.UI;
using PolyModLauncher.Updates;

namespace PolyModLauncher.Views;

public sealed class MainView : UserControl
{
    private readonly Navigator _navigator;
    private readonly ContentControl _contentHost = new()
    {
        HorizontalContentAlignment = HorizontalAlignment.Stretch,
        VerticalContentAlignment = VerticalAlignment.Stretch,
    };

    private readonly Grid _root = new() { RowDefinitions = new RowDefinitions("*, Auto") };
    private Control? _navigationBar;
    private LauncherUpdatePopup? _updatePopup;

    public MainView(Navigator navigator)
    {
        _navigator = navigator;

        Grid.SetRow(_contentHost, 0);
        _root.Children.Add(_contentHost);
        Content = _root;

        navigator.AttachHost(_contentHost);
        navigator.Navigated += _ => Refresh();
        AppTheme.Changed += OnThemeChanged;

        Refresh();
    }

    public void ShowUpdatePopup(string newVersion)
    {
        _updatePopup = new LauncherUpdatePopup(newVersion) { ZIndex = 1 };
        _updatePopup.Closed += CloseUpdatePopup;

        Grid.SetRowSpan(_updatePopup, 2);
        _root.Children.Add(_updatePopup);
    }

    private void CloseUpdatePopup()
    {
        if (_updatePopup is null)
            return;

        _root.Children.Remove(_updatePopup);
        _updatePopup = null;
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);

        TopLevel? topLevel = TopLevel.GetTopLevel(this);
        if (!Platform.Current.IsMobile || topLevel is null)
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
        if (_updatePopup is not null)
        {
            CloseUpdatePopup();
            e.Handled = true;
            return;
        }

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

    private void Refresh()
    {
        Background = AppTheme.Base100Brush;
        Foreground = AppTheme.BaseContentBrush;

        if (_navigationBar is not null)
            _root.Children.Remove(_navigationBar);

        _navigationBar = BuildNavigationBar();

        Grid.SetRow(_navigationBar, 1);
        _root.Children.Add(_navigationBar);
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

        if (Platform.Current.IsMobile)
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

        return UiElements.CreateNavButton(text, icon, isActive, () =>
        {
            if (_navigator.Current?.GetType() != viewType)
                _navigator.Reset(createView());
        });
    }
}
