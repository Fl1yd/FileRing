using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

using FileRing.Core;
using FileRing.Documents;
using FileRing.Jobs;
using FileRing.Media;

namespace FileRing.Views;

/// <summary>
/// The pages of one PDF. Selected ones can be extracted into a new file or removed, and rotated ones
/// go there already rotated. The source file stays as it was.
/// </summary>
public partial class PagesPanel : UserControl
{
    private readonly ObservableCollection<PdfPage> _pages = [];

    private CancellationTokenSource _reading = new();
    private SourceFile? _file;

    /// <summary>Shift selects a range from here.</summary>
    private int _lastClicked;

    public PagesPanel()
    {
        InitializeComponent();
        PageList.ItemsSource = _pages;
    }

    /// <summary>The pages are chosen, the file can be made.</summary>
    public event Action<SourceFile, Operation>? Chosen;

    /// <summary>Empty places for all pages appear first, then the pages one by one.</summary>
    public async Task Open(SourceFile file)
    {
        Close();
        _file = file;
        FileName.Text = Path.GetFileName(file.NamePath);
        var cancellation = _reading.Token;

        try
        {
            using var pdf = await Task.Run(() => PdfFile.Open(file.Path));
            if (cancellation.IsCancellationRequested)
                return;

            var pages = Enumerable.Range(0, pdf.PageCount).Select(index => new PdfPage(index)).ToList();
            pages.ForEach(_pages.Add);
            Refresh();

            foreach (var page in pages)
            {
                var picture = await Task.Run(() => Thumbnails.OfPage(pdf, page.Index));
                if (cancellation.IsCancellationRequested)
                    return;

                page.SetPicture(picture);
            }
        }
        catch (JobException error) when (!cancellation.IsCancellationRequested)
        {
            ShowError(error.Code);
        }
        catch (FileNotFoundException) when (!cancellation.IsCancellationRequested)
        {
            ShowError(ErrorCode.FileNotFound);
        }
    }

    /// <summary>Forgets the file: a hundred rendered pages take a lot of memory.</summary>
    public void Close()
    {
        _reading.Cancel();
        _reading = new CancellationTokenSource();
        _file = null;
        _lastClicked = 0;
        _pages.Clear();
        Refresh();
    }

    /// <summary>Selects a range of pages without clearing the rest of the selection.</summary>
    public void SelectRange(int first, int last)
    {
        for (var index = Math.Min(first, last); index <= Math.Max(first, last); index++)
        {
            if (!PageList.SelectedItems.Contains(_pages[index]))
                PageList.SelectedItems.Add(_pages[index]);
        }
    }

    /// <summary>A button that would change nothing is disabled.</summary>
    private void Refresh()
    {
        var count = PageList.SelectedItems.Count;
        var isPart = count > 0 && count < _pages.Count;

        TurnButton.IsEnabled = _pages.Count > 0;
        TakeButton.IsEnabled = isPart;
        DropButton.IsEnabled = isPart;
        SaveButton.IsEnabled = _pages.Any(page => page.Turns > 0);
        Status.Text = count > 0 ? Texts.SelectedPages(count, _pages.Count) : Texts.PagesHint;
    }

    private void ShowError(ErrorCode code)
    {
        _pages.Clear();
        Refresh();
        Status.Text = Texts.Error(code);
    }

    private void Finish(IEnumerable<PdfPage> pages)
    {
        var choices = pages
            .OrderBy(page => page.Index)
            .Select(page => new PageChoice(page.Index, page.Turns))
            .ToList();

        Chosen?.Invoke(_file!, new Operation(OperationType.Pages) { Pages = choices });
    }

    private IEnumerable<PdfPage> SelectedPages() => PageList.SelectedItems.Cast<PdfPage>();

    private void OnSelectionChanged(object sender, SelectionChangedEventArgs change) => Refresh();

    private void OnPageMouseDown(object sender, MouseButtonEventArgs mouse)
    {
        var index = PageList.ItemContainerGenerator.IndexFromContainer((ListBoxItem)sender);
        if (Keyboard.Modifiers.HasFlag(ModifierKeys.Shift))
        {
            SelectRange(_lastClicked, index);
            mouse.Handled = true;
        }

        _lastClicked = index;
    }

    /// <summary>Nothing selected: all rotate, as for a scan taken sideways.</summary>
    private void OnTurnClick(object sender, RoutedEventArgs click)
    {
        var pages = PageList.SelectedItems.Count > 0 ? SelectedPages() : _pages;
        foreach (var page in pages)
            page.Turn();

        Refresh();
    }

    private void OnTakeClick(object sender, RoutedEventArgs click) => Finish(SelectedPages());

    private void OnDropClick(object sender, RoutedEventArgs click) => Finish(_pages.Except(SelectedPages()));

    private void OnSaveClick(object sender, RoutedEventArgs click) => Finish(_pages);
}
