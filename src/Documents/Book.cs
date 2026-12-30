using System.Xml.Linq;

namespace FileRing.Documents;

/// <summary>
/// A book or a note read from any format. The text inside is always the same simple HTML, so it can
/// be written to any other format.
/// </summary>
public sealed class Book
{
    public required string Title { get; init; }

    public string Author { get; init; } = "";

    /// <summary>The reader app picks word hyphenation by it.</summary>
    public string Language { get; init; } = "ru";

    public List<BookChapter> Chapters { get; } = [];

    /// <summary>In the text, a picture is replaced by its name from here.</summary>
    public Dictionary<string, BookPicture> Pictures { get; } = [];
}

/// <param name="Title">For the table of contents. Empty: the chapter has no heading.</param>
/// <param name="Body">The <c>body</c> element, only what <see cref="BookCleaner"/> let through.</param>
public sealed record BookChapter(string Title, XElement Body);

public sealed record BookPicture(byte[] Data, string MediaType)
{
    private static readonly Dictionary<string, string> MediaTypes = new()
    {
        [".jpg"] = "image/jpeg",
        [".jpeg"] = "image/jpeg",
        [".png"] = "image/png",
        [".gif"] = "image/gif",
        [".webp"] = "image/webp",
        [".svg"] = "image/svg+xml"
    };

    public string Extension => MediaTypes.First(type => type.Value == MediaType).Key;

    /// <summary><c>null</c> if it is not a picture.</summary>
    public static string? MediaTypeOf(string path) =>
        MediaTypes.GetValueOrDefault(Path.GetExtension(path).ToLowerInvariant());

    /// <summary><c>null</c> if reader apps do not handle this kind of picture.</summary>
    public static BookPicture? Create(byte[] data, string? mediaType) =>
        mediaType is not null && MediaTypes.ContainsValue(mediaType)
            ? new BookPicture(data, mediaType)
            : null;
}
