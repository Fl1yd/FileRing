using FileRing.Core;
using FileRing.Encoding;
using FileRing.Media;

namespace FileRing.Tests.Jobs;

[Collection(JobRunner.OneByOne)]
public class VideoJobTests(Samples samples)
{
    /// <summary>The ring promises a size in advance. A big miss would make the promise a lie.</summary>
    [Theory]
    [InlineData(CompressionLevel.Best)]
    [InlineData(CompressionLevel.Small)]
    [InlineData(CompressionLevel.Tiny)]
    public async Task Compressed_size_is_close_to_the_promise(CompressionLevel level)
    {
        var operation = new Operation(OperationType.Compress) { Level = level };
        var expected = SizeEstimate.For(operation, await Samples.Open(samples.Video))!.Value;

        var result = await JobRunner.Run(samples.Video, operation);

        Assert.InRange(result.Size, expected * 0.75, expected * 1.25);
    }

    [Fact]
    public async Task Compression_keeps_picture_length_and_sound()
    {
        var before = (await Samples.Open(samples.Video)).Info!;
        var after = (await JobRunner.Run(samples.Video, new Operation(OperationType.Compress))).Info!;

        Assert.Equal((before.Width, before.Height), (after.Width, after.Height));
        Assert.Equal(before.FramesPerSecond, after.FramesPerSecond);
        Assert.Equal(before.Seconds, after.Seconds, tolerance: 0.1);
        Assert.Equal(before.AudioTracks, after.AudioTracks);
    }

    [Fact]
    public async Task Resolution_is_lowered_on_request()
    {
        var operation = new Operation(OperationType.Compress) { ShortSide = 480 };
        var result = await JobRunner.Run(samples.Video, operation);

        Assert.Equal(480, result.Info!.ShortSide);
        Assert.Contains("480p", result.Path);
    }

    /// <summary>The right-click menu does not know the video and offers 1080p even to a small one.</summary>
    [Fact]
    public async Task Small_video_is_not_named_after_a_bigger_resolution()
    {
        var operation = new Operation(OperationType.Compress) { ShortSide = 1080 };
        var result = await JobRunner.Run(samples.Video, operation);

        Assert.DoesNotContain("1080p", result.Path);
    }

    [Fact]
    public async Task Limit_is_never_exceeded()
    {
        var operation = new Operation(OperationType.Limit) { LimitMegabytes = 2 };
        var result = await JobRunner.Run(samples.Video, operation);

        Assert.InRange(result.Size, 1_500_000, 2_000_000);
    }

    [Theory]
    [InlineData(".mkv")]
    [InlineData(".mov")]
    [InlineData(".webm")]
    public async Task Every_format_opens_with_all_tracks(string extension)
    {
        var operation = new Operation(OperationType.Convert) { Extension = extension };
        var result = await JobRunner.Run(samples.Video, operation);

        Assert.Equal(extension, result.Extension);
        Assert.True(result.Info!.HasVideo);
        Assert.Equal(2, result.Info.AudioTracks);
    }

    [Fact]
    public async Task Gif_is_smooth_and_not_huge()
    {
        var result = await JobRunner.Run(samples.Video, new Operation(OperationType.Gif));

        Assert.Equal(".gif", result.Extension);
        Assert.Equal((640, 360), (result.Info!.Width, result.Info.Height));
        // GIF stores delays in hundredths of a second, so exactly 15 never happens.
        Assert.InRange(result.Info.FramesPerSecond, 14, 17);
    }

    [Fact]
    public async Task Sound_is_extracted_to_mp3()
    {
        var result = await JobRunner.Run(samples.Video, new Operation(OperationType.ExtractSound));

        Assert.Equal(".mp3", result.Extension);
        Assert.Equal(4, result.Info!.Seconds, tolerance: 0.2);
    }

    [Fact]
    public async Task Sound_is_removed()
    {
        var result = await JobRunner.Run(samples.Video, new Operation(OperationType.RemoveSound));

        Assert.Equal(0, result.Info!.AudioTracks);
        Assert.True(result.Info.HasVideo);
    }

    [Fact]
    public async Task Silent_video_has_nothing_to_extract() =>
        Assert.Equal(
            ErrorCode.NoSound,
            await JobRunner.RunToError(samples.SilentVideo, new Operation(OperationType.ExtractSound))
        );

    [Fact]
    public async Task Silent_video_is_compressed_too()
    {
        var result = await JobRunner.Run(samples.SilentVideo, new Operation(OperationType.Compress));

        Assert.True(result.Info!.HasVideo);
    }

    [Fact]
    public async Task Broken_file_is_named_broken() =>
        Assert.Equal(
            ErrorCode.BrokenFile,
            await JobRunner.RunToError(samples.BrokenVideo, new Operation(OperationType.Compress))
        );

    /// <summary>
    /// Not everyone has a video card, but everyone must get a result: without one the processor does it.
    /// </summary>
    [Fact]
    public async Task Video_card_setting_always_gives_a_result()
    {
        var operation = new Operation(OperationType.Compress);
        var result = await JobRunner.Run(samples.Video, operation, useVideoCard: true);

        Assert.True(result.Info!.HasVideo);
        Assert.True(result.Size < new FileInfo(samples.Video).Length);
    }
}
