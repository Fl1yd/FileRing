using System.Diagnostics;

namespace FileRing.Setup;

/// <summary>Starts and closes the app itself. <c>src/Program.cs</c> parses the arguments.</summary>
public static class AppProcess
{
    private const string QuietArgument = "--tray";
    private const string RemoveArgument = "--remove";
    private const string ProcessName = "FileRing";

    /// <summary>A bit longer than the app itself waits for its running copy.</summary>
    private const int ClosingTime = 15_000;

    /// <summary>Opens the window. If the app is already in the tray, it shows the window itself.</summary>
    public static void Open(AppFolder folder) => Start(folder, "");

    public static void StartQuietly(AppFolder folder) => Start(folder, QuietArgument);

    /// <summary>
    /// Closes the app, even if it runs from another folder, and removes its records from Windows.
    /// </summary>
    public static void Close(AppFolder folder)
    {
        Start(folder, RemoveArgument).WaitForExit(ClosingTime);

        // It releases its name a bit earlier than its files.
        foreach (var process in Process.GetProcessesByName(ProcessName))
            process.WaitForExit(ClosingTime);
    }

    private static Process Start(AppFolder folder, string argument) =>
        Process.Start(new ProcessStartInfo(folder.ProgramPath, argument)
        {
            UseShellExecute = false,
            WorkingDirectory = Environment.SystemDirectory
        });
}
