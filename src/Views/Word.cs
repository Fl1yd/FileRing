using System.Windows;
using System.Windows.Data;
using System.Windows.Markup;

using FileRing.Core;

namespace FileRing.Views;

/// <summary>
/// A text from <see cref="Texts"/> in markup: <c>{views:Word Settings}</c>. It changes with the
/// language by itself, so windows don't need to be reopened.
/// </summary>
public sealed class Word(string name) : MarkupExtension
{
    public static Binding BindingTo(string name) =>
        new() { Path = new PropertyPath("(0)", typeof(Texts).GetProperty(name)) };

    public override object ProvideValue(IServiceProvider services) =>
        BindingTo(name).ProvideValue(services);
}
