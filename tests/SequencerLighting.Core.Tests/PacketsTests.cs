using SequencerLighting.Core;
using SequencerLighting.Core.Layout;
using SequencerLighting.Core.Protocol;

namespace SequencerLighting.Core.Tests;

public class PacketsTests
{
    [Fact]
    public void LightingOn_matches_hub_command()
    {
        var p = Packets.LightingOn();
        Assert.Equal(64, p.Length);
        Assert.Equal(new byte[] { 0x09, 0x00, 0x01, 0x00, 0xFF }, p[..5]);
        Assert.All(p[5..], b => Assert.Equal(0, b));
    }

    [Fact]
    public void LightingOff_is_effect_one_with_empty_data()
    {
        var p = Packets.LightingOff();
        Assert.Equal(new byte[] { 0x03, 0x01, 22, 0x00 }, p[..4]);
        Assert.All(p[4..], b => Assert.Equal(0, b));
    }

    [Fact]
    public void UserModeOn_sends_fc_ea()
    {
        Assert.Equal(new byte[] { 0x04, 0x00, 0x02, 0x00, 0xFC, 0xEA }, Packets.UserModeOn()[..6]);
    }

    [Fact]
    public void AllKeysChangeable_uses_zero_mask_and_ff_to_lock()
    {
        var on = Packets.AllKeysChangeable(true);
        var off = Packets.AllKeysChangeable(false);
        Assert.Equal(new byte[] { 0x04, 0x01, 18, 0x00 }, on[..4]);
        Assert.All(on[4..22], b => Assert.Equal(0x00, b));
        Assert.All(off[4..22], b => Assert.Equal(0xFF, b));
        Assert.Equal(0, off[22]);
    }

    [Fact]
    public void Effect_with_single_colour_uses_slot_one()
    {
        var s = new EffectSettings
        {
            Effect = Effect.Breathing,
            Colors = [new Rgb(0x11, 0x22, 0x33)],
            Speed = Speed.Fast,
        };
        var p = Packets.Effect(s);

        Assert.Equal(new byte[] { 0x03, 0x03, 22, 0x00 }, p[..4]);
        Assert.Equal(0, p[4]); // all keys
        Assert.Equal(0, p[5]); // single colour
        Assert.Equal(0, p[6]); // one colour
        Assert.Equal(new byte[] { 0, 0, 0 }, p[7..10]); // slot 0 unused
        Assert.Equal(new byte[] { 0x11, 0x22, 0x33 }, p[10..13]);
        Assert.Equal(2, p[22]); // speed
        Assert.Equal(2, p[25]); // raindrop frequency follows speed
    }

    [Fact]
    public void Effect_with_theme_sets_preset_count()
    {
        var p = Packets.Effect(new EffectSettings { Effect = Effect.Wave, Theme = Theme.Ocean, Direction = Direction.Up });
        Assert.Equal(6, p[1]);
        Assert.Equal((byte)Theme.Ocean, p[5]);
        Assert.Equal(4, p[6]);
        Assert.Equal((byte)Direction.Up, p[24]);
    }

    [Fact]
    public void Effect_with_four_colours_fills_slots_one_to_four()
    {
        Rgb[] colors = [new(1, 2, 3), new(4, 5, 6), new(7, 8, 9), new(10, 11, 12)];
        var p = Packets.Effect(new EffectSettings { Effect = Effect.ColorCycle, Colors = colors });
        Assert.Equal(1, p[5]); // multi colour
        Assert.Equal(3, p[6]); // four colours
        Assert.Equal(Enumerable.Range(1, 12).Select(i => (byte)i).ToArray(), p[10..22]);
    }

    [Fact]
    public void Effect_rejects_more_than_four_colours()
    {
        var s = new EffectSettings { Colors = Enumerable.Repeat(Rgb.White, 5).ToArray() };
        Assert.Throws<ArgumentException>(() => Packets.Effect(s));
    }

    // Measured on the keyboard: Rainbow is rejected (ack EC FA) for every effect except Color Cycle and Wave.
    [Theory]
    [InlineData(Effect.ColorCycle, true)]
    [InlineData(Effect.Wave, true)]
    [InlineData(Effect.Starlight, false)]
    [InlineData(Effect.Breathing, false)]
    [InlineData(Effect.Ghosting, false)]
    [InlineData(Effect.Ripple, false)]
    [InlineData(Effect.LineStreak, false)]
    [InlineData(Effect.Raindrop, false)]
    public void Rainbow_is_only_supported_by_color_cycle_and_wave(Effect effect, bool supported)
    {
        Assert.Equal(supported, EffectInfo.SupportsTheme(effect, Theme.Rainbow));
        Assert.True(EffectInfo.SupportsTheme(effect, Theme.Volcano));
    }

    [Fact]
    public void Effect_packet_never_carries_a_rejected_theme()
    {
        var p = Packets.Effect(new EffectSettings { Effect = Effect.Breathing, Theme = Theme.Rainbow });
        Assert.NotEqual((byte)Theme.Rainbow, p[5]);
        Assert.True(EffectInfo.SupportsTheme(Effect.Breathing, (Theme)p[5]));
    }

