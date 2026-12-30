using System.IO.Compression;
using System.Xml.Linq;

namespace FileRing.Documents;

/// <summary>
/// Writes a book to EPUB 3. The old table of contents <c>toc.ncx</c> sits next to the new one:
/// without it older reader apps do not see the chapters.
/// </summary>
public static class EpubWriter
{
    private const string ContentFolder = "OEBPS";

    private static readonly XNamespace Page = "http://www.w3.org/1999/xhtml";
    private static readonly XNamespace Ops = "http://www.idpf.org/2007/ops";
    private static readonly XNamespace Package = "http://www.idpf.org/2007/opf";
    private static readonly XNamespace Info = "http://purl.org/dc/elements/1.1/";
    private static readonly XNamespace OldContents = "http://www.daisy.org/z3986/2005/ncx/";
    private static readonly XNamespace Container = "urn:oasis:names:tc:opendocument:xmlns:container";

    public static void Save(Book book, string path)
    {
        var id = $"urn:uuid:{Guid.NewGuid()}";
        var pictures = book.Pictures.Keys
            .Select((name, index) => (Name: name, File: $"picture{index + 1}{book.Pictures[name].Extension}"))
            .ToDictionary(picture => picture.Name, picture => picture.File);

        using var zip = ZipFile.Open(path, ZipArchiveMode.Create);
        // Reader apps recognize EPUB by this file: it goes first and uncompressed.
        AddText(zip, "mimetype", "application/epub+zip", CompressionLevel.NoCompression);
        AddXml(zip, "META-INF/container.xml", ContainerPage());
        AddText(zip, $"{ContentFolder}/style.css", BookWriter.Style);
        AddXml(zip, $"{ContentFolder}/content.opf", PackagePage(book, id, pictures));
        AddXml(zip, $"{ContentFolder}/nav.xhtml", ContentsPage(book));
        AddXml(zip, $"{ContentFolder}/toc.ncx", OldContentsPage(book, id));

        for (var index = 0; index < book.Chapters.Count; index++)
            AddXml(zip, $"{ContentFolder}/{FileOf(index)}", ChapterPage(book, index, pictures));

        foreach (var (name, file) in pictures)
        {
            using var target = zip.CreateEntry($"{ContentFolder}/{file}").Open();
            target.Write(book.Pictures[name].Data);
        }
    }

    private static string FileOf(int chapter) => $"chapter{chapter + 1}.xhtml";

    /// <summary>The table of contents lists chapters with titles. If there are none, the whole book.</summary>
    private static List<(string Title, string File)> Contents(Book book)
    {
        var named = book.Chapters
            .Select((chapter, index) => (chapter.Title, File: FileOf(index)))
            .Where(chapter => chapter.Title != "")
            .ToList();

        return named.Count > 0 ? named : [(book.Title, FileOf(0))];
    }

    private static XElement ContainerPage() => new(
        Container + "container",
        new XAttribute("version", "1.0"),
        new XElement(
            Container + "rootfiles",
            new XElement(
                Container + "rootfile",
                new XAttribute("full-path", $"{ContentFolder}/content.opf"),
                new XAttribute("media-type", "application/oebps-package+xml")
            )
        )
    );

