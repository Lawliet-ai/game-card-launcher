using System;
using System.Drawing;
using System.Drawing.Drawing2D;

internal static class CartridgeProfile
{
    // Front view of the production NFC cartridge, in millimetres.
    public const float Width = 63;
    public const float Height = 93.5f;
    public const float Depth = 2.4f;
    public static readonly Color Shell = Color.FromArgb(247, 35, 35);
    public static readonly RectangleF Artwork = RectangleF.FromLTRB(2.85f, 12.10f, 60.15f, 90.62f);
    private static readonly PointF[] Outline =
    {
        new PointF(0, 5.5f), new PointF(25, 5.5f), new PointF(31.3f, 0),
        new PointF(63, 0), new PointF(63, 93.5f), new PointF(0, 93.5f)
    };
    private static readonly PointF[] Header =
    {
        new PointF(23, 10.04f), new PointF(32.4f, 2.49f),
        new PointF(60.15f, 2.49f), new PointF(60.15f, 10.04f)
    };

    public static GraphicsPath ShellPath() { return RoundCorners(Outline, .95f); }
    public static GraphicsPath HeaderPath() { return RoundCorners(Header, .48f); }

    public static void DrawArrows(Graphics graphics, Brush brush)
    {
        foreach (float center in new[] { 38.1f, 52.1f })
            graphics.FillPolygon(brush, new[]
            {
                new PointF(center - 4, 8.61f), new PointF(center, 5.75f), new PointF(center + 4, 8.61f),
                new PointF(center + 4, 6.42f), new PointF(center, 3.56f), new PointF(center - 4, 6.42f)
            });
    }

    private static GraphicsPath RoundCorners(PointF[] vertices, float radius)
    {
        var path = new GraphicsPath();
        for (int i = 0; i < vertices.Length; i++)
        {
            PointF p = vertices[i];
            PointF before = vertices[(i + vertices.Length - 1) % vertices.Length];
            PointF after = vertices[(i + 1) % vertices.Length];
            float ax = before.X - p.X;
            float ay = before.Y - p.Y;
            float bx = after.X - p.X;
            float by = after.Y - p.Y;
            // Keep the inside corner where the shoulder meets the left edge of the ear.
            if (ax * by - ay * bx >= 0)
            {
                path.AddLine(p, p);
                continue;
            }

            double aLength = Math.Sqrt(ax * ax + ay * ay);
            double bLength = Math.Sqrt(bx * bx + by * by);
            double cosine = (ax * bx + ay * by) / (aLength * bLength);
            double angle = Math.Acos(Math.Max(-1, Math.Min(1, cosine)));
            float tangent = (float)Math.Min(radius / Math.Tan(angle / 2), Math.Min(aLength, bLength) / 3);
            float control = (float)(4 * radius / 3 * Math.Tan((Math.PI - angle) / 4));
            var start = new PointF(p.X + ax * tangent / (float)aLength, p.Y + ay * tangent / (float)aLength);
            var end = new PointF(p.X + bx * tangent / (float)bLength, p.Y + by * tangent / (float)bLength);
            path.AddBezier(start,
                new PointF(start.X - ax * control / (float)aLength, start.Y - ay * control / (float)aLength),
                new PointF(end.X - bx * control / (float)bLength, end.Y - by * control / (float)bLength), end);
        }
        path.CloseFigure();
        return path;
    }
}
