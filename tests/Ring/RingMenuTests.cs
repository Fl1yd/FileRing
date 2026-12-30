using FileRing.Core;
using FileRing.Media;
using FileRing.Ring;

namespace FileRing.Tests.Ring;

public class RingMenuTests
{
    private static readonly int[] Limits = [10, 20, 50];

    [Fact]
    public void Video_gets_all_actions_with_compression_first()
    {
        var actions = RingMenu.For([TestFiles.Video()], Limits);

        Assert.Equal(
            [Texts.Compress, Texts.Limit, Texts.Format, Texts.Gif, Texts.Sound],
            actions.Select(action => action.Label)
        );
    }

    /// <summary>The most common case: drop on "Compress" without picking anything inside.</summary>
    [Fact]
    public void Compress_itself_means_small()
    {
        var compress = RingMenu.For([TestFiles.Video()], Limits)[0];

        Assert.Equal(CompressionLevel.Small, compress.Operation.Level);
        Assert.Equal(Texts.LevelSmall, compress.ResultLabel);
    }

    /// <summary>You cannot downscale 720p to 1080p, so there is no point in offering it.</summary>
    [Fact]
    public void Only_smaller_resolutions_are_offered()
    {
        var info = TestFiles.LargeClip with { Width = 1920, Height = 1080 };
        var level = RingMenu.For([TestFiles.Video(info: info)], Limits)[0].Children[0];

        Assert.Equal(["720p"], level.Children.Select(side => side.Label));
    }

    [Fact]
    public void Current_format_is_not_offered()
    {
        var format = RingMenu.For([TestFiles.Video()], Limits)[2];

        Assert.DoesNotContain("MP4", format.Children.Select(child => child.Label));
    }

    [Fact]
    public void Limits_above_the_file_size_are_hidden()
    {
        var limit = RingMenu.For([TestFiles.Video()], [10, 100])[1];

        Assert.Equal(["max 10\u00a0MB"], limit.Children.Select(child => child.Label));
    }

    [Fact]
    public void Silent_video_has_no_sound_action()
    {
        var info = TestFiles.LargeClip with { AudioTracks = 0 };
        var actions = RingMenu.For([TestFiles.Video(info: info)], Limits);

        Assert.DoesNotContain(Texts.Sound, actions.Select(action => action.Label));
    }

    /// <summary>A video and a picture share only compression: "GIF" for a photo would fail.</summary>
    [Fact]
    public void Different_files_together_can_only_be_compressed()
    {
        var actions = RingMenu.For([TestFiles.Video(), TestFiles.Image()], Limits);

        Assert.All(actions, action => Assert.Equal(OperationType.Compress, action.Operation.Type));
    }

    /// <summary>What the user sees over each kind of document and over a mix of them.</summary>
    [Theory]
    [InlineData("PDF", "a.docx")]
    [InlineData("PDF", "a.docx", "b.fb2")]
    [InlineData("PDF,TXT", "a.epub")]
    [InlineData("Compress,Pictures,Text,Pages", "a.pdf")]
    [InlineData("Compress,Pictures,Text,One PDF", "a.pdf", "b.pdf")]
    [InlineData("Compress,Format,Size,One PDF", "a.png", "b.png")]
    [InlineData("Compress,One PDF", "a.png", "b.pdf")]
    [InlineData("Balanced,Small,Smallest", "a.mp3", "b.pdf")]
    [InlineData("", "a.mp3", "b.docx")]
    public void Documents_get_only_useful_actions(string expected, params string[] names)
    {
        var actions = RingMenu.For([.. names.Select(TestFiles.Document)], Limits);

        Assert.Equal(expected, string.Join(',', actions.Select(action => action.Label)));
    }

    /// <summary>The empty window shows what the app can do: nobody would find anything hidden.</summary>
    [Fact]
    public void Everything_is_shown_until_there_is_a_file()
    {
        var actions = RingMenu.Preview(Limits);

        Assert.Equal(
            [Texts.Compress, Texts.Limit, Texts.Format, Texts.Gif, Texts.Sound],
            actions.Select(action => action.Label)
        );
        Assert.Equal(Limits.Length, actions[1].Children.Length);
        Assert.Contains("MP4", actions[2].Children.Select(child => child.Label));
    }

    /// <summary>Sound once had formats only: nothing could compress a voice recording.</summary>
    [Fact]
    public void Sound_can_be_compressed_and_converted()
    {
        var actions = RingMenu.For([TestFiles.Sound()], Limits);

        Assert.Equal([Texts.Compress, Texts.Format], actions.Select(action => action.Label));
        Assert.Equal(["MP3", "M4A"], actions[1].Children.Select(format => format.Label));
    }
}
