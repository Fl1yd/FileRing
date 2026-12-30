using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;
using System.Text;

using FileRing.Shell;

namespace FileRing.Explorer;

/// <summary>
/// The "FileRing" item in the right-click menu. It lives inside Explorer, so it only shows what is
/// ready and launches the app, which does the thinking and computing. .NET turns errors from here
/// into failure codes, so they don't crash Explorer.
/// </summary>
[ComVisible(true)]
[Guid(MenuProtocol.HandlerId)]
[ClassInterface(ClassInterfaceType.None)]
public sealed class MenuHandler : IShellExtInit, IContextMenu, IContextMenu2, IContextMenu3
{
    private const int Ok = 0;
    private const int NotSupported = unchecked((int)0x80004001);
    private const int WrongArgument = unchecked((int)0x80070057);

    /// <summary>No menu is shown, a double-click action is sought. Ours must not be there.</summary>
    private const uint DefaultActionOnly = 0x1;

    /// <summary>How many IDs we ask Explorer for: about twenty items, the rest is spare.</summary>
    private const int ReservedIds = 64;

    /// <summary>Files per launch: Windows rejects a command over 32 thousand characters.</summary>
    private const int FilesPerLaunch = 100;

    private const uint MenuIsOpening = 0x117;
    private const uint ByPosition = 0x400;
    private const uint HasId = 0x2;
    private const uint HasSubmenu = 0x4;
    private const uint HasText = 0x40;
    private const uint HasPicture = 0x80;
    private const uint HasBackground = 0x2;
    private const int SmallIconWidth = 49;
    private const short DroppedFiles = 15;

    /// <summary>One for Explorer's whole lifetime, so it never needs to be deleted.</summary>
    private static readonly Lazy<IntPtr> Picture = new(LoadPicture);

    private List<string> _paths = [];
    private List<MenuLine> _lines = [];
    private MenuRequest? _request;
    private IntPtr _submenu;
    private uint _firstId;

    void IShellExtInit.Initialize(IntPtr folder, IDataObject files, IntPtr programKey)
    {
        _paths = PathsFrom(files);
    }

    /// <summary>
    /// Adds the item itself, its contents appear when it opens. ⚠️ It must not be left completely
    /// empty: Explorer learns whose menu it is from the first nested item.
    /// </summary>
    public int QueryContextMenu(
        IntPtr menu,
        uint position,
        uint firstId,
        uint lastId,
        uint flags)
    {
        if ((flags & DefaultActionOnly) != 0 || _paths.Count == 0)
            return Ok;

        _request = new MenuRequest(_paths);
        _firstId = firstId;
        _submenu = NativeMethods.CreatePopupMenu();
        Insert(_submenu, 0, "…", firstId + 1);

        Insert(menu, position, "FileRing", firstId, _submenu, Picture.Value);

        return ReservedIds;
    }

    public int HandleMenuMsg(uint message, IntPtr wParam, IntPtr lParam)
    {
        if (message != MenuIsOpening)
            return Ok;

        if (wParam != _submenu)
        {
            CopyBackground(_submenu, wParam);
        }
        else if (_request is not null)
        {
            _lines = _request.Lines();
            _request = null;
            NativeMethods.DeleteMenu(_submenu, 0, ByPosition);
            Fill(_submenu, 0);
        }

        return Ok;
    }

    /// <summary>
    /// ⚠️ Explorer paints the menu background before our submenus appear. Without this, a thick white
    /// border remains around them.
    /// </summary>
    private static void CopyBackground(IntPtr source, IntPtr target)
    {
        var info = new MenuInfo { Size = Marshal.SizeOf<MenuInfo>(), Mask = HasBackground };
        NativeMethods.GetMenuInfo(source, ref info);
        NativeMethods.SetMenuInfo(target, ref info);
    }

    public int HandleMenuMsg2(
        uint message,
        IntPtr wParam,
        IntPtr lParam,
        IntPtr result) => HandleMenuMsg(message, wParam, lParam);

    public int InvokeCommand(IntPtr command)
    {
        var verb = Marshal.PtrToStructure<InvokedCommand>(command).Verb.ToInt64();
        var index = verb - 1;
        if (index < 0 || index >= _lines.Count)
            return WrongArgument;

        for (var start = 0; start < _paths.Count; start += FilesPerLaunch)
            Launch(_lines[(int)index].Argument, _paths.Skip(start).Take(FilesPerLaunch));

        return Ok;
    }

