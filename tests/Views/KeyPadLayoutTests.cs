using System.Windows;

using FileRing.Ring;
using FileRing.Views;

using Xunit;

namespace FileRing.Tests.Views;

public class KeyPadLayoutTests
{
    private static readonly Size Pad = new(436, 370);

    private static readonly RingChoice[] Actions = RingMenu.For([TestFiles.Video()], [10, 20, 50]);

    [Theory]
    [InlineData(1)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(5)]
    public void Keys_fill_the_whole_pad(int count)
    {
        var keys = KeyPadLayout.Keys(count, Pad);

        Assert.Equal(Pad.Height, keys.Max(key => key.Bottom), precision: 3);
        Assert.Equal(Pad.Width, keys[^1].Right, precision: 3);
    }

    [Fact]
    public void Keys_do_not_overlap()
    {
        var keys = KeyPadLayout.Keys(5, Pad);

        for (var first = 0; first < keys.Length; first++)
        {
            for (var second = first + 1; second < keys.Length; second++)
                Assert.False(keys[first].IntersectsWith(keys[second]));
        }
    }

    [Fact]
    public void Four_formats_do_not_fit_in_a_row_of_a_narrow_key()
    {
        var parts = KeyPadLayout.Parts(new Rect(0, 0, 214, 90), 4);

        Assert.Equal(2, parts.Select(part => part.Y).Distinct().Count());
    }

    [Fact]
    public void Mouse_over_the_first_key_picks_the_mode_under_it()
    {
        Assert.Equal([0, 0], KeyPadLayout.Aim(Actions, Pad, new Point(20, 60)));
        Assert.Equal([0, 2], KeyPadLayout.Aim(Actions, Pad, new Point(420, 60)));
    }

    /// <summary>As in the ring: smaller resolutions sit under a level.</summary>
    [Fact]
    public void Mouse_lower_on_a_mode_picks_a_smaller_resolution()
    {
        Assert.Equal([0, 1, 0], KeyPadLayout.Aim(Actions, Pad, new Point(220, 105)));
        Assert.Equal([0, 1, 1], KeyPadLayout.Aim(Actions, Pad, new Point(220, 150)));
    }

    [Fact]
    public void Mouse_outside_the_pad_picks_nothing()
    {
        Assert.Empty(KeyPadLayout.Aim(Actions, Pad, new Point(20, -40)));
    }
}
