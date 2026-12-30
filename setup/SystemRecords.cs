using System.Diagnostics;

using Microsoft.Win32;

namespace FileRing.Setup;

/// <summary>
/// What stays in Windows outside the app folder: the line in the app list and the shortcuts. The app
/// removes its own records itself, see <c>src/Shell/Registration.cs</c>.
/// </summary>
public static class SystemRecords
{
    private const string AppName = "FileRing";
    private const string CurrentVersionKey = @"Software\Microsoft\Windows\CurrentVersion";
    private const string AppKey = $@"{CurrentVersionKey}\Uninstall\{AppName}";

    /// <summary>Windows runs what is written here once, at the next sign-in.</summary>
    private const string NextLoginKey = $@"{CurrentVersionKey}\RunOnce";

    private const string FolderValue = "InstallLocation";

    private static string DesktopShortcut => ShortcutIn(Environment.SpecialFolder.DesktopDirectory);

    private static string StartMenuShortcut => ShortcutIn(Environment.SpecialFolder.Programs);

    private static string CommandLine => Path.Combine(Environment.SystemDirectory, "cmd.exe");

    /// <summary>Where the app was installed last time.</summary>
    public static string? InstalledPath
    {
        get
        {
            using var key = Registry.CurrentUser.OpenSubKey(AppKey);

            return key?.GetValue(FolderValue) as string;
        }
    }

    public static void AddToAppList(AppFolder folder, long size)
    {
        using var key = Registry.CurrentUser.CreateSubKey(AppKey);
        key.SetValue("DisplayName", AppName);
        key.SetValue("DisplayVersion", typeof(SystemRecords).Assembly.GetName().Version.ToString(3));
        key.SetValue("DisplayIcon", folder.ProgramPath);
        key.SetValue("Publisher", "Fl1yd");
        key.SetValue(FolderValue, folder.Path);
        key.SetValue("UninstallString", $"\"{folder.UninstallerPath}\"");
        key.SetValue("EstimatedSize", (int)(size / 1024));
        key.SetValue("NoModify", 1);
        key.SetValue("NoRepair", 1);

        // A removal may have put off cleanup until sign-in, and it would delete the new library.
        using var nextLogin = Registry.CurrentUser.CreateSubKey(NextLoginKey);
        nextLogin.DeleteValue(AppName, throwOnMissingValue: false);
    }

    public static void AddShortcuts(AppFolder folder, bool onDesktop, bool inStartMenu)
    {
        if (onDesktop)
            Shortcut.Create(DesktopShortcut, folder.ProgramPath);

        if (inStartMenu)
            Shortcut.Create(StartMenuShortcut, folder.ProgramPath);
    }

    public static void Remove()
    {
        Registry.CurrentUser.DeleteSubKeyTree(AppKey, throwOnMissingSubKey: false);
        File.Delete(DesktopShortcut);
        File.Delete(StartMenuShortcut);
    }

    /// <summary>
    /// The uninstaller can't delete itself, the command line does it after the uninstaller closes.
    /// It also deletes the library held by Explorer at the next sign-in.
    /// </summary>
    public static void DeleteRest(AppFolder folder, bool isLibraryDeleted)
    {
        // Windows won't run a command over 260 characters at sign-in, so keep only what's needed.
        var libraries = Path.Combine(folder.Path, AppFolder.LibraryPattern);
        var deleteLibrary = $"del /q \"{libraries}\" & rd \"{folder.Path}\"";
        var deleteAll = $"del /q \"{folder.UninstallerPath}\" & {deleteLibrary}";

        if (!isLibraryDeleted)
        {
            using var nextLogin = Registry.CurrentUser.CreateSubKey(NextLoginKey);
            nextLogin.SetValue(AppName, $"\"{CommandLine}\" /s /c \"{deleteLibrary}\"");
        }

        // ping is used as a pause here: timeout doesn't work without a window.
        Process.Start(new ProcessStartInfo(CommandLine, $"/s /c \"ping -n 3 127.0.0.1 >nul & {deleteAll}\"")
        {
            CreateNoWindow = true,
            UseShellExecute = false,
            WorkingDirectory = Environment.SystemDirectory
        });
    }

    private static string ShortcutIn(Environment.SpecialFolder folder) =>
        Path.Combine(Environment.GetFolderPath(folder), $"{AppName}.lnk");
}
