using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

using FileRing.Core;
using FileRing.Encoding;
using FileRing.Jobs;
using FileRing.Media;
using FileRing.Shell;

namespace FileRing.Views;

/// <summary>
/// The app window. Drop a file right on a key, or on the screen and press a key later. Jobs fill the
/// window as a list, and the keys appear under it only when something in the list is selected:
/// otherwise it is unclear what they would work on. Settings are on the second page.
/// </summary>
public partial class MainWindow : Window
{
    /// <summary>How much the preview zooms in when the file can be let go.</summary>
    private const double LetGoZoom = 1.07;

    private const double PadHeight = 370;

    /// <summary>Under the list the keys are shorter: selected rows must stay in sight.</summary>
    private const double PadHeightUnderList = 316;

    private readonly AppSettings _settings;
    private readonly JobQueue _queue;

    /// <summary>What the keys work on: files over the window, in it, or selected in the list.</summary>
    private IReadOnlyList<SourceFile> _files = [];

    /// <summary>Files dropped on the screen. They wait until a key is pressed.</summary>
    private IReadOnlyList<SourceFile> _waiting = [];

    /// <summary>Files of the jobs selected in the list.</summary>
    private IReadOnlyList<SourceFile> _selected = [];

    public MainWindow(AppSettings settings, JobQueue queue)
    {
        _settings = settings;
        _queue = queue;

        InitializeComponent();
        WindowTools.RoundWindowCorners(this);
        JobList.ItemsSource = queue.Jobs;
        SettingsPage.Content = new SettingsPanel(settings);

        queue.PagesNeeded += OnPagesNeeded;
        PagesPage.Chosen += OnPagesChosen;
        queue.Jobs.CollectionChanged += (_, _) => RefreshFiles();
        Pad.ChoiceChanged += RefreshStatus;
        Pad.Clicked += OnKeyClick;
        Texts.StaticPropertyChanged += (_, _) => OnLanguageChanged();
        ShowSettings(false);
    }

    private bool IsDragging => DropArea.Visibility == Visibility.Visible;

    /// <summary>A file is held over the window, or already lies in it.</summary>
    private bool HasFileScreen => IsDragging || _waiting.Count > 0;

    private bool HasSelection => JobList.SelectedItems.Count > 0;

    public void Open()
    {
        Show();
        WindowState = WindowState.Normal;
        Activate();

        // Dropped over another app's window: it is in front, and Windows then ignores Activate.
        Topmost = true;
        Topmost = false;
    }

    public void OpenSettings()
    {
        ShowSettings(true);
        Open();
    }

    /// <summary>Switches the window page: settings, or jobs with keys.</summary>
    public void ShowSettings(bool isOpen)
    {
        ShowPage(isOpen ? SettingsPage : FilesPage);
        Heading.Text = isOpen ? Texts.Settings : Texts.AppName;
        Hint.Text = Texts.DragAnywhere(_settings.Key);
        PagesPage.Close();

        // The limits may have changed in settings, and they are written on the keys.
        if (!isOpen)
            RefreshFiles();
    }

    /// <summary>Shows files brought to the window: a preview on screen and keys for them.</summary>
    public void ShowFiles(IReadOnlyList<SourceFile> files)
    {
        _files = files;
        SetVisible(DropArea, true);
        ShowSettings(false);
        Read(files);
    }

    /// <summary>Puts files on the screen: then they wait until a key is pressed.</summary>
    public void HoldFiles(IReadOnlyList<SourceFile> files)
    {
        _waiting = files;
        _files = files;
        ShowSettings(false);
        Read(files);
    }

    public void AimAt(Point mouseOnPad) => Pad.Aim(mouseOnPad);

    /// <summary>File dropped: over a key it fires, anywhere else the file stays and waits.</summary>
    public void DropFiles()
    {
        if (Pad.Chosen is { } chosen)
        {
            Start(_files, chosen.Operation);
            return;
        }

        if (Pad.HasActions)
            _waiting = _files;

        EndDrag();
    }

    /// <summary>The cross only hides the window: the ring must keep working. Exit is in the tray.</summary>
    protected override void OnClosing(CancelEventArgs closing)
    {
        closing.Cancel = true;
        Hide();
        ShowSettings(false);
    }

