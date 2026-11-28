using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;

internal static class Appearance
{
    public static readonly Color Canvas = Color.FromArgb(17, 19, 22);
    public static readonly Color Surface = Color.FromArgb(26, 29, 34);
    public static readonly Color Ink = Color.FromArgb(242, 244, 247);
    public static readonly Color Muted = Color.FromArgb(173, 181, 192);
    public static readonly Color Line = Color.FromArgb(54, 60, 69);
    public static readonly Color Accent = Color.FromArgb(199, 247, 97);
    public static readonly Color Highlight = Color.FromArgb(41, 52, 33);
    public static readonly Color Online = Accent;
    public static readonly Color Offline = Color.FromArgb(255, 194, 131);

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr window, int attribute, ref int value, int size);

    [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)]
    private static extern int SetWindowTheme(IntPtr window, string application, string idList);

    public static void DarkScrollbars(Control control)
    {
        control.HandleCreated += delegate { SetWindowTheme(control.Handle, "DarkMode_Explorer", null); };
    }

    public static void DarkCaption(Form form)
    {
        // DWMWA_USE_IMMERSIVE_DARK_MODE. Windows versions that lack it retain their native caption.
        int enabled = 1;
        DwmSetWindowAttribute(form.Handle, 20, ref enabled, sizeof(int));
    }

    public static void StyleButton(ButtonBase button, bool primary = false)
    {
        button.UseVisualStyleBackColor = false;
        button.FlatStyle = FlatStyle.Flat;
        button.FlatAppearance.BorderColor = primary ? Accent : Line;
        button.FlatAppearance.MouseOverBackColor = primary ? Color.FromArgb(218, 255, 134) : Color.FromArgb(39, 43, 50);
        button.FlatAppearance.MouseDownBackColor = primary ? Color.FromArgb(177, 220, 82) : Highlight;
        button.BackColor = primary ? Accent : Surface;
        button.ForeColor = primary ? Canvas : Ink;
        if (primary)
            button.EnabledChanged += delegate
            {
                button.BackColor = button.Enabled ? Accent : Line;
                button.FlatAppearance.BorderColor = button.BackColor;
            };
    }

    public static void StyleTab(RadioButton tab, string text, Rectangle bounds)
    {
        tab.Text = text;
        tab.Bounds = bounds;
        tab.Appearance = System.Windows.Forms.Appearance.Button;
        tab.TextAlign = ContentAlignment.MiddleCenter;
        StyleButton(tab);
        tab.FlatAppearance.BorderSize = 0;
        tab.FlatAppearance.CheckedBackColor = Highlight;
        tab.BackColor = Canvas;
        tab.ForeColor = Muted;
        tab.CheckedChanged += delegate { tab.ForeColor = tab.Checked ? Accent : Muted; };
    }

    public static GraphicsPath Rounded(Rectangle bounds, int radius)
    {
        int diameter = radius * 2;
        var path = new GraphicsPath();
        path.AddArc(bounds.Left, bounds.Top, diameter, diameter, 180, 90);
        path.AddArc(bounds.Right - diameter, bounds.Top, diameter, diameter, 270, 90);
        path.AddArc(bounds.Right - diameter, bounds.Bottom - diameter, diameter, diameter, 0, 90);
        path.AddArc(bounds.Left, bounds.Bottom - diameter, diameter, diameter, 90, 90);
        path.CloseFigure();
        return path;
    }

    public static void DrawCartridge(Graphics canvas, Rectangle bounds, Color color)
    {
        int cut = Math.Max(3, bounds.Width / 6);
        var shape = new[] { new Point(bounds.Left + cut, bounds.Top), new Point(bounds.Right - cut, bounds.Top),
            new Point(bounds.Right, bounds.Top + cut), new Point(bounds.Right, bounds.Bottom - 3),
            new Point(bounds.Right - 3, bounds.Bottom), new Point(bounds.Left + 3, bounds.Bottom),
            new Point(bounds.Left, bounds.Bottom - 3), new Point(bounds.Left, bounds.Top + cut) };
        using (var brush = new SolidBrush(Highlight)) canvas.FillPolygon(brush, shape);
        using (var pen = new Pen(color, Math.Max(1, bounds.Width / 26f)))
        {
            canvas.DrawPolygon(pen, shape);
            int slot = bounds.Width / 5;
            canvas.DrawLine(pen, bounds.Left + slot, bounds.Top + bounds.Height / 3,
                bounds.Right - slot, bounds.Top + bounds.Height / 3);
            canvas.DrawLine(pen, bounds.Left + slot, bounds.Top + bounds.Height * 3 / 4,
                bounds.Right - slot, bounds.Top + bounds.Height * 3 / 4);
        }
    }
}
