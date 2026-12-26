using System.Drawing.Imaging;

namespace TextGrab;

/// <summary>Hauptfenster: Bild/PDF öffnen (auch per Drag &amp; Drop), Bereich markieren, Text erkennen und kopieren.</summary>
public sealed class MainForm : Form
{
    private readonly Func<string> _lang;
    private readonly PictureBox _pic = new()
    {
        Dock = DockStyle.Fill, SizeMode = PictureBoxSizeMode.Zoom,
        BackColor = Color.FromArgb(45, 45, 45), Cursor = Cursors.Cross
    };
    private readonly TextBox _text = new()
    {
        Multiline = true, ScrollBars = ScrollBars.Vertical, Dock = DockStyle.Fill, AcceptsReturn = true,
        Font = new Font("Consolas", 11f), HideSelection = false
    };
    private readonly Label _hint = new()
    {
        Text = "Bild oder PDF hierher ziehen\noder oben „Öffnen“ wählen",
        ForeColor = Color.Gainsboro, BackColor = Color.Transparent, AutoSize = true,
        Font = new Font("Segoe UI", 13f)
    };
    private readonly ToolStripLabel _pageLabel = new("");
    private readonly ToolStripButton _prev = new("◀") { Enabled = false };
    private readonly ToolStripButton _next = new("▶") { Enabled = false };
    private readonly ToolStripStatusLabel _status = new("Bereit");
    private readonly CheckBox _single = new() { Text = "Als eine Zeile", AutoSize = true };
    private readonly CheckBox _append = new() { Text = "Ergebnisse anhängen", AutoSize = true };

    private Bitmap? _image;
    private PdfFile? _pdf;
    private int _page;
    private Point _start, _cur;
    private bool _dragging;
    private Rectangle _sel;

    public MainForm(Func<string> languageProvider)
    {
        _lang = languageProvider;
        Text = "TextGrab";
        Size = new Size(1100, 700);
        StartPosition = FormStartPosition.CenterScreen;
        Font = new Font("Segoe UI", 9.5f);
        AllowDrop = true;

        // Werkzeugleiste
        var tools = new ToolStrip { GripStyle = ToolStripGripStyle.Hidden };
        var open = new ToolStripButton("📂 Öffnen …");
        var paste = new ToolStripButton("📋 Aus Zwischenablage");
        var whole = new ToolStripButton("🔍 Ganzes Bild erkennen");
        open.Click += (_, _) => OpenDialog();
        paste.Click += (_, _) => PasteImage();
        whole.Click += async (_, _) => await RecognizeAsync(null);
        _prev.Click += async (_, _) => await ShowPageAsync(_page - 1);
        _next.Click += async (_, _) => await ShowPageAsync(_page + 1);
        tools.Items.AddRange(new ToolStripItem[]
        {
            open, paste, new ToolStripSeparator(), whole, new ToolStripSeparator(), _prev, _pageLabel, _next
        });

        // Statusleiste
        var statusStrip = new StatusStrip();
        statusStrip.Items.Add(_status);

        // Rechte Seite: Text + Buttons
        var copyAll = new Button { Text = "Alles kopieren", AutoSize = true };
        var copySel = new Button { Text = "Auswahl kopieren", AutoSize = true };
        var clear = new Button { Text = "Leeren", AutoSize = true };
        copyAll.Click += (_, _) => CopyText(_text.Text, "Alles kopiert");
        copySel.Click += (_, _) =>
        {
            if (_text.SelectionLength > 0) CopyText(_text.SelectedText, "Auswahl kopiert");
            else SetStatus("Erst Text im Ergebnisfeld markieren");
        };
        clear.Click += (_, _) => _text.Clear();
        var buttons = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 72, Padding = new Padding(6) };
        buttons.Controls.AddRange(new Control[] { copyAll, copySel, clear, _single, _append });

        var right = new Panel { Dock = DockStyle.Fill };
        right.Controls.Add(_text);
        right.Controls.Add(buttons);

