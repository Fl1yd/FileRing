using System.Text;

using FileRing.Core;
using FileRing.Media;
using FileRing.Pictures;

using ImageMagick;

namespace FileRing.Documents;

/// <summary>Compresses a PDF, splits it into pictures and text, and builds one file out of several.</summary>
public static class PdfMaker
{
    /// <summary>At this density small print stays readable even after printing.</summary>
    private const double PageDotsPerInch = 200;

    private const uint PageQuality = 92;

    private const double ThumbnailDotsPerInch = 80;

    /// <summary>Enough for a palm-sized sheet at large scaling, and hundreds of pages will not fill memory.</summary>
    private const double SmallPageDotsPerInch = 30;

    /// <summary>
    /// Shrinks the pictures inside: in scans they are almost the whole size. Compression will not help
    /// pure text, and the user will see "Already well compressed".
    /// </summary>
    public static void Compress(
        string path,
        CompressionLevel level,
        string tempPath,
        Action<double> report,
        CancellationToken cancellation)
    {
        var (dotsPerInch, quality) = level switch
        {
            CompressionLevel.Best => (200.0, 80u),
            CompressionLevel.Small => (150.0, 65u),
            _ => (100.0, 45u)
        };

        using var file = PdfFile.Open(path);
        var repeated = Enumerable
            .Range(0, file.PageCount)
            .SelectMany(file.PictureSizes)
            .GroupBy(size => size)
            .Where(group => group.Count() > 1)
            .Select(group => group.Key)
            .ToHashSet();

        ForEachPage(
            file,
            report,
            cancellation,
            index => file.ShrinkPictures(index, dotsPerInch, quality, repeated)
        );
        file.Save(tempPath);
    }

    /// <summary>Returns temporary pictures in page order.</summary>
    public static List<string> ToPictures(
        string path,
        string extension,
        string tempStem,
        Action<double> report,
        CancellationToken cancellation)
    {
        var pictures = new List<string>();
        using var file = PdfFile.Open(path);

        ForEachPage(file, report, cancellation, index =>
        {
            using var page = file.Draw(index, PageDotsPerInch);
            page.Quality = PageQuality;
            page.Density = new Density(PageDotsPerInch);

            var picture = $"{tempStem}-{index}{extension}";
            page.Write(picture);
            pictures.Add(picture);
        });

        return pictures;
    }

    public static void ToText(
        string path,
        string tempPath,
        Action<double> report,
        CancellationToken cancellation)
    {
        var text = new StringBuilder();
        using var file = PdfFile.Open(path);

        ForEachPage(
            file,
            report,
            cancellation,
            index => text.AppendLine(file.TextOf(index).Trim()).AppendLine()
        );
        if (string.IsNullOrWhiteSpace(text.ToString()))
            throw new JobException(ErrorCode.NoText);

        File.WriteAllText(tempPath, text.ToString().TrimEnd() + Environment.NewLine);
    }

    /// <summary>Puts pictures and PDFs one after another.</summary>
    public static void Merge(
        IReadOnlyList<SourceFile> files,
        string tempPath,
        Action<double> report,
        CancellationToken cancellation)
    {
        using var result = PdfFile.Create();
        for (var index = 0; index < files.Count; index++)
        {
            cancellation.ThrowIfCancellationRequested();
            if (files[index].Kind == FileKind.Pdf)
            {
                using var source = PdfFile.Open(files[index].Path);
                result.Append(source);
            }
            else
            {
                var page = PictureMaker.ToPage(files[index].Path);
                result.AppendPicture(page.Jpeg, page.Width, page.Height);
            }

            report((index + 1.0) / files.Count);
        }

        result.Save(tempPath);
    }

    /// <summary>
    /// Builds a new file from the chosen pages only. Deleting the extra ones from a copy is not an
    /// option: their content would stay inside, even if invisible.
    /// </summary>
    public static void TakePages(
        string path,
        IReadOnlyList<PageChoice> pages,
        string tempPath,
        Action<double> report,
        CancellationToken cancellation)
    {
        using var source = PdfFile.Open(path);
        using var result = PdfFile.Create();
        for (var index = 0; index < pages.Count; index++)
        {
            cancellation.ThrowIfCancellationRequested();
            result.AppendPage(source, pages[index].Index, pages[index].Turns);
            report((index + 1.0) / pages.Count);
        }

        result.Save(tempPath);
    }

    /// <summary>The first page for the card, a JPEG in memory.</summary>
    public static byte[] Thumbnail(string path)
    {
        using var file = PdfFile.Open(path);

        return Thumbnail(file, index: 0, ThumbnailDotsPerInch);
    }

    /// <summary>A page for the window where pages are chosen, a JPEG in memory.</summary>
    public static byte[] SmallPage(PdfFile file, int index) => Thumbnail(file, index, SmallPageDotsPerInch);

    private static byte[] Thumbnail(PdfFile file, int index, double dotsPerInch)
    {
        using var page = file.Draw(index, dotsPerInch);

        return page.ToByteArray(MagickFormat.Jpeg);
    }

    private static void ForEachPage(
        PdfFile file,
        Action<double> report,
        CancellationToken cancellation,
        Action<int> work)
    {
        for (var index = 0; index < file.PageCount; index++)
        {
            cancellation.ThrowIfCancellationRequested();
            work(index);
            report((index + 1.0) / file.PageCount);
        }
    }
}
