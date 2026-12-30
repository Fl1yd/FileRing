using System.Diagnostics;

namespace FileRing.Shell;

/// <summary>Windows Explorer.</summary>
public static class Explorer
{
    /// <summary>Opens the folder and selects the file: it'd be lost among others.</summary>
    public static void ShowFile(string path) => Process.Start("explorer.exe", $"/select,\"{path}\"");
}
