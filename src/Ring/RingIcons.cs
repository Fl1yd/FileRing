using System.Windows;
using System.Windows.Media;

namespace FileRing.Ring;

/// <summary>Action icons: lines in a 24×24 square, written as in SVG.</summary>
public static class RingIcons
{
    /// <summary>The side of the square the icons are drawn in.</summary>
    private const double Grid = 24;

    /// <summary>Four corners closing in on the center.</summary>
    public static readonly Geometry Compress = Geometry.Parse(
        "M4 9h5V4M20 9h-5V4M4 15h5v5M20 15h-5v5"
    );

    /// <summary>A gauge with a needle.</summary>
    public static readonly Geometry Limit = Geometry.Parse("M4 18a8 8 0 1 1 16 0M12 18l4-6");

    /// <summary>Two opposite arrows.</summary>
    public static readonly Geometry Format = Geometry.Parse("M4 8h15l-3-3M20 16H5l3 3");

    /// <summary>A frame with a "play" triangle.</summary>
    public static readonly Geometry Gif = Geometry.Parse("M3 5h18v14H3zM10 9l5 3-5 3z");

    /// <summary>A note. It also stands in for the picture of audio in the job list.</summary>
    public static readonly Geometry Sound = Geometry.Parse(
        "M9 18V6l10-2v12"
        + "M9 18a2.5 2.5 0 1 1-5 0 2.5 2.5 0 0 1 5 0"
        + "M19 16a2.5 2.5 0 1 1-5 0 2.5 2.5 0 0 1 5 0"
    );

    /// <summary>A small square in the corner of a big one.</summary>
    public static readonly Geometry Size = Geometry.Parse("M3 3h18v18H3zM3 12h9v9");

    /// <summary>A sheet with a folded corner.</summary>
    public static readonly Geometry Document = Geometry.Parse("M6 2h8l5 5v15H6zM14 2v5h5");

    /// <summary>Lines of text.</summary>
    public static readonly Geometry Text = Geometry.Parse("M4 6h16M4 12h16M4 18h10");

    /// <summary>A frame with a mountain.</summary>
    public static readonly Geometry Picture = Geometry.Parse("M3 5h18v14H3zM3 16l5-5 4 4 3-3 6 6");

    /// <summary>One sheet on top of another.</summary>
    public static readonly Geometry Merge = Geometry.Parse("M9 3h11v14H9zM4 7v14h12");

    /// <summary>Four sheets side by side.</summary>
    public static readonly Geometry Pages = Geometry.Parse(
        "M4 3h6v7H4zM14 3h6v7h-6zM4 14h6v7H4zM14 14h6v7h-6z"
    );

    public static void Draw(
        DrawingContext drawing,
        Geometry icon,
        Point corner,
        double size,
        Brush ink)
    {
        var zoom = size / Grid;
        var place = new Matrix(zoom, 0, 0, zoom, corner.X, corner.Y);
        var pen = new Pen(ink, 2)
        {
            StartLineCap = PenLineCap.Round,
            EndLineCap = PenLineCap.Round,
            LineJoin = PenLineJoin.Round
        };

        drawing.PushTransform(new MatrixTransform(place));
        drawing.DrawGeometry(null, pen, icon);
        drawing.Pop();
    }
}
