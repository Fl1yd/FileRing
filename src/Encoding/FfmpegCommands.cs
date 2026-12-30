using FileRing.Media;

namespace FileRing.Encoding;

/// <summary>
/// Arguments for ffmpeg. The answer: a list of launches in order, usually one. <see cref="Ffmpeg"/>
/// does the launching, here are only the rules, so they are easy to test.
/// </summary>
public static class FfmpegCommands
{
    /// <summary>GIF frame rate and width: more swells it by tens of megabytes.</summary>
    private const string GifShape = "fps=15,scale='min(640,iw)':-2:flags=lanczos";

    /// <summary>All audio tracks, if any: screen recordings keep the mic in the second.</summary>
    private static readonly string[] AllTracks = ["-map", "0:v:0", "-map", "0:a?"];

    private static readonly string[] CopyTracks = ["-c", "copy"];

    /// <summary>Index at the file start: a messenger plays the video before it downloads.</summary>
    private static readonly string[] FastStart = ["-movflags", "+faststart"];

    public static List<string[]> For(
        Operation operation,
        SourceFile file,
        string output,
        string encoder,
        string tempStem)
    {
        if (file.Kind == FileKind.Audio)
            return [ConvertSound(operation, file, output)];

        return operation.Type switch
        {
            OperationType.ExtractSound => [ExtractSound(file, output)],
            OperationType.RemoveSound => [RemoveSound(file, output)],
            OperationType.Gif => MakeGif(file, output, tempStem),
            OperationType.Convert => [ConvertVideo(operation, file, output, encoder)],
            _ => [CompressVideo(operation, file, output, encoder)]
        };
    }

    /// <summary>
    /// An exact size in two passes: the first studies the video, the second hands out bits. A video
    /// card misses the size, so this is always the processor.
    /// </summary>
    public static List<string[]> ForLimit(
        SourceFile file,
        string output,
        string tempStem,
        LimitPlan plan)
    {
        string[] video =
        [
            .. Scale(file.Info!, plan.ShortSide),
            "-c:v", VideoEncoders.Processor,
            "-preset", "medium",
            "-pix_fmt", "yuv420p",
            "-b:v", $"{plan.VideoBitrate}",
            "-passlogfile", tempStem
        ];

        return
        [
            ["-i", file.Path, "-map", "0:v:0", .. video, "-pass", "1", "-an", "-f", "null", "-"],
            [
                "-i", file.Path, .. AllTracks, .. video, "-pass", "2",
                .. Aac(plan.AudioBitratePerTrack), .. FastStart, output
            ]
        ];
    }

    private static string[] CompressVideo(
        Operation operation,
        SourceFile file,
        string output,
        string encoder)
    {
        var info = file.Info!;
        var bitrate = Bitrate.ForLevel(info, operation.Level, operation.ShortSide);

        return
        [
            "-i", file.Path, .. AllTracks,
            .. Scale(info, operation.ShortSide),
            .. VideoEncoders.Arguments(encoder, bitrate),
            .. Aac(Bitrate.ForSoundTrack(info)),
            .. FastStart, output
        ];
    }

    /// <summary>Suitable tracks are only moved over, the rest is encoded anew.</summary>
    private static string[] ConvertVideo(
        Operation operation,
        SourceFile file,
        string output,
        string encoder)
    {
        var info = file.Info!;
        string[] input = ["-i", file.Path, .. AllTracks];
        string[] ending = operation.Extension is ".mp4" or ".mov" ? [.. FastStart, output] : [output];

        if (Containers.CanCopy(operation.Extension, info))
            return [.. input, .. CopyTracks, .. ending];

        var bitrate = Containers.ConvertBitrate(operation.Extension, info);
        if (operation.Extension == ".webm")
            return [.. input, .. VideoEncoders.Vp9Arguments(bitrate), .. Opus(), .. ending];

        return
        [
            .. input,
            .. Scale(info, 0),
            .. VideoEncoders.Arguments(encoder, bitrate),
            .. Aac(Bitrate.BestAudio),
            .. ending
        ];
    }

    /// <summary>
    /// GIF holds only 256 colors: first the best ones for this video are picked, then the frames
    /// are drawn. The palette is in a file, or ffmpeg would keep the whole video in memory.
    /// </summary>
    private static List<string[]> MakeGif(
        SourceFile file,
        string output,
        string tempStem)
    {
        var palette = tempStem + ".png";
        var drawing = $"[0:v:0]{GifShape}[frames];"
            + "[frames][1:v]paletteuse=dither=bayer:bayer_scale=4:diff_mode=rectangle";

        return
        [
            [
                "-i", file.Path, "-map", "0:v:0",
                "-vf", $"{GifShape},palettegen=stats_mode=diff",
                "-update", "1", palette
            ],
            ["-i", file.Path, "-i", palette, "-filter_complex", drawing, output]
        ];
    }

    private static string[] ExtractSound(SourceFile file, string output) =>
        ["-i", file.Path, "-map", "0:a:0", "-vn", .. Mp3(Bitrate.BestAudio), output];

    private static string[] RemoveSound(SourceFile file, string output) =>
        ["-i", file.Path, "-map", "0:v:0", .. CopyTracks, output];

    private static string[] ConvertSound(
        Operation operation,
        SourceFile file,
        string output)
    {
        var isCompression = operation.Type == OperationType.Compress;
        var bitrate = isCompression
            ? Bitrate.ForSoundLevel(file.Info!, operation.Level)
            : Bitrate.BestAudio;

        string[] codec = FileKinds.ExtensionOf(output) switch
        {
            ".mp3" => Mp3(bitrate),
            ".m4a" => Aac(bitrate),
            _ => ["-c:a", "pcm_s16le", "-ar", "44100", "-ac", "2"]
        };

        return ["-i", file.Path, "-map", "0:a:0", "-vn", .. codec, output];
    }

    /// <summary>
    /// Shrinks the short side: for a vertical video it is the width. H.264 can't do odd sides, so
    /// such a frame is cropped by a pixel even when the size doesn't change.
    /// </summary>
    private static string[] Scale(MediaInfo info, int shortSide)
    {
        if (shortSide > 0 && shortSide < info.ShortSide)
        {
            var width = $"'if(gt(iw,ih),-2,{shortSide})'";
            var height = $"'if(gt(iw,ih),{shortSide},-2)'";
            return ["-vf", $"scale={width}:{height}:flags=lanczos"];
        }

        var isOdd = info.Width % 2 == 1 || info.Height % 2 == 1;

        return isOdd ? ["-vf", "crop=trunc(iw/2)*2:trunc(ih/2)*2"] : [];
    }

    private static string[] Mp3(long bitrate) => ["-c:a", "libmp3lame", "-b:a", $"{bitrate}"];

    private static string[] Aac(long bitrate) => ["-c:a", "aac", "-b:a", $"{bitrate}"];

    private static string[] Opus() => ["-c:a", "libopus", "-b:a", $"{Bitrate.Audio}"];
}
