using System.Drawing.Drawing2D;

namespace TextGrab;

/// <summary>Hauptlogik: Tray-Icon, Menü, Shortcut-Handling. Es existiert kein sichtbares Hauptfenster.</summary>
public sealed class TrayApp : ApplicationContext
{
    private readonly NotifyIcon _tray;
    private readonly HotkeyManager _hotkeys = new();
    private AppSettings _settings = AppSettings.Load();
    private SettingsForm? _settingsForm;
    private MainForm? _mainForm;
    private bool _busy;

    public TrayApp()
    {
        Theme.Set(_settings.Appearance);
        _tray = new NotifyIcon
        {
            Icon = CreateIcon(),
            Text = "TextGrab",
            Visible = true,
            ContextMenuStrip = BuildMenu()
        };
        _tray.MouseClick += (_, e) => { if (e.Button == MouseButtons.Left) _ = RunAsync(GrabAction.Region); };

        _hotkeys.HotkeyPressed += b => _ = RunAsync(b.Action);
        RegisterHotkeys();
        if (!File.Exists(Path.Combine(AppSettings.Dir, "settings.json"))) _settings.Save();
    }

    private ContextMenuStrip BuildMenu()
    {
        var m = new ContextMenuStrip();
        foreach (var a in new[] { GrabAction.Region, GrabAction.RegionPreview, GrabAction.RegionSingleLine, GrabAction.FullScreen, GrabAction.ActiveWindow })
        {
            var action = a;
            m.Items.Add(GrabActionInfo.Names[a], null, (_, _) =>
            {
                // Kurze Verzögerung, damit sich das Menü vor dem Screenshot schließt.
                var t = new System.Windows.Forms.Timer { Interval = 250 };
                t.Tick += (_, _) => { t.Stop(); t.Dispose(); _ = RunAsync(action); };
                t.Start();
            });
        }
        m.Items.Add(new ToolStripSeparator());
        m.Items.Add("Hauptfenster (Bilder/PDFs) …", null, (_, _) => OpenMain());
        m.Items.Add("Einstellungen …", null, (_, _) => OpenSettings());

        var design = new ToolStripMenuItem("Design");
        foreach (var (mode, label) in new[] { (ThemeMode.System, "System"), (ThemeMode.Light, "Hell"), (ThemeMode.Dark, "Dunkel") })
        {
            var md = mode;
            var item = new ToolStripMenuItem(label) { Tag = md };
            item.Click += (_, _) =>
            {
                _settings.Appearance = md;
                try { _settings.Save(); } catch { }
                Theme.Set(md);
            };
            design.DropDownItems.Add(item);
        }
        design.DropDownOpening += (_, _) =>
        {
            foreach (ToolStripMenuItem it in design.DropDownItems) it.Checked = (ThemeMode)it.Tag! == Theme.Mode;
        };
        m.Items.Add(design);
        m.Items.Add("Beenden", null, (_, _) => ExitThread());
        Theme.StyleMenu(m);
        Theme.Changed += () => Theme.StyleMenu(m);
        return m;
    }

    private void RegisterHotkeys()
    {
        var failed = _hotkeys.Apply(_settings.Hotkeys);
        if (failed.Count > 0)
            Notify("Shortcut(s) belegt", "Konnten nicht registriert werden:\n" + string.Join("\n", failed), ToolTipIcon.Warning);
    }

    private void OpenMain()
    {
        if (_mainForm is not { IsDisposed: false })
            _mainForm = new MainForm(() => _settings.OcrLanguage);
        _mainForm.Show();
        if (_mainForm.WindowState == FormWindowState.Minimized) _mainForm.WindowState = FormWindowState.Normal;
        _mainForm.Activate();
    }

