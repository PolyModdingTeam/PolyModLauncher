using System.Diagnostics;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Rendering.Composition;

namespace PolyModLauncher.Core;

public static class TouchScrolling
{
    private const double SpeedLeftAfterOneSecond = 0.15;
    private const double SlowestSpeed = 5;
    private const double LongestFrame = 0.05;

    private static int _currentGlideId;
    private static int _lastGestureId;

    public static void Enable()
    {
        ScrollViewer.BringIntoViewOnFocusChangeProperty.OverrideDefaultValue<ScrollViewer>(false);

        Gestures.ScrollGestureInertiaStartingEvent.AddClassHandler<ScrollViewer>(OnGlideStarting);
        Gestures.ScrollGestureEvent.AddClassHandler<ScrollContentPresenter>(StopAvaloniaGlide);
        InputElement.PointerPressedEvent.AddClassHandler<TopLevel>((_, _) => _currentGlideId++, RoutingStrategies.Tunnel);
    }

    private static void OnGlideStarting(ScrollViewer scroller, ScrollGestureInertiaStartingEventArgs args)
    {
        args.Handled = true;
        _lastGestureId = args.Id;
        _ = GlideAsync(scroller, args.Inertia);
    }

    private static void StopAvaloniaGlide(ScrollContentPresenter presenter, ScrollGestureEventArgs args)
    {
        if (args.Id != _lastGestureId)
            return;

        args.Handled = true;
        args.ShouldEndScrollGesture = true;
    }

    private static async Task GlideAsync(ScrollViewer scroller, Vector speed)
    {
        Compositor? compositor = ElementComposition.GetElementVisual(scroller)?.Compositor;
        if (compositor is null)
            return;

        _currentGlideId++;
        int glideId = _currentGlideId;
        Stopwatch frameTimer = Stopwatch.StartNew();

        while (speed.Length > SlowestSpeed)
        {
            await compositor.RequestCommitAsync();
            if (glideId != _currentGlideId)
                return;

            double seconds = Math.Min(frameTimer.Elapsed.TotalSeconds, LongestFrame);
            frameTimer.Restart();

            Vector oldOffset = scroller.Offset;
            scroller.Offset += speed * seconds;
            speed *= Math.Pow(SpeedLeftAfterOneSecond, seconds);

            if (scroller.Offset == oldOffset)
                return;
        }
    }
}
