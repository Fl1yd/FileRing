using FileRing.Core;
using FileRing.Documents;
using FileRing.Media;
using FileRing.Tests.Jobs;

using ImageMagick;

namespace FileRing.Tests.Documents;

[Collection(DocumentSamples.OneByOne)]
public class PdfJobTests(DocumentSamples samples)
{
    /// <summary>Smaller but all there: the user would notice a missing picture only after sending the file.</summary>
    [Fact]
    public async Task Compressed_pdf_is_smaller_and_looks_the_same()
    {
        var operation = new Operation(OperationType.Compress) { Level = CompressionLevel.Small };
        var result = await JobRunner.Run(samples.Pdf, operation);

        Assert.True(result.Size < new FileInfo(samples.Pdf).Length / 2, $"got {result.Size}");
        Assert.Equal(DocumentSamples.TextOf(samples.Pdf), DocumentSamples.TextOf(result.Path));

        using var before = PdfFile.Open(samples.Pdf);
        using var after = PdfFile.Open(result.Path);
        Assert.Equal(before.PageCount, after.PageCount);
        for (var index = 0; index < before.PageCount; index++)
        {
            using var oldPage = before.Draw(index, dotsPerInch: 50);
            using var newPage = after.Draw(index, dotsPerInch: 50);
            Assert.True(oldPage.Compare(newPage, ErrorMetric.RootMeanSquared) < 0.03);
        }
    }

    /// <summary>There is nothing to compress in text, and a copy of the same size would only confuse.</summary>
    [Fact]
    public async Task Pdf_without_pictures_is_already_small()
    {
        var pdf = await JobRunner.Make([samples.OldText], To(".pdf"));

        Assert.Equal(
            ErrorCode.AlreadySmall,
            await JobRunner.RunToError(pdf, new Operation(OperationType.Compress))
        );
    }

    [Fact]
    public async Task Pages_become_pictures_in_a_folder()
    {
        var folder = await JobRunner.Make([samples.Pdf], To(".jpg"));

        Assert.Equal(
            ["Page 1.jpg", "Page 2.jpg", "Page 3.jpg"],
            Directory.GetFiles(folder).Select(Path.GetFileName).Order()
        );
        using var page = new MagickImage(Path.Combine(folder, "Page 2.jpg"));
        Assert.True(page.Height > 2000);
    }

    /// <summary>A folder for a single picture only gets in the way.</summary>
    [Fact]
    public async Task Single_page_is_just_a_picture()
    {
        var result = await JobRunner.Make([samples.Scan], To(".png"));

        Assert.True(File.Exists(result));
        Assert.EndsWith(".png", result);
    }

    [Fact]
    public async Task Pdf_gives_its_text()
    {
        var result = await JobRunner.Make([samples.Pdf], To(".txt"));
        var text = await File.ReadAllTextAsync(result, TestContext.Current.CancellationToken);

        Assert.Contains("Opening page", text);
        Assert.Contains("Last page", text);
    }

    /// <summary>An empty file instead of an explanation would look like a bug.</summary>
    [Fact]
    public async Task Scan_has_no_text() =>
        Assert.Equal(ErrorCode.NoText, await JobRunner.RunToError(samples.Scan, To(".txt")));

    [Fact]
    public async Task Protected_pdf_is_refused() =>
        Assert.Equal(ErrorCode.Protected, await JobRunner.RunToError(samples.ProtectedPdf, To(".jpg")));

    [Fact]
    public async Task Pictures_and_pdfs_become_one_pdf()
    {
        var result = await JobRunner.Make(
            [samples.Picture, samples.Pdf, samples.Picture],
            new Operation(OperationType.Merge)
        );

        using var file = PdfFile.Open(result);
        Assert.Equal(5, file.PageCount);
        Assert.Contains("Opening page", file.TextOf(1));

        using var first = file.Draw(0, dotsPerInch: 50);
        using var picture = new MagickImage(samples.Picture);
        picture.Resize(new MagickGeometry(first.Width, first.Height) { IgnoreAspectRatio = true });
        Assert.True(first.Compare(picture, ErrorMetric.RootMeanSquared) < 0.03);
    }

    [Fact]
    public async Task Chosen_pages_become_a_new_pdf()
    {
        var operation = new Operation(OperationType.Pages) { Pages = [new(0, 0), new(2, 1)] };
        var result = await JobRunner.Make([samples.Pdf], operation);

        Assert.StartsWith($"report ({Texts.TagPages})", Path.GetFileName(result));
        using var file = PdfFile.Open(result);
        Assert.Equal(2, file.PageCount);
        Assert.Contains("Opening page", file.TextOf(0));
        Assert.Contains("Last page", file.TextOf(1));

        using var straight = file.Draw(0, dotsPerInch: 50);
        using var turned = file.Draw(1, dotsPerInch: 50);
        Assert.True(straight.Height > straight.Width);
        Assert.True(turned.Width > turned.Height);
    }

    /// <summary>Removed content must not travel with the file: the report loses the page with the picture.</summary>
    [Fact]
    public async Task Removed_page_leaves_nothing_inside()
    {
        var operation = new Operation(OperationType.Pages) { Pages = [new(0, 0), new(2, 0)] };
        var result = await JobRunner.Make([samples.Pdf], operation);

        Assert.True(new FileInfo(result).Length < new FileInfo(samples.Pdf).Length / 5);
    }

    private static Operation To(string extension) =>
        new(OperationType.Convert) { Extension = extension };
}
