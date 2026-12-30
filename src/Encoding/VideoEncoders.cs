namespace FileRing.Encoding;

/// <summary>What encodes video: the processor or the video card.</summary>
public static class VideoEncoders
{
    public const string Processor = "libx264";

    /// <summary>NVIDIA, AMD, Intel: the same H.264 that opens everywhere.</summary>
    private static readonly string[] VideoCards = ["h264_nvenc", "h264_amf", "h264_qsv"];

    private static Task<string>? _videoCard;

    /// <summary>
    /// This computer's video card encoder, or the processor if none started. Searched for once per
    /// app run.
    /// </summary>
    public static Task<string> FindVideoCard() => _videoCard ??= TryVideoCards();

    public static string[] Arguments(string encoder, long bitrate)
    {
        string[] quality = encoder switch
        {
            "h264_nvenc" => ["-preset", "p6", "-rc", "vbr"],
            "h264_amf" => ["-quality", "quality", "-rc", "vbr_peak"],
            "h264_qsv" => ["-preset", "slower"],
            // Without ratetol short clips come out a fifth under the promise and lose quality.
            _ => ["-preset", "medium", "-x264-params", "ratetol=0.1"]
        };
        var pixels = encoder == "h264_qsv" ? "nv12" : "yuv420p";

        return
        [
            "-c:v", encoder, .. quality,
            "-pix_fmt", pixels,
            "-b:v", $"{bitrate}",
            "-maxrate", $"{bitrate * 3 / 2}",
            "-bufsize", $"{bitrate * 2}"
        ];
    }

    /// <summary>VP9 for WebM. Speed 5: looks almost like full quality, far shorter wait.</summary>
    public static string[] Vp9Arguments(long bitrate) =>
    [
        "-c:v", "libvpx-vp9",
        "-b:v", $"{bitrate}",
        "-deadline", "good",
        "-cpu-used", "5",
        "-row-mt", "1",
        "-tile-columns", "2",
        "-pix_fmt", "yuv420p"
    ];

    /// <summary>
    /// Tries to encode a few black frames: ffmpeg knows all encoders, even if the computer lacks
    /// the video card for them.
    /// </summary>
    private static async Task<string> TryVideoCards()
    {
        foreach (var encoder in VideoCards)
        {
            string[] trial =
            [
                "-f", "lavfi", "-i", "color=s=640x360:d=0.2",
                "-c:v", encoder, "-f", "null", "-"
            ];
            var result = await Ffmpeg.Execute(trial);

            if (result.ExitCode == 0)
                return encoder;
        }

        return Processor;
    }
}
