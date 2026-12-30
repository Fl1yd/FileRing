using FileRing.Media;
using FileRing.Shell;

using Microsoft.Win32;

namespace FileRing.Tests.Shell;

/// <summary>Writes to its own registry branch and erases it: the real menu is untouched.</summary>
public sealed class ContextMenuTests : IDisposable
{
    private const string AppFolder = @"C:\FileRing";
    private const string TypesKey = @"Software\Classes\SystemFileAssociations";
    private const string MenuKey = @"shellex\ContextMenuHandlers\FileRing";

    private readonly string _rootName = $@"Software\FileRing.Tests.{Guid.NewGuid():N}";
    private readonly RegistryKey _root;

    public ContextMenuTests() => _root = Registry.CurrentUser.CreateSubKey(_rootName);

    public void Dispose()
    {
        _root.Dispose();
        Registry.CurrentUser.DeleteSubKeyTree(_rootName);
    }

    /// <summary>Otherwise some files would lack the item and seem unsupported to the user.</summary>
    [Fact]
    public void Every_known_file_type_gets_the_menu()
    {
        ContextMenu.Add(_root, AppFolder);

        foreach (var extension in FileKinds.AllExtensions)
        {
            using var menu = _root.OpenSubKey($@"{TypesKey}\{extension}\{MenuKey}")!;
            Assert.Equal($"{{{MenuProtocol.HandlerId}}}", menu.GetValue(""));
        }
    }

    /// <summary>Otherwise a click in the menu would do something other than what it says.</summary>
    [Fact]
    public void Chosen_action_survives_the_command_line()
    {
        var operation = new Operation(OperationType.Convert) { Extension = ".webm" };

        Assert.Equal(operation, Operation.FromArgument(operation.ToArgument()));
        Assert.Null(Operation.FromArgument(@"C:\clips\recording.mp4"));
    }

    /// <summary>Unchecking the box must restore the registry, other programs' items included.</summary>
    [Fact]
    public void Removed_menu_leaves_only_what_others_added()
    {
        _root.CreateSubKey($@"{TypesKey}\.mp4\shell\Other").Dispose();
        ContextMenu.Add(_root, AppFolder);

        ContextMenu.Remove(_root);

        using var types = _root.OpenSubKey(TypesKey)!;
        Assert.Equal([".mp4"], types.GetSubKeyNames());
        using var video = _root.OpenSubKey($@"{TypesKey}\.mp4")!;
        Assert.Equal(["shell"], video.GetSubKeyNames());
        using var libraries = _root.OpenSubKey(@"Software\Classes\CLSID")!;
        Assert.Empty(libraries.GetSubKeyNames());
    }
}
