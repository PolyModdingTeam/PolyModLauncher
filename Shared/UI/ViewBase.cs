using Avalonia.Controls;

namespace PolyModLauncher.UI;

public abstract class ViewBase : IView
{
    protected Navigator Nav { get; }
    protected ViewBase(Navigator navigator)
    {
        Nav = navigator;
    }

    public abstract Control Build();
    public virtual void OnShown() { }
    public virtual void OnHidden() { }
}
