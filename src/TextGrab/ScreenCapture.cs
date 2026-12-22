using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace TextGrab;

public static class ScreenCapture
{
    [DllImport("user32.dll")] private static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] private static extern bool GetWindowRect(IntPtr hWnd, out RECT rect);
    [StructLayout(LayoutKind.Sequential)] private struct RECT { public int L, T, R, B; }

    public static Rectangle VirtualScreen => SystemInformation.VirtualScreen;

    /// <summary>Screenshot aller Monitore (physische Pixel).</summary>
    public static Bitmap CaptureVirtualScreen()
    {
        var vs = VirtualScreen;
        var bmp = new Bitmap(vs.Width, vs.Height, PixelFormat.Format32bppArgb);
        using var g = Graphics.FromImage(bmp);
        g.CopyFromScreen(vs.Left, vs.Top, 0, 0, vs.Size, CopyPixelOperation.SourceCopy);
        return bmp;
    }

    /// <summary>Rechteck des aktiven Fensters relativ zum virtuellen Screenshot.</summary>
    public static Rectangle? ActiveWindowRect()
    {
        var h = GetForegroundWindow();
        if (h == IntPtr.Zero || !GetWindowRect(h, out var r)) return null;
        var vs = VirtualScreen;
        var rect = Rectangle.FromLTRB(r.L - vs.Left, r.T - vs.Top, r.R - vs.Left, r.B - vs.Top);
        rect.Intersect(new Rectangle(Point.Empty, vs.Size));
        return rect.Width > 0 && rect.Height > 0 ? rect : null;
    }

    public static Bitmap Crop(Bitmap src, Rectangle area) => src.Clone(area, PixelFormat.Format32bppArgb);
}
