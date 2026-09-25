using Avalonia.Media;

namespace PolyModLauncher.Core;

public static class AppTheme
{
    public static readonly Color Base100 = Color.Parse("#1d232a");
    public static readonly Color Base200 = Color.Parse("#191e24");
    public static readonly Color Base300 = Color.Parse("#15191e");
    public static readonly Color BaseContent = Color.Parse("#FFFFFF");
    public static readonly Color Muted = Color.Parse("#747d8e");
    public static readonly Color Surface = Color.Parse("#20262e");
    public static readonly Color Border = Color.Parse("#343c48");
    public static readonly Color Tag = Color.Parse("#29313c");

    public static readonly Color Primary = Color.Parse("#7480ff");
    public static readonly Color PrimaryContent = Color.Parse("#0c1524");

    public static readonly Color Accent = Color.Parse("#38bdf8");
    public static readonly Color AccentContent = Color.Parse("#0c1524");

    public static readonly Color Warning = Color.Parse("#f5c542");
    public static readonly Color WarningContent = Color.Parse("#1d232a");
    public static readonly Color Success = Color.Parse("#34d399");
    public static readonly Color Danger = Color.Parse("#f0654a");

    public static readonly IBrush Base100Brush = new SolidColorBrush(Base100);
    public static readonly IBrush Base200Brush = new SolidColorBrush(Base200);
    public static readonly IBrush Base300Brush = new SolidColorBrush(Base300);
    public static readonly IBrush BaseContentBrush = new SolidColorBrush(BaseContent);
    public static readonly IBrush MutedBrush = new SolidColorBrush(Muted);
    public static readonly IBrush SurfaceBrush = new SolidColorBrush(Surface);
    public static readonly IBrush BorderBrush = new SolidColorBrush(Border);
    public static readonly IBrush TagBrush = new SolidColorBrush(Tag);
    public static readonly IBrush PrimaryBrush = new SolidColorBrush(Primary);
    public static readonly IBrush PrimaryContentBrush = new SolidColorBrush(PrimaryContent);
    public static readonly IBrush AccentBrush = new SolidColorBrush(Accent);
    public static readonly IBrush WarningBrush = new SolidColorBrush(Warning);
    public static readonly IBrush WarningContentBrush = new SolidColorBrush(WarningContent);
    public static readonly IBrush SuccessBrush = new SolidColorBrush(Success);
    public static readonly IBrush DangerBrush = new SolidColorBrush(Danger);

    public static Color Mix(Color a, Color b, double t)
    {
        byte Lerp(byte x, byte y) => (byte)(x + (y - x) * t);
        return Color.FromRgb(Lerp(a.R, b.R), Lerp(a.G, b.G), Lerp(a.B, b.B));
    }
}