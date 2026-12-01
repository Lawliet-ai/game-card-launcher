using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using Theme = Appearance;

internal static class Keycap
{
    public static void Paint(Graphics canvas, ButtonBase button, bool primary, bool pressed, bool hovered,
        bool focus)
    {
        canvas.Clear(button.Parent == null ? Appearance.Canvas : button.Parent.BackColor);
        if (button.Width < 16 || button.Height < 14) return;
        canvas.SmoothingMode = SmoothingMode.AntiAlias;
        int depth = System.Math.Max(3, button.Height / 9);
        int offset = pressed ? depth - 1 : 0;
        int radius = System.Math.Max(4, button.Height / 5);
        var baseBounds = new Rectangle(1, 2, button.Width - 3, button.Height - 4);
        var faceBounds = new Rectangle(1, 1 + offset, button.Width - 3, button.Height - depth - 3);
        var side = primary ? Color.FromArgb(24, 43, 139) : Color.FromArgb(206, 190, 160);
        var rim = primary ? Color.FromArgb(31, 54, 161) : Color.FromArgb(194, 177, 147);
        var top = primary ? Color.FromArgb(56, 87, 222) : Appearance.Surface;
        var bottom = primary ? Appearance.Accent : Color.FromArgb(237, 226, 203);
        if (hovered)
            top = primary ? Color.FromArgb(77, 106, 233) : Color.White;
        if (pressed)
            top = primary ? Color.FromArgb(35, 62, 181) : Color.FromArgb(241, 232, 214);
        if (!button.Enabled)
        {
            side = Appearance.Line;
            rim = Appearance.Line;
            top = Color.FromArgb(245, 239, 228);
            bottom = Color.FromArgb(238, 231, 218);
        }

        using (var outline = Appearance.Rounded(baseBounds, radius))
        using (var backing = new SolidBrush(side))
            canvas.FillPath(backing, outline);
        using (var outline = Appearance.Rounded(faceBounds, radius))
        using (var fill = new LinearGradientBrush(faceBounds, top, bottom, LinearGradientMode.Vertical))
        using (var border = new Pen(rim))
        {
            canvas.FillPath(fill, outline);
            canvas.DrawPath(border, outline);
        }
        if (!pressed)
        {
            using (var light = new Pen(primary ? Color.FromArgb(135, 157, 247) : Color.White))
                canvas.DrawLine(light, faceBounds.Left + radius, faceBounds.Top + 2,
                    faceBounds.Right - radius, faceBounds.Top + 2);
        }

        Color ink = !button.Enabled ? Appearance.Muted : primary ? Appearance.OnAccent : Appearance.Ink;
        TextRenderer.DrawText(canvas, button.Text, button.Font, faceBounds, ink,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine |
            TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        if (focus)
        {
            var focusBounds = Rectangle.Inflate(faceBounds, -4, -4);
            ControlPaint.DrawFocusRectangle(canvas, focusBounds, primary ? Appearance.OnAccent : Appearance.Ink, bottom);
        }
    }
}

internal sealed class ConsoleButton : Button
{
    private bool hovered;
    private bool pressed;
    private bool primary;

    public ConsoleButton()
    {
        FlatStyle = FlatStyle.Flat;
        SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint, true);
        MouseEnter += delegate { hovered = true; Invalidate(); };
        MouseLeave += delegate { hovered = false; Invalidate(); };
        MouseDown += delegate(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left) { pressed = true; Invalidate(); }
        };
        MouseUp += delegate { Release(); };
        MouseCaptureChanged += delegate { if (!Capture) Release(); };
        KeyDown += delegate(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Space || e.KeyCode == Keys.Enter) { pressed = true; Invalidate(); }
        };
        KeyUp += delegate { Release(); };
        LostFocus += delegate { Release(); };
    }

    public bool Primary
    {
        get { return primary; }
        set { primary = value; Invalidate(); }
    }

    private void Release()
    {
        pressed = false;
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        bool down = pressed && (!Capture || hovered);
        Keycap.Paint(e.Graphics, this, Primary, down, hovered, Focused && ShowFocusCues);
    }
}

internal sealed class ConsoleTab : RadioButton
{
    private bool hovered;

    public ConsoleTab()
    {
        Appearance = System.Windows.Forms.Appearance.Button;
        FlatStyle = FlatStyle.Flat;
        SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint, true);
        MouseEnter += delegate { hovered = true; Invalidate(); };
        MouseLeave += delegate { hovered = false; Invalidate(); };
        CheckedChanged += delegate { Invalidate(); };
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        Keycap.Paint(e.Graphics, this, !Checked, Checked, hovered, Focused && ShowFocusCues);
    }
}

internal sealed class ConsoleToggle : CheckBox
{
    public ConsoleToggle()
    {
        SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint, true);
        CheckedChanged += delegate { Invalidate(); };
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var canvas = e.Graphics;
        canvas.Clear(Parent == null ? Theme.Canvas : Parent.BackColor);
        canvas.SmoothingMode = SmoothingMode.AntiAlias;
        int height = System.Math.Max(14, Font.Height + 1);
        int width = height * 2;
        var track = new Rectangle(1, (Height - height) / 2, width, height);
        using (var path = Theme.Rounded(track, height / 2))
        using (var fill = new SolidBrush(Checked ? Theme.Accent : Theme.Line))
        using (var border = new Pen(Checked ? Color.FromArgb(24, 43, 139) : Color.FromArgb(194, 177, 147)))
        {
            canvas.FillPath(fill, path);
            canvas.DrawPath(border, path);
        }
        int size = height - 6;
        var knob = new Rectangle(Checked ? track.Right - size - 4 : track.Left + 3, track.Top + 2, size, size);
        using (var shadow = new SolidBrush(Checked ? Color.FromArgb(24, 43, 139) : Color.FromArgb(194, 177, 147)))
            canvas.FillEllipse(shadow, knob.X, knob.Y + 2, size, size);
        using (var fill = new SolidBrush(Theme.Surface))
            canvas.FillEllipse(fill, knob);
        var text = new Rectangle(track.Right + 8, 0, System.Math.Max(0, Width - track.Right - 8), Height);
        TextRenderer.DrawText(canvas, Text, Font, text, Theme.Ink,
            TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        if (Focused && ShowFocusCues) ControlPaint.DrawFocusRectangle(canvas, text);
    }
}
