using System.IO.Compression;

using FileRing.Core;

namespace FileRing.Setup;

/// <summary>
/// The folder the app is installed into. Other people's files may be next to ours, so on removal we
/// delete only what we put there ourselves: the list is kept in <c>data\files.txt</c>.
/// </summary>
public sealed class AppFolder(string path)
{
    public const string UninstallerName = "uninstall.exe";

    /// <summary>The menu library. Explorer holds it while running: can't delete it, can rename it.</summary>
    public const string LibraryPattern = "FileRing.Explorer*.dll";

    private const string AppName = "FileRing";
    private const string LibraryName = "FileRing.Explorer.dll";
    private const int BufferSize = 1 << 20;

    public string Path { get; } = path;

    public string ProgramPath => In("FileRing.exe");

    public string UninstallerPath => In(UninstallerName);

    /// <summary>The app is already installed here, so we update it.</summary>
    public bool HasApp => File.Exists(ProgramPath);

    /// <summary>In a folder that is in use our files would get mixed with other ones.</summary>
    public bool IsSuitable =>
        HasApp || !Directory.Exists(Path) || !Directory.EnumerateFileSystemEntries(Path).Any();

    private string DataPath => In("data");

    private string SettingsPath => In(@"data\settings.json");

    private string ListPath => In(@"data\files.txt");

    /// <summary>The user says where to keep programs, and we make our own folder inside.</summary>
    public static AppFolder ChosenBy(string picked)
    {
        var isOwnFolder = System.IO.Path.GetFileName(picked) == AppName || new AppFolder(picked).HasApp;

        return new AppFolder(isOwnFolder ? picked : System.IO.Path.Combine(picked, AppName));
    }

    /// <summary>How much space the app will take, in bytes.</summary>
    public static long SizeOf(Stream archive)
    {
        using var zip = new ZipArchive(archive);

        return zip.Entries.Sum(entry => entry.Length);
    }

    /// <summary>
    /// Unpacks the app. The old settings stay, and files of the previous version that are not in the
    /// new one are deleted. <paramref name="onProgress"/> gets a fraction from 0 to 1.
    /// </summary>
    public void Unpack(Stream archive, Action<double> onProgress)
    {
        var isNew = !HasApp;
        Directory.CreateDirectory(DataPath);

        try
        {
            using var zip = new ZipArchive(archive);
            var entries = zip.Entries
                .Where(entry => entry.Name != "")
                .ToDictionary(NameInFolder);
            var oldFiles = ListedFiles();

            File.WriteAllLines(ListPath, entries.Keys);
            MoveLibraryAside();
            CopyFiles(entries, onProgress);

            foreach (var name in oldFiles.Except(entries.Keys))
                File.Delete(In(name));
        }
        catch when (isNew)
        {
            // A half-done install would take up space and get in the way of the next one.
            Delete();
            throw;
        }
    }

    /// <summary>The first settings. The app takes the rest from its defaults.</summary>
    public void SaveSettings(RingKey key, bool isAutostart)
    {
        if (File.Exists(SettingsPath))
            return;

        var autostart = isAutostart ? "true" : "false";
        File.WriteAllText(SettingsPath, $"{{ \"Key\": \"{key}\", \"Autostart\": {autostart} }}");
    }

    /// <summary>
    /// Deletes the app and its settings. Other files and their folder stay. <c>false</c> if Explorer
    /// still holds the menu library.
    /// </summary>
    public bool Delete()
    {
        var files = ListedFiles();
        foreach (var name in files.Where(name => name != LibraryName))
            File.Delete(In(name));

        var isLibraryDeleted = Directory.GetFiles(Path, LibraryPattern).All(TryDelete);

        if (Directory.Exists(DataPath))
            Directory.Delete(DataPath, recursive: true);

        var folders = files
            .Select(name => System.IO.Path.GetDirectoryName(In(name))!)
            .Distinct()
            .OrderByDescending(folder => folder.Length);
        foreach (var folder in folders)
            DeleteIfEmpty(folder);

        return isLibraryDeleted;
    }

    private void CopyFiles(Dictionary<string, ZipArchiveEntry> entries, Action<double> onProgress)
    {
        var total = (double)entries.Values.Sum(entry => entry.Length);
        var buffer = new byte[BufferSize];
        var copied = 0L;

        foreach (var entry in entries)
        {
            var target = In(entry.Key);
            Directory.CreateDirectory(System.IO.Path.GetDirectoryName(target)!);

            using var source = entry.Value.Open();
            using var file = File.Create(target);
            int count;
            while ((count = source.Read(buffer, 0, buffer.Length)) > 0)
            {
                file.Write(buffer, 0, count);
                copied += count;
                onProgress(copied / total);
            }
        }
    }

    private void MoveLibraryAside()
    {
        foreach (var old in Directory.GetFiles(Path, "FileRing.Explorer.old-*.dll"))
            TryDelete(old);

        if (File.Exists(In(LibraryName)))
            File.Move(In(LibraryName), In($"FileRing.Explorer.old-{DateTime.Now.Ticks}.dll"));
    }

    private string[] ListedFiles() => File.Exists(ListPath) ? File.ReadAllLines(ListPath) : [];

    private string In(string name) => System.IO.Path.Combine(Path, name);

    /// <summary>In the archive all is inside a <c>FileRing</c> folder, here it is already chosen.</summary>
    private static string NameInFolder(ZipArchiveEntry entry)
    {
        var name = entry.FullName.Replace('/', '\\');

        return name.Substring(name.IndexOf('\\') + 1);
    }

    private static void DeleteIfEmpty(string folder)
    {
        if (Directory.Exists(folder) && !Directory.EnumerateFileSystemEntries(folder).Any())
            Directory.Delete(folder);
    }

    private static bool TryDelete(string file)
    {
        try
        {
            File.Delete(file);
            return true;
        }
        catch (UnauthorizedAccessException)
        {
            return false;
        }
    }
}
