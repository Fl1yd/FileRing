using System.IO.Compression;
using System.Text;

using FileRing.Core;
using FileRing.Documents;

using ImageMagick;

namespace FileRing.Tests.Documents;

/// <summary>Books, notes and PDFs for checks. Also made on the spot, once for all tests.</summary>
public sealed class DocumentSamples : IAsyncLifetime
{
    /// <summary>A shared queue: Edge and Office do not like two jobs at once.</summary>
    public const string OneByOne = "documents";

    private static readonly string Folder = Path.Combine(DataFolder.Root, "documents");

    /// <summary>In the old Russian encoding, like files from Notepad.</summary>
    public string OldText { get; } = Path.Combine(Folder, "note.txt");

    public string Markdown { get; } = Path.Combine(Folder, "description.md");

    public string Page { get; } = Path.Combine(Folder, "page.html");

    public string Fb2 { get; } = Path.Combine(Folder, "book.fb2");

    public string Epub { get; } = Path.Combine(Folder, "novel.epub");

    /// <summary>Three pages: text, a large photo and text again.</summary>
    public string Pdf { get; } = Path.Combine(Folder, "report.pdf");

    /// <summary>One page with only a picture on it.</summary>
    public string Scan { get; } = Path.Combine(Folder, "scan.pdf");

    public string ProtectedPdf { get; } = Path.Combine(Folder, "with password.pdf");

    /// <summary>A Russian name on purpose: links inside books encode it, and it has to be found anyway.</summary>
    public string Picture { get; } = Path.Combine(Folder, "фото.jpg");

    public async ValueTask InitializeAsync()
    {
        if (Directory.Exists(Folder))
            Directory.Delete(Folder, recursive: true);

        Directory.CreateDirectory(Folder);
        DrawPicture();
        WriteTexts();
        WriteEpub();
        WriteProtectedPdf();
        await PrintPdf();
    }

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    public static string TextOf(string pdfPath)
    {
        using var file = PdfFile.Open(pdfPath);

        return string.Join('\n', Enumerable.Range(0, file.PageCount).Select(file.TextOf));
    }

    private void DrawPicture()
    {
        using var picture = new MagickImage("plasma:red-blue", 2400, 1600);
        picture.Quality = 97;
        picture.Write(Picture);
    }

    private void WriteTexts()
    {
        System.Text.Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        File.WriteAllText(OldText, "Привет, мир\r\n  отступ <и> знаки", System.Text.Encoding.GetEncoding(1251));

        File.WriteAllText(
            Markdown,
            "# Heading\n\nA **bold** word and a link.\n\n- first\n- second\n\n![photo](фото.jpg)\n"
        );

        // Tags are left unclosed on purpose, and the picture is outside the folder: it must not get
        // into the book.
        File.WriteAllText(
            Page,
            "<!DOCTYPE html><meta charset=utf-8><title>Page</title><style>p{color:red}</style>"
            + "<h1>Кривая&nbsp;страница<p>Первый<br>абзац<p>Второй<img src=\"../samples/снимок.png\">"
            + "<script>document.title = 'not text'</script>"
        );

        File.WriteAllText(
            Fb2,
            $"""
            <?xml version="1.0" encoding="utf-8"?>
            <FictionBook xmlns="http://www.gribuser.ru/xml/fictionbook/2.0" xmlns:l="http://www.w3.org/1999/xlink">
              <description><title-info>
                <author><first-name>Иван</first-name><last-name>Петров</last-name></author>
                <book-title>Моя книга</book-title><lang>ru</lang>
                <coverpage><image l:href="#cover.jpg"/></coverpage>
              </title-info></description>
              <body>
                <section><title><p>Глава первая</p></title><p>Жили-<emphasis>были</emphasis>.</p></section>
                <section><title><p>Глава вторая</p></title><p>Конец.</p></section>
              </body>
              <binary id="cover.jpg" content-type="image/jpeg">{Convert.ToBase64String(File.ReadAllBytes(Picture))}</binary>
            </FictionBook>
            """
        );
    }

    private void WriteEpub()
    {
        using var zip = ZipFile.Open(Epub, ZipArchiveMode.Create);
        Add("mimetype", "application/epub+zip");
        Add(
            "META-INF/container.xml",
            "<container><rootfiles><rootfile full-path=\"book/content.opf\"/></rootfiles></container>"
        );
        Add(
            "book/content.opf",
            """
            <package xmlns:dc="http://purl.org/dc/elements/1.1/">
              <metadata><dc:title>Novel</dc:title><dc:creator>Author</dc:creator></metadata>
              <manifest>
                <item id="b" href="text/second%20part.xhtml"/><item id="a" href="text/first.xhtml"/>
              </manifest>
              <spine><itemref idref="a"/><itemref idref="b"/></spine>
            </package>
            """
        );
        Add(
            "book/text/first.xhtml",
            "<!DOCTYPE html><html><body><h2>Start</h2><p>One&nbsp;two</p>"
            + "<img src=\"../images/a.jpg\" alt=\"\"/></body></html>"
        );
        Add("book/text/second part.xhtml", "<html><body><p>Finale &mdash; done</p></body></html>");
        zip.CreateEntryFromFile(Picture, "book/images/a.jpg");

        void Add(string name, string text)
        {
            using var writer = new StreamWriter(zip.CreateEntry(name).Open());
            writer.Write(text);
        }
    }

    /// <summary>No password fits here, but that is enough for a refusal.</summary>
    private void WriteProtectedPdf()
    {
        var key = new string('0', 64);
        var text = new StringBuilder("%PDF-1.4\n");
        string[] objects =
        [
            "<</Type/Catalog/Pages 2 0 R>>",
            "<</Type/Pages/Count 0/Kids[]>>",
            $"<</Filter/Standard/V 1/R 2/P -4/O<{key}>/U<{key}>>>"
        ];
        var places = new List<int>();
        for (var index = 0; index < objects.Length; index++)
        {
            places.Add(text.Length);
            text.Append($"{index + 1} 0 obj\n{objects[index]}\nendobj\n");
        }

        var table = text.Length;
        text.Append("xref\n0 4\n0000000000 65535 f \n");
        foreach (var place in places)
            text.Append($"{place:0000000000} 00000 n \n");

        text.Append($"trailer\n<</Size 4/Root 1 0 R/Encrypt 3 0 R/ID[<00><00>]>>\nstartxref\n{table}\n%%EOF");
        File.WriteAllText(ProtectedPdf, text.ToString());
    }

    private async Task PrintPdf()
    {
        const string picture = "<img src=\"фото.jpg\" style=\"width:100%\">";
        const string breakPage = "<div style=\"page-break-before:always\"></div>";

        await Print($"<p>Opening page{breakPage}{picture}{breakPage}<p>Last page", Pdf);
        await Print(picture, Scan);
    }

    private static async Task Print(string body, string pdfPath)
    {
        var page = Path.Combine(Folder, "to print.html");
        await File.WriteAllTextAsync(page, $"<!DOCTYPE html><meta charset=utf-8><body>{body}");
        await Edge.Print(page, pdfPath, CancellationToken.None);
    }
}
