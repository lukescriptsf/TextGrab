using System.Drawing.Imaging;
using Windows.Globalization;
using Windows.Graphics.Imaging;
using Windows.Media.Ocr;

namespace TextGrab;

/// <summary>Nutzt die in Windows 10/11 eingebaute OCR-Engine (offline, keine Zusatz-Downloads im Programm).</summary>
public static class OcrService
{
    public static string ToSingleLine(string text) =>
        string.Join(" ", text.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries).Select(s => s.Trim()));

    public static IEnumerable<string> AvailableLanguages() =>
        OcrEngine.AvailableRecognizerLanguages.Select(l => l.LanguageTag);

    private static OcrEngine? CreateEngine(string languageTag)
    {
        if (!string.IsNullOrWhiteSpace(languageTag))
        {
            var e = OcrEngine.TryCreateFromLanguage(new Language(languageTag));
            if (e != null) return e;
        }
        return OcrEngine.TryCreateFromUserProfileLanguages();
    }

    public static async Task<string> RecognizeAsync(Bitmap bitmap, string languageTag)
    {
        var engine = CreateEngine(languageTag)
            ?? throw new InvalidOperationException(
                "Keine OCR-Sprache verfügbar. Installiere ein Sprachpaket unter Windows-Einstellungen > Zeit & Sprache.");

        // Kleine Ausschnitte vergrößern -> deutlich bessere Erkennung.
        Bitmap work = bitmap;
        bool scaled = false;
        int max = (int)OcrEngine.MaxImageDimension;
        if (bitmap.Height < 120 && bitmap.Width * 2 <= max)
        {
            work = new Bitmap(bitmap.Width * 2, bitmap.Height * 2, PixelFormat.Format32bppArgb);
            using var g = Graphics.FromImage(work);
            g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
            g.DrawImage(bitmap, 0, 0, work.Width, work.Height);
            scaled = true;
        }
        if (work.Width > max || work.Height > max)
        {
            double f = Math.Min((double)max / work.Width, (double)max / work.Height);
            var small = new Bitmap(work, Math.Max(1, (int)(work.Width * f)), Math.Max(1, (int)(work.Height * f)));
            if (scaled) work.Dispose();
            work = small;
            scaled = true;
        }

        try
        {
            using var ms = new MemoryStream();
            work.Save(ms, ImageFormat.Png);
            ms.Position = 0;
            var decoder = await BitmapDecoder.CreateAsync(ms.AsRandomAccessStream());
            using var soft = await decoder.GetSoftwareBitmapAsync(BitmapPixelFormat.Bgra8, BitmapAlphaMode.Premultiplied);
            var result = await engine.RecognizeAsync(soft);
            return string.Join(Environment.NewLine, result.Lines.Select(l => l.Text)).Trim();
        }
        finally
        {
            if (scaled) work.Dispose();
        }
    }
}
