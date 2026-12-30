using System.ComponentModel;
using System.Globalization;

using FileRing.Media;

using InputLanguage = System.Windows.Forms.InputLanguage;

namespace FileRing.Core;

/// <summary>The languages the app speaks.</summary>
public enum Language
{
    Russian,
    English
}

/// <summary>
/// All the words the user sees. One short line: what happened or what to do.
/// The class is public because windows bind to its properties: labels follow a language change.
/// </summary>
public static class Texts
{
    public const string AppName = "FileRing";

    /// <summary>
    /// The font culture, one for both languages. Without it the font draws "д" and "и" the
    /// Bulgarian way, like "g" and "u".
    /// </summary>
    public static readonly CultureInfo FontCulture = CultureInfo.GetCultureInfo("ru-RU");

    private static Language _language = Language.English;

    /// <summary>WPF picked the event name: windows learn of new static values by it.</summary>
    public static event EventHandler<PropertyChangedEventArgs>? StaticPropertyChanged;

    public static Language Language
    {
        get => _language;
        set
        {
            _language = value;
            // An empty name: all properties changed at once.
            StaticPropertyChanged?.Invoke(null, new PropertyChangedEventArgs(string.Empty));
        }
    }

    /// <summary>
    /// The language of the first run. We look at keyboard layouts, not the Windows language: people
    /// who type in Russian often keep Windows in English.
    /// </summary>
    public static Language SystemLanguage =>
        InputLanguage.InstalledInputLanguages
            .Cast<InputLanguage>()
            .Any(layout => layout.Culture.TwoLetterISOLanguageName == "ru")
            ? Language.Russian
            : Language.English;

    public static string SameResolution => Say("Разрешение как было", "Same resolution");
    public static string OpenInApp => Say("Открыть в программе", "Open in the app");
    public static string FolderIsReadOnly => Say(
        "Перенеси папку FileRing туда, куда можно сохранять файлы",
        "Move the FileRing folder to a place where files can be saved"
    );

    public static string TrayOpen => Say("Открыть", "Open");
    public static string TrayExit => Say("Выйти", "Exit");

    public static string DropHere => Say(
        "Брось файл сюда или\u00a0на\u00a0клавишу",
        "Drop a\u00a0file here or\u00a0on\u00a0a\u00a0key"
    );
    public static string PickFile => Say("Выбрать файл", "Choose a\u00a0file");
    public static string AddFile => Say("Добавить файл", "Add a\u00a0file");
    public static string ClearList => Say("Очистить", "Clear");
    public static string SelectHint => Say("Щёлкни по\u00a0файлу, чтобы выделить", "Click a\u00a0file to\u00a0select it");
    public static string Unselect => Say("Снять выделение", "Clear the selection");
    public static string PickFilter => Say("Подходящие файлы", "Supported files");
    public static string LetGo => Say("Отпускай", "Let go");
    public static string LetGoNote => Say("Что сделать, выберешь потом", "Pick what to do next");
    public static string PickKey => Say("Выбери клавишу", "Pick a\u00a0key");
    public static string PutAway => Say("Убрать файл", "Remove the file");
    public static string CloseWindow => Say("Закрыть окно", "Close the window");
    public static string Copy => Say("Скопировать", "Copy");
    public static string PasteHint => Say("Скриншот можно вставить: Ctrl+V", "Paste a\u00a0screenshot: Ctrl+V");
    public static string ShowInFolder => Say("Показать в\u00a0папке", "Show in\u00a0folder");
    public static string Cancel => Say("Отменить", "Cancel");
    public static string Remove => Say("Убрать", "Remove");
    public static string Waiting => Say("В очереди", "In the queue");

    public static string Settings => Say("Настройки", "Settings");
    public static string Back => Say("Назад", "Back");
    public static string GroupRing => Say("Кольцо", "Ring");
    public static string GroupVideo => Say("Видео", "Video");
    public static string GroupApp => Say("Программа", "App");
    public static string Key => Say("Клавиша", "Key");
    public static string Wheel => Say("Колесо", "Wheel");
    public static string SkipFullscreen => Say(
        "Не открывать поверх полного экрана",
        "Don’t open over full screen"
    );
    public static string Encoder => Say("Чем сжимать", "Compress with");
    public static string Processor => Say("Процессор", "Processor");
    public static string VideoCard => Say("Видеокарта", "Video card");
    public static string Limits => Say("Лимиты, МБ", "Limits, MB");
    public static string LanguageChoice => Say("Язык", "Language");
    public static string Autostart => Say("Запускать вместе с\u00a0Windows", "Start with\u00a0Windows");
    public static string ContextMenu => Say(
        "Пункт в\u00a0меню правой кнопки",
        "Show in\u00a0the right-click menu"
    );

