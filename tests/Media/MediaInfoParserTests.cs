using FileRing.Media;

namespace FileRing.Tests.Media;

public class MediaInfoParserTests
{
    private const string ScreenRecording =
        """
        Input #0, mov,mp4,m4a,3gp,3g2,mj2, from 'clip.mp4':
          Duration: 00:01:14.05, start: 0.000000, bitrate: 39127 kb/s
          Stream #0:0[0x1](und): Video: h264 (High) (avc1 / 0x31637661), yuv420p(tv, bt709), 2560x1440 [SAR 1:1 DAR 16:9], 38934 kb/s, 59.94 fps, 60 tbr, 90k tbn (default)
          Stream #0:1[0x2](und): Audio: aac (LC) (mp4a / 0x6134706D), 48000 Hz, stereo, fltp, 186 kb/s (default)
          Stream #0:2[0x3](und): Audio: aac (LC) (mp4a / 0x6134706D), 48000 Hz, stereo, fltp, 100 kb/s
        """;

    private const string SongWithCover =
        """
          Duration: 00:03:00.00, start: 0.000000, bitrate: 320 kb/s
          Stream #0:0: Audio: mp3 (mp3float), 44100 Hz, stereo, fltp, 320 kb/s
          Stream #0:1: Video: mjpeg (Baseline), yuvj420p(pc), 600x600 [SAR 1:1 DAR 1:1], 90k tbr, 90k tbn (attached pic)
        """;

    private const string Webm =
        """
          Duration: 00:00:10.00, start: 0.000000, bitrate: 8000 kb/s
          Stream #0:0: Video: vp9 (Profile 0), yuv420p(tv), 1920x1080, SAR 1:1 DAR 16:9, 30 fps, 30 tbr
          Stream #0:1: Audio: opus, 48000 Hz, stereo, fltp
        """;

    /// <summary>The bitrate comes from these numbers: a mistake would spoil every compression.</summary>
    [Fact]
    public void Reads_everything_from_a_screen_recording()
    {
        var info = MediaInfoParser.Parse(ScreenRecording, fileSize: 1)!;

        Assert.Equal(74.05, info.Seconds, precision: 3);
        Assert.Equal((2560, 1440), (info.Width, info.Height));
        Assert.Equal(59.94, info.FramesPerSecond);
        Assert.Equal(38_934_000, info.VideoBitrate);
        Assert.Equal("h264", info.VideoCodec);
        Assert.Equal("aac", info.AudioCodec);
    }

    /// <summary>A lost second track means the microphone is gone from the result.</summary>
    [Fact]
    public void Counts_every_sound_track()
    {
        var info = MediaInfoParser.Parse(ScreenRecording, fileSize: 1)!;

        Assert.Equal(2, info.AudioTracks);
        Assert.Equal(286_000, info.AudioBitrate);
    }

    /// <summary>To ffmpeg a cover is video too, and a song would look like a 600×600 clip.</summary>
    [Fact]
    public void Song_cover_is_not_a_video()
    {
        var info = MediaInfoParser.Parse(SongWithCover, fileSize: 1)!;

        Assert.False(info.HasVideo);
    }

    /// <summary>A zero bitrate would lose the ceiling, and compression would bloat WebM.</summary>
    [Fact]
    public void Missing_bitrate_is_counted_from_file_size()
    {
        var info = MediaInfoParser.Parse(Webm, fileSize: 10_000_000)!;

        Assert.Equal(8_000_000, info.VideoBitrate);
    }

    [Fact]
    public void Unreadable_file_has_no_info() =>
        Assert.Null(MediaInfoParser.Parse("Invalid data found when processing input", fileSize: 1));
}
