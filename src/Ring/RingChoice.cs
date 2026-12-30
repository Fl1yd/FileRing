using System.Windows.Media;

using FileRing.Media;

namespace FileRing.Ring;

/// <summary>
/// A ring segment. <see cref="Operation"/> starts if you drop the file right on it, and
/// <see cref="Children"/> open outward if you keep moving.
/// </summary>
public sealed record RingChoice(string Label, Operation Operation)
{
    /// <summary>Only inner ring segments have one: outside, sizes take that space.</summary>
    public Geometry? Icon { get; init; }

    /// <summary>The action's color. Its options are painted the same, so theirs is not set.</summary>
    public KeyTone Tone { get; init; }

    public RingChoice[] Children { get; init; } = [];

    /// <summary>
    /// What will actually start, in words for the ring's center. For the "Compress" group it is
    /// "Small": you see the default choice before you drop the file.
    /// </summary>
    public string ResultLabel { get; init; } = Label;

    /// <summary>A group does nothing by itself and starts one of its children.</summary>
    public static RingChoice Group(
        string label,
        Geometry icon,
        KeyTone tone,
        RingChoice[] children,
        int defaultIndex = 0)
    {
        var defaultChild = children[defaultIndex];

        return new RingChoice(label, defaultChild.Operation)
        {
            Icon = icon,
            Tone = tone,
            Children = children,
            ResultLabel = defaultChild.Label
        };
    }
}
