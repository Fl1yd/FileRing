namespace FileRing.Core;

/// <summary>Why a job wasn't done. The words for each code: <see cref="Texts.Error"/>.</summary>
public enum ErrorCode
{
    Unknown,
    BrokenFile,
    FileNotFound,
    NoAccess,
    DiskFull,
    NoSound,
    AlreadySmall,
    UnderLimit,
    LimitTooLow,
    PictureIsSmaller,
    Protected,
    NoText,
    NoOffice,
    NoEdge
}

/// <summary>An expected refusal: not possible with this file. Not a bug, so not logged.</summary>
public sealed class JobException(ErrorCode code) : Exception(code.ToString())
{
    public ErrorCode Code { get; } = code;
}
