using FileRing.Core;
using FileRing.Encoding;
using FileRing.Media;

namespace FileRing.Jobs;

/// <summary>
/// Reads files while the user is still choosing: the preview picture and what sizes are computed
/// from. The ring and the window open at once and fill in as reading goes.
/// </summary>
public static class FileReader
{
    /// <summary>Calls <paramref name="changed"/> after every part read.</summary>
    public static void Read(IReadOnlyList<SourceFile> files, Action changed)
    {
        foreach (var file in files.Where(file => file.IsMedia))
            ReadInfo(file, changed);

        if (files.Count > 0)
            ReadPicture(files[0], changed);
    }

    /// <summary>The picture is decoration. On failure it stays dark, the job will tell.</summary>
    public static async Task LoadPicture(SourceFile file)
    {
        if (file.Picture is not null)
            return;

        try
        {
            file.Picture = await Task.Run(() => Thumbnails.Load(file));
        }
        catch (Exception error)
        {
            Log.Write($"{file.Path}: no picture, {error.Message}");
        }
    }

    /// <summary>
    /// A failed read: choosing works without sizes, and the error goes to the log. Off the window
    /// thread: Windows starts a cold ffmpeg slowly, and the ring would freeze halfway.
    /// </summary>
    private static async void ReadInfo(SourceFile file, Action changed)
    {
        file.Info = await Task.Run(() => Ffmpeg.Probe(file.Path));
        changed();
    }

    private static async void ReadPicture(SourceFile file, Action changed)
    {
        await LoadPicture(file);
        changed();
    }
}
