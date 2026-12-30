using System.IO.Compression;

using FileRing.Documents;
using FileRing.Media;
using FileRing.Tests.Jobs;

namespace FileRing.Tests.Documents;

[Collection(DocumentSamples.OneByOne)]
public class BookJobTests(DocumentSamples samples)
{
    /// <summary>If the app guessed the encoding wrong, Russian letters would turn into question marks.</summary>
    [Fact]
    public async Task Old_russian_text_is_readable_in_pdf()
    {
        var text = DocumentSamples.TextOf(await JobRunner.Make([samples.OldText], To(".pdf")));

        Assert.Contains("Привет, мир", text);
        Assert.Contains("отступ <и> знаки", text);
    }

    [Fact]
    public async Task Markdown_becomes_a_pdf_with_its_picture()
    {
        var result = await JobRunner.Make([samples.Markdown], To(".pdf"));

        using var file = PdfFile.Open(result);
        Assert.Contains("Heading", file.TextOf(0));
        Assert.DoesNotContain("**", file.TextOf(0));
        Assert.Single(Enumerable.Range(0, file.PageCount).SelectMany(file.PictureSizes));
    }

    [Fact]
    public async Task Web_page_is_printed_to_pdf()
    {
        var text = DocumentSamples.TextOf(await JobRunner.Make([samples.Page], To(".pdf")));

        Assert.Contains("Второй", text);
    }

    /// <summary>A stranger's page must not drag files from nearby folders or its own code into the book.</summary>
    [Fact]
    public async Task Broken_web_page_becomes_a_clean_book()
    {
        var book = await Read(await JobRunner.Make([samples.Page], To(".epub")));
        var text = Assert.Single(book.Chapters).Body.Value;

        Assert.Contains("Второй", text);
        Assert.DoesNotContain("not text", text);
        Assert.Empty(book.Pictures);
    }

    [Fact]
    public async Task Fb2_becomes_an_epub_with_chapters_and_cover()
    {
        var result = await JobRunner.Make([samples.Fb2], To(".epub"));

        await using (var zip = await ZipFile.OpenReadAsync(result, TestContext.Current.CancellationToken))
        {
            Assert.Equal("mimetype", zip.Entries[0].FullName);
            Assert.Equal(zip.Entries[0].Length, zip.Entries[0].CompressedLength);
        }

        var book = await Read(result);
        Assert.Equal(("Моя книга", "Иван Петров"), (book.Title, book.Author));
        Assert.Equal(["", "Глава первая", "Глава вторая"], book.Chapters.Select(chapter => chapter.Title));
        Assert.Contains("Жили-были.", book.Chapters[1].Body.Value);
        Assert.Single(book.Pictures);
    }

    [Fact]
    public async Task Epub_becomes_plain_text_in_reading_order()
    {
        var result = await JobRunner.Make([samples.Epub], To(".txt"));
        var text = await File.ReadAllTextAsync(result, TestContext.Current.CancellationToken);

        Assert.Equal(
            ["Start", "One\u00a0two", "Finale — done"],
            text.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries)
        );
    }

    [Fact]
    public async Task Epub_becomes_a_pdf_with_its_picture()
    {
        var result = await JobRunner.Make([samples.Epub], To(".pdf"));

        using var file = PdfFile.Open(result);
        Assert.Contains("Finale", file.TextOf(file.PageCount - 1));
        Assert.Single(Enumerable.Range(0, file.PageCount).SelectMany(file.PictureSizes));
    }

    private static Task<Book> Read(string path) =>
        BookReader.Read(path, ".epub", tempStem: "", TestContext.Current.CancellationToken);

    private static Operation To(string extension) =>
        new(OperationType.Convert) { Extension = extension };
}
