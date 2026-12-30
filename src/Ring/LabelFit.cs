using System.Windows;

namespace FileRing.Ring;

/// <summary>
/// Finds room for a label inside a curved ring segment. Dead center, the segment's edge would clip
/// a corner of a long word, so the label shifts, and in a very narrow spot it also shrinks a bit.
/// </summary>
public static class LabelFit
{
    /// <summary>The gap between a label and the segment's edge.</summary>
    private const double Margin = 5;

    private const int ShiftStep = 2;
    private const int StepsToSide = 12;

    /// <summary>Below 80% you can no longer read it at a glance.</summary>
    private static readonly double[] Scales = [1, 0.95, 0.9, 0.85, 0.8];

    /// <summary>All shifts, from nearest to farthest.</summary>
    private static readonly Vector[] Shifts =
    [
        .. from x in Enumerable.Range(-StepsToSide, StepsToSide * 2 + 1)
           from y in Enumerable.Range(-StepsToSide, StepsToSide * 2 + 1)
           let shift = new Vector(x, y) * ShiftStep
           orderby shift.Length, Math.Abs(y)
           select shift
    ];

    /// <summary>
    /// Where to shift and how much to shrink. <paramref name="lines"/>: the label's lines and icon
    /// relative to the middle of the segment. <c>null</c> if the label can't fit at all.
    /// </summary>
    public static (Vector Shift, double Scale)? Find(RingSector sector, IReadOnlyList<Rect> lines)
    {
        var middle = RingLayout.MiddleOf(sector);
        foreach (var scale in Scales)
        {
            foreach (var shift in Shifts)
            {
                if (lines.All(line => IsInside(sector, Place(line, middle + shift, scale))))
                    return (shift, scale);
            }
        }

        return null;
    }

    private static Rect Place(Rect line, Vector middle, double scale) => new(
        middle.X + line.X * scale,
        middle.Y + line.Y * scale,
        line.Width * scale,
        line.Height * scale
    );

    private static bool IsInside(RingSector sector, Rect place)
    {
        var band = RingLayout.Bands[sector.Level];
        var nearest = new Vector(
            Math.Clamp(0, place.Left, place.Right),
            Math.Clamp(0, place.Top, place.Bottom)
        );
        Point[] corners = [place.TopLeft, place.TopRight, place.BottomLeft, place.BottomRight];

        return nearest.Length >= band.Inner + Margin
            && corners.All(corner => ((Vector)corner).Length <= band.Outer - Margin)
            && corners.All(corner => IsBetweenSides(sector, (Vector)corner));
    }

    private static bool IsBetweenSides(RingSector sector, Vector corner)
    {
        var angle = Math.Atan2(corner.X, -corner.Y);
        var turn = Math.Abs(Math.IEEERemainder(angle - sector.Angle, 2 * Math.PI));
        var toSide = sector.Width / 2 - turn;

        // Past a quarter turn, the side edge is already behind.
        return toSide > Math.PI / 2 || corner.Length * Math.Sin(toSide) >= Margin;
    }
}
