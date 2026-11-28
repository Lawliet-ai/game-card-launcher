using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

internal static class Appearance
{
    public static readonly Color Canvas = Color.FromArgb(245, 246, 250);
    public static readonly Color Surface = Color.White;
    public static readonly Color Ink = Color.FromArgb(25, 26, 38);
    public static readonly Color Muted = Color.FromArgb(87, 92, 111);
    public static readonly Color Line = Color.FromArgb(222, 225, 235);
    public static readonly Color Accent = Color.FromArgb(75, 62, 197);
    public static readonly Color Highlight = Color.FromArgb(237, 234, 255);
    public static readonly Color Online = Color.FromArgb(21, 111, 78);
    public static readonly Color Offline = Color.FromArgb(134, 81, 28);

    public static void StyleButton(ButtonBase button, bool primary = false)
    {
        button.UseVisualStyleBackColor = false;
        button.FlatStyle = FlatStyle.Flat;
        button.FlatAppearance.BorderColor = primary ? Accent : Line;
        button.FlatAppearance.MouseOverBackColor = primary ? Color.FromArgb(62, 50, 173) : Highlight;
        button.FlatAppearance.MouseDownBackColor = primary ? Color.FromArgb(52, 42, 153) : Highlight;
        button.BackColor = primary ? Accent : Surface;
        button.ForeColor = primary ? Color.White : Ink;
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
}
