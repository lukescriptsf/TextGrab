using Microsoft.Win32;

namespace TextGrab;

public sealed class SettingsForm : ThemedForm
{
    private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private readonly AppSettings _settings;
    private readonly List<HotkeyBinding> _work;
    private readonly ThemeMode _originalMode;
    private readonly DataGridView _grid = new();
    private readonly ComboBox _lang = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 170 };
    private readonly ComboBox _theme = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 140 };
    private readonly CheckBox _notify = new() { Text = "Benachrichtigung nach dem Kopieren anzeigen", AutoSize = true };
    private readonly CheckBox _autostart = new() { Text = "Mit Windows starten", AutoSize = true };

    private static readonly (ThemeMode Mode, string Label)[] ThemeItems =
    {
        (ThemeMode.System, "System"), (ThemeMode.Light, "Hell"), (ThemeMode.Dark, "Dunkel")
    };

    public SettingsForm(AppSettings settings)
    {
        _settings = settings;
        _originalMode = settings.Appearance;
        _work = settings.Hotkeys.Select(h => new HotkeyBinding
        {
            Name = h.Name, Action = h.Action, Ctrl = h.Ctrl, Alt = h.Alt, Shift = h.Shift, Key = h.Key, Enabled = h.Enabled
        }).ToList();

        Text = "TextGrab – Einstellungen";
        Size = new Size(960, 700);
        MinimumSize = new Size(820, 600);
        StartPosition = FormStartPosition.CenterScreen;
        Padding = new Padding(18, 14, 18, 14);

        BuildGrid();

        // Kopf
        var title = new Label
        {
            Text = "Einstellungen", Dock = DockStyle.Top, Height = 46, Tag = "accent",
            Font = new Font("Segoe UI Semibold", 18f), TextAlign = ContentAlignment.MiddleLeft
        };

        // Shortcut-Karte
        var add = new RoundedButton { Text = "＋  Shortcut hinzufügen", Primary = true };
        var del = new RoundedButton { Text = "Entfernen" };
        add.Click += (_, _) => { _work.Add(new HotkeyBinding()); Reload(); };
        del.Click += (_, _) =>
        {
            if (_grid.CurrentRow is { } r && r.Index >= 0 && r.Index < _work.Count) { _work.RemoveAt(r.Index); Reload(); }
        };
        var tools = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 54, WrapContents = false, Padding = new Padding(0, 0, 0, 10) };
        tools.Controls.AddRange(new Control[] { add, del });
        var gridCard = new CardPanel { Dock = DockStyle.Fill, Padding = new Padding(16, 14, 16, 8) };
        gridCard.Controls.Add(_grid);
        gridCard.Controls.Add(tools);

        // Optionen-Karte
        _lang.Items.Add("(Windows-Standard)");
        foreach (var l in OcrService.AvailableLanguages()) _lang.Items.Add(l);
        _lang.SelectedItem = string.IsNullOrEmpty(settings.OcrLanguage) ? "(Windows-Standard)" : settings.OcrLanguage;
        if (_lang.SelectedIndex < 0) _lang.SelectedIndex = 0;

        foreach (var t in ThemeItems) _theme.Items.Add(t.Label);
        _theme.SelectedIndex = Array.FindIndex(ThemeItems, t => t.Mode == settings.Appearance);
        if (_theme.SelectedIndex < 0) _theme.SelectedIndex = 0;
        _theme.SelectedIndexChanged += (_, _) =>
        {
            if (_theme.SelectedIndex >= 0) Theme.Set(ThemeItems[_theme.SelectedIndex].Mode); // Live-Vorschau
        };

        _notify.Checked = settings.ShowNotification;
        _autostart.Checked = Registry.CurrentUser.OpenSubKey(RunKey)?.GetValue("TextGrab") != null;

        var options = new CardPanel { Dock = DockStyle.Bottom, Height = 132, Padding = new Padding(18) };
        var langLabel = new Label { Text = "OCR-Sprache", AutoSize = true, Tag = "muted", Location = new Point(20, 20) };
        _lang.Location = new Point(130, 16);
        var themeLabel = new Label { Text = "Design", AutoSize = true, Tag = "muted", Location = new Point(360, 20) };
        _theme.Location = new Point(430, 16);
        _notify.Location = new Point(20, 62);
        _autostart.Location = new Point(20, 90);
        options.Controls.AddRange(new Control[] { langLabel, _lang, themeLabel, _theme, _notify, _autostart });

        // Fußzeile
        var save = new RoundedButton { Text = "Speichern", Primary = true, DialogResult = DialogResult.OK };
        var cancel = new RoundedButton { Text = "Abbrechen", DialogResult = DialogResult.Cancel };
        save.Click += (_, _) => { Save(); DialogResult = DialogResult.OK; Close(); };
        cancel.Click += (_, _) => { DialogResult = DialogResult.Cancel; Close(); };
        var bar = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom, Height = 62, FlowDirection = FlowDirection.RightToLeft,
            Padding = new Padding(0, 16, 0, 0), WrapContents = false
        };
        save.Margin = new Padding(10, 0, 0, 0);
        cancel.Margin = new Padding(10, 0, 0, 0);
        bar.Controls.Add(save);
        bar.Controls.Add(cancel);

        Controls.Add(gridCard);
        Controls.Add(new Panel { Dock = DockStyle.Bottom, Height = 14 });
        Controls.Add(options);
        Controls.Add(bar);
        Controls.Add(title);
        AcceptButton = save; CancelButton = cancel;

        FormClosed += (_, _) =>
        {
            if (DialogResult != DialogResult.OK) Theme.Set(_originalMode); // Vorschau verwerfen
        };
        Reload();
    }

    private void BuildGrid()
    {
        _grid.Dock = DockStyle.Fill;
        _grid.AllowUserToAddRows = false;
        _grid.AllowUserToDeleteRows = false;
        _grid.AllowUserToResizeRows = false;
        _grid.RowHeadersVisible = false;
        _grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        _grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;

        _grid.Columns.Add(new DataGridViewCheckBoxColumn { HeaderText = "Aktiv", FillWeight = 10 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Name", FillWeight = 25 });
        var actionCol = new DataGridViewComboBoxColumn { HeaderText = "Aktion", FillWeight = 40, FlatStyle = FlatStyle.Flat,
            DisplayMember = "Value", ValueMember = "Key", DataSource = GrabActionInfo.Names.ToList() };
        _grid.Columns.Add(actionCol);
        _grid.Columns.Add(new DataGridViewButtonColumn { HeaderText = "Shortcut (klicken zum Ändern)", FillWeight = 25, FlatStyle = FlatStyle.Flat });

        _grid.CellContentClick += (_, e) =>
        {
            if (e.RowIndex < 0 || e.RowIndex >= _work.Count || e.ColumnIndex != 3) return;
            using var dlg = new HotkeyCaptureDialog();
            if (dlg.ShowDialog(this) == DialogResult.OK)
            {
                var b = _work[e.RowIndex];
                b.Ctrl = dlg.Ctrl; b.Alt = dlg.Alt; b.Shift = dlg.Shift; b.Key = dlg.Key;
                _grid.Rows[e.RowIndex].Cells[3].Value = b.ToString();
            }
        };
        _grid.CurrentCellDirtyStateChanged += (_, _) =>
        {
            if (_grid.IsCurrentCellDirty) _grid.CommitEdit(DataGridViewDataErrorContexts.Commit);
        };
        _grid.CellValueChanged += (_, e) =>
        {
            if (e.RowIndex < 0 || e.RowIndex >= _work.Count) return;
            var b = _work[e.RowIndex]; var row = _grid.Rows[e.RowIndex];
            switch (e.ColumnIndex)
            {
                case 0: b.Enabled = row.Cells[0].Value is true; break;
                case 1: b.Name = row.Cells[1].Value?.ToString() ?? ""; break;
                case 2: if (row.Cells[2].Value is GrabAction a) b.Action = a; break;
            }
        };
        _grid.DataError += (_, e) => e.ThrowException = false;
    }

    private void Reload()
    {
        _grid.Rows.Clear();
        foreach (var b in _work)
            _grid.Rows.Add(b.Enabled, b.Name, b.Action, b.ToString());
        foreach (DataGridViewRow r in _grid.Rows) r.Height = 34;
    }

    private void Save()
    {
        _grid.EndEdit();
        _settings.Hotkeys = _work;
        _settings.OcrLanguage = _lang.SelectedIndex <= 0 ? "" : _lang.SelectedItem?.ToString() ?? "";
        _settings.ShowNotification = _notify.Checked;
        if (_theme.SelectedIndex >= 0) _settings.Appearance = ThemeItems[_theme.SelectedIndex].Mode;
        _settings.Save();

        using var key = Registry.CurrentUser.OpenSubKey(RunKey, true);
        if (_autostart.Checked) key?.SetValue("TextGrab", $"\"{Environment.ProcessPath}\"");
        else key?.DeleteValue("TextGrab", false);
    }
}
