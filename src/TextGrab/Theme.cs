using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace TextGrab;

public enum ThemeMode { System, Light, Dark }

/// <summary>Zentrale Farbpalette (hell/dunkel) und Anwendung auf Formulare.</summary>
public static class Theme
{
    public static ThemeMode Mode { get; private set; } = ThemeMode.System;
    public static event Action? Changed;

    public static void Set(ThemeMode mode)
    {
        Mode = mode;
        Changed?.Invoke();
    }

    public static bool IsDark => Mode switch
    {
        ThemeMode.Dark => true,
        ThemeMode.Light => false,
        _ => SystemUsesDark()
    };

    private static bool SystemUsesDark()
    {
        try
        {
            using var k = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
            return k?.GetValue("AppsUseLightTheme") is int v && v == 0;
        }
        catch { return false; }
    }

    public static Color Bg => IsDark ? Color.FromArgb(30, 33, 64) : Color.FromArgb(233, 237, 243);
    public static Color Card => IsDark ? Color.FromArgb(38, 42, 79) : Color.White;
    public static Color InputBg => IsDark ? Color.FromArgb(27, 30, 58) : Color.FromArgb(243, 246, 250);
    public static Color Border => IsDark ? Color.FromArgb(58, 64, 112) : Color.FromArgb(218, 224, 234);
    public static Color Text => IsDark ? Color.FromArgb(236, 239, 250) : Color.FromArgb(36, 41, 58);
    public static Color Muted => IsDark ? Color.FromArgb(150, 158, 192) : Color.FromArgb(112, 120, 138);
    public static Color Accent => Color.FromArgb(66, 99, 235);
    public static Color Accent2 => IsDark ? Color.FromArgb(32, 201, 170) : Color.FromArgb(92, 124, 250);

    // ---------- Anwenden ----------

    public static void Apply(Control root) => ApplyTo(root, null);

    private static void ApplyTo(Control c, Color? parentBack)
    {
        Color back = parentBack ?? Bg;
        switch (c)
        {
            case Form f:
                f.BackColor = Bg;
                f.ForeColor = Text;
                back = Bg;
                SetDarkTitleBar(f);
                break;
            case CardPanel cp:
                cp.BackColor = cp.Input ? InputBg : Card;
                cp.ForeColor = Text;
                back = cp.BackColor;
                cp.Invalidate();
                break;
            case RoundedButton rb:
                rb.Invalidate();
                break;
            case DataGridView g:
                StyleGrid(g, back);
                break;
            case TextBox tb:
                tb.BorderStyle = BorderStyle.None;
                tb.BackColor = back;
                tb.ForeColor = Text;
                break;
            case ComboBox cb:
                cb.FlatStyle = FlatStyle.Flat;
                cb.BackColor = InputBg;
                cb.ForeColor = Text;
                break;
            case CheckBox ck:
                ck.BackColor = back;
                ck.ForeColor = Text;
                break;
            case Label lb:
                lb.BackColor = back;
                lb.ForeColor = lb.Tag switch { "muted" => Muted, "accent" => Accent, _ => Text };
                break;
            default:
                c.BackColor = back;
                c.ForeColor = Text;
                break;
        }
        foreach (Control ch in c.Controls) ApplyTo(ch, back);
    }

    private static void StyleGrid(DataGridView g, Color back)
    {
        g.EnableHeadersVisualStyles = false;
        g.BorderStyle = BorderStyle.None;
        g.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
        g.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
        g.BackgroundColor = back;
        g.GridColor = Border;
        g.ColumnHeadersDefaultCellStyle.BackColor = back;
        g.ColumnHeadersDefaultCellStyle.ForeColor = Muted;
        g.ColumnHeadersDefaultCellStyle.SelectionBackColor = back;
        g.ColumnHeadersDefaultCellStyle.SelectionForeColor = Muted;
        g.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI Semibold", 9f);
        g.ColumnHeadersHeight = 36;
        g.DefaultCellStyle.BackColor = back;
        g.DefaultCellStyle.ForeColor = Text;
        g.DefaultCellStyle.SelectionBackColor = Accent;
        g.DefaultCellStyle.SelectionForeColor = Color.White;
        g.RowTemplate.Height = 34;
        foreach (DataGridViewRow r in g.Rows) r.Height = 34;
        foreach (DataGridViewColumn col in g.Columns)
        {
            if (col is DataGridViewButtonColumn bc) { bc.FlatStyle = FlatStyle.Flat; bc.DefaultCellStyle.BackColor = InputBg; bc.DefaultCellStyle.ForeColor = Text; }
            if (col is DataGridViewComboBoxColumn cc) { cc.FlatStyle = FlatStyle.Flat; cc.DefaultCellStyle.BackColor = InputBg; cc.DefaultCellStyle.ForeColor = Text; }
        }
    }

