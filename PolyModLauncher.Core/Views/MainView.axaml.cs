using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Input.Platform;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using PolyModLauncher.Services;

namespace PolyModLauncher.Views;

public partial class MainView : UserControl
{
    private static readonly string[] ContentModExtensions = { ".polymod", ".zip" };

    private readonly ObservableCollection<string> _mods = new();
    private bool _pluginInstalled;
    private string _logSource = "bepinex";
    private DispatcherTimer? _logTimer;
    private bool _logLoading;
    private int _logTick;

    public MainView()
    {
        InitializeComponent();

        if (GameLauncher.Current is not { IsSupported: true })
        {
            LaunchButton.IsEnabled = false;
            StatusText.Text = "Launching is only available in the Android build.";
        }

        if (LogViewer.Current is not { IsSupported: true })
        {
            ViewLogsButton.IsVisible = false;
        }

        // The floating overlay only exists on Android; the toggle is meaningless elsewhere.
        DebugOverlayRow.IsVisible = GameLauncher.Current is { IsSupported: true };
        DebugOverlaySwitch.IsChecked = LauncherSettings.DebugOverlay;

        ModsList.ItemsSource = _mods;
        if (ModManager.Current is { IsSupported: true })
        {
            RefreshPlugin();
            RefreshMods();
        }
        else
        {
            SelectPluginButton.IsEnabled = false;
            AddModButton.IsEnabled = false;
            PluginStatus.Text = "Mod management is only available in the Android build.";
        }
    }

    private void RefreshPlugin()
    {
        var name = ModManager.Current?.GetPluginName();
        _pluginInstalled = !string.IsNullOrEmpty(name);
        PluginStatus.Text = _pluginInstalled ? name! : "Not installed";
        RemovePluginButton.IsVisible = _pluginInstalled;
        // Content mods are loaded by PolyMod, so they can only be added once the plugin is installed.
        AddModButton.IsEnabled = _pluginInstalled;
        UpdateModsStatus();
    }

    private void RefreshMods()
    {
        _mods.Clear();
        foreach (var mod in ModManager.Current?.ListContentMods() ?? Array.Empty<string>())
        {
            _mods.Add(mod);
        }
        UpdateModsStatus();
    }

    private void UpdateModsStatus()
    {
        if (!_pluginInstalled)
        {
            ModsStatus.Text = "Install PolyMod first to add mods.";
            return;
        }
        ModsStatus.Text = _mods.Count == 0
            ? "No mods installed."
            : $"{_mods.Count} mod(s) installed.";
    }

    private void OnLaunchClick(object? sender, RoutedEventArgs e)
    {
        var launcher = GameLauncher.Current;
        if (launcher is not { IsSupported: true })
        {
            StatusText.Text = "Launching is not available on this platform.";
            return;
        }

        try
        {
            StatusText.Text = "Starting Polytopia with BepInEx…";
            launcher.LaunchPolytopia();
        }
        catch (Exception ex)
        {
            StatusText.Text = "Launch failed: " + ex.Message;
        }
    }

