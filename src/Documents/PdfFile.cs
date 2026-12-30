using System.Runtime.InteropServices;

using FileRing.Core;

using ImageMagick;

using static FileRing.Documents.PdfiumMethods;

namespace FileRing.Documents;

/// <summary>
/// An open PDF. The library cannot work from two threads at once, and the card asks for the first
/// page while compression is running, so every call waits for its turn.
/// </summary>
public sealed class PdfFile : IDisposable
{
    /// <summary>PDF measures sizes in points, 72 per inch.</summary>
    private const double PointsPerInch = 72;

    /// <summary>A life-size poster would take gigabytes of memory.</summary>
    private const double MaxSide = 6000;

    /// <summary>An A4 sheet in points: a page made from a picture takes this width.</summary>
    private const double PaperShortSide = 595;
    private const double PaperLongSide = 842;

    private const uint White = 0xFFFFFFFF;

    /// <summary>With a margin: PDFium reads as much of the form description as it needs.</summary>
    private const int FormCallbacksSize = 1024;

    private static readonly Lock Gate = new();
    private static bool _isLibraryReady;

    private readonly IntPtr _document;
    private readonly IntPtr _formCallbacks;
    private readonly IntPtr _form;

    private PdfFile(IntPtr document)
    {
        _document = document;

        // Without this, filled-in form fields would stay empty.
        _formCallbacks = Marshal.AllocHGlobal(FormCallbacksSize);
        Marshal.Copy(new byte[FormCallbacksSize], 0, _formCallbacks, FormCallbacksSize);
        Marshal.WriteInt32(_formCallbacks, 1);
        _form = FPDFDOC_InitFormFillEnvironment(document, _formCallbacks);
        FPDF_SetFormFieldHighlightAlpha(_form, 0);

        PageCount = FPDF_GetPageCount(document);
    }

    public int PageCount { get; private set; }

    public static PdfFile Open(string path)
    {
        if (!File.Exists(path))
            throw new FileNotFoundException(null, path);

        lock (Gate)
        {
            PrepareLibrary();
            var document = FPDF_LoadDocument(path, IntPtr.Zero);
            if (document != IntPtr.Zero)
                return new PdfFile(document);

            var isProtected = FPDF_GetLastError() == WrongPassword;
            throw new JobException(isProtected ? ErrorCode.Protected : ErrorCode.BrokenFile);
        }
    }

    public static PdfFile Create()
    {
        lock (Gate)
        {
            PrepareLibrary();

            return new PdfFile(FPDF_CreateNewDocument());
        }
    }

    public void Dispose()
    {
        lock (Gate)
        {
            FPDFDOC_ExitFormFillEnvironment(_form);
            FPDF_CloseDocument(_document);
            Marshal.FreeHGlobal(_formCallbacks);
        }
    }

    /// <summary>The page as a picture on a white sheet.</summary>
    public MagickImage Draw(int index, double dotsPerInch)
    {
        lock (Gate)
        {
            var page = OpenPage(index);
            var pageWidth = FPDF_GetPageWidthF(page);
            var pageHeight = FPDF_GetPageHeightF(page);
            var zoom = Math.Min(
                dotsPerInch / PointsPerInch,
                MaxSide / Math.Max(pageWidth, pageHeight)
            );
            var width = Math.Max(1, (int)Math.Round(pageWidth * zoom));
            var height = Math.Max(1, (int)Math.Round(pageHeight * zoom));

            var bitmap = FPDFBitmap_Create(width, height, hasAlpha: 0);
            try
            {
                FPDFBitmap_FillRect(bitmap, 0, 0, width, height, White);
                FPDF_RenderPageBitmap(bitmap, page, 0, 0, width, height, 0, WithAnnotations);
                FPDF_FFLDraw(_form, bitmap, page, 0, 0, width, height, 0, WithAnnotations);

                return ToImage(bitmap);
            }
            finally
            {
                FPDFBitmap_Destroy(bitmap);
                FPDF_ClosePage(page);
            }
        }
    }

