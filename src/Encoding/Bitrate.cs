using FileRing.Media;

namespace FileRing.Encoding;

/// <summary>How many bits video and audio get so that the file fits the limit.</summary>
public sealed record LimitPlan(
    long VideoBitrate,
    long AudioBitratePerTrack,
    int ShortSide);

/// <summary>Bitrates for compression. They decide the file size, not the resolution.</summary>
public static class Bitrate
{
    /// <summary>At 128 kbit/s you can't tell speech or music from the original by ear.</summary>
    public const long Audio = 128_000;

    public const long BestAudio = 192_000;

    /// <summary>The eye barely sees above 60 frames, not worth paying size for them.</summary>
    private const double MaxCountedFrames = 60;

    /// <summary>Already compressed video would only swell at a higher bitrate.</summary>
    private const double MaxShareOfSource = 0.7;

    private const long MinVideo = 50_000;

    /// <summary>Fewer bits per pixel make the picture mush: better lower the resolution.</summary>
    private const double ReadableBitsPerPixel = 0.018;

    /// <summary>A reserve for MP4 overhead and encoder misses.</summary>
    private const double LimitReserve = 0.97;

    private const long MinVideoUnderLimit = 60_000;

    private static readonly int[] ShortSides = [1080, 720, 480, 360];
    private static readonly long[] AudioSteps = [Audio, 64_000, 32_000];

    /// <summary>
    /// MP3 comes only with these bitrates. The encoder would round any other number itself, and the
    /// promised size wouldn't match.
    /// </summary>
    private static readonly long[] Mp3Bitrates =
    [
        192_000, 160_000, 128_000, 112_000, 96_000, 80_000, 64_000, 56_000, 48_000, 40_000, 32_000
    ];

    /// <summary>
    /// Video bitrate grows with frame size and rate, so a level looks the same at 720p and
    /// at 1440p. "Small" is tuned to the website the app replaces: 9.9 Mbit/s at 1440p60.
    /// </summary>
    public static long ForLevel(
        MediaInfo info,
        CompressionLevel level,
        int shortSide = 0)
    {
        var bitrate = PixelsPerSecond(info, shortSide) * BitsPerPixel(level);
        if (info.VideoBitrate > 0)
            bitrate = Math.Min(bitrate, info.VideoBitrate * MaxShareOfSource);

        return (long)Math.Max(bitrate, MinVideo);
    }

    /// <summary>
    /// Splits the limit between video and audio. Audio is squeezed first, then resolution.
    /// <c>null</c>: this video won't fit into such a size in any form.
    /// </summary>
    public static LimitPlan? ForLimit(MediaInfo info, double limitBytes)
    {
        var totalBitrate = limitBytes * 8 * LimitReserve / info.Seconds;

        foreach (var perTrack in AudioSteps)
        {
            var audioBitrate = perTrack * info.AudioTracks;
            var videoBitrate = (long)(totalBitrate - audioBitrate);

            if (videoBitrate >= Math.Max(MinVideoUnderLimit, audioBitrate))
                return new LimitPlan(videoBitrate, perTrack, ReadableSide(info, videoBitrate));
        }

        return null;
    }

    /// <summary>One track's bitrate when compressing: no more than it was.</summary>
    public static long ForSoundTrack(MediaInfo info)
    {
        if (info.AudioTracks == 0 || info.AudioBitrate == 0)
            return Audio;

        return Math.Min(Audio, info.AudioBitrate / info.AudioTracks);
    }

    /// <summary>
    /// The MP3 bitrate for compressing audio alone. Compressed audio gets a share of the old one,
    /// or the file would grow, and each level has its own share, or all three would give the same.
    /// </summary>
    public static long ForSoundLevel(MediaInfo info, CompressionLevel level)
    {
        var (bitrate, shareOfSource) = level switch
        {
            CompressionLevel.Best => (BestAudio, 0.85),
            CompressionLevel.Small => (Audio, 0.7),
            _ => (96_000, 0.5)
        };
        if (info.AudioBitrate > 0)
            bitrate = Math.Min(bitrate, (long)(info.AudioBitrate * shareOfSource));

        return Mp3Bitrates.FirstOrDefault(step => step <= bitrate, Mp3Bitrates[^1]);
    }

    private static double BitsPerPixel(CompressionLevel level) => level switch
    {
        CompressionLevel.Best => 0.08,
        CompressionLevel.Small => 0.045,
        _ => 0.021
    };

    /// <summary>The largest resolution the bits suffice for. 0: it can stay as it is.</summary>
    private static int ReadableSide(MediaInfo info, long videoBitrate)
    {
        bool IsEnoughFor(int shortSide) =>
            videoBitrate >= PixelsPerSecond(info, shortSide) * ReadableBitsPerPixel;

        if (IsEnoughFor(0))
            return 0;

        var smallerSides = ShortSides.Where(side => side < info.ShortSide).ToArray();

        return smallerSides.FirstOrDefault(IsEnoughFor, smallerSides.LastOrDefault());
    }

    private static double PixelsPerSecond(MediaInfo info, int shortSide)
    {
        var isSmaller = shortSide > 0 && shortSide < info.ShortSide;
        var scale = isSmaller ? (double)shortSide / info.ShortSide : 1;
        var pixels = info.Width * scale * info.Height * scale;

        return pixels * Math.Min(info.FramesPerSecond, MaxCountedFrames);
    }
}
