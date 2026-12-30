using System.Runtime.InteropServices;

namespace FileRing.Shell;

/// <summary>
/// The mouse straight from Windows. While a file is dragged, mouse events go to the program it came
/// from, and WPF knows nothing about them.
/// </summary>
public static class Mouse
{
    private const int LeftButton = 1;
    private const int RightButton = 2;
    private const int WheelButton = 4;
    private const int SwappedButtons = 23;
    private const uint RelativeMove = 1;

    public static ScreenPoint Position
    {
        get
        {
            NativeMethods.GetCursorPos(out var point);

            return point;
        }
    }

    /// <summary>The drag button is held: with left-handed settings it's the right one.</summary>
    public static bool IsDragButtonDown
    {
        get
        {
            var isSwapped = NativeMethods.GetSystemMetrics(SwappedButtons) != 0;
            var button = isSwapped ? RightButton : LeftButton;

            return NativeMethods.GetAsyncKeyState(button) < 0;
        }
    }

    /// <summary>The smallest window under the mouse: not the whole folder but its file list.</summary>
    public static IntPtr Window => NativeMethods.WindowFromPoint(Position);

    public static bool IsWheelDown => NativeMethods.GetAsyncKeyState(WheelButton) < 0;

    /// <summary>
    /// Moves the mouse one pixel and back. Windows checks which window a file is dragged over only
    /// when the mouse moves: without the nudge the ring would wait for you to move it.
    /// </summary>
    public static void Nudge()
    {
        NativeMethods.MouseInput[] moves =
        [
            new() { OffsetX = 1, Flags = RelativeMove },
            new() { OffsetX = -1, Flags = RelativeMove }
        ];

        var size = Marshal.SizeOf<NativeMethods.MouseInput>();
        NativeMethods.SendInput((uint)moves.Length, moves, size);
    }
}
