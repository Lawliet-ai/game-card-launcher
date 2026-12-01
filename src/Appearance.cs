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

    public static ContextMenuStrip CreateMenu()
    {
        return new ContextMenuStrip
        {
            BackColor = Surface,
            ForeColor = Ink,
            Renderer = new ToolStripProfessionalRenderer(new ConsoleMenuColors()) { RoundedEdges = false }
        };
    }

    public static void DrawSeam(Control panel, bool bottom = false)
    {
        panel.Paint += delegate(object sender, PaintEventArgs e)
        {
            int y = bottom ? panel.Height - 2 : 0;
            using (var shadow = new Pen(Line)) e.Graphics.DrawLine(shadow, 0, y, panel.Width, y);
            using (var light = new Pen(Color.White)) e.Graphics.DrawLine(light, 0, y + 1, panel.Width, y + 1);
        };
    }

    private sealed class ConsoleMenuColors : ProfessionalColorTable
    {
        public override Color ToolStripDropDownBackground { get { return Surface; } }
        public override Color ImageMarginGradientBegin { get { return Canvas; } }
        public override Color ImageMarginGradientMiddle { get { return Canvas; } }
        public override Color ImageMarginGradientEnd { get { return Canvas; } }
        public override Color MenuBorder { get { return Line; } }
        public override Color MenuItemBorder { get { return Accent; } }
        public override Color MenuItemSelected { get { return Highlight; } }
        public override Color SeparatorDark { get { return Line; } }
        public override Color SeparatorLight { get { return Surface; } }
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