        // Bildbereich
        _pic.Controls.Add(_hint);
        _hint.Location = new Point(30, 30);
        _pic.MouseDown += PicMouseDown;
        _pic.MouseMove += PicMouseMove;
        _pic.MouseUp += PicMouseUp;
        _pic.Paint += PicPaint;
        _pic.Resize += (_, _) => { _sel = Rectangle.Empty; _pic.Invalidate(); };

        var split = new SplitContainer { Dock = DockStyle.Fill, SplitterDistance = 680 };
        split.Panel1.Controls.Add(_pic);
        split.Panel2.Controls.Add(right);

        Controls.Add(split);
        Controls.Add(tools);
        Controls.Add(statusStrip);

        DragEnter += (_, e) =>
            e.Effect = e.Data?.GetDataPresent(DataFormats.FileDrop) == true ? DragDropEffects.Copy : DragDropEffects.None;
        DragDrop += async (_, e) =>
        {
            if (e.Data?.GetData(DataFormats.FileDrop) is string[] files && files.Length > 0)
                await LoadFileAsync(files[0]);
        };
        FormClosed += (_, _) => _image?.Dispose();
    }

    // ---------- Laden ----------

    private async void OpenDialog()
    {
        using var dlg = new OpenFileDialog
        {
            Title = "Bild oder PDF öffnen",
            Filter = "Bilder und PDFs|*.png;*.jpg;*.jpeg;*.bmp;*.gif;*.tif;*.tiff;*.pdf|Alle Dateien|*.*"
        };
        if (dlg.ShowDialog(this) == DialogResult.OK) await LoadFileAsync(dlg.FileName);
    }

    private async Task LoadFileAsync(string path)
    {
        try
        {
            SetStatus("Lade " + Path.GetFileName(path) + " …");
            _pdf = null;
            if (Path.GetExtension(path).Equals(".pdf", StringComparison.OrdinalIgnoreCase))
            {
                _pdf = await PdfFile.OpenAsync(path);
                await ShowPageAsync(0);
            }
            else
            {
                SetImage(ImageLoader.LoadImage(path));
                UpdatePager();
            }
            SetStatus($"{Path.GetFileName(path)} geladen – Bereich mit der Maus markieren");
        }
        catch (Exception ex)
        {
            SetStatus("Fehler: " + ex.Message);
        }
    }

    private async Task ShowPageAsync(int index)
    {
        if (_pdf == null || index < 0 || index >= _pdf.PageCount) return;
        try
        {
            _page = index;
            SetImage(await _pdf.RenderAsync(index));
            UpdatePager();
        }
        catch (Exception ex) { SetStatus("Fehler: " + ex.Message); }
    }

    private void PasteImage()
    {
        if (!Clipboard.ContainsImage()) { SetStatus("Kein Bild in der Zwischenablage"); return; }
        _pdf = null;
        using var img = Clipboard.GetImage();
        if (img == null) return;
        SetImage(new Bitmap(img));
        UpdatePager();
        SetStatus("Bild eingefügt – Bereich markieren");
    }

    private void SetImage(Bitmap bmp)
    {
        var old = _image;
        _image = bmp;
        _pic.Image = bmp;
        old?.Dispose();
        _sel = Rectangle.Empty;
        _hint.Visible = false;
        _pic.Invalidate();
    }

    private void UpdatePager()
    {
        bool multi = _pdf is { PageCount: > 1 };
        _prev.Enabled = multi && _page > 0;
        _next.Enabled = multi && _pdf != null && _page < _pdf.PageCount - 1;
        _pageLabel.Text = _pdf == null ? "" : $" Seite {_page + 1} / {_pdf.PageCount} ";
    }

    // ---------- Auswahl ----------

    private RectangleF DisplayRect()
    {
        if (_image == null) return RectangleF.Empty;
        float s = Math.Min((float)_pic.ClientSize.Width / _image.Width, (float)_pic.ClientSize.Height / _image.Height);
        float w = _image.Width * s, h = _image.Height * s;
        return new RectangleF((_pic.ClientSize.Width - w) / 2f, (_pic.ClientSize.Height - h) / 2f, w, h);
    }

    private static Rectangle Norm(Point a, Point b) =>
        new(Math.Min(a.X, b.X), Math.Min(a.Y, b.Y), Math.Abs(a.X - b.X), Math.Abs(a.Y - b.Y));

    private void PicMouseDown(object? s, MouseEventArgs e)
    {
        if (_image == null || e.Button != MouseButtons.Left) return;
        _start = _cur = e.Location;
        _dragging = true;
        _sel = Rectangle.Empty;
    }

    private void PicMouseMove(object? s, MouseEventArgs e)
    {
        if (!_dragging) return;
        _cur = e.Location;
        _sel = Norm(_start, _cur);
        _pic.Invalidate();
    }

    private async void PicMouseUp(object? s, MouseEventArgs e)
    {
        if (!_dragging) return;
        _dragging = false;
        _sel = Norm(_start, e.Location);
        _pic.Invalidate();
        if (_image == null || _sel.Width < 5 || _sel.Height < 5) return;

        var d = DisplayRect();
        float scale = _image.Width / d.Width;
        int x = (int)Math.Round((Math.Max(_sel.Left, d.Left) - d.Left) * scale);
        int y = (int)Math.Round((Math.Max(_sel.Top, d.Top) - d.Top) * scale);
        int r = (int)Math.Round((Math.Min(_sel.Right, d.Right) - d.Left) * scale);
        int b = (int)Math.Round((Math.Min(_sel.Bottom, d.Bottom) - d.Top) * scale);
        x = Math.Clamp(x, 0, _image.Width - 1);
        y = Math.Clamp(y, 0, _image.Height - 1);
        r = Math.Clamp(r, x + 1, _image.Width);
        b = Math.Clamp(b, y + 1, _image.Height);
        if (r - x < 3 || b - y < 3) return;
        await RecognizeAsync(new Rectangle(x, y, r - x, b - y));
    }

    private void PicPaint(object? s, PaintEventArgs e)
    {
        if (_sel.Width <= 0 || _sel.Height <= 0) return;
        using var fill = new SolidBrush(Color.FromArgb(50, 0, 191, 255));
        using var pen = new Pen(Color.DeepSkyBlue, 2);
        e.Graphics.FillRectangle(fill, _sel);
        e.Graphics.DrawRectangle(pen, _sel);
    }

    // ---------- OCR & Kopieren ----------

    private async Task RecognizeAsync(Rectangle? area)
    {
        if (_image == null) { SetStatus("Zuerst ein Bild oder PDF öffnen"); return; }
        Bitmap? crop = null;
        try
        {
            SetStatus("Erkenne Text …");
            crop = area == null
                ? new Bitmap(_image)
                : _image.Clone(area.Value, PixelFormat.Format32bppArgb);
            string t = await OcrService.RecognizeAsync(crop, _lang());
            if (_single.Checked) t = OcrService.ToSingleLine(t);
            if (string.IsNullOrWhiteSpace(t)) { SetStatus("Kein Text erkannt"); return; }

            if (_append.Checked && _text.TextLength > 0)
                _text.AppendText(Environment.NewLine + t);
            else
                _text.Text = t;
            SetStatus("Text erkannt – im Ergebnisfeld markieren oder kopieren");
        }
        catch (Exception ex) { SetStatus("Fehler: " + ex.Message); }
        finally { crop?.Dispose(); }
    }

    private void CopyText(string text, string message)
    {
        if (text.Length == 0) { SetStatus("Nichts zu kopieren"); return; }
        try { Clipboard.SetText(text); SetStatus(message); }
        catch { SetStatus("Zwischenablage nicht verfügbar"); }
    }

    private void SetStatus(string s) => _status.Text = s;
}