    public static string Compress => Say("Сжать", "Compress");
    public static string Limit => Say("Лимит", "Limit");
    public static string Format => Say("Формат", "Format");
    public static string Gif => "GIF";
    public static string Sound => Say("Звук", "Sound");
    public static string Size => Say("Размер", "Size");
    public static string LevelBest => Say("Оптимальный", "Balanced");
    public static string LevelSmall => Say("Маленький", "Small");
    public static string LevelTiny => Say("Наименьший", "Smallest");
    public static string SoundToMp3 => Say("В MP3", "To MP3");
    public static string SoundRemove => Say("Убрать", "Remove");
    public static string Pictures => Say("Картинки", "Pictures");
    public static string PlainText => Say("Текст", "Text");
    public static string Merge => Say("В один PDF", "One PDF");
    public static string Pages => Say("Страницы", "Pages");

    public static string PagesHint => Say(
        "Щёлкни по\u00a0страницам. С\u00a0Shift выделятся все подряд",
        "Click pages. Shift selects a\u00a0range"
    );
    public static string TurnPages => Say("Повернуть", "Rotate");
    public static string TakePages => Say("Вытащить", "Extract");
    public static string DropPages => Say("Убрать", "Remove");
    public static string SavePages => Say("Сохранить", "Save");

    public static string HintAim => Say("веди к действию", "move to an action");
    public static string HintRelease => Say("отпусти: отмена", "let go to cancel");
    public static string SizeNow => Say("сейчас", "now");
    public static string Unsupported => Say("Не умею", "Can’t open");

    public static string TagCompressed => Say("сжато", "compressed");
    public static string TagNoSound => Say("без звука", "no sound");
    public static string TagMerged => Say("вместе", "merged");
    public static string TagPages => Say("страницы", "pages");

    /// <summary>A language's own name: the user recognizes it in any app language.</summary>
    public static string LanguageName(Language language) =>
        language == Language.Russian ? "Русский" : "English";

    /// <summary>The reason for a refusal in one line.</summary>
    public static string Error(ErrorCode code) => code switch
    {
        ErrorCode.BrokenFile => Say("Файл повреждён", "The file is damaged"),
        ErrorCode.FileNotFound => Say("Файл не найден", "File not found"),
        ErrorCode.NoAccess => Say("Нет доступа к\u00a0папке", "No access to the folder"),
        ErrorCode.DiskFull => Say("Не хватает места на\u00a0диске", "Not enough disk space"),
        ErrorCode.NoSound => Say("В\u00a0видео нет звука", "The video has no sound"),
        ErrorCode.AlreadySmall => Say("Уже хорошо сжато", "Already well compressed"),
        ErrorCode.UnderLimit => Say("Уже меньше лимита", "Already under the limit"),
        ErrorCode.LimitTooLow => Say("Не ужать до\u00a0такого размера", "Can’t get it that small"),
        ErrorCode.PictureIsSmaller => Say("Картинка и\u00a0так меньше", "The picture is already smaller"),
        ErrorCode.Protected => Say("Файл под паролем", "The file has a\u00a0password"),
        ErrorCode.NoText => Say("Внутри картинки, текста нет", "Only pictures inside, no text"),
        ErrorCode.NoOffice => Say("Нужен Microsoft Office", "Microsoft Office is needed"),
        ErrorCode.NoEdge => Say("Нужен Microsoft Edge", "Microsoft Edge is needed"),
        _ => Say("Не получилось", "Something went wrong")
    };

    /// <summary><paramref name="count"/> known files: none, or with nothing in common.</summary>
    public static string UnsupportedFiles(int count) => count == 0
        ? Say("такие файлы", "these files")
        : Say("такое вместе", "these together");

