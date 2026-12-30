using System.Windows;

namespace FileRing.Ring;

/// <summary>Where one segment is. Angle 0 points up and grows clockwise, all in radians.</summary>
public sealed record RingSector(
    RingChoice Choice,
    int Level,
    int Index,
    double Angle,
    double Width)
{
    public double Start => Angle - Width / 2;

    public double End => Angle + Width / 2;
}

/// <summary>A ring band: distances from the center.</summary>
public sealed record RingBand(double Inner, double Outer)
{
    public double Middle => (Inner + Outer) / 2;
}

/// <summary>
/// Ring geometry: where each segment is and which one is under the mouse. The choice is a path of
/// indexes: <c>[0, 1]</c> means "the first action, its second option", an empty path means "nothing".
/// </summary>
public static class RingLayout
{
    /// <summary>
    /// Actions, their options and resolutions. The second band is wide for the word "Balanced": its
    /// segment is slanted, and in a narrow one the word would stick out past the edge.
    /// </summary>
    public static readonly RingBand[] Bands = [new(96, 174), new(180, 263), new(269, 321)];

    private const double Degree = Math.PI / 180;
    private const double FullTurn = 2 * Math.PI;

    /// <summary>Band borders for the mouse: mid-gap, so segments have no dead space.</summary>
    private const double CenterEdge = 93;
    private const double ActionsEdge = 177;
    private const double OptionsEdge = 266;

    /// <summary>Slightly past the ring's edge: your hand need not stop exactly on it.</summary>
    private const double OuterEdge = 336;

    /// <summary>How far you can drift sideways from an option and still hold it.</summary>
    private const double Tolerance = 26 * Degree;

    /// <summary>All segments visible for this choice. Options fan out next to their action.</summary>
    public static List<RingSector> Sectors(RingChoice[] actions, int[] path)
    {
        var width = FullTurn / actions.Length;
        var sectors = actions
            .Select((action, index) => new RingSector(action, 0, index, index * width, width))
            .ToList();

        var parents = sectors;
        for (var level = 1; level <= path.Length; level++)
        {
            var parent = parents[path[level - 1]];
            if (parent.Choice.Children.Length == 0)
                break;

            var fan = Fan(parent, level);
            parents = level == 1 ? fan : KeepWithin(parents, fan);
            sectors.AddRange(parents);
        }

        return sectors;
    }

    /// <summary>The middle of a segment relative to the center of the ring.</summary>
    public static Vector MiddleOf(RingSector sector) =>
        new Vector(Math.Sin(sector.Angle), -Math.Cos(sector.Angle)) * Bands[sector.Level].Middle;

    /// <summary>
    /// The new choice for a mouse position relative to the center. Outer bands can only be reached
    /// through inner ones, so the previous choice <paramref name="path"/> is needed too.
    /// </summary>
    public static int[] Aim(
        RingChoice[] actions,
        int[] path,
        Vector mouse)
    {
        var distance = mouse.Length;
        var angle = Math.Atan2(mouse.X, -mouse.Y);

        if (distance < CenterEdge)
            return [];

        if (distance < ActionsEdge)
            return [ActionAt(angle, actions.Length)];

        if (distance >= OuterEdge || path.Length == 0)
            return [];

        var sectors = Sectors(actions, path);
        if (distance >= OptionsEdge && path.Length > 1 && Nearest(sectors, 2, angle) is { } side)
            return [path[0], path[1], side.Index];

        return Nearest(sectors, 1, angle) is { } option ? [path[0], option.Index] : [];
    }

    /// <summary><c>null</c> if nothing is chosen and dropping the file means cancel.</summary>
    public static RingChoice? ChosenBy(RingChoice[] actions, int[] path)
    {
        RingChoice? chosen = null;
        foreach (var index in path)
            chosen = (chosen?.Children ?? actions)[index];

        return chosen;
    }

    private static List<RingSector> Fan(RingSector parent, int level)
    {
        var children = parent.Choice.Children;
        var width = (level == 1 ? 38 : 24) * Degree;
        var firstAngle = parent.Angle - width * (children.Length - 1) / 2;

        return
        [
            .. children.Select((child, index) =>
                new RingSector(child, level, index, firstAngle + index * width, width))
        ];
    }

    /// <summary>
    /// Shifts the fan if it sticks out past the band below: for an edge level, the body under the
    /// resolutions would hang over nothing.
    /// </summary>
    private static List<RingSector> KeepWithin(List<RingSector> parents, List<RingSector> fan)
    {
        var missingAtStart = Math.Max(0, parents[0].Start - fan[0].Start);
        var extraAtEnd = Math.Max(0, fan[^1].End - parents[^1].End);
        var shift = missingAtStart - extraAtEnd;

        return [.. fan.Select(sector => sector with { Angle = sector.Angle + shift })];
    }

    private static int ActionAt(double angle, int count)
    {
        var turn = (angle + FullTurn) % FullTurn / FullTurn;

        return (int)Math.Round(turn * count) % count;
    }

    private static RingSector? Nearest(
        List<RingSector> sectors,
        int level,
        double angle)
    {
        var nearest = sectors
            .Where(sector => sector.Level == level)
            .MinBy(sector => AngleBetween(sector.Angle, angle));

        return nearest is not null && AngleBetween(nearest.Angle, angle) < Tolerance ? nearest : null;
    }

    /// <summary>Angle difference the short way: 350° to 10° is 20 degrees, not 340.</summary>
    private static double AngleBetween(double first, double second) =>
        Math.Abs(Math.IEEERemainder(first - second, FullTurn));
}
