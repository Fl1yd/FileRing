using System.Runtime.InteropServices;

namespace FileRing.Shell;

/// <summary>
/// What is selected in a folder or on the desktop. The mouse wheel needs it: Explorer takes a second
/// button mid-drag as a cancel, so the file never reaches the ring. But it stays selected.
/// </summary>
public static class ExplorerSelection
{
    /// <summary>What Windows calls the file list window, both in a folder and on the desktop.</summary>
    private const string FileListClass = "SHELLDLL_DefView";

    private const int DesktopWindow = 8;
    private const int NeedObject = 1;

    /// <summary>
    /// Paths of the selection where <paramref name="window"/> is. Empty if it's not a file list:
    /// for example, the folder tree on the left or another program.
    /// </summary>
    public static List<string> PathsIn(IntPtr window)
    {
        var fileList = FileListAround(window);
        if (fileList == IntPtr.Zero)
            return [];

        foreach (var folder in OpenFolders())
        {
            if (FileListOf(folder) == fileList)
                return SelectedPaths(folder);
        }

        return [];
    }

    private static IntPtr FileListAround(IntPtr window)
    {
        while (window != IntPtr.Zero && ClassOf(window) != FileListClass)
            window = NativeMethods.GetParent(window);

        return window;
    }

    private static string ClassOf(IntPtr window)
    {
        var name = new char[64];
        var length = NativeMethods.GetClassName(window, name, name.Length);

        return new string(name, 0, length);
    }

    /// <summary>Each Explorer tab separately, plus the desktop: the common list omits it.</summary>
    private static IEnumerable<object> OpenFolders()
    {
        dynamic shell = Activator.CreateInstance(Type.GetTypeFromProgID("Shell.Application")!)!;
        dynamic windows = shell.Windows();

        object? nowhere = null;
        object? desktop = windows.FindWindowSW(ref nowhere, ref nowhere, DesktopWindow, out int _, NeedObject);
        if (desktop is not null)
            yield return desktop;

        for (var index = 0; index < windows.Count; index++)
        {
            // A tab may have been closed while we walk the list.
            if (windows.Item(index) is object folder)
                yield return folder;
        }
    }

    /// <summary>Tabs differ by their list window: everything else they share.</summary>
    private static IntPtr FileListOf(object folder)
    {
        var browserService = NativeMethods.TopLevelBrowserService;
        var browserType = typeof(NativeMethods.IShellBrowser).GUID;
        if (folder is not NativeMethods.IServiceProvider services
            || services.QueryService(ref browserService, ref browserType, out var browser) != 0
            || ((NativeMethods.IShellBrowser)browser!).QueryActiveShellView(out var view) != 0)
        {
            return IntPtr.Zero;
        }

        return view!.GetWindow(out var window) == 0 ? window : IntPtr.Zero;
    }

    private static List<string> SelectedPaths(dynamic folder)
    {
        var paths = new List<string>();
        foreach (var item in folder.Document.SelectedItems())
            paths.Add((string)item.Path);

        return paths;
    }
}
