using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

internal static class Appearance
{
    public static readonly Color Canvas = Color.FromArgb(246, 241, 229);
    public static readonly Color Surface = Color.FromArgb(255, 250, 240);
    public static readonly Color Ink = Color.FromArgb(33, 43, 67);
    public static readonly Color Muted = Color.FromArgb(86, 95, 113);
    public static readonly Color Line = Color.FromArgb(222, 214, 197);
    public static readonly Color Accent = Color.FromArgb(41, 71, 201);
    public static readonly Color Highlight = Color.FromArgb(231, 235, 252);
    public static readonly Color Online = Color.FromArgb(40, 112, 83);
    public static readonly Color Offline = Color.FromArgb(129, 80, 33);
    public static readonly Color OnAccent = Color.FromArgb(255, 253, 248);

    public static void StyleButton(ButtonBase button, bool primary = false)
    {
        button.UseVisualStyleBackColor = false;
        button.FlatStyle = FlatStyle.Flat;
        button.FlatAppearance.BorderColor = primary ? Accent : Line;
        button.FlatAppearance.MouseOverBackColor = primary ? Color.FromArgb(52, 82, 214) : Highlight;
        button.FlatAppearance.MouseDownBackColor = primary ? Color.FromArgb(30, 53, 157) : Highlight;
        button.BackColor = primary ? Accent : Surface;
        button.ForeColor = primary ? OnAccent : Ink;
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
        StyleButton(tab, true);
        tab.FlatAppearance.BorderSize = 0;
        tab.FlatAppearance.CheckedBackColor = Accent;
        tab.ForeColor = Color.FromArgb(230, 235, 255);
        tab.CheckedChanged += delegate { tab.Invalidate(); };
        tab.Paint += delegate(object sender, PaintEventArgs e)
        {
            if (!tab.Checked) return;
            using (var pen = new Pen(Color.FromArgb(255, 219, 129), 2))
                e.Graphics.DrawLine(pen, 10, tab.Height - 2, tab.Width - 10, tab.Height - 2);
        };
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
