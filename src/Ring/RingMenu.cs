using System.Windows.Media;

using FileRing.Core;
using FileRing.Media;

namespace FileRing.Ring;

/// <summary>Builds ring segments for the files brought in. Shows nothing useless.</summary>
public static class RingMenu
{
    private const string GifExtension = ".gif";

    private static readonly int[] SmallerSides = [1080, 720];

    /// <summary>Everything the app does with video: shown in the window with no file.</summary>
    public static RingChoice[] Preview(IEnumerable<int> limits) => ForVideo([], limits, SmallerSides);

    /// <summary>
    /// For the right-click menu: only the extension is known. We show all resolutions but no limits:
    /// without the file size we can't tell which ones it needs.
    /// </summary>
    public static RingChoice[] ForExtension(string extension)
    {
        var file = new SourceFile(extension, size: 0, FileKinds.Of(extension)!.Value);

        return file.Kind == FileKind.Video
            ? ForVideo([file], limits: [], SmallerSides)
            : For([file], limits: []);
    }

    /// <summary>
    /// The order around the circle, first action on top. Compression is always first: it is the point.
    /// </summary>
    public static RingChoice[] For(IReadOnlyList<SourceFile> files, IEnumerable<int> limits) =>
        FileKinds.Common(files) switch
        {
            FileKind.Video => ForVideo(files, limits, SidesFor(files)),
            FileKind.Image => ForImages(files),
            FileKind.Audio => ForSounds(files),
            FileKind.Pdf => ForPdfs(files),
            FileKind.Office => [ToPdf()],
            FileKind.Text => ForTexts(files),
            _ => ForMixed(files)
        };

    /// <summary>At least one file needs the action. With no files we show everything.</summary>
    private static bool IsUseful(IReadOnlyList<SourceFile> files, Func<SourceFile, bool> isNeeded) =>
        files.Count == 0 || files.Any(isNeeded);

    private static RingChoice[] ForVideo(
        IReadOnlyList<SourceFile> files,
        IEnumerable<int> limits,
        int[] sides)
    {
        var choices = new List<RingChoice> { CompressGroup(sides) };

        var limitChoices = LimitChoices(files, limits);
        if (limitChoices.Length > 0)
        {
            var middle = Math.Min(1, limitChoices.Length - 1);
            choices.Add(RingChoice.Group(
                Texts.Limit,
                RingIcons.Limit,
                KeyTone.Cream,
                limitChoices,
                middle
            ));
        }

        var formats = Formats(files, ("MP4", ".mp4"), ("MKV", ".mkv"), ("MOV", ".mov"), ("WebM", ".webm"));
        choices.Add(RingChoice.Group(Texts.Format, RingIcons.Format, KeyTone.Yellow, formats));

        if (IsUseful(files, file => file.Extension != GifExtension))
        {
            var gif = new Operation(OperationType.Gif);
            choices.Add(new RingChoice(Texts.Gif, gif) { Icon = RingIcons.Gif, Tone = KeyTone.Pink });
        }

        if (IsUseful(files, MayHaveSound))
            choices.Add(RingChoice.Group(Texts.Sound, RingIcons.Sound, KeyTone.Blue, SoundChoices()));

        return [.. choices];
    }

    private static RingChoice[] ForImages(IReadOnlyList<SourceFile> files)
    {
        var formats = Formats(files, ("JPEG", ".jpg"), ("PNG", ".png"), ("WebP", ".webp"));
        RingChoice[] sizes =
        [
            new("50%", new Operation(OperationType.Resize) { Percent = 50 }),
            new("1080p", new Operation(OperationType.Resize) { ShortSide = 1080 }),
            new("720p", new Operation(OperationType.Resize) { ShortSide = 720 })
        ];

        return
        [
            CompressGroup([]),
            RingChoice.Group(Texts.Format, RingIcons.Format, KeyTone.Yellow, formats),
            RingChoice.Group(Texts.Size, RingIcons.Size, KeyTone.Cream, sizes, defaultIndex: 1),
            .. MergeFor(files)
        ];
    }

    private static RingChoice[] ForPdfs(IReadOnlyList<SourceFile> files)
    {
        var pictures = Formats(files, ("JPEG", ".jpg"), ("PNG", ".png"));
        var text = new Operation(OperationType.Convert) { Extension = ".txt" };

        return
        [
            CompressGroup([]),
            RingChoice.Group(Texts.Pictures, RingIcons.Picture, KeyTone.Pink, pictures),
            new(Texts.PlainText, text) { Icon = RingIcons.Text, Tone = KeyTone.Blue },
            .. PagesFor(files),
            .. MergeFor(files)
        ];
    }

    private static RingChoice[] ForTexts(IReadOnlyList<SourceFile> files) =>
        WithIcon(
            Formats(files, ("PDF", ".pdf"), ("EPUB", ".epub"), ("TXT", ".txt")),
            RingIcons.Document,
            KeyTone.Yellow
        );

