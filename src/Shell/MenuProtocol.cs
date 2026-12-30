using System;

namespace FileRing.Shell;

/// <summary>
/// The contract between the app and its library in Explorer. This file is part of both builds, so
/// they can't get out of step.
/// </summary>
/// <remarks>
/// The library sends paths, one per line, and an empty line at the end. The reply: a line per item,
/// holding depth, launch argument, label and size, tab-separated. An item with nested items is
/// followed by lines of greater depth.
/// </remarks>
public static class MenuProtocol
{
    /// <summary>The ID Windows knows the library by.</summary>
    public const string HandlerId = "5E0B6C0E-8C0D-4C57-9A7C-2D1F4B7A9E31";

    public const string LibraryName = "FileRing.Explorer";

    public const char Separator = '\t';

    /// <summary>Menus without sizes, under the app folder: for when the app is closed.</summary>
    public const string SavedFolder = @"data\menu";

    public static readonly string PipeName = $"FileRing-{Environment.UserName}-menu";
}
