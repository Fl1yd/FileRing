using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Pipes;
using System.Linq;
using System.Threading.Tasks;

using FileRing.Shell;

namespace FileRing.Explorer;

/// <summary>A menu item. An empty <paramref name="argument"/> means "open in the app".</summary>
internal sealed class MenuLine(
    int depth,
    string argument,
    string label,
    string size)
{
    public int Depth { get; } = depth;

    public string Argument { get; } = argument;

    /// <summary>Windows itself right-aligns the text after a tab in a menu.</summary>
    public string Text { get; } = size.Length == 0 ? label : $"{label}\t{size}";
}

/// <summary>
/// Asks the app for items with sizes. The question goes out right on click, and the answer is only
/// needed once the mouse reaches FileRing, so Explorer usually doesn't wait at all.
/// </summary>
internal sealed class MenuRequest
{
    /// <summary>No answer within this time means the app is closed.</summary>
    private const int ConnectTimeout = 100;

    /// <summary>Explorer can't be held longer: the menu shows without sizes.</summary>
    private static readonly TimeSpan MaxWait = TimeSpan.FromMilliseconds(600);

    private readonly string _firstPath;
    private readonly Task<List<MenuLine>> _answer;

    public MenuRequest(IReadOnlyList<string> paths)
    {
        _firstPath = paths[0];
        _answer = Task.Run(() => Ask(paths));
    }

    public static string AppFolder { get; } =
        Path.GetDirectoryName(typeof(MenuRequest).Assembly.Location)!;

    public List<MenuLine> Lines() =>
        _answer.Wait(MaxWait) && _answer.Result.Count > 0 ? _answer.Result : Saved();

    private static List<MenuLine> Ask(IEnumerable<string> paths)
    {
        try
        {
            using var pipe = new NamedPipeClientStream(
                ".",
                MenuProtocol.PipeName,
                PipeDirection.InOut
            );
            pipe.Connect(ConnectTimeout);

            var writer = new StreamWriter(pipe);
            foreach (var path in paths)
                writer.WriteLine(path);

            writer.WriteLine();
            writer.Flush();

            return Parse(new StreamReader(pipe).ReadToEnd());
        }
        catch (Exception error) when (error is TimeoutException or IOException)
        {
            // The app is closed or just closing.
            return [];
        }
    }

    private List<MenuLine> Saved()
    {
        var name = $"{Path.GetExtension(_firstPath).ToLowerInvariant()}.txt";

        return Parse(File.ReadAllText(Path.Combine(AppFolder, MenuProtocol.SavedFolder, name)));
    }

    private static List<MenuLine> Parse(string text) =>
    [
        .. text
            .Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries)
            .Select(line => line.Split(MenuProtocol.Separator))
            .Select(parts => new MenuLine(int.Parse(parts[0]), parts[1], parts[2], parts[3]))
    ];
}
