using FileRing.Core;
using FileRing.Media;

using Microsoft.Win32;

namespace FileRing.Shell;

/// <summary>
/// Entries by which Explorer finds the right-click menu library. Plain entries without a library
/// won't do: they can't show a size, and Windows silently drops items beyond 16.
/// </summary>
public static class ContextMenu
{
    private const string FileTypesKey = @"Software\Classes\SystemFileAssociations";
    private const string HandlerId = $"{{{MenuProtocol.HandlerId}}}";
    private const string HandlerKey = $@"Software\Classes\CLSID\{HandlerId}";

    /// <summary>
    /// <paramref name="user"/>: the current user's registry, in tests a separate branch instead.
    /// </summary>
    public static void Add(RegistryKey user, string appFolder)
    {
        AddLibrary(user, Path.Combine(appFolder, $"{MenuProtocol.LibraryName}.dll"));

        foreach (var extension in FileKinds.AllExtensions)
        {
            using var menu = user.CreateSubKey($@"{MenusPath(extension)}\{Texts.AppName}");
            menu.SetValue("", HandlerId);
        }
    }

    /// <summary>Removes our entries and emptied branches above them. Others' stay.</summary>
    public static void Remove(RegistryKey user)
    {
        user.DeleteSubKeyTree(HandlerKey, throwOnMissingSubKey: false);

        foreach (var extension in FileKinds.AllExtensions)
        {
            user.DeleteSubKeyTree($@"{MenusPath(extension)}\{Texts.AppName}", throwOnMissingSubKey: false);
            DeleteIfEmpty(user, MenusPath(extension));
            DeleteIfEmpty(user, $@"{FileTypesKey}\{extension}\shellex");
            DeleteIfEmpty(user, $@"{FileTypesKey}\{extension}");
        }
    }

    /// <summary>
    /// The library uses the .NET that every Windows already has. <c>mscoree.dll</c> loads it and
    /// learns from here where it is and which class to create.
    /// </summary>
    private static void AddLibrary(RegistryKey user, string libraryPath)
    {
        using var library = user.CreateSubKey($@"{HandlerKey}\InprocServer32");
        library.SetValue("", "mscoree.dll");
        library.SetValue("ThreadingModel", "Apartment");
        library.SetValue("RuntimeVersion", "v4.0.30319");
        library.SetValue("Class", $"{MenuProtocol.LibraryName}.MenuHandler");
        library.SetValue(
            "Assembly",
            $"{MenuProtocol.LibraryName}, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null"
        );
        library.SetValue("CodeBase", $"file:///{libraryPath.Replace('\\', '/')}");
    }

    private static void DeleteIfEmpty(RegistryKey user, string path)
    {
        using (var key = user.OpenSubKey(path))
        {
            if (key is null || key.SubKeyCount > 0 || key.ValueCount > 0)
                return;
        }

        user.DeleteSubKey(path);
    }

    private static string MenusPath(string extension) =>
        $@"{FileTypesKey}\{extension}\shellex\ContextMenuHandlers";
}
