using System.Windows;
using System.Windows.Input;
using System.Windows.Media;

using FileRing.Core;
using FileRing.Encoding;
using FileRing.Media;
using FileRing.Ring;

namespace FileRing.Views;

/// <summary>
/// The colored keys of the window. A file or the mouse over a key splits it into segments: levels,
/// formats, limits, and with a file also the future size. A file picks on drop, the mouse on click.
/// </summary>
public sealed class KeyPad : FrameworkElement
{
    private const double CornerRadius = 14;
    private const double ChosenEdge = 4;
    private const double Inset = 16;
    private const double PartInset = 11;

    private const double BigTextSize = 38;
    private const double KeyTextSize = 16;
    private const double SizeTextSize = 21;
    private const double PartTextSize = 11.5;

    private const double BigIconSize = 38;
    private const double IconSize = 24;

    /// <summary>A segment narrower than this can't fit the large size text.</summary>
    private const double MinWidthForSize = 130;

    /// <summary>How far segment words rise when the key splits.</summary>
    private const double PartRise = 10;

    /// <summary>From 0 to 1: the key has just split, segment words are still fading in.</summary>
    private static readonly DependencyProperty SplitProperty = CreateProgress("Split");

    /// <summary>From 0 to 1: the hovered level has just opened, resolutions are fading in.</summary>
    private static readonly DependencyProperty OpeningProperty = CreateProgress("Opening");

    /// <summary>From 0 to 1: the chosen key is still turning white.</summary>
    private static readonly DependencyProperty ChoiceProperty = CreateProgress("Choice");

    private readonly RingPalette _palette = new();

    private IReadOnlyList<SourceFile> _files = [];
    private RingChoice[] _actions = [];
    private RingChoice[] _preview = [];
    private int[] _path = [];

    /// <summary>The mouse moved to another key or segment.</summary>
    public event Action? ChoiceChanged;

    /// <summary>The chosen key was clicked.</summary>
    public event Action? Clicked;

    /// <summary>What would run if you dropped or clicked now. <c>null</c>: nothing.</summary>
    public RingChoice? Chosen => RingLayout.ChosenBy(_actions, _path);

    /// <summary><c>false</c>: unknown files, or files that can't be processed together.</summary>
    public bool HasActions => _actions.Length > 0;

    /// <summary>
    /// Files over the window or in it. Called again once they are read: sizes appear, and the choice
    /// under the mouse stays.
    /// </summary>
    public void Show(IReadOnlyList<SourceFile> files, int[] limits)
    {
        var isSame = files == _files;
        _files = files;
        _actions = files.Count == 0 ? [] : RingMenu.For(files, limits);
        if (!isSame || _path.Length > 0 && _path[0] >= _actions.Length)
            _path = [];

        InvalidateVisual();
    }

    /// <summary>No file: the keys show everything the app can do.</summary>
    public void ShowPreview(int[] limits)
    {
        _files = [];
        _preview = RingMenu.Preview(limits);
        _actions = _preview;
        _path = [];
        InvalidateVisual();
    }

    /// <summary>The choice holds in the gaps between keys, or it would blink on every move.</summary>
    public void Aim(Point mouse)
    {
        var path = KeyPadLayout.Aim(_actions, RenderSize, mouse);
        var isInGap = path.Length == 0 && new Rect(RenderSize).Contains(mouse);
        if (isInGap || path.SequenceEqual(_path))
            return;

        var isNewKey = path.Length > 0 && (_path.Length == 0 || _path[0] != path[0]);
        var isNewPart = path.Length > 1 && (isNewKey || _path[1] != path[1]);
        _path = path;
        if (isNewKey)
            Motion.Animate(this, this, SplitProperty, to: 1, from: 0);

        if (isNewPart)
            Motion.Animate(this, this, OpeningProperty, to: 1, from: 0);

        Motion.Animate(this, this, ChoiceProperty, to: 1, from: 0);
        InvalidateVisual();
        ChoiceChanged?.Invoke();
    }

    public void Click()
    {
        if (Chosen is not null)
            Clicked?.Invoke();
    }

    protected override void OnMouseMove(MouseEventArgs mouse) => Aim(mouse.GetPosition(this));

    protected override void OnMouseLeave(MouseEventArgs mouse) => Aim(mouse.GetPosition(this));

    protected override void OnMouseLeftButtonUp(MouseButtonEventArgs mouse) => Click();

    protected override void OnRender(DrawingContext drawing)
    {
        // Without a solid backing, the gaps between keys would count as the mouse leaving.
        drawing.DrawRectangle(Brushes.Transparent, null, new Rect(RenderSize));

        // Unknown files: the keys stay in sight but choose nothing.
        var actions = _actions.Length == 0 ? _preview : _actions;
        var keys = KeyPadLayout.Keys(actions.Length, RenderSize);

        for (var index = 0; index < actions.Length; index++)
        {
            var isAimed = _path.Length > 0 && _path[0] == index;

            if (isAimed && actions[index].Children.Length > 0)
                DrawParts(drawing, actions[index], keys[index]);
            else
                DrawKey(drawing, actions[index], keys[index], isAimed);
        }
    }

    private static DependencyProperty CreateProgress(string name) => DependencyProperty.Register(
        name,
        typeof(double),
        typeof(KeyPad),
        new FrameworkPropertyMetadata(1.0, FrameworkPropertyMetadataOptions.AffectsRender)
    );

