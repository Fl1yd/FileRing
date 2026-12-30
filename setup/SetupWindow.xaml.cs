using System.ComponentModel;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;

using FileRing.Core;

namespace FileRing.Setup;

/// <summary>
/// The install, update and remove window. Which of the three is clear by itself: the installer has
/// the archive with the app inside, and the uninstaller doesn't.
/// </summary>
public partial class SetupWindow : Window
{
    private const string ArchiveName = "app.zip";

    private const int CornerAttribute = 33;
    private const int RoundCorners = 2;

    private static readonly TimeSpan OpeningTime = TimeSpan.FromMilliseconds(700);
    private static readonly TimeSpan StepTime = TimeSpan.FromMilliseconds(120);

    private readonly bool _isInstaller = ResourceNames.Contains(ArchiveName);
    private readonly long _size;

    private AppFolder _folder;
    private RingKey _key = RingKey.Shift;
    private bool _isUpdate;
    private bool _isWorking;
    private bool _isDone;
    private bool _isLibraryDeleted;

    public SetupWindow()
    {
        InitializeComponent();
        SourceInitialized += (_, _) => RoundWindowCorners();

        if (_isInstaller)
        {
            _size = AppFolder.SizeOf(OpenResource(ArchiveName));
            _folder = new AppFolder(SystemRecords.InstalledPath ?? DefaultPath);
            CenterTitle.Text = SetupTexts.Size(_size);
            CenterNote.Text = SetupTexts.OnDisk;
            FillKeys();
            ShowFolder();
        }
        else
        {
            _folder = new AppFolder(AppDomain.CurrentDomain.BaseDirectory.TrimEnd('\\'));
            MainKey.Content = SetupTexts.Remove;
            Options.Visibility = Visibility.Collapsed;
            ShowMessage(SetupTexts.RemoveTitle, SetupTexts.RemoveNote);
        }

        Ring.MoveTo(1, OpeningTime);
    }

    /// <summary>
    /// Not <c>Program Files</c>: you can't write there without administrator rights, and the app
    /// keeps its settings next to itself.
    /// </summary>
    private static string DefaultPath =>
        Path.Combine(Path.GetPathRoot(Environment.SystemDirectory), "Programs", SetupTexts.AppName);

    private static string[] ResourceNames => Assembly.GetExecutingAssembly().GetManifestResourceNames();

    protected override void OnClosing(CancelEventArgs closing)
    {
        // Closing in the middle of the job would leave the app half installed.
        closing.Cancel = _isWorking;
        base.OnClosing(closing);
    }

    /// <summary>⚠️ Not earlier: while the window is open, the uninstaller is locked.</summary>
    protected override void OnClosed(EventArgs closed)
    {
        base.OnClosed(closed);

        if (_isDone && !_isInstaller)
            SystemRecords.DeleteRest(_folder, _isLibraryDeleted);
    }

    private void OnCloseClick(object sender, RoutedEventArgs click) => Close();

    private void OnChangeClick(object sender, RoutedEventArgs click)
    {
        if (FolderPicker.Ask(this) is not { } picked)
            return;

        _folder = AppFolder.ChosenBy(picked);
        ShowFolder();
    }

    private async void OnMainClick(object sender, RoutedEventArgs click)
    {
        if (_isDone)
        {
            if (_isInstaller)
                AppProcess.Open(_folder);

            Close();
            return;
        }

        SetWorking(true);
        var error = _isInstaller ? await Install() : await Remove();
        SetWorking(false);

        if (error is null)
            ShowDone();
        else
            ShowError(error);
    }

    private void FillKeys()
    {
        foreach (RingKey key in Enum.GetValues(typeof(RingKey)))
        {
            var choice = new RadioButton
            {
                Content = SetupTexts.KeyName(key),
                IsChecked = key == _key,
                Style = (Style)FindResource("Segment")
            };
            choice.Checked += (_, _) => _key = key;
            KeyChoices.Children.Add(choice);
        }
    }

    private void ShowFolder()
    {
        var isUpdate = _folder.HasApp;

        FolderText.Text = _folder.Path;
        FolderText.ToolTip = _folder.Path;
        Checks.Visibility = isUpdate ? Visibility.Collapsed : Visibility.Visible;
        KeyPanel.Visibility = Checks.Visibility;
        MainKey.Content = isUpdate ? SetupTexts.Update : SetupTexts.Install;
        MainKey.IsEnabled = _folder.IsSuitable;
        ShowError(_folder.IsSuitable ? null : SetupTexts.FolderIsTaken);

        if (isUpdate)
            ShowMessage(SetupTexts.UpdateTitle, SetupTexts.UpdateNote);
        else
            Message.Visibility = Visibility.Collapsed;

        Options.Visibility = Visibility.Visible;
    }

