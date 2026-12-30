using System.Runtime.InteropServices;

namespace FileRing.Documents;

/// <summary>PDFium functions. Only <see cref="PdfFile"/> calls them: two threads at once are not allowed.</summary>
internal static class PdfiumMethods
{
    public const uint WrongPassword = 4;
    public const int ImageObject = 3;

    /// <summary>Draw together with the notes and signatures on top of the page.</summary>
    public const int WithAnnotations = 0x01;

    /// <summary>Write the file anew instead of appending the changes at the end.</summary>
    public const uint SaveFromScratch = 2;

    private const string Library = "pdfium.dll";

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    public delegate int ReadBlock(IntPtr parameter, uint position, IntPtr buffer, uint size);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    public delegate int WriteBlock(IntPtr self, IntPtr data, uint size);

    [StructLayout(LayoutKind.Sequential)]
    public struct FileSource
    {
        public uint Length;
        public ReadBlock Read;
        public IntPtr Parameter;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct FileWrite
    {
        public int Version;
        public WriteBlock Write;
    }

    [DllImport(Library)]
    public static extern void FPDF_InitLibrary();

    [DllImport(Library)]
    public static extern IntPtr FPDF_LoadDocument(
        [MarshalAs(UnmanagedType.LPUTF8Str)] string path,
        IntPtr password);

    [DllImport(Library)]
    public static extern IntPtr FPDF_CreateNewDocument();

    [DllImport(Library)]
    public static extern void FPDF_CloseDocument(IntPtr document);

    [DllImport(Library)]
    public static extern uint FPDF_GetLastError();

    [DllImport(Library)]
    public static extern int FPDF_GetPageCount(IntPtr document);

    [DllImport(Library)]
    public static extern int FPDF_ImportPages(
        IntPtr target,
        IntPtr source,
        IntPtr pageRange,
        int index);

    [DllImport(Library)]
    public static extern int FPDF_ImportPagesByIndex(
        IntPtr target,
        IntPtr source,
        int[] pages,
        uint count,
        int index);

    /// <summary>How many clockwise quarter turns are recorded for the page.</summary>
    [DllImport(Library)]
    public static extern int FPDFPage_GetRotation(IntPtr page);

    [DllImport(Library)]
    public static extern void FPDFPage_SetRotation(IntPtr page, int turns);

    [DllImport(Library)]
    public static extern int FPDF_SaveAsCopy(IntPtr document, ref FileWrite file, uint flags);

    [DllImport(Library)]
    public static extern IntPtr FPDF_LoadPage(IntPtr document, int index);

    [DllImport(Library)]
    public static extern IntPtr FPDFPage_New(
        IntPtr document,
        int index,
        double width,
        double height);

    [DllImport(Library)]
    public static extern void FPDF_ClosePage(IntPtr page);

    [DllImport(Library)]
    public static extern float FPDF_GetPageWidthF(IntPtr page);

    [DllImport(Library)]
    public static extern float FPDF_GetPageHeightF(IntPtr page);

    [DllImport(Library)]
    public static extern int FPDFPage_GenerateContent(IntPtr page);

    [DllImport(Library)]
    public static extern int FPDFPage_CountObjects(IntPtr page);

    [DllImport(Library)]
    public static extern IntPtr FPDFPage_GetObject(IntPtr page, int index);

    [DllImport(Library)]
    public static extern void FPDFPage_InsertObject(IntPtr page, IntPtr pageObject);

    [DllImport(Library)]
    public static extern int FPDFPageObj_GetType(IntPtr pageObject);

    [DllImport(Library)]
    public static extern int FPDFPageObj_GetBounds(
        IntPtr pageObject,
        out float left,
        out float bottom,
        out float right,
        out float top);

    [DllImport(Library)]
    public static extern IntPtr FPDFPageObj_NewImageObj(IntPtr document);

    [DllImport(Library)]
    public static extern int FPDFImageObj_LoadJpegFileInline(
        IntPtr[] pages,
        int count,
        IntPtr image,
        ref FileSource file);

    [DllImport(Library)]
    public static extern int FPDFImageObj_SetMatrix(
        IntPtr image,
        double a,
        double b,
        double c,
        double d,
        double e,
        double f);

    [DllImport(Library)]
    public static extern int FPDFImageObj_GetImagePixelSize(
        IntPtr image,
        out uint width,
        out uint height);

    [DllImport(Library)]
    public static extern uint FPDFImageObj_GetImageDataRaw(IntPtr image, IntPtr buffer, uint length);

    /// <summary>The picture itself, without its transparency.</summary>
    [DllImport(Library)]
    public static extern IntPtr FPDFImageObj_GetBitmap(IntPtr image);

    /// <summary>The picture as it looks on the page, with transparency.</summary>
    [DllImport(Library)]
    public static extern IntPtr FPDFImageObj_GetRenderedBitmap(
        IntPtr document,
        IntPtr page,
        IntPtr image);

    [DllImport(Library)]
    public static extern IntPtr FPDFBitmap_Create(int width, int height, int hasAlpha);

    [DllImport(Library)]
    public static extern void FPDFBitmap_FillRect(
        IntPtr bitmap,
        int left,
        int top,
        int width,
        int height,
        uint color);

    [DllImport(Library)]
    public static extern int FPDFBitmap_GetFormat(IntPtr bitmap);

    [DllImport(Library)]
    public static extern IntPtr FPDFBitmap_GetBuffer(IntPtr bitmap);

    [DllImport(Library)]
    public static extern int FPDFBitmap_GetWidth(IntPtr bitmap);

    [DllImport(Library)]
    public static extern int FPDFBitmap_GetHeight(IntPtr bitmap);

    [DllImport(Library)]
    public static extern int FPDFBitmap_GetStride(IntPtr bitmap);

    [DllImport(Library)]
    public static extern void FPDFBitmap_Destroy(IntPtr bitmap);

    [DllImport(Library)]
    public static extern void FPDF_RenderPageBitmap(
        IntPtr bitmap,
        IntPtr page,
        int left,
        int top,
        int width,
        int height,
        int rotation,
        int flags);

    [DllImport(Library)]
    public static extern IntPtr FPDFDOC_InitFormFillEnvironment(IntPtr document, IntPtr callbacks);

    [DllImport(Library)]
    public static extern void FPDFDOC_ExitFormFillEnvironment(IntPtr form);

    [DllImport(Library)]
    public static extern void FPDF_SetFormFieldHighlightAlpha(IntPtr form, byte alpha);

    [DllImport(Library)]
    public static extern void FPDF_FFLDraw(
        IntPtr form,
        IntPtr bitmap,
        IntPtr page,
        int left,
        int top,
        int width,
        int height,
        int rotation,
        int flags);

    [DllImport(Library)]
    public static extern IntPtr FPDFText_LoadPage(IntPtr page);

    [DllImport(Library)]
    public static extern void FPDFText_ClosePage(IntPtr textPage);

    [DllImport(Library)]
    public static extern int FPDFText_CountChars(IntPtr textPage);

    /// <summary>⚠️ Without <c>Unicode</c> .NET gives half the space needed, and PDFium corrupts memory.</summary>
    [DllImport(Library, CharSet = CharSet.Unicode)]
    public static extern int FPDFText_GetText(
        IntPtr textPage,
        int start,
        int count,
        [Out] char[] text);
}
