using System.Windows;
using System.Windows.Controls;

using FileRing.Core;
using FileRing.Jobs;
using FileRing.Media;
using FileRing.Views;

namespace FileRing.Tests.Views;

public class SelectionTests(Samples samples)
{
    private static readonly Operation Compress = new(OperationType.Compress);
    private static readonly Point OnCompress = new(220, 60);

    /// <summary>Keys by the job list were confusing: they seemed to act on everything at once.</summary>
    [Fact]
    public Task Keys_appear_only_with_a_selection() => OffscreenApp.Run(() =>
    {
        var (window, queue, list, pad) = Create();
        Assert.True(pad.IsVisible);

        queue.Jobs.Add(DoneJob(samples.Photo));
        Assert.False(pad.IsVisible);

        list.SelectedIndex = 0;
        Assert.True(pad.IsVisible);

        list.UnselectAll();
        Assert.False(pad.IsVisible);
        window.Hide();
    });

    [Fact]
    public Task Key_works_only_with_selected_files() => OffscreenApp.Run(() =>
    {
        var (window, queue, list, pad) = Create();
        foreach (var path in new[] { samples.Photo, samples.Sound, samples.TransparentPicture })
            queue.Jobs.Add(DoneJob(path));

        list.SelectedItems.Add(queue.Jobs[0]);
        list.SelectedItems.Add(queue.Jobs[2]);
        window.UpdateLayout();
        window.AimAt(OnCompress);
        pad.Click();

        Assert.Equal(
            [samples.TransparentPicture, samples.Photo],
            queue.Jobs.Take(queue.Jobs.Count - 3).Select(job => job.File.Path)
        );
        Assert.Empty(list.SelectedItems);
        queue.CancelAll();
        window.Hide();
    });

    /// <summary>A running job has no file yet, and selecting it would mislead.</summary>
    [Fact]
    public Task Running_job_cannot_be_selected() => OffscreenApp.Run(() =>
    {
        var (window, queue, list, _) = Create();
        var job = new Job(TestFiles.Image(samples.Photo), Compress, "");
        job.Start();
        queue.Jobs.Add(job);

        list.SelectedIndex = 0;

        Assert.Empty(list.SelectedItems);
        window.Hide();
    });

    /// <summary>"Clear" must not silently cancel a long compression.</summary>
    [Fact]
    public Task Clearing_the_list_keeps_running_jobs() => OffscreenApp.Run(() =>
    {
        var (window, queue, _, _) = Create();
        var running = new Job(TestFiles.Image(samples.Photo), Compress, "");
        running.Start();
        queue.Jobs.Add(DoneJob(samples.Photo));
        queue.Jobs.Add(running);

        var clear = (Button)window.FindName("ClearButton");
        clear.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));

        Assert.Equal([running], queue.Jobs);
        window.Hide();
    });

    private static (MainWindow Window, JobQueue Queue, ListBox List, KeyPad Pad) Create()
    {
        var queue = new JobQueue(new AppSettings());
        var window = OffscreenApp.ShowFarAway(queue);

        return (window, queue, (ListBox)window.FindName("JobList"), (KeyPad)window.FindName("Pad"));
    }

    private static Job DoneJob(string path)
    {
        var job = new Job(TestFiles.Document(path), Compress, "");
        job.Finish(path);

        return job;
    }
}
