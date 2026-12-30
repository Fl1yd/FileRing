namespace FileRing.Media;

/// <summary>The name of the result next to the original.</summary>
public static class ResultName
{
    /// <summary>
    /// "name (tag).mp4", and if taken, "name (tag) 2.mp4". An existing file with that name is never
    /// overwritten.
    /// </summary>
    public static string For(
        string sourcePath,
        string tag,
        string extension,
        Func<string, bool> isTaken)
    {
        var folder = Path.GetDirectoryName(sourcePath)!;
        var name = Path.GetFileNameWithoutExtension(sourcePath);
        if (tag != "")
            name += $" ({tag})";

        var path = Path.Combine(folder, name + extension);
        for (var number = 2; isTaken(path); number++)
            path = Path.Combine(folder, $"{name} {number}{extension}");

        return path;
    }
}
