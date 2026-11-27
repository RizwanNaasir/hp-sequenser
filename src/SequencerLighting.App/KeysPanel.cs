using SequencerLighting.Core.Keys;
using Shortcut = SequencerLighting.Core.Keys.Shortcut;

namespace SequencerLighting.App;

/// <summary>Lets the user choose what P1-P5 and the OMEN key do. Changes are saved immediately.</summary>
internal sealed class KeysPanel : Panel
{
    private readonly LightingService _service;
    private readonly Dictionary<SpecialKey, KeyAction> _bindings;

    public KeysPanel(LightingService service)
    {
        _service = service;
        _bindings = new Dictionary<SpecialKey, KeyAction>(service.Profile.KeyBindings);
        Dock = DockStyle.Fill;
        AutoScroll = true;

        var stack = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            AutoScroll = true,
            Padding = new Padding(0, 8, 0, 0),
        };
        stack.Controls.Add(new Label
        {
            Text = "These keys send a special code instead of a normal key. Choose what each one does.",
            AutoSize = true,
            ForeColor = UiTheme.Muted,
            Margin = new Padding(0, 0, 0, 12),
        });

        foreach (var key in Enum.GetValues<SpecialKey>())
        {
            stack.Controls.Add(BuildRow(key));
        }

        stack.Controls.Add(new Label
        {
            Text = "Shortcut: click the box and press the keys (e.g. Home, Ctrl+Shift+Esc). Works while this app runs in the tray.",
            AutoSize = true,
            ForeColor = UiTheme.Muted,
            Font = UiTheme.Small,
            Margin = new Padding(0, 12, 0, 0),
        });
        Controls.Add(stack);
    }

    private Control BuildRow(SpecialKey key)
    {
        var action = _bindings[key];
        var row = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = Dpi.Px(0, 3, 0, 3) };
        row.Controls.Add(new Label
        {
            Text = key == SpecialKey.Omen ? "OMEN key" : key.ToString(),
            AutoSize = true,
            MinimumSize = new Size(Dpi.Px(80), 0),
            Margin = Dpi.Px(0, 6, 0, 0),
        });

        var kind = new Segmented<KeyActionKind>(
        [
            (KeyActionKind.None, "Nothing"), (KeyActionKind.Shortcut, "Shortcut"),
            (KeyActionKind.Text, "Type text"), (KeyActionKind.Launch, "Open"),
        ], action.Kind);
        row.Controls.Add(kind);

        var shortcut = new ShortcutBox { Width = Dpi.Px(220), Text = action.Shortcut, Margin = Dpi.Px(8, 4, 0, 0) };
        var text = new TextBox { Width = Dpi.Px(320), Text = action.Text, Margin = Dpi.Px(8, 4, 0, 0) };
        var target = new TextBox { Width = Dpi.Px(320), Text = action.Target, Margin = Dpi.Px(8, 4, 0, 0), PlaceholderText = "Program, file or URL" };
        var browse = new Button
        {
            Text = "Browse…",
            AutoSize = true,
            FlatStyle = FlatStyle.Flat,
            BackColor = UiTheme.Surface,
            Margin = new Padding(4, 2, 0, 0),
        };
        browse.FlatAppearance.BorderColor = UiTheme.Border;
        foreach (var box in new[] { shortcut, text, target })
        {
            box.BackColor = UiTheme.Surface;
            box.ForeColor = UiTheme.Text;
            box.BorderStyle = BorderStyle.FixedSingle;
        }

        row.Controls.AddRange([shortcut, text, target, browse]);

        void Show()
        {
            shortcut.Visible = kind.Value == KeyActionKind.Shortcut;
            text.Visible = kind.Value == KeyActionKind.Text;
            target.Visible = browse.Visible = kind.Value == KeyActionKind.Launch;
        }

        void Save()
        {
            _bindings[key] = new KeyAction { Kind = kind.Value, Shortcut = shortcut.Text, Text = text.Text, Target = target.Text };
            _service.SaveBindings(_bindings);
        }

        kind.ValueChanged += (_, _) =>
        {
            Show();
            Save();
        };
        shortcut.TextChanged += (_, _) => Save();
        text.TextChanged += (_, _) => Save();
        target.TextChanged += (_, _) => Save();
        browse.Click += (_, _) =>
        {
            using var dialog = new OpenFileDialog { Title = $"Open with {SpecialKeys.DisplayName(key)}", Filter = "Programs|*.exe;*.lnk;*.bat;*.cmd|All files|*.*" };
            if (dialog.ShowDialog(FindForm()) == DialogResult.OK)
            {
                target.Text = dialog.FileName;
            }
        };

        Show();
        return row;
    }
}

/// <summary>A box that records the shortcut you press instead of letting you type.</summary>
internal sealed class ShortcutBox : TextBox
{
    public ShortcutBox()
    {
        ReadOnly = true;
        ShortcutsEnabled = false;
        Cursor = Cursors.Hand;
    }

    protected override bool IsInputKey(Keys keyData) => true; // capture Tab, arrows, Enter, etc.

    protected override void OnKeyDown(KeyEventArgs e)
    {
        e.SuppressKeyPress = true;
        e.Handled = true;
        var vk = (int)e.KeyCode;
        if (vk is 0x10 or 0x11 or 0x12 or 0x5B or 0x5C or 0xA0 or 0xA1 or 0xA2 or 0xA3 or 0xA4 or 0xA5)
        {
            return; // wait for the non-modifier key
        }

        var vks = new List<int>();
        if (e.Control)
        {
            vks.Add(0x11);
        }

        if (e.Shift)
        {
            vks.Add(0x10);
        }

        if (e.Alt)
        {
            vks.Add(0x12);
        }

        if ((GetKeyState(0x5B) & 0x8000) != 0 || (GetKeyState(0x5C) & 0x8000) != 0)
        {
            vks.Add(0x5B);
        }

        vks.Add(vk);
        var text = Shortcut.Format(vks);
        if (Shortcut.TryParse(text) is not null)
        {
            Text = text;
        }
    }

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern short GetKeyState(int vk);
}