    private void DrawKey(
        DrawingContext drawing,
        RingChoice action,
        Rect place,
        bool isChosen)
    {
        DrawBody(drawing, place, action.Tone, isChosen);

        var isBig = place.Top == 0;
        var label = _palette.Text(
            action.Label,
            isBig ? BigTextSize : KeyTextSize,
            isBig ? FontWeights.SemiBold : FontWeights.Medium,
            _palette.InkOnKey,
            this
        );
        drawing.DrawText(label, new Point(place.X + Inset, place.Bottom - Inset + 3 - label.Height));

        if (action.Icon is { } icon)
        {
            RingIcons.Draw(
                drawing,
                icon,
                new Point(place.X + Inset - 3, place.Y + Inset - 4),
                isBig ? BigIconSize : IconSize,
                _palette.InkOnKey
            );
        }
    }

    /// <summary>Only the hovered segment shows resolutions: on all, the levels got lost.</summary>
    private void DrawParts(DrawingContext drawing, RingChoice action, Rect key)
    {
        var split = (double)GetValue(SplitProperty);
        var places = KeyPadLayout.Parts(key, action.Children.Length);
        for (var index = 0; index < places.Length; index++)
        {
            var part = action.Children[index];
            var isAimed = _path.Length > 1 && _path[1] == index;
            var rows = isAimed
                ? KeyPadLayout.Rows(places[index], part.Children.Length)
                : [places[index]];

            DrawBody(drawing, rows[0], action.Tone, isChosen: isAimed && _path.Length == 2);
            DrawRising(drawing, split, () => DrawPartText(drawing, action, part, rows[0]));

            for (var row = 1; row < rows.Length; row++)
                DrawSize(drawing, action.Tone, part, row - 1, rows[row]);
        }
    }

    private void DrawSize(
        DrawingContext drawing,
        KeyTone tone,
        RingChoice part,
        int index,
        Rect place)
    {
        var isChosen = _path.Length > 2 && _path[2] == index;
        var opening = (double)GetValue(OpeningProperty);

        DrawBody(drawing, place, tone, isChosen);
        DrawRising(drawing, opening, () => DrawRowText(drawing, part.Children[index], place));
    }

    /// <summary>The words fade in and rise a little into place.</summary>
    private static void DrawRising(
        DrawingContext drawing,
        double progress,
        Action draw)
    {
        drawing.PushOpacity(progress);
        drawing.PushTransform(new TranslateTransform(0, (1 - progress) * PartRise));
        draw();
        drawing.Pop();
        drawing.Pop();
    }

    /// <summary>Resolution on the left, future size on the right.</summary>
    private void DrawRowText(DrawingContext drawing, RingChoice choice, Rect place)
    {
        var label = PartText(choice.Label, FontWeights.Medium);
        var top = place.Y + (place.Height - label.Height) / 2;
        drawing.DrawText(label, new Point(place.X + PartInset, top));

        if (SizeEstimate.Total(choice.Operation, _files) is not { } size)
            return;

        var sizeText = PartText(Texts.FileSize(size, isEstimate: true), FontWeights.SemiBold);
        drawing.DrawText(sizeText, new Point(place.Right - PartInset - sizeText.Width, top));
    }

    private FormattedText PartText(string text, FontWeight weight) =>
        _palette.Text(text, PartTextSize, weight, _palette.InkOnKey, this);

    /// <summary>The word below, the future size above. Until it is known, the action icon.</summary>
    private void DrawPartText(
        DrawingContext drawing,
        RingChoice action,
        RingChoice part,
        Rect place)
    {
        var left = place.X + PartInset;
        var label = PartText(part.Label, FontWeights.Medium);
        label.MaxTextWidth = place.Width - PartInset - ChosenEdge;
        drawing.DrawText(label, new Point(left, place.Bottom - PartInset - label.Height));

        if (place.Width < MinWidthForSize)
            return;

        if (SizeEstimate.Total(part.Operation, _files) is not { } size)
        {
            RingIcons.Draw(
                drawing,
                action.Icon!,
                new Point(left, place.Y + PartInset),
                IconSize,
                _palette.InkOnKey
            );
            return;
        }

        var sizeText = _palette.Text(
            Texts.FileSize(size, isEstimate: true),
            SizeTextSize,
            FontWeights.SemiBold,
            _palette.InkOnKey,
            this
        );
        drawing.DrawText(sizeText, new Point(left, place.Y + PartInset));
    }

    /// <summary>The chosen one turns white and keeps its color as a border: shows its action.</summary>
    private void DrawBody(
        DrawingContext drawing,
        Rect place,
        KeyTone tone,
        bool isChosen)
    {
        var paint = isChosen ? _palette.EdgeOf(tone) : _palette.Of(tone);
        drawing.DrawRoundedRectangle(paint, null, place, CornerRadius, CornerRadius);
        if (!isChosen)
            return;

        var inner = Rect.Inflate(place, -ChosenEdge, -ChosenEdge);
        var innerRadius = CornerRadius - ChosenEdge;
        drawing.PushOpacity((double)GetValue(ChoiceProperty));
        drawing.DrawRoundedRectangle(_palette.Chosen, null, inner, innerRadius, innerRadius);
        drawing.Pop();
    }
}
