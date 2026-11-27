using SequencerLighting.Core;
using SequencerLighting.Core.Keys;

namespace SequencerLighting.Core.Tests;

public class KeyActionTests
{
    [Fact]
    public void Omen_key_defaults_to_home_and_p_keys_to_nothing()
    {
        var p = new LightingProfile();
        Assert.Equal(KeyActionKind.Shortcut, p.KeyBindings[SpecialKey.Omen].Kind);
        Assert.Equal("Home", p.KeyBindings[SpecialKey.Omen].Shortcut);
        Assert.Equal(KeyActionKind.None, p.KeyBindings[SpecialKey.P1].Kind);
        Assert.Equal(6, p.KeyBindings.Count);
    }

    [Theory]
    [InlineData("Home", new[] { 0x24 })]
    [InlineData("Ctrl+Shift+Esc", new[] { 0x11, 0x10, 0x1B })]
    [InlineData("win+d", new[] { 0x5B, 0x44 })]
    [InlineData("Alt+F4", new[] { 0x12, 0x73 })]
    [InlineData("Ctrl + 5", new[] { 0x11, 0x35 })]
    [InlineData("MediaPlayPause", new[] { 0xB3 })]
    public void Shortcut_parses_to_virtual_keys(string text, int[] vks)
    {
        Assert.Equal(vks, Shortcut.Parse(text));
    }

    [Theory]
    [InlineData("")]
    [InlineData("Ctrl+")]
    [InlineData("Ctrl+Nope")]
    [InlineData("Ctrl+Shift")]
    public void Invalid_shortcuts_are_rejected(string text)
    {
        Assert.Null(Shortcut.TryParse(text));
    }

    [Fact]
    public void Shortcut_formats_modifiers_first()
    {
        Assert.Equal("Ctrl+Shift+Home", Shortcut.Format([0x10, 0x24, 0x11]));
        Assert.Equal("Win+D", Shortcut.Format([0x5B, 0x44]));
    }

    [Fact]
    public void Shortcut_strokes_press_in_order_and_release_in_reverse()
    {
        var strokes = Shortcut.Strokes([0x11, 0x24]);
        Assert.Equal(
            [new KeyStroke(0x11, false, false), new KeyStroke(0x24, false, true), new KeyStroke(0x24, true, true), new KeyStroke(0x11, true, false)],
            strokes);
    }

    [Theory]
    [InlineData(0x24, true)] // Home
    [InlineData(0x23, true)] // End
    [InlineData(0x2E, true)] // Delete
    [InlineData(0x25, true)] // Left
    [InlineData(0x41, false)] // A
    [InlineData(0x11, false)] // Ctrl
    public void Navigation_keys_are_sent_as_extended_keys(int vk, bool extended)
    {
        Assert.Equal(extended, Shortcut.IsExtended(vk));
    }

    [Fact]
    public void Bindings_round_trip_through_json()
    {
        var p = new LightingProfile();
        p.KeyBindings[SpecialKey.P1] = KeyAction.ForShortcut("Ctrl+Shift+Esc");
        p.KeyBindings[SpecialKey.P2] = KeyAction.ForText("hello");
        p.KeyBindings[SpecialKey.P3] = KeyAction.ForLaunch(@"C:\Windows\notepad.exe");

        var back = LightingProfile.FromJson(p.ToJson());

        Assert.Equal("Ctrl+Shift+Esc", back.KeyBindings[SpecialKey.P1].Shortcut);
        Assert.Equal("hello", back.KeyBindings[SpecialKey.P2].Text);
        Assert.Equal(KeyActionKind.Launch, back.KeyBindings[SpecialKey.P3].Kind);
        Assert.Equal("Home", back.KeyBindings[SpecialKey.Omen].Shortcut);
    }

    [Fact]
    public void Old_profiles_without_bindings_get_defaults()
    {
        var back = LightingProfile.FromJson("""{ "Mode": "Off" }""");
        Assert.Equal("Home", back.KeyBindings[SpecialKey.Omen].Shortcut);
        Assert.Equal(6, back.KeyBindings.Count);
    }
}