    private static XElement PackagePage(
        Book book,
        string id,
        Dictionary<string, string> pictures)
    {
        const string page = "application/xhtml+xml";
        var chapters = Enumerable.Range(0, book.Chapters.Count).ToList();

        return new XElement(
            Package + "package",
            new XAttribute("version", "3.0"),
            new XAttribute("unique-identifier", "id"),
            new XElement(
                Package + "metadata",
                new XAttribute(XNamespace.Xmlns + "dc", Info),
                new XElement(Info + "identifier", new XAttribute("id", "id"), id),
                new XElement(Info + "title", book.Title),
                new XElement(Info + "language", book.Language),
                book.Author == "" ? null : new XElement(Info + "creator", book.Author),
                new XElement(
                    Package + "meta",
                    new XAttribute("property", "dcterms:modified"),
                    DateTime.UtcNow.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'")
                )
            ),
            new XElement(
                Package + "manifest",
                Item("nav", "nav.xhtml", page, new XAttribute("properties", "nav")),
                Item("ncx", "toc.ncx", "application/x-dtbncx+xml"),
                Item("style", "style.css", "text/css"),
                chapters.Select(index => Item($"chapter{index + 1}", FileOf(index), page)),
                pictures.Select(picture => Item(
                    Path.GetFileNameWithoutExtension(picture.Value),
                    picture.Value,
                    book.Pictures[picture.Key].MediaType
                ))
            ),
            new XElement(
                Package + "spine",
                new XAttribute("toc", "ncx"),
                chapters.Select(index => new XElement(
                    Package + "itemref",
                    new XAttribute("idref", $"chapter{index + 1}")
                ))
            )
        );
    }

    private static XElement Item(
        string id,
        string file,
        string mediaType,
        XAttribute? properties = null) => new(
            Package + "item",
            new XAttribute("id", id),
            new XAttribute("href", file),
            new XAttribute("media-type", mediaType),
            properties
        );

    private static XElement ContentsPage(Book book) => PageOf(
        book,
        book.Title,
        new XElement(
            Page + "nav",
            new XAttribute(XNamespace.Xmlns + "epub", Ops),
            new XAttribute(Ops + "type", "toc"),
            new XElement(
                Page + "ol",
                Contents(book).Select(chapter => new XElement(
                    Page + "li",
                    new XElement(Page + "a", new XAttribute("href", chapter.File), chapter.Title)
                ))
            )
        )
    );

    private static XElement OldContentsPage(Book book, string id) => new(
        OldContents + "ncx",
        new XAttribute("version", "2005-1"),
        new XElement(
            OldContents + "head",
            new XElement(
                OldContents + "meta",
                new XAttribute("name", "dtb:uid"),
                new XAttribute("content", id)
            )
        ),
        new XElement(OldContents + "docTitle", new XElement(OldContents + "text", book.Title)),
        new XElement(
            OldContents + "navMap",
            Contents(book).Select((chapter, index) => new XElement(
                OldContents + "navPoint",
                new XAttribute("id", $"point{index + 1}"),
                new XAttribute("playOrder", index + 1),
                new XElement(OldContents + "navLabel", new XElement(OldContents + "text", chapter.Title)),
                new XElement(OldContents + "content", new XAttribute("src", chapter.File))
            ))
        )
    );

    private static XElement ChapterPage(
        Book book,
        int index,
        Dictionary<string, string> pictures)
    {
        var chapter = book.Chapters[index];
        var body = new XElement("div", chapter.Body.Attributes(), chapter.Body.Nodes());
        foreach (var image in body.Descendants("img"))
            image.SetAttributeValue("src", pictures[image.Attribute("src")!.Value]);

        foreach (var element in body.DescendantsAndSelf())
            element.Name = Page + element.Name.LocalName;

        return PageOf(book, chapter.Title == "" ? book.Title : chapter.Title, body);
    }

    private static XElement PageOf(Book book, string title, XElement content) => new(
        Page + "html",
        new XAttribute(XNamespace.Xml + "lang", book.Language),
        new XElement(
            Page + "head",
            new XElement(Page + "title", title),
            new XElement(
                Page + "link",
                new XAttribute("rel", "stylesheet"),
                new XAttribute("type", "text/css"),
                new XAttribute("href", "style.css")
            )
        ),
        new XElement(Page + "body", content)
    );

    private static void AddXml(ZipArchive zip, string name, XElement root) => AddText(
        zip,
        name,
        "<?xml version=\"1.0\" encoding=\"utf-8\"?>\n" + root.ToString(SaveOptions.DisableFormatting)
    );

    private static void AddText(
        ZipArchive zip,
        string name,
        string text,
        CompressionLevel level = CompressionLevel.Optimal)
    {
        using var writer = new StreamWriter(zip.CreateEntry(name, level).Open());
        writer.Write(text);
    }
}
