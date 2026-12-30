using System.Xml;
using System.Xml.Linq;

namespace FileRing.Documents;

/// <summary>FB2 is a single XML that holds both the text and the pictures.</summary>
public static class Fb2Reader
{
    private const int LastHeading = 6;

    /// <summary>What an element turns into. The others are handled separately.</summary>
    private static readonly Dictionary<string, string> Names = new()
    {
        ["p"] = "p",
        ["v"] = "p",
        ["subtitle"] = "h4",
        ["emphasis"] = "em",
        ["strong"] = "strong",
        ["strikethrough"] = "s",
        ["sub"] = "sub",
        ["sup"] = "sup",
        ["code"] = "code",
        ["cite"] = "blockquote",
        ["epigraph"] = "blockquote",
        ["poem"] = "blockquote",
        ["stanza"] = "div",
        ["annotation"] = "div",
        ["text-author"] = "p",
        ["date"] = "p",
        ["table"] = "table",
        ["tr"] = "tr",
        ["td"] = "td",
        ["th"] = "th"
    };

    public static Book Read(string path)
    {
        // The encoding is recorded in the file itself, so XML reads it, not us.
        var settings = new XmlReaderSettings { DtdProcessing = DtdProcessing.Ignore, XmlResolver = null };
        using var reader = XmlReader.Create(path, settings);
        var root = XDocument.Load(reader, LoadOptions.PreserveWhitespace).Root!;

        var info = Find(root, "title-info").FirstOrDefault();
        var book = new Book
        {
            Title = ValueOf(info, "book-title") ?? Path.GetFileNameWithoutExtension(path),
            Author = AuthorOf(info),
            Language = ValueOf(info, "lang") ?? "ru"
        };
        foreach (var binary in Find(root, "binary"))
            AddPicture(book, binary);

        if (info is not null && Find(info, "coverpage").FirstOrDefault() is { } cover)
            AddChapter(book, "", Convert(cover, depth: 1, book));

        foreach (var body in Children(root, "body"))
            AddBody(book, body);

        return book;
    }

    /// <summary>Chapters are top-level sections. What comes before the first one goes separately.</summary>
    private static void AddBody(Book book, XElement body)
    {
        var opening = new XElement(body);
        Children(opening, "section").Remove();
        AddChapter(book, TitleOf(body), Convert(opening, depth: 1, book));

        foreach (var section in Children(body, "section"))
            AddChapter(book, TitleOf(section), Convert(section, depth: 2, book));
    }

    private static void AddChapter(Book book, string title, IEnumerable<object> content)
    {
        var body = new XElement("body", content);
        if (body.Value.Trim() != "" || body.Descendants("img").Any())
            book.Chapters.Add(new BookChapter(title, body));
    }

    private static List<object> Convert(XElement parent, int depth, Book book)
    {
        var result = new List<object>();
        foreach (var node in parent.Nodes())
        {
            if (node is XText text)
                result.Add(new XText(text.Value));
            else if (node is XElement element)
                result.AddRange(ConvertElement(element, depth, book));
        }

        return result;
    }

    private static IEnumerable<object> ConvertElement(XElement element, int depth, Book book)
    {
        var name = element.Name.LocalName;
        switch (name)
        {
            case "title":
                return [HeadingOf(element, depth, book)];

            case "section":
                return [new XElement("div", Convert(element, depth + 1, book))];

            case "empty-line":
                return [new XElement("p", "\u00a0")];

            case "image":
                var key = AddressOf(element).TrimStart('#');
                return book.Pictures.ContainsKey(key)
                    ? [new XElement("img", new XAttribute("src", key), new XAttribute("alt", ""))]
                    : [];

            case "a" when AddressOf(element).StartsWith("http"):
                var address = new XAttribute("href", AddressOf(element));
                return [new XElement("a", address, Convert(element, depth, book))];

            default:
                var content = Convert(element, depth, book);
                return Names.TryGetValue(name, out var tag) ? [new XElement(tag, content)] : content;
        }
    }

    /// <summary>A heading of several lines: they stay separate lines and are not glued together.</summary>
    private static XElement HeadingOf(XElement title, int depth, Book book)
    {
        var heading = new XElement($"h{Math.Min(depth, LastHeading)}");
        foreach (var line in Children(title, "p"))
        {
            if (heading.Nodes().Any())
                heading.Add(new XElement("br"));

            heading.Add(Convert(line, depth, book));
        }

        return heading;
    }

    private static void AddPicture(Book book, XElement binary)
    {
        var data = System.Convert.FromBase64String(binary.Value);
        var type = binary.Attribute("content-type")?.Value.Replace("image/jpg", "image/jpeg");

        if (binary.Attribute("id")?.Value is { } id && BookPicture.Create(data, type) is { } picture)
            book.Pictures[id] = picture;
    }

    private static string AuthorOf(XElement? info)
    {
        if (info is null || Children(info, "author").FirstOrDefault() is not { } author)
            return "";

        string[] parts = ["first-name", "middle-name", "last-name"];

        return string.Join(' ', parts.Select(part => ValueOf(author, part)).Where(part => part is not null));
    }

    private static string TitleOf(XElement section)
    {
        if (Children(section, "title").FirstOrDefault() is not { } title)
            return "";

        return string.Join(". ", Children(title, "p").Select(line => line.Value.Trim().TrimEnd('.')));
    }

    private static string AddressOf(XElement element) =>
        element.Attributes().FirstOrDefault(item => item.Name.LocalName == "href")?.Value ?? "";

    private static IEnumerable<XElement> Children(XElement parent, string name) =>
        parent.Elements().Where(element => element.Name.LocalName == name);

    private static IEnumerable<XElement> Find(XElement parent, string name) =>
        parent.Descendants().Where(element => element.Name.LocalName == name);

    private static string? ValueOf(XElement? parent, string name)
    {
        var value = parent is null ? null : Children(parent, name).FirstOrDefault()?.Value.Trim();

        return value == "" ? null : value;
    }
}