    private void OpenSettings()
    {
        if (_settingsForm is { IsDisposed: false }) { _settingsForm.Activate(); return; }
        _settingsForm = new SettingsForm(_settings);
        _settingsForm.FormClosed += (_, _) =>
        {
            if (_settingsForm.DialogResult == DialogResult.OK) { _settings = AppSettings.Load(); RegisterHotkeys(); Theme.Set(_settings.Appearance); }
            _settingsForm = null;
        };
        _settingsForm.Show();
    }

    private async Task RunAsync(GrabAction action)
    {
        if (action == GrabAction.OpenSettings) { OpenSettings(); return; }
        if (action == GrabAction.OpenWindow) { OpenMain(); return; }
        if (_busy) return;
        _busy = true;
        Bitmap? shot = null, crop = null;
        try
        {
            shot = ScreenCapture.CaptureVirtualScreen();
            Rectangle area;
            switch (action)
            {
                case GrabAction.FullScreen:
                    area = new Rectangle(Point.Empty, shot.Size);
                    break;
                case GrabAction.ActiveWindow:
                    var w = ScreenCapture.ActiveWindowRect();
                    if (w == null) { Notify("TextGrab", "Kein aktives Fenster gefunden.", ToolTipIcon.Warning); return; }
                    area = w.Value;
                    break;
                default:
                    using (var sel = new RegionSelector(shot))
                    {
                        sel.ShowDialog();
                        if (sel.Selection == null) return;
                        area = sel.Selection.Value;
                    }
                    break;
            }

            crop = ScreenCapture.Crop(shot, area);
            string text = await OcrService.RecognizeAsync(crop, _settings.OcrLanguage);

            if (action == GrabAction.RegionPreview)
            {
                var pv = new PreviewForm(new Bitmap(crop), text);
                pv.Show();
                pv.Activate();
                return;
            }

            if (action == GrabAction.RegionSingleLine)
                text = string.Join(" ", text.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries)
                    .Select(s => s.Trim()));

            if (string.IsNullOrWhiteSpace(text))
            {
                Notify("TextGrab", "Kein Text erkannt.", ToolTipIcon.Info);
                return;
            }
            Clipboard.SetText(text);
            if (_settings.ShowNotification)
                Notify("Text kopiert", text.Length > 150 ? text[..150] + "…" : text, ToolTipIcon.Info);
        }
        catch (Exception ex)
        {
            Notify("TextGrab – Fehler", ex.Message, ToolTipIcon.Error);
        }
        finally
        {
            shot?.Dispose();
            crop?.Dispose();
            _busy = false;
        }
    }

    private void Notify(string title, string text, ToolTipIcon icon)
    {
        _tray.BalloonTipTitle = title;
        _tray.BalloonTipText = text;
        _tray.BalloonTipIcon = icon;
        _tray.ShowBalloonTip(3000);
    }

    private static Icon CreateIcon()
    {
        if (Theme.LoadAppIcon(32) is { } embedded) return embedded;
        using var bmp = new Bitmap(32, 32);
        using (var g = Graphics.FromImage(bmp))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
            using var bg = new SolidBrush(Color.FromArgb(66, 99, 235));
            using var path = new GraphicsPath();
            path.AddArc(0, 0, 10, 10, 180, 90); path.AddArc(21, 0, 10, 10, 270, 90);
            path.AddArc(21, 21, 10, 10, 0, 90); path.AddArc(0, 21, 10, 10, 90, 90);
            path.CloseFigure();
            g.FillPath(bg, path);
            using var f = new Font("Segoe UI", 17f, FontStyle.Bold, GraphicsUnit.Pixel);
            var sz = g.MeasureString("T", f);
            g.DrawString("T", f, Brushes.White, (32 - sz.Width) / 2, (32 - sz.Height) / 2);
        }
        return Icon.FromHandle(bmp.GetHicon());
    }

    protected override void ExitThreadCore()
    {
        _tray.Visible = false;
        _tray.Dispose();
        _hotkeys.Dispose();
        base.ExitThreadCore();
    }
}
