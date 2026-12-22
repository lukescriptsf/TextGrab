using Microsoft.Win32;

namespace TextGrab;

public sealed class SettingsForm : Form
{
    private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private readonly AppSettings _settings;
    private readonly List<HotkeyBinding> _work;
    private readonly DataGridView _grid = new();
    private readonly ComboBox _lang = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 140 };
    private readonly CheckBox _notify = new() { Text = "Benachrichtigung nach dem Kopieren anzeigen", AutoSize = true };
    private readonly CheckBox _autostart = new() { Text = "Mit Windows starten", AutoSize = true };

    public SettingsForm(AppSettings settings)
    {
        _settings = settings;
        _work = settings.Hotkeys.Select(h => new HotkeyBinding
        {
            Name = h.Name, Action = h.Action, Ctrl = h.Ctrl, Alt = h.Alt, Shift = h.Shift, Key = h.Key, Enabled = h.Enabled
        }).ToList();

        Text = "TextGrab – Einstellungen";
        Size = new Size(820, 480);
        StartPosition = FormStartPosition.CenterScreen;
        Font = new Font("Segoe UI", 9f);

        BuildGrid();

        var add = new Button { Text = "Shortcut hinzufügen", AutoSize = true };
        var del = new Button { Text = "Entfernen", AutoSize = true };
        add.Click += (_, _) => { _work.Add(new HotkeyBinding()); Reload(); };
        del.Click += (_, _) =>
        {
            if (_grid.CurrentRow is { } r && r.Index >= 0 && r.Index < _work.Count) { _work.RemoveAt(r.Index); Reload(); }
        };
        var buttons = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 40, Padding = new Padding(6) };
        buttons.Controls.AddRange(new Control[] { add, del });

        _lang.Items.Add("(Windows-Standard)");
        foreach (var l in OcrService.AvailableLanguages()) _lang.Items.Add(l);
        _lang.SelectedItem = string.IsNullOrEmpty(settings.OcrLanguage) ? "(Windows-Standard)" : settings.OcrLanguage;
        if (_lang.SelectedIndex < 0) _lang.SelectedIndex = 0;
        _notify.Checked = settings.ShowNotification;
        _autostart.Checked = Registry.CurrentUser.OpenSubKey(RunKey)?.GetValue("TextGrab") != null;

        var langRow = new FlowLayoutPanel { AutoSize = true, FlowDirection = FlowDirection.LeftToRight };
        langRow.Controls.Add(new Label { Text = "OCR-Sprache:", AutoSize = true, Margin = new Padding(0, 6, 4, 0) });
        langRow.Controls.Add(_lang);

        var save = new Button { Text = "Speichern", DialogResult = DialogResult.OK, Width = 100 };
        var cancel = new Button { Text = "Abbrechen", DialogResult = DialogResult.Cancel, Width = 100 };
        save.Click += (_, _) => Save();
        var bottom = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 110, FlowDirection = FlowDirection.TopDown, Padding = new Padding(8) };
        var btnRow = new FlowLayoutPanel { AutoSize = true, FlowDirection = FlowDirection.LeftToRight };
        btnRow.Controls.AddRange(new Control[] { save, cancel });
        bottom.Controls.AddRange(new Control[] { langRow, _notify, _autostart, btnRow });

        Controls.Add(_grid);
        Controls.Add(buttons);
        Controls.Add(bottom);
        AcceptButton = save; CancelButton = cancel;
        Reload();
    }

    private void BuildGrid()
    {
        _grid.Dock = DockStyle.Fill;
        _grid.AllowUserToAddRows = false;
        _grid.AllowUserToDeleteRows = false;
        _grid.RowHeadersVisible = false;
        _grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        _grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        _grid.BackgroundColor = SystemColors.Window;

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
    }

    private void Save()
    {
        _grid.EndEdit();
        _settings.Hotkeys = _work;
        _settings.OcrLanguage = _lang.SelectedIndex <= 0 ? "" : _lang.SelectedItem?.ToString() ?? "";
        _settings.ShowNotification = _notify.Checked;
        _settings.Save();

        using var key = Registry.CurrentUser.OpenSubKey(RunKey, true);
        if (_autostart.Checked) key?.SetValue("TextGrab", $"\"{Environment.ProcessPath}\"");
        else key?.DeleteValue("TextGrab", false);
    }
}
