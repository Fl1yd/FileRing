using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;

namespace FileRing.Setup;

/// <summary>A Windows shortcut. .NET has no ready class for it.</summary>
public static class Shortcut
{
    public static void Create(string shortcutPath, string programPath)
    {
        var link = (IShellLink)new ShellLink();
        link.SetPath(programPath);
        link.SetWorkingDirectory(Path.GetDirectoryName(programPath));

        ((IPersistFile)link).Save(shortcutPath, fRemember: true);
    }

    [ComImport]
    [Guid("00021401-0000-0000-C000-000000000046")]
    private class ShellLink;

    /// <summary>Windows sets the method order. Unneeded ones are stubs and are never called.</summary>
    [ComImport]
    [Guid("000214F9-0000-0000-C000-000000000046")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IShellLink
    {
        void GetPath();
        void GetIDList();
        void SetIDList();
        void GetDescription();
        void SetDescription();
        void GetWorkingDirectory();
        void SetWorkingDirectory([MarshalAs(UnmanagedType.LPWStr)] string folder);
        void GetArguments();
        void SetArguments();
        void GetHotkey();
        void SetHotkey();
        void GetShowCmd();
        void SetShowCmd();
        void GetIconLocation();
        void SetIconLocation();
        void SetRelativePath();
        void Resolve();
        void SetPath([MarshalAs(UnmanagedType.LPWStr)] string path);
    }
}
