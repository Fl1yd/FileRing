using FileRing.Encoding;
using FileRing.Media;

namespace FileRing.Tests.Jobs;

[Collection(JobRunner.OneByOne)]
public class SoundJobTests(Samples samples)
{
    [Theory]
    [InlineData(".mp3", "mp3")]
    [InlineData(".m4a", "aac")]
    public async Task Sound_changes_format(string extension, string codec)
    {
        var operation = new Operation(OperationType.Convert) { Extension = extension };
        var result = await JobRunner.Run(samples.Sound, operation);

        Assert.Equal(extension, result.Extension);
        Assert.Equal(codec, result.Info!.AudioCodec);
        Assert.Equal(4, result.Info.Seconds, tolerance: 0.2);
    }

    /// <summary>Compressed sound is always MP3: it opens everywhere.</summary>
    [Fact]
    public async Task Compressed_sound_is_mp3()
    {
        var result = await JobRunner.Run(samples.Sound, new Operation(OperationType.Compress));

        Assert.Equal(".mp3", result.Extension);
        Assert.True(result.Size < new FileInfo(samples.Sound).Length);
    }

    /// <summary>The size on the key must match the result, for already compressed music too.</summary>
    [Theory]
    [InlineData(CompressionLevel.Best)]
    [InlineData(CompressionLevel.Small)]
    [InlineData(CompressionLevel.Tiny)]
    public async Task Mp3_gets_as_small_as_promised(CompressionLevel level)
    {
        var toMp3 = new Operation(OperationType.Convert) { Extension = ".mp3" };
        var source = await JobRunner.Run(samples.Sound, toMp3);
        var operation = new Operation(OperationType.Compress) { Level = level };
        var result = await JobRunner.Run(source.Path, operation);

        Assert.True(result.Size < source.Size);
        Assert.Equal(1, SizeEstimate.For(operation, source)!.Value / result.Size, tolerance: 0.05);
    }
}
