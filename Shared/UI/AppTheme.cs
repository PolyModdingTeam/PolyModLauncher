using Avalonia.Media;
using PolyModLauncher.Core;

namespace PolyModLauncher.UI;

public static class AppTheme
{
    public static event Action? Changed;

    public static bool IsDark = true;

    public static Color Base100 = Color.Parse("#1d232a");
    public static Color Base200 = Color.Parse("#191e24");
    public static Color Base300 = Color.Parse("#15191e");
    public static Color BaseContent = Color.Parse("#ffffff");
    public static Color Muted = Color.Parse("#747d8e");
    public static Color Surface = Color.Parse("#20262e");
    public static Color Border = Color.Parse("#343c48");
    public static Color Tag = Color.Parse("#29313c");

    public static Color Primary = Color.Parse("#7480ff");
    public static Color PrimaryContent = Color.Parse("#0c1524");

    public static Color Accent = Color.Parse("#38bdf8");
    public static Color AccentContent = Color.Parse("#0c1524");

    public static Color Warning = Color.Parse("#f5c542");
    public static Color WarningContent = Color.Parse("#1d232a");
    public static Color Success = Color.Parse("#34d399");
    public static Color Danger = Color.Parse("#f0654a");

    public static IBrush Base100Brush = new SolidColorBrush(Base100);
    public static IBrush Base200Brush = new SolidColorBrush(Base200);
    public static IBrush Base300Brush = new SolidColorBrush(Base300);
    public static IBrush BaseContentBrush = new SolidColorBrush(BaseContent);
    public static IBrush MutedBrush = new SolidColorBrush(Muted);
    public static IBrush SurfaceBrush = new SolidColorBrush(Surface);
    public static IBrush BorderBrush = new SolidColorBrush(Border);
    public static IBrush TagBrush = new SolidColorBrush(Tag);
    public static IBrush PrimaryBrush = new SolidColorBrush(Primary);
    public static IBrush PrimaryContentBrush = new SolidColorBrush(PrimaryContent);
    public static IBrush AccentBrush = new SolidColorBrush(Accent);
    public static IBrush WarningBrush = new SolidColorBrush(Warning);
    public static IBrush WarningContentBrush = new SolidColorBrush(WarningContent);
    public static IBrush SuccessBrush = new SolidColorBrush(Success);
    public static IBrush DangerBrush = new SolidColorBrush(Danger);

    static AppTheme()
    {
        Apply(Settings.UseDarkTheme);
    }

    public static void SetDark(bool dark)
    {
        if (IsDark == dark)
            return;

        Apply(dark);
        Changed?.Invoke();
    }

    private static void Apply(bool dark)
    {
        IsDark = dark;

        if (dark)
        {
            Base100 = Color.Parse("#1d232a");
            Base200 = Color.Parse("#191e24");
            Base300 = Color.Parse("#15191e");
            BaseContent = Color.Parse("#ffffff");
            Muted = Color.Parse("#747d8e");
            Surface = Color.Parse("#20262e");
            Border = Color.Parse("#343c48");
            Tag = Color.Parse("#29313c");
            Primary = Color.Parse("#7480ff");
            PrimaryContent = Color.Parse("#0c1524");
            Accent = Color.Parse("#38bdf8");
            AccentContent = Color.Parse("#0c1524");
            Warning = Color.Parse("#f5c542");
            WarningContent = Color.Parse("#1d232a");
            Success = Color.Parse("#34d399");
            Danger = Color.Parse("#f0654a");
        }
        else
        {
            Base100 = Color.Parse("#ffffff");
            Base200 = Color.Parse("#f4f6f9");
            Base300 = Color.Parse("#e6e9ef");
            BaseContent = Color.Parse("#1d232a");
            Muted = Color.Parse("#6b7486");
            Surface = Color.Parse("#ffffff");
            Border = Color.Parse("#d8dde5");
            Tag = Color.Parse("#eceff4");
            Primary = Color.Parse("#5a67f2");
            PrimaryContent = Color.Parse("#ffffff");
            Accent = Color.Parse("#0284c7");
            AccentContent = Color.Parse("#ffffff");
            Warning = Color.Parse("#b4790a");
            WarningContent = Color.Parse("#fff8e6");
            Success = Color.Parse("#0f9d63");
            Danger = Color.Parse("#d33f26");
        }

        Base100Brush = new SolidColorBrush(Base100);
        Base200Brush = new SolidColorBrush(Base200);
        Base300Brush = new SolidColorBrush(Base300);
        BaseContentBrush = new SolidColorBrush(BaseContent);
        MutedBrush = new SolidColorBrush(Muted);
        SurfaceBrush = new SolidColorBrush(Surface);
        BorderBrush = new SolidColorBrush(Border);
        TagBrush = new SolidColorBrush(Tag);
        PrimaryBrush = new SolidColorBrush(Primary);
        PrimaryContentBrush = new SolidColorBrush(PrimaryContent);
        AccentBrush = new SolidColorBrush(Accent);
        WarningBrush = new SolidColorBrush(Warning);
        WarningContentBrush = new SolidColorBrush(WarningContent);
        SuccessBrush = new SolidColorBrush(Success);
        DangerBrush = new SolidColorBrush(Danger);
    }

    public static Color Mix(Color a, Color b, double t)
    {
        byte Lerp(byte x, byte y) => (byte)(x + (y - x) * t);
        return Color.FromRgb(Lerp(a.R, b.R), Lerp(a.G, b.G), Lerp(a.B, b.B));
    }
}
