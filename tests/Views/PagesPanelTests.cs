using System.Windows;
using System.Windows.Controls;

using FileRing.Core;
using FileRing.Jobs;
using FileRing.Media;
using FileRing.Tests.Documents;
using FileRing.Views;

namespace FileRing.Tests.Views;

[Collection(DocumentSamples.OneByOne)]
public class PagesPanelTests(DocumentSamples samples)
{
    /// <summary>Mixing up "Extract" and "Remove" means sending the wrong pages.</summary>
    [Theory]
    [InlineData("TakeButton", new[] { 0, 1 })]
    [InlineData("DropButton", new[] { 2 })]
    public Task Buttons_take_the_right_pages(string button, int[] expected) => Run(samples.Pdf, panel =>
    {
        Operation? chosen = null;
        panel.Chosen += (_, operation) => chosen = operation;

        panel.SelectRange(1, 0);
        Click(panel, button);

        Assert.Equal(expected, chosen!.Pages.Select(page => page.Index));
    });

    [Fact]
    public Task Without_a_selection_every_page_turns() => Run(samples.Pdf, panel =>
    {
        Operation? chosen = null;
        panel.Chosen += (_, operation) => chosen = operation;
        Assert.False(Find(panel, "SaveButton").IsEnabled);
        Assert.False(Find(panel, "TakeButton").IsEnabled);

        Click(panel, "TurnButton");
        Click(panel, "SaveButton");

        Assert.Equal([new(0, 1), new(1, 1), new(2, 1)], chosen!.Pages);
    });

    [Fact]
    public Task Protected_pdf_says_why() => Run(samples.ProtectedPdf, panel =>
    {
        Assert.Equal(Texts.Error(ErrorCode.Protected), ((TextBlock)panel.FindName("Status")).Text);
        Assert.False(Find(panel, "TurnButton").IsEnabled);
    });

    /// <summary>The ring and the menu give no pages, so a window opens instead of a job.</summary>
    [Fact]
    public async Task Window_asks_for_pages_first()
    {
        MainWindow window = null!;
        PagesPanel panel = null!;
        Task opening = null!;
        await OffscreenApp.Run(() =>
        {
            var queue = new JobQueue(new AppSettings());
            window = OffscreenApp.ShowFarAway(queue);
            panel = (PagesPanel)window.FindName("PagesPage");

            queue.AddAll([TestFiles.Document(samples.Pdf)], new Operation(OperationType.Pages));

            Assert.Empty(queue.Jobs);
            Assert.True(panel.IsVisible);
            // Once more, to wait for the pages to be drawn.
            opening = panel.Open(TestFiles.Document(samples.Pdf));
        });
        await opening;
        await OffscreenApp.Run(() =>
        {
            panel.SelectRange(1, 2);
            var content = (FrameworkElement)window.Content;
            content.Width = window.Width;
            content.Height = window.Height;
            OffscreenApp.Save(content, "window-pages");
            window.Hide();
        });
    }

    private static async Task Run(string path, Action<PagesPanel> check)
    {
        PagesPanel panel = null!;
        Task opening = null!;
        await OffscreenApp.Run(() =>
        {
            panel = new PagesPanel { Width = 436, Height = 636 };
            opening = panel.Open(TestFiles.Document(path));
        });
        await opening;
        await OffscreenApp.Run(() =>
        {
            check(panel);
            panel.Close();
        });
    }

    private static Button Find(PagesPanel panel, string name) => (Button)panel.FindName(name);

    private static void Click(PagesPanel panel, string name) =>
        Find(panel, name).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
}
