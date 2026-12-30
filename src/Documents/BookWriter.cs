using System.Text;
using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace FileRing.Documents;

/// <summary>Writes a book as a single page for printing or as plain text.</summary>
public static partial class BookWriter
{
    /// <summary>One look for all books: other people's styles are made for other reader apps.</summary>
    public const string Style =
        """
        body { font-family: Georgia, "Times New Roman", serif; line-height: 1.5; }
        h1, h2, h3, h4, h5, h6 { line-height: 1.25; page-break-after: avoid; }
        p { margin: 0 0 0.6em; }
        img { max-width: 100%; }
        pre { white-space: pre-wrap; }
        pre, code { font-family: Consolas, monospace; font-size: 0.9em; }
        blockquote { margin: 0.8em 0 0.8em 1.5em; }
        table { border-collapse: collapse; }
        td, th { border: 1px solid #999; padding: 0.3em 0.6em; }
        .plain p { margin: 0; min-height: 1.5em; white-space: pre-wrap; }
        """;

    private const string PrintStyle =
        """
        @page { size: A4; margin: 18mm; }
        body { margin: 0; font-size: 11.5pt; }
        img { max-height: 250mm; }
        .chapter + .chapter { page-break-before: always; }
        """;

    /// <summary>Load and run nothing: the page already has everything it needs.</summary>
    private const string Policy = "default-src 'none'; img-src data:; style-src 'unsafe-inline'";

    private static readonly HashSet<string> Blocks =
    [
        "p", "div", "h1", "h2", "h3", "h4", "h5", "h6", "blockquote", "pre", "hr", "li",
        "tr", "dt", "dd", "figure", "figcaption", "caption", "table", "ul", "ol", "dl"
    ];

    /// <summary>A blank line follows them, so paragraphs are visible in plain text too.</summary>
    private static readonly HashSet<string> Spaced =
    [
        "p", "h1", "h2", "h3", "h4", "h5", "h6", "blockquote", "pre", "table", "ul", "ol", "dl"
    ];

    public static void SavePage(Book book, string path)
    {
        var chapters = book.Chapters.Select(chapter => new XElement(
            "div",
            new XAttribute("class", $"chapter {chapter.Body.Attribute("class")?.Value}"),
            WithPictures(chapter.Body, book).Nodes()
        ));
        var page = new XElement(
            "html",
            new XAttribute("lang", book.Language),
            new XElement(
                "head",
                new XElement("meta", new XAttribute("charset", "utf-8")),
                new XElement(
                    "meta",
                    new XAttribute("http-equiv", "Content-Security-Policy"),
                    new XAttribute("content", Policy)
                ),
                new XElement("title", book.Title),
                new XElement("style", Style + PrintStyle)
            ),
            new XElement("body", chapters)
        );

        File.WriteAllText(path, "<!DOCTYPE html>" + ToHtml(page));
    }

    public static void SaveText(Book book, string path)
    {
        var text = new StringBuilder();
        foreach (var chapter in book.Chapters)
        {
            AddText(text, chapter.Body, isPreformatted: chapter.Body.Attribute("class") is not null);
            text.Append("\n\n");
        }

        var result = ExtraLines().Replace(text.ToString(), "\n\n").Trim();
        File.WriteAllText(path, result.ReplaceLineEndings(Environment.NewLine) + Environment.NewLine);
    }

    /// <summary>
    /// An empty <c>&lt;div /&gt;</c> is valid XML, but HTML treats it as unclosed. So only the
    /// elements meant to be empty stay empty.
    /// </summary>
    private static string ToHtml(XElement page)
    {
        foreach (var element in page.Descendants().Where(item => item.IsEmpty))
        {
            if (element.Name.LocalName is not ("meta" or "img" or "br" or "hr"))
                element.Value = "";
        }

        return page.ToString(SaveOptions.DisableFormatting);
    }

    private static XElement WithPictures(XElement body, Book book)
    {
        var copy = new XElement(body);
        foreach (var image in copy.Descendants("img"))
        {
            var picture = book.Pictures[image.Attribute("src")!.Value];
            var data = System.Convert.ToBase64String(picture.Data);
            image.SetAttributeValue("src", $"data:{picture.MediaType};base64,{data}");
        }

        return copy;
    }

    private static void AddText(StringBuilder text, XElement parent, bool isPreformatted)
    {
        foreach (var node in parent.Nodes())
        {
            if (node is XText content)
                AddWords(text, content.Value, isPreformatted);
            else if (node is XElement element)
                AddElement(text, element, isPreformatted);
        }
    }

    private static void AddElement(StringBuilder text, XElement element, bool isPreformatted)
    {
        var name = element.Name.LocalName;
        if (name == "br")
        {
            text.Append('\n');
            return;
        }

        if (Blocks.Contains(name))
            StartLine(text);

        if (name == "li")
            text.Append("• ");

        AddText(text, element, isPreformatted || name == "pre");

        if (name is "td" or "th")
            text.Append('\t');

        if (Blocks.Contains(name))
            StartLine(text);

        if (Spaced.Contains(name))
            text.Append('\n');
    }

    /// <summary>Line breaks and extra spaces mean nothing in HTML, but in text they would stay visible.</summary>
    private static void AddWords(StringBuilder text, string words, bool isPreformatted)
    {
        if (isPreformatted)
        {
            text.Append(words);
            return;
        }

        var plain = Spaces().Replace(words, " ");
        var isLineStart = text.Length == 0 || char.IsWhiteSpace(text[^1]);
        text.Append(isLineStart ? plain.TrimStart(' ') : plain);
    }

    private static void StartLine(StringBuilder text)
    {
        if (text.Length > 0 && text[^1] != '\n')
            text.Append('\n');
    }

    [GeneratedRegex("[ \t\r\n]+")]
    private static partial Regex Spaces();

    [GeneratedRegex("\n{3,}")]
    private static partial Regex ExtraLines();
}
