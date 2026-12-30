using FileRing.Media;

namespace FileRing.Encoding;

/// <summary>The future file size: the ring shows it before the file is even dropped.</summary>
public static class SizeEstimate
{
    /// <summary>Our WAV is always 16 bit, 44.1 kHz, stereo.</summary>
    private const double WavBytesPerSecond = 44_100 * 2 * 2;

    /// <summary>
    /// <c>null</c> if the size can't be known before doing it: for pictures, GIF and documents it
    /// depends on what is inside. A made-up number is worse than none.
    /// </summary>
    public static double? For(Operation operation, SourceFile file)
    {
        if (!file.IsMedia || file.Info is not { } info)
            return null;

        return file.Kind == FileKind.Audio
            ? ForSound(operation, info)
            : ForVideo(operation, file, info);
    }

    /// <summary>
    /// What all files take together. <c>null</c> if there are none or one of them is unknown.
    /// </summary>
    public static double? Total(Operation operation, IReadOnlyList<SourceFile> files)
    {
        if (files.Count == 0)
            return null;

        var total = 0.0;
        foreach (var file in files)
        {
            if (For(operation, file) is not { } size)
                return null;

            total += size;
        }

        return total;
    }

    private static double ForSound(Operation operation, MediaInfo info)
    {
        if (operation.Type == OperationType.Compress)
            return BytesOf(Bitrate.ForSoundLevel(info, operation.Level), info);

        return operation.Extension == ".wav"
            ? WavBytesPerSecond * info.Seconds
            : BytesOf(Bitrate.BestAudio, info);
    }

    private static double? ForVideo(
        Operation operation,
        SourceFile file,
        MediaInfo info)
    {
        var soundBitrate = Bitrate.ForSoundTrack(info) * info.AudioTracks;

        switch (operation.Type)
        {
            case OperationType.Compress:
                var videoBitrate = Bitrate.ForLevel(info, operation.Level, operation.ShortSide);
                return BytesOf(videoBitrate + soundBitrate, info);

            case OperationType.Limit:
                return Math.Min(file.Size, operation.LimitMegabytes * 1_000_000.0);

            case OperationType.ExtractSound:
                return BytesOf(Bitrate.BestAudio, info);

            case OperationType.RemoveSound:
                return file.Size - BytesOf(info.AudioBitrate, info);

            case OperationType.Convert when Containers.CanCopy(operation.Extension, info):
                return file.Size;

            case OperationType.Convert:
                var convertBitrate = Containers.ConvertBitrate(operation.Extension, info);
                return BytesOf(convertBitrate + soundBitrate, info);

            default:
                return null;
        }
    }

    private static double BytesOf(long bitrate, MediaInfo info) => bitrate * info.Seconds / 8;
}
