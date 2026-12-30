using System.Windows;
using System.Windows.Interop;

namespace FileRing.Shell;

/// <summary>What WPF windows can't do by themselves.</summary>
public static class WindowTools
{
    private const int ExtendedStyleIndex = -20;
    private const int ClickThroughStyle = 0x00000020;
    private const int ToolWindowStyle = 0x00000080;
    private const int NoActivateStyle = 0x08000000;

    private const uint WithoutActivation = 0x0010;

    private const int CornerAttribute = 33;
    private const int RoundCorners = 2;

    private static readonly IntPtr AboveAll = new(-1);

    /// <summary>
    /// A topmost window that takes no focus and is hidden from Alt+Tab. With
    /// <paramref name="isClickThrough"/> the mouse passes through as if it weren't there.
    /// </summary>
    public static void MakeOverlay(Window window, bool isClickThrough)
    {
        var style = ToolWindowStyle | NoActivateStyle;

        AddStyle(window, isClickThrough ? style | ClickThroughStyle : style);
    }

    /// <summary>
    /// Places the window in screen pixels. Twice: on moving to a screen with another scale, Windows
    /// resizes the window its own way while showing it.
    /// </summary>
    public static void ShowAt(Window window, ScreenArea area)
    {
        Place(window, area);
        window.Show();
        Place(window, area);
    }

    /// <summary>
    /// The user can see the window: it is open and not under others. We judge by the middle, an edge
    /// peeking out from another window doesn't count.
    /// </summary>
    public static bool IsInSight(Window window)
    {
        if (!window.IsVisible || window.WindowState == WindowState.Minimized)
            return false;

        var handle = HandleOf(window);
        NativeMethods.GetWindowRect(handle, out var rect);
        var middle = new ScreenPoint
        {
            X = (rect.Left + rect.Right) / 2,
            Y = (rect.Top + rect.Bottom) / 2
        };

        return NativeMethods.WindowFromPoint(middle) == handle;
    }

    public static void RoundWindowCorners(Window window)
    {
        var value = RoundCorners;
        NativeMethods.DwmSetWindowAttribute(HandleOf(window), CornerAttribute, ref value, sizeof(int));
    }

    private static void Place(Window window, ScreenArea area) => NativeMethods.SetWindowPos(
        HandleOf(window),
        AboveAll,
        area.Left,
        area.Top,
        area.Width,
        area.Height,
        WithoutActivation
    );

    private static void AddStyle(Window window, int style)
    {
        var handle = HandleOf(window);
        var current = NativeMethods.GetWindowLongPtr(handle, ExtendedStyleIndex);

        NativeMethods.SetWindowLongPtr(handle, ExtendedStyleIndex, current | style);
    }

    /// <summary>Creates the Windows window early if it hasn't been shown yet.</summary>
    private static IntPtr HandleOf(Window window) => new WindowInteropHelper(window).EnsureHandle();
}