    public string TextOf(int index)
    {
        lock (Gate)
        {
            var page = OpenPage(index);
            var textPage = FPDFText_LoadPage(page);
            try
            {
                var count = FPDFText_CountChars(textPage);
                if (count <= 0)
                    return "";

                // One more slot for the zero at the end.
                var text = new char[count + 1];
                var written = FPDFText_GetText(textPage, 0, count, text);

                return new string(text, 0, Math.Max(0, written - 1));
            }
            finally
            {
                FPDFText_ClosePage(textPage);
                FPDF_ClosePage(page);
            }
        }
    }

    /// <summary>How many bytes each picture on the page takes, without unpacking.</summary>
    public List<uint> PictureSizes(int index)
    {
        lock (Gate)
        {
            var page = OpenPage(index);
            try
            {
                return [.. PicturesOf(page).Select(SizeOf)];
            }
            finally
            {
                FPDF_ClosePage(page);
            }
        }
    }

    /// <summary>
    /// Recompresses the pictures on a page and leaves the text alone. Pictures with a size from
    /// <paramref name="repeated"/> appear on many pages and are stored in the file once: replacing
    /// them would multiply them.
    /// </summary>
    public void ShrinkPictures(
        int index,
        double dotsPerInch,
        uint quality,
        IReadOnlySet<uint> repeated)
    {
        lock (Gate)
        {
            var page = OpenPage(index);
            try
            {
                var isChanged = false;
                foreach (var picture in PicturesOf(page).Where(image => !repeated.Contains(SizeOf(image))))
                    isChanged |= Shrink(page, picture, dotsPerInch, quality);

                if (isChanged)
                    FPDFPage_GenerateContent(page);
            }
            finally
            {
                FPDF_ClosePage(page);
            }
        }
    }

    public void Append(PdfFile other)
    {
        lock (Gate)
        {
            if (FPDF_ImportPages(_document, other._document, IntPtr.Zero, PageCount) == 0)
                throw new JobException(ErrorCode.BrokenFile);

            PageCount = FPDF_GetPageCount(_document);
        }
    }

    /// <summary>Adds one page of another file and rotates it by that many more quarter turns.</summary>
    public void AppendPage(PdfFile other, int index, int turns)
    {
        lock (Gate)
        {
            if (FPDF_ImportPagesByIndex(_document, other._document, [index], 1, PageCount) == 0)
                throw new JobException(ErrorCode.BrokenFile);

            var page = OpenPage(PageCount);
            FPDFPage_SetRotation(page, (FPDFPage_GetRotation(page) + turns) % 4);
            FPDF_ClosePage(page);

            PageCount++;
        }
    }

    /// <summary>A picture becomes a page as wide as an A4 sheet, with no margins and no cropping.</summary>
    public void AppendPicture(byte[] jpeg, uint width, uint height)
    {
        lock (Gate)
        {
            var pageWidth = width > height ? PaperLongSide : PaperShortSide;
            var pageHeight = pageWidth * height / width;

            var page = FPDFPage_New(_document, PageCount, pageWidth, pageHeight);
            var picture = FPDFPageObj_NewImageObj(_document);
            LoadJpeg(page, picture, jpeg);
            FPDFImageObj_SetMatrix(picture, pageWidth, 0, 0, pageHeight, 0, 0);
            FPDFPage_InsertObject(page, picture);
            FPDFPage_GenerateContent(page);
            FPDF_ClosePage(page);

            PageCount++;
        }
    }

    public void Save(string path)
    {
        lock (Gate)
        {
            using var file = File.Create(path);
            int Write(IntPtr self, IntPtr data, uint size)
            {
                var block = new byte[size];
                Marshal.Copy(data, block, 0, block.Length);
                file.Write(block);

                return 1;
            }

            var target = new FileWrite { Version = 1, Write = Write };
            var isSaved = FPDF_SaveAsCopy(_document, ref target, SaveFromScratch) != 0;
            GC.KeepAlive(target.Write);

            if (!isSaved)
                throw new JobException(ErrorCode.BrokenFile);
        }
    }

    private static void PrepareLibrary()
    {
        if (_isLibraryReady)
            return;

        FPDF_InitLibrary();
        _isLibraryReady = true;
    }

    private IntPtr OpenPage(int index)
    {
        var page = FPDF_LoadPage(_document, index);

        return page != IntPtr.Zero ? page : throw new JobException(ErrorCode.BrokenFile);
    }

