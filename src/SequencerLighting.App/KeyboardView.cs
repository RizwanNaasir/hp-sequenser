using System.Drawing.Drawing2D;
using SequencerLighting.Core.Layout;
using SequencerLighting.Core.Protocol;

namespace SequencerLighting.App;

/// <summary>Draws the Sequencer's keys in their colours; click or drag to paint keys.</summary>
internal sealed class KeyboardView : Control
{
    private const int Pad = 8;
    private Dictionary<string, Rgb> _colors = new(StringComparer.OrdinalIgnoreCase);
    private Rgb _fill = Rgb.White;
    private string? _hover;
    private bool _painting;

    public KeyboardView()
    {
        DoubleBuffered = true;
        SetStyle(ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
        BackColor = UiTheme.Surface;
        Cursor = Cursors.Hand;
    }

    /// <summary>Raised when the user paints a key; the argument is the key id.</summary>
    public event EventHandler<string>? KeyPainted;

    public Rgb Brush { get; set; } = Rgb.White;

    public bool PaintingEnabled { get; set; } = true;

    public void SetColors(IReadOnlyDictionary<string, Rgb> colors, Rgb fill)
    {
        _colors = new Dictionary<string, Rgb>(colors, StringComparer.OrdinalIgnoreCase);
        _fill = fill;
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
        var (scale, ox, oy) = Transform();

        // Fonts in pixels relative to the key size: scale already includes the monitor DPI.
        using var labelFont = new Font("Segoe UI", Math.Max(7f, 10f * scale), GraphicsUnit.Pixel);
        using var smallLabelFont = new Font("Segoe UI", Math.Max(6f, 7.5f * scale), GraphicsUnit.Pixel);
        foreach (var key in SequencerLayout.Keys)
        {
            var rect = new RectangleF(ox + (key.X * scale), oy + (key.Y * scale), (key.Width * scale) - 2, (key.Height * scale) - 2);
            var color = (_colors.TryGetValue(key.Id, out var c) ? c : _fill).ToColor();
            using var path = UiTheme.RoundedRect(rect, 3 * scale);
            using var brush = new SolidBrush(PaintingEnabled ? color : Blend(color, UiTheme.Surface, 0.6f));
            g.FillPath(brush, path);
            using var pen = new Pen(key.Id == _hover && PaintingEnabled ? UiTheme.Text : UiTheme.Border, key.Id == _hover ? 2 : 1);
            g.DrawPath(pen, path);

            if (key.Label.Length > 0)
            {
                var textColor = Luma(color) > 140 ? Color.FromArgb(20, 20, 20) : Color.FromArgb(240, 240, 240);
                var font = key.Label.Length > 3 && key.Width < 40 ? smallLabelFont : labelFont;
                TextRenderer.DrawText(g, key.Label, font, Rectangle.Round(rect), textColor,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            }
        }
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button == MouseButtons.Left && PaintingEnabled)
        {
            _painting = true;
            PaintAt(e.Location);
        }
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        var key = HitTest(e.Location)?.Id;
        if (key != _hover)
        {
            _hover = key;
            Invalidate();
        }

        if (_painting)
        {
            PaintAt(e.Location);
        }
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        _painting = false;
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        _hover = null;
        Invalidate();
    }

    private void PaintAt(Point p)
    {
        var key = HitTest(p);
        if (key is null || (_colors.TryGetValue(key.Id, out var existing) && existing == Brush))
        {
            return;
        }

        _colors[key.Id] = Brush;
        Invalidate();
        KeyPainted?.Invoke(this, key.Id);
    }

    private KeySlot? HitTest(Point p)
    {
        var (scale, ox, oy) = Transform();
        return SequencerLayout.Keys.FirstOrDefault(k =>
            new RectangleF(ox + (k.X * scale), oy + (k.Y * scale), k.Width * scale, k.Height * scale).Contains(p));
    }

    private (float Scale, float OffsetX, float OffsetY) Transform()
    {
        var scale = Math.Min((Width - (2f * Pad)) / SequencerLayout.Width, (Height - (2f * Pad)) / SequencerLayout.Height);
        var ox = (Width - (SequencerLayout.Width * scale)) / 2;
        var oy = (Height - (SequencerLayout.Height * scale)) / 2;
        return (scale, ox, oy);
    }

    private static int Luma(Color c) => ((c.R * 299) + (c.G * 587) + (c.B * 114)) / 1000;

    private static Color Blend(Color a, Color b, float t) => Color.FromArgb(
        (int)((a.R * (1 - t)) + (b.R * t)), (int)((a.G * (1 - t)) + (b.G * t)), (int)((a.B * (1 - t)) + (b.B * t)));
}
