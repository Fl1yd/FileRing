using FileRing.Core;
using FileRing.Jobs;
using FileRing.Media;

namespace FileRing.Tests.Jobs;

/// <summary>A real job on a real file, just without the window and the queue.</summary>
public static class JobRunner
{
    /// <summary>
    /// Name of the shared queue for ffmpeg tests: one at a time, as in the app itself. Together they
    /// would take the processor from each other.
    /// </summary>
    public const string OneByOne = "ffmpeg";

    public static async Task<SourceFile> Run(
        string path,
        Operation operation,
        bool useVideoCard = false) =>
        await Samples.Open(await Make([path], operation, useVideoCard));

    /// <summary>Returns a path: merging takes many files, and PDF pages come out as a folder.</summary>
    public static async Task<string> Make(
        string[] paths,
        Operation operation,
        bool useVideoCard = false)
    {
        var settings = new AppSettings { UseVideoCard = useVideoCard };
        var files = await Task.WhenAll(paths.Select(Samples.Open));
        var job = new Job(files[0], operation, name: "") { Files = files };
        var tempStem = DataFolder.NewTempStem();

        try
        {
            return await new JobMaker(settings).Make(job, tempStem, _ => { });
        }
        finally
        {
            DataFolder.DeleteTempFilesOf(tempStem);
        }
    }

    public static async Task<ErrorCode> RunToError(string path, Operation operation)
    {
        var error = await Assert.ThrowsAsync<JobException>(() => Run(path, operation));

        return error.Code;
    }
}
