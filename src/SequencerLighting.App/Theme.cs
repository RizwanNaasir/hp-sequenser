using System.Drawing.Drawing2D;
using SequencerLighting.Core.Protocol;

namespace SequencerLighting.App;

/// <summary>Colours, fonts and the generated tray/window icon.</summary>
internal static class UiTheme
{
    public static readonly Color Background = Color.FromArgb(24, 24, 27);
    public static readonly Color Surface = Color.FromArgb(36, 36, 41);
    public static readonly Color SurfaceHover = Color.FromArgb(52, 52, 59);
    public static readonly Color Border = Color.FromArgb(63, 63, 70);
    public static readonly Color Text = Color.FromArgb(235, 235, 240);
    public static readonly Color Muted = Color.FromArgb(150, 150, 160);
    public static readonly Color Accent = Color.FromArgb(220, 38, 38);

    public static readonly Font Body = new("Segoe UI", 9.5f);
    public static readonly Font Small = new("Segoe UI", 8f);
    public static readonly Font Heading = new("Segoe UI Semibold", 10.5f);

    public static Color ToColor(this Rgb rgb) => Color.FromArgb(rgb.R, rgb.G, rgb.B);

    public static Rgb ToRgb(this Color c) => new(c.R, c.G, c.B);

    /// <summary>A small keyboard glyph, drawn so the app ships no image assets.</summary>
    public static Icon CreateIcon()
    {
        using var bmp = new Bitmap(32, 32);
        using (var g = Graphics.FromImage(bmp))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Color.Transparent);
            using var body = RoundedRect(new Rectangle(1, 7, 30, 18), 4);
            using var fill = new SolidBrush(Color.FromArgb(30, 30, 34));
            g.FillPath(fill, body);
            Color[] keys = [Color.FromArgb(239, 68, 68), Color.FromArgb(234, 179, 8), Color.FromArgb(34, 197, 94), Color.FromArgb(59, 130, 246)];
            for (var i = 0; i < 4; i++)
            {
                using var b = new SolidBrush(keys[i]);
                g.FillRectangle(b, 4 + (i * 6), 11, 5, 4);
                g.FillRectangle(b, 4 + (i * 6), 17, 5, 4);
            }
        }

        return Icon.FromHandle(bmp.GetHicon());
    }

    public static GraphicsPath RoundedRect(RectangleF r, float radius)
    {
        var path = new GraphicsPath();
        var d = radius * 2;
        path.AddArc(r.X, r.Y, d, d, 180, 90);
        path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }
}
