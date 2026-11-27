using SequencerLighting.Core.Protocol;

namespace SequencerLighting.App;

/// <summary>A colour square that opens the colour picker when clicked.</summary>
internal sealed class ColorSwatch : Control
{
    private Rgb _color = Rgb.White;

    public ColorSwatch()
    {
        Size = Dpi.Px(34, 34);
        Cursor = Cursors.Hand;
        DoubleBuffered = true;
    }

    public event EventHandler? ColorChanged;

    public Rgb Value
    {
        get => _color;
        set
        {
            if (_color == value)
            {
                return;
            }

            _color = value;
            Invalidate();
            ColorChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    public bool Selected { get; set; }

    /// <summary>Sets the colour without raising <see cref="ColorChanged"/>.</summary>
    public void SetValueSilently(Rgb value)
    {
        _color = value;
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        var r = new RectangleF(2, 2, Width - 5, Height - 5);
        using var path = UiTheme.RoundedRect(r, 5);
        using var fill = new SolidBrush(_color.ToColor());
        e.Graphics.FillPath(fill, path);
        using var pen = new Pen(Selected ? UiTheme.Text : UiTheme.Border, Selected ? 2.5f : 1);
        e.Graphics.DrawPath(pen, path);
    }

    /// <summary>
    /// Raised while the picker is open, for every colour the user moves through, and once more with
    /// the original colour if they cancel. <see cref="ColorChanged"/> is raised only on OK.
    /// </summary>
    public event EventHandler<Rgb>? ColorPreview;

    /// <summary>Custom colours in the picker, shared by all swatches for this run of the app.</summary>
    private static int[] _customColors = [];

    protected override void OnClick(EventArgs e)
    {
        base.OnClick(e);
        var original = _color;
        using var dialog = new LiveColorDialog { Color = original.ToColor(), FullOpen = true, AnyColor = true, CustomColors = _customColors };
        dialog.ColorMoved += (_, rgb) =>
        {
            _color = rgb;
            Invalidate();
            ColorPreview?.Invoke(this, rgb);
        };

        var result = dialog.ShowDialog(FindForm());
        _customColors = dialog.CustomColors;
        _color = original;
        Invalidate();
        if (result == DialogResult.OK)
        {
            Value = dialog.Color.ToRgb();
        }
        else
        {
            ColorPreview?.Invoke(this, original);
        }
    }
}

/// <summary>
/// The standard Windows colour dialog, reporting the colour live while you drag. The dialog keeps its
/// Red/Green/Blue boxes in sync with the spectrum, slider and swatches, so we watch those boxes.
/// </summary>
internal sealed class LiveColorDialog : ColorDialog
{
    private const int WmCommand = 0x0111;
    private const int EnChange = 0x0300;
    private const int IdRed = 706;
    private const int IdGreen = 707;
    private const int IdBlue = 708;

    private Rgb? _last;

    public event EventHandler<Rgb>? ColorMoved;

    protected override nint HookProc(nint hWnd, int msg, nint wparam, nint lparam)
    {
        if (msg == WmCommand && ((int)wparam >> 16) == EnChange && ((int)wparam & 0xFFFF) is IdRed or IdGreen or IdBlue)
        {
            var rgb = new Rgb(Read(hWnd, IdRed), Read(hWnd, IdGreen), Read(hWnd, IdBlue));
            if (rgb != _last)
            {
                _last = rgb;
                ColorMoved?.Invoke(this, rgb);
            }
        }

        return base.HookProc(hWnd, msg, wparam, lparam);
    }

    private static byte Read(nint dialog, int id) =>
        (byte)Math.Clamp(GetDlgItemInt(dialog, id, out _, false), 0, 255);

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern uint GetDlgItemInt(nint dialog, int id, out bool translated, bool signed);
}

/// <summary>A row of mutually exclusive flat buttons.</summary>
internal sealed class Segmented<T> : FlowLayoutPanel
    where T : notnull
{
    private readonly List<(T Value, Button Button)> _items = [];
    private T _value;

    public Segmented(IEnumerable<(T Value, string Text)> items, T initial)
    {
        AutoSize = true;
        WrapContents = false;
        Margin = Dpi.Px(0, 0, 0, 6);
        _value = initial;
        foreach (var (value, text) in items)
        {
            var b = new Button
            {
                Text = text,
                AutoSize = true,
                FlatStyle = FlatStyle.Flat,
                Font = UiTheme.Body,
                ForeColor = UiTheme.Text,
                Margin = Dpi.Px(0, 0, 4, 0),
                Padding = Dpi.Px(6, 2, 6, 2),
                Cursor = Cursors.Hand,
            };
            b.FlatAppearance.BorderColor = UiTheme.Border;
            b.Click += (_, _) => Value = value;
            _items.Add((value, b));
            Controls.Add(b);
        }

        Restyle();
    }

    public event EventHandler? ValueChanged;

    public T Value
    {
        get => _value;
        set
        {
            if (EqualityComparer<T>.Default.Equals(_value, value))
            {
                return;
            }

            _value = value;
            Restyle();
            ValueChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>Shows or hides the button for one option.</summary>
    public void SetOptionVisible(T value, bool visible)
    {
        foreach (var (v, b) in _items)
        {
            if (EqualityComparer<T>.Default.Equals(v, value))
            {
                b.Visible = visible;
            }
        }
    }

    /// <summary>Sets the value without raising <see cref="ValueChanged"/>.</summary>
    public void SetSilently(T value)
    {
        _value = value;
        Restyle();
    }

    private void Restyle()
    {
        foreach (var (value, b) in _items)
        {
            var on = EqualityComparer<T>.Default.Equals(value, _value);
            b.BackColor = on ? UiTheme.Accent : UiTheme.Surface;
            b.FlatAppearance.BorderColor = on ? UiTheme.Accent : UiTheme.Border;
        }
    }
}