    private void ShowPage(UIElement page)
    {
        foreach (var each in new UIElement[] { FilesPage, PagesPage, SettingsPage })
            SetVisible(each, each == page);

        SetVisible(BackButton, page != FilesPage);
        SetVisible(SettingsButton, page == FilesPage);
    }

    /// <summary>The request also comes from the ring and the right-click menu, with no window.</summary>
    private async void OnPagesNeeded(SourceFile file)
    {
        ShowPage(PagesPage);
        Heading.Text = Texts.Pages;
        Open();
        await PagesPage.Open(file);
    }

    private void OnPagesChosen(SourceFile file, Operation operation)
    {
        ShowSettings(false);
        _queue.AddAll([file], operation);
    }

    /// <summary>Text or nothing on the clipboard: stay silent, like any app that can't paste it.</summary>
    private void OnPaste(object sender, ExecutedRoutedEventArgs paste)
    {
        var files = FileClipboard.Read();
        if (files.Count > 0)
            HoldFiles(files);
    }

    private void Read(IReadOnlyList<SourceFile> files) => FileReader.Read(files, () =>
    {
        if (_files == files)
            RefreshFiles();
    });

    /// <summary>The file left or was dropped. What waited before it is visible again.</summary>
    private void EndDrag()
    {
        _files = _waiting.Count > 0 ? _waiting : _selected;
        SetVisible(DropArea, false);
        RefreshFiles();
    }

    /// <summary>
    /// One thing on screen: the file, the jobs or the invitation. ⚠️ An empty job list is transparent
    /// but blocks the mouse, and the "Choose a file" button under it could not be clicked.
    /// </summary>
    private void RefreshScreen()
    {
        var hasJobs = _queue.Jobs.Count > 0;
        var isListShown = !HasFileScreen && hasJobs;

        SetVisible(FileScreen, HasFileScreen);
        SetVisible(JobList, isListShown);
        SetVisible(ListBar, isListShown && !HasSelection);
        SetVisible(SelectionBar, isListShown && HasSelection);
        SetVisible(Invitation, !HasFileScreen && !hasJobs);
        SetVisible(Pad, !isListShown || HasSelection);
        Pad.Height = isListShown ? PadHeightUnderList : PadHeight;
    }

    private void RefreshFiles()
    {
        RefreshScreen();
        SetVisible(PutAwayButton, !IsDragging);
        FilePicture.ImageSource = _files.Count > 0 ? _files[0].Picture : null;

        if (HasFileScreen || HasSelection)
            Pad.Show(_files, _settings.Limits);
        else
            Pad.ShowPreview(_settings.Limits);

        RefreshStatus();
    }

    private void RefreshStatus()
    {
        var canLetGo = IsDragging && Pad.HasActions && Pad.Chosen is null;
        (FileStatus.Text, FileNote.Text) = canLetGo ? (Texts.LetGo, Texts.LetGoNote) : StatusText();
        (SelectionStatus.Text, SelectionNote.Text) = SelectionText();

        var zoom = canLetGo ? LetGoZoom : 1;
        Motion.Animate(this, LetGoFrame, OpacityProperty, canLetGo ? 1 : 0);
        Motion.Animate(this, PictureZoom, ScaleTransform.ScaleXProperty, zoom);
        Motion.Animate(this, PictureZoom, ScaleTransform.ScaleYProperty, zoom);
    }

    /// <summary>Over a key you see the result, outside the keys a request to pick one.</summary>
    private (string Status, string Note) StatusText()
    {
        if (!Pad.HasActions)
            return (Texts.Unsupported, Texts.UnsupportedFiles(_files.Count));

        var name = _files.Count == 1
            ? Path.GetFileName(_files[0].NamePath)
            : Texts.FileCount(_files.Count);
        var currentSize = _files.Sum(file => (double)file.Size);
        if (Pad.Chosen is not { } chosen)
            return (Texts.PickKey, $"{Texts.FileSize(currentSize)}, {name}");

        return SizeEstimate.Total(chosen.Operation, _files) is { } newSize
            ? (Texts.BeforeAndAfter(currentSize, newSize, isEstimate: true), name)
            : (chosen.ResultLabel, name);
    }

