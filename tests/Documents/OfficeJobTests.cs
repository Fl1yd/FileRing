using FileRing.Core;
using FileRing.Media;
using FileRing.Tests.Jobs;

namespace FileRing.Tests.Documents;

/// <summary>A real Office. Where there is none, there is nothing to check, and the tests are skipped.</summary>
[Collection(DocumentSamples.OneByOne)]
public class OfficeJobTests
{
    private const string Text = "Hello from Office";
    private const string NoOffice = "Office is not installed";

    private static readonly Operation ToPdf = new(OperationType.Convert) { Extension = ".pdf" };
    private static readonly string Folder = Path.Combine(DataFolder.Root, "office");

    public static bool HasOffice => Type.GetTypeFromProgID("Word.Application") is not null;

    public OfficeJobTests() => Directory.CreateDirectory(Folder);

    [Fact(SkipUnless = nameof(HasOffice), Skip = NoOffice)]
    public async Task Word_document_becomes_pdf()
    {
        var path = NewPath("letter.docx");
        WriteWord(path, password: "");

        Assert.Contains(Text, DocumentSamples.TextOf(await JobRunner.Make([path], ToPdf)));
    }

    /// <summary>An invisible Office would ask nobody for the password, and the job would hang forever.</summary>
    [Fact(SkipUnless = nameof(HasOffice), Skip = NoOffice)]
    public async Task Protected_document_is_refused()
    {
        var path = NewPath("secret.docx");
        WriteWord(path, password: "123");

        Assert.Equal(ErrorCode.Protected, await JobRunner.RunToError(path, ToPdf));
    }

    [Fact(SkipUnless = nameof(HasOffice), Skip = NoOffice)]
    public async Task Excel_table_becomes_pdf()
    {
        var path = NewPath("table.xlsx");
        var excel = Start("Excel.Application");
        var book = excel.Workbooks.Add();
        book.Worksheets[1].Cells[1, 1].Value = Text;
        book.SaveAs(path);
        book.Close(false);
        excel.Quit();

        Assert.Contains(Text, DocumentSamples.TextOf(await JobRunner.Make([path], ToPdf)));
    }

    [Fact(SkipUnless = nameof(HasOffice), Skip = NoOffice)]
    public async Task Slides_become_pdf()
    {
        const int titleOnly = 11;
        const int noWindow = 0;

        var path = NewPath("slides.pptx");
        var powerPoint = Start("PowerPoint.Application");
        var slides = powerPoint.Presentations.Add(noWindow);
        slides.Slides.Add(1, titleOnly).Shapes[1].TextFrame.TextRange.Text = Text;
        slides.SaveAs(path);
        slides.Close();

        Assert.Contains(Text, DocumentSamples.TextOf(await JobRunner.Make([path], ToPdf)));
    }

    private static string NewPath(string name)
    {
        var path = Path.Combine(Folder, name);
        File.Delete(path);

        return path;
    }

    private static void WriteWord(string path, string password)
    {
        const int docx = 16;

        var word = Start("Word.Application");
        var document = word.Documents.Add();
        document.Content.Text = Text;
        document.SaveAs2(path, docx, false, password);
        document.Close(false);
        word.Quit(false);
    }

    private static dynamic Start(string name) =>
        Activator.CreateInstance(Type.GetTypeFromProgID(name)!)!;
}