    /// <summary>The label in the middle of the ring while nothing is picked.</summary>
    public static string KindName(FileKind kind) => kind switch
    {
        FileKind.Video => Say("Видео", "Video"),
        FileKind.Image => Say("Картинка", "Picture"),
        FileKind.Pdf => "PDF",
        FileKind.Office => Say("Документ", "Document"),
        FileKind.Text => Say("Текст", "Text"),
        _ => Say("Звук", "Sound")
    };

    /// <summary>A PDF page picture's name. Leading zeros keep the order in any program.</summary>
    public static string PageName(int number, int count) =>
        $"{Say("Страница", "Page")} {number.ToString().PadLeft(count.ToString().Length, '0')}";

    /// <summary>A name for a pasted picture: it has none, and time makes it easy to find.</summary>
    public static string PastedName(DateTime time) =>
        $"{Say("Картинка", "Picture")} {time.ToString("yyyy-MM-dd HH-mm-ss", CultureInfo.InvariantCulture)}";

    public static string SelectedPages(int count, int total) =>
        Say($"Выделено: {count} из\u00a0{total}", $"Selected: {count} of\u00a0{total}");

    /// <summary>A reminder in the empty window: the work doesn't even need the window.</summary>
    public static string DragAnywhere(RingKey key) => key == RingKey.Wheel
        ? Say(
            "Или тащи файл где угодно и\u00a0нажми колесо",
            "Or drag a\u00a0file anywhere and\u00a0press the wheel"
        )
        : Say(
            $"Или тащи файл где угодно и\u00a0зажми {key}",
            $"Or drag a\u00a0file anywhere and\u00a0hold {key}"
        );

    /// <summary>A narrow key wraps after "max": the number stays with its megabytes.</summary>
    public static string LimitLabel(int megabytes) =>
        Say($"до {megabytes}\u00a0МБ", $"max {megabytes}\u00a0MB");

    public static string TagLimit(int megabytes) => Say($"до {megabytes} МБ", $"max {megabytes} MB");

    public static string Was(string size) => Say($"было {size}", $"was {size}");

    public static string BeforeAndAfter(
        double before,
        double after,
        bool isEstimate = false) =>
        $"{FileSize(before)} → {FileSize(after, isEstimate)}";

    /// <summary>
    /// "Compressing, 43%": compression is called by its name, the rest is just "Working". Office
    /// and Edge don't report progress, so we don't show a frozen "0%".
    /// </summary>
    public static string Progress(bool isCompression, double progress)
    {
        var action = isCompression
            ? Say("Сжимаю", "Compressing")
            : Say("Готовлю", "Working");

        return progress > 0 ? $"{action}, {progress * 100:0}%" : action;
    }

    public static string Selected(int count) => Say($"Выделено: {FileCount(count)}", $"Selected: {FileCount(count)}");

    /// <summary>"1 file", "3 files", "12 files". Russian has three plural forms.</summary>
    public static string FileCount(int count)
    {
        if (Language == Language.English)
            return count == 1 ? "1 file" : $"{count} files";

        var lastDigit = count % 10;
        var isTeen = count % 100 is >= 11 and <= 14;

        if (lastDigit == 1 && !isTeen)
            return $"{count} файл";

        if (lastDigit is >= 2 and <= 4 && !isTeen)
            return $"{count} файла";

        return $"{count} файлов";
    }

    /// <summary>
    /// "68.4 MB". A megabyte is a million bytes, as websites count it, so the number is a bit
    /// larger than in Explorer. An estimate (<paramref name="isEstimate"/>) from 10 MB has no
    /// decimals: extra precision would promise what we don't know.
    /// </summary>
    public static string FileSize(double bytes, bool isEstimate = false)
    {
        var megabytes = bytes / 1_000_000;

        if (megabytes < 0.1)
            return $"{Math.Max(1, Math.Round(bytes / 1000)):0}\u00a0{Say("КБ", "KB")}";

        var format = isEstimate && megabytes >= 10 ? "0" : "0.#";
        var culture = Language == Language.Russian ? FontCulture : CultureInfo.InvariantCulture;

        return $"{megabytes.ToString(format, culture)}\u00a0{Say("МБ", "MB")}";
    }

    private static string Say(string russian, string english) =>
        Language == Language.Russian ? russian : english;
}
