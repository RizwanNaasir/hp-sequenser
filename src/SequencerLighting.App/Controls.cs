using SequencerLighting.Core.Protocol;

namespace SequencerLighting.App;

/// <summary>A colour square that opens the colour picker when clicked.</summary>
internal sealed class ColorSwatch : Control
{
    private Rgb _color = Rgb.White;

    public ColorSwatch()
    {
        Size = new Size(34, 34);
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

    protected override void OnClick(EventArgs e)
    {
        base.OnClick(e);
        using var dialog = new ColorDialog { Color = _color.ToColor(), FullOpen = true, AnyColor = true };
        if (dialog.ShowDialog(FindForm()) == DialogResult.OK)
        {
            Value = dialog.Color.ToRgb();
        }
    }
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
        Margin = new Padding(0, 0, 0, 6);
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
                Margin = new Padding(0, 0, 4, 0),
                Padding = new Padding(4, 1, 4, 1),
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
