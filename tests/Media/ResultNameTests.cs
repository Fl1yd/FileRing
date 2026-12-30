using FileRing.Media;

namespace FileRing.Tests.Media;

public class ResultNameTests
{
    private const string Source = @"C:\clips\recording.final.mp4";

    [Fact]
    public void Tag_goes_in_brackets_beside_the_original()
    {
        var path = ResultName.For(Source, "compressed", ".mp4", _ => false);

        Assert.Equal(@"C:\clips\recording.final (compressed).mp4", path);
    }

    /// <summary>Otherwise the second compression would erase the result of the first.</summary>
    [Fact]
    public void Taken_name_gets_the_next_free_number()
    {
        string[] taken = [@"C:\clips\recording.final (compressed).mp4", @"C:\clips\recording.final (compressed) 2.mp4"];

        var path = ResultName.For(Source, "compressed", ".mp4", taken.Contains);

        Assert.Equal(@"C:\clips\recording.final (compressed) 3.mp4", path);
    }

    /// <summary>Without a tag the name matches the original unless the extension changed.</summary>
    [Fact]
    public void Original_is_never_the_result()
    {
        var path = ResultName.For(Source, "", ".mp4", taken => taken == Source);

        Assert.NotEqual(Source, path);
    }
}
