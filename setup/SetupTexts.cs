using System.Globalization;
using System.Windows.Input;

using FileRing.Core;

namespace FileRing.Setup;

/// <summary>All installer words. The language is picked as in the app: Russian layout means Russian.</summary>
public static class SetupTexts
{
    public const string AppName = "FileRing";

    private static readonly bool IsRussian = InputLanguageManager.Current.AvailableInputLanguages
        .Cast<CultureInfo>()
        .Any(language => language.TwoLetterISOLanguageName == "ru");

    public static string Folder => Say("Папка", "Folder");
    public static string Change => Say("Изменить", "Change");
    public static string KeyQuestion => Say(
        "Чем открывать кольцо, когда тащишь файл",
        "What opens the ring while you drag a\u00a0file"
    );
    public static string DesktopShortcut => Say("Ярлык на рабочем столе", "Desktop shortcut");
    public static string StartMenuShortcut => Say("Ярлык в\u00a0меню «Пуск»", "Start menu shortcut");
    public static string Autostart => Say("Запускать вместе с\u00a0Windows", "Start with\u00a0Windows");
    public static string CloseWindow => Say("Закрыть окно", "Close the window");

    public static string Install => Say("Установить", "Install");
    public static string Installing => Say("Устанавливаю", "Installing");
    public static string Installed => Say("Готово", "Done");
    public static string InstalledNote(RingKey key) => key == RingKey.Wheel
        ? Say(
            "Начни тащить файл и\u00a0нажми колесо мыши",
            "Start dragging a\u00a0file and press the mouse wheel"
        )
        : Say(
            $"Начни тащить файл и\u00a0зажми {key}",
            $"Start dragging a\u00a0file and hold {key}"
        );
    public static string UpdatedNote => Say("Настройки остались прежними", "Your settings are the same");
    public static string Open => Say("Открыть", "Open");
    public static string OnDisk => Say("на диске", "on disk");

    public static string Update => Say("Обновить", "Update");
    public static string UpdateTitle => Say("FileRing уже стоит", "FileRing is already here");
    public static string UpdateNote => Say("Обновлю, настройки останутся", "Your settings will stay");

    public static string Remove => Say("Удалить", "Remove");
    public static string RemoveTitle => Say("Удалить FileRing?", "Remove FileRing?");
    public static string RemoveNote => Say(
        "Твои файлы останутся, а\u00a0настройки сотрутся",
        "Your files will stay, the settings will not"
    );
    public static string Removing => Say("Удаляю", "Removing");
    public static string Removed => Say("Удалено", "Removed");
    public static string Close => Say("Закрыть", "Close");

    public static string FolderIsTaken => Say(
        "В этой папке уже что-то лежит, выбери другую",
        "This folder is not empty, choose another"
    );
    public static string FolderIsReadOnly => Say(
        "Сюда нельзя записывать, выбери другую папку",
        "Can’t write here, choose another folder"
    );
    public static string DiskFailed => Say(
        "Не получилось. Проверь место на\u00a0диске",
        "That didn’t work. Check the free disk space"
    );
    public static string RemoveFailed => Say(
        "Файлы заняты. Попробуй ещё раз",
        "The files are in use. Try again"
    );

    public static string KeyName(RingKey key) =>
        key == RingKey.Wheel ? Say("Колесо мыши", "Mouse wheel") : key.ToString();

    /// <summary>A megabyte is a million bytes, same as in the app itself.</summary>
    public static string Size(long bytes) => Say($"{bytes / 1e6:0}\u00a0МБ", $"{bytes / 1e6:0}\u00a0MB");

    private static string Say(string russian, string english) => IsRussian ? russian : english;
}
