using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input.Platform;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using Material.Icons;
using PolyModLauncher.Core;

namespace PolyModLauncher.Views;

public sealed class LogsView : ViewBase
{
    private const int MaxVisibleLines = 1000;

    private static readonly FilePickerFileType ZipFileType = new("Zip")
    {
        Patterns = new[] { "*.zip" },
        MimeTypes = new[] { "application/zip" },
    };

    private readonly ComboBox _picker = new() { HorizontalAlignment = HorizontalAlignment.Stretch };
    private readonly TextBlock _status = new()
    {
        Foreground = AppTheme.MutedBrush,
        FontSize = 13,
        TextWrapping = TextWrapping.Wrap,
    };
    private readonly SelectableTextBlock _logText = new()
    {
        FontFamily = new FontFamily("Consolas, Menlo, monospace"),
        FontSize = 12,
        TextWrapping = TextWrapping.Wrap,
    };
    private readonly ScrollViewer _logScroller = new();
    private readonly Button _copyButton;
    private readonly Button _saveButton;

    private List<LogFile> _logs = new();

    public LogsView(Navigator navigator) : base(navigator)
    {
        _copyButton = ViewsHelper.CreateButton(Localization.Get("logs.copy"), () => _ = CopyAsync());
        _saveButton = ViewsHelper.CreateButton(Localization.Get("logs.saveAll"), () => _ = SaveAllAsync(), "primary");
        _picker.SelectionChanged += (_, _) => _ = ShowSelectedLogAsync();
    }

    public override Control Build()
    {
        StackPanel title = new()
        {
            Orientation = Orientation.Horizontal,
            Spacing = 10,
            Children =
            {
                ViewsHelper.CreateIcon(MaterialIconKind.TextBoxOutline, 28, AppTheme.PrimaryBrush),
                new TextBlock { Text = Localization.Get("logs.title"), Classes = { "page-title" } },
            },
        };

        WrapPanel buttons = new();
        AddButton(buttons, _saveButton);
        AddButton(buttons, _copyButton);
        AddButton(buttons, ViewsHelper.CreateButton(Localization.Get("logs.refresh"), () => _ = RefreshAsync()));
        AddButton(buttons, ViewsHelper.CreateButton(Localization.Get("logs.back"), () => Nav.GoBack()));

        StackPanel controls = new()
        {
            Spacing = 12,
            Margin = new Thickness(0, 0, 0, 12),
            Children = { title, _picker, buttons, _status },
        };

        _logScroller.Content = _logText;
        Border logCard = new() { Child = _logScroller, Padding = new Thickness(12), Classes = { "card" } };

        Grid page = new()
        {
            RowDefinitions = new RowDefinitions("Auto, *"),
            MaxWidth = 900,
            Margin = new Thickness(16, 20),
        };
        Grid.SetRow(controls, 0);
        Grid.SetRow(logCard, 1);
        page.Children.Add(controls);
        page.Children.Add(logCard);

        return page;
    }

    public override void OnShown()
    {
        _ = RefreshAsync();
    }

    private static void AddButton(WrapPanel buttons, Button button)
    {
        button.Margin = new Thickness(0, 0, 8, 8);
        buttons.Children.Add(button);
    }

    private async Task RefreshAsync()
    {
        string? selectedPath = (_picker.SelectedItem as LogFile)?.FullPath;

        try
        {
            _logs = await LogFiles.FindAsync(Settings.ExecutablePath);
        }
        catch (Exception exception)
        {
            ShowError(exception);
            return;
        }

        bool hasLogs = _logs.Count > 0;
        _picker.IsVisible = hasLogs;
        _copyButton.IsEnabled = hasLogs;
        _saveButton.IsEnabled = hasLogs;
        _picker.ItemsSource = _logs;

        if (!hasLogs)
        {
            _logText.Text = "";
            _status.Text = Localization.Get("logs.empty");
            return;
        }

        _picker.SelectedItem = _logs.FirstOrDefault(log => log.FullPath == selectedPath) ?? _logs[0];
        await ShowSelectedLogAsync();
    }

    private async Task ShowSelectedLogAsync()
    {
        if (_picker.SelectedItem is not LogFile log)
            return;

        try
        {
            string text = await LogFiles.ReadAsync(log);
            string[] lines = text.TrimEnd().Split('\n');

            _logText.Text = string.Join('\n', lines.TakeLast(MaxVisibleLines));
            _status.Text = lines.Length > MaxVisibleLines
                ? Localization.Get("logs.showingLast", MaxVisibleLines, lines.Length)
                : Localization.Get("logs.showingAll", lines.Length);

            Dispatcher.UIThread.Post(_logScroller.ScrollToEnd, DispatcherPriority.Background);
        }
        catch (Exception exception)
        {
            ShowError(exception);
        }
    }

    private async Task CopyAsync()
    {
        IClipboard? clipboard = TopLevel.GetTopLevel(_logText)?.Clipboard;
        if (clipboard is null || _picker.SelectedItem is not LogFile log)
            return;

        try
        {
            await clipboard.SetTextAsync(await LogFiles.ReadAsync(log));
            _status.Text = Localization.Get("logs.copied", log);
        }
        catch (Exception exception)
        {
            ShowError(exception);
        }
    }

    private async Task SaveAllAsync()
    {
        IStorageProvider? storage = TopLevel.GetTopLevel(_logText)?.StorageProvider;
        if (storage is null)
            return;

        try
        {
            string date = DateTime.Now.ToString("yyyy-MM-dd-HHmm", CultureInfo.InvariantCulture);
            IStorageFile? file = await storage.SaveFilePickerAsync(new FilePickerSaveOptions
            {
                Title = Localization.Get("logs.saveAll"),
                SuggestedFileName = $"polymod-logs-{date}.zip",
                DefaultExtension = "zip",
                FileTypeChoices = new[] { ZipFileType },
            });
            if (file is null)
                return;

            byte[] zipBytes = await LogFiles.CreateZipAsync(_logs);
            using Stream target = await file.OpenWriteAsync();
            await target.WriteAsync(zipBytes);

            _status.Text = Localization.Get("logs.saved", _logs.Count, file.Name);
        }
        catch (Exception exception)
        {
            ShowError(exception);
        }
    }

    private void ShowError(Exception exception)
    {
        Console.WriteLine($"[LogsView] {exception.Message}");
        _status.Text = Localization.Get("logs.failed", exception.Message);
    }
}
