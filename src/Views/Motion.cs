using System.Windows;
using System.Windows.Media.Animation;

namespace FileRing.Views;

/// <summary>Short smooth transitions. With Windows animation off, you see the end at once.</summary>
public static class Motion
{
    private static readonly Duration Time = TimeSpan.FromMilliseconds(150);

    /// <summary>
    /// Moves a number to <paramref name="to"/>, and without <paramref name="from"/> starts from now.
    /// While <paramref name="screen"/> is not on screen there are no frames, so the value is set.
    /// </summary>
    public static void Animate(
        UIElement screen,
        IAnimatable target,
        DependencyProperty property,
        double to,
        double? from = null)
    {
        if (!screen.IsVisible || !SystemParameters.ClientAreaAnimation)
        {
            target.BeginAnimation(property, null);
            ((DependencyObject)target).SetValue(property, to);
            return;
        }

        target.BeginAnimation(property, new DoubleAnimation
        {
            From = from,
            To = to,
            Duration = Time,
            EasingFunction = new CubicEase()
        });
    }
}
