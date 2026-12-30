using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

using FileRing.Shell;

using Mouse = FileRing.Shell.Mouse;

namespace FileRing.Views;

/// <summary>The tray icon menu. New each time, closes on an outside click and on Esc.</summary>
public partial class TrayMenu : Window
{
    private const int ScreenMargin = 8;

    private bool _isClosing;

    public TrayMenu(
        Action open,
        Action openSettings,
        Action exit)
    {
        InitializeComponent();

        Bind(OpenKey, open);
        Bind(SettingsKey, openSettings);
        Bind(ExitKey, exit);
        KeyDown += (_, key) => CloseOnEscape(key);
        Deactivated += (_, _) => CloseOnce();
    }

    /// <summary>Puts a corner at the mouse and stays fully above the taskbar.</summary>
    public void Open()
    {
        var mouse = Mouse.Position;
        var screen = Screens.At(mouse);
        var width = (int)(Width * screen.Scale);
        var height = (int)(Height * screen.Scale);

        var free = screen.WorkArea.Shrink(ScreenMargin);
        var corner = new ScreenArea(free.Left + width, free.Top + height, free.Right, free.Bottom)
            .Nearest(mouse);

        WindowTools.ShowAt(this, new ScreenArea(
            corner.X - width,
            corner.Y - height,
            corner.X,
            corner.Y
        ));
        Activate();
    }

    protected override void OnClosing(CancelEventArgs closing) => _isClosing = true;

    private void Bind(Button key, Action action) => key.Click += (_, _) =>
    {
        CloseOnce();
        action();
    };

    private void CloseOnEscape(KeyEventArgs key)
    {
        if (key.Key == Key.Escape)
            CloseOnce();
    }

    /// <summary>A closing window loses focus and asks to close again, which is an error.</summary>
    private void CloseOnce()
    {
        if (!_isClosing)
            Close();
    }
}
