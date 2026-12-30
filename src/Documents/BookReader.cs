using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;

using FileRing.Core;

using Markdig;

namespace FileRing.Documents;

/// <summary>Reads TXT, Markdown, HTML, FB2 and EPUB into the same <see cref="Book"/>.</summary>
public static partial class BookReader
{
    private const int RussianWindows = 1251;

    private static readonly MarkdownPipeline Markdown =
        new MarkdownPipelineBuilder().UseAdvancedExtensions().Build();

    /// <summary>Strict: the very first bad byte shows that this is not UTF-8.</summary>
    private static readonly UTF8Encoding StrictUtf8 = new(false, throwOnInvalidBytes: true);

    static BookReader() =>
        System.Text.Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);

    /// <summary><paramref name="tempStem"/>: the start of the name for a temporary page.</summary>
    public static async Task<Book> Read(
        string path,
        string extension,
        string tempStem,
        CancellationToken cancellation)
    {
        try
        {
            return extension switch
            {
                ".txt" => ReadText(path),
                ".fb2" => Fb2Reader.Read(path),
                ".epub" => EpubReader.Read(path),
                ".md" => await ReadPage(path, MarkdownToHtml(path), tempStem, cancellation),
                _ => await ReadPage(path, ReadAll(path), tempStem, cancellation)
            };
        }
        catch (Exception error) when (error is XmlException or InvalidDataException)
        {
            Log.Write($"{path}\n{error}");
            throw new JobException(ErrorCode.BrokenFile);
        }
    }

    /// <summary>
    /// The XML of a book. Only HTML knows names like <c>&amp;nbsp;</c>, so first we replace them with
    /// the characters themselves.
    /// </summary>
    public static XDocument ParseXml(string xml)
    {
        var plain = NamedCharacter().Replace(xml, match =>
            match.Value is "&amp;" or "&lt;" or "&gt;" or "&quot;" or "&apos;"
                ? match.Value
                : WebUtility.HtmlDecode(match.Value));
        var settings = new XmlReaderSettings { DtdProcessing = DtdProcessing.Ignore, XmlResolver = null };

        using var reader = XmlReader.Create(new StringReader(plain), settings);

        return XDocument.Load(reader, LoadOptions.PreserveWhitespace);
    }

    /// <summary>Every line becomes a paragraph, leading spaces stay.</summary>
    private static Book ReadText(string path)
    {
        var lines = ReadAll(path)
            .ReplaceLineEndings("\n")
            .TrimEnd('\n')
            .Split('\n')
            .Select(line => new XElement("p", Printable(line)));

        // pre keeps the spaces, and BookWriter gives it back the normal font.
        var book = new Book { Title = Path.GetFileNameWithoutExtension(path) };
        book.Chapters.Add(new BookChapter("", new XElement("body", new XAttribute("class", "plain"), lines)));

        return book;
    }

    /// <summary>XML does not accept control characters from old files.</summary>
    private static string Printable(string line) =>
        line.All(XmlConvert.IsXmlChar) ? line : string.Concat(line.Where(XmlConvert.IsXmlChar));

    private static string MarkdownToHtml(string path) =>
        $"<!DOCTYPE html><meta charset=\"utf-8\"><body>{Markdig.Markdown.ToHtml(ReadAll(path), Markdown)}";

    private static async Task<Book> ReadPage(
        string path,
        string html,
        string tempStem,
        CancellationToken cancellation)
    {
        var xhtml = await Edge.Parse(html, $"{tempStem}-page.html", cancellation);
        var page = ParseXml(xhtml).Root!;

        var book = new Book { Title = Path.GetFileNameWithoutExtension(path) };
        var folder = Path.GetDirectoryName(path)!;
        var body = BookCleaner.Clean(page, address => AddLocalPicture(book, folder, address));
        book.Chapters.Add(new BookChapter("", body));

        return book;
    }

    /// <summary>
    /// A picture is taken only if it lies next to the page or inside it. A stranger's address could
    /// lead to any file on the computer or to the network.
    /// </summary>
    private static string? AddLocalPicture(Book book, string folder, string address)
    {
        if (address.StartsWith("data:", StringComparison.Ordinal))
            return AddInlinePicture(book, address);

        var name = Uri.UnescapeDataString(address.Split('?', '#')[0]).Replace('/', '\\');
        if (name.Contains(':') || name.StartsWith('\\'))
            return null;

        var path = Path.GetFullPath(Path.Combine(folder, name));
        var isInside = path.StartsWith(folder.TrimEnd('\\') + '\\', StringComparison.OrdinalIgnoreCase);
        if (!isInside || !File.Exists(path))
            return null;

        return AddPicture(book, name, BookPicture.Create(File.ReadAllBytes(path), BookPicture.MediaTypeOf(path)));
    }

    private static string? AddInlinePicture(Book book, string address)
    {
        var parts = address["data:".Length..].Split(";base64,", 2);
        if (parts.Length < 2)
            return null;

        var data = Convert.FromBase64String(Uri.UnescapeDataString(parts[1]));

        return AddPicture(book, $"inline-{book.Pictures.Count}", BookPicture.Create(data, parts[0]));
    }

    private static string? AddPicture(Book book, string name, BookPicture? picture)
    {
        if (picture is null)
            return null;

        book.Pictures[name] = picture;

        return name;
    }

    /// <summary>
    /// A text file does not record its encoding. Valid UTF-8 does not happen by accident, so
    /// everything else is treated as the old Russian Windows encoding.
    /// </summary>
    private static string ReadAll(string path)
    {
        var bytes = File.ReadAllBytes(path);
        using var reader = new StreamReader(
            new MemoryStream(bytes),
            IsUtf8(bytes) ? StrictUtf8 : System.Text.Encoding.GetEncoding(RussianWindows),
            detectEncodingFromByteOrderMarks: true
        );

        return reader.ReadToEnd();
    }

    private static bool IsUtf8(byte[] bytes)
    {
        try
        {
            StrictUtf8.GetCharCount(bytes);
            return true;
        }
        catch (DecoderFallbackException)
        {
            return false;
        }
    }

    [GeneratedRegex("&[A-Za-z][A-Za-z0-9]*;")]
    private static partial Regex NamedCharacter();
}
