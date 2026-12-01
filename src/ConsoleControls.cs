using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using Theme = Appearance;

internal static class Keycap
{
    public static void Paint(Graphics canvas, ButtonBase button, bool primary, bool pressed, bool hovered,
        bool focus, bool onBlue = false)
    {
        canvas.Clear(button.Parent == null ? Appearance.Canvas : button.Parent.BackColor);
        if (button.Width < 16 || button.Height < 14) return;
        canvas.SmoothingMode = SmoothingMode.AntiAlias;
        int offset = pressed ? 1 : 0;
        int radius = System.Math.Max(6, button.Height / 4);
        var faceBounds = new Rectangle(1, 1 + offset, button.Width - 3, button.Height - 5);
        var shadowBounds = faceBounds;
        shadowBounds.Offset(0, pressed ? 1 : 2);
        var face = primary ? Appearance.Accent : Color.FromArgb(252, 248, 239);
        var rim = primary ? Appearance.Accent : Color.FromArgb(222, 214, 200);
        if (onBlue) rim = Color.FromArgb(94, 118, 218);
        if (hovered)
            face = primary ? Color.FromArgb(53, 81, 206) : Color.FromArgb(255, 252, 246);
        if (pressed)
            face = primary ? Color.FromArgb(32, 56, 171) : Color.FromArgb(239, 232, 220);
        if (!button.Enabled)
        {
            rim = Color.FromArgb(228, 221, 210);
            face = Color.FromArgb(241, 235, 225);
        }

        if (button.Enabled)
            using (var outline = Appearance.Rounded(shadowBounds, radius))
            using (var shadow = new SolidBrush(Color.FromArgb(pressed ? 18 : 38, 35, 29, 42)))
                canvas.FillPath(shadow, outline);
        using (var outline = Appearance.Rounded(faceBounds, radius))
        using (var fill = new SolidBrush(face))
        using (var border = new Pen(rim))
        {
            canvas.FillPath(fill, outline);
            canvas.DrawPath(border, outline);
        }
        Color ink = !button.Enabled ? Appearance.Muted : primary ? Appearance.OnAccent : Appearance.Ink;
        TextRenderer.DrawText(canvas, button.Text, button.Font, faceBounds, ink,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine |
            TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        if (focus)
        {
            var focusBounds = Rectangle.Inflate(faceBounds, -4, -4);
            ControlPaint.DrawFocusRectangle(canvas, focusBounds, primary ? Appearance.OnAccent : Appearance.Ink, face);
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
        Keycap.Paint(e.Graphics, this, !Checked, false, hovered, Focused && ShowFocusCues, onBlue: !Checked);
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
        using (var border = new Pen(Checked ? Theme.Accent : Theme.Line))
        {
            canvas.FillPath(fill, path);
            canvas.DrawPath(border, path);
        }
        int size = height - 6;
        var knob = new Rectangle(Checked ? track.Right - size - 4 : track.Left + 3, track.Top + 2, size, size);
        using (var fill = new SolidBrush(Theme.Surface))
            canvas.FillEllipse(fill, knob);
        var text = new Rectangle(track.Right + 8, 0, System.Math.Max(0, Width - track.Right - 8), Height);
        TextRenderer.DrawText(canvas, Text, Font, text, Theme.Ink,
            TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        if (Focused && ShowFocusCues) ControlPaint.DrawFocusRectangle(canvas, text);
    }
}
