using System;
using System.Threading.Tasks;
using Android.Content;
using Android.Graphics;
using Android.Graphics.Drawables;
using Android.OS;
using Android.Runtime;
using Android.Util;
using Android.Views;
using Android.Widget;

namespace PolyModLauncher.Android;

// Floating log viewer drawn over everything (including the game's :fusion process) via a
// SYSTEM_ALERT_WINDOW overlay. Lives in the launcher process, so it keeps working even when
// the game crashes — that is its whole point. A draggable bubble toggles a panel that shows
// the same sources as the in-app viewer (AndroidLogViewer); long-press the bubble to dismiss.
public static class LogOverlay
{
    private static readonly AndroidLogViewer Viewer = new();
    // Posts always run on the UI thread even when the panel view is already detached —
    // View.Post on a detached view can silently never execute (and would wedge _loading).
    private static readonly Handler MainHandler = new(Looper.MainLooper!);

    private static IWindowManager? _wm;
    private static View? _bubble;
    private static LinearLayout? _panel;
    private static TextView? _logText;
    private static ScrollView? _scroll;
    private static TextView? _tabBepInEx;
    private static TextView? _tabEngine;
    private static TextView? _tabLogcat;
    private static string _source = "bepinex";
    private static bool _loading;
    private static int _tick;

    private const string ColorAccent = "#6366f1";
    private const string ColorPanel = "#1a1f2e";
    private const string ColorTabIdle = "#374151";
    private const string ColorText = "#d1d5db";

    public static bool HasPermission(Context context)
        => !OperatingSystem.IsAndroidVersionAtLeast(23)
           || global::Android.Provider.Settings.CanDrawOverlays(context);

    public static void RequestPermission(Context context)
    {
        var intent = new Intent(
            global::Android.Provider.Settings.ActionManageOverlayPermission,
            global::Android.Net.Uri.Parse("package:" + context.PackageName));
        intent.AddFlags(ActivityFlags.NewTask);
        context.StartActivity(intent);
    }

    public static void Show(Context context)
    {
        if (_bubble != null)
        {
            return;
        }

        var app = context.ApplicationContext!;
        _wm = app.GetSystemService(Context.WindowService)!.JavaCast<IWindowManager>()!;
        var metrics = app.Resources!.DisplayMetrics!;
        var density = metrics.Density;

        // Bubble: the PolyMod app icon, rounded like the launcher's; draggable; tap toggles
        // the panel, long-press hides.
        var size = (int)(48 * density);
        var bubble = new ImageView(app);
        bubble.SetImageResource(Resource.Drawable.Icon);
        bubble.SetScaleType(ImageView.ScaleType.CenterCrop);
        bubble.ClipToOutline = true;
        bubble.OutlineProvider = new RoundedOutlineProvider(size * 0.3f);
        var lp = new WindowManagerLayoutParams(
            size, size,
            OverlayWindowType(),
            WindowManagerFlags.NotFocusable,
            Format.Translucent)
        {
            Gravity = GravityFlags.Top | GravityFlags.Start,
            X = metrics.WidthPixels - size - (int)(8 * density),
            Y = metrics.HeightPixels / 3,
        };

        float downRawX = 0, downRawY = 0;
        int startX = 0, startY = 0;
        long downMs = 0;
        var touchSlop = 12 * density;
        bubble.Touch += (_, e) =>
        {
            var ev = e.Event!;
            switch (ev.ActionMasked)
            {
                case MotionEventActions.Down:
                    downRawX = ev.RawX;
                    downRawY = ev.RawY;
                    startX = lp.X;
                    startY = lp.Y;
                    downMs = SystemClock.ElapsedRealtime();
                    break;
                case MotionEventActions.Move:
                    lp.X = startX + (int)(ev.RawX - downRawX);
                    lp.Y = startY + (int)(ev.RawY - downRawY);
                    _wm?.UpdateViewLayout(bubble, lp);
                    break;
                case MotionEventActions.Up:
                    var moved = Math.Abs(ev.RawX - downRawX) + Math.Abs(ev.RawY - downRawY);
                    if (moved < touchSlop)
                    {
                        if (SystemClock.ElapsedRealtime() - downMs > 500)
                        {
                            Hide();
                        }
                        else
                        {
                            TogglePanel(app);
                        }
                    }
                    break;
            }
            e.Handled = true;
        };

        _wm.AddView(bubble, lp);
        _bubble = bubble;
    }

    public static void Hide()
    {
        HidePanel();
        if (_bubble != null)
        {
            _wm?.RemoveView(_bubble);
            _bubble = null;
        }
    }

    private static WindowManagerTypes OverlayWindowType()
        => OperatingSystem.IsAndroidVersionAtLeast(26)
            ? WindowManagerTypes.ApplicationOverlay
            : WindowManagerTypes.Phone;

