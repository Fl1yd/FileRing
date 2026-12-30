using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Data;

using FileRing.Core;
using FileRing.Shell;

namespace FileRing.Views;

/// <summary>The settings page. Each change is saved and applied at once, with no "Save" button.</summary>
public partial class SettingsPanel : UserControl
{
    private readonly AppSettings _settings;

    public SettingsPanel(AppSettings settings)
    {
        _settings = settings;
        InitializeComponent();

        FillKeys();
        FillEncoders();
        FillLimits();
        FillLanguages();
        BindCheck(SkipFullscreen, settings.SkipFullscreen, isOn => _settings.SkipFullscreen = isOn);
        BindCheck(Autostart, settings.Autostart, SetAutostart);
        BindCheck(ContextMenuItem, settings.ContextMenu, SetContextMenu);
    }

    private void FillKeys()
    {
        foreach (var key in Enum.GetValues<RingKey>())
        {
            var isChosen = key == _settings.Key;
            KeyChoices.Children.Add(CreateSegment(
                key == RingKey.Wheel ? Word.BindingTo(nameof(Texts.Wheel)) : Unchanging(key.ToString()),
                nameof(KeyChoices),
                isChosen,
                () => _settings.Key = key
            ));
        }
    }

    private void FillEncoders()
    {
        EncoderChoices.Children.Add(CreateSegment(
            Word.BindingTo(nameof(Texts.Processor)),
            nameof(EncoderChoices),
            !_settings.UseVideoCard,
            () => _settings.UseVideoCard = false
        ));
        EncoderChoices.Children.Add(CreateSegment(
            Word.BindingTo(nameof(Texts.VideoCard)),
            nameof(EncoderChoices),
            _settings.UseVideoCard,
            () => _settings.UseVideoCard = true
        ));
    }

    private void FillLimits()
    {
        for (var index = 0; index < _settings.Limits.Length; index++)
            LimitBoxes.Children.Add(CreateLimitBox(index));
    }

    private void FillLanguages()
    {
        foreach (var language in Enum.GetValues<Language>())
        {
            LanguageChoices.Children.Add(CreateSegment(
                Unchanging(Texts.LanguageName(language)),
                nameof(LanguageChoices),
                language == _settings.Language,
                () => SetLanguage(language)
            ));
        }
    }

    /// <summary>A label that is the same in all languages.</summary>
    private static Binding Unchanging(string label) => new() { Source = label };

    private RadioButton CreateSegment(
        Binding label,
        string group,
        bool isChosen,
        Action choose)
    {
        var segment = new RadioButton
        {
            GroupName = group,
            IsChecked = isChosen,
            Style = (Style)FindResource("Segment")
        };
        segment.SetBinding(ContentProperty, label);
        segment.Checked += (_, _) => Save(choose);

        return segment;
    }

    /// <summary>An empty field or zero is not accepted: the old number comes back.</summary>
    private TextBox CreateLimitBox(int index)
    {
        var box = new TextBox
        {
            Text = _settings.Limits[index].ToString(),
            Style = (Style)FindResource("NumberBox")
        };
        var name = Word.BindingTo(nameof(Texts.Limits));
        name.StringFormat = $"{{0}} {index + 1}";
        box.SetBinding(AutomationProperties.NameProperty, name);

        box.PreviewTextInput += (_, input) => input.Handled = !input.Text.All(char.IsAsciiDigit);
        box.LostKeyboardFocus += (_, _) =>
        {
            if (int.TryParse(box.Text, out var limit) && limit > 0)
                Save(() => _settings.Limits[index] = limit);

            box.Text = _settings.Limits[index].ToString();
        };

        return box;
    }

    private void BindCheck(
        CheckBox check,
        bool isOn,
        Action<bool> change)
    {
        check.IsChecked = isOn;
        check.Click += (_, _) => Save(() => change(check.IsChecked == true));
    }

    /// <summary>Windows stores the right-click menu items, so we rewrite their words too.</summary>
    private void SetLanguage(Language language)
    {
        _settings.Language = language;
        Texts.Language = language;
        Registration.Apply(_settings);
    }

    private void SetAutostart(bool isOn)
    {
        _settings.Autostart = isOn;
        Registration.Apply(_settings);
    }

    private void SetContextMenu(bool isOn)
    {
        _settings.ContextMenu = isOn;
        Registration.Apply(_settings);
    }

    private void Save(Action change)
    {
        change();
        _settings.Save();
    }
}
