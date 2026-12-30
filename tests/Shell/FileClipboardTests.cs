using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

using FileRing.Core;
using FileRing.Jobs;
using FileRing.Media;
using FileRing.Shell;
using FileRing.Tests.Views;

namespace FileRing.Tests.Shell;

/// <summary>The real clipboard is left alone: it holds what the person at the computer copied.</summary>
public class FileClipboardTests(Samples samples)
{
    [Fact]
    public Task Copied_files_are_taken_as_they_are() => OffscreenApp.Run(() =>
    {
        var data = new DataObject(DataFormats.FileDrop, new[] { samples.Photo });

        Assert.Equal([samples.Photo], FileClipboard.FilesIn(data).Select(file => file.Path));
    });

    /// <summary>In the temp folder the result would be erased on the next start.</summary>
    [Fact]
    public Task Screenshot_result_goes_to_pictures() => OffscreenApp.Run(() =>
    {
        var file = FileClipboard.FilesIn(new DataObject(DataFormats.Bitmap, Screenshot())).Single();

        Assert.Equal(FileKind.Image, file.Kind);
        Assert.True(File.Exists(file.Path));
        Assert.Equal(
            Environment.GetFolderPath(Environment.SpecialFolder.MyPictures),
            Path.GetDirectoryName(file.NamePath)
        );
    });

    [Fact]
    public Task Text_is_ignored() => OffscreenApp.Run(() =>
        Assert.Empty(FileClipboard.FilesIn(new DataObject(DataFormats.UnicodeText, "hello"))));

    [Fact]
    public async Task Result_is_named_after_the_given_name()
    {
        var folder = Directory.CreateDirectory(Path.Combine(DataFolder.Root, "pasted")).FullName;
        var file = new SourceFile(samples.Photo, new FileInfo(samples.Photo).Length, FileKind.Image)
        {
            NamePath = Path.Combine(folder, "Picture.png")
        };
        var job = new Job(file, new Operation(OperationType.Convert) { Extension = ".webp" }, name: "");

        var result = await new JobMaker(new AppSettings()).Make(job, DataFolder.NewTempStem(), _ => { });

        Assert.Equal(folder, Path.GetDirectoryName(result));
        Assert.StartsWith("Picture", Path.GetFileName(result));
    }

    private static BitmapSource Screenshot() =>
        BitmapSource.Create(2, 2, 96, 96, PixelFormats.Bgr32, null, new byte[16], stride: 8);
}
