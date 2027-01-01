using Android.Content;
using PolyModLauncher.Core;

namespace PolyModLauncher;

[Activity(
    Theme = "@android:style/Theme.Translucent.NoTitleBar",
    Exported = true,
    TaskAffinity = "",
    ExcludeFromRecents = true)]
[IntentFilter(
    new[] { Intent.ActionView },
    Categories = new[] { Intent.CategoryDefault },
    DataScheme = "content",
    DataMimeType = "application/octet-stream")]
[IntentFilter(
    new[] { Intent.ActionView },
    Categories = new[] { Intent.CategoryDefault },
    DataScheme = "content",
    DataHost = "*",
    DataMimeType = "*/*",
    DataPathPattern = ".*\\.polymod")]
public sealed class OpenModActivity : Activity
{
    protected override async void OnCreate(Android.OS.Bundle? savedInstanceState)
    {
        base.OnCreate(savedInstanceState);

        Android.Net.Uri? file = Intent?.Data;
        if (file is not null)
            OpenedModFiles.Add(await Task.Run(() => ReadFile(file)));

        ShowLauncher();
        Finish();
    }

    private void ShowLauncher()
    {
        Intent launcher = new(this, typeof(MainActivity));
        launcher.SetAction(Intent.ActionMain);
        launcher.AddCategory(Intent.CategoryLauncher);
        launcher.AddFlags(ActivityFlags.NewTask);
        StartActivity(launcher);
    }

    private byte[] ReadFile(Android.Net.Uri file)
    {
        try
        {
            using Stream? stream = ContentResolver?.OpenInputStream(file);
            using MemoryStream copy = new();
            stream?.CopyTo(copy);
            return copy.ToArray();
        }
        catch (Exception exception)
        {
            Console.WriteLine($"[OpenModActivity] Couldn't read the file: {exception.Message}");
            return Array.Empty<byte>();
        }
    }
}
