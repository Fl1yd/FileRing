using FileRing.Encoding;
using FileRing.Media;

namespace FileRing.Tests.Encoding;

public class BitrateTests
{
    /// <summary>"Small" must match the website the app replaces: 9.9 Mbit/s.</summary>
    [Fact]
    public void Small_level_matches_the_website()
    {
        var bitrate = Bitrate.ForLevel(TestFiles.LargeClip, CompressionLevel.Small);

        Assert.InRange(bitrate, 9_700_000, 10_200_000);
    }

    [Fact]
    public void Levels_go_from_big_to_small()
    {
        var bitrates = Enum
            .GetValues<CompressionLevel>()
            .Select(level => Bitrate.ForLevel(TestFiles.LargeClip, level))
            .ToArray();

        Assert.Equal(bitrates.OrderDescending(), bitrates);
    }

    /// <summary>Without a ceiling an already compressed video would grow after "compression".</summary>
    [Fact]
    public void Compressed_video_never_grows()
    {
        var info = TestFiles.LargeClip with { VideoBitrate = 2_000_000 };

        Assert.Equal(1_400_000, Bitrate.ForLevel(info, CompressionLevel.Best));
    }

    /// <summary>
    /// Music is usually MP3 already. Ignoring its bitrate, "compression" would make the file bigger.
    /// </summary>
    [Theory]
    [InlineData(1_411_000, new[] { 192_000L, 128_000, 96_000 })]
    [InlineData(320_000, new[] { 192_000L, 128_000, 96_000 })]
    [InlineData(128_000, new[] { 96_000L, 80_000, 64_000 })]
    [InlineData(0, new[] { 192_000L, 128_000, 96_000 })]
    public void Compressed_sound_never_grows(long source, long[] expected)
    {
        var info = new MediaInfo { Seconds = 180, AudioBitrate = source };
        var bitrates = Enum
            .GetValues<CompressionLevel>()
            .Select(level => Bitrate.ForSoundLevel(info, level));

        Assert.Equal(expected, bitrates);
    }

    [Fact]
    public void Smaller_picture_needs_fewer_bits()
    {
        var full = Bitrate.ForLevel(TestFiles.LargeClip, CompressionLevel.Small);
        var half = Bitrate.ForLevel(TestFiles.LargeClip, CompressionLevel.Small, shortSide: 720);

        Assert.Equal(full / 4.0, half, tolerance: 2);
    }

    /// <summary>Otherwise a file made "max 10 MB" would not fit where the cap is exactly 10.</summary>
    [Theory]
    [InlineData(10)]
    [InlineData(20)]
    [InlineData(50)]
    public void Limit_plan_fits_with_a_reserve(int megabytes)
    {
        var info = TestFiles.LargeClip;
        var plan = Bitrate.ForLimit(info, megabytes * 1_000_000.0)!;

        var totalBitrate = plan.VideoBitrate + plan.AudioBitratePerTrack * info.AudioTracks;
        var megabytesTaken = totalBitrate * info.Seconds / 8 / 1_000_000;

        Assert.InRange(megabytesTaken, megabytes * 0.95, megabytes * 0.98);
    }

    /// <summary>Too few bits for a big frame: a mush of squares instead of a picture.</summary>
    [Fact]
    public void Tight_limit_lowers_resolution()
    {
        var info = TestFiles.LargeClip with { Seconds = 120 };

        Assert.InRange(Bitrate.ForLimit(info, 10_000_000)!.ShortSide, 360, 720);
    }

    [Fact]
    public void Generous_limit_keeps_resolution() =>
        Assert.Equal(0, Bitrate.ForLimit(TestFiles.LargeClip, 50_000_000)!.ShortSide);

    [Fact]
    public void Impossible_limit_has_no_plan()
    {
        var film = TestFiles.LargeClip with { Seconds = 7200 };

        Assert.Null(Bitrate.ForLimit(film, 10_000_000));
    }
}
