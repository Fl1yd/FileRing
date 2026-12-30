using System.Xml.Linq;

namespace FileRing.Documents;

/// <summary>
/// Keeps the text, pictures and simple formatting of someone else's page. A book does not need
/// scripts, styles and forms, and in a stranger's file they are also dangerous.
/// </summary>
public static class BookCleaner
{
    private static readonly HashSet<string> Allowed =
    [
        "p", "div", "h1", "h2", "h3", "h4", "h5", "h6", "blockquote", "pre", "hr", "br",
        "ul", "ol", "li", "dl", "dt", "dd", "figure", "figcaption",
        "table", "thead", "tbody", "tfoot", "tr", "td", "th", "caption",
        "span", "em", "strong", "b", "i", "u", "s", "sub", "sup", "code", "small"
    ];

    /// <summary>These are thrown out with their content. Other unknown ones leave what is inside.</summary>
    private static readonly HashSet<string> Removed =
    [
        "script", "style", "head", "title", "template", "iframe", "object", "embed",
        "button", "input", "select", "textarea", "audio", "video", "noscript"
    ];

    private static readonly string[] KeptAttributes = ["colspan", "rowspan", "start"];

    /// <summary>
    /// <paramref name="addPicture"/> takes a picture address and returns its name in the book.
    /// <c>null</c>: there is no picture, and no place is left for it.
    /// </summary>
    public static XElement Clean(XElement body, Func<string, string?> addPicture) =>
        new("body", CleanNodes(body, addPicture));

    private static IEnumerable<object> CleanNodes(XElement parent, Func<string, string?> addPicture) =>
        parent.Nodes().SelectMany(node => node switch
        {
            // CDATA is text too, but HTML should not have it.
            XText text => [new XText(text.Value)],
            XElement element => CleanElement(element, addPicture),
            _ => Enumerable.Empty<object>()
        });

    private static IEnumerable<object> CleanElement(XElement element, Func<string, string?> addPicture)
    {
        var name = element.Name.LocalName.ToLowerInvariant();
        if (Removed.Contains(name))
            return [];

        // The second name is for a picture inside svg: books often insert the cover this way.
        if (name is "img" or "image")
            return CleanPicture(element, addPicture);

        if (name == "a")
            return [CleanLink(element, addPicture)];

        var content = CleanNodes(element, addPicture);
        if (!Allowed.Contains(name))
            return IsBlock(name) ? [new XElement("div", content)] : content;

        var attributes = element.Attributes()
            .Where(attribute => KeptAttributes.Contains(attribute.Name.LocalName))
            .Select(attribute => new XAttribute(attribute.Name.LocalName, attribute.Value));

        return [new XElement(name, attributes, content)];
    }

    private static IEnumerable<object> CleanPicture(XElement element, Func<string, string?> addPicture)
    {
        var address = ValueOf(element, "src") ?? ValueOf(element, "href");
        if (address is null || addPicture(address) is not { } name)
            return [];

        return [new XElement("img", new XAttribute("src", name), new XAttribute("alt", ValueOf(element, "alt") ?? ""))];
    }

    /// <summary>Web links stay. Links inside the book lose their meaning: its parts are different now.</summary>
    private static XElement CleanLink(XElement element, Func<string, string?> addPicture)
    {
        var content = CleanNodes(element, addPicture);
        var address = ValueOf(element, "href") ?? "";
        var isWeb = address.StartsWith("http://") || address.StartsWith("https://");

        return isWeb
            ? new XElement("a", new XAttribute("href", address), content)
            : new XElement("span", content);
    }

    private static bool IsBlock(string name) =>
        name is "section" or "article" or "main" or "header" or "footer" or "aside" or "nav"
            or "address" or "details" or "summary" or "center";

    private static string? ValueOf(XElement element, string name) =>
        element.Attributes().FirstOrDefault(attribute => attribute.Name.LocalName == name)?.Value;
}
