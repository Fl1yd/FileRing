using System.Collections.Specialized;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

using FileRing.Core;
using FileRing.Media;

namespace FileRing.Shell;

/// <summary>The clipboard: the finished file goes there whole, files and screenshots come in.</summary>
public static class FileClipboard
{
    /// <summary>Both browsers and Snipping Tool put screenshots under this name.</summary>
    private const string PngFormat = "PNG";

    /// <summary>After this, Ctrl+V pastes the file itself: into a chat, an email or a folder.</summary>
    public static void Put(string path) => Clipboard.SetFileDropList(new StringCollection { path });

    /// <summary>Empty if it holds text or nothing.</summary>
    public static List<SourceFile> Read() =>
        Clipboard.GetDataObject() is { } data ? FilesIn(data) : [];

    /// <summary>
    /// A screenshot has no file or folder yet: it goes to a temporary folder, and the result goes to
    /// "Pictures".
    /// </summary>
    public static List<SourceFile> FilesIn(IDataObject data)
    {
        if (data.GetData(DataFormats.FileDrop) is string[] paths)
            return SourceFile.FromPaths(paths);

        if (PngIn(data) is not { } png)
            return [];

        var path = DataFolder.NewTempStem() + ".png";
        File.WriteAllBytes(path, png);
        var pictures = Environment.GetFolderPath(Environment.SpecialFolder.MyPictures);
        var name = Texts.PastedName(DateTime.Now) + ".png";

        return [new SourceFile(path, png.Length, FileKind.Image) { NamePath = Path.Combine(pictures, name) }];
    }

    private static byte[]? PngIn(IDataObject data)
    {
        if (data.GetData(PngFormat) is MemoryStream ready)
            return ready.ToArray();

        if (data.GetData(DataFormats.Bitmap) is not BitmapSource picture)
            return null;

        // Many programs put an empty alpha channel, and the whole picture would turn invisible.
        var opaque = new FormatConvertedBitmap(picture, PixelFormats.Bgr24, null, 0);
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(opaque));
        using var png = new MemoryStream();
        encoder.Save(png);

        return png.ToArray();
    }
}
