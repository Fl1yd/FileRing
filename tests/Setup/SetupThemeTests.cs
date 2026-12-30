using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;

namespace FileRing.Tests.Setup;

public partial class SetupThemeTests
{
    /// <summary>
    /// ⚠️ A size needed only by the installer was removed from the shared theme: it built without
    /// errors but crashed on start, and the user saw that nothing opens.
    /// </summary>
    [Fact]
    public void Every_style_used_by_the_installer_exists()
    {
        var root = Path.GetFullPath(Path.Combine(FolderOfThisFile(), "..", ".."));
        var setup = ReadMarkup(Path.Combine(root, "setup"));
        var theme = ReadMarkup(Path.Combine(root, "src", "Views", "Theme"));

        var used = UsedKey().Matches(setup + theme).Select(match => match.Groups[1].Value);
        var defined = DefinedKey().Matches(setup + theme).Select(match => match.Groups[1].Value);

        Assert.Empty(used.Except(defined));
    }

    private static string ReadMarkup(string folder) =>
        string.Concat(Directory.EnumerateFiles(folder, "*.xaml").Select(File.ReadAllText));

    private static string FolderOfThisFile([CallerFilePath] string path = "") => Path.GetDirectoryName(path)!;

    [GeneratedRegex(@"\{StaticResource (\w+)\}")]
    private static partial Regex UsedKey();

    [GeneratedRegex("x:Key=\"(\\w+)\"")]
    private static partial Regex DefinedKey();
}
