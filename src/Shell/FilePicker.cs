using FileRing.Core;
using FileRing.Media;

using Microsoft.Win32;

namespace FileRing.Shell;

/// <summary>The standard Windows "Open file" dialog, for those who'd rather not drag.</summary>
public static class FilePicker
{
    /// <summary>An empty list if canceled. Shows only files with these extensions.</summary>
    public static List<SourceFile> Pick(IEnumerable<string> extensions)
    {
        var masks = string.Join(';', extensions.Select(extension => $"*{extension}"));
        var dialog = new OpenFileDialog
        {
            Title = Texts.PickFile,
            Filter = $"{Texts.PickFilter}|{masks}",
            Multiselect = true
        };

        return dialog.ShowDialog() == true ? SourceFile.FromPaths(dialog.FileNames) : [];
    }
}
