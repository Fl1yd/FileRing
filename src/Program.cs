using System.Windows;

using FileRing.Core;
using FileRing.Shell;

using ImageMagick;

namespace FileRing;

/// <summary>
/// The entry point. Our own, not WPF's: an extra copy must pass the file to the first one and exit
/// before everything else starts coming up.
/// </summary>
public static class Program
{
    [STAThread]
    public static void Main(string[] arguments)
    {
        using var instance = new SingleInstance();
        if (arguments is [Registration.RemoveArgument])
        {
            instance.CloseFirst();
            Registration.Remove();
            return;
        }

        if (!instance.IsFirst)
        {
            SingleInstance.SendToFirst(arguments);
            return;
        }

        Texts.Language = Texts.SystemLanguage;
        try
        {
            DataFolder.Prepare();
        }
        catch (UnauthorizedAccessException)
        {
            MessageBox.Show(Texts.FolderIsReadOnly, Texts.AppName);
            return;
        }

        // Otherwise ImageMagick would put big pictures into the shared Windows folder.
        MagickNET.SetTempDirectory(DataFolder.Temp);

        var app = new App(arguments);
        app.InitializeComponent();
        app.Run();
    }
}