    // ---------- Titelleiste (Windows 10/11) ----------

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);

    public static void SetDarkTitleBar(Form f)
    {
        if (!f.IsHandleCreated) return;
        int v = IsDark ? 1 : 0;
        // 20 = DWMWA_USE_IMMERSIVE_DARK_MODE (Win10 2004+/11), 19 = ältere Insider-Builds
        if (DwmSetWindowAttribute(f.Handle, 20, ref v, sizeof(int)) != 0)
            DwmSetWindowAttribute(f.Handle, 19, ref v, sizeof(int));
    }

    // ---------- Kontextmenü ----------

    public static void StyleMenu(ToolStrip menu)
    {
        menu.Renderer = new ToolStripProfessionalRenderer(new MenuColors()) { RoundedEdges = false };
        menu.BackColor = Card;
        menu.ForeColor = Text;
        menu.Font = new Font("Segoe UI", 9.5f);
        foreach (ToolStripItem item in menu.Items)
        {
            item.ForeColor = Text;
            item.BackColor = Card;
            if (item is ToolStripMenuItem { HasDropDownItems: true } mi)
            {
                mi.DropDown.Renderer = menu.Renderer;
                mi.DropDown.BackColor = Card;
                StyleMenu(mi.DropDown);
            }
        }
    }

    private sealed class MenuColors : ProfessionalColorTable
    {
        public MenuColors() { UseSystemColors = false; }
        public override Color ToolStripDropDownBackground => Card;
        public override Color MenuBorder => Border;
        public override Color MenuItemBorder => Accent;
        public override Color MenuItemSelected => IsDark ? Color.FromArgb(54, 60, 110) : Color.FromArgb(232, 237, 252);
        public override Color MenuItemSelectedGradientBegin => MenuItemSelected;
        public override Color MenuItemSelectedGradientEnd => MenuItemSelected;
        public override Color MenuItemPressedGradientBegin => MenuItemSelected;
        public override Color MenuItemPressedGradientEnd => MenuItemSelected;
        public override Color ImageMarginGradientBegin => Card;
        public override Color ImageMarginGradientMiddle => Card;
        public override Color ImageMarginGradientEnd => Card;
        public override Color SeparatorDark => Border;
        public override Color SeparatorLight => Card;
        public override Color CheckBackground => Accent;
        public override Color CheckSelectedBackground => Accent;
        public override Color CheckPressedBackground => Accent;
    }

    // ---------- Zeichenhelfer ----------

    public static GraphicsPath RoundRect(RectangleF r, float radius)
    {
        float d = Math.Min(radius * 2, Math.Min(r.Width, r.Height));
        var p = new GraphicsPath();
        if (d <= 0) { p.AddRectangle(r); return p; }
        p.AddArc(r.X, r.Y, d, d, 180, 90);
        p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        p.CloseFigure();
        return p;
    }

    public static Icon? LoadAppIcon(int size = 32)
    {
        try
        {
            using var s = typeof(Theme).Assembly.GetManifestResourceStream("TextGrab.app.ico");
            if (s != null) return new Icon(s, size, size);
        }
        catch { }
        return null;
    }
}

/// <summary>Abgerundeter Button mit Hover-/Klick-Zustand. Primary = Akzentfarbe mit Verlauf.</summary>
public sealed class RoundedButton : Button
{
    public bool Primary { get; set; }
    private bool _hover, _down;

