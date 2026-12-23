using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using Sonora.Appearance.Features;

namespace Sonora.Views;

/// <summary>
/// Scrolling with the middle button, as in a browser. A click leaves a mark and the page under it then scrolls towards the
/// pointer, faster the further it is, until the next click, key or wheel notch. Holding the button instead scrolls until
/// it is released. Works in every window, on whatever scrolls under the pointer.
/// </summary>
public static class AutoScroll
{
    static ScrollViewer? _viewer; // what is scrolling now
    static UIElement _frame = null!; // the window around it, where distances are measured: a page header folding away moves the list itself
    static Mark? _mark;
    static Point _origin;
    static double _offset;
    static long _last;
    static bool _hasMoved; // the pointer left the resting zone while the button was still down: releasing it ends the scroll
    static MouseButton? _endedBy; // the click that ended a scroll does nothing else, its release included

    public static void Install()
    {
        EventManager.RegisterClassHandler(typeof(Window), UIElement.PreviewMouseDownEvent, new MouseButtonEventHandler(OnMouseDown));
        EventManager.RegisterClassHandler(typeof(Window), UIElement.PreviewMouseUpEvent, new MouseButtonEventHandler(OnMouseUp));
        EventManager.RegisterClassHandler(typeof(Window), UIElement.PreviewMouseWheelEvent, new MouseWheelEventHandler((_, _) => Stop()));
        EventManager.RegisterClassHandler(typeof(Window), UIElement.PreviewKeyDownEvent, new KeyEventHandler((_, e) =>
        {
            if (_viewer == null) return;
            Stop();
            if (e.Key == Key.Escape) e.Handled = true; // it only meant "stop scrolling"
        }));
    }

    /// <summary>True while the user scrolls this list with the middle button: nothing else should move it.</summary>
    public static bool IsScrolling(ScrollViewer viewer) => _viewer == viewer;

    static void OnMouseDown(object sender, MouseButtonEventArgs e)
    {
        _endedBy = null;
        if (_viewer != null)
        {
            Stop();
            _endedBy = e.ChangedButton;
            e.Handled = true;
        }
        else if (e.ChangedButton == MouseButton.Middle && Mouse.Captured == null && ScrollableAt(e.OriginalSource) is { } viewer)
            Start(viewer); // not marked as handled: a click still does what any click does, like giving up on a new shortcut
    }

    static void OnMouseUp(object sender, MouseButtonEventArgs e)
    {
        if (e.ChangedButton == _endedBy)
        {
            _endedBy = null;
            e.Handled = true;
        }
        else if (e.ChangedButton == MouseButton.Middle && _hasMoved) Stop();
    }

    /// <summary>The closest thing around the pointer that has somewhere to scroll to.</summary>
    static ScrollViewer? ScrollableAt(object source)
    {
        for (var d = source as DependencyObject; d != null; d = d is Visual ? VisualTreeHelper.GetParent(d) : LogicalTreeHelper.GetParent(d))
            if (d is ScrollViewer { ScrollableHeight: > 0 } viewer) return viewer;
        return null;
    }

    static void Start(ScrollViewer viewer)
    {
        if (!Mouse.Capture(viewer)) return;
        Motion.StopScroll(viewer); // a wheel notch still gliding
        _viewer = viewer;
        _frame = Window.GetWindow(viewer)?.Content as UIElement ?? viewer;
        _origin = Mouse.GetPosition(_frame);
        _offset = viewer.VerticalOffset;
        _last = Stopwatch.GetTimestamp();
        _hasMoved = false;
        viewer.LostMouseCapture += OnLostCapture; // another window came forward, or the page was replaced
        if (AdornerLayer.GetAdornerLayer(_frame) is { } layer) layer.Add(_mark = new Mark(_frame, _origin));
        Mouse.OverrideCursor = Cursors.ScrollNS;
        CompositionTarget.Rendering += OnFrame;
    }

    static void OnLostCapture(object sender, MouseEventArgs e) => Stop();

    static void Stop()
    {
        if (_viewer is not { } viewer) return;
        _viewer = null;
        CompositionTarget.Rendering -= OnFrame;
        viewer.LostMouseCapture -= OnLostCapture;
        viewer.ReleaseMouseCapture();
        if (_mark != null) (VisualTreeHelper.GetParent(_mark) as AdornerLayer)?.Remove(_mark);
        _mark = null;
        Mouse.OverrideCursor = null;
    }

    static void OnFrame(object? sender, EventArgs e)
    {
        var viewer = _viewer!;
        var now = Stopwatch.GetTimestamp();
        var elapsed = Math.Min(0.05, (now - _last) / (double)Stopwatch.Frequency);
        _last = now;

        var speed = AutoScrollSpeed.PixelsPerSecond(Mouse.GetPosition(_frame).Y - _origin.Y);
        Mouse.OverrideCursor = speed switch { 0 => Cursors.ScrollNS, < 0 => Cursors.ScrollN, _ => Cursors.ScrollS };
        if (speed == 0) return;
        if (Mouse.MiddleButton == MouseButtonState.Pressed) _hasMoved = true;

        // Counted here rather than read back from the viewer, which may round the offset and never move at the slowest speeds.
        if (Math.Abs(_offset - viewer.VerticalOffset) > 100) _offset = viewer.VerticalOffset; // the list changed under the scroll
        _offset = Math.Clamp(_offset + speed * elapsed, 0, viewer.ScrollableHeight);
        viewer.ScrollToVerticalOffset(_offset);
    }

    /// <summary>The round mark left where the button was clicked, in the theme's colours.</summary>
    sealed class Mark : Adorner
    {
        readonly Point _at;

        public Mark(UIElement frame, Point at) : base(frame)
        {
            _at = at;
            IsHitTestVisible = false;
        }

        protected override void OnRender(DrawingContext dc)
        {
            Brush Res(string key, Brush fallback) => (AdornedElement as FrameworkElement)?.TryFindResource(key) as Brush ?? fallback;
            var ink = Res("Brush.TextPrimary", Brushes.White);
            dc.DrawEllipse(Res("Brush.SurfaceAlt", Brushes.Black), new Pen(ink, 1), _at, 14, 14);
            dc.DrawEllipse(ink, null, _at, 2, 2);
            dc.DrawGeometry(ink, null, Arrow(-1));
            dc.DrawGeometry(ink, null, Arrow(1));
        }

        /// <summary>A small triangle pointing up (-1) or down (1).</summary>
        Geometry Arrow(int way)
        {
            var arrow = new StreamGeometry();
            using (var c = arrow.Open())
            {
                c.BeginFigure(_at + new Vector(0, 10 * way), isFilled: true, isClosed: true);
                c.LineTo(_at + new Vector(-4, 6 * way), false, false);
                c.LineTo(_at + new Vector(4, 6 * way), false, false);
            }
            return arrow;
        }
    }
}
