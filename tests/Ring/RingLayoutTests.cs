using System.Windows;

using FileRing.Ring;

namespace FileRing.Tests.Ring;

public class RingLayoutTests
{
    private const double ActionsRadius = 135;
    private const double OptionsRadius = 215;
    private const double SidesRadius = 293;

    private static readonly RingChoice[] Actions = RingMenu.For([TestFiles.Video()], [10, 20, 50]);

    /// <summary>The middle of the ring always cancels: bring the file back and nothing happens.</summary>
    [Fact]
    public void Center_cancels() => Assert.Empty(RingLayout.Aim(Actions, [0, 1], new Vector(10, 10)));

    [Fact]
    public void Far_away_cancels() => Assert.Empty(RingLayout.Aim(Actions, [0, 1], new Vector(0, -400)));

    [Fact]
    public void First_action_is_on_top() =>
        Assert.Equal([0], RingLayout.Aim(Actions, [], new Vector(0, -ActionsRadius)));

    /// <summary>
    /// Every visible segment can be picked by moving to it from the middle. A miss would mean that
    /// an action is drawn but cannot be started.
    /// </summary>
    [Fact]
    public void Every_visible_part_can_be_reached()
    {
        for (var action = 0; action < Actions.Length; action++)
        {
            AssertReached([action], ActionsRadius);

            for (var option = 0; option < Actions[action].Children.Length; option++)
            {
                AssertReached([action, option], OptionsRadius);

                for (var side = 0; side < Actions[action].Children[option].Children.Length; side++)
                    AssertReached([action, option, side], SidesRadius);
            }
        }
    }

    /// <summary>Otherwise the ring's dark body hangs into nothing beside the outermost level.</summary>
    [Fact]
    public void Resolutions_never_stick_out_past_the_modes()
    {
        for (var mode = 0; mode < Actions[0].Children.Length; mode++)
        {
            var sectors = RingLayout.Sectors(Actions, [0, mode]).ToLookup(sector => sector.Level);

            Assert.True(sectors[2].First().Start >= sectors[1].First().Start - 0.001);
            Assert.True(sectors[2].Last().End <= sectors[1].Last().End + 0.001);
        }
    }

    /// <summary>GIF hides nothing inside: past it is already cancel, not someone else's option.</summary>
    [Fact]
    public void Action_without_options_ends_at_its_edge()
    {
        const int gif = 3;
        var angle = RingLayout.Sectors(Actions, [])[gif].Angle;

        Assert.Empty(RingLayout.Aim(Actions, [gif], MouseAt(angle, OptionsRadius)));
    }

    private static void AssertReached(int[] target, double radius)
    {
        var parent = target[..^1];
        var sector = RingLayout
            .Sectors(Actions, parent)
            .Single(sector => sector.Level == target.Length - 1 && sector.Index == target[^1]);

        Assert.Equal(target, RingLayout.Aim(Actions, parent, MouseAt(sector.Angle, radius)));
    }

    private static Vector MouseAt(double angle, double radius) =>
        new(Math.Sin(angle) * radius, -Math.Cos(angle) * radius);
}
