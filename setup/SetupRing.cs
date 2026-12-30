using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;

using FileRing.Ring;

namespace FileRing.Setup;

/// <summary>The app's ring instead of a progress bar: the keys light up one by one.</summary>
public sealed class SetupRing : FrameworkElement
{
    public static readonly DependencyProperty ProgressProperty = DependencyProperty.Register(
        nameof(Progress),
        typeof(double),
        typeof(SetupRing),
        new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsRender)
    );

    /// <summary>Sizes match the inner band of the real ring, see <c>RingLayout.Bands</c>.</summary>
    private const double Radius = 180;
    private const double KeyInner = 96;
    private const double KeyOuter = 174;
    private const double GapBetweenKeys = 2.5;
    private const double IconSize = 34;

    private static readonly (string Color, Geometry Icon)[] Keys =
    [
        ("KeyOrange", RingIcons.Compress),
        ("KeyCream", RingIcons.Limit),
        ("KeyYellow", RingIcons.Format),
        ("KeyPink", RingIcons.Gif),
        ("KeyBlue", RingIcons.Sound)
    ];

    public SetupRing()
    {
        Width = Radius * 2;
        Height = Radius * 2;
    }

    /// <summary>From 0 to 1: how much of the ring is lit.</summary>
    public double Progress
    {
        get => (double)GetValue(ProgressProperty);
        set => SetValue(ProgressProperty, value);
    }

    /// <summary>Smoothly moves the ring to the new value. With animation off, jumps to the end.</summary>
    public void MoveTo(double progress, TimeSpan time)
    {
        var duration = SystemParameters.ClientAreaAnimation ? time : TimeSpan.Zero;

        BeginAnimation(ProgressProperty, new DoubleAnimation(progress, duration));
    }

    protected override void OnRender(DrawingContext drawing)
    {
        var center = new Point(Radius, Radius);
        drawing.DrawEllipse(Find("Surface"), null, center, Radius, Radius);

        for (var index = 0; index < Keys.Length; index++)
        {
            var light = Math.Min(1, Math.Max(0, Progress * Keys.Length - index));

            DrawKey(drawing, center, index, light);
        }
    }

    private static void DrawKey(
        DrawingContext drawing,
        Point center,
        int index,
        double light)
    {
        var (color, icon) = Keys[index];
        var width = 2 * Math.PI / Keys.Length;
        var angle = index * width;
        var shape = KeyShape.Create(
            center,
            KeyInner,
            KeyOuter,
            angle - width / 2,
            angle + width / 2,
            GapBetweenKeys
        );
        var middle = KeyShape.PointAt(center, (KeyInner + KeyOuter) / 2, angle);
        var corner = middle - new Vector(IconSize / 2, IconSize / 2);

        Draw(Find("KeyQuiet"), Find("QuietInk"));
        drawing.PushOpacity(light);
        Draw(Find(color), Find("InkOnKey"));
        drawing.Pop();

        void Draw(Brush paint, Brush ink)
        {
            drawing.DrawGeometry(paint, KeyShape.RoundedEdge(paint), shape);
            RingIcons.Draw(drawing, icon, corner, IconSize, ink);
        }
    }

    private static Brush Find(string name) => (Brush)Application.Current.FindResource(name);
}
