using FileRing.Media;

namespace FileRing.Encoding;

/// <summary>What can go into which container, and what file comes out.</summary>
public static class Containers
{
    private sealed record Codecs(string[] Video, string[] Audio);

    /// <summary>MKV is not in the table: it takes everything.</summary>
    private static readonly Dictionary<string, Codecs> Supported = new()
    {
        [".mp4"] = new Codecs(
            ["h264", "hevc", "av1", "mpeg4", "vp9"],
            ["aac", "mp3", "ac3", "eac3", "alac", "opus"]
        ),
        [".mov"] = new Codecs(
            ["h264", "hevc", "mpeg4", "prores", "mjpeg"],
            ["aac", "mp3", "ac3", "alac", "pcm_s16le", "pcm_s24le"]
        ),
        [".webm"] = new Codecs(
            ["vp8", "vp9", "av1"],
            ["opus", "vorbis"]
        )
    };

    /// <summary>The tracks can move over as they are: instantly, with no quality loss.</summary>
    public static bool CanCopy(string extension, MediaInfo info)
    {
        if (!Supported.TryGetValue(extension, out var codecs))
            return true;

        var isSoundFine = info.AudioTracks == 0 || codecs.Audio.Contains(info.AudioCodec);

        return isSoundFine && codecs.Video.Contains(info.VideoCodec);
    }

    /// <summary>
    /// Changing the format must not visibly spoil the picture, so the bitrate is generous. VP9 in
    /// WebM is leaner than H.264 and needs less.
    /// </summary>
    public static long ConvertBitrate(string extension, MediaInfo info)
    {
        var level = extension == ".webm" ? CompressionLevel.Small : CompressionLevel.Best;

        return Bitrate.ForLevel(info, level);
    }

    /// <summary>The result's extension. Compressed video is always MP4: opens everywhere.</summary>
    public static string ResultExtension(Operation operation, SourceFile file) => operation.Type switch
    {
        OperationType.Compress when file.Kind == FileKind.Audio => ".mp3",
        OperationType.Compress or OperationType.Limit => ".mp4",
        OperationType.ExtractSound => ".mp3",
        OperationType.Gif => ".gif",
        OperationType.RemoveSound => file.Extension,
        _ => operation.Extension
    };
}
