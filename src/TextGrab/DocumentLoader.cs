using Windows.Data.Pdf;
using Windows.Storage;
using Windows.Storage.Streams;

namespace TextGrab;

/// <summary>Lädt Bilder und PDF-Dokumente (PDF über die in Windows eingebaute Windows.Data.Pdf-Engine).</summary>
public sealed class PdfFile
{
    private readonly PdfDocument _doc;
    public int PageCount => (int)_doc.PageCount;
    private PdfFile(PdfDocument doc) => _doc = doc;

    public static async Task<PdfFile> OpenAsync(string path)
    {
        var file = await StorageFile.GetFileFromPathAsync(path);
        return new PdfFile(await PdfDocument.LoadFromFileAsync(file));
    }

    public async Task<Bitmap> RenderAsync(int index)
    {
        using var page = _doc.GetPage((uint)index);
        var opts = new PdfPageRenderOptions { DestinationWidth = (uint)Math.Min(3000, Math.Max(600, page.Size.Width * 2)) };
        using var ms = new InMemoryRandomAccessStream();
        await page.RenderToStreamAsync(ms, opts);
        ms.Seek(0);
        using var stream = ms.AsStream();
        using var rendered = new Bitmap(stream);
        var white = new Bitmap(rendered.Width, rendered.Height);
        using var g = Graphics.FromImage(white);
        g.Clear(Color.White);
        g.DrawImage(rendered, 0, 0, rendered.Width, rendered.Height);
        return white;
    }
}

public static class ImageLoader
{
    public static readonly string[] ImageExtensions = { ".png", ".jpg", ".jpeg", ".bmp", ".gif", ".tif", ".tiff" };

    public static Bitmap LoadImage(string path)
    {
        using var img = Image.FromFile(path);
        return new Bitmap(img); // Kopie, damit die Datei nicht gesperrt bleibt
    }
}