    /// <summary>How much is selected, and over a key also what you would get.</summary>
    private (string Status, string Note) SelectionText()
    {
        // The result file may have been deleted while its row stayed in the list.
        if (_files.Count == 0)
            return (Texts.Error(ErrorCode.FileNotFound), "");

        if (!Pad.HasActions || Pad.Chosen is not null)
            return StatusText();

        return (Texts.Selected(_files.Count), Texts.FileSize(_files.Sum(file => (double)file.Size)));
    }

    /// <summary>No file yet: ask for it first, then do the chosen action right away.</summary>
    private void OnKeyClick()
    {
        var operation = Pad.Chosen!.Operation;
        Start(_files.Count > 0 ? _files : FilePicker.Pick(ExtensionsFor(operation)), operation);
    }

    /// <summary>The files went into jobs: we no longer hold them on screen or in the list.</summary>
    private void Start(IReadOnlyList<SourceFile> files, Operation operation)
    {
        JobList.UnselectAll();
        PutAway();
        _queue.AddAll(files, operation);
    }

    private void OnSelectionChanged(object sender, SelectionChangedEventArgs change)
    {
        // A running job was clicked: it has no file yet.
        foreach (var job in change.AddedItems.Cast<Job>().Where(job => job.IsActive))
            JobList.SelectedItems.Remove(job);

        _selected = [.. JobList.SelectedItems.Cast<Job>().SelectMany(job => job.FilesToReuse())];
        if (HasFileScreen)
            return;

        EndDrag();
        Read(_files);
    }

    /// <summary>Keys without a file are meant for video, but much else can be compressed.</summary>
    private static IEnumerable<string> ExtensionsFor(Operation operation) =>
        operation.Type == OperationType.Compress
            ? FileKinds.CompressibleExtensions
            : FileKinds.VideoExtensions;

    private void OnPickClick(object sender, RoutedEventArgs click)
    {
        var files = FilePicker.Pick(FileKinds.AllExtensions);
        if (files.Count > 0)
            HoldFiles(files);
    }

    private void PutAway()
    {
        _waiting = [];
        EndDrag();
    }

    /// <summary>Texts in markup update by themselves, but these are built in code.</summary>
    private void OnLanguageChanged()
    {
        ShowSettings(SettingsPage.Visibility == Visibility.Visible);

        foreach (var job in _queue.Jobs)
            job.NotifyAll();
    }

    /// <summary>Running jobs stay: each can only be canceled on its own.</summary>
    private void OnClearClick(object sender, RoutedEventArgs click)
    {
        foreach (var job in _queue.Jobs.Where(job => !job.IsActive).ToList())
            _queue.Remove(job);
    }

    private void OnUnselectClick(object sender, RoutedEventArgs click) => JobList.UnselectAll();

    private void OnPutAwayClick(object sender, RoutedEventArgs click) => PutAway();

    private void OnCloseClick(object sender, RoutedEventArgs click) => Close();

    private void OnSettingsClick(object sender, RoutedEventArgs click) => ShowSettings(true);

    private void OnBackClick(object sender, RoutedEventArgs click) => ShowSettings(false);

    private void OnRemoveClick(Job job) => _queue.Remove(job);

    private void OnDragEnter(object sender, DragEventArgs drag)
    {
        FileDrag.Refuse(drag);
        if (drag.Source == DropArea)
            return;

        if (FileDrag.PathsIn(drag) is { } paths)
            ShowFiles(SourceFile.FromPaths(paths));
    }

    private void OnDragOver(object sender, DragEventArgs drag)
    {
        AimAt(drag.GetPosition(Pad));
        FileDrag.Answer(drag, canDrop: IsDragging && _files.Count > 0);
    }

    private void OnDragLeave(object sender, DragEventArgs drag) => EndDrag();

    private void OnDrop(object sender, DragEventArgs drag)
    {
        FileDrag.Refuse(drag);
        AimAt(drag.GetPosition(Pad));
        DropFiles();
    }

    private static void SetVisible(UIElement element, bool isVisible) =>
        element.Visibility = isVisible ? Visibility.Visible : Visibility.Collapsed;
}
