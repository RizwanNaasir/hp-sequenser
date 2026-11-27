using SequencerLighting.Core;
using SequencerLighting.Core.Layout;
using SequencerLighting.Core.Protocol;

namespace SequencerLighting.App;

/// <summary>The panel: lighting (applied to the keyboard straight away) and special-key bindings.</summary>
internal sealed class MainForm : Form
{
    private readonly LightingService _service;
    private readonly Label _status = new() { AutoSize = true, Font = UiTheme.Small, Margin = new Padding(0, 6, 0, 0) };
    private readonly KeyboardView _keyboard = new() { Dock = DockStyle.Fill, Margin = new Padding(0, 8, 0, 8) };
    private readonly Segmented<LightingMode> _mode;
    private readonly Panel _effectPanel = new() { Dock = DockStyle.Fill, AutoScroll = true };
    private readonly Panel _staticPanel = new() { Dock = DockStyle.Fill };
    private readonly Label _offNote = new()
    {
        Text = "Lighting is off.",
        Dock = DockStyle.Fill,
        ForeColor = UiTheme.Muted,
        Font = UiTheme.Body,
        TextAlign = ContentAlignment.MiddleCenter,
    };

    private readonly Segmented<Effect> _effect;
    private readonly Segmented<bool> _useTheme;
    private readonly Segmented<Theme> _theme;
    private readonly Segmented<int> _colorCount;
    private readonly ColorSwatch[] _colors = Enumerable.Range(0, EffectSettings.MaxColors).Select(_ => new ColorSwatch()).ToArray();
    private readonly Segmented<Speed> _speed;
    private readonly Segmented<RippleSize> _size;
    private readonly Segmented<Direction> _direction;
    private readonly FlowLayoutPanel _themeRow;
    private readonly FlowLayoutPanel _customRow;
    private readonly Control _themeRowHost;
    private readonly Control _customRowHost;
    private readonly Control _sizeRow;
    private readonly Control _directionRow;

    private readonly ColorSwatch _brush = new();
    private readonly ColorSwatch _fill = new();
    private bool _loading;

    public MainForm(LightingService service)
    {
        _service = service;

        Text = "Sequencer Lighting";
        Icon = UiTheme.CreateIcon();
        BackColor = UiTheme.Background;
        ForeColor = UiTheme.Text;
        Font = UiTheme.Body;
        ClientSize = Dpi.Px(940, 640);
        MinimumSize = Dpi.Px(900, 600);
        StartPosition = FormStartPosition.CenterScreen;

        _mode = new Segmented<LightingMode>(
            [(LightingMode.Effect, "Effect"), (LightingMode.Static, "Static"), (LightingMode.Off, "Off")], LightingMode.Effect);
        _effect = new Segmented<Effect>(Enum.GetValues<Effect>().Select(e => (e, EffectInfo.DisplayName(e))), Effect.Wave);
        _useTheme = new Segmented<bool>([(true, "Theme"), (false, "Custom colours")], true);
        _theme = new Segmented<Theme>(Enum.GetValues<Theme>().Select(t => (t, t.ToString())), Theme.Rainbow);
        _colorCount = new Segmented<int>(Enumerable.Range(1, EffectSettings.MaxColors).Select(n => (n, n.ToString())), 1);
        _speed = new Segmented<Speed>(Enum.GetValues<Speed>().Select(s => (s, s.ToString())), Speed.Medium);
        _size = new Segmented<RippleSize>(Enum.GetValues<RippleSize>().Select(s => (s, s.ToString())), RippleSize.Medium);
        _direction = new Segmented<Direction>(
        [
            (Direction.LeftToRight, "Left → Right"), (Direction.RightToLeft, "Right → Left"), (Direction.Up, "Up"),
            (Direction.Down, "Down"), (Direction.Outward, "Outward"), (Direction.Inward, "Inward"),
        ], Direction.LeftToRight);

        _themeRow = Flow(_theme);
        _customRow = Flow(_colorCount);
        _themeRowHost = Row(string.Empty, _themeRow);
        _customRowHost = Row(string.Empty, _customRow);
        foreach (var swatch in _colors)
        {
            _customRow.Controls.Add(swatch);
            swatch.ColorChanged += (_, _) => Commit();
            swatch.ColorPreview += (_, _) => PreviewLive();
        }

        _sizeRow = Row("Size", _size);
        _directionRow = Row("Direction", _direction);

        BuildEffectPanel();
        BuildStaticPanel();
        BuildLayout();
        WireEvents();
        LoadProfile(_service.Profile);
        UpdateStatus();
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        // Closing the window keeps the tray app running; Exit from the tray menu quits.
        if (e.CloseReason == CloseReason.UserClosing)
        {
            e.Cancel = true;
            Hide();
        }

        base.OnFormClosing(e);
    }

