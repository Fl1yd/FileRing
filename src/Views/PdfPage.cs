using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Media;

namespace FileRing.Views;

/// <summary>A PDF page in the window. Rotation shows at once, the file gets it on save.</summary>
public sealed class PdfPage(int index) : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;

    public int Index { get; } = index;

    public int Number => Index + 1;

    /// <summary>How many quarter turns, from 0 to 3.</summary>
    public int Turns { get; private set; }

    public double Angle => Turns * 90;

    /// <summary>Appears later: pages are rendered one by one.</summary>
    public ImageSource? Picture { get; private set; }

    public void Turn()
    {
        Turns = (Turns + 1) % 4;
        Notify(nameof(Angle));
    }

    public void SetPicture(ImageSource picture)
    {
        Picture = picture;
        Notify(nameof(Picture));
    }

    private void Notify([CallerMemberName] string? property = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(property));
}
