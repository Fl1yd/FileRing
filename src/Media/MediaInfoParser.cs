using System.Globalization;
using System.Text.RegularExpressions;

namespace FileRing.Media;

/// <summary>
/// Parses what <c>ffmpeg -i</c> says about a file. A separate ffprobe would answer more
/// conveniently, but it weighs another 168 MB, and we need five numbers from it.
/// </summary>
public static partial class MediaInfoParser
{
    private const double DefaultFramesPerSecond = 30;

    /// <summary><c>null</c> if ffmpeg found neither video nor audio in the file.</summary>
    public static MediaInfo? Parse(string output, long fileSize)
    {
        var duration = DurationPattern().Match(output);
        if (!duration.Success)
            return null;

        var info = new MediaInfo { Seconds = SecondsOf(duration) };
        foreach (Match stream in StreamPattern().Matches(output))
        {
            info = stream.Groups["type"].Value == "Audio"
                ? WithAudio(info, stream)
                : WithVideo(info, stream);
        }

        return WithGuessedBitrate(info, fileSize);
    }

    private static MediaInfo WithAudio(MediaInfo info, Match stream) => info with
    {
        AudioTracks = info.AudioTracks + 1,
        AudioBitrate = info.AudioBitrate + BitrateOf(stream.Value),
        AudioCodec = info.AudioTracks == 0 ? stream.Groups["codec"].Value : info.AudioCodec
    };

    /// <summary>Takes the first video track. To ffmpeg cover art is video too, skip it.</summary>
    private static MediaInfo WithVideo(MediaInfo info, Match stream)
    {
        var line = stream.Value;
        var frame = FramePattern().Match(line);
        if (info.HasVideo || !frame.Success || line.Contains("attached pic"))
            return info;

        var rate = FrameRatePattern().Match(line);

        return info with
        {
            Width = int.Parse(frame.Groups["width"].Value),
            Height = int.Parse(frame.Groups["height"].Value),
            VideoCodec = stream.Groups["codec"].Value,
            VideoBitrate = BitrateOf(line),
            FramesPerSecond = rate.Success ? NumberOf(rate.Groups["rate"]) : DefaultFramesPerSecond
        };
    }

    /// <summary>MKV and WebM store no track bitrate: we get it from file size and length.</summary>
    private static MediaInfo WithGuessedBitrate(MediaInfo info, long fileSize)
    {
        if (!info.HasVideo || info.VideoBitrate > 0 || info.Seconds <= 0)
            return info;

        var totalBitrate = (long)(fileSize * 8 / info.Seconds);

        return info with { VideoBitrate = Math.Max(0, totalBitrate - info.AudioBitrate) };
    }

    private static double SecondsOf(Match duration)
    {
        var hours = NumberOf(duration.Groups["hours"]);
        var minutes = NumberOf(duration.Groups["minutes"]);

        return hours * 3600 + minutes * 60 + NumberOf(duration.Groups["seconds"]);
    }

    private static long BitrateOf(string line)
    {
        var bitrate = BitratePattern().Match(line);

        return bitrate.Success ? (long)NumberOf(bitrate.Groups["kilobits"]) * 1000 : 0;
    }

    private static double NumberOf(Group group) =>
        double.Parse(group.Value, CultureInfo.InvariantCulture);

    [GeneratedRegex(@"Duration: (?<hours>\d+):(?<minutes>\d+):(?<seconds>[\d.]+)")]
    private static partial Regex DurationPattern();

    [GeneratedRegex(@"Stream #0:.*?: (?<type>Video|Audio): (?<codec>\w+).*")]
    private static partial Regex StreamPattern();

    [GeneratedRegex(@", (?<width>\d{2,5})x(?<height>\d{2,5})")]
    private static partial Regex FramePattern();

    [GeneratedRegex(@", (?<rate>[\d.]+) fps")]
    private static partial Regex FrameRatePattern();

    [GeneratedRegex(@", (?<kilobits>\d+) kb/s")]
    private static partial Regex BitratePattern();
}
