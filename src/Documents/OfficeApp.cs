using System.Runtime.InteropServices;

using FileRing.Core;

namespace FileRing.Documents;

/// <summary>
/// Asks the installed Office to save a document to PDF: nothing shows its files better. No windows
/// open, and the source file is opened read-only.
/// </summary>
public static class OfficeApp
{
    /// <summary>Do not run macros: the file could have come from anyone.</summary>
    private const int MacrosOff = 3;

    private const int WordPdf = 17;
    private const int ExcelPdf = 0;
    private const int PowerPointPdf = 32;

    /// <summary>Yes and no, the way PowerPoint expects them.</summary>
    private const int Yes = -1;
    private const int No = 0;

    /// <summary>
    /// An unprotected file will not ask for a password, and a protected one fails at once. Without it
    /// Office would open an invisible prompt and wait for an answer forever.
    /// </summary>
    private const string AnyPassword = "-";

    /// <summary>An encrypted docx starts like this: a normal one is a ZIP inside.</summary>
    private static readonly byte[] EncryptedStart = [0xD0, 0xCF, 0x11, 0xE0];

    public static void SaveAsPdf(string path, string extension, string tempPath)
    {
        if (IsEncrypted(path, extension))
            throw new JobException(ErrorCode.Protected);

        try
        {
            switch (extension)
            {
                case ".xlsx" or ".xls" or ".ods":
                    SaveTable(path, tempPath);
                    break;

                case ".pptx" or ".ppt" or ".odp":
                    SaveSlides(path, tempPath);
                    break;

                default:
                    SaveText(path, tempPath);
                    break;
            }
        }
        catch (COMException error)
        {
            Log.Write($"{path}\n{error}");
            throw new JobException(ErrorCode.BrokenFile);
        }
        finally
        {
            // Office closes only when all its objects are released, and .NET holds them.
            GC.Collect();
            GC.WaitForPendingFinalizers();
        }
    }

    private static bool IsEncrypted(string path, string extension)
    {
        if (extension is not (".docx" or ".xlsx" or ".pptx"))
            return false;

        using var file = File.OpenRead(path);
        var start = new byte[EncryptedStart.Length];
        file.ReadAtLeast(start, start.Length, throwOnEndOfStream: false);

        return start.SequenceEqual(EncryptedStart);
    }

    private static void SaveText(string path, string tempPath)
    {
        var word = Start("Word.Application");
        try
        {
            word.DisplayAlerts = 0;
            word.AutomationSecurity = MacrosOff;
            var document = word.Documents.Open(
                FileName: path,
                ConfirmConversions: false,
                ReadOnly: true,
                AddToRecentFiles: false,
                PasswordDocument: AnyPassword,
                Visible: false
            );
            document.ExportAsFixedFormat(tempPath, WordPdf);
            document.Close(false);
        }
        finally
        {
            word.Quit(false);
        }
    }

    private static void SaveTable(string path, string tempPath)
    {
        var excel = Start("Excel.Application");
        try
        {
            excel.DisplayAlerts = false;
            excel.AutomationSecurity = MacrosOff;
            var book = excel.Workbooks.Open(
                Filename: path,
                UpdateLinks: 0,
                ReadOnly: true,
                Password: AnyPassword,
                AddToMru: false
            );
            book.ExportAsFixedFormat(ExcelPdf, tempPath);
            book.Close(false);
        }
        finally
        {
            excel.Quit();
        }
    }

    /// <summary>
    /// ⚠️ There is always one PowerPoint per computer: we get the one the user may already be working
    /// in. We close it only if it is empty and invisible, which means we started it.
    /// </summary>
    private static void SaveSlides(string path, string tempPath)
    {
        var powerPoint = Start("PowerPoint.Application");
        var previousSecurity = powerPoint.AutomationSecurity;
        try
        {
            powerPoint.AutomationSecurity = MacrosOff;
            var slides = powerPoint.Presentations.Open(
                FileName: $"{path}::{AnyPassword}",
                ReadOnly: Yes,
                Untitled: No,
                WithWindow: No
            );
            slides.SaveAs(tempPath, PowerPointPdf);
            slides.Close();
        }
        finally
        {
            powerPoint.AutomationSecurity = previousSecurity;
            if (powerPoint.Presentations.Count == 0 && powerPoint.Visible == No)
                powerPoint.Quit();
        }
    }

    private static dynamic Start(string name)
    {
        var type = Type.GetTypeFromProgID(name) ?? throw new JobException(ErrorCode.NoOffice);

        return Activator.CreateInstance(type)!;
    }
}
