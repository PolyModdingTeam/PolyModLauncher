using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using PolyModLauncher.Core;
using PolyModLauncher.Net;

namespace PolyModLauncher.Views;

public sealed class UploadModView : ViewBase
{
    private readonly TextBlock _modFileLabel = new() { Text = Localization.Get("upload.noMod"), Foreground = AppTheme.MutedBrush };
    private readonly TextBlock _previewFileLabel = new() { Text = Localization.Get("upload.noPreview"), Foreground = AppTheme.MutedBrush };
    private readonly TextBox _sourceCodeUrl = new() { Watermark = Localization.Get("upload.sourceCodePlaceholder") };
    private readonly TextBox _discordThreadId = new() { Watermark = "123456789..." };
    private readonly TextBlock _status = new() { IsVisible = false, TextWrapping = TextWrapping.Wrap };
    private readonly Button _uploadButton = new() { Content = Localization.Get("upload.upload"), Classes = { "primary" }, IsEnabled = false };
    private readonly WrapPanel _tags = new() { Orientation = Orientation.Horizontal, ItemWidth = 110, ItemHeight = 32 };
    private IStorageFile? _modFile;
    private IStorageFile? _previewFile;

    public UploadModView(Navigator navigator) : base(navigator) { }

    public override Control Build()
    {
        Button chooseMod = ViewsHelper.CreateButton(Localization.Get("upload.chooseMod"), async () => await ChooseModAsync());
        Button choosePreview = ViewsHelper.CreateButton(Localization.Get("upload.choosePreview"), async () => await ChoosePreviewAsync());
        _uploadButton.Click += async (_, _) => await UploadAsync();

        StackPanel page = ViewsHelper.CreatePage(Localization.Get("upload.creatorTools"), Localization.Get("upload.title"), Localization.Get("upload.subtitle"));
        StackPanel sourceUrlPanel = new() { Spacing = 6, Children = { new TextBlock { Text = Localization.Get("upload.sourceCodeUrl") }, _sourceCodeUrl } };
        StackPanel discordPanel = new() { Spacing = 6, Children = { new TextBlock { Text = Localization.Get("upload.discordThreadId") }, _discordThreadId } };

        Grid metadataGrid = new()
        {
            ColumnDefinitions = new ColumnDefinitions("*, 12, *"),
            Children = { sourceUrlPanel, discordPanel },
        };
        Grid.SetColumn(discordPanel, 2);
        page.Children.Add(ViewsHelper.CreateCard(new Control[]
        {
            new TextBlock { Text = Localization.Get("upload.modFile"), FontWeight = FontWeight.Bold },
            new TextBlock { Text = Localization.Get("upload.modFileDescription"), Foreground = AppTheme.MutedBrush, TextWrapping = TextWrapping.Wrap },
            new StackPanel { Orientation = Orientation.Horizontal, Spacing = 12, Children = { chooseMod, _modFileLabel } },
            new TextBlock { Text = Localization.Get("upload.previewImage"), FontWeight = FontWeight.Bold, Margin = new Thickness(0, 10, 0, 0) },
            new TextBlock { Text = Localization.Get("upload.imageFormats"), Foreground = AppTheme.MutedBrush },
            new StackPanel { Orientation = Orientation.Horizontal, Spacing = 12, Children = { choosePreview, _previewFileLabel } },
            new TextBlock { Text = Localization.Get("upload.tags"), FontWeight = FontWeight.Bold, Margin = new Thickness(0, 10, 0, 0) },
            _tags,
            metadataGrid,
            _status,
            new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Spacing = 10, Children = { ViewsHelper.CreateButton(Localization.Get("upload.cancel"), () => Nav.GoBack()), _uploadButton } },
        }, 720));

        return new ScrollViewer { Content = page };
    }

    public override async void OnShown()
    {
        try
        {
            List<ModTag>? tags = await BackendApi.GetTagsAsync(App.Backend);
            _tags.Children.Clear();
            if (tags is not null)
            {
                foreach (ModTag tag in tags)
                    _tags.Children.Add(new CheckBox { Content = tag.Name, Tag = tag.Name });
            }
        }
        catch (Exception exception)
        {
            ShowStatus(Localization.Get("upload.statusLoadTagsFailed", exception.Message), true);
        }
    }

    private async Task ChooseModAsync()
    {
        IStorageFile? file = await PickFileAsync(Localization.Get("upload.chooseModTitle"), new[] { "*.polymod" });
        if (file is null) return;
        _modFile = file;
        _modFileLabel.Text = file.Name;
        RefreshUploadState();
    }

    private async Task ChoosePreviewAsync()
    {
        IStorageFile? file = await PickFileAsync(Localization.Get("upload.choosePreviewTitle"), new[] { "*.png", "*.jpg", "*.jpeg", "*.webp" });
        if (file is null) return;
        _previewFile = file;
        _previewFileLabel.Text = file.Name;
        RefreshUploadState();
    }

    private async Task<IStorageFile?> PickFileAsync(string title, string[] patterns)
    {
        TopLevel? topLevel = null;
        if (Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
            topLevel = desktop.MainWindow;
        if (topLevel is null) return null;
        IReadOnlyList<IStorageFile> files = await topLevel.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = title,
            AllowMultiple = false,
            FileTypeFilter = new[] { new FilePickerFileType(title) { Patterns = patterns } },
        });
        return files.FirstOrDefault();
    }

    private void RefreshUploadState() => _uploadButton.IsEnabled = _modFile is not null && _previewFile is not null;

    private async Task UploadAsync()
    {
        if (_modFile is null || _previewFile is null) return;
        _uploadButton.IsEnabled = false;
        try
        {
            byte[] modBytes = await ReadBytesAsync(_modFile);
            byte[] previewBytes = await ReadBytesAsync(_previewFile);
            string selectedTags = string.Join(",", _tags.Children.OfType<CheckBox>().Where(checkBox => checkBox.IsChecked == true).Select(checkBox => checkBox.Tag?.ToString()));
            UploadModResponse? response = await BackendApi.UploadModAsync(App.Backend, modBytes, _modFile.Name, previewBytes, _previewFile.Name, selectedTags, _sourceCodeUrl.Text, _discordThreadId.Text);
            if (response is null) throw new InvalidOperationException(Localization.Get("upload.emptyResponse"));
            ShowStatus(response.Message, false);
            _uploadButton.IsEnabled = false;
        }
        catch (Exception exception)
        {
            ShowStatus(exception.Message, true);
            RefreshUploadState();
        }
    }

    private static async Task<byte[]> ReadBytesAsync(IStorageFile file)
    {
        await using Stream input = await file.OpenReadAsync();
        using MemoryStream output = new();
        await input.CopyToAsync(output);
        return output.ToArray();
    }

    private void ShowStatus(string message, bool error)
    {
        _status.Text = message;
        _status.Foreground = error ? Brushes.OrangeRed : AppTheme.PrimaryBrush;
        _status.IsVisible = true;
    }
}