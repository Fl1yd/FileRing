using System.Windows.Media;

namespace FileRing.Media;

/// <summary>A file the user brought. It never changes, the result is put next to it.</summary>
public sealed class SourceFile(
    string path,
    long size,
    FileKind kind)
{
    public string Path { get; } = path;

    /// <summary>
    /// Next to what and under which name the result goes. Differs from <see cref="Path"/> only for
    /// a pasted picture: it lies in the temporary folder, where the result doesn't belong.
    /// </summary>
    public string NamePath { get; init; } = path;

    public long Size { get; } = size;

    public FileKind Kind { get; } = kind;

    public string Extension { get; } = FileKinds.ExtensionOf(path);

    /// <summary>Video or audio: ffmpeg reads and remakes these.</summary>
    public bool IsMedia => Kind is FileKind.Video or FileKind.Audio;

    /// <summary>
    /// What is inside a video or audio. Arrives a bit after the file: ffmpeg reads it with the ring
    /// already open, so as not to delay the ring.
    /// </summary>
    public MediaInfo? Info { get; set; }

    /// <summary>A video frame, the picture or a PDF's first page. Comes later, if ever.</summary>
    public ImageSource? Picture { get; set; }

    /// <summary>Silently skips folders and unknown files: if none remain, the ring says.</summary>
    public static List<SourceFile> FromPaths(IEnumerable<string> paths)
    {
        var files = new List<SourceFile>();
        foreach (var path in paths)
        {
            var file = new FileInfo(path);
            if (FileKinds.Of(path) is { } kind && file.Exists)
                files.Add(new SourceFile(file.FullName, file.Length, kind));
        }

        return files;
    }
}
