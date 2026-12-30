using FileRing.Core;

namespace FileRing.Media;

public enum OperationType
{
    Compress,
    Limit,
    Convert,
    Gif,
    ExtractSound,
    RemoveSound,
    Resize,

    /// <summary>All the pictures and PDFs brought in are put together into one PDF.</summary>
    Merge,

    /// <summary>A new PDF from the chosen pages, rotated as asked.</summary>
    Pages
}

/// <summary>A PDF page that goes into the result.</summary>
/// <param name="Index">The number in the source file, from zero.</param>
/// <param name="Turns">How many quarter turns to add clockwise.</param>
public sealed record PageChoice(int Index, int Turns);

/// <summary>How hard to compress.</summary>
public enum CompressionLevel
{
    Best,
    Small,
    Tiny
}

/// <summary>What to do with a file. Fields the action doesn't need stay empty.</summary>
public sealed record Operation(OperationType Type)
{
    private const string ArgumentStart = "--do=";

    public CompressionLevel Level { get; init; } = CompressionLevel.Small;

    /// <summary>The new short side in pixels, 0: don't change.</summary>
    public int ShortSide { get; init; }

    public int LimitMegabytes { get; init; }

    /// <summary>The percent of the old size to turn a picture into, 0: go by the side.</summary>
    public int Percent { get; init; }

    /// <summary>The new format with the dot: <c>.webm</c>.</summary>
    public string Extension { get; init; } = "";

    public IReadOnlyList<PageChoice> Pages { get; init; } = [];

    /// <summary>The ring and menu send no chosen pages: the window shows them first.</summary>
    public bool NeedsPages => Type == OperationType.Pages && Pages.Count == 0;

    public bool IsCompression => Type is OperationType.Compress or OperationType.Limit;

    /// <summary>The tag in the result name. A new format needs none: its extension shows.</summary>
    public string NameTag => Type switch
    {
        OperationType.Compress when ShortSide > 0 => $"{Texts.TagCompressed} {ShortSide}p",
        OperationType.Compress => Texts.TagCompressed,
        OperationType.Limit => Texts.TagLimit(LimitMegabytes),
        OperationType.RemoveSound => Texts.TagNoSound,
        OperationType.Merge => Texts.TagMerged,
        OperationType.Pages => Texts.TagPages,
        OperationType.Resize when Percent > 0 => $"{Percent}%",
        OperationType.Resize => $"{ShortSide}p",
        _ => ""
    };

    /// <summary>Launch argument: the right-click menu runs the job with it, no window.</summary>
    public string ToArgument() =>
        $"{ArgumentStart}{Type},{Level},{ShortSide},{LimitMegabytes},{Percent},{Extension}";

    /// <summary>Back from <see cref="ToArgument"/>. <c>null</c>: a path, not an action.</summary>
    public static Operation? FromArgument(string argument)
    {
        if (!argument.StartsWith(ArgumentStart, StringComparison.Ordinal))
            return null;

        var parts = argument[ArgumentStart.Length..].Split(',');

        return new Operation(Enum.Parse<OperationType>(parts[0]))
        {
            Level = Enum.Parse<CompressionLevel>(parts[1]),
            ShortSide = int.Parse(parts[2]),
            LimitMegabytes = int.Parse(parts[3]),
            Percent = int.Parse(parts[4]),
            Extension = parts[5]
        };
    }
}
