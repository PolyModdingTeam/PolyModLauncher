using Avalonia.Controls;

namespace PolyModLauncher.Core;

public sealed class Navigator
{
    private readonly Stack<IView> _stack = new();
    private ContentControl? _host;

    public event Action<IView>? Navigated;

    public void AttachHost(ContentControl host) => _host = host;
    public IView? Current => _stack.Count > 0 ? _stack.Peek() : null;

    public void NavigateTo(IView view)
    {
        Current?.OnHidden();
        _stack.Push(view);
        Show(view);
    }

    public bool CanGoBack => _stack.Count > 1;

    public void GoBack()
    {
        if (!CanGoBack) return;

        var leaving = _stack.Pop();
        leaving.OnHidden();

        Show(_stack.Peek());
    }

    public void Reset(IView view)
    {
        while (_stack.Count > 0)
            _stack.Pop().OnHidden();

        _stack.Push(view);
        Show(view);
    }

    private void Show(IView view)
    {
        if (_host is null)
            throw new InvalidOperationException("Navigator has no host attached yet.");

        _host.Content = view.Build();
        view.OnShown();
        Navigated?.Invoke(view);
    }
}
