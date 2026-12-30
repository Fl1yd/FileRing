using System.Diagnostics;
using System.Globalization;
using System.Text;

using FileRing.Core;
using FileRing.Media;

namespace FileRing.Encoding;

/// <summary>How a launch ended: the code and all that ffmpeg wrote.</summary>
public sealed record FfmpegResult(int ExitCode, string Output);

/// <summary>Runs the <c>ffmpeg.exe</c> that sits next to the app.</summary>
public static class Ffmpeg
{
    private const string TimePrefix = "out_time_us=";

    /// <summary>A broken file makes ffmpeg repeat one complaint thousands of times.</summary>
    private const int MaxOutputLength = 20_000;

    private static readonly string ExePath = Path.Combine(AppContext.BaseDirectory, "ffmpeg.exe");

    /// <summary>
    /// An empty launch in advance: the file is big, and the first time Windows reads and checks it
    /// for long. Let that happen while nobody is waiting.
    /// </summary>
    public static Task WarmUp() => Task.Run(() => Execute(["-version"]));

    /// <summary>What is inside a file. <c>null</c> if it is neither video nor audio.</summary>
    public static async Task<MediaInfo?> Probe(string path)
    {
        // With no output file ffmpeg describes the input and exits with an error: as intended.
        var result = await Execute(["-i", path]);

        return MediaInfoParser.Parse(result.Output, new FileInfo(path).Length);
    }

    /// <summary>The first video frame for the card: JPEG straight into memory.</summary>
    public static async Task<byte[]> FirstFrame(string path)
    {
        using var process = CreateProcess(
        [
            "-i", path, "-map", "0:v:0", "-frames:v", "1",
            "-vf", "scale=640:-2", "-c:v", "mjpeg", "-f", "image2pipe", "-"
        ]);
        process.Start();
        LowerPriority(process);
        process.BeginErrorReadLine();

        using var frame = new MemoryStream();
        await process.StandardOutput.BaseStream.CopyToAsync(frame);
        await process.WaitForExitAsync();

        return frame.ToArray();
    }

    /// <summary>
    /// Runs the launches in order. <paramref name="report"/> gets the total progress from 0 to 1:
    /// the user has no need to know there are two passes.
    /// </summary>
    public static async Task Run(
        List<string[]> commands,
        double seconds,
        Action<double> report,
        CancellationToken cancellation)
    {
        for (var index = 0; index < commands.Count; index++)
        {
            var finished = index;
            void OnTime(double time)
            {
                var share = Math.Clamp(time / seconds, 0, 1);
                report((finished + share) / commands.Count);
            }

            var result = await Execute(commands[index], OnTime, cancellation);
            if (result.ExitCode == 0)
                continue;

            Log.Write($"ffmpeg {string.Join(' ', commands[index])}\n{result.Output}");
            throw new JobException(ReasonOf(result.Output));
        }
    }

    public static async Task<FfmpegResult> Execute(
        string[] arguments,
        Action<double>? onTime = null,
        CancellationToken cancellation = default)
    {
        using var process = CreateProcess(["-progress", "pipe:1", "-nostats", .. arguments]);
        var output = new StringBuilder();

        process.ErrorDataReceived += (_, line) =>
        {
            if (line.Data is not null && output.Length < MaxOutputLength)
                output.AppendLine(line.Data);
        };
        process.OutputDataReceived += (_, line) =>
        {
            if (onTime is not null && TimeOf(line.Data) is { } time)
                onTime(time);
        };

        process.Start();
        LowerPriority(process);
        process.BeginErrorReadLine();
        process.BeginOutputReadLine();

        try
        {
            await process.WaitForExitAsync(cancellation);
        }
        catch (OperationCanceledException)
        {
            process.Kill();
            // While the process lives, it holds the temporary file, and it can't be deleted.
            await process.WaitForExitAsync(CancellationToken.None);
            throw;
        }

        return new FfmpegResult(process.ExitCode, output.ToString());
    }

    /// <summary>The error reason from ffmpeg's words. Unknown ones stay whole in the log.</summary>
    public static ErrorCode ReasonOf(string output)
    {
        if (output.Contains("Invalid data found") || output.Contains("moov atom not found"))
            return ErrorCode.BrokenFile;

        if (output.Contains("No space left"))
            return ErrorCode.DiskFull;

        return output.Contains("Permission denied") ? ErrorCode.NoAccess : ErrorCode.Unknown;
    }

    /// <summary>The video second ffmpeg reached. Early lines may hold N/A, not a number.</summary>
    private static double? TimeOf(string? line)
    {
        if (line is null || !line.StartsWith(TimePrefix))
            return null;

        var digits = line.AsSpan(TimePrefix.Length);
        var isNumber = double.TryParse(digits, CultureInfo.InvariantCulture, out var microseconds);

        return isNumber ? microseconds / 1_000_000 : null;
    }

    /// <summary>Compression takes the whole processor but yields to what the user does.</summary>
    private static void LowerPriority(Process process)
    {
        try
        {
            process.PriorityClass = ProcessPriorityClass.BelowNormal;
        }
        catch (InvalidOperationException)
        {
            // A short launch managed to finish earlier.
        }
    }

    private static Process CreateProcess(string[] arguments)
    {
        var startInfo = new ProcessStartInfo(ExePath)
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardErrorEncoding = System.Text.Encoding.UTF8,
            WorkingDirectory = DataFolder.Temp
        };

        foreach (var argument in (string[])["-hide_banner", "-nostdin", "-y", .. arguments])
            startInfo.ArgumentList.Add(argument);

        return new Process { StartInfo = startInfo };
    }
}
