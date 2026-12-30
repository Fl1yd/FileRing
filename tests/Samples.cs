using FileRing.Core;
using FileRing.Encoding;
using FileRing.Media;
using FileRing.Tests;

using ImageMagick;

[assembly: AssemblyFixture(typeof(Samples))]

namespace FileRing.Tests;

/// <summary>
/// Files for the tests. They are drawn once before all tests: there is no point in keeping our own
/// videos and photos in the project, and other people's are not allowed. The main ones have Russian
/// names on purpose: ffmpeg and ImageMagick have to open such paths too.
/// </summary>
public sealed class Samples : IAsyncLifetime
{
    private static readonly string Folder = Path.Combine(DataFolder.Root, "samples");

    /// <summary>720p60, 4 seconds, two sound tracks: like a screen recording with a microphone.</summary>
    public string Video { get; } = Path.Combine(Folder, "запись экрана.mp4");

    public string SilentVideo { get; } = Path.Combine(Folder, "silent.mp4");

    public string Sound { get; } = Path.Combine(Folder, "звук.wav");

    public string Photo { get; } = Path.Combine(Folder, "снимок.png");

    public string TransparentPicture { get; } = Path.Combine(Folder, "sticker.png");

    /// <summary>Lies on its side, with the rotation stored separately, as a phone does it.</summary>
    public string RotatedPhoto { get; } = Path.Combine(Folder, "from phone.jpg");

    /// <summary>Called a video, but there is garbage inside.</summary>
    public string BrokenVideo { get; } = Path.Combine(Folder, "broken.mp4");

    public async ValueTask InitializeAsync()
    {
        DataFolder.Prepare();
        if (Directory.Exists(Folder))
            Directory.Delete(Folder, recursive: true);

        Directory.CreateDirectory(Folder);

        await DrawVideos();
        DrawPictures();
        await File.WriteAllTextAsync(BrokenVideo, "this is not a video");
    }

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    /// <summary>A file as the app will see it, with its contents already read.</summary>
    public static async Task<SourceFile> Open(string path)
    {
        var file = SourceFile.FromPaths([path]).Single();
        if (file.IsMedia)
            file.Info = await Ffmpeg.Probe(path);

        return file;
    }

    private async Task DrawVideos()
    {
        await RunFfmpeg(
            "-f", "lavfi", "-i", "testsrc2=s=1280x720:r=60:d=4,noise=alls=20:allf=t",
            "-f", "lavfi", "-i", "sine=f=440:d=4",
            "-f", "lavfi", "-i", "sine=f=880:d=4",
            "-map", "0:v", "-map", "1:a", "-map", "2:a",
            "-c:v", "libx264", "-preset", "ultrafast", "-b:v", "20M", "-pix_fmt", "yuv420p",
            "-c:a", "aac", "-b:a", "128k", Video
        );
        await RunFfmpeg("-i", Video, "-map", "0:v:0", "-c", "copy", SilentVideo);
        await RunFfmpeg("-f", "lavfi", "-i", "sine=f=440:d=4", "-ac", "2", Sound);
    }

    private void DrawPictures()
    {
        using var photo = new MagickImage("plasma:fractal", 1600, 1200);
        photo.Write(Photo);

        var exif = new ExifProfile();
        exif.SetValue(ExifTag.Orientation, (ushort)Orientation.RightTop);
        photo.SetProfile(exif);
        photo.Orientation = Orientation.RightTop;
        photo.Quality = 97;
        photo.Write(RotatedPhoto);

        using var sticker = new MagickImage("plasma:fractal", 800, 800);
        using var hole = new MagickImage(MagickColors.Transparent, 300, 300);
        sticker.Alpha(AlphaAction.Set);
        sticker.Composite(hole, 100, 100, CompositeOperator.Copy);
        sticker.Write(TransparentPicture);
    }

    private static async Task RunFfmpeg(params string[] arguments)
    {
        var result = await Ffmpeg.Execute(arguments);
        Assert.True(result.ExitCode == 0, result.Output);
    }
}