    private static void TogglePanel(Context app)
    {
        if (_panel != null)
        {
            HidePanel();
            return;
        }

        var metrics = app.Resources!.DisplayMetrics!;
        var density = metrics.Density;
        int Dp(float dp) => (int)(dp * density);

        var root = new LinearLayout(app) { Orientation = Orientation.Vertical };
        var rootBg = new GradientDrawable();
        rootBg.SetColor(Color.ParseColor(ColorPanel).ToArgb());
        rootBg.SetCornerRadius(Dp(12));
        root.Background = rootBg;
        root.SetPadding(Dp(10), Dp(10), Dp(10), Dp(10));

        // Header: source tabs + refresh / copy / close.
        var header = new LinearLayout(app) { Orientation = Orientation.Horizontal };
        TextView MakeButton(string text, Action onClick)
        {
            var button = new TextView(app) { Text = text, Gravity = GravityFlags.Center };
            button.SetTextColor(Color.White);
            button.SetTextSize(ComplexUnitType.Sp, 12f);
            button.SetPadding(Dp(10), Dp(6), Dp(10), Dp(6));
            var bg = new GradientDrawable();
            bg.SetColor(Color.ParseColor(ColorTabIdle).ToArgb());
            bg.SetCornerRadius(Dp(8));
            button.Background = bg;
            button.Click += (_, _) => onClick();
            var buttonLp = new LinearLayout.LayoutParams(
                ViewGroup.LayoutParams.WrapContent, ViewGroup.LayoutParams.WrapContent);
            buttonLp.SetMargins(0, 0, Dp(6), 0);
            button.LayoutParameters = buttonLp;
            return button;
        }

        _tabBepInEx = MakeButton("BepInEx", () => { _source = "bepinex"; LoadLog(); });
        _tabEngine = MakeButton("Engine", () => { _source = "engine"; LoadLog(); });
        _tabLogcat = MakeButton("Logcat", () => { _source = "logcat"; LoadLog(); });
        header.AddView(_tabBepInEx);
        header.AddView(_tabEngine);
        header.AddView(_tabLogcat);
        header.AddView(MakeButton("⟳", () => LoadLog()));
        header.AddView(MakeButton("Copy", () => CopyToClipboard(app)));
        header.AddView(MakeButton("✕", HidePanel));
        root.AddView(header);

        _scroll = new ScrollView(app);
        _logText = new TextView(app) { Typeface = Typeface.Monospace };
        _logText.SetTextColor(Color.ParseColor(ColorText));
        _logText.SetTextSize(ComplexUnitType.Sp, 10f);
        _logText.SetPadding(0, Dp(8), 0, 0);
        _scroll.AddView(_logText);
        root.AddView(_scroll, new LinearLayout.LayoutParams(
            ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.MatchParent));

        var lp = new WindowManagerLayoutParams(
            metrics.WidthPixels - Dp(16),
            (int)(metrics.HeightPixels * 0.55),
            OverlayWindowType(),
            WindowManagerFlags.NotFocusable,
            Format.Translucent)
        {
            Gravity = GravityFlags.Top | GravityFlags.CenterHorizontal,
            Y = Dp(48),
        };

        _wm?.AddView(root, lp);
        _panel = root;
        LoadLog();
        ScheduleAutoRefresh();
    }

    // Tail the current source while the panel is open: re-read every 2s (logcat every 4s —
    // it execs a process). The chain stops itself when the panel is closed or recreated.
    private static void ScheduleAutoRefresh()
    {
        var logText = _logText;
        if (logText == null)
        {
            return;
        }
        MainHandler.PostDelayed(() =>
        {
            if (_logText != logText)
            {
                return; // panel closed or rebuilt; a new chain owns it now
            }
            _tick++;
            if (_source != "logcat" || _tick % 2 == 0)
            {
                LoadLog(quiet: true);
            }
            ScheduleAutoRefresh();
        }, 2000);
    }

    private static void HidePanel()
    {
        if (_panel != null)
        {
            _wm?.RemoveView(_panel);
            _panel = null;
            _logText = null;
            _scroll = null;
            _loading = false;
        }
    }

    private static void LoadLog(bool quiet = false)
    {
        foreach (var (tab, id) in new[] { (_tabBepInEx, "bepinex"), (_tabEngine, "engine"), (_tabLogcat, "logcat") })
        {
            if (tab?.Background is GradientDrawable bg)
            {
                bg.SetColor(Color.ParseColor(id == _source ? ColorAccent : ColorTabIdle).ToArgb());
            }
        }

        var logText = _logText;
        if (logText == null || _loading)
        {
            return;
        }
        _loading = true;
        if (!quiet)
        {
            logText.Text = "Loading…";
        }

        var source = _source;
        Task.Run(() =>
        {
            var text = Viewer.ReadLog(source);
            MainHandler.Post(() =>
            {
                _loading = false;
                if (_logText != logText || source != _source)
                {
                    return; // panel closed or source switched meanwhile
                }
                if (quiet && text == logText.Text)
                {
                    return; // nothing new
                }
                // Stay pinned to the tail unless the user scrolled up to read something.
                var scroll = _scroll;
                var atBottom = !quiet || scroll == null
                    || scroll.ScrollY + scroll.Height >= logText.Height - 200;
                logText.Text = text;
                if (atBottom)
                {
                    MainHandler.Post(() => _scroll?.FullScroll(FocusSearchDirection.Down));
                }
            });
        });
    }

    private static void CopyToClipboard(Context app)
    {
        var clipboard = app.GetSystemService(Context.ClipboardService)!.JavaCast<ClipboardManager>();
        clipboard!.PrimaryClip = ClipData.NewPlainText("PolyMod log", _logText?.Text ?? string.Empty);
    }

    private class RoundedOutlineProvider : ViewOutlineProvider
    {
        private readonly float _radius;

        public RoundedOutlineProvider(float radius) => _radius = radius;

        public override void GetOutline(View? view, Outline? outline)
            => outline?.SetRoundRect(0, 0, view!.Width, view.Height, _radius);
    }
}
