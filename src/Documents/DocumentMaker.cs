using FileRing.Media;

namespace FileRing.Documents;

/// <summary>Decides who does the job on a document: Office, Edge or PDFium.</summary>
public static class DocumentMaker
{
    /// <summary>Merging into one PDF belongs here too, even if only pictures were brought.</summary>
    public static bool IsFor(SourceFile file, Operation operation) =>
        operation.Type == OperationType.Merge
        || file.Kind is FileKind.Pdf or FileKind.Office or FileKind.Text;

    public static string ResultExtension(Operation operation) =>
        operation.Type == OperationType.Convert ? operation.Extension : ".pdf";

    /// <summary>Returns temporary files. More than one only for a PDF split into pictures.</summary>
    public static async Task<IReadOnlyList<string>> Make(
        IReadOnlyList<SourceFile> files,
        Operation operation,
        string tempStem,
        Action<double> report,
        CancellationToken cancellation)
    {
        var file = files[0];
        var tempPath = tempStem + ResultExtension(operation);

        switch (operation.Type, file.Kind)
        {
            case (OperationType.Merge, _):
                PdfMaker.Merge(files, tempPath, report, cancellation);
                break;

            case (OperationType.Pages, FileKind.Pdf):
                PdfMaker.TakePages(file.Path, operation.Pages, tempPath, report, cancellation);
                break;

            case (OperationType.Compress, FileKind.Pdf):
                PdfMaker.Compress(file.Path, operation.Level, tempPath, report, cancellation);
                break;

            case (OperationType.Convert, FileKind.Pdf) when operation.Extension == ".txt":
                PdfMaker.ToText(file.Path, tempPath, report, cancellation);
                break;

            case (OperationType.Convert, FileKind.Pdf):
                return PdfMaker.ToPictures(
                    file.Path,
                    operation.Extension,
                    tempStem,
                    report,
                    cancellation
                );

            case (OperationType.Convert, FileKind.Office):
                OfficeApp.SaveAsPdf(file.Path, file.Extension, tempPath);
                break;

            case (OperationType.Convert, FileKind.Text):
                await ConvertText(file, operation.Extension, tempPath, tempStem, cancellation);
                break;

            default:
                throw new NotSupportedException($"{operation.Type} for {file.Extension}");
        }

        return [tempPath];
    }

    private static async Task ConvertText(
        SourceFile file,
        string extension,
        string tempPath,
        string tempStem,
        CancellationToken cancellation)
    {
        // A finished page is printed as is, with all its styling.
        if (extension == ".pdf" && file.Extension is ".html" or ".htm")
        {
            await Edge.Print(file.Path, tempPath, cancellation);
            return;
        }

        var book = await BookReader.Read(file.Path, file.Extension, tempStem, cancellation);
        switch (extension)
        {
            case ".pdf":
                var pagePath = $"{tempStem}-print.html";
                BookWriter.SavePage(book, pagePath);
                await Edge.Print(pagePath, tempPath, cancellation);
                break;

            case ".epub":
                EpubWriter.Save(book, tempPath);
                break;

            default:
                BookWriter.SaveText(book, tempPath);
                break;
        }
    }
}