    [Fact]
    public void Normalized_keeps_supported_theme_and_custom_colours()
    {
        var wave = new EffectSettings { Effect = Effect.Wave, Theme = Theme.Rainbow };
        Assert.Equal(Theme.Rainbow, wave.Normalized().Theme);

        var custom = new EffectSettings { Effect = Effect.Starlight, Theme = Theme.Rainbow, Colors = [Rgb.White] };
        Assert.Equal(new byte[] { 255, 255, 255 }, Packets.Effect(custom)[10..13]);
    }

    [Fact]
    public void StaticColors_pages_channels_into_nine_packets()
    {
        var leds = Enumerable.Range(0, 144).Select(i => new Rgb((byte)i, (byte)(i + 1), (byte)(i + 2))).ToArray();
        var packets = Packets.StaticColors(leds);

        Assert.Equal(9, packets.Count);
        byte[] cmds = [5, 5, 5, 6, 6, 6, 7, 7, 7];
        byte[] lens = [60, 60, 24, 60, 60, 24, 60, 60, 24];
        for (var i = 0; i < 9; i++)
        {
            Assert.Equal(cmds[i], packets[i][0]);
            Assert.Equal((byte)(i % 3), packets[i][1]);
            Assert.Equal(lens[i], packets[i][2]);
        }

        Assert.Equal(0, packets[0][4]); // red, slot 0
        Assert.Equal(60, packets[1][4]); // red, slot 60
        Assert.Equal(143, packets[2][4 + 23]); // red, slot 143
        Assert.Equal(121, packets[5][4]); // green, slot 120
        Assert.Equal(2, packets[6][4]); // blue, slot 0
    }

    [Fact]
    public void ToReport_prepends_report_id()
    {
        var report = Packets.ToReport(Packets.LightingOn());
        Assert.Equal(65, report.Length);
        Assert.Equal(0x01, report[0]);
        Assert.Equal(0x09, report[1]);
    }

    [Fact]
    public void Layout_has_unique_slots_and_known_keys()
    {
        Assert.Equal(142, SequencerLayout.Slots.Count);
        Assert.Equal(SequencerLayout.Slots.Count, SequencerLayout.Slots.Select(s => s.Slot).Distinct().Count());
        Assert.Contains(SequencerLayout.Keys, k => k.Id == "W" && k.Slot == 34);
        Assert.Contains(SequencerLayout.Keys, k => k.Id == "P5" && k.Slot == 122);
        Assert.Equal(new[] { 125, 126, 127 }, SequencerLayout.SlotsFor("Pad0"));
        Assert.Equal(SequencerLayout.Keys.Count, SequencerLayout.Keys.Select(k => k.Id).Distinct().Count());
    }

    [Fact]
    public void Static_profile_colours_fillers_with_their_key()
    {
        var profile = new LightingProfile { StaticFill = Rgb.Black };
        profile.StaticKeys["Pad0"] = new Rgb(9, 9, 9);
        var leds = profile.StaticLedColors();
        Assert.Equal(new Rgb(9, 9, 9), leds[126]);
        Assert.Equal(Rgb.Black, leds[143]);
    }

    [Fact]
    public void Templates_only_reference_real_keys()
    {
        var ids = SequencerLayout.Keys.Select(k => k.Id).ToHashSet(StringComparer.OrdinalIgnoreCase);
        foreach (var t in StaticTemplates.All)
        {
            Assert.All(t.HighlightKeys, k => Assert.Contains(k, ids));
        }
    }

    [Fact]
    public void Profile_round_trips_through_json()
    {
        var p = new LightingProfile
        {
            Mode = LightingMode.Static,
            Effect = new EffectSettings { Effect = Effect.Ripple, Colors = [new Rgb(1, 2, 3)], Size = RippleSize.Big },
            StaticFill = new Rgb(4, 5, 6),
        };
        p.StaticKeys["w"] = new Rgb(7, 8, 9);

        var back = LightingProfile.FromJson(p.ToJson());

        Assert.Equal(LightingMode.Static, back.Mode);
        Assert.Equal(Effect.Ripple, back.Effect.Effect);
        Assert.Equal(RippleSize.Big, back.Effect.Size);
        Assert.Equal(new Rgb(1, 2, 3), Assert.Single(back.Effect.Colors));
        Assert.Equal(new Rgb(7, 8, 9), back.StaticKeys["W"]);
        Assert.Equal(new Rgb(4, 5, 6), back.StaticFill);
    }

    [Fact]
    public void Commands_for_static_mode_start_with_on_and_user_mode()
    {
        var cmds = LightingCommands.For(new LightingProfile { Mode = LightingMode.Static });
        Assert.Equal(12, cmds.Count);
        Assert.Equal(0x09, cmds[0][0]);
        Assert.Equal(0x04, cmds[1][0]);
        Assert.Equal(0x04, cmds[2][0]);
        Assert.Equal(0x05, cmds[3][0]);
    }
}
