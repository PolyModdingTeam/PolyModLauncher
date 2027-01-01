using System.Diagnostics;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Input;
using Avalonia.Input.GestureRecognizers;
using Avalonia.Interactivity;
using Avalonia.Rendering.Composition;

namespace PolyModLauncher.Core;

public static class TouchScrolling
{
    private const double SpeedLeftAfterOneSecond = 0.15;
    private const double SlowestSpeed = 5;
    private const double LongestFrame = 0.05;
    private const double VisibleSpeed = 50;
    private const int TapMovement = 8;

    private static int _currentGlideId;
    private static int _lastGestureId;
    private static double _glideSpeed;

    public static bool LastPressStoppedGlide { get; private set; }

    public static void Enable()
    {
        ScrollViewer.BringIntoViewOnFocusChangeProperty.OverrideDefaultValue<ScrollViewer>(false);

        Gestures.ScrollGestureInertiaStartingEvent.AddClassHandler<ScrollViewer>(OnGlideStarting);
        Gestures.ScrollGestureEvent.AddClassHandler<ScrollContentPresenter>(StopAvaloniaGlide);
        InputElement.PointerPressedEvent.AddClassHandler<TopLevel>((_, _) => StopGlide(), RoutingStrategies.Tunnel);
        Control.LoadedEvent.AddClassHandler<ScrollContentPresenter>((presenter, _) => AllowTapMovement(presenter));
    }

    private static void AllowTapMovement(ScrollContentPresenter presenter)
    {
        foreach (ScrollGestureRecognizer recognizer in presenter.GestureRecognizers.OfType<ScrollGestureRecognizer>())
            recognizer.ScrollStartDistance = TapMovement;
    }

    private static void StopGlide()
    {
        LastPressStoppedGlide = _glideSpeed > VisibleSpeed;
        _glideSpeed = 0;
        _currentGlideId++;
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
            _glideSpeed = speed.Length;
            await compositor.RequestCommitAsync();
            if (glideId != _currentGlideId)
                return;

            double seconds = Math.Min(frameTimer.Elapsed.TotalSeconds, LongestFrame);
            frameTimer.Restart();

            Vector oldOffset = scroller.Offset;
            scroller.Offset += speed * seconds;
            speed *= Math.Pow(SpeedLeftAfterOneSecond, seconds);

            if (scroller.Offset == oldOffset)
                break;
        }

        _glideSpeed = 0;
    }
}
