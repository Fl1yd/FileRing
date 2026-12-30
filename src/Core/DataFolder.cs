namespace FileRing.Core;

/// <summary>
/// The <c>data</c> folder next to the app: settings, log and temporary files. The app keeps nothing
/// anywhere else, so you can simply delete its folder.
/// </summary>
public static class DataFolder
{
    public static readonly string Root = Path.Combine(AppContext.BaseDirectory, "data");
    public static readonly string Temp = Path.Combine(Root, "tmp");

    /// <summary>
    /// Creates the folders and wipes the last run's temporary files: they stay behind if the
    /// computer was turned off in the middle of a job.
    /// </summary>
    public static void Prepare()
    {
        Directory.CreateDirectory(Temp);
        DeleteTempFiles("*");
    }

    /// <summary>The name stem for the temporary files of one job, without an extension.</summary>
    public static string NewTempStem() => Path.Combine(Temp, Guid.NewGuid().ToString("N"));

    /// <summary>Wipes all the job has created: the result, the palette, the pass logs.</summary>
    public static void DeleteTempFilesOf(string tempStem) =>
        DeleteTempFiles(Path.GetFileName(tempStem) + "*");

    private static void DeleteTempFiles(string pattern)
    {
        foreach (var file in Directory.EnumerateFiles(Temp, pattern))
            File.Delete(file);
    }
}