    private void BuildLayout()
    {
        var header = new TableLayoutPanel { Dock = DockStyle.Top, AutoSize = true, ColumnCount = 2 };
        header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        header.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        var titleBox = new FlowLayoutPanel { AutoSize = true, FlowDirection = FlowDirection.TopDown, WrapContents = false };
        titleBox.Controls.Add(new Label { Text = "OMEN Sequencer", AutoSize = true, Font = UiTheme.Heading });
        titleBox.Controls.Add(_status);
        header.Controls.Add(titleBox, 0, 0);
        var pages = new Segmented<bool>([(true, "Lighting"), (false, "Keys")], true) { Margin = Dpi.Px(0, 0, 32, 0) };
        var right = new FlowLayoutPanel { AutoSize = true, WrapContents = false };
        right.Controls.AddRange([pages, _mode]);
        header.Controls.Add(right, 1, 0);

        var body = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 2, ColumnCount = 1 };
        body.RowStyles.Add(new RowStyle(SizeType.Percent, 42));
        body.RowStyles.Add(new RowStyle(SizeType.Percent, 58));
        body.Controls.Add(_keyboard, 0, 0);
        var modeHost = new Panel { Dock = DockStyle.Fill };
        modeHost.Controls.AddRange([_effectPanel, _staticPanel, _offNote]);
        body.Controls.Add(modeHost, 0, 1);

        var autoStart = new CheckBox
        {
            Text = "Start with Windows",
            AutoSize = true,
            Checked = AutoStart.IsEnabled,
            ForeColor = UiTheme.Muted,
            Font = UiTheme.Small,
        };
        autoStart.CheckedChanged += (_, _) => AutoStart.Set(autoStart.Checked);
        var footer = new FlowLayoutPanel { Dock = DockStyle.Bottom, AutoSize = true };
        footer.Controls.Add(autoStart);
        footer.Controls.Add(new Label
        {
            Text = "If OMEN Gaming Hub is running it may override these settings or open itself from the OMEN key; quit it or uninstall it.",
            AutoSize = true,
            ForeColor = UiTheme.Muted,
            Font = UiTheme.Small,
            Margin = new Padding(12, 5, 0, 0),
        });

