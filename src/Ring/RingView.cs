using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;

using FileRing.Core;
using FileRing.Encoding;
using FileRing.Media;

namespace FileRing.Ring;

/// <summary>Draws the ring of colored keys and remembers what the mouse points at.</summary>
public sealed class RingView : FrameworkElement
{
    /// <summary>From center to edge. The whole ring takes a square twice this size.</summary>
    public const double Radius = 328;

    private const double CenterRadius = 90;

    /// <summary>How far the dark body sticks out from under the keys.</summary>
    private const double BodyMargin = 6;

    private const double GapBetweenKeys = 2.5;
    private const double ChosenEdge = 3;

    private const double NoteSize = 11;

    /// <summary>Until the mouse moves, the center says what to do, not "cancel".</summary>
    private const double StillDistance = 14;

    private static readonly Point Center = new(Radius, Radius);
    private static readonly Duration OpeningTime = TimeSpan.FromMilliseconds(110);

    private readonly ScaleTransform _scale = new(1, 1, Radius, Radius);
    private readonly RingPalette _palette = new();

    private IReadOnlyList<SourceFile> _files = [];
    private int[] _limits = [];
    private RingChoice[] _actions = [];
    private int[] _path = [];
    private bool _hasMoved;

    public RingView()
    {
        Width = Radius * 2;
        Height = Radius * 2;
        RenderTransform = _scale;
    }

    /// <summary>What starts if you let go now. <c>null</c>: nothing, it is a cancel.</summary>
    public Operation? ChosenOperation => RingLayout.ChosenBy(_actions, _path)?.Operation;

    /// <summary>Gets the ring ready to show.</summary>
    public void Open(IReadOnlyList<SourceFile> files, int[] limits)
    {
        _files = files;
        _limits = limits;
        _path = [];
        _hasMoved = false;

        Refresh();
        if (SystemParameters.ClientAreaAnimation)
            AnimateOpening();
    }

    /// <summary>
    /// Rebuilds the keys: the file is read, so the frame, sizes and resolutions are now known. The
    /// choice stays: new things are added outside, and "Sound" can only disappear from the end.
    /// </summary>
    public void Refresh()
    {
        _actions = _files.Count == 0 ? [] : RingMenu.For(_files, _limits);
        if (_path.Length > 0 && _path[0] >= _actions.Length)
            _path = [];

        InvalidateVisual();
    }

    /// <summary>The mouse moved; <paramref name="mouse"/> is measured from the ring's center.</summary>
    public void Aim(Vector mouse)
    {
        if (_actions.Length == 0)
            return;

        var hasMoved = _hasMoved || mouse.Length > StillDistance;
        var path = RingLayout.Aim(_actions, _path, mouse);
        if (hasMoved == _hasMoved && path.SequenceEqual(_path))
            return;

        _hasMoved = hasMoved;
        _path = path;
        InvalidateVisual();
    }

    protected override void OnRender(DrawingContext drawing)
    {
        var sectors = _actions.Length == 0 ? [] : RingLayout.Sectors(_actions, _path);

        DrawBody(drawing, sectors);
        foreach (var sector in sectors)
            DrawKey(drawing, sector);

        DrawCenter(drawing);
    }

    /// <summary>The body is drawn edge to center: inner parts hide outer tails.</summary>
    private void DrawBody(DrawingContext drawing, List<RingSector> sectors)
    {
        for (var level = RingLayout.Bands.Length - 1; level > 0; level--)
        {
            var fan = sectors.Where(sector => sector.Level == level).ToList();
            if (fan.Count == 0)
                continue;

            var band = new RingBand(
                RingLayout.Bands[level - 1].Middle,
                RingLayout.Bands[level].Outer + BodyMargin
            );
            var shape = SectorShape(band, fan[0].Start, fan[^1].End, sideInset: -BodyMargin);
            drawing.DrawGeometry(_palette.Body, KeyShape.RoundedEdge(_palette.Body), shape);
        }

        var radius = RingLayout.Bands[0].Outer + BodyMargin;
        drawing.DrawEllipse(_palette.Body, null, Center, radius, radius);
    }

