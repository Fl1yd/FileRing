using System.Windows;
using System.Windows.Controls;

using FileRing.Jobs;
using FileRing.Shell;

namespace FileRing.Views;

/// <summary>
/// A job as a list row: preview, name, "before → after" or compression progress. Clicking the row
/// selects it, and a separate button opens the folder.
/// </summary>
public partial class JobTile : UserControl
{
    public JobTile() => InitializeComponent();

    public event Action<Job>? RemoveClick;

    private Job Job => (Job)DataContext;

    private void OnShowClick(object sender, RoutedEventArgs click) =>
        Explorer.ShowFile(Job.ResultPath);

    private void OnRemoveClick(object sender, RoutedEventArgs click) => RemoveClick?.Invoke(Job);
}
