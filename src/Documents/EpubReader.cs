using System.IO.Compression;
using System.Xml.Linq;

namespace FileRing.Documents;

/// <summary>EPUB is a ZIP with XHTML pages and a list of the order to read them in.</summary>
public static class EpubReader
{
    private static readonly string[] Headings = ["h1", "h2", "h3"];

    public static Book Read(string path)
    {
        using var zip = ZipFile.OpenRead(path);

        var container = ReadXml(zip, "META-INF/container.xml");
        var packagePath = Find(container, "rootfile").First().Attribute("full-path")!.Value;
        var package = ReadXml(zip, packagePath);

        var book = new Book
        {
            Title = ValueOf(package, "title") ?? Path.GetFileNameWithoutExtension(path),
            Author = ValueOf(package, "creator") ?? "",
            Language = ValueOf(package, "language") ?? "ru"
        };
        var pages = Find(package, "item").ToDictionary(
            item => item.Attribute("id")!.Value,
            item => Resolve(packagePath, item.Attribute("href")!.Value)
        );
        foreach (var reference in Find(package, "itemref"))
            AddChapter(book, zip, pages[reference.Attribute("idref")!.Value]);

        return book;
    }

    private static void AddChapter(Book book, ZipArchive zip, string pagePath)
    {
        var body = Find(ReadXml(zip, pagePath), "body").First();
        var clean = BookCleaner.Clean(body, address => AddPicture(book, zip, Resolve(pagePath, address)));

        var heading = clean.Descendants().FirstOrDefault(item => Headings.Contains(item.Name.LocalName));
        book.Chapters.Add(new BookChapter(heading?.Value.Trim() ?? "", clean));
    }

    private static string? AddPicture(Book book, ZipArchive zip, string path)
    {
        if (book.Pictures.ContainsKey(path))
            return path;

        if (zip.GetEntry(path) is not { } entry)
            return null;

        using var source = entry.Open();
        using var data = new MemoryStream();
        source.CopyTo(data);
        if (BookPicture.Create(data.ToArray(), BookPicture.MediaTypeOf(path)) is not { } picture)
            return null;

        book.Pictures[path] = picture;

        return path;
    }

    private static XDocument ReadXml(ZipArchive zip, string path)
    {
        var entry = zip.GetEntry(path) ?? throw new InvalidDataException($"The book has no {path}");
        using var reader = new StreamReader(entry.Open());

        return BookReader.ParseXml(reader.ReadToEnd());
    }

    /// <summary>An address inside a book is relative to the page it is on.</summary>
    private static string Resolve(string pagePath, string address)
    {
        var root = new Uri("book:///");

        return Uri.UnescapeDataString(new Uri(new Uri(root, pagePath), address).AbsolutePath).TrimStart('/');
    }

    private static IEnumerable<XElement> Find(XDocument document, string name) =>
        document.Descendants().Where(element => element.Name.LocalName == name);

    private static string? ValueOf(XDocument package, string name) =>
        Find(package, name).Select(element => element.Value.Trim()).FirstOrDefault(value => value != "");
}