    /// <summary>The chosen key turns white, its color stays as a frame: you see its action.</summary>
    private void DrawKey(DrawingContext drawing, RingSector sector)
    {
        var band = RingLayout.Bands[sector.Level];
        var isOnPath = _path.Length > sector.Level && _path[sector.Level] == sector.Index;
        var isChosen = isOnPath && _path.Length == sector.Level + 1;
        var isQuiet = sector.Level == 2 && !isChosen;

        var tone = _actions[sector.Level == 0 ? sector.Index : _path[0]].Tone;
        var bright = isChosen ? _palette.EdgeOf(tone) : _palette.Of(tone);
        var paint = isQuiet ? _palette.Quiet : bright;
        var shape = SectorShape(band, sector.Start, sector.End, GapBetweenKeys);
        drawing.DrawGeometry(paint, KeyShape.RoundedEdge(paint), shape);

        if (isChosen)
        {
            var innerBand = new RingBand(band.Inner + ChosenEdge, band.Outer - ChosenEdge);
            var innerInset = GapBetweenKeys + ChosenEdge;
            var innerShape = SectorShape(innerBand, sector.Start, sector.End, innerInset);
            drawing.DrawGeometry(_palette.Chosen, KeyShape.RoundedEdge(_palette.Chosen), innerShape);
        }

        var ink = isQuiet ? _palette.Ink : _palette.InkOnKey;
        new RingLabel(sector, _files, _palette, ink, this).Draw(drawing, Center);
    }

    /// <summary>In the center: the file's frame, the choice, a big size and a note.</summary>
    private void DrawCenter(DrawingContext drawing)
    {
        if (_files.Count > 0 && _files[0].Picture is { } picture)
        {
            var brush = new ImageBrush(picture) { Stretch = Stretch.UniformToFill };
            drawing.DrawEllipse(brush, null, Center, CenterRadius, CenterRadius);
            drawing.DrawEllipse(_palette.PictureShade, null, Center, CenterRadius, CenterRadius);
        }

        var (title, size, note) = CenterText();
        var offset = new Vector(0, size == "" ? 9 : 28);
        var sizeOfText = size.Length > 7 ? 20 : 25;

        DrawText(drawing, title, NoteSize, FontWeights.Medium, _palette.Ink, Center - offset);
        DrawText(drawing, size, sizeOfText, FontWeights.SemiBold, _palette.Ink, Center);
        DrawText(drawing, note, NoteSize, FontWeights.Medium, _palette.Ink, Center + offset);
    }

    private (string Title, string Size, string Note) CenterText()
    {
        if (_actions.Length == 0)
            return (Texts.Unsupported, "", Texts.UnsupportedFiles(_files.Count));

        var currentSize = Texts.FileSize(_files.Sum(file => (double)file.Size));
        if (RingLayout.ChosenBy(_actions, _path) is { } chosen)
        {
            return SizeEstimate.Total(chosen.Operation, _files) is { } newSize
                ? (chosen.ResultLabel, Texts.FileSize(newSize, true), Texts.Was(currentSize))
                : (chosen.ResultLabel, currentSize, Texts.SizeNow);
        }

        var title = _files.Count > 1
            ? Texts.FileCount(_files.Count)
            : Texts.KindName(_files[0].Kind);

        return (title, currentSize, _hasMoved ? Texts.HintRelease : Texts.HintAim);
    }

    /// <summary>
    /// The animation only starts on the next frame, so until then the ring is transparent by itself:
    /// otherwise the first frame would come out at full brightness.
    /// </summary>
    private void AnimateOpening()
    {
        Opacity = 0;
        var growth = new DoubleAnimation(0.92, 1, OpeningTime) { EasingFunction = new CubicEase() };

        BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, OpeningTime));
        _scale.BeginAnimation(ScaleTransform.ScaleXProperty, growth);
        _scale.BeginAnimation(ScaleTransform.ScaleYProperty, growth);
    }

    private void DrawText(
        DrawingContext drawing,
        string text,
        double size,
        FontWeight weight,
        Brush ink,
        Point middle)
    {
        var line = _palette.Text(text, size, weight, ink, this);

        drawing.DrawText(line, middle - new Vector(line.Width / 2, line.Height / 2));
    }

    private static Geometry SectorShape(
        RingBand band,
        double start,
        double end,
        double sideInset) => KeyShape.Create(
            Center,
            band.Inner,
            band.Outer,
            start,
            end,
            sideInset
        );
}
