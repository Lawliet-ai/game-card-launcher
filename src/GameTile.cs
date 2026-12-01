using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Windows.Forms;

internal sealed class GameTile : Button
{
    private readonly string artworkPath;
    private readonly bool compact;
    private readonly float tilt;
    private Bitmap cover;
    private bool selected;
    private bool hovered;
    public GameBinding Game { get; private set; }

    public GameTile(GameBinding game, string artworkPath, bool compact = false, float tilt = 0)
    {
        Game = game;
        this.artworkPath = artworkPath;
        this.compact = compact;
        this.tilt = tilt;
        Text = game.Name;
        AccessibleDescription = game.Source;
        Size = compact ? new Size(140, 237) : new Size(190, 292);
        Margin = compact ? new Padding(0, 0, 13, 11) : new Padding(14, 4, 14, 12);
        FlatStyle = FlatStyle.Flat;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
            ControlStyles.StandardDoubleClick, true);
        MouseEnter += delegate { hovered = true; Invalidate(); };
        MouseLeave += delegate { hovered = false; Invalidate(); };
        GotFocus += delegate { Invalidate(); };
        LostFocus += delegate { Invalidate(); };
    }

    public void SetSelected(bool value)
    {
        if (selected == value) return;
        selected = value;
        AccessibleDescription = value ? Game.Source + "，已选" : Game.Source;
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var canvas = e.Graphics;
        canvas.Clear(Appearance.Canvas);
        canvas.SmoothingMode = SmoothingMode.AntiAlias;
        canvas.InterpolationMode = InterpolationMode.HighQualityBicubic;
        if (cover == null) cover = LoadCover(artworkPath);

        int inset = Math.Max(9, Width / (compact ? 12 : 10));
        int top = inset + 5;
        int nameHeight = Math.Max(23, Font.Height + 9);
        float scale = Math.Min((Width - 2 * inset) / CartridgeProfile.Width,
            (Height - nameHeight - top - 9) / CartridgeProfile.Height);
        if (scale < .25f) return;
        float outerWidth = CartridgeProfile.Width * scale;
        float outerHeight = CartridgeProfile.Height * scale;
        var frame = new RectangleF((Width - outerWidth) / 2 - 2, top, outerWidth, outerHeight);
        if (selected)
        {
            PaintLandingShadow(canvas, frame);
            frame.Y -= Math.Min(top - 2, outerHeight * .07f);
        }
        else if (hovered) frame.Y -= 2;
        PaintCartridge(canvas, frame);

        var name = new Rectangle(2, Height - nameHeight, Width - 4, nameHeight);
        TextRenderer.DrawText(canvas, Game.Name, Font, name, Appearance.Ink,
            TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis |
            TextFormatFlags.NoPrefix | TextFormatFlags.HorizontalCenter);
        if (Focused && ShowFocusCues)
            ControlPaint.DrawFocusRectangle(canvas, new Rectangle(1, 1, Width - 2, Height - 2), Appearance.Ink, Appearance.Canvas);
    }

    private static void PaintLandingShadow(Graphics canvas, RectangleF frame)
    {
        float height = Math.Max(18, frame.Width * .15f);
        var spread = new RectangleF(frame.Left + frame.Width * .015f, frame.Bottom - height * .36f,
            frame.Width * 1.04f, height);
        using (var pool = new GraphicsPath())
        {
            pool.AddEllipse(spread);
            using (var shadow = new PathGradientBrush(pool))
            {
                shadow.CenterColor = Color.FromArgb(120, 51, 48, 44);
                shadow.SurroundColors = new[] { Color.FromArgb(0, 51, 48, 44) };
                shadow.FocusScales = new PointF(.48f, .06f);
                canvas.FillPath(shadow, pool);
            }
        }
    }

    private void PaintCartridge(Graphics canvas, RectangleF frame)
    {
        var state = canvas.Save();
        float centerX = frame.Left + frame.Width / 2f;
        float centerY = frame.Top + frame.Height / 2f;
        canvas.TranslateTransform(centerX, centerY);
        canvas.RotateTransform(selected ? 0 : tilt);
        canvas.TranslateTransform(-centerX, -centerY);
        canvas.TranslateTransform(frame.Left, frame.Top);
        canvas.ScaleTransform(frame.Width / CartridgeProfile.Width, frame.Height / CartridgeProfile.Height);

        using (var path = CartridgeProfile.ShellPath())
        using (var side = new SolidBrush(Color.FromArgb(159, 21, 26)))
        using (var front = new SolidBrush(CartridgeProfile.Shell))
        {
            if (!selected)
            {
                var contact = canvas.Save();
                canvas.TranslateTransform(CartridgeProfile.Depth * .8f, CartridgeProfile.Depth * 1.25f);
                using (var shadow = new SolidBrush(Color.FromArgb(216, 204, 182))) canvas.FillPath(shadow, path);
                canvas.Restore(contact);
            }
            var offset = canvas.Save();
            canvas.TranslateTransform(CartridgeProfile.Depth * .35f, CartridgeProfile.Depth * .7f);
            canvas.FillPath(side, path);
            canvas.Restore(offset);
            canvas.FillPath(front, path);
            PaintImage(canvas, CartridgeProfile.Artwork);
            using (var header = CartridgeProfile.HeaderPath())
            using (var black = new SolidBrush(Color.FromArgb(22, 22, 22)))
                canvas.FillPath(black, header);
            CartridgeProfile.DrawArrows(canvas, front);
        }
        canvas.Restore(state);
    }

    private void PaintImage(Graphics canvas, RectangleF bounds)
    {
        var state = canvas.Save();
        canvas.SetClip(bounds);
        float scale = Math.Max(bounds.Width / cover.Width, bounds.Height / cover.Height);
        float width = cover.Width * scale;
        float height = cover.Height * scale;
        canvas.DrawImage(cover, bounds.Left + (bounds.Width - width) / 2, bounds.Top + (bounds.Height - height) / 2, width, height);
        canvas.Restore(state);
    }

    private static Bitmap LoadCover(string path)
    {
        var tile = new Bitmap(264, 396);
        using (var canvas = Graphics.FromImage(tile))
        {
            canvas.Clear(Appearance.Highlight);
            canvas.InterpolationMode = InterpolationMode.HighQualityBicubic;
            try
            {
                if (File.Exists(path))
                {
                    if (String.Equals(Path.GetExtension(path), ".exe", StringComparison.OrdinalIgnoreCase))
                    {
                        using (var icon = Icon.ExtractAssociatedIcon(path))
                            if (icon != null)
                            {
                                canvas.DrawIcon(icon, new Rectangle(96, 162, 72, 72));
                                return tile;
                            }
                    }
                    else
                    {
                        using (var image = Image.FromFile(path))
                        {
                            double scale = Math.Min((double)tile.Width / image.Width, (double)tile.Height / image.Height);
                            int width = Math.Max(1, (int)Math.Round(image.Width * scale));
                            int height = Math.Max(1, (int)Math.Round(image.Height * scale));
                            canvas.Clear(Appearance.Ink);
                            canvas.DrawImage(image, (tile.Width - width) / 2, (tile.Height - height) / 2, width, height);
                        }
                        return tile;
                    }
                }
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
            catch (ArgumentException) { }
            catch (OutOfMemoryException) { } // GDI+ uses this for some unreadable images.
            canvas.SmoothingMode = SmoothingMode.AntiAlias;
            Appearance.DrawCartridge(canvas, new Rectangle(96, 153, 72, 90), Appearance.Accent);
        }
        return tile;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing && cover != null) cover.Dispose();
        base.Dispose(disposing);
    }
}
