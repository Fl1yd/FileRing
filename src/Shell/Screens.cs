using System.Runtime.InteropServices;

namespace FileRing.Shell;

/// <summary>A point in real screen pixels. WPF windows use their own scale-dependent units.</summary>
[StructLayout(LayoutKind.Sequential)]
public struct ScreenPoint
{
    public int X;
    public int Y;
}

/// <summary>A rectangle in screen pixels.</summary>
public readonly record struct ScreenArea(
    int Left,
    int Top,
    int Right,
    int Bottom)
{
    public int Width => Right - Left;

    public int Height => Bottom - Top;

    public static ScreenArea Around(ScreenPoint center, int radius) => new(
        center.X - radius,
        center.Y - radius,
        center.X + radius,
        center.Y + radius
    );

    public ScreenArea Shrink(int margin) =>
        new(Left + margin, Top + margin, Right - margin, Bottom - margin);

    public ScreenPoint Nearest(ScreenPoint point) => new()
    {
        X = Fit(point.X, Left, Right),
        Y = Fit(point.Y, Top, Bottom)
    };

    /// <summary>On a screen smaller than the ring the edges swap: then use the middle.</summary>
    private static int Fit(int value, int min, int max) =>
        min <= max ? Math.Clamp(value, min, max) : (min + max) / 2;
}

/// <summary>A screen: where you can draw on it (taskbar excluded) and its scale factor.</summary>
public sealed record ScreenInfo(ScreenArea WorkArea, double Scale);

/// <summary>What is where on the screens.</summary>
public static class Screens
{
    private const uint NearestMonitor = 2;
    private const int NormalDpi = 96;

    private const int VirtualLeft = 76;
    private const int VirtualTop = 77;
    private const int VirtualWidth = 78;
    private const int VirtualHeight = 79;

    private const int StyleIndex = -16;
    private const long CaptionStyle = 0x00C00000;

    /// <summary>The desktop also fills the screen, but that's where files are dragged from.</summary>
    private static readonly string[] DesktopClasses = ["Progman", "WorkerW"];

    /// <summary>All screens together.</summary>
    public static ScreenArea All
    {
        get
        {
            var left = NativeMethods.GetSystemMetrics(VirtualLeft);
            var top = NativeMethods.GetSystemMetrics(VirtualTop);
            var width = NativeMethods.GetSystemMetrics(VirtualWidth);
            var height = NativeMethods.GetSystemMetrics(VirtualHeight);

            return new ScreenArea(left, top, left + width, top + height);
        }
    }

    public static ScreenInfo At(ScreenPoint point)
    {
        var monitor = NativeMethods.MonitorFromPoint(point, NearestMonitor);
        NativeMethods.GetDpiForMonitor(monitor, 0, out var dpi, out _);

        return new ScreenInfo(AreaOf(InfoOf(monitor).WorkArea), (double)dpi / NormalDpi);
    }

    /// <summary>
    /// A full-screen program is in front. A maximized normal window doesn't count: it has a title
    /// bar, and a full-screen one has none.
    /// </summary>
    public static bool IsFullscreenAppInFront()
    {
        var window = NativeMethods.GetForegroundWindow();
        if (!NativeMethods.GetWindowRect(window, out var rect))
            return false;

        var style = NativeMethods.GetWindowLongPtr(window, StyleIndex).ToInt64();
        var hasCaption = (style & CaptionStyle) == CaptionStyle;
        if (hasCaption || DesktopClasses.Contains(ClassOf(window)))
            return false;

        var monitor = InfoOf(NativeMethods.MonitorFromWindow(window, NearestMonitor)).Monitor;

        return rect.Left <= monitor.Left
            && rect.Top <= monitor.Top
            && rect.Right >= monitor.Right
            && rect.Bottom >= monitor.Bottom;
    }

    private static string ClassOf(IntPtr window)
    {
        var name = new char[64];
        var length = NativeMethods.GetClassName(window, name, name.Length);

        return new string(name, 0, length);
    }

    private static NativeMethods.MonitorInfo InfoOf(IntPtr monitor)
    {
        var info = new NativeMethods.MonitorInfo
        {
            Size = Marshal.SizeOf<NativeMethods.MonitorInfo>()
        };
        NativeMethods.GetMonitorInfo(monitor, ref info);

        return info;
    }

    private static ScreenArea AreaOf(NativeMethods.NativeRect rect) =>
        new(rect.Left, rect.Top, rect.Right, rect.Bottom);
}
