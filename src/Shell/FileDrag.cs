using System.Windows;

namespace FileRing.Shell;

/// <summary>Talking to the program a file is dragged from. The original stays put either way.</summary>
public static class FileDrag
{
    /// <summary><c>null</c> if what is dragged is not files but, say, a piece of text.</summary>
    public static string[]? PathsIn(DragEventArgs drag) =>
        drag.Data.GetData(DataFormats.FileDrop) as string[];

    /// <summary>
    /// While nothing is chosen we forbid dropping: letting go then means cancel. The answer is one of
    /// those the source allows, otherwise Windows won't hand over the file at all.
    /// </summary>
    public static void Answer(DragEventArgs drag, bool canDrop)
    {
        var canCopy = drag.AllowedEffects.HasFlag(DragDropEffects.Copy);
        var accepted = canCopy ? DragDropEffects.Copy : drag.AllowedEffects;

        drag.Handled = true;
        drag.Effects = canDrop ? accepted : DragDropEffects.None;
    }

    /// <summary>We answer "took nothing". After "moved", Explorer would delete the original.</summary>
    public static void Refuse(DragEventArgs drag) => Answer(drag, canDrop: false);
}
