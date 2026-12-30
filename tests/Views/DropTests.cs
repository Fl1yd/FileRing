using System.Windows;
using System.Windows.Controls;

using FileRing.Core;
using FileRing.Jobs;
using FileRing.Views;

namespace FileRing.Tests.Views;

public class DropTests(Samples samples)
{
    private static readonly Point OnScreen = new(220, -100);
    private static readonly Point OnCompress = new(220, 60);

    /// <summary>Otherwise a file dropped past the keys is lost or compresses unasked.</summary>
    [Fact]
    public Task File_dropped_on_the_screen_waits_for_a_key() => OffscreenApp.Run(() =>
    {
        var queue = new JobQueue(new AppSettings());
        var window = CreateWindow(queue);
        var pad = (KeyPad)window.FindName("Pad");

        window.ShowFiles([TestFiles.Video(samples.Video)]);
        window.AimAt(OnScreen);
        window.DropFiles();
        Assert.Empty(queue.Jobs);

        window.AimAt(OnCompress);
        pad.Click();
        Assert.Single(queue.Jobs);

        // A second click on the same key means nothing now: the file has gone into a job.
        pad.Click();
        Assert.Single(queue.Jobs);
        queue.CancelAll();
        window.Hide();
    });

    [Fact]
    public Task File_dropped_on_a_key_starts_at_once() => OffscreenApp.Run(() =>
    {
        var queue = new JobQueue(new AppSettings());
        var window = CreateWindow(queue);

        window.ShowFiles([TestFiles.Video(samples.Video)]);
        window.AimAt(OnCompress);
        window.DropFiles();

        Assert.Single(queue.Jobs);
        queue.CancelAll();
        window.Hide();
    });

    /// <summary>A file picked with the button or from the menu must not compress unasked.</summary>
    [Fact]
    public Task File_put_into_the_window_waits_for_a_key() => OffscreenApp.Run(() =>
    {
        var queue = new JobQueue(new AppSettings());
        var window = CreateWindow(queue);
        var pad = (KeyPad)window.FindName("Pad");

        window.HoldFiles([TestFiles.Video(samples.Video)]);
        Assert.Empty(queue.Jobs);

        window.AimAt(OnCompress);
        pad.Click();
        Assert.Single(queue.Jobs);
        queue.CancelAll();
        window.Hide();
    });

    /// <summary>A transparent job list once covered the button: visible but not clickable.</summary>
    [Fact]
    public Task Pick_button_is_reachable_by_mouse() => OffscreenApp.Run(() =>
    {
        var window = CreateWindow(new JobQueue(new AppSettings()));
        window.UpdateLayout();
        var button = (Button)window.FindName("PickButton");
        var middle = new Point(button.ActualWidth / 2, button.ActualHeight / 2);

        var underMouse = (DependencyObject)window.InputHitTest(button.TranslatePoint(middle, window));

        Assert.True(button.IsAncestorOf(underMouse));
        window.Hide();
    });

    private static MainWindow CreateWindow(JobQueue queue) => OffscreenApp.ShowFarAway(queue);
}
