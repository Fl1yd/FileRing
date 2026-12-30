using System.Windows;

using FileRing.Ring;

namespace FileRing.Views;

/// <summary>
/// Where each key is in the window. The choice is stored as in the ring: <c>[0, 1]</c> means "first
/// key, its second segment", <c>[0, 1, 0]</c> also the first resolution under it, an empty path
/// means "nothing".
/// </summary>
public static class KeyPadLayout
{
    private const double Gap = 8;
    private const double PartGap = 5;

    /// <summary>How many times taller the first key is: compressing is the most common.</summary>
    private const double FirstKeyShare = 1.8;

    /// <summary>How many times taller a level is than its resolutions: two lines vs one.</summary>
    private const double FirstRowShare = 2;

    /// <summary>Narrower, the word "WebM" doesn't fit, and segments go in two rows.</summary>
    private const double MinPartWidth = 60;

    /// <summary>The first key is full width, the rest go in pairs. A last unpaired one is wide.</summary>
    public static Rect[] Keys(int count, Size pad)
    {
        var pairRows = count / 2;
        var rowHeight = (pad.Height - Gap * pairRows) / (FirstKeyShare + pairRows);
        var firstHeight = rowHeight * FirstKeyShare;
        var halfWidth = (pad.Width - Gap) / 2;

        var keys = new Rect[count];
        keys[0] = new Rect(0, 0, pad.Width, firstHeight);
        for (var index = 1; index < count; index++)
        {
            var isRight = index % 2 == 0;
            var isAlone = index == count - 1 && !isRight;
            var row = (index - 1) / 2;

            keys[index] = new Rect(
                isRight ? halfWidth + Gap : 0,
                firstHeight + Gap + row * (rowHeight + Gap),
                isAlone ? pad.Width : halfWidth,
                rowHeight
            );
        }

        return keys;
    }

    /// <summary>The segments a key splits into under a file: levels, formats, limits.</summary>
    public static Rect[] Parts(Rect key, int count)
    {
        var fitsInRow = SizeOf(key.Width, count) >= MinPartWidth;
        var columns = fitsInRow ? count : (count + 1) / 2;
        var rows = fitsInRow ? 1 : 2;
        var width = SizeOf(key.Width, columns);
        var height = SizeOf(key.Height, rows);

        return
        [
            .. Enumerable.Range(0, count).Select(index => new Rect(
                key.X + index % columns * (width + PartGap),
                key.Y + index / columns * (height + PartGap),
                width,
                height
            ))
        ];
    }

    /// <summary>A level top down: itself at the same resolution, then smaller resolutions.</summary>
    public static Rect[] Rows(Rect part, int smallerCount)
    {
        var rowHeight = (part.Height - PartGap * smallerCount) / (FirstRowShare + smallerCount);
        var firstHeight = rowHeight * FirstRowShare;
        var smallerTop = part.Y + firstHeight + PartGap;

        return
        [
            new Rect(part.X, part.Y, part.Width, firstHeight),
            .. Enumerable.Range(0, smallerCount).Select(index => new Rect(
                part.X,
                smallerTop + index * (rowHeight + PartGap),
                part.Width,
                rowHeight
            ))
        ];
    }

    /// <summary>What is under the mouse. Outside the keys and in the gaps, nothing.</summary>
    public static int[] Aim(
        RingChoice[] actions,
        Size pad,
        Point mouse)
    {
        if (actions.Length == 0)
            return [];

        var keys = Keys(actions.Length, pad);
        var key = Array.FindIndex(keys, place => place.Contains(mouse));
        if (key < 0)
            return [];

        var children = actions[key].Children;
        if (children.Length == 0)
            return [key];

        var parts = Parts(keys[key], children.Length);
        var part = Array.FindIndex(parts, place => place.Contains(mouse));
        if (part < 0)
            return [];

        var rows = Rows(parts[part], children[part].Children.Length);
        var row = Array.FindIndex(rows, place => place.Contains(mouse));

        return row switch
        {
            < 0 => [],
            0 => [key, part],
            _ => [key, part, row - 1]
        };
    }

    private static double SizeOf(double whole, int count) => (whole - PartGap * (count - 1)) / count;
}
