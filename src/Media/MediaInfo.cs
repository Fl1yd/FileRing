namespace FileRing.Media;

/// <summary>What is inside a video or audio. Bitrates in bits/s, 0: ffmpeg gave none.</summary>
public sealed record MediaInfo
{
    public required double Seconds { get; init; }

    public int Width { get; init; }

    public int Height { get; init; }

    public double FramesPerSecond { get; init; }

    public long VideoBitrate { get; init; }

    public string VideoCodec { get; init; } = "";

    /// <summary>The sum over all tracks.</summary>
    public long AudioBitrate { get; init; }

    /// <summary>The first track's codec: within one file they are usually the same.</summary>
    public string AudioCodec { get; init; } = "";

    /// <summary>Screen recordings often hold two tracks: computer sound and microphone.</summary>
    public int AudioTracks { get; init; }

    public bool HasVideo => Width > 0;

    /// <summary>"1080p" is counted by it: for a vertical video it is the width.</summary>
    public int ShortSide => Math.Min(Width, Height);
}
