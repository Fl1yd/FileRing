using FileRing.Media;

namespace FileRing.Tests;

/// <summary>Made-up files for rules that do not need a real file on disk.</summary>
public static class TestFiles
{
    /// <summary>Like a recording of a big screen: 1440p60, 38.9 Mbit/s, 14 seconds.</summary>
    public static MediaInfo LargeClip { get; } = new()
    {
        Seconds = 14,
        Width = 2560,
        Height = 1440,
        FramesPerSecond = 60,
        VideoBitrate = 38_900_000,
        VideoCodec = "h264",
        AudioBitrate = 186_000,
        AudioCodec = "aac",
        AudioTracks = 1
    };

    public static SourceFile Video(string path = @"C:\clips\recording.mp4", MediaInfo? info = null) =>
        new(path, 68_400_000, FileKind.Video) { Info = info ?? LargeClip };

    public static SourceFile Image(string path = @"C:\clips\screenshot.png") =>
        new(path, 4_000_000, FileKind.Image);

    public static SourceFile Document(string path) => new(path, 2_000_000, FileKinds.Of(path)!.Value);

    public static SourceFile Sound(string path = @"C:\clips\song.wav") =>
        new(path, 30_000_000, FileKind.Audio)
        {
            Info = new MediaInfo { Seconds = 180, AudioTracks = 1, AudioCodec = "pcm_s16le" }
        };
}
