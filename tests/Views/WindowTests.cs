using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;

using FileRing.Core;
using FileRing.Jobs;
using FileRing.Media;
using FileRing.Ring;
using FileRing.Views;

namespace FileRing.Tests.Views;

public class WindowTests(Samples samples)
{
    /// <summary>
    /// A typo in markup does not break the build and crashes the app only when the window opens. It is
    /// all in one test because WPF allows one application per process.
    /// </summary>
    [Fact]
    public Task Every_window_can_be_drawn() => OffscreenApp.Run(() =>
    {
        var settings = new AppSettings();
        var queue = new JobQueue(settings);
        var window = new MainWindow(settings, queue);
        var cards = new CardWindow(queue, window, () => false);
        var menu = new TrayMenu(() => { }, () => { }, () => { });

        DrawContent(menu, menu.Height, "menu");
        DrawContent(window, window.Height, "window-empty");
        window.AimAt(new Point(220, 60));
        DrawContent(window, window.Height, "window-preview");
        FillWith(queue.Jobs);
        DrawContent(window, window.Height, "window");
        DrawDrag(window, "window-let-go", new Point(220, -100));
        window.DropFiles();
        DrawContent(window, window.Height, "window-waiting");
        DrawDrag(window, "window-drag", new Point(220, 60));
        DrawBigFile();
        DrawDrag(window, "window-limits", new Point(20, 230));
        DrawDrag(window, "window-formats", new Point(240, 190));
        ((ItemsControl)cards.Content).ItemsSource = queue.Jobs;
        DrawContent(cards, height: 800, "cards");
        DrawSettings(settings);
        DrawToolTip("tooltip", Texts.Copy);
        DrawToolTip("tooltip-long", "a song with a very long name that does not fit on a single line.mp3");
        DrawRing("ring-start", []);
        DrawRing("ring-action", [new Vector(0, -135)]);
        DrawRing("ring-edge", [new Vector(0, -135), new Vector(-132, -169)]);
        DrawRing("ring-limits", [new Vector(130, -40), new Vector(205, -65)]);
        DrawRing("ring-option", [new Vector(0, -135), new Vector(0, -215), new Vector(-50, -285)]);
        DrawDocuments("sound", samples.Sound);
        DrawDocuments("pdf", "report.pdf");
        DrawDocuments("office", "letter.docx");
        DrawDocuments("book", "book.fb2");
        DrawDocuments("pdfs", "report.pdf", "invoice.pdf");
        DrawDocuments("mixed", samples.Photo, "report.pdf");
        DrawDocuments("impossible", samples.Sound, "letter.docx");
        DrawSelection();

        // Labels on the side: the segments bend the most there.
        DrawRing("ring-side", [TestFiles.Document("report.pdf")], [new Vector(117, 67), new Vector(186, 107)]);
        DrawRing("ring-levels", [TestFiles.Document("a.mp3"), TestFiles.Document("b.pdf")], []);
    });

    /// <summary>Selected rows, and under them keys for just those rows.</summary>
    private void DrawSelection()
    {
        var settings = new AppSettings();
        var queue = new JobQueue(settings);
        var window = new MainWindow(settings, queue);
        FillWith(queue.Jobs);
        FillWith(queue.Jobs);
        DrawContent(window, window.Height, "window-list");

        var list = (ListBox)window.FindName("JobList");
        list.SelectedItems.Add(queue.Jobs[1]);
        list.SelectedItems.Add(queue.Jobs[5]);
        DrawContent(window, window.Height, "window-selected");
        window.AimAt(new Point(220, 60));
        DrawContent(window, window.Height, "window-selected-key");
    }

