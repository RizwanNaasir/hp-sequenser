namespace SequencerLighting.Core.Protocol;

/// <summary>Animated effects supported by the keyboard firmware. Values are the wire ids.</summary>
public enum Effect : byte
{
    ColorCycle = 1,
    Starlight = 2,
    Breathing = 3,
    Ghosting = 4,
    Ripple = 5,
    Wave = 6,
    LineStreak = 7,
    Raindrop = 8,
}

/// <summary>Built-in colour themes. Values are the wire "show mode" ids.</summary>
public enum Theme : byte
{
    Volcano = 2,
    Jungle = 3,
    Ocean = 4,
    Rainbow = 5,
}

public enum Speed : byte
{
    Slow = 0,
    Medium = 1,
    Fast = 2,
}

public enum RippleSize : byte
{
    Small = 0,
    Medium = 1,
    Big = 2,
}

public enum Direction : byte
{
    Inward = 0,
    Outward = 1,
    RightToLeft = 2,
    LeftToRight = 3,
    Up = 4,
    Down = 5,
}

public static class EffectInfo
{
    public static string DisplayName(Effect effect) => effect switch
    {
        Effect.ColorCycle => "Color Cycle",
        Effect.LineStreak => "Line Streak",
        _ => effect.ToString(),
    };

    public static bool UsesDirection(Effect effect) => effect == Effect.Wave;

    public static bool UsesSize(Effect effect) => effect == Effect.Ripple;

    /// <summary>
    /// Whether the keyboard accepts this theme for this effect. Measured on the device: Rainbow is
    /// rejected (ack <c>EC FA</c>, previous effect stays on) for everything except Color Cycle and Wave.
    /// </summary>
    public static bool SupportsTheme(Effect effect, Theme theme) =>
        theme != Theme.Rainbow || effect is Effect.ColorCycle or Effect.Wave;

    /// <summary>The theme OMEN Gaming Hub uses for each effect by default (always supported).</summary>
    public static Theme DefaultTheme(Effect effect) => effect switch
    {
        Effect.ColorCycle or Effect.Wave => Theme.Rainbow,
        Effect.Starlight or Effect.Ripple => Theme.Ocean,
        Effect.Ghosting => Theme.Jungle,
        _ => Theme.Volcano,
    };
}
