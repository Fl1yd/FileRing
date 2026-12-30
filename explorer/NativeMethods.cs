using System;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;
using System.Text;

namespace FileRing.Explorer;

/// <summary>Explorer hands over the selected files through this interface.</summary>
[ComImport]
[Guid("000214E8-0000-0000-C000-000000000046")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface IShellExtInit
{
    void Initialize(IntPtr folder, IDataObject files, IntPtr programKey);
}

/// <summary>The right-click menu. Windows sets the method order.</summary>
[ComImport]
[Guid("000214E4-0000-0000-C000-000000000046")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface IContextMenu
{
    [PreserveSig]
    int QueryContextMenu(IntPtr menu, uint position, uint firstId, uint lastId, uint flags);

    [PreserveSig]
    int InvokeCommand(IntPtr command);

    [PreserveSig]
    int GetCommandString(UIntPtr id, uint type, IntPtr reserved, IntPtr name, uint length);
}

/// <summary>The same plus menu messages: they show when the menu is being opened.</summary>
[ComImport]
[Guid("000214F4-0000-0000-C000-000000000046")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface IContextMenu2
{
    [PreserveSig]
    int QueryContextMenu(IntPtr menu, uint position, uint firstId, uint lastId, uint flags);

    [PreserveSig]
    int InvokeCommand(IntPtr command);

    [PreserveSig]
    int GetCommandString(UIntPtr id, uint type, IntPtr reserved, IntPtr name, uint length);

    [PreserveSig]
    int HandleMenuMsg(uint message, IntPtr wParam, IntPtr lParam);
}

/// <summary>The same but newer: Explorer asks for this one first.</summary>
[ComImport]
[Guid("BCFCE0A0-EC17-11D0-8D10-00A0C90F2719")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface IContextMenu3
{
    [PreserveSig]
    int QueryContextMenu(IntPtr menu, uint position, uint firstId, uint lastId, uint flags);

    [PreserveSig]
    int InvokeCommand(IntPtr command);

    [PreserveSig]
    int GetCommandString(UIntPtr id, uint type, IntPtr reserved, IntPtr name, uint length);

    [PreserveSig]
    int HandleMenuMsg(uint message, IntPtr wParam, IntPtr lParam);

    [PreserveSig]
    int HandleMenuMsg2(uint message, IntPtr wParam, IntPtr lParam, IntPtr result);
}

[StructLayout(LayoutKind.Sequential)]
internal struct InvokedCommand
{
    public int Size;
    public int Flags;
    public IntPtr Window;

    /// <summary>The item number, or if the value is large, a pointer to the command name.</summary>
    public IntPtr Verb;
}

[StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
internal struct MenuItemInfo
{
    public int Size;
    public uint Mask;
    public uint Type;
    public uint State;
    public uint Id;
    public IntPtr Submenu;
    public IntPtr CheckedPicture;
    public IntPtr UncheckedPicture;
    public IntPtr Data;
    public string Text;
    public uint TextLength;
    public IntPtr Picture;
}

[StructLayout(LayoutKind.Sequential)]
internal struct MenuInfo
{
    public int Size;
    public uint Mask;
    public uint Style;
    public uint MaxHeight;
    public IntPtr Background;
    public uint HelpId;
    public IntPtr Data;
}

/// <summary>Windows functions under their native names.</summary>
internal static class NativeMethods
{
    [DllImport("user32.dll")]
    internal static extern bool GetMenuInfo(IntPtr menu, ref MenuInfo info);

    [DllImport("user32.dll")]
    internal static extern bool SetMenuInfo(IntPtr menu, ref MenuInfo info);

    [DllImport("user32.dll")]
    internal static extern IntPtr CreatePopupMenu();

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    internal static extern bool InsertMenuItem(
        IntPtr menu,
        uint position,
        bool isByPosition,
        ref MenuItemInfo item);

    [DllImport("user32.dll")]
    internal static extern bool DeleteMenu(IntPtr menu, uint position, uint flags);

    [DllImport("user32.dll")]
    internal static extern int GetSystemMetrics(int index);

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    internal static extern uint DragQueryFile(
        IntPtr drop,
        uint index,
        StringBuilder? path,
        uint length);

    [DllImport("ole32.dll")]
    internal static extern void ReleaseStgMedium(ref STGMEDIUM medium);
}
