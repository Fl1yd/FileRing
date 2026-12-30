using FileRing.Encoding;
using FileRing.Media;

namespace FileRing.Tests.Encoding;

public class FfmpegCommandsTests
{
    private const string Output = @"C:\clips\result.mp4";

    /// <summary>Without "?" silent videos would not compress; without tracks the mic is lost.</summary>
    [Fact]
    public void Compression_keeps_every_sound_track()
    {
        var command = Build(new Operation(OperationType.Compress), TestFiles.Video());

        Assert.Contains("-map 0:v:0 -map 0:a?", command);
    }

    /// <summary>Re-encoding for nothing: minutes of waiting and lost quality for no reason.</summary>
    [Fact]
    public void Suitable_tracks_are_copied_to_the_new_format()
    {
        var operation = new Operation(OperationType.Convert) { Extension = ".mkv" };

        Assert.Contains("-c copy", Build(operation, TestFiles.Video()));
    }

    /// <summary>No browser will open H.264 inside WebM.</summary>
    [Fact]
    public void Webm_gets_its_own_codecs()
    {
        var operation = new Operation(OperationType.Convert) { Extension = ".webm" };
        var command = Build(operation, TestFiles.Video());

        Assert.Contains("libvpx-vp9", command);
        Assert.Contains("libopus", command);
    }

    /// <summary>H.264 rejects odd sides, and cropped recordings can have them.</summary>
    [Fact]
    public void Odd_frame_is_cropped_to_even()
    {
        var info = TestFiles.LargeClip with { Width = 1281 };
        var command = Build(new Operation(OperationType.Compress), TestFiles.Video(info: info));

        Assert.Contains("crop=trunc(iw/2)*2", command);
    }

    [Fact]
    public void Resolution_is_never_raised()
    {
        var operation = new Operation(OperationType.Compress) { ShortSide = 2160 };

        Assert.DoesNotContain("scale=", Build(operation, TestFiles.Video()));
    }

    [Fact]
    public void Limit_takes_two_passes()
    {
        var plan = new LimitPlan(5_000_000, 128_000, ShortSide: 720);
        var commands = FfmpegCommands.ForLimit(TestFiles.Video(), Output, "temp", plan);

        Assert.Equal(["1", "2"], commands.Select(command => command[Array.IndexOf(command, "-pass") + 1]));
    }

    private static string Build(Operation operation, SourceFile file)
    {
        var commands = FfmpegCommands.For(
            operation,
            file,
            Output,
            VideoEncoders.Processor,
            "temp"
        );

        return string.Join(' ', commands.Single());
    }
}
