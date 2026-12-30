using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;

using FileRing.Jobs;
using FileRing.Shell;

using Path = System.Windows.Shapes.Path;

namespace FileRing.Views;

/// <summary>
/// Puts the job's result file on the clipboard. The clipboard is invisible, so the button shows a
/// check mark for a moment.
/// </summary>
public sealed class CopyButton : Button
{
    private readonly Path _mark = new() { StrokeThickness = 2 };
    private readonly DispatcherTimer _tick = new() { Interval = TimeSpan.FromSeconds(1.5) };

    public CopyButton()
    {
        _mark.SetBinding(Shape.StrokeProperty, new Binding(nameof(Foreground)) { Source = this });
        _tick.Tick += (_, _) => ShowMark("CopyIcon");
        Content = _mark;
        ShowMark("CopyIcon");
    }

    protected override void OnClick()
    {
        base.OnClick();
        FileClipboard.Put(((Job)DataContext).ResultPath);
        ShowMark("DoneIcon");
        _tick.Start();
    }

    private void ShowMark(string icon)
    {
        _tick.Stop();
        _mark.Data = (Geometry)Application.Current.FindResource(icon);
    }
}
