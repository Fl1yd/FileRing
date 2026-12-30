using System.Windows;
using System.Windows.Media;
using System.Windows.Threading;

using FileRing.Core;
using FileRing.Jobs;
using FileRing.Media;
using FileRing.Shell;

namespace FileRing.Ring;

/// <summary>
/// Shows the ring and turns the choice into a job.
///
/// There are two windows. The "shield" over all screens is almost invisible and catches the file and
/// the mouse, the ring window above it only draws. Without the shield, a file dropped past the ring
/// would go to the folder under the mouse, and with Shift held Explorer would move it there.
/// </summary>
public sealed class RingController
{
    private enum Mode
    {
        Closed,

        /// <summary>Key pressed, the shield waits for Windows to say a file is dragged.</summary>
        Waiting,

        Drag,

        /// <summary>
        /// The wheel broke off the drag, but the left button is still held. From here Windows says
        /// nothing about the file, so we follow the mouse ourselves.
        /// </summary>
        Held
    }

    /// <summary>How long to wait for a file. Not longer: the shield blocks the screen.</summary>
    private static readonly TimeSpan WaitingTime = TimeSpan.FromMilliseconds(300);

    /// <summary>With the wheel the file rarely arrives, and the ring must not open late.</summary>
    private static readonly TimeSpan WheelWaitingTime = TimeSpan.FromMilliseconds(80);

    private static readonly TimeSpan WatchTime = TimeSpan.FromMilliseconds(50);

    /// <summary>Every screen frame: the choice must follow the mouse smoothly.</summary>
    private static readonly TimeSpan HeldWatchTime = TimeSpan.FromMilliseconds(15);

    /// <summary>
    /// The button was released, but Windows has sent neither a file nor a cancel yet. Usually it does,
    /// but if the program the drag came from has closed, the ring would stay on screen.
    /// </summary>
    private static readonly TimeSpan ReleaseTime = TimeSpan.FromMilliseconds(300);

    private readonly AppSettings _settings;
    private readonly JobQueue _queue;
    private readonly RingView _view = new();
    private readonly Window _shield = CreateWindow();
    private readonly DispatcherTimer _watch = new(DispatcherPriority.Input);

    /// <summary>
    /// ⚠️ New every time. A hidden window keeps its last frame, flashes it first when shown, and only
    /// then opens smoothly.
    /// </summary>
    private Window? _ring;

    private Mode _mode = Mode.Closed;
    private IReadOnlyList<SourceFile> _files = [];
    private ScreenPoint _center;
    private double _scale = 1;

    /// <summary>The window the drag comes from. Known only with the wheel.</summary>
    private IntPtr _source;

    private DateTime _openedAt;
    private DateTime? _releasedAt;

    public RingController(AppSettings settings, JobQueue queue)
    {
        _settings = settings;
        _queue = queue;
        _watch.Tick += (_, _) => Watch();

        SetUpShield();
    }

    /// <summary>
    /// A key was pressed while a mouse button is held. What is dragged can't be told from here: we
    /// show the shield, and if it's a file, Windows reports it at once in <see cref="OnDragEnter"/>.
    /// The wheel also gives <paramref name="source"/>, the drag's window: it usually breaks the drag.
    /// </summary>
    public void Open(IntPtr source)
    {
        if (_mode != Mode.Closed)
            return;

        if (_settings.SkipFullscreen && Screens.IsFullscreenAppInFront())
            return;

        _mode = Mode.Waiting;
        _source = source;
        ShowShield();
        Mouse.Nudge();
    }

    /// <summary>
    /// Opens and closes the ring off screen. The first opening is several times slower than the rest:
    /// fonts and paints get loaded.
    /// </summary>
    public void WarmUp()
    {
        if (_mode != Mode.Closed)
            return;

        var radius = (int)RingView.Radius;
        var screens = Screens.All;
        var outside = new ScreenPoint { X = screens.Left - radius * 2, Y = screens.Top - radius * 2 };

        _view.Open([], _settings.Limits);
        OpenRing(ScreenArea.Around(outside, radius));
        CloseRing();
    }

    public void Close()
    {
        if (_mode == Mode.Closed)
            return;

        _mode = Mode.Closed;
        _files = [];
        _watch.Stop();
        CloseRing();
        _shield.Hide();
    }

    private static Window CreateWindow() => new()
    {
        Title = Texts.AppName,
        WindowStyle = WindowStyle.None,
        ResizeMode = ResizeMode.NoResize,
        AllowsTransparency = true,
        ShowActivated = false,
        ShowInTaskbar = false,
        Topmost = true
    };

    /// <summary>
    /// The shield is filled at 1 of 255: invisible to the eye, but Windows treats the window as real.
    /// At zero the mouse and files would pass through. ⚠️ WPF resets transparency set behind its back
    /// when showing the window, and the screen turns black.
    /// </summary>
    private void SetUpShield()
    {
        _shield.Background = new SolidColorBrush(Color.FromArgb(1, 0, 0, 0));
        _shield.AllowDrop = true;
        WindowTools.MakeOverlay(_shield, isClickThrough: false);

        _shield.DragEnter += (_, drag) => OnDragEnter(drag);
        _shield.DragOver += (_, drag) => OnDragOver(drag);
        _shield.DragLeave += (_, _) => OnDragLeave();
        _shield.Drop += (_, drag) => OnDrop(drag);
    }

