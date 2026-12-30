using System.Windows;
using System.Windows.Media;

using FileRing.Core;
using FileRing.Encoding;
using FileRing.Media;

namespace FileRing.Ring;

/// <summary>
/// The label of one ring segment: a word, with an icon or a size above it. It moves and shrinks as
/// a whole, so the icon doesn't drift away from the word.
/// </summary>
public sealed class RingLabel
{
    private const double IconSize = 26;
    private const double TextSize = 12;
    private const double SizeTextSize = 18;
    private const double TextSizeUnderSize = 10.5;

    /// <summary>Line centers relative to the middle of the segment.</summary>
    private const double IconTop = -23;
    private const double SizeMiddle = -9;
    private const double TextMiddle = 13;

    private readonly RingSector _sector;
    private readonly Brush _ink;
    private readonly List<(FormattedText Text, Point Corner)> _texts = [];
    private readonly (Vector Shift, double Scale)? _place;

    public RingLabel(
        RingSector sector,
        IReadOnlyList<SourceFile> files,
        RingPalette palette,
        Brush ink,
        Visual target)
    {
        _sector = sector;
        _ink = ink;

        var size = SizeOver(sector, files);
        var isAlone = sector.Choice.Icon is null && size is null;
        var textSize = size is null ? TextSize : TextSizeUnderSize;
        AddWrapped(palette.Text(sector.Choice.Label, textSize, FontWeights.Medium, ink, target), isAlone);

        if (size is not null)
            Add(palette.Text(size, SizeTextSize, FontWeights.SemiBold, ink, target), SizeMiddle);

        _place = LabelFit.Find(sector, Lines());
    }

    /// <summary>Whether the label fits entirely inside its segment.</summary>
    public bool Fits => _place is not null;

    public void Draw(DrawingContext drawing, Point center)
    {
        var (shift, scale) = _place ?? (default, 1);
        var middle = center + RingLayout.MiddleOf(_sector) + shift;
        drawing.PushTransform(new MatrixTransform(scale, 0, 0, scale, middle.X, middle.Y));

        if (_sector.Choice.Icon is { } icon)
            RingIcons.Draw(drawing, icon, IconPlace.TopLeft, IconSize, _ink);

        foreach (var (text, corner) in _texts)
            drawing.DrawText(text, corner);

        drawing.Pop();
    }

    private static Rect IconPlace => new(-IconSize / 2, IconTop, IconSize, IconSize);

    /// <summary>Only options show a size, and for a limit it is already in the name.</summary>
    private static string? SizeOver(RingSector sector, IReadOnlyList<SourceFile> files)
    {
        var operation = sector.Choice.Operation;
        if (sector.Choice.Icon is not null || sector.Level != 1 || operation.Type == OperationType.Limit)
            return null;

        return SizeEstimate.Total(operation, files) is { } size ? Texts.FileSize(size, isEstimate: true) : null;
    }

    /// <summary>Several words stack on top of each other, and a single word is never broken.</summary>
    private void AddWrapped(FormattedText text, bool isAlone)
    {
        var band = RingLayout.Bands[_sector.Level];
        var firstLineTop = (isAlone ? 0 : TextMiddle) - text.Height / 2;

        text.TextAlignment = TextAlignment.Center;
        text.MaxTextWidth = Math.Max(band.Outer - band.Inner, Math.Ceiling(text.MinWidth));
        _texts.Add((text, new Point(-text.MaxTextWidth / 2, firstLineTop)));
    }

    private void Add(FormattedText text, double middle) =>
        _texts.Add((text, new Point(-text.Width / 2, middle - text.Height / 2)));

    private List<Rect> Lines()
    {
        var lines = _texts.Select(line => InkOf(line.Text, line.Corner)).ToList();
        if (_sector.Choice.Icon is not null)
            lines.Add(IconPlace);

        return lines;
    }

    /// <summary>The letters' box: with the font's large padding it wouldn't fit.</summary>
    private static Rect InkOf(FormattedText text, Point corner)
    {
        var bottom = corner.Y + text.Height + text.OverhangAfter;

        return new Rect(-text.Width / 2, bottom - text.Extent, text.Width, text.Extent);
    }
}
