using System.Windows.Media;
using System.Windows.Media.Imaging;

using FileRing.Documents;
using FileRing.Encoding;
using FileRing.Media;
using FileRing.Pictures;

namespace FileRing.Jobs;

/// <summary>A file's preview picture for the card and the list.</summary>
public static class Thumbnails
{
    /// <summary><c>null</c> for audio, documents and books: the window draws an icon.</summary>
    public static async Task<ImageSource?> Load(SourceFile file)
    {
        var bytes = file.Kind switch
        {
            FileKind.Video => await Ffmpeg.FirstFrame(file.Path),
            FileKind.Image => PictureMaker.Thumbnail(file.Path),
            FileKind.Pdf => PdfMaker.Thumbnail(file.Path),
            _ => null
        };

        return bytes is null ? null : ToImage(bytes);
    }

    /// <summary>One page of an open PDF.</summary>
    public static ImageSource OfPage(PdfFile file, int index) => ToImage(PdfMaker.SmallPage(file, index));

    private static BitmapImage ToImage(byte[] bytes)
    {
        var image = new BitmapImage();
        image.BeginInit();
        image.CacheOption = BitmapCacheOption.OnLoad;
        image.StreamSource = new MemoryStream(bytes);
        image.EndInit();
        // Made off the window thread: without freezing the window couldn't show it.
        image.Freeze();

        return image;
    }
}
