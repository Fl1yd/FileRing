using System.Drawing;
using System.Windows.Forms;

using FileRing.Core;

using Application = System.Windows.Application;

namespace FileRing.Shell;

/// <summary>The tray icon. WPF has none of its own, so it comes from Windows Forms.</summary>
public sealed class TrayIcon : IDisposable
{
    private static readonly Uri IconUri = new("pack://application:,,,/Assets/ring.ico");

    private readonly NotifyIcon _icon;

    /// <summary>The left button opens the window at once, the right one shows the menu.</summary>
    public TrayIcon(Action openWindow, Action openMenu)
    {
        using var iconStream = Application.GetResourceStream(IconUri).Stream;
        _icon = new NotifyIcon
        {
            Icon = new Icon(iconStream, SystemInformation.SmallIconSize),
            Text = Texts.AppName,
            Visible = true
        };
        _icon.MouseClick += (_, click) =>
        {
            if (click.Button == MouseButtons.Left)
                openWindow();
            else if (click.Button == MouseButtons.Right)
                openMenu();
        };
    }

    /// <summary>Without this the icon would stay in the tray until you hover over it.</summary>
    public void Dispose() => _icon.Dispose();
}
