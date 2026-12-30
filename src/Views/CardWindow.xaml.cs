using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Windows;
using System.Windows.Input;
using System.Windows.Threading;

using FileRing.Jobs;
using FileRing.Shell;

namespace FileRing.Views;

/// <summary>
/// Cards in the bottom right corner: first the job progress, then "before → after". One window for
/// all, so they stack by themselves. While the app window is in sight there are none: it shows the
/// same. If another window covers it, the cards appear, or you wouldn't know the job has started.
/// </summary>
public partial class CardWindow : Window
{
    /// <summary>More would cover half the screen. The other jobs show in the app window.</summary>
    private const int MaxCards = 3;

    private const double ScreenMargin = 10;

    private static readonly TimeSpan TimeToRead = TimeSpan.FromSeconds(8);

    private readonly JobQueue _queue;
    private readonly Func<bool> _isMainWindowInSight;
    private readonly ObservableCollection<Job> _cards = [];

    /// <summary>When to remove a finished card. Running jobs are not here.</summary>
    private readonly Dictionary<Job, DateTime> _hideAt = [];

    private readonly DispatcherTimer _clock = new() { Interval = TimeSpan.FromMilliseconds(500) };
    private Job? _hovered;

    public CardWindow(
        JobQueue queue,
        Window mainWindow,
        Func<bool> isMainWindowInSight)
    {
        _queue = queue;
        _isMainWindowInSight = isMainWindowInSight;
        InitializeComponent();
        WindowTools.MakeOverlay(this, isClickThrough: false);
        CardList.ItemsSource = _cards;

        SizeChanged += (_, _) => MoveToCorner();
        // Windows doesn't tell when one window covers another: check on a timer.
        _clock.Tick += (_, _) => Update();
        queue.Added += AddCard;
        queue.Jobs.CollectionChanged += OnJobsChanged;
        mainWindow.IsVisibleChanged += (_, _) => Update();
        mainWindow.StateChanged += (_, _) => Update();
    }

    /// <summary>The oldest finished card makes room. All still running: the new one stays out.</summary>
    private void AddCard(Job job)
    {
        if (_cards.Count == MaxCards)
        {
            var finished = _cards.FirstOrDefault(card => !card.IsActive);
            if (finished is null)
                return;

            HideCard(finished);
        }

        _cards.Add(job);
        job.PropertyChanged += (_, _) => StartCountdown(job);
        _clock.Start();
        ShowOrHide();
    }

    /// <summary>A result already seen in the window is not shown again in the corner.</summary>
    private void StartCountdown(Job job)
    {
        if (job.IsActive || !_cards.Contains(job))
            return;

        if (_isMainWindowInSight())
            HideCard(job);
        else
            _hideAt.TryAdd(job, DateTime.Now + TimeToRead);
    }

    /// <summary>The window was closed during a job: its card appears in the corner.</summary>
    private void Update()
    {
        if (_isMainWindowInSight())
        {
            foreach (var job in _cards.Where(card => !card.IsActive).ToList())
                HideCard(job);
        }

        HideOld();
        ShowOrHide();
    }

    private void ShowOrHide()
    {
        if (_cards.Count > 0 && !_isMainWindowInSight())
            Show();
        else
            Hide();
    }

    private void HideCard(Job job)
    {
        _cards.Remove(job);
        _hideAt.Remove(job);
        if (_hovered == job)
            _hovered = null;

        if (_cards.Count > 0)
            return;

        _clock.Stop();
        Hide();
    }

    /// <summary>A card under the mouse stays: the user is just reaching for a button.</summary>
    private void HideOld()
    {
        var old = _hideAt
            .Where(entry => entry.Value < DateTime.Now && entry.Key != _hovered)
            .Select(entry => entry.Key)
            .ToList();

        foreach (var job in old)
            HideCard(job);
    }

    private void MoveToCorner()
    {
        var area = SystemParameters.WorkArea;

        Left = area.Right - ActualWidth;
        Top = area.Bottom - ActualHeight - ScreenMargin;
    }

    private void OnJobsChanged(object? sender, NotifyCollectionChangedEventArgs change)
    {
        if (change.Action != NotifyCollectionChangedAction.Remove)
            return;

        foreach (Job job in change.OldItems!)
            HideCard(job);
    }

    private void OnMouseEnterCard(object sender, MouseEventArgs mouse) => _hovered = JobOf(sender);

    private void OnMouseLeaveCard(object sender, MouseEventArgs mouse)
    {
        _hovered = null;

        if (sender is FrameworkElement { DataContext: Job job } && _hideAt.ContainsKey(job))
            _hideAt[job] = DateTime.Now + TimeToRead;
    }

    /// <summary>The cross cancels a running job, and only hides a finished one.</summary>
    private void OnCloseClick(object sender, RoutedEventArgs click)
    {
        var job = JobOf(sender);

        if (job.IsActive)
            _queue.Remove(job);
        else
            HideCard(job);
    }

    private void OnShowClick(object sender, RoutedEventArgs click)
    {
        var job = JobOf(sender);
        Explorer.ShowFile(job.ResultPath);
        HideCard(job);
    }

    private static Job JobOf(object element) => (Job)((FrameworkElement)element).DataContext;
}
