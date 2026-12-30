using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

using FileRing.Core;
using FileRing.Jobs;
using FileRing.Views;

namespace FileRing.Tests.Views;

/// <summary>
/// Draws windows into files without showing anything on screen: the check does not disturb the
/// person at the computer. The pictures stay in <c>data\pictures</c>, so you can look at them.
/// </summary>
public static class OffscreenApp
{
    private const string ThemeUri = "pack://application:,,,/FileRing;component/Views/Theme/Controls.xaml";

    private static readonly string Folder = Path.Combine(DataFolder.Root, "pictures");

    /// <summary>One for all tests: WPF does not allow a second application in one program.</summary>
    private static readonly Lazy<Task<Dispatcher>> Windows = new(StartThread);

    /// <summary>WPF windows need their own thread, and tests run on ordinary ones.</summary>
    public static async Task Run(Action check)
    {
        var dispatcher = await Windows.Value;

        await dispatcher.InvokeAsync(check);
    }

    public static void Save(FrameworkElement element, string name)
    {
        var size = new Size(element.Width, element.Height);
        element.Measure(size);
        element.Arrange(new Rect(size));
        // Bindings and lists fill on the thread queue: without this the picture would come out empty.
        element.Dispatcher.Invoke(() => { }, DispatcherPriority.ApplicationIdle);
        element.UpdateLayout();

        var picture = new RenderTargetBitmap(
            (int)size.Width,
            (int)size.Height,
            dpiX: 96,
            dpiY: 96,
            PixelFormats.Pbgra32
        );
        picture.Render(element);

        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(picture));
        Directory.CreateDirectory(Folder);
        using var file = File.Create(Path.Combine(Folder, $"{name}.png"));
        encoder.Save(file);
    }

    /// <summary>A real, shown window, so animations work too, but it sits past the screen edge.</summary>
    public static MainWindow ShowFarAway(JobQueue queue)
    {
        var window = new MainWindow(new AppSettings(), queue)
        {
            WindowStartupLocation = WindowStartupLocation.Manual,
            Left = -9000,
            Top = -9000,
            ShowActivated = false,
            ShowInTaskbar = false
        };
        window.Show();

        return window;
    }

    private static Task<Dispatcher> StartThread()
    {
        var started = new TaskCompletionSource<Dispatcher>();
        var thread = new Thread(() =>
        {
            LoadTheme();
            started.SetResult(Dispatcher.CurrentDispatcher);
            Dispatcher.Run();
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.IsBackground = true;
        thread.Start();

        return started.Task;
    }

    /// <summary>Not <see cref="App"/>: it would bring up the tray icon and the hotkeys too.</summary>
    private static void LoadTheme()
    {
        var application = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        var theme = new ResourceDictionary { Source = new Uri(ThemeUri) };

        application.Resources.MergedDictionaries.Add(theme);
    }
}
