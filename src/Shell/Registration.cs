using FileRing.Core;

using Microsoft.Win32;

namespace FileRing.Shell;

/// <summary>
/// Autostart and the right-click menu. These are all the app leaves outside its folder: entries in
/// the current user's registry that need no administrator rights. Unchecking them in the settings
/// erases them without a trace.
/// </summary>
public static class Registration
{
    /// <summary>With this argument the app starts with Windows and shows no window.</summary>
    public const string QuietArgument = "--tray";

    /// <summary>
    /// With this argument the app removes its entries and closes, wherever it runs. The installer
    /// calls it this way before updating and uninstalling.
    /// </summary>
    public const string RemoveArgument = "--remove";

    private const string AutostartKey = @"Software\Microsoft\Windows\CurrentVersion\Run";

    private static string ExePath => Environment.ProcessPath!;

    /// <summary>
    /// Brings the registry in line with the settings. Also called on every start: if the app folder
    /// was moved, the paths fix themselves.
    /// </summary>
    public static void Apply(AppSettings settings)
    {
        SetAutostart(settings.Autostart);

        if (settings.ContextMenu)
        {
            MenuText.Save();
            ContextMenu.Add(Registry.CurrentUser, AppContext.BaseDirectory);
        }
        else
        {
            ContextMenu.Remove(Registry.CurrentUser);
        }
    }

    public static void Remove()
    {
        SetAutostart(false);
        ContextMenu.Remove(Registry.CurrentUser);
    }

    private static void SetAutostart(bool isEnabled)
    {
        using var key = Registry.CurrentUser.CreateSubKey(AutostartKey);

        if (isEnabled)
            key.SetValue(Texts.AppName, $"\"{ExePath}\" {QuietArgument}");
        else
            key.DeleteValue(Texts.AppName, throwOnMissingValue: false);
    }
}