        var root = new Panel { Dock = DockStyle.Fill, Padding = new Padding(16, 12, 16, 8) };
        var keys = new KeysPanel(_service) { Visible = false };
        pages.ValueChanged += (_, _) =>
        {
            body.Visible = _mode.Visible = pages.Value;
            keys.Visible = !pages.Value;
        };
        root.Controls.AddRange([body, keys, footer, header]);
        Controls.Add(root);
    }

    private void BuildEffectPanel()
    {
        var stack = Stack();
        stack.Controls.Add(Row("Effect", _effect));
        stack.Controls.Add(Row("Colours", _useTheme));
        stack.Controls.Add(_themeRowHost);
        stack.Controls.Add(_customRowHost);
        stack.Controls.Add(Row("Speed", _speed));
        stack.Controls.Add(_sizeRow);
        stack.Controls.Add(_directionRow);
        _effectPanel.Controls.Add(stack);
    }

    private void BuildStaticPanel()
    {
        var stack = Stack();
        var brushRow = Flow(_brush, Hint("Paint colour — click or drag across keys above"));
        stack.Controls.Add(Row("Brush", brushRow));

        var fillAll = FlatButton("Fill all keys");
        fillAll.Click += (_, _) =>
        {
            var p = Snapshot();
            p.StaticKeys.Clear();
            p.StaticFill = _brush.Value;
            _fill.SetValueSilently(_brush.Value);
            Commit(p);
        };
        stack.Controls.Add(Row("Quick fill", Flow(fillAll)));

        var templates = Flow();
        foreach (var t in StaticTemplates.All)
        {
            var b = FlatButton(t.Name);
            b.Click += (_, _) =>
            {
                var p = Snapshot();
                p.StaticKeys = StaticTemplates.Apply(t);
                p.StaticFill = t.Rest;
                _fill.SetValueSilently(t.Rest);
                Commit(p);
            };
            templates.Controls.Add(b);
        }

        stack.Controls.Add(Row("Presets", templates));
        stack.Controls.Add(Row("Unpainted", Flow(_fill, Hint("Colour for keys you haven't painted"))));
        _staticPanel.Controls.Add(stack);
    }

    private void WireEvents()
    {
        _mode.ValueChanged += (_, _) => Commit();
        _effect.ValueChanged += (_, _) =>
        {
            // The keyboard rejects some theme/effect pairs (Rainbow outside Color Cycle and Wave).
            if (!EffectInfo.SupportsTheme(_effect.Value, _theme.Value))
            {
                _theme.SetSilently(EffectInfo.DefaultTheme(_effect.Value));
            }

            Commit();
        };
        _useTheme.ValueChanged += (_, _) => Commit();
        _theme.ValueChanged += (_, _) => Commit();
        _colorCount.ValueChanged += (_, _) => Commit();
        _speed.ValueChanged += (_, _) => Commit();
        _size.ValueChanged += (_, _) => Commit();
        _direction.ValueChanged += (_, _) => Commit();
        _fill.ColorChanged += (_, _) => Commit();
        _fill.ColorPreview += (_, _) => PreviewLive();
        _brush.ColorChanged += (_, _) => _keyboard.Brush = _brush.Value;
        _keyboard.KeyPainted += (_, key) =>
        {
            var p = Snapshot();
            foreach (var k in SequencerLayout.Keys.Where(k => !p.StaticKeys.ContainsKey(k.Id)))
            {
                p.StaticKeys[k.Id] = p.StaticFill; // freeze unpainted keys so later fill changes don't move them
            }

            p.StaticKeys[key] = _brush.Value;
            Commit(p);
        };
        _service.StatusChanged += (_, _) =>
        {
            if (IsHandleCreated)
            {
                BeginInvoke(UpdateStatus);
            }
        };
    }

    private void LoadProfile(LightingProfile p)
    {
        _loading = true;
        _mode.SetSilently(p.Mode);
        var e = p.Effect.Normalized();
        _effect.SetSilently(e.Effect);
        _useTheme.SetSilently(e.Colors.Count == 0);
        _theme.SetSilently(e.Theme);
        _colorCount.SetSilently(Math.Max(1, e.Colors.Count));
        Rgb[] defaults = [Rgb.FromHex("#FF0000"), Rgb.FromHex("#00FF00"), Rgb.FromHex("#0000FF"), Rgb.FromHex("#FFFF00")];
        for (var i = 0; i < _colors.Length; i++)
        {
            _colors[i].SetValueSilently(i < e.Colors.Count ? e.Colors[i] : defaults[i]);
        }

        _speed.SetSilently(e.Speed);
        _size.SetSilently(e.Size);
        _direction.SetSilently(e.Direction);
        _fill.SetValueSilently(p.StaticFill);
        _brush.SetValueSilently(Rgb.FromHex("#DC2626"));
        _keyboard.Brush = _brush.Value;
        _loading = false;
        Refresh(p);
    }

    /// <summary>The profile described by the controls right now.</summary>
    private LightingProfile Snapshot()
    {
        var current = _service.Profile;
        return new LightingProfile
        {
            Mode = _mode.Value,
            Effect = new EffectSettings
            {
                Effect = _effect.Value,
                Theme = _theme.Value,
                Colors = _useTheme.Value ? [] : _colors.Take(_colorCount.Value).Select(c => c.Value).ToArray(),
                Speed = _speed.Value,
                Size = _size.Value,
                Direction = _direction.Value,
            },
            StaticKeys = new Dictionary<string, Rgb>(current.StaticKeys, StringComparer.OrdinalIgnoreCase),
            StaticFill = _fill.Value,
            KeyBindings = new(current.KeyBindings),
        };
    }

    private void Commit() => Commit(Snapshot());

    /// <summary>
    /// While a colour picker is open its swatch holds the colour under the cursor, so the snapshot
    /// is exactly what the user is looking at. Sent to the keyboard, not saved.
    /// </summary>
    private void PreviewLive()
    {
        var p = Snapshot();
        _service.Preview(p);
        Refresh(p);
    }

    private void Commit(LightingProfile p)
    {
        if (_loading)
        {
            return;
        }

        _service.Apply(p);
        Refresh(p);
    }

    private void Refresh(LightingProfile p)
    {
        _effectPanel.Visible = p.Mode == LightingMode.Effect;
        _staticPanel.Visible = p.Mode == LightingMode.Static;
        _offNote.Visible = p.Mode == LightingMode.Off;
        _themeRowHost.Visible = p.Effect.Colors.Count == 0;
        _customRowHost.Visible = p.Effect.Colors.Count > 0;
        for (var i = 0; i < _colors.Length; i++)
        {
            _colors[i].Visible = i < _colorCount.Value;
        }

        foreach (var theme in Enum.GetValues<Theme>())
        {
            _theme.SetOptionVisible(theme, EffectInfo.SupportsTheme(p.Effect.Effect, theme));
        }

        _sizeRow.Visible = EffectInfo.UsesSize(p.Effect.Effect);
        _directionRow.Visible = EffectInfo.UsesDirection(p.Effect.Effect);

        _keyboard.PaintingEnabled = p.Mode == LightingMode.Static;
        switch (p.Mode)
        {
            case LightingMode.Static:
                _keyboard.SetColors(p.StaticKeys, p.StaticFill);
                break;
            case LightingMode.Effect:
                var preview = p.Effect.Colors.Count > 0 ? p.Effect.Colors[0] : ThemePreview(p.Effect.Theme);
                _keyboard.SetColors(new Dictionary<string, Rgb>(), preview);
                break;
            default:
                _keyboard.SetColors(new Dictionary<string, Rgb>(), Rgb.Black);
                break;
        }
    }

    private void UpdateStatus()
    {
        if (!_service.IsConnected)
        {
            _status.Text = "○ Not connected — plug in the keyboard";
            _status.ForeColor = UiTheme.Muted;
        }
        else if (_service.LastProblem is { } problem)
        {
            _status.Text = $"⚠ {problem}. The previous lighting is still showing.";
            _status.ForeColor = Color.FromArgb(251, 191, 36);
        }
        else
        {
            _status.Text = "● Connected";
            _status.ForeColor = Color.FromArgb(74, 222, 128);
        }
    }

    private static Rgb ThemePreview(Theme theme) => theme switch
    {
        Theme.Volcano => Rgb.FromHex("#F97316"),
        Theme.Jungle => Rgb.FromHex("#22C55E"),
        Theme.Ocean => Rgb.FromHex("#0EA5E9"),
        _ => Rgb.FromHex("#A855F7"),
    };

    private static FlowLayoutPanel Stack() => new()
    {
        Dock = DockStyle.Fill,
        FlowDirection = FlowDirection.TopDown,
        WrapContents = false,
        AutoScroll = true,
    };

    private static FlowLayoutPanel Flow(params Control[] controls)
    {
        var f = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = new Padding(0) };
        f.Controls.AddRange(controls);
        return f;
    }

    private static Control Row(string label, Control content)
    {
        var row = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = Dpi.Px(0, 2, 0, 2) };
        row.Controls.Add(new Label
        {
            Text = label,
            AutoSize = true,
            MinimumSize = new Size(Dpi.Px(80), 0),
            ForeColor = UiTheme.Muted,
            Margin = Dpi.Px(0, 6, 0, 0),
        });
        row.Controls.Add(content);
        return row;
    }

    private static Label Hint(string text) => new()
    {
        Text = text,
        AutoSize = true,
        ForeColor = UiTheme.Muted,
        Font = UiTheme.Small,
        Margin = new Padding(8, 10, 0, 0),
    };

    private static Button FlatButton(string text)
    {
        var b = new Button
        {
            Text = text,
            AutoSize = true,
            FlatStyle = FlatStyle.Flat,
            BackColor = UiTheme.Surface,
            ForeColor = UiTheme.Text,
            Margin = new Padding(0, 0, 4, 0),
            Padding = new Padding(8, 2, 8, 2),
            Cursor = Cursors.Hand,
        };
        b.FlatAppearance.BorderColor = UiTheme.Border;
        b.FlatAppearance.MouseOverBackColor = UiTheme.SurfaceHover;
        return b;
    }
}
