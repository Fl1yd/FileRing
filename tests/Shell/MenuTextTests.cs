using FileRing.Core;
using FileRing.Media;
using FileRing.Shell;

namespace FileRing.Tests.Shell;

public class MenuTextTests(Samples samples)
{
    /// <summary>Resolutions nest in a level, and the key fallback item is always last.</summary>
    [Fact]
    public void Compression_modes_open_into_resolutions()
    {
        var items = Parse(MenuText.ForExtension(".mp4"));

        Assert.Equal(
            [$"{Texts.Compress}: {Texts.LevelBest}", Texts.SameResolution, "1080p", "720p"],
            items[..4].Select(item => item.Label)
        );
        Assert.Equal(["0", "1", "1", "1"], items[..4].Select(item => item.Depth));
        Assert.Equal(("", Texts.OpenInApp), (items[^1].Argument, items[^1].Label));
    }

    /// <summary>The sizes are why the menu asks the app at all.</summary>
    [Fact]
    public async Task Compression_of_a_real_video_shows_its_size()
    {
        var items = Parse(await MenuText.ForPaths([samples.Video]));

        var compression = items.Where(item => item.Argument.StartsWith("--do=Compress"));
        Assert.All(compression, item => Assert.NotEqual("", item.Size));
    }

    /// <summary>A click must do what the item says.</summary>
    [Fact]
    public void Every_item_but_modes_and_the_last_starts_an_action()
    {
        foreach (var extension in FileKinds.AllExtensions)
        {
            var items = Parse(MenuText.ForExtension(extension));
            for (var index = 0; index < items.Count - 1; index++)
            {
                var isGroup = items[index + 1].Depth.CompareTo(items[index].Depth) > 0;
                Assert.Equal(isGroup, Operation.FromArgument(items[index].Argument) is null);
            }
        }
    }

    private static List<(string Depth, string Argument, string Label, string Size)> Parse(
        IEnumerable<string> lines) =>
    [
        .. lines
            .Select(line => line.Split(MenuProtocol.Separator))
            .Select(parts => (parts[0], parts[1], parts[2], parts[3]))
    ];
}
