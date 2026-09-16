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
    private readonly TextBlock _modFileLabel = new() { Text = "No .polymod file selected", Foreground = AppTheme.MutedBrush };
    private readonly TextBlock _previewFileLabel = new() { Text = "No preview image selected", Foreground = AppTheme.MutedBrush };
    private readonly TextBox _sourceCodeUrl = new() { Watermark = "https://github.com/..." };
    private readonly TextBox _discordThreadId = new() { Watermark = "123456789..." };
    private readonly TextBlock _status = new() { IsVisible = false, TextWrapping = TextWrapping.Wrap };
    private readonly Button _uploadButton = new() { Content = "Upload mod", Classes = { "primary" }, IsEnabled = false };
    private readonly WrapPanel _tags = new() { Orientation = Orientation.Horizontal, ItemWidth = 110, ItemHeight = 32 };
    private IStorageFile? _modFile;
    private IStorageFile? _previewFile;

    public UploadModView(Navigator navigator) : base(navigator) { }

    public override Control Build()
    {
        Button chooseMod = ViewsHelper.CreateButton("Choose .polymod file", async () => await ChooseModAsync());
        Button choosePreview = ViewsHelper.CreateButton("Choose preview image", async () => await ChoosePreviewAsync());
        _uploadButton.Click += async (_, _) => await UploadAsync();

        StackPanel page = ViewsHelper.CreatePage("Creator tools", "Upload a new mod", "Share your next Polytopia experience with the community.");
        StackPanel sourceUrlPanel = new() { Spacing = 6, Children = { new TextBlock { Text = "Source code URL" }, _sourceCodeUrl } };
        StackPanel discordPanel = new() { Spacing = 6, Children = { new TextBlock { Text = "Discord thread ID" }, _discordThreadId } };

        Grid metadataGrid = new()
        {
            ColumnDefinitions = new ColumnDefinitions("*, 12, *"),
            Children = { sourceUrlPanel, discordPanel },
        };
        Grid.SetColumn(discordPanel, 2);
        page.Children.Add(ViewsHelper.CreateCard(new Control[]
        {
            new TextBlock { Text = "Mod file", FontWeight = FontWeight.Bold },
            new TextBlock { Text = "Your .polymod archive must contain manifest.json with id, name, version, and authors.", Foreground = AppTheme.MutedBrush, TextWrapping = TextWrapping.Wrap },
            new StackPanel { Orientation = Orientation.Horizontal, Spacing = 12, Children = { chooseMod, _modFileLabel } },
            new TextBlock { Text = "Preview image", FontWeight = FontWeight.Bold, Margin = new Thickness(0, 10, 0, 0) },
            new TextBlock { Text = "PNG, JPG, or WEBP", Foreground = AppTheme.MutedBrush },
            new StackPanel { Orientation = Orientation.Horizontal, Spacing = 12, Children = { choosePreview, _previewFileLabel } },
            new TextBlock { Text = "Tags", FontWeight = FontWeight.Bold, Margin = new Thickness(0, 10, 0, 0) },
            _tags,
            metadataGrid,
            _status,
            new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Spacing = 10, Children = { ViewsHelper.CreateButton("Cancel", () => Nav.GoBack()), _uploadButton } },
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
            ShowStatus($"Could not load tags: {exception.Message}", true);
        }
    }

    private async Task ChooseModAsync()
    {
        IStorageFile? file = await PickFileAsync("Choose mod archive", new[] { "*.polymod" });
        if (file is null) return;
        _modFile = file;
        _modFileLabel.Text = file.Name;
        RefreshUploadState();
    }

    private async Task ChoosePreviewAsync()
    {
        IStorageFile? file = await PickFileAsync("Choose preview image", new[] { "*.png", "*.jpg", "*.jpeg", "*.webp" });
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
            if (response is null) throw new InvalidOperationException("Server returned empty response");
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