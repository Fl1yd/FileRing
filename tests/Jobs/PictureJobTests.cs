using FileRing.Core;
using FileRing.Media;

using ImageMagick;

namespace FileRing.Tests.Jobs;

public class PictureJobTests(Samples samples)
{
    /// <summary>An opaque PNG is better as JPEG: screenshots get many times smaller.</summary>
    [Fact]
    public async Task Solid_png_is_compressed_to_jpeg()
    {
        var result = await JobRunner.Run(samples.Photo, new Operation(OperationType.Compress));

        Assert.Equal(".jpg", result.Extension);
        Assert.True(result.Size < new FileInfo(samples.Photo).Length / 2);
    }

    /// <summary>JPEG would fill transparency with white and turn a sticker into a square.</summary>
    [Fact]
    public async Task Transparent_png_stays_transparent()
    {
        var result = await JobRunner.Run(
            samples.TransparentPicture,
            new Operation(OperationType.Compress)
        );
        using var image = new MagickImage(result.Path);

        Assert.Equal(".png", result.Extension);
        Assert.False(image.IsOpaque);
        Assert.True(result.Size < new FileInfo(samples.TransparentPicture).Length);
    }

    [Theory]
    [InlineData(".jpg", MagickFormat.Jpeg)]
    [InlineData(".webp", MagickFormat.WebP)]
    public async Task Picture_changes_format(string extension, MagickFormat format)
    {
        var operation = new Operation(OperationType.Convert) { Extension = extension };
        var result = await JobRunner.Run(samples.Photo, operation);

        Assert.Equal(format, new MagickImageInfo(result.Path).Format);
    }

    /// <summary>A phone photo must not end up on its side after any processing.</summary>
    [Fact]
    public async Task Phone_photo_keeps_its_rotation()
    {
        var result = await JobRunner.Run(samples.RotatedPhoto, new Operation(OperationType.Compress));
        var image = new MagickImageInfo(result.Path);

        Assert.Equal((1200u, 1600u), (image.Width, image.Height));
    }

    [Fact]
    public async Task Size_is_halved()
    {
        var operation = new Operation(OperationType.Resize) { Percent = 50 };
        var result = await JobRunner.Run(samples.Photo, operation);
        var image = new MagickImageInfo(result.Path);

        Assert.Equal((800u, 600u), (image.Width, image.Height));
    }

    [Fact]
    public async Task Picture_is_never_enlarged()
    {
        var operation = new Operation(OperationType.Resize) { ShortSide = 1080 };

        Assert.Equal(
            ErrorCode.PictureIsSmaller,
            await JobRunner.RunToError(samples.TransparentPicture, operation)
        );
    }
}
