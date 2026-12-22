namespace TextGrab;

/// <summary>Vollbild-Overlay über allen Monitoren zum Markieren eines Bereichs (Esc = Abbruch).</summary>
public sealed class RegionSelector : Form
{
    private readonly Bitmap _shot;
    private Point _start, _current;
    private bool _dragging;
    public Rectangle? Selection { get; private set; }

    public RegionSelector(Bitmap screenshot)
    {
        _shot = screenshot;
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.Manual;
        Bounds = ScreenCapture.VirtualScreen;
        TopMost = true;
        ShowInTaskbar = false;
        Cursor = Cursors.Cross;
        DoubleBuffered = true;
        KeyPreview = true;
    }

    private Rectangle CurrentRect() => new(
        Math.Min(_start.X, _current.X), Math.Min(_start.Y, _current.Y),
        Math.Abs(_start.X - _current.X), Math.Abs(_start.Y - _current.Y));

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.DrawImageUnscaled(_shot, 0, 0);
        using var dim = new SolidBrush(Color.FromArgb(130, 0, 0, 0));
        g.FillRectangle(dim, ClientRectangle);
        if (_dragging)
        {
            var r = CurrentRect();
            if (r.Width > 0 && r.Height > 0)
            {
                g.DrawImage(_shot, r, r, GraphicsUnit.Pixel);
                using var pen = new Pen(Color.DeepSkyBlue, 2);
                g.DrawRectangle(pen, r);
                string label = $"{r.Width} × {r.Height}";
                g.DrawString(label, Font, Brushes.White, r.X + 2, Math.Max(0, r.Y - 18));
            }
        }
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Right) { Close(); return; }
        _start = _current = e.Location;
        _dragging = true;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        if (!_dragging) return;
        _current = e.Location;
        Invalidate();
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        if (!_dragging) return;
        _dragging = false;
        var r = CurrentRect();
        if (r.Width >= 5 && r.Height >= 5) Selection = r;
        Close();
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Escape) Close();
        base.OnKeyDown(e);
    }
}
