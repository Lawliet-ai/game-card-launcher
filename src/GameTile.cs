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
        int nameHeight = Math.Max(23, Font.Height + 9);
        int widthLimit = Width - 2 * inset;
        int outerHeight = Math.Min(Height - nameHeight - inset - 7, widthLimit * 8 / 5);
        int outerWidth = Math.Min(widthLimit, outerHeight * 5 / 8);
        if (outerWidth < 14 || outerHeight < 24) return;
        var frame = new Rectangle((Width - outerWidth) / 2 - 3, inset, outerWidth, outerHeight);
        PaintCartridge(canvas, frame);

        var name = new Rectangle(2, Height - nameHeight, Width - 4, nameHeight);
        TextRenderer.DrawText(canvas, Game.Name, Font, name, selected ? Appearance.Accent : Appearance.Ink,
            TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis |
            TextFormatFlags.NoPrefix | TextFormatFlags.HorizontalCenter);
        if (Focused && ShowFocusCues)
            ControlPaint.DrawFocusRectangle(canvas, new Rectangle(1, 1, Width - 2, Height - 2), Appearance.Ink, Appearance.Canvas);
    }

    private void PaintCartridge(Graphics canvas, Rectangle frame)
    {
        var state = canvas.Save();
        float centerX = frame.Left + frame.Width / 2f;
        float centerY = frame.Top + frame.Height / 2f;
        canvas.TranslateTransform(centerX, centerY);
        canvas.RotateTransform(selected ? (compact ? -3 : -5) : tilt);
        canvas.TranslateTransform(-centerX, -centerY);

        var shadow = frame;
        shadow.Offset(Math.Max(4, frame.Width / 22), Math.Max(4, frame.Width / 20));
        using (var path = Appearance.Rounded(shadow, 7))
        using (var brush = new SolidBrush(selected ? Color.FromArgb(168, 179, 226) : Color.FromArgb(214, 204, 183)))
            canvas.FillPath(brush, path);
        using (var path = Appearance.Rounded(frame, 7))
        using (var brush = new SolidBrush(selected ? Appearance.Accent : Appearance.Ink))
            canvas.FillPath(brush, path);
        int edge = Math.Max(5, frame.Width / 22);
        var picture = Rectangle.Inflate(frame, -edge, -edge);
        picture.Height -= edge - 2;
        PaintImage(canvas, picture, 3);
        using (var pen = new Pen(selected ? Color.FromArgb(103, 125, 223) : Color.FromArgb(73, 86, 113)))
            canvas.DrawLine(pen, picture.Left + 3, frame.Bottom - 5, picture.Right - 3, frame.Bottom - 5);
        if (hovered && !selected)
            using (var path = Appearance.Rounded(frame, 7))
            using (var pen = new Pen(Appearance.Accent, 2)) canvas.DrawPath(pen, path);
        canvas.Restore(state);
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
