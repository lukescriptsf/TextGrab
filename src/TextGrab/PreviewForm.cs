namespace TextGrab;

/// <summary>Vorschaufenster: zeigt den markierten Ausschnitt und den erkannten Text zum Auswählen/Kopieren.</summary>
public sealed class PreviewForm : Form
{
    private readonly Bitmap _image;
    private readonly string _original;
    private readonly TextBox _box = new()
    {
        Multiline = true, ScrollBars = ScrollBars.Vertical, Dock = DockStyle.Fill, AcceptsReturn = true,
        Font = new Font("Consolas", 11f), HideSelection = false
    };
    private readonly CheckBox _single = new() { Text = "Als eine Zeile", AutoSize = true, Margin = new Padding(12, 8, 0, 0) };
    private readonly Label _status = new() { AutoSize = true, Margin = new Padding(12, 8, 0, 0), ForeColor = Color.SeaGreen };

    public PreviewForm(Bitmap image, string text)
    {
        _image = image;
        _original = string.IsNullOrWhiteSpace(text) ? "" : text;
        Text = "TextGrab – Vorschau";
        Size = new Size(660, 580);
        StartPosition = FormStartPosition.CenterScreen;
        TopMost = true;
        Font = new Font("Segoe UI", 9.5f);

        _box.Text = _original;
        var pic = new PictureBox
        {
            Dock = DockStyle.Top, Height = 150, SizeMode = PictureBoxSizeMode.Zoom,
            Image = _image, BackColor = Color.FromArgb(235, 235, 235)
        };

        var copyAll = new Button { Text = "Alles kopieren", AutoSize = true };
        var copySel = new Button { Text = "Auswahl kopieren", AutoSize = true };
        var close = new Button { Text = "Schließen", AutoSize = true, DialogResult = DialogResult.Cancel };
        copyAll.Click += (_, _) => CopyText(_box.Text, "Alles kopiert");
        copySel.Click += (_, _) =>
        {
            if (_box.SelectionLength > 0) CopyText(_box.SelectedText, "Auswahl kopiert");
            else _status.Text = "Erst Text markieren";
        };
        close.Click += (_, _) => Close();
        _single.CheckedChanged += (_, _) =>
            _box.Text = _single.Checked ? OcrService.ToSingleLine(_original) : _original;

        var bar = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 48, Padding = new Padding(8) };
        bar.Controls.AddRange(new Control[] { copyAll, copySel, close, _single, _status });

        Controls.Add(_box);
        Controls.Add(pic);
        Controls.Add(bar);
        CancelButton = close;

        if (_original.Length == 0) _status.Text = "Kein Text erkannt";
        Shown += (_, _) => { _box.Focus(); _box.Select(0, 0); };
        FormClosed += (_, _) => _image.Dispose();
    }

    private void CopyText(string text, string message)
    {
        if (text.Length == 0) { _status.Text = "Nichts zu kopieren"; return; }
        try { Clipboard.SetText(text); _status.Text = message; }
        catch { _status.Text = "Zwischenablage nicht verfügbar"; }
    }
}
