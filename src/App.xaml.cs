using System.Windows;
using System.Windows.Threading;

using FileRing.Core;
using FileRing.Encoding;
using FileRing.Jobs;
using FileRing.Media;
using FileRing.Ring;
using FileRing.Shell;
using FileRing.Views;

namespace FileRing;

/// <summary>Puts the app's parts together and connects them.</summary>
public partial class App : Application
{
    /// <summary>The wait for the next right-click file: copies don't start at once.</summary>
    private static readonly TimeSpan GatherTime = TimeSpan.FromMilliseconds(250);

    private readonly string[] _arguments;
    private readonly List<string> _receivedPaths = [];
    private readonly DispatcherTimer _gathering = new() { Interval = GatherTime };

    private JobQueue _queue = null!;
    private MainWindow _window = null!;

    public App(string[] arguments)
    {
        _arguments = arguments;
        // The app lives in the tray without a single open window.
        ShutdownMode = ShutdownMode.OnExplicitShutdown;
        DispatcherUnhandledException += OnUnhandledException;
    }

    protected override void OnStartup(StartupEventArgs startup)
    {
        base.OnStartup(startup);

        var settings = AppSettings.Load();
        Texts.Language = settings.Language;
        _queue = new JobQueue(settings);
        _window = new MainWindow(settings, _queue);
        _ = new CardWindow(_queue, _window, () => WindowTools.IsInSight(_window));

        var ring = new RingController(settings, _queue);
        var keys = new KeyWatcher(settings);
        keys.RingRequested += ring.Open;
        keys.EscapePressed += ring.Close;

        var tray = new TrayIcon(
            _window.Open,
            () => new TrayMenu(_window.Open, _window.OpenSettings, Shutdown).Open()
        );
        Registration.Apply(settings);

        Exit += (_, _) =>
        {
            _queue.CancelAll();
            keys.Dispose();
            tray.Dispose();
        };

        _gathering.Tick += (_, _) => OpenReceivedFiles();
        ListenToCopies();
        _ = Task.Run(MenuServer.Listen);
        _ = Ffmpeg.WarmUp();
        Dispatcher.BeginInvoke(ring.WarmUp, DispatcherPriority.ApplicationIdle);

        if (_arguments is not [Registration.QuietArgument])
            Receive(_arguments);
    }

    /// <summary>
    /// Each message is handled apart from receiving: an error in one goes to the log and doesn't
    /// cut off the others.
    /// </summary>
    private async void ListenToCopies() =>
        await SingleInstance.Listen(arguments => Dispatcher.BeginInvoke(() => Receive(arguments)));

    /// <summary>
    /// An empty launch opens the window. An action from the right-click menu starts at once, files
    /// with no action pile up and wait in the window until a key is pressed.
    /// </summary>
    private void Receive(string[] arguments)
    {
        if (arguments.Length == 0)
        {
            _window.Open();
            return;
        }

        if (arguments is [Registration.RemoveArgument])
        {
            Shutdown();
            return;
        }

        if (Operation.FromArgument(arguments[0]) is { } operation)
        {
            _queue.AddAll(SourceFile.FromPaths(arguments[1..]), operation);
            return;
        }

        _receivedPaths.AddRange(arguments);
        _gathering.Stop();
        _gathering.Start();
    }

    private void OpenReceivedFiles()
    {
        _gathering.Stop();
        var files = SourceFile.FromPaths(_receivedPaths);
        _receivedPaths.Clear();

        _window.HoldFiles(files);
        _window.Open();
    }

    /// <summary>
    /// A failure in one place must not bring the app down: more files may be queued behind a
    /// running compression. The details stay in the log.
    /// </summary>
    private static void OnUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs failure)
    {
        Log.Write(failure.Exception.ToString());
        failure.Handled = true;
    }
}
