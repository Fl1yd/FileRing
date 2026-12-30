using System.IO.Compression;
using System.Runtime.InteropServices;

using FileRing.Core;
using FileRing.Setup;

namespace FileRing.Tests.Setup;

/// <summary>Installs and removes a tiny "app" in its own folder, never touches the real one.</summary>
public sealed class AppFolderTests : IDisposable
{
    private const string Library = "FileRing.Explorer.dll";

    private readonly string _root = Path.Combine(
        AppContext.BaseDirectory,
        "data",
        $"setup-{Guid.NewGuid():N}"
    );
    private readonly AppFolder _folder;

    public AppFolderTests()
    {
        Directory.CreateDirectory(_root);
        _folder = AppFolder.ChosenBy(_root);
    }

    public void Dispose() => Directory.Delete(_root, recursive: true);

    [Fact]
    public void Installed_app_disappears_completely()
    {
        Unpack("FileRing.exe", "licenses/ffmpeg.txt");
        _folder.SaveSettings(RingKey.Shift, isAutostart: false);
        Assert.True(_folder.HasApp);

        Assert.True(_folder.Delete());

        Assert.Empty(Directory.EnumerateFileSystemEntries(_root));
    }

    /// <summary>Otherwise removing the app would take the videos the user put next to it.</summary>
    [Fact]
    public void Files_of_the_person_survive_removal()
    {
        Unpack("FileRing.exe", "licenses/ffmpeg.txt");
        var video = Path.Combine(_folder.Path, "vacation.mp4");
        File.WriteAllText(video, "");

        _folder.Delete();

        Assert.Equal([video], Directory.EnumerateFileSystemEntries(_folder.Path));
    }

    [Fact]
    public void Update_keeps_settings_and_drops_old_files()
    {
        Unpack("FileRing.exe", "old.dll");
        _folder.SaveSettings(RingKey.Shift, isAutostart: false);

        Unpack("FileRing.exe", "new.dll");
        _folder.SaveSettings(RingKey.Alt, isAutostart: true);

        Assert.False(File.Exists(Path.Combine(_folder.Path, "old.dll")));
        Assert.True(File.Exists(Path.Combine(_folder.Path, "new.dll")));
        Assert.Contains("false", File.ReadAllText(Path.Combine(_folder.Path, @"data\settings.json")));
    }

    /// <summary>
    /// The installer writes the settings itself and the app reads them. If they diverge, the chosen
    /// key will not work or the app will crash on the first start.
    /// </summary>
    [Theory]
    [InlineData(RingKey.Ctrl)]
    [InlineData(RingKey.Wheel)]
    public void App_reads_what_the_installer_wrote(RingKey key)
    {
        Unpack("FileRing.exe");
        _folder.SaveSettings(key, isAutostart: false);

        var settings = AppSettings.Load(Path.Combine(_folder.Path, @"data\settings.json"));

        Assert.Equal(key, settings.Key);
        Assert.False(settings.Autostart);
        Assert.True(settings.ContextMenu);
    }

    /// <summary>Explorer holds the menu library while it runs. An update must not fail on it.</summary>
    [Fact]
    public void Library_in_use_does_not_stop_update_or_removal()
    {
        Unpack("FileRing.exe", Library);
        var libraryPath = Path.Combine(_folder.Path, Library);
        File.Copy(Path.Combine(Environment.SystemDirectory, "version.dll"), libraryPath, overwrite: true);
        var loaded = NativeLibrary.Load(libraryPath);

        try
        {
            Unpack("FileRing.exe", Library);

            Assert.False(_folder.Delete());
            Assert.Single(Directory.EnumerateFileSystemEntries(_folder.Path));
        }
        finally
        {
            NativeLibrary.Free(loaded);
        }
    }

    /// <summary>In someone else's full folder our files could not be told apart from the rest.</summary>
    [Fact]
    public void Folder_with_other_files_is_refused()
    {
        Assert.True(_folder.IsSuitable);

        Directory.CreateDirectory(_folder.Path);
        File.WriteAllText(Path.Combine(_folder.Path, "other.txt"), "");

        Assert.False(_folder.IsSuitable);
    }

    [Fact]
    public void App_gets_its_own_folder_inside_the_chosen_one()
    {
        Assert.Equal(@"D:\Programs\FileRing", AppFolder.ChosenBy(@"D:\Programs").Path);
        Assert.Equal(@"D:\Programs\FileRing", AppFolder.ChosenBy(@"D:\Programs\FileRing").Path);
        Assert.Equal(@"D:\FileRing", AppFolder.ChosenBy(@"D:\").Path);
    }

    /// <summary>The disk filled up mid-install: leftovers must not block the next try.</summary>
    [Fact]
    public void Failed_install_cleans_up_after_itself()
    {
        Assert.Throws<IOException>(() => _folder.Unpack(
            Archive("FileRing.exe", "new.dll"),
            _ => throw new IOException()
        ));

        Assert.True(_folder.IsSuitable);
        Assert.False(_folder.HasApp);
    }

    private void Unpack(params string[] names) => _folder.Unpack(Archive(names), _ => { });

    private static MemoryStream Archive(params string[] names)
    {
        var archive = new MemoryStream();
        using (var zip = new ZipArchive(archive, ZipArchiveMode.Create, leaveOpen: true))
        {
            foreach (var name in names)
            {
                using var writer = new StreamWriter(zip.CreateEntry($"FileRing/{name}").Open());
                writer.Write(name);
            }
        }

        archive.Position = 0;

        return archive;
    }
}
