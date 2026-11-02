using Avalonia.Controls;

namespace PolyModLauncher.Core;

public interface IView
{
    Control Build();
    void OnShown() { }
    void OnHidden() { }
}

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
