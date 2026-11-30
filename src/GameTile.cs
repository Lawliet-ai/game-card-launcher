using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Windows.Forms;

internal sealed class GameTile : Button
{
    private readonly string artworkPath;
    private readonly bool cartridge;
    private readonly float tilt;
    private Bitmap cover;
    private bool selected;
    private bool hovered;
    public GameBinding Game { get; private set; }

    public GameTile(GameBinding game, string artworkPath, bool cartridge = false, float tilt = 0)
    {
        Game = game;
        this.artworkPath = artworkPath;
        this.cartridge = cartridge;
        this.tilt = tilt;
        Text = game.Name;
        AccessibleDescription = game.Source;
        Size = cartridge ? new Size(190, 292) : new Size(140, 237);
        Margin = cartridge ? new Padding(14, 4, 14, 12) : new Padding(0, 0, 13, 11);
        Appearance.StyleButton(this);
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

        int inset = Math.Max(4, Width / (cartridge ? 10 : 25));
        int nameHeight = Math.Max(23, Font.Height + 9);
        int outerHeight = Height - nameHeight - inset - (cartridge ? 7 : 0);
        int outerWidth = Math.Min(Width - 2 * inset, outerHeight * (cartridge ? 100 : 67) / (cartridge ? 140 : 100));
        if (outerWidth < 14 || outerHeight < 24) return;
        var frame = new Rectangle((Width - outerWidth) / 2 - (cartridge ? 3 : 0), inset, outerWidth, outerHeight);
        if (cartridge) PaintCartridge(canvas, frame);
        else PaintPoster(canvas, frame);

        var name = new Rectangle(2, Height - nameHeight, Width - 4, nameHeight);
        TextRenderer.DrawText(canvas, Game.Name, Font, name, selected ? Appearance.Accent : Appearance.Ink,
            TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis |
            TextFormatFlags.NoPrefix | (cartridge ? TextFormatFlags.HorizontalCenter : TextFormatFlags.Left));
        if (Focused && ShowFocusCues)
            ControlPaint.DrawFocusRectangle(canvas, new Rectangle(1, 1, Width - 2, Height - 2), Appearance.Ink, Appearance.Canvas);
    }

    private void PaintCartridge(Graphics canvas, Rectangle frame)
    {
        var state = canvas.Save();
        float centerX = frame.Left + frame.Width / 2f;
        float centerY = frame.Top + frame.Height / 2f;
        canvas.TranslateTransform(centerX, centerY);
        canvas.RotateTransform(selected ? -5 : tilt);
        canvas.TranslateTransform(-centerX, -centerY);

        var shadow = frame;
        shadow.Offset(Math.Max(4, frame.Width / 22), Math.Max(4, frame.Width / 20));
        using (var path = Appearance.Rounded(shadow, 7))
        using (var brush = new SolidBrush(selected ? Color.FromArgb(168, 179, 226) : Color.FromArgb(214, 204, 183)))
            canvas.FillPath(brush, path);
        using (var path = Appearance.Rounded(frame, 7))
        using (var brush = new SolidBrush(selected ? Appearance.Accent : Appearance.Ink))
            canvas.FillPath(brush, path);
        var picture = Rectangle.Inflate(frame, -7, -7);
        picture.Height -= 5;
        PaintImage(canvas, picture, 3);
        if (hovered && !selected)
            using (var path = Appearance.Rounded(frame, 7))
            using (var pen = new Pen(Appearance.Accent, 2)) canvas.DrawPath(pen, path);
        canvas.Restore(state);
    }

    private void PaintPoster(Graphics canvas, Rectangle frame)
    {
        var backing = frame;
        backing.Offset(3, 3);
        using (var path = Appearance.Rounded(backing, 4))
        using (var brush = new SolidBrush(Appearance.Line))
            canvas.FillPath(brush, path);
        PaintImage(canvas, frame, 4);
        if (selected || hovered)
        {
            using (var path = Appearance.Rounded(Rectangle.Inflate(frame, 2, 2), 5))
            using (var pen = new Pen(Appearance.Accent, selected ? 2 : 1)) canvas.DrawPath(pen, path);
        }
        if (selected)
        {
            int size = Math.Max(18, Width / 6);
            var check = new Rectangle(frame.Right - size - 5, frame.Top + 5, size, size);
            using (var brush = new SolidBrush(Appearance.Accent)) canvas.FillEllipse(brush, check);
            using (var pen = new Pen(Appearance.OnAccent, 2))
                canvas.DrawLines(pen, new[] { new Point(check.Left + size / 4, check.Top + size / 2),
                    new Point(check.Left + size * 4 / 9, check.Top + size * 7 / 10),
                    new Point(check.Left + size * 3 / 4, check.Top + size / 3) });
        }
    }

    private void PaintImage(Graphics canvas, Rectangle bounds, int radius)
    {
        var state = canvas.Save();
        using (var path = Appearance.Rounded(bounds, radius)) canvas.SetClip(path);
        double scale = Math.Max((double)bounds.Width / cover.Width, (double)bounds.Height / cover.Height);
        int width = (int)Math.Ceiling(cover.Width * scale);
        int height = (int)Math.Ceiling(cover.Height * scale);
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