    /// <summary>Returns what went wrong, or <c>null</c>.</summary>
    private async Task<string?> Install()
    {
        var progress = new Progress<double>(ShowProgress);
        _isUpdate = _folder.HasApp;
        var isAutostart = AutostartCheck.IsChecked == true;

        try
        {
            await Task.Run(() => Unpack(progress, isAutostart));
        }
        catch (UnauthorizedAccessException)
        {
            return SetupTexts.FolderIsReadOnly;
        }
        catch (IOException)
        {
            return SetupTexts.DiskFailed;
        }

        SystemRecords.AddToAppList(_folder, _size);
        if (!_isUpdate)
        {
            SystemRecords.AddShortcuts(
                _folder,
                onDesktop: DesktopCheck.IsChecked == true,
                inStartMenu: StartMenuCheck.IsChecked == true
            );
        }

        // The app turns on the right-click menu and autostart itself when it starts.
        AppProcess.StartQuietly(_folder);

        return null;
    }

    private void Unpack(IProgress<double> progress, bool isAutostart)
    {
        if (_folder.HasApp)
            AppProcess.Close(_folder);

        _folder.Unpack(OpenResource(ArchiveName), progress.Report);
        using (var source = OpenResource(AppFolder.UninstallerName))
        using (var file = File.Create(_folder.UninstallerPath))
            source.CopyTo(file);

        _folder.SaveSettings(_key, isAutostart);

        // A copy from another folder may have been running, and the two can't coexist.
        AppProcess.Close(_folder);
    }

    private async Task<string?> Remove()
    {
        try
        {
            _isLibraryDeleted = await Task.Run(() =>
            {
                if (_folder.HasApp)
                    AppProcess.Close(_folder);

                return _folder.Delete();
            });

            SystemRecords.Remove();
        }
        catch (Exception failure) when (failure is IOException or UnauthorizedAccessException)
        {
            return SetupTexts.RemoveFailed;
        }

        return null;
    }

    private void SetWorking(bool isWorking)
    {
        _isWorking = isWorking;
        CloseButton.IsEnabled = !isWorking;
        // The key's space stays, or the ring would jump at the start and at the end.
        MainKey.Visibility = isWorking ? Visibility.Hidden : Visibility.Visible;
        if (!isWorking)
            return;

        ShowError(null);
        Options.Visibility = Visibility.Collapsed;
        ShowMessage(_isInstaller ? SetupTexts.Installing : SetupTexts.Removing, _folder.Path);

        if (_isInstaller)
            ShowProgress(0);
    }

    private void ShowProgress(double progress)
    {
        CenterTitle.Text = $"{progress * 100:0}%";
        CenterNote.Visibility = Visibility.Collapsed;
        Ring.MoveTo(progress, StepTime);
    }

    private void ShowDone()
    {
        _isDone = true;
        Center.Visibility = Visibility.Collapsed;
        MainKey.Content = _isInstaller ? SetupTexts.Open : SetupTexts.Close;

        if (_isInstaller)
        {
            Tick.Visibility = Visibility.Visible;
            ShowMessage(
                SetupTexts.Installed,
                _isUpdate ? SetupTexts.UpdatedNote : SetupTexts.InstalledNote(_key)
            );
        }
        else
        {
            Ring.MoveTo(0, OpeningTime);
            ShowMessage(SetupTexts.Removed, "");
        }
    }

    private void ShowMessage(string title, string note)
    {
        MessageTitle.Text = title;
        MessageNote.Text = note;
        Message.Visibility = Visibility.Visible;
    }

    private void ShowError(string? error)
    {
        ErrorText.Text = error;
        ErrorText.Visibility = error is null ? Visibility.Collapsed : Visibility.Visible;
        if (error is null || !_isInstaller || Options.IsVisible)
            return;

        // The install failed: bring the folder choice back.
        Message.Visibility = Visibility.Collapsed;
        Options.Visibility = Visibility.Visible;
        CenterTitle.Text = SetupTexts.Size(_size);
        CenterNote.Visibility = Visibility.Visible;
        Ring.MoveTo(1, OpeningTime);
    }

    private void RoundWindowCorners()
    {
        var value = RoundCorners;
        DwmSetWindowAttribute(new WindowInteropHelper(this).Handle, CornerAttribute, ref value, sizeof(int));
    }

    private static Stream OpenResource(string name) =>
        Assembly.GetExecutingAssembly().GetManifestResourceStream(name);

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(
        IntPtr window,
        int attribute,
        ref int value,
        int size);
}
