using System.Text.Json;
using System.Text.Json.Serialization;

namespace FileRing.Core;

/// <summary>Settings from <c>data\settings.json</c>. No file: first run, these apply.</summary>
public sealed class AppSettings
{
    private static readonly string FilePath = Path.Combine(DataFolder.Root, "settings.json");
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() }
    };

    public event Action? KeyChanged;

    public RingKey Key
    {
        get;
        set
        {
            field = value;
            KeyChanged?.Invoke();
        }
    } = RingKey.Shift;

    /// <summary>No ring over full-screen windows: the key is usually taken there.</summary>
    public bool SkipFullscreen { get; set; } = true;

    /// <summary>Compress on the video card. Default: processor, it hits sizes better.</summary>
    public bool UseVideoCard { get; set; }

    /// <summary>Sizes for the "Limit" action, in megabytes.</summary>
    public int[] Limits { get; set; } = [10, 20, 50];

    public Language Language { get; set; } = Texts.SystemLanguage;

    public bool Autostart { get; set; } = true;

    public bool ContextMenu { get; set; } = true;

    public static AppSettings Load() => File.Exists(FilePath) ? Load(FilePath) : new AppSettings();

    public static AppSettings Load(string path) =>
        JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(path), JsonOptions)!;

    public void Save() => File.WriteAllText(FilePath, JsonSerializer.Serialize(this, JsonOptions));
}