    private async void OnSelectPluginClick(object? sender, RoutedEventArgs e)
    {
        var manager = ModManager.Current;
        if (manager is not { IsSupported: true })
        {
            return;
        }

        var top = TopLevel.GetTopLevel(this);
        if (top is null)
        {
            return;
        }

        try
        {
            var files = await top.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
            {
                Title = "Select the PolyMod plugin (.dll)",
                AllowMultiple = false,
                FileTypeFilter = new[]
                {
                    new FilePickerFileType("BepInEx plugin (.dll)") { Patterns = new[] { "*.dll" } }
                }
            });

            var file = files.FirstOrDefault();
            if (file is null)
            {
                return;
            }

            if (!file.Name.EndsWith(".dll", StringComparison.OrdinalIgnoreCase))
            {
                PluginStatus.Text = "Only .dll files can be used as the PolyMod plugin.";
                return;
            }

            await using var stream = await file.OpenReadAsync();
            await manager.SetPluginAsync(stream, file.Name);
            RefreshPlugin();
        }
        catch (Exception ex)
        {
            PluginStatus.Text = "Failed: " + ex.Message;
        }
    }

    private void OnRemovePluginClick(object? sender, RoutedEventArgs e)
    {
        if (ModManager.Current is not { IsSupported: true })
        {
            return;
        }

        try
        {
            ModManager.Current.RemovePlugin();
            RefreshPlugin();
        }
        catch (Exception ex)
        {
            PluginStatus.Text = "Remove failed: " + ex.Message;
        }
    }

    private async void OnAddModClick(object? sender, RoutedEventArgs e)
    {
        var manager = ModManager.Current;
        if (manager is not { IsSupported: true } || !_pluginInstalled)
        {
            return;
        }

        var top = TopLevel.GetTopLevel(this);
        if (top is null)
        {
            return;
        }

        try
        {
            var files = await top.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
            {
                Title = "Add PolyMod mods (.polymod / .zip)",
                AllowMultiple = true,
                FileTypeFilter = new[]
                {
                    new FilePickerFileType("PolyMod mod") { Patterns = new[] { "*.polymod", "*.zip" } }
                }
            });

            var added = 0;
            var skipped = 0;
            foreach (var file in files)
            {
                if (!ContentModExtensions.Any(ext => file.Name.EndsWith(ext, StringComparison.OrdinalIgnoreCase)))
                {
                    skipped++;
                    continue;
                }

                await using var stream = await file.OpenReadAsync();
                await manager.AddContentModAsync(stream, file.Name);
                added++;
            }

            RefreshMods();
            if (added > 0)
            {
                ModsStatus.Text = $"Added {added} mod(s)" + (skipped > 0 ? $"; skipped {skipped} (only .polymod/.zip)." : ".");
            }
            else if (skipped > 0)
            {
                ModsStatus.Text = "Only .polymod or .zip mods can be added.";
            }
        }
        catch (Exception ex)
        {
            ModsStatus.Text = "Add failed: " + ex.Message;
        }
    }

    private void OnDebugOverlayToggled(object? sender, RoutedEventArgs e)
    {
        LauncherSettings.DebugOverlay = DebugOverlaySwitch.IsChecked == true;
        LauncherSettings.Save();
    }

    private void OnViewLogsClick(object? sender, RoutedEventArgs e)
    {
        LogsOverlay.IsVisible = true;
        LoadLog();
        // Tail while open: re-read every 2s (logcat every 4s — it execs a process).
        _logTimer ??= new DispatcherTimer { Interval = TimeSpan.FromSeconds(2) };
        _logTimer.Tick -= OnLogTimerTick;
        _logTimer.Tick += OnLogTimerTick;
        _logTimer.Start();
    }

    private void OnLogsCloseClick(object? sender, RoutedEventArgs e)
    {
        LogsOverlay.IsVisible = false;
        _logTimer?.Stop();
    }

    private void OnLogTimerTick(object? sender, EventArgs e)
    {
        _logTick++;
        if (_logSource != "logcat" || _logTick % 2 == 0)
        {
            RefreshLogQuiet();
        }
    }

    private async void RefreshLogQuiet()
    {
        if (_logLoading || !LogsOverlay.IsVisible)
        {
            return;
        }
        _logLoading = true;
        var source = _logSource;
        var text = await Task.Run(() => LogViewer.Current?.ReadLog(source) ?? string.Empty);
        _logLoading = false;
        if (source != _logSource || !LogsOverlay.IsVisible || text == LogText.Text)
        {
            return;
        }
        // Stay pinned to the tail unless the user scrolled up to read something.
        var atBottom = LogScroll.Offset.Y + LogScroll.Viewport.Height >= LogScroll.Extent.Height - 80;
        LogText.Text = text;
        if (atBottom)
        {
            Dispatcher.UIThread.Post(() => LogScroll.ScrollToEnd());
        }
    }

    private void OnLogSourceClick(object? sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: string id })
        {
            _logSource = id;
            LoadLog();
        }
    }

    private void OnLogRefreshClick(object? sender, RoutedEventArgs e) => LoadLog();

    private async void OnLogCopyClick(object? sender, RoutedEventArgs e)
    {
        var top = TopLevel.GetTopLevel(this);
        if (top?.Clipboard is { } clipboard)
        {
            await clipboard.SetTextAsync(LogText.Text ?? string.Empty);
        }
    }

    private async void LoadLog()
    {
        foreach (var (button, id) in new[] { (LogSrcBepInEx, "bepinex"), (LogSrcEngine, "engine"), (LogSrcLogcat, "logcat") })
        {
            button.Background = new SolidColorBrush(Color.Parse(id == _logSource ? "#6366f1" : "#1a1f2e"));
        }

        var source = _logSource;
        LogText.Text = "Loading…";
        // Off the UI thread: logcat is an external process and the files can be large.
        var text = await Task.Run(() => LogViewer.Current?.ReadLog(source) ?? string.Empty);
        if (source != _logSource || !LogsOverlay.IsVisible)
        {
            return; // user switched source or closed the overlay meanwhile
        }
        LogText.Text = text;
        Dispatcher.UIThread.Post(() => LogScroll.ScrollToEnd());
    }

    private void OnRemoveModClick(object? sender, RoutedEventArgs e)
    {
        if (sender is not Button { DataContext: string name })
        {
            return;
        }
        if (ModManager.Current is not { IsSupported: true })
        {
            return;
        }

        try
        {
            ModManager.Current.RemoveContentMod(name);
            RefreshMods();
            ModsStatus.Text = $"Removed {name}.";
        }
        catch (Exception ex)
        {
            ModsStatus.Text = "Remove failed: " + ex.Message;
        }
    }
}
