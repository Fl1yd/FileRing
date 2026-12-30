namespace FileRing.Core;

/// <summary>The error log <c>data\log.txt</c>. Gets what the screen can't show the user.</summary>
public static class Log
{
    private const long MaxBytes = 1_000_000;

    private static readonly string FilePath = Path.Combine(DataFolder.Root, "log.txt");
    private static readonly Lock WriteLock = new();

    /// <summary>
    /// Appends an entry. Jobs run in parallel, so we write one at a time. An overgrown log starts
    /// over: nobody needs old errors anymore.
    /// </summary>
    public static void Write(string message)
    {
        lock (WriteLock)
        {
            var file = new FileInfo(FilePath);
            if (file.Exists && file.Length > MaxBytes)
                file.Delete();

            File.AppendAllText(FilePath, $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} {message}\n");
        }
    }
}
