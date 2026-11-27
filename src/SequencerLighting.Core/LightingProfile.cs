using System.Text.Json;
using System.Text.Json.Serialization;
using SequencerLighting.Core.Layout;
using SequencerLighting.Core.Protocol;

namespace SequencerLighting.Core;

public enum LightingMode
{
    Effect,
    Static,
    Off,
}

/// <summary>Everything the panel can set, saved between runs.</summary>
public sealed class LightingProfile
{
    public LightingMode Mode { get; set; } = LightingMode.Effect;

    public EffectSettings Effect { get; set; } = new();

    /// <summary>Per-key colours for static mode, by key id. Keys not listed use <see cref="StaticFill"/>.</summary>
    public Dictionary<string, Rgb> StaticKeys { get; set; } = new(StringComparer.OrdinalIgnoreCase);

    public Rgb StaticFill { get; set; } = Rgb.White;

    /// <summary>The 144 LED colours for static mode, filler slots included.</summary>
    public Rgb[] StaticLedColors()
    {
        var leds = new Rgb[Packets.LedCount];
        foreach (var slot in SequencerLayout.Slots)
        {
            leds[slot.Slot] = StaticKeys.TryGetValue(slot.Id, out var c) ? c : StaticFill;
        }

        return leds;
    }

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter(), new RgbJsonConverter() },
    };

    public string ToJson() => JsonSerializer.Serialize(this, JsonOptions);

    public static LightingProfile FromJson(string json)
    {
        var p = JsonSerializer.Deserialize<LightingProfile>(json, JsonOptions) ?? new LightingProfile();
        p.StaticKeys = new Dictionary<string, Rgb>(p.StaticKeys, StringComparer.OrdinalIgnoreCase);
        return p;
    }

    private sealed class RgbJsonConverter : JsonConverter<Rgb>
    {
        public override Rgb Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
            Rgb.FromHex(reader.GetString() ?? "#000000");

        public override void Write(Utf8JsonWriter writer, Rgb value, JsonSerializerOptions options) =>
            writer.WriteStringValue(value.ToHex());
    }
}
