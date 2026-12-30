namespace FileRing.Media;

/// <summary>What kind of file. It decides which actions the ring shows.</summary>
public enum FileKind
{
    Video,
    Image,
    Audio,
    Pdf,

    /// <summary>Word, Excel and PowerPoint files: only Office itself opens them.</summary>
    Office,

    /// <summary>Books, notes and web pages: text with pictures inside.</summary>
    Text,

    /// <summary>Different kinds at once: only what suits all of them is offered.</summary>
    Mixed
}

/// <summary>The extensions the app can work with.</summary>
public static class FileKinds
{
    /// <summary>GIF is here too: it's really a silent video, and people make MP4 from it.</summary>
    public static readonly string[] VideoExtensions =
    [
        ".mp4", ".mkv", ".mov", ".webm", ".avi", ".wmv", ".flv", ".m4v",
        ".ts", ".mts", ".m2ts", ".mpg", ".mpeg", ".3gp", ".gif"
    ];

    private static readonly string[] ImageExtensions =
    [
        ".png", ".jpg", ".jpeg", ".webp", ".heic", ".heif", ".avif", ".bmp", ".tif", ".tiff"
    ];

    private static readonly string[] AudioExtensions =
    [
        ".mp3", ".wav", ".m4a", ".ogg", ".opus", ".flac", ".aac", ".wma"
    ];

    private static readonly string[] OfficeExtensions =
    [
        ".docx", ".doc", ".rtf", ".odt", ".xlsx", ".xls", ".ods", ".pptx", ".ppt", ".odp"
    ];

    private static readonly string[] TextExtensions =
    [
        ".epub", ".fb2", ".txt", ".md", ".html", ".htm"
    ];

    private const string PdfExtension = ".pdf";

    /// <summary>What can be compressed.</summary>
    public static IEnumerable<string> CompressibleExtensions =>
        [.. VideoExtensions, .. ImageExtensions, .. AudioExtensions, PdfExtension];

    public static IEnumerable<string> AllExtensions =>
        [.. CompressibleExtensions, .. OfficeExtensions, .. TextExtensions];

    /// <summary><c>null</c> if the app can't handle such a file.</summary>
    public static FileKind? Of(string path)
    {
        var extension = ExtensionOf(path);

        if (VideoExtensions.Contains(extension))
            return FileKind.Video;

        if (ImageExtensions.Contains(extension))
            return FileKind.Image;

        if (AudioExtensions.Contains(extension))
            return FileKind.Audio;

        if (OfficeExtensions.Contains(extension))
            return FileKind.Office;

        if (TextExtensions.Contains(extension))
            return FileKind.Text;

        return extension == PdfExtension ? FileKind.Pdf : null;
    }

    public static FileKind Common(IReadOnlyList<SourceFile> files)
    {
        var firstKind = files[0].Kind;

        return files.All(file => file.Kind == firstKind) ? firstKind : FileKind.Mixed;
    }

    /// <summary>Lowercase extension: a camera's <c>.MP4</c> and <c>.mp4</c> are the same.</summary>
    public static string ExtensionOf(string path) => Path.GetExtension(path).ToLowerInvariant();
}
