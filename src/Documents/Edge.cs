using System.Diagnostics;
using System.Net;

using FileRing.Core;

using Microsoft.Win32;

namespace FileRing.Documents;

/// <summary>
/// Edge without a window: prints pages to PDF and parses HTML, however broken it is. Every Windows
/// has it, while a browser of our own would add hundreds of megabytes to the app.
/// </summary>
public static class Edge
{
    private const string PathKey =
        @"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows\CurrentVersion\App Paths\msedge.exe";

    private const string AnswerStart = "<pre id=\"filering\">";
    private const string AnswerEnd = "</pre>";

    /// <summary>
    /// Appended to the end of a page: replaces the page with itself written by strict XML rules. Such
    /// text can be parsed without a browser.
    /// </summary>
    private const string AnswerScript =
        """
        <script>
        addEventListener("load", () => {
            const answer = document.createElement("pre");
            answer.id = "filering";
            answer.textContent = new XMLSerializer().serializeToString(document.body);
            document.body.replaceChildren(answer);
        });
        </script>
        """;

    /// <summary>Our own folder instead of the user's profile: we do not need their tabs and sign-ins.</summary>
    private static readonly string Profile = Path.Combine(DataFolder.Root, "edge");

    public static Task Print(
        string pagePath,
        string pdfPath,
        CancellationToken cancellation) =>
        Run(["--no-pdf-header-footer", $"--print-to-pdf={pdfPath}", UriOf(pagePath)], cancellation);

    /// <summary>The page content as XHTML. A temporary page is written to <paramref name="tempPath"/>.</summary>
    public static async Task<string> Parse(
        string html,
        string tempPath,
        CancellationToken cancellation)
    {
        await File.WriteAllTextAsync(tempPath, html + AnswerScript, cancellation);
        var output = await Run(["--dump-dom", UriOf(tempPath)], cancellation);

        var start = output.IndexOf(AnswerStart, StringComparison.Ordinal);
        var end = output.LastIndexOf(AnswerEnd, StringComparison.Ordinal);
        if (start < 0 || end < start)
            throw new JobException(ErrorCode.BrokenFile);

        return WebUtility.HtmlDecode(output[(start + AnswerStart.Length)..end]);
    }

    private static async Task<string> Run(string[] arguments, CancellationToken cancellation)
    {
        if (Registry.GetValue(PathKey, "", null) is not string edgePath)
            throw new JobException(ErrorCode.NoEdge);

        string[] quietly =
        [
            "--headless=new",
            "--disable-gpu",
            "--no-first-run",
            "--disable-extensions",
            "--disable-sync",
            "--disable-component-update",
            "--disable-background-networking",
            $"--user-data-dir={Profile}"
        ];
        var start = new ProcessStartInfo(edgePath, [.. quietly, .. arguments])
        {
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardOutputEncoding = System.Text.Encoding.UTF8
        };

        using var process = Process.Start(start)!;
        var output = process.StandardOutput.ReadToEndAsync(CancellationToken.None);
        var errors = process.StandardError.ReadToEndAsync(CancellationToken.None);
        try
        {
            await process.WaitForExitAsync(cancellation);
        }
        catch (OperationCanceledException)
        {
            process.Kill(entireProcessTree: true);
            // While the process is alive it holds the temporary file, so it cannot be deleted.
            await process.WaitForExitAsync(CancellationToken.None);
            throw;
        }

        if (process.ExitCode != 0)
        {
            Log.Write($"edge {string.Join(' ', arguments)}\n{await errors}");
            throw new JobException(ErrorCode.Unknown);
        }

        return await output;
    }

    private static string UriOf(string path) => new Uri(path).AbsoluteUri;
}
