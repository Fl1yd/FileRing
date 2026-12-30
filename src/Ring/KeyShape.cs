using System.Windows;
using System.Windows.Media;

namespace FileRing.Ring;

/// <summary>A ring key: a band piece with rounded corners. The installer uses it too.</summary>
public static class KeyShape
{
    private const double CornerRadius = 8;

    /// <summary>Rounds corners: the shape is a radius short, a round pen adds it back.</summary>
    public static Pen RoundedEdge(Brush paint) =>
        new(paint, CornerRadius * 2) { LineJoin = PenLineJoin.Round };

    /// <summary>
    /// A band arc without room for the rounding. <paramref name="sideInset"/> is in pixels, not in
    /// degrees: otherwise the gap would be wider at the outer edge than at the inner one.
    /// </summary>
    public static Geometry Create(
        Point center,
        double innerRadius,
        double outerRadius,
        double start,
        double end,
        double sideInset)
    {
        var outer = outerRadius - CornerRadius;
        var inner = innerRadius + CornerRadius;
        var outerTurn = Math.Asin((sideInset + CornerRadius) / outer);
        var innerTurn = Math.Asin((sideInset + CornerRadius) / inner);
        var isLargeArc = end - start > Math.PI;

        var shape = new StreamGeometry();
        using (var path = shape.Open())
        {
            path.BeginFigure(PointAt(center, outer, start + outerTurn), isFilled: true, isClosed: true);
            path.ArcTo(
                PointAt(center, outer, end - outerTurn),
                new Size(outer, outer),
                rotationAngle: 0,
                isLargeArc,
                SweepDirection.Clockwise,
                isStroked: true,
                isSmoothJoin: false
            );
            path.LineTo(PointAt(center, inner, end - innerTurn), isStroked: true, isSmoothJoin: false);
            path.ArcTo(
                PointAt(center, inner, start + innerTurn),
                new Size(inner, inner),
                rotationAngle: 0,
                isLargeArc,
                SweepDirection.Counterclockwise,
                isStroked: true,
                isSmoothJoin: false
            );
        }

        shape.Freeze();

        return shape;
    }

    /// <summary>Angle 0 points up and grows clockwise.</summary>
    public static Point PointAt(Point center, double radius, double angle) =>
        new(center.X + radius * Math.Sin(angle), center.Y - radius * Math.Cos(angle));
}
