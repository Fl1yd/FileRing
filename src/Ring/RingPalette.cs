using System.Windows;
using System.Windows.Media;

using FileRing.Core;

namespace FileRing.Ring;

/// <summary>A key's color. It identifies the action before you read the label.</summary>
public enum KeyTone
{
    Orange,
    Cream,
    Yellow,
    Pink,
    Blue
}

/// <summary>
/// Paints and fonts the ring and the window keys draw themselves with. The values live in
/// <c>Tokens.xaml</c>, one set for the whole app.
/// </summary>
public sealed class RingPalette
{
    private readonly FontFamily _font = Find<FontFamily>("Font");

    /// <summary>The dark body the keys sit on.</summary>
    public Brush Body { get; } = Find<Brush>("Surface");

    /// <summary>What is needed less often: resolutions at the ring's edge.</summary>
    public Brush Quiet { get; } = Find<Brush>("KeyQuiet");

    /// <summary>The key that fires if you let go now.</summary>
    public Brush Chosen { get; } = Find<Brush>("KeyChosen");

    public Brush Ink { get; } = Find<Brush>("Ink");

    public Brush InkOnKey { get; } = Find<Brush>("InkOnKey");

    /// <summary>Darkens the frame in the ring's center so the words on it are readable.</summary>
    public Brush PictureShade { get; } = Find<Brush>("PictureShade");

    public Brush Of(KeyTone tone) => Find<Brush>($"Key{tone}");

    /// <summary>The chosen key's frame. Cream would blend into white, so there it is orange.</summary>
    public Brush EdgeOf(KeyTone tone) => Of(tone == KeyTone.Cream ? KeyTone.Orange : tone);

    /// <summary>A line to draw. <paramref name="target"/> is needed for its screen scale.</summary>
    public FormattedText Text(
        string text,
        double size,
        FontWeight weight,
        Brush ink,
        Visual target)
    {
        var typeface = new Typeface(
            _font,
            FontStyles.Normal,
            weight,
            FontStretches.Normal
        );
        var pixelsPerDip = VisualTreeHelper.GetDpi(target).PixelsPerDip;

        return new FormattedText(
            text,
            Texts.FontCulture,
            FlowDirection.LeftToRight,
            typeface,
            size,
            ink,
            pixelsPerDip
        );
    }

    private static T Find<T>(string key) => (T)Application.Current.FindResource(key);
}
