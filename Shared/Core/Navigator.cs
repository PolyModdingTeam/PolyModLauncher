using Avalonia;
using Avalonia.Controls;
using Avalonia.Animation;
using Avalonia.Animation.Easings;
using Avalonia.Threading;

namespace PolyModLauncher.Core;

public sealed class Navigator
{
    private readonly Stack<IView> _stack = new();
    private readonly Dictionary<IView, Control> _builtViews = new();
    private ContentControl? _host;

    public event Action<IView>? Navigated;

    public void AttachHost(ContentControl host)
    {
        _host = host;
    }

    public IView? Current
    {
        get
        {
            return _stack.Count > 0 ? _stack.Peek() : null;
        }
    }

    public void NavigateTo(IView view)
    {
        Current?.OnHidden();
        _stack.Push(view);
        Show(view);
    }

    public bool CanGoBack
    {
        get
        {
            return _stack.Count > 1;
        }
    }

    public void GoBack()
    {
        if (!CanGoBack) return;

        IView leaving = _stack.Pop();
        Discard(leaving);
        _builtViews.Remove(leaving);

        Show(_stack.Peek());
    }

    public void Reset(IView view)
    {
        while (_stack.Count > 0)
            Discard(_stack.Pop());

        _builtViews.Clear();
        _stack.Push(view);
        Show(view);
    }

    private static void Discard(IView view)
    {
        view.OnHidden();
        (view as IDisposable)?.Dispose();
    }

    private void Show(IView view)
    {
        if (_host is null)
            throw new InvalidOperationException("Navigator has no host attached yet.");

        if (!_builtViews.TryGetValue(view, out Control? content))
        {
            content = view.Build();
            _builtViews[view] = content;
        }

        content.Opacity = 0;
        content.Transitions = new Transitions
        {
            new DoubleTransition
            {
                Property = Visual.OpacityProperty,
                Duration = TimeSpan.FromMilliseconds(400),
                Easing = new CubicEaseOut(),
            },
        };

        _host.Content = content;
        Dispatcher.UIThread.Post(() => content.Opacity = 1, DispatcherPriority.Render);
        view.OnShown();
        Navigated?.Invoke(view);
    }
}
