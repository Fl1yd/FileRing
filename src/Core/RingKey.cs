namespace FileRing.Core;

/// <summary>
/// What opens the ring while you drag a file. The installer shows the same list, and the names go
/// to the settings as they are.
/// </summary>
public enum RingKey
{
    Shift,
    Ctrl,
    Alt,

    /// <summary>The middle mouse button, that is, the wheel.</summary>
    Wheel
}