    private static List<IntPtr> PicturesOf(IntPtr page) =>
    [
        .. Enumerable
            .Range(0, FPDFPage_CountObjects(page))
            .Select(index => FPDFPage_GetObject(page, index))
            .Where(item => FPDFPageObj_GetType(item) == ImageObject)
    ];

    private static uint SizeOf(IntPtr picture) => FPDFImageObj_GetImageDataRaw(picture, IntPtr.Zero, 0);

    private bool Shrink(
        IntPtr page,
        IntPtr picture,
        double dotsPerInch,
        uint quality)
    {
        // JPEG has no transparency: a signature or a stamp would turn into a black square.
        if (HasTransparency(page, picture))
            return false;

        var bitmap = FPDFImageObj_GetBitmap(picture);
        if (bitmap == IntPtr.Zero)
            return false;

        byte[] jpeg;
        try
        {
            using var image = ToImage(bitmap);
            var zoom = dotsPerInch / DotsPerInch(picture, image.Width, image.Height);
            if (zoom < 1)
            {
                image.Resize(
                    (uint)Math.Max(1, image.Width * zoom),
                    (uint)Math.Max(1, image.Height * zoom)
                );
            }

            image.Quality = quality;
            jpeg = image.ToByteArray(MagickFormat.Jpeg);
        }
        finally
        {
            FPDFBitmap_Destroy(bitmap);
        }

        // A black-and-white scan can be compressed better than JPEG is able to.
        if (jpeg.Length >= SizeOf(picture))
            return false;

        LoadJpeg(page, picture, jpeg);

        return true;
    }

    /// <summary>How dense the picture is on the sheet. The higher, the more boldly it can be downscaled.</summary>
    private static double DotsPerInch(IntPtr picture, uint width, uint height)
    {
        FPDFPageObj_GetBounds(picture, out var left, out var bottom, out var right, out var top);
        var longSide = Math.Max(right - left, top - bottom);

        return Math.Max(width, height) / (longSide / PointsPerInch);
    }

    private bool HasTransparency(IntPtr page, IntPtr picture)
    {
        var bitmap = FPDFImageObj_GetRenderedBitmap(_document, page, picture);
        if (bitmap == IntPtr.Zero)
            return true;

        try
        {
            using var image = ToImage(bitmap);
            // The very edge is almost always translucent: a picture rarely lands exactly on pixels.
            if (image.Width > 6 && image.Height > 6)
                image.Shave(2, 2);

            return !image.IsOpaque;
        }
        finally
        {
            FPDFBitmap_Destroy(bitmap);
        }
    }

    private static void LoadJpeg(IntPtr page, IntPtr picture, byte[] jpeg)
    {
        int Read(IntPtr parameter, uint position, IntPtr buffer, uint size)
        {
            Marshal.Copy(jpeg, (int)position, buffer, (int)size);

            return 1;
        }

        var source = new FileSource { Length = (uint)jpeg.Length, Read = Read };
        var isLoaded = FPDFImageObj_LoadJpegFileInline([page], 1, picture, ref source) != 0;
        GC.KeepAlive(source.Read);

        if (!isLoaded)
            throw new JobException(ErrorCode.BrokenFile);
    }

    private static MagickImage ToImage(IntPtr bitmap)
    {
        var width = FPDFBitmap_GetWidth(bitmap);
        var height = FPDFBitmap_GetHeight(bitmap);
        var stride = FPDFBitmap_GetStride(bitmap);
        var start = FPDFBitmap_GetBuffer(bitmap);

        // Color order by the PDFium format number. P means "a byte that means nothing".
        var channels = FPDFBitmap_GetFormat(bitmap) switch
        {
            1 => "I",
            2 => "BGR",
            3 => "BGRP",
            _ => "BGRA"
        };

        var rowLength = width * channels.Length;
        var pixels = new byte[rowLength * height];
        for (var row = 0; row < height; row++)
            Marshal.Copy(start + row * stride, pixels, row * rowLength, rowLength);

        var settings = new PixelReadSettings(
            (uint)width,
            (uint)height,
            StorageType.Char,
            channels
        );

        return new MagickImage(pixels, settings);
    }
}
