using FileRing.Core;
using FileRing.Documents;
using FileRing.Encoding;
using FileRing.Media;
using FileRing.Pictures;

namespace FileRing.Jobs;

/// <summary>
/// Does the work itself: a file and an action give a finished file next to the original. Writes to
/// the temporary folder and moves at the very end, so the user never sees half-done files.
/// </summary>
public sealed class JobMaker(AppSettings settings)
{
    private const int LimitAttempts = 3;

    /// <summary>Returns the result's path: a file or a folder with pages.</summary>
    public async Task<string> Make(
        Job job,
        string tempStem,
        Action<double> report)
    {
        var file = job.File;
        var operation = job.Operation;

        var tempPaths = await MakeTemp(job, tempStem, report);
        job.Cancellation.ThrowIfCancellationRequested();

        if (tempPaths.Count > 1)
            return MovePages(file, tempPaths);

        var tempPath = tempPaths[0];
        var isCompression = operation.Type == OperationType.Compress;
        if (isCompression && new FileInfo(tempPath).Length >= file.Size)
            throw new JobException(ErrorCode.AlreadySmall);

        var extension = Path.GetExtension(tempPath);
        var nameTag = WithRealSide(operation, file).NameTag;
        var resultPath = ResultName.For(file.NamePath, nameTag, extension, Path.Exists);
        File.Move(tempPath, resultPath);

        return resultPath;
    }

    private async Task<IReadOnlyList<string>> MakeTemp(
        Job job,
        string tempStem,
        Action<double> report)
    {
        if (DocumentMaker.IsFor(job.File, job.Operation))
        {
            return await DocumentMaker.Make(
                job.Files,
                job.Operation,
                tempStem,
                report,
                job.Cancellation
            );
        }

        return job.File.Kind == FileKind.Image
            ? [PictureMaker.Make(job.Operation, job.File, tempStem)]
            : [await MakeMedia(job, tempStem, report)];
    }

    /// <summary>PDF pages get a folder of their own: a hundred pictures would bury all.</summary>
    private static string MovePages(SourceFile file, IReadOnlyList<string> tempPaths)
    {
        var folder = ResultName.For(file.NamePath, tag: "", extension: "", Path.Exists);
        Directory.CreateDirectory(folder);

        for (var index = 0; index < tempPaths.Count; index++)
        {
            var name = Texts.PageName(index + 1, tempPaths.Count);
            var extension = Path.GetExtension(tempPaths[index]);
            File.Move(tempPaths[index], Path.Combine(folder, name + extension));
        }

        return folder;
    }

    /// <summary>
    /// The right-click menu offers 1080p for any video. A small one isn't stretched to it, and
    /// there must be no "1080p" tag in the name.
    /// </summary>
    private static Operation WithRealSide(Operation operation, SourceFile file)
    {
        var isAlreadySmaller = file.Info?.ShortSide <= operation.ShortSide;

        return isAlreadySmaller ? operation with { ShortSide = 0 } : operation;
    }

    private async Task<string> MakeMedia(
        Job job,
        string tempStem,
        Action<double> report)
    {
        var file = job.File;
        var operation = job.Operation;

        file.Info ??= await Ffmpeg.Probe(file.Path);
        CheckContent(file, operation);

        var tempPath = tempStem + Containers.ResultExtension(operation, file);
        if (operation.Type == OperationType.Limit)
            await FitIntoLimit(job, tempPath, tempStem, report);
        else
            await Encode(job, tempPath, tempStem, report);

        return tempPath;
    }

    private static void CheckContent(SourceFile file, Operation operation)
    {
        if (file.Info is not { } info)
            throw new JobException(ErrorCode.BrokenFile);

        if (file.Kind == FileKind.Video && !info.HasVideo)
            throw new JobException(ErrorCode.BrokenFile);

        var needsSound = operation.Type is OperationType.ExtractSound or OperationType.RemoveSound;
        if (needsSound && info.AudioTracks == 0)
            throw new JobException(ErrorCode.NoSound);
    }

    /// <summary>
    /// A video card won't take everything, a too large frame for one. Then the processor does the
    /// same: slower, but the user gets the file.
    /// </summary>
    private async Task Encode(
        Job job,
        string tempPath,
        string tempStem,
        Action<double> report)
    {
        Task RunWith(string encoder)
        {
            var commands = FfmpegCommands.For(
                job.Operation,
                job.File,
                tempPath,
                encoder,
                tempStem
            );
            return Ffmpeg.Run(commands, job.File.Info!.Seconds, report, job.Cancellation);
        }

        var preferred = settings.UseVideoCard
            ? await VideoEncoders.FindVideoCard()
            : VideoEncoders.Processor;

        try
        {
            await RunWith(preferred);
        }
        catch (JobException) when (preferred != VideoEncoders.Processor)
        {
            await RunWith(VideoEncoders.Processor);
        }
    }

    /// <summary>
    /// Usually one try is enough. If the file still came out over the limit, the target drops by
    /// just the miss: we must not hand over a file that won't fit into the chat.
    /// </summary>
    private static async Task FitIntoLimit(
        Job job,
        string tempPath,
        string tempStem,
        Action<double> report)
    {
        var info = job.File.Info!;
        var limit = job.Operation.LimitMegabytes * 1_000_000.0;
        if (job.File.Size <= limit)
            throw new JobException(ErrorCode.UnderLimit);

        var target = limit;
        for (var attempt = 0; attempt < LimitAttempts; attempt++)
        {
            var plan = Bitrate.ForLimit(info, target)
                ?? throw new JobException(ErrorCode.LimitTooLow);
            var commands = FfmpegCommands.ForLimit(job.File, tempPath, tempStem, plan);
            await Ffmpeg.Run(commands, info.Seconds, report, job.Cancellation);

            var size = new FileInfo(tempPath).Length;
            if (size <= limit)
                return;

            target *= limit / size * 0.98;
        }

        throw new JobException(ErrorCode.LimitTooLow);
    }
}
