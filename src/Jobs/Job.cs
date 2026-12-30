using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Media;

using FileRing.Core;
using FileRing.Media;

namespace FileRing.Jobs;

public enum JobState
{
    Waiting,
    Running,
    Done,
    Failed
}

/// <summary>One job, nearly always on one file. Its row and corner card both watch it.</summary>
public sealed class Job(
    SourceFile file,
    Operation operation,
    string name) : INotifyPropertyChanged
{
    private readonly CancellationTokenSource _cancellation = new();

    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>The result is named after it and the card is drawn from it.</summary>
    public SourceFile File { get; } = file;

    /// <summary>More than one only when merging into one PDF.</summary>
    public IReadOnlyList<SourceFile> Files { get; init; } = [file];

    public Operation Operation { get; } = operation;

    public CancellationToken Cancellation => _cancellation.Token;

    /// <summary>Result name. A guess until the end: the job picks a picture's format.</summary>
    public string Name { get; private set; } = name;

    public JobState State { get; private set; } = JobState.Waiting;

    /// <summary>From 0 to 1.</summary>
    public double Progress { get; private set; }

    /// <summary>A video frame or the picture itself. Audio has none.</summary>
    public ImageSource? Thumbnail { get; private set; }

    /// <summary>A file, or for PDF pages the folder with them.</summary>
    public string ResultPath { get; private set; } = "";

    public long ResultSize { get; private set; }

    public ErrorCode Error { get; private set; }

    public bool IsActive => State is JobState.Waiting or JobState.Running;

    public bool IsDone => State == JobState.Done;

    public bool IsFailed => State == JobState.Failed;

    public string StatusText => State switch
    {
        JobState.Waiting => Texts.Waiting,
        JobState.Running => Texts.Progress(Operation.IsCompression, Progress),
        JobState.Failed => Texts.Error(Error),
        _ => Texts.BeforeAndAfter(Files.Sum(source => source.Size), ResultSize)
    };

    public string CloseText => IsActive ? Texts.Cancel : Texts.Remove;

    /// <summary>
    /// What to work with next if the row is selected: the finished file, the pages from the
    /// finished folder, or after an error the source again.
    /// </summary>
    public IEnumerable<SourceFile> FilesToReuse()
    {
        if (!IsDone)
            return Files.Where(source => System.IO.File.Exists(source.Path));

        return SourceFile.FromPaths(
            Directory.Exists(ResultPath) ? Directory.EnumerateFiles(ResultPath) : [ResultPath]
        );
    }

    public void Cancel() => _cancellation.Cancel();

    public void Start()
    {
        State = JobState.Running;
        NotifyAll();
    }

    public void SetProgress(double progress)
    {
        Progress = progress;
        Notify(nameof(Progress));
        Notify(nameof(StatusText));
    }

    public void SetThumbnail(ImageSource thumbnail)
    {
        Thumbnail = thumbnail;
        Notify(nameof(Thumbnail));
    }

    public void Finish(string resultPath)
    {
        Name = Path.GetFileName(resultPath);
        ResultPath = resultPath;
        ResultSize = Directory.Exists(resultPath)
            ? new DirectoryInfo(resultPath).EnumerateFiles().Sum(page => page.Length)
            : new FileInfo(resultPath).Length;
        State = JobState.Done;
        NotifyAll();
    }

    public void Fail(ErrorCode error)
    {
        Error = error;
        State = JobState.Failed;
        NotifyAll();
    }

    /// <summary>
    /// State and language change almost all that shows: an empty name asks to reread everything.
    /// </summary>
    public void NotifyAll() => Notify(string.Empty);

    private void Notify([CallerMemberName] string? property = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(property));
}
