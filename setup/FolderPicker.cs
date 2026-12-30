using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace FileRing.Setup;

/// <summary>
/// The usual Explorer folder dialog. Out of the box this .NET version only has the old one, with a
/// tree, where you can't paste a path.
/// </summary>
public static class FolderPicker
{
    private const uint PickFolders = 0x20;
    private const uint OnlyRealFolders = 0x40;
    private const uint FullPath = 0x80058000;

    /// <summary><c>null</c> if the dialog was closed without a choice.</summary>
    public static string? Ask(Window owner)
    {
        var dialog = (IFileDialog)new FileOpenDialog();
        dialog.SetOptions(PickFolders | OnlyRealFolders);
        if (dialog.Show(new WindowInteropHelper(owner).Handle) != 0)
            return null;

        dialog.GetResult(out var item);
        item.GetDisplayName(FullPath, out var path);

        return path;
    }

    [ComImport]
    [Guid("DC1C5A9C-E88A-4DDE-A5A1-60F82A20AEF7")]
    private class FileOpenDialog;

    /// <summary>Windows sets the method order. Unneeded ones are stubs and are never called.</summary>
    [ComImport]
    [Guid("42F85136-DB7E-439C-85F1-E4075D135FC8")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IFileDialog
    {
        [PreserveSig]
        int Show(IntPtr owner);
        void SetFileTypes();
        void SetFileTypeIndex();
        void GetFileTypeIndex();
        void Advise();
        void Unadvise();
        void SetOptions(uint options);
        void GetOptions();
        void SetDefaultFolder();
        void SetFolder();
        void GetFolder();
        void GetCurrentSelection();
        void SetFileName();
        void GetFileName();
        void SetTitle();
        void SetOkButtonLabel();
        void SetFileNameLabel();
        void GetResult(out IShellItem item);
    }

    [ComImport]
    [Guid("43826D1E-E718-42EE-BC55-A1E261C37BFE")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IShellItem
    {
        void BindToHandler();
        void GetParent();
        void GetDisplayName(uint kind, [MarshalAs(UnmanagedType.LPWStr)] out string name);
    }
}