    /// <summary>Documents may have just one action, or none at all.</summary>
    private static void DrawDocuments(string name, params string[] paths)
    {
        var files = paths.Select(TestFiles.Document).ToList();
        var settings = new AppSettings();
        var window = new MainWindow(settings, new JobQueue(settings));
        window.ShowFiles(files);
        // The first time is for the sizes: without them the keys do not know what is under the mouse.
        DrawContent(window, window.Height, $"window-{name}");
        window.AimAt(new Point(220, 60));
        DrawContent(window, window.Height, $"window-{name}");

        DrawRing($"ring-{name}", files, [new Vector(0, -135)]);
    }

    private void FillWith(ICollection<Job> jobs)
    {
        var compress = new Operation(OperationType.Compress);
        var thumbnail = new BitmapImage(new Uri(samples.Photo));

        var running = new Job(TestFiles.Video(), compress, "screen recording (compressed).mp4");
        running.Start();
        running.SetProgress(0.43);
        running.SetThumbnail(thumbnail);

        var done = new Job(TestFiles.Video(), compress, "");
        done.Finish(samples.Video);
        done.SetThumbnail(thumbnail);

        var failed = new Job(TestFiles.Sound(), compress, "a song with a very long name that does not fit.mp3");
        failed.Fail(ErrorCode.AlreadySmall);

        var document = new Job(TestFiles.Document("letter.docx"), new Operation(OperationType.Convert), "letter.pdf");
        document.Start();

        foreach (var job in new[] { running, done, failed, document })
            jobs.Add(job);
    }

    private static void DrawContent(Window window, double height, string name)
    {
        var content = (FrameworkElement)window.Content;
        content.Width = window.Width;
        content.Height = height;

        OffscreenApp.Save(content, name);
    }

    /// <summary>The file is held over the keys at point <paramref name="mouse"/>.</summary>
    private void DrawDrag(MainWindow window, string name, Point mouse)
    {
        // The file is real: the window starts reading it right away.
        window.ShowFiles([WithPicture(TestFiles.Video(samples.Video))]);
        window.AimAt(mouse);

        DrawContent(window, window.Height, name);
    }

    /// <summary>For a big video, resolutions with sizes show under each level.</summary>
    private static void DrawBigFile()
    {
        var pad = new KeyPad { Width = 436, Height = 370 };
        pad.Show([TestFiles.Video(info: TestFiles.LargeClip with { Seconds = 300 })], [10, 20, 50]);
        // Without a place on screen the keys do not know what is under the mouse.
        pad.Measure(new Size(pad.Width, pad.Height));
        pad.Arrange(new Rect(0, 0, pad.Width, pad.Height));
        pad.Aim(new Point(220, 105));

        OffscreenApp.Save(pad, "keys-resolutions");
    }

    private SourceFile WithPicture(SourceFile file)
    {
        file.Picture = new BitmapImage(new Uri(samples.Photo));

        return file;
    }

    private static void DrawSettings(AppSettings settings)
    {
        var window = new MainWindow(settings, new JobQueue(settings));
        window.ShowSettings(true);

        DrawContent(window, window.Height, "settings");
    }

    private static void DrawToolTip(string name, string text)
    {
        var toolTip = new ToolTip { Content = text };
        toolTip.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        toolTip.Width = Math.Ceiling(toolTip.DesiredSize.Width);
        toolTip.Height = Math.Ceiling(toolTip.DesiredSize.Height);

        OffscreenApp.Save(toolTip, name);
    }

    private void DrawRing(string name, Vector[] mousePath) =>
        DrawRing(name, [WithPicture(TestFiles.Video())], mousePath);

    private static void DrawRing(
        string name,
        IReadOnlyList<SourceFile> files,
        Vector[] mousePath)
    {
        var ring = new RingView();
        ring.Open(files, [10, 20, 50]);
        // Animation frames do not run off screen, and the ring would stay transparent.
        ring.BeginAnimation(UIElement.OpacityProperty, null);
        ring.Opacity = 1;

        foreach (var mouse in mousePath)
            ring.Aim(mouse);

        OffscreenApp.Save(ring, name);
    }
}
