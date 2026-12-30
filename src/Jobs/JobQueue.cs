using System.Collections.ObjectModel;
using System.Globalization;

using FileRing.Core;
using FileRing.Documents;
using FileRing.Encoding;
using FileRing.Media;
using FileRing.Pictures;

namespace FileRing.Jobs;

/// <summary>
/// The job queue. The list and the jobs change only on the window thread, the heavy work runs off
/// it, so the window doesn't freeze.
/// </summary>
public sealed class JobQueue(AppSettings settings)
{
    /// <summary>No use redrawing the bar more often: the eye won't notice.</summary>
    private const double ProgressStep = 0.005;

    /// <summary>The order as in Explorer: "page 2" comes before "page 10".</summary>
    private static readonly StringComparer ByNumbers = StringComparer.Create(
        Texts.FontCulture,
        CompareOptions.NumericOrdering | CompareOptions.IgnoreCase
    );

    private readonly JobMaker _maker = new(settings);

    /// <summary>Videos one at a time: one compression already takes the whole processor.</summary>
    private readonly SemaphoreSlim _videoLane = new(1);

    /// <summary>Pictures and audio run alongside and don't wait out a long video.</summary>
    private readonly SemaphoreSlim _quickLane = new(2);

    /// <summary>Documents one at a time: neither Office nor Edge likes two jobs at once.</summary>
    private readonly SemaphoreSlim _documentLane = new(1);

    public event Action<Job>? Added;

    /// <summary>Something is asked for this PDF's pages, but which ones isn't chosen yet.</summary>
    public event Action<SourceFile>? PagesNeeded;

    /// <summary>Newest on top.</summary>
    public ObservableCollection<Job> Jobs { get; } = [];

    /// <summary>
    /// A job per file, and only merging takes all at once. An action on pages starts later, when
    /// they are chosen.
    /// </summary>
    public void AddAll(IReadOnlyList<SourceFile> files, Operation operation)
    {
        if (operation.NeedsPages)
        {
            if (files.Count > 0)
                PagesNeeded?.Invoke(files[0]);

            return;
        }

        if (operation.Type == OperationType.Merge)
        {
            var ordered = files.OrderBy(file => file.Path, ByNumbers).ToList();
            Add(new Job(ordered[0], operation, ExpectedName(ordered[0], operation)) { Files = ordered });
            return;
        }

        foreach (var file in files)
            Add(new Job(file, operation, ExpectedName(file, operation)));
    }

    private void Add(Job job)
    {
        Jobs.Insert(0, job);
        Added?.Invoke(job);

        _ = Process(job);
        _ = LoadThumbnail(job);
    }

    /// <summary>Cancels a running job, only removes a finished one. The file stays.</summary>
    public void Remove(Job job)
    {
        job.Cancel();
        Jobs.Remove(job);
    }

    public void CancelAll()
    {
        foreach (var job in Jobs)
            job.Cancel();
    }

    private static string ExpectedName(SourceFile file, Operation operation)
    {
        var path = ResultName.For(
            file.NamePath,
            operation.NameTag,
            ExpectedExtension(file, operation),
            Path.Exists
        );

        return Path.GetFileName(path);
    }

    private static string ExpectedExtension(SourceFile file, Operation operation)
    {
        if (DocumentMaker.IsFor(file, operation))
            return DocumentMaker.ResultExtension(operation);

        return file.Kind == FileKind.Image
            ? PictureMaker.ResultExtension(operation, file.Extension, isTransparent: false)
            : Containers.ResultExtension(operation, file);
    }

    private SemaphoreSlim LaneFor(Job job)
    {
        if (DocumentMaker.IsFor(job.File, job.Operation))
            return _documentLane;

        return job.File.Kind == FileKind.Video ? _videoLane : _quickLane;
    }

    private async Task Process(Job job)
    {
        var lane = LaneFor(job);
        try
        {
            await lane.WaitAsync(job.Cancellation);
        }
        catch (OperationCanceledException)
        {
            return;
        }

        var tempStem = DataFolder.NewTempStem();
        try
        {
            job.Start();
            var report = ReportTo(job);
            job.Finish(await Task.Run(() => _maker.Make(job, tempStem, report)));
        }
        catch (OperationCanceledException)
        {
            // The user cancelled it, and the row is already gone from the list.
        }
        catch (JobException error)
        {
            job.Fail(error.Code);
        }
        catch (Exception error)
        {
            Log.Write($"{job.File.Path}\n{error}");
            job.Fail(ReasonOf(error));
        }
        finally
        {
            DataFolder.DeleteTempFilesOf(tempStem);
            lane.Release();
        }
    }

    /// <summary>Carries progress to the window thread and skips unnoticeable steps.</summary>
    private static Action<double> ReportTo(Job job)
    {
        IProgress<double> progress = new Progress<double>(job.SetProgress);
        var lastShown = 0.0;

        return value =>
        {
            if (Math.Abs(value - lastShown) < ProgressStep)
                return;

            lastShown = value;
            progress.Report(value);
        };
    }

    private static ErrorCode ReasonOf(Exception error) => error switch
    {
        FileNotFoundException => ErrorCode.FileNotFound,
        UnauthorizedAccessException => ErrorCode.NoAccess,
        _ => ErrorCode.Unknown
    };

    /// <summary>Usually the frame was already read while the user was picking an action.</summary>
    private static async Task LoadThumbnail(Job job)
    {
        await FileReader.LoadPicture(job.File);

        if (job.File.Picture is { } picture)
            job.SetThumbnail(picture);
    }
}