    private static RingChoice ToPdf() =>
        new("PDF", new Operation(OperationType.Convert) { Extension = ".pdf" })
        {
            Icon = RingIcons.Document,
            Tone = KeyTone.Yellow
        };

    /// <summary>A single file has nothing to merge with.</summary>
    private static RingChoice[] MergeFor(IReadOnlyList<SourceFile> files) => files.Count < 2
        ? []
        : [new(Texts.Merge, new Operation(OperationType.Merge)) { Icon = RingIcons.Merge, Tone = KeyTone.Cream }];

    private static RingChoice[] ForSounds(IReadOnlyList<SourceFile> files)
    {
        var formats = Formats(files, ("MP3", ".mp3"), ("M4A", ".m4a"), ("WAV", ".wav"));

        return
        [
            CompressGroup([]),
            RingChoice.Group(Texts.Format, RingIcons.Format, KeyTone.Yellow, formats)
        ];
    }

    /// <summary>Pages are picked in the window, and it only shows them for a single file.</summary>
    private static RingChoice[] PagesFor(IReadOnlyList<SourceFile> files) => files.Count > 1
        ? []
        : [new(Texts.Pages, new Operation(OperationType.Pages)) { Icon = RingIcons.Pages, Tone = KeyTone.Cream }];

    /// <summary>
    /// Mixed files have little in common: documents and books convert to PDF, pictures and PDFs can
    /// also be merged into one, the rest is only compressed, with the levels right in the ring. A video
    /// and a document share nothing, so then this is empty.
    /// </summary>
    private static RingChoice[] ForMixed(IReadOnlyList<SourceFile> files)
    {
        if (files.All(file => file.Kind is FileKind.Office or FileKind.Text))
            return [ToPdf()];

        if (files.Any(file => file.Kind is FileKind.Office or FileKind.Text))
            return [];

        return files.All(file => file.Kind is FileKind.Image or FileKind.Pdf)
            ? [CompressGroup([]), .. MergeFor(files)]
            : WithIcon(Levels([]), RingIcons.Compress, KeyTone.Orange);
    }

    private static RingChoice[] WithIcon(
        RingChoice[] choices,
        Geometry icon,
        KeyTone tone) =>
        [.. choices.Select(choice => choice with { Icon = icon, Tone = tone })];

    private static RingChoice CompressGroup(int[] sides) => RingChoice.Group(
        Texts.Compress,
        RingIcons.Compress,
        KeyTone.Orange,
        Levels(sides),
        defaultIndex: 1
    );

    private static RingChoice[] Levels(int[] sides) =>
    [
        Level(Texts.LevelBest, CompressionLevel.Best, sides),
        Level(Texts.LevelSmall, CompressionLevel.Small, sides),
        Level(Texts.LevelTiny, CompressionLevel.Tiny, sides)
    ];

    /// <summary>Drop on a level: same resolution. Keep moving: pick a smaller one.</summary>
    private static RingChoice Level(
        string label,
        CompressionLevel level,
        int[] sides)
    {
        var operation = new Operation(OperationType.Compress) { Level = level };

        return new RingChoice(label, operation)
        {
            Children = [.. sides.Select(side => new RingChoice($"{side}p", operation with { ShortSide = side }))]
        };
    }

    /// <summary>Resolutions there is room to shrink to. Hidden while ffmpeg reads the file.</summary>
    private static int[] SidesFor(IReadOnlyList<SourceFile> files) =>
        [.. SmallerSides.Where(side => files.Any(file => file.Info?.ShortSide > side))];

    private static RingChoice[] LimitChoices(IReadOnlyList<SourceFile> files, IEnumerable<int> limits) =>
    [
        .. limits
            .Distinct()
            .Order()
            .Where(limit => IsUseful(files, file => file.Size > limit * 1_000_000.0))
            .Select(limit => new RingChoice(
                Texts.LimitLabel(limit),
                new Operation(OperationType.Limit) { LimitMegabytes = limit }
            ))
    ];

    private static RingChoice[] SoundChoices() =>
    [
        new(Texts.SoundToMp3, new Operation(OperationType.ExtractSound)),
        new(Texts.SoundRemove, new Operation(OperationType.RemoveSound))
    ];

    /// <summary>Until the file is read, we assume it has sound: it usually does.</summary>
    private static bool MayHaveSound(SourceFile file) =>
        file.Extension != GifExtension && file.Info is not { AudioTracks: 0 };

    /// <summary>A format all files are already in is not offered.</summary>
    private static RingChoice[] Formats(
        IReadOnlyList<SourceFile> files,
        params (string Label, string Extension)[] formats) =>
    [
        .. formats
            .Where(format => IsUseful(files, file => file.Extension != format.Extension))
            .Select(format => new RingChoice(
                format.Label,
                new Operation(OperationType.Convert) { Extension = format.Extension }
            ))
    ];
}