    private void OpenRing(ScreenArea area)
    {
        _ring = CreateWindow();
        _ring.Background = null;
        _ring.Content = _view;
        WindowTools.MakeOverlay(_ring, isClickThrough: true);
        WindowTools.ShowAt(_ring, area);
    }

    /// <summary>The ring is taken out of the window first: it also draws the next one.</summary>
    private void CloseRing()
    {
        if (_ring is null)
            return;

        _ring.Content = null;
        _ring.Close();
        _ring = null;
    }

    private void OnDragEnter(DragEventArgs drag)
    {
        FileDrag.Refuse(drag);
        if (_mode != Mode.Waiting)
            return;

        if (FileDrag.PathsIn(drag) is not { } paths)
        {
            Close();
            return;
        }

        _mode = Mode.Drag;
        ShowRing(SourceFile.FromPaths(paths));
    }

    /// <summary>A wheel cancel leaves the left button held. Esc closes the ring itself.</summary>
    private void OnDragLeave()
    {
        if (_source != IntPtr.Zero && Mouse.IsDragButtonDown)
            Hold();
        else
            Close();
    }

    private void Hold()
    {
        _mode = Mode.Held;
        _watch.Interval = HeldWatchTime;
    }

    /// <summary>
    /// The file never arrived: we ask Explorer what was dragged. While it answers, both Esc and the
    /// file itself can get here, so the timer is stopped meanwhile and the mode is checked again.
    /// </summary>
    private void OpenForSelection()
    {
        _watch.Stop();
        var paths = SelectedPaths();
        if (_mode == Mode.Closed)
            return;

        _watch.Start();
        if (_mode != Mode.Waiting)
            return;

        if (paths.Count == 0 || !Mouse.IsDragButtonDown)
        {
            Close();
            return;
        }

        Hold();
        ShowRing(SourceFile.FromPaths(paths));
    }

    /// <summary>A busy Explorer may return an error. It would leave the shield on screen.</summary>
    private List<string> SelectedPaths()
    {
        try
        {
            return ExplorerSelection.PathsIn(_source);
        }
        catch (Exception error)
        {
            Log.Write($"Explorer didn't say what is being dragged\n{error}");

            return [];
        }
    }

    private void OnDragOver(DragEventArgs drag)
    {
        AimAtMouse();
        FileDrag.Answer(drag, canDrop: _view.ChosenOperation is not null);
    }

    private void OnDrop(DragEventArgs drag)
    {
        FileDrag.Refuse(drag);
        AimAtMouse();
        StartChosen();
    }

    private void StartChosen()
    {
        if (_mode == Mode.Closed)
            return;

        var operation = _view.ChosenOperation;
        var files = _files;
        Close();

        if (operation is not null)
            _queue.AddAll(files, operation);
    }

    private void AimAtMouse()
    {
        if (_mode is not (Mode.Drag or Mode.Held))
            return;

        var mouse = Mouse.Position;
        _view.Aim(new Vector(mouse.X - _center.X, mouse.Y - _center.Y) / _scale);
    }

    private void ShowShield()
    {
        _openedAt = DateTime.Now;
        _releasedAt = null;
        WindowTools.ShowAt(_shield, Screens.All);
        _watch.Interval = WatchTime;
        _watch.Start();
    }

    /// <summary>The ring centers on the mouse, moved off screen edges so it fits.</summary>
    private void ShowRing(IReadOnlyList<SourceFile> files)
    {
        _files = files;

        var mouse = Mouse.Position;
        var screen = Screens.At(mouse);
        var radius = (int)(RingView.Radius * screen.Scale);
        _scale = screen.Scale;
        _center = screen.WorkArea.Shrink(radius).Nearest(mouse);

        _view.Open(files, _settings.Limits);
        OpenRing(ScreenArea.Around(_center, radius));

        FileReader.Read(files, () =>
        {
            if (_files == files)
                _view.Refresh();
        });
    }

    private void Watch()
    {
        switch (_mode)
        {
            case Mode.Waiting when _source != IntPtr.Zero:
                if (DateTime.Now - _openedAt > WheelWaitingTime)
                    OpenForSelection();
                break;

            case Mode.Waiting:
                if (DateTime.Now - _openedAt > WaitingTime)
                    Close();
                break;

            case Mode.Held:
                AimAtMouse();
                if (!Mouse.IsDragButtonDown)
                    StartChosen();
                break;

            case Mode.Drag:
                CloseIfAbandoned();
                break;
        }
    }

    private void CloseIfAbandoned()
    {
        var now = DateTime.Now;
        _releasedAt = Mouse.IsDragButtonDown ? null : _releasedAt ?? now;
        if (now - _releasedAt > ReleaseTime)
            Close();
    }
}
