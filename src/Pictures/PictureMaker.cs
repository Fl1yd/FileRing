using FileRing.Core;
using FileRing.Media;

using ImageMagick;

namespace FileRing.Pictures;

/// <summary>Compresses, shrinks and converts pictures to another format.</summary>
public static class PictureMaker
{
    /// <summary>For when no quality change was asked: looks the same as the original.</summary>
    private const uint FineQuality = 92;

    private const uint ThumbnailSide = 640;

    /// <summary>
    /// Writes the result to a temporary file and returns its path. The extension is decided here:
    /// PNG without transparency is better as JPEG, and only the picture itself shows that.
    /// </summary>
    public static string Make(
        Operation operation,
        SourceFile file,
        string tempStem)
    {
        try
        {
            using var image = new MagickImage(file.Path);
            // Phones store a shot sideways, the turn apart: without this it comes out sideways.
            image.AutoOrient();

            var extension = ResultExtension(operation, file.Extension, !image.IsOpaque);
            if (operation.Type == OperationType.Resize)
                Resize(image, operation);

            if (extension == ".jpg")
                FillTransparency(image);

            if (operation.Type == OperationType.Compress && extension == ".png")
                ReduceColors(image, operation.Level);
            else
                image.Quality = QualityOf(operation, image.Quality);

            var path = tempStem + extension;
            image.Write(path);

            return path;
        }
        catch (MagickException error)
        {
            Log.Write($"{file.Path}\n{error}");
            throw new JobException(ReasonOf(error));
        }
    }

    /// <summary>HEIC and AVIF don't open everywhere, so they always come out as JPEG.</summary>
    public static string ResultExtension(
        Operation operation,
        string sourceExtension,
        bool isTransparent)
    {
        if (operation.Type == OperationType.Convert)
            return operation.Extension;

        var isUncompressed = sourceExtension is ".png" or ".bmp" or ".tif" or ".tiff";
        if (operation.Type == OperationType.Compress && isUncompressed)
            return isTransparent ? ".png" : ".jpg";

        return sourceExtension is ".heic" or ".heif" or ".avif" or ".jpeg"
            ? ".jpg"
            : sourceExtension;
    }

    /// <summary>A small copy for the card, JPEG in memory.</summary>
    public static byte[] Thumbnail(string path)
    {
        using var image = new MagickImage(path);
        image.AutoOrient();
        image.Thumbnail(ThumbnailSide, ThumbnailSide);
        FillTransparency(image);

        return image.ToByteArray(MagickFormat.Jpeg);
    }

    /// <summary>A picture for a PDF page: turned the right way, JPEG in memory.</summary>
    public static (byte[] Jpeg, uint Width, uint Height) ToPage(string path)
    {
        try
        {
            using var image = new MagickImage(path);
            image.AutoOrient();
            FillTransparency(image);
            image.Quality = FineQuality;

            return (image.ToByteArray(MagickFormat.Jpeg), image.Width, image.Height);
        }
        catch (MagickException error)
        {
            Log.Write($"{path}\n{error}");
            throw new JobException(ReasonOf(error));
        }
    }

    private static void Resize(MagickImage image, Operation operation)
    {
        var shortSide = Math.Min(image.Width, image.Height);
        var scale = operation.Percent > 0
            ? operation.Percent / 100.0
            : (double)operation.ShortSide / shortSide;

        if (scale >= 1)
            throw new JobException(ErrorCode.PictureIsSmaller);

        image.Resize(
            (uint)Math.Round(image.Width * scale),
            (uint)Math.Round(image.Height * scale)
        );
    }

    /// <summary>JPEG has no transparency: without white behind, the background is black.</summary>
    private static void FillTransparency(MagickImage image)
    {
        image.BackgroundColor = MagickColors.White;
        image.Alpha(AlphaAction.Remove);
    }

    /// <summary>A transparent PNG has no "quality", only fewer colors make it smaller.</summary>
    private static void ReduceColors(MagickImage image, CompressionLevel level)
    {
        var settings = new QuantizeSettings
        {
            DitherMethod = DitherMethod.FloydSteinberg,
            Colors = level switch
            {
                CompressionLevel.Best => 256,
                CompressionLevel.Small => 128,
                _ => 48
            }
        };

        image.Quantize(settings);
    }

    /// <summary>Quality never rises above the old one: the file would grow for no gain.</summary>
    private static uint QualityOf(Operation operation, uint currentQuality)
    {
        if (operation.Type != OperationType.Compress)
            return FineQuality;

        uint quality = operation.Level switch
        {
            CompressionLevel.Best => 82,
            CompressionLevel.Small => 68,
            _ => 45
        };

        return currentQuality > 0 ? Math.Min(quality, currentQuality) : quality;
    }

    private static ErrorCode ReasonOf(MagickException error) => error switch
    {
        MagickCorruptImageErrorException => ErrorCode.BrokenFile,
        MagickMissingDelegateErrorException => ErrorCode.BrokenFile,
        _ => ErrorCode.Unknown
    };
}
