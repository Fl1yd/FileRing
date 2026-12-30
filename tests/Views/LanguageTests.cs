using System.Windows;
using System.Windows.Controls;

using FileRing.Core;
using FileRing.Jobs;
using FileRing.Views;

namespace FileRing.Tests.Views;

/// <summary>There is one language for the whole app, so these tests do not run next to others.</summary>
[CollectionDefinition(nameof(LanguageTests), DisableParallelization = true)]
[Collection(nameof(LanguageTests))]
public class LanguageTests
{
    /// <summary>Otherwise half of the window would stay in the old language after a switch.</summary>
    [Fact]
    public Task Open_window_changes_its_words_at_once() => OffscreenApp.Run(() =>
    {
        var settings = new AppSettings { Language = Language.Russian };
        var window = new MainWindow(settings, new JobQueue(settings));
        var back = (Button)window.FindName("BackButton");
        Assert.Equal("Back", back.Content);

        InRussian(() =>
        {
            Assert.Equal("Назад", back.Content);

            Draw(window, "window-empty-russian");
            window.AimAt(new Point(220, 60));
            Draw(window, "window-russian");
            window.ShowSettings(true);
            Draw(window, "settings-russian");
            Draw(new TrayMenu(() => { }, () => { }, () => { }), "menu-russian");
        });
        Assert.Equal("Back", back.Content);
    });

    [Fact]
    public Task Numbers_follow_the_language() => OffscreenApp.Run(() => InRussian(() =>
    {
        Assert.Equal("68,4\u00a0МБ", Texts.FileSize(68_400_000));
        Assert.Equal("1 файл", Texts.FileCount(1));
        Assert.Equal("21 файл", Texts.FileCount(21));
    }));

    /// <summary>Only on the window thread: windows redraw right when the language changes.</summary>
    private static void InRussian(Action check)
    {
        Texts.Language = Language.Russian;
        try
        {
            check();
        }
        finally
        {
            Texts.Language = Language.English;
        }
    }

    private static void Draw(Window window, string name)
    {
        var content = (FrameworkElement)window.Content;
        content.Width = window.Width;
        content.Height = window.Height;

        OffscreenApp.Save(content, name);
    }
}
