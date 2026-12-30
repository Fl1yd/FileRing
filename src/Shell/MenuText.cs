using FileRing.Core;
using FileRing.Encoding;
using FileRing.Media;
using FileRing.Ring;

namespace FileRing.Shell;

/// <summary>
/// Right-click menu items in the <see cref="MenuProtocol"/> format. The actions are the same as in
/// the ring and start at once, and the last item opens the file in the window.
/// </summary>
public static class MenuText
{
    /// <summary>
    /// More video and audio can't be read quickly, and the menu won't wait: it shows no sizes.
    /// </summary>
    private const int MaxMediaFiles = 8;

    private static readonly string SavedFolder =
        Path.Combine(AppContext.BaseDirectory, MenuProtocol.SavedFolder);

    /// <summary>Saves menus without sizes: they are shown when the app is closed.</summary>
    public static void Save()
    {
        Directory.CreateDirectory(SavedFolder);
        foreach (var extension in FileKinds.AllExtensions)
            File.WriteAllLines(Path.Combine(SavedFolder, $"{extension}.txt"), ForExtension(extension));
    }

    public static List<string> ForExtension(string extension) =>
        LinesFor(RingMenu.ForExtension(extension), files: []);

    /// <summary>A menu with sizes. Empty: too many files, the saved one will do.</summary>
    public static async Task<List<string>> ForPaths(IEnumerable<string> paths)
    {
        var files = SourceFile.FromPaths(paths);
        var mediaFiles = files.Where(file => file.IsMedia).ToList();
        if (files.Count == 0 || mediaFiles.Count > MaxMediaFiles)
            return [];

        await Task.WhenAll(mediaFiles.Select(ReadInfo));

        return LinesFor(RingMenu.For(files, limits: []), files);
    }

    private static async Task ReadInfo(SourceFile file) => file.Info = await Ffmpeg.Probe(file.Path);

    private static List<string> LinesFor(RingChoice[] actions, IReadOnlyList<SourceFile> files)
    {
        var lines = new List<string>();
        foreach (var action in actions)
        {
            if (action.Children.Length == 0)
                lines.Add(Line(0, action.Label, action.Operation, files));

            foreach (var part in action.Children)
                AddPart(lines, $"{action.Label}: {part.Label}", part, files);
        }

        lines.Add(Line(0, "", Texts.OpenInApp, ""));

        return lines;
    }

    /// <summary>
    /// A compression level expands into resolutions. An item with an arrow can't be clicked, so
    /// "same resolution" comes first inside it.
    /// </summary>
    private static void AddPart(
        List<string> lines,
        string label,
        RingChoice part,
        IReadOnlyList<SourceFile> files)
    {
        if (part.Children.Length == 0)
        {
            lines.Add(Line(0, label, part.Operation, files));
            return;
        }

        lines.Add(Line(0, "", label, ""));
        lines.Add(Line(1, Texts.SameResolution, part.Operation, files));
        foreach (var size in part.Children)
            lines.Add(Line(1, size.Label, size.Operation, files));
    }

    private static string Line(
        int depth,
        string label,
        Operation operation,
        IReadOnlyList<SourceFile> files)
    {
        var size = SizeEstimate.Total(operation, files) is { } bytes
            ? Texts.FileSize(bytes, isEstimate: true)
            : "";

        return Line(depth, operation.ToArgument(), label, size);
    }

    private static string Line(
        int depth,
        string argument,
        string label,
        string size) =>
        string.Join(MenuProtocol.Separator, depth, argument, label, size);
}
