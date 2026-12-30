using System.Windows;

using FileRing.Core;
using FileRing.Jobs;
using FileRing.Media;
using FileRing.Views;

namespace FileRing.Tests.Views;

public class CardWindowTests(Samples samples)
{
    /// <summary>A spot past the edge of the screen: the windows are real, but nobody sees them.</summary>
    private const double FarAway = -9000;

    /// <summary>Otherwise the same compression shows twice: in the window and in the corner.</summary>
    [Fact]
    public Task Card_is_shown_only_while_the_main_window_is_closed() => OffscreenApp.Run(() =>
    {
        var queue = new JobQueue(new AppSettings());
        var window = new Window { ShowActivated = false, Left = FarAway, Top = FarAway };
        // Transparent: the card moves itself into the corner of the screen.
        var cards = new CardWindow(queue, window, () => window.IsVisible) { Opacity = 0 };

        window.Show();
        queue.AddAll([TestFiles.Video(samples.Video)], new Operation(OperationType.Compress));
        Assert.False(cards.IsVisible);

        window.Hide();
        Assert.True(cards.IsVisible);

        window.Show();
        Assert.False(cards.IsVisible);

        queue.CancelAll();
        window.Hide();
        cards.Hide();
    });

    /// <summary>
    /// The app window often sits under Explorer. Without a card, after a click in the right-click menu
    /// you cannot tell whether anything started at all.
    /// </summary>
    [Fact]
    public Task Card_is_shown_when_the_main_window_is_covered() => OffscreenApp.Run(() =>
    {
        var queue = new JobQueue(new AppSettings());
        var window = new Window { ShowActivated = false, Left = FarAway, Top = FarAway };
        var cards = new CardWindow(queue, window, () => false) { Opacity = 0 };

        window.Show();
        queue.AddAll([TestFiles.Video(samples.Video)], new Operation(OperationType.Compress));
        Assert.True(cards.IsVisible);

        queue.CancelAll();
        window.Hide();
        cards.Hide();
    });
}
