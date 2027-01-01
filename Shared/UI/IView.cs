using Avalonia.Controls;

namespace PolyModLauncher.UI;

public interface IView
{
    Control Build();
    void OnShown() { }
    void OnHidden() { }
}
