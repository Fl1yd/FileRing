using System.Windows.Media;

using FileRing.Core;
using FileRing.Media;
using FileRing.Ring;

namespace FileRing.Tests.Views;

public class RingLabelTests
{
    /// <summary>
    /// The word "Pictures" once stuck out past the edge of its segment. We check the labels of all
    /// rings in both languages: otherwise a new long-named action would only be noticed on screen.
    /// </summary>
    [Fact]
    public Task Every_label_stays_inside_its_part() => OffscreenApp.Run(() =>
    {
        var tooWide = new List<string>();
        foreach (var language in Enum.GetValues<Language>())
        {
            Texts.Language = language;
            foreach (var files in Sets())
                tooWide.AddRange(TooWideFor(files));
        }

        Texts.Language = Language.English;
        Assert.Empty(tooWide.Distinct());
    });

    private static IEnumerable<SourceFile[]> Sets()
    {
        yield return [TestFiles.Video()];
        yield return [TestFiles.Video(info: TestFiles.LargeClip with { Seconds = 3000 })];
        yield return [TestFiles.Sound()];

        string[] sets =
        [
            "a.png",
            "a.png b.png",
            "a.pdf",
            "a.pdf b.pdf",
            "a.png b.pdf",
            "a.mp3 b.png",
            "a.docx",
            "a.fb2"
        ];
        foreach (var set in sets)
            yield return [.. set.Split(' ').Select(TestFiles.Document)];
    }

    /// <summary>Every action is expanded, and in it every option with its resolutions.</summary>
    private static IEnumerable<string> TooWideFor(SourceFile[] files)
    {
        var actions = RingMenu.For(files, [10, 20, 1000]);
        var target = new DrawingVisual();
        var palette = new RingPalette();
        var paths = Enumerable
            .Range(0, actions.Length)
            .SelectMany(action => Enumerable
                .Range(0, Math.Max(1, actions[action].Children.Length))
                .Select(option => new[] { action, option }));

        foreach (var sector in paths.SelectMany(path => RingLayout.Sectors(actions, path)))
        {
            if (!new RingLabel(sector, files, palette, Brushes.Black, target).Fits)
                yield return $"{sector.Choice.Label}, segments {actions.Length}";
        }
    }
}