    public int GetCommandString(
        UIntPtr id,
        uint type,
        IntPtr reserved,
        IntPtr name,
        uint length) => NotSupported;

    private static void Launch(string argument, IEnumerable<string> paths)
    {
        var quotedPaths = string.Join(" ", paths.Select(path => $"\"{path}\""));
        var start = new ProcessStartInfo
        {
            FileName = Path.Combine(MenuRequest.AppFolder, "FileRing.exe"),
            Arguments = $"{argument} {quotedPaths}",
            WorkingDirectory = MenuRequest.AppFolder,
            UseShellExecute = false
        };

        Process.Start(start)!.Dispose();
    }

    /// <summary>
    /// Inserts items of one depth starting at <paramref name="index"/>, with everything nested in them.
    /// Returns the index of the first line after them.
    /// </summary>
    private int Fill(IntPtr menu, int index)
    {
        var depth = _lines[index].Depth;
        for (uint position = 0; index < _lines.Count && _lines[index].Depth == depth; position++)
        {
            var line = _lines[index];
            var id = _firstId + 1 + (uint)index;
            index++;

            var hasChildren = index < _lines.Count && _lines[index].Depth > depth;
            if (!hasChildren)
            {
                Insert(menu, position, line.Text, id);
                continue;
            }

            var submenu = NativeMethods.CreatePopupMenu();
            index = Fill(submenu, index);
            Insert(menu, position, line.Text, id, submenu);
        }

        return index;
    }

    private static void Insert(
        IntPtr menu,
        uint position,
        string text,
        uint id,
        IntPtr submenu = default,
        IntPtr picture = default)
    {
        var item = new MenuItemInfo
        {
            Size = Marshal.SizeOf<MenuItemInfo>(),
            Mask = HasId | HasText,
            Id = id,
            Text = text,
            Submenu = submenu,
            Picture = picture
        };
        if (submenu != IntPtr.Zero)
            item.Mask |= HasSubmenu;

        if (picture != IntPtr.Zero)
            item.Mask |= HasPicture;

        NativeMethods.InsertMenuItem(menu, position, isByPosition: true, ref item);
    }

    private static List<string> PathsFrom(IDataObject files)
    {
        var format = new FORMATETC
        {
            cfFormat = DroppedFiles,
            dwAspect = DVASPECT.DVASPECT_CONTENT,
            lindex = -1,
            tymed = TYMED.TYMED_HGLOBAL
        };
        files.GetData(ref format, out var medium);

        try
        {
            var drop = medium.unionmember;
            var count = NativeMethods.DragQueryFile(drop, uint.MaxValue, null, 0);
            var paths = new List<string>();
            for (uint index = 0; index < count; index++)
            {
                var length = NativeMethods.DragQueryFile(drop, index, null, 0) + 1;
                var path = new StringBuilder((int)length);
                NativeMethods.DragQueryFile(drop, index, path, length);
                paths.Add(path.ToString());
            }

            return paths;
        }
        finally
        {
            NativeMethods.ReleaseStgMedium(ref medium);
        }
    }

    /// <summary>
    /// Extracts the picture of the right size from the icon itself. ⚠️ The icon holds PNGs, and the
    /// <see cref="Icon"/> class in this .NET reads them as raw pixels, giving colored noise.
    /// </summary>
    private static IntPtr LoadPicture()
    {
        using var stream = typeof(MenuHandler).Assembly.GetManifestResourceStream("ring.ico")!;
        var icon = new byte[stream.Length];
        stream.Read(icon, 0, icon.Length);

        // Icon directory: from byte 6, 16 bytes per picture, smallest to largest.
        var size = NativeMethods.GetSystemMetrics(SmallIconWidth);
        var entry = 6;
        while (icon[entry] < size)
            entry += 16;

        var length = BitConverter.ToInt32(icon, entry + 8);
        var start = BitConverter.ToInt32(icon, entry + 12);
        using var picture = new Bitmap(new MemoryStream(icon, start, length));
        using var fitted = new Bitmap(picture, size, size);

        return fitted.GetHbitmap(Color.FromArgb(0, 0, 0, 0));
    }
}
