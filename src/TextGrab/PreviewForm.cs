namespace TextGrab;

/// <summary>Vorschaufenster: zeigt den markierten Ausschnitt und den erkannten Text zum Auswählen/Kopieren.</summary>
public sealed class PreviewForm : ThemedForm
{
    private readonly Bitmap _image;
    private readonly string _original;
    private readonly TextBox _box = new()
    {
        Multiline = true, ScrollBars = ScrollBars.Vertical, Dock = DockStyle.Fill, AcceptsReturn = true,
        Font = new Font("Consolas", 11f), HideSelection = false, BorderStyle = BorderStyle.None
    };
    private readonly CheckBox _single = new() { Text = "Als eine Zeile", AutoSize = true, Margin = new Padding(8, 9, 0, 0) };
    private readonly Label _status = new() { AutoSize = true, Margin = new Padding(12, 11, 0, 0), Tag = "accent" };

    public PreviewForm(Bitmap image, string text)
    {
        _image = image;
        _original = string.IsNullOrWhiteSpace(text) ? "" : text;
        Text = "TextGrab – Vorschau";
        Size = new Size(700, 640);
        MinimumSize = new Size(520, 460);
        StartPosition = FormStartPosition.CenterScreen;
        TopMost = true;
        Padding = new Padding(18);

        _box.Text = _original;

        var textCard = new CardPanel { Dock = DockStyle.Fill, Input = true, Padding = new Padding(16, 14, 12, 14) };
        textCard.Controls.Add(_box);

        var picCard = new CardPanel { Dock = DockStyle.Top, Height = 170, Padding = new Padding(10) };
        picCard.Controls.Add(new PictureBox { Dock = DockStyle.Fill, SizeMode = PictureBoxSizeMode.Zoom, Image = _image });

        var title = new Label
        {
            Text = "Vorschau", Dock = DockStyle.Top, Height = 40, Tag = "accent",
            Font = new Font("Segoe UI Semibold", 16f), TextAlign = ContentAlignment.MiddleLeft
        };

        var copyAll = new RoundedButton { Text = "Alles kopieren", Primary = true };
        var copySel = new RoundedButton { Text = "Auswahl kopieren" };
        var close = new RoundedButton { Text = "Schließen", DialogResult = DialogResult.Cancel };
        copyAll.Click += (_, _) => CopyText(_box.Text, "Alles kopiert");
        copySel.Click += (_, _) =>
        {
            if (_box.SelectionLength > 0) CopyText(_box.SelectedText, "Auswahl kopiert");
            else _status.Text = "Erst Text markieren";
        };
        close.Click += (_, _) => Close();
        _single.CheckedChanged += (_, _) =>
            _box.Text = _single.Checked ? OcrService.ToSingleLine(_original) : _original;

        var bar = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 62, Padding = new Padding(0, 16, 0, 0), WrapContents = false };
        bar.Controls.AddRange(new Control[] { copyAll, copySel, close, _single, _status });

        Controls.Add(textCard);
        Controls.Add(new Panel { Dock = DockStyle.Top, Height = 12 });
        Controls.Add(picCard);
        Controls.Add(title);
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