    public RoundedButton()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                 ControlStyles.ResizeRedraw, true);
        FlatStyle = FlatStyle.Flat;
        FlatAppearance.BorderSize = 0;
        Cursor = Cursors.Hand;
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;
        MinimumSize = new Size(0, 38);
        Padding = new Padding(14, 0, 14, 0);
        Margin = new Padding(0, 0, 10, 0);
        Font = new Font("Segoe UI Semibold", 9.5f);
        UseVisualStyleBackColor = false;
    }

    public override Size GetPreferredSize(Size proposedSize)
    {
        var s = TextRenderer.MeasureText(Text, Font);
        return new Size(s.Width + Padding.Horizontal + 8, Math.Max(MinimumSize.Height, s.Height + 14));
    }

    protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { _hover = _down = false; Invalidate(); base.OnMouseLeave(e); }
    protected override void OnMouseDown(MouseEventArgs e) { _down = true; Invalidate(); base.OnMouseDown(e); }
    protected override void OnMouseUp(MouseEventArgs e) { _down = false; Invalidate(); base.OnMouseUp(e); }
    protected override void OnEnabledChanged(EventArgs e) { Invalidate(); base.OnEnabledChanged(e); }

    protected override void OnPaint(PaintEventArgs e)
    {
        if (Width <= 2 || Height <= 2) return;
        var g = e.Graphics;
        g.Clear(Parent?.BackColor ?? Theme.Bg);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        var rect = new RectangleF(0.5f, 0.5f, Width - 2, Height - 2);
        if (_down) rect.Inflate(-1, -1);
        using var path = Theme.RoundRect(rect, 12);

        Color fore;
        if (Primary)
        {
            Color a = Theme.Accent, b = Theme.Accent2;
            if (_hover) { a = Lighten(a, 0.12f); b = Lighten(b, 0.12f); }
            if (!Enabled) { a = Blend(a, Theme.Card, 0.55f); b = Blend(b, Theme.Card, 0.55f); }
            using var br = new LinearGradientBrush(rect, a, b, LinearGradientMode.Horizontal);
            g.FillPath(br, path);
            fore = Color.White;
        }
        else
        {
            Color fill = _hover ? Blend(Theme.Card, Theme.Accent, 0.10f) : Theme.Card;
            using var br = new SolidBrush(fill);
            using var pen = new Pen(_hover ? Theme.Accent : Theme.Border, 1.2f);
            g.FillPath(br, path);
            g.DrawPath(pen, path);
            fore = Enabled ? Theme.Text : Theme.Muted;
        }
        TextRenderer.DrawText(g, Text, Font, ClientRectangle, fore,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine |
            TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
    }

    private static Color Lighten(Color c, float f) => Blend(c, Color.White, f);

    private static Color Blend(Color a, Color b, float t) => Color.FromArgb(
        (int)(a.R + (b.R - a.R) * t), (int)(a.G + (b.G - a.G) * t), (int)(a.B + (b.B - a.B) * t));
}

/// <summary>Abgerundete Karte (Fläche mit Rahmen). Input = dunklere Eingabefläche.</summary>
public sealed class CardPanel : Panel
{
    public bool Input { get; set; }
    public int Radius { get; set; } = 16;

    public CardPanel()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                 ControlStyles.ResizeRedraw, true);
        Padding = new Padding(14);
    }

    protected override void OnPaintBackground(PaintEventArgs e)
    {
        e.Graphics.Clear(Parent?.BackColor ?? Theme.Bg);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        if (Width <= 2 || Height <= 2) return;
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        var r = new RectangleF(0.5f, 0.5f, Width - 2, Height - 2);
        using var path = Theme.RoundRect(r, Radius);
        using var fill = new SolidBrush(BackColor);
        using var pen = new Pen(Theme.Border, 1f);
        g.FillPath(fill, path);
        g.DrawPath(pen, path);
    }
}

/// <summary>Basisklasse für alle Fenster: wendet das aktuelle Design an und reagiert auf Wechsel.</summary>
public class ThemedForm : Form
{
    public ThemedForm()
    {
        Font = new Font("Segoe UI", 9.5f);
        Icon = Theme.LoadAppIcon(32);
        Theme.Changed += OnThemeChanged;
    }

    private void OnThemeChanged()
    {
        if (!IsDisposed && IsHandleCreated) Theme.Apply(this);
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        Theme.Apply(this);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) Theme.Changed -= OnThemeChanged;
        base.Dispose(disposing);
    }
}
