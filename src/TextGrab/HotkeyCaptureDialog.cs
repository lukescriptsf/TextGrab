namespace TextGrab;

/// <summary>Kleiner Dialog: Tastenkombination drücken, um sie aufzunehmen.</summary>
public sealed class HotkeyCaptureDialog : ThemedForm
{
    private readonly Label _label = new() { Dock = DockStyle.Top, Height = 70, TextAlign = ContentAlignment.MiddleCenter, Tag = "accent",
        Font = new Font("Segoe UI Semibold", 12f), Text = "Drücke jetzt die gewünschte Tastenkombination …" };
    private readonly RoundedButton _ok = new() { Text = "Übernehmen", Primary = true, DialogResult = DialogResult.OK, Enabled = false };
    private readonly RoundedButton _cancel = new() { Text = "Abbrechen", DialogResult = DialogResult.Cancel };
    private readonly HotkeyBinding _tmp;

    public bool Ctrl => _tmp.Ctrl;
    public bool Alt => _tmp.Alt;
    public bool Shift => _tmp.Shift;
    public Keys Key => _tmp.Key;

    public HotkeyCaptureDialog()
    {
        _tmp = new HotkeyBinding { Key = Keys.None };
        Text = "Shortcut aufnehmen";
        ClientSize = new Size(460, 170);
        Padding = new Padding(16);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        StartPosition = FormStartPosition.CenterParent;
        MaximizeBox = MinimizeBox = false;
        var panel = new FlowLayoutPanel { Dock = DockStyle.Bottom, FlowDirection = FlowDirection.RightToLeft, Height = 60, Padding = new Padding(0, 12, 0, 0) };
        _ok.Margin = new Padding(10, 0, 0, 0);
        _cancel.Margin = new Padding(10, 0, 0, 0);
        panel.Controls.Add(_cancel);
        panel.Controls.Add(_ok);
        Controls.Add(_label);
        Controls.Add(panel);
        AcceptButton = _ok;
        CancelButton = _cancel;
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        var key = keyData & Keys.KeyCode;
        if (key == Keys.Escape && (keyData & Keys.Modifiers) == 0) return base.ProcessCmdKey(ref msg, keyData);
        if (key is Keys.ControlKey or Keys.ShiftKey or Keys.Menu or Keys.LWin or Keys.RWin) return true;

        bool ctrl = (keyData & Keys.Control) != 0, alt = (keyData & Keys.Alt) != 0, shift = (keyData & Keys.Shift) != 0;
        bool isFKey = key >= Keys.F1 && key <= Keys.F24;
        if (!ctrl && !alt && !shift && !isFKey)
        {
            _label.Text = "Bitte mindestens Strg, Alt oder Umschalt verwenden.";
            return true;
        }
        _tmp.Ctrl = ctrl; _tmp.Alt = alt; _tmp.Shift = shift; _tmp.Key = key;
        _label.Text = _tmp.ToString();
        _ok.Enabled = true;
        return true;
    }
}
