using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Windows.Interop;
using System.Windows.Threading;

using FileRing.Core;

namespace FileRing.Shell;

/// <summary>
/// Notices the ring key whatever program is in front. Works via Raw Input: no hooks and no injection
/// into other programs. It watches only its own key and Esc, and remembers nothing.
/// </summary>
public sealed class KeyWatcher : IDisposable
{
    private const int RawInputMessage = 0x00FF;
    private const uint ReadInput = 0x10000003;
    private const uint KeyboardType = 1;
    private const int KeyReleasedFlag = 1;

    private const ushort GenericDesktop = 1;
    private const ushort Keyboard = 6;
    private const uint EvenInBackground = 0x00000100;

    private const int EscapeKey = 0x1B;

    /// <summary>Movement in pixels after which it is clearly a drag, not a click.</summary>
    private const int DragDistance = 10;

    /// <summary>Even the quickest wheel click is held longer than this.</summary>
    private static readonly TimeSpan WheelCheckTime = TimeSpan.FromMilliseconds(30);

    private static readonly IntPtr MessageOnlyParent = new(-3);

    private readonly AppSettings _settings;
    private readonly HwndSource _window;

    /// <summary>
    /// The wheel is polled on a timer. Raw Input sends mouse messages on every movement too, up to
    /// thousands per second, all for one button.
    /// </summary>
    private readonly DispatcherTimer _wheelCheck = new(DispatcherPriority.Input) { Interval = WheelCheckTime };

    /// <summary>Where the left button was pressed. Tracked only while the wheel is chosen.</summary>
    private IntPtr _source;

    private bool _isKeyHeld;
    private bool _isReported;
    private ScreenPoint? _firstSeenAt;

    public KeyWatcher(AppSettings settings)
    {
        _settings = settings;
        _window = new HwndSource(new HwndSourceParameters("FileRing keys")
        {
            ParentWindow = MessageOnlyParent,
            WindowStyle = 0
        });
        _window.AddHook(OnMessage);
        _wheelCheck.Tick += (_, _) => CheckWheel();

        Subscribe();
        settings.KeyChanged += WatchWheel;
        WatchWheel();
    }

    /// <summary>
    /// The ring key was pressed during a mouse drag. The wheel also passes the window the drag comes
    /// from, other keys don't need it and pass zero.
    /// </summary>
    public event Action<IntPtr>? RingRequested;

    public event Action? EscapePressed;

    public void Dispose()
    {
        _wheelCheck.Stop();
        _window.Dispose();
    }

    /// <summary>If you don't use the wheel, the timer stays stopped.</summary>
    private void WatchWheel()
    {
        _wheelCheck.IsEnabled = _settings.Key == RingKey.Wheel;
        _source = IntPtr.Zero;
    }

    /// <summary>We note the window at the start: mid-drag the mouse is already over another.</summary>
    private void CheckWheel()
    {
        if (!Mouse.IsDragButtonDown)
            _source = IntPtr.Zero;
        else if (_source == IntPtr.Zero)
            _source = Mouse.Window;

        OnRingKey(Mouse.IsWheelDown);
    }

    private void Subscribe()
    {
        NativeMethods.RawInputDevice[] devices =
        [
            new()
            {
                UsagePage = GenericDesktop,
                Usage = Keyboard,
                Flags = EvenInBackground,
                Target = _window.Handle
            }
        ];

        var size = (uint)Marshal.SizeOf<NativeMethods.RawInputDevice>();
        if (!NativeMethods.RegisterRawInputDevices(devices, (uint)devices.Length, size))
            throw new Win32Exception();
    }

    private IntPtr OnMessage(
        IntPtr window,
        int message,
        IntPtr wParam,
        IntPtr lParam,
        ref bool handled)
    {
        if (message != RawInputMessage || ReadKey(lParam) is not { } input)
            return IntPtr.Zero;

        var isDown = (input.Flags & KeyReleasedFlag) == 0;

        if (input.VirtualKey == EscapeKey && isDown)
            EscapePressed?.Invoke();

        if (input.VirtualKey == VirtualKeyOf(_settings.Key))
            OnRingKey(isDown);

        return IntPtr.Zero;
    }

    private static NativeMethods.RawKeyboardInput? ReadKey(IntPtr handle)
    {
        var size = (uint)Marshal.SizeOf<NativeMethods.RawKeyboardInput>();
        var headerSize = (uint)(2 * sizeof(uint) + 2 * IntPtr.Size);
        var length = NativeMethods.GetRawInputData(
            handle,
            ReadInput,
            out var input,
            ref size,
            headerSize
        );

        return length > 0 && input.Type == KeyboardType ? input : null;
    }

    /// <summary>
    /// Key pressed during a drag: report at once. Held beforehand: Windows repeats the press, and we
    /// wait for the mouse to move, otherwise the ring would get in the way of ordinary Shift-clicks.
    /// </summary>
    private void OnRingKey(bool isDown)
    {
        var isRepeat = _isKeyHeld && isDown;
        _isKeyHeld = isDown;

        if (!isDown || !Mouse.IsDragButtonDown)
        {
            _firstSeenAt = null;
            _isReported = false;
            return;
        }

        if (_isReported)
            return;

        var position = Mouse.Position;
        _firstSeenAt ??= position;
        if (isRepeat && Distance(_firstSeenAt.Value, position) < DragDistance)
            return;

        _isReported = true;
        RingRequested?.Invoke(_source);
    }

    private static int Distance(ScreenPoint first, ScreenPoint second) =>
        Math.Abs(first.X - second.X) + Math.Abs(first.Y - second.Y);

    /// <summary><c>null</c> for the wheel: the keyboard has none.</summary>
    private static int? VirtualKeyOf(RingKey key) => key switch
    {
        RingKey.Shift => 0x10,
        RingKey.Ctrl => 0x11,
        RingKey.Alt => 0x12,
        _ => null
    };
}
