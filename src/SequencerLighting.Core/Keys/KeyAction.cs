namespace SequencerLighting.Core.Keys;

public enum KeyActionKind
{
    None,

    /// <summary>Press a key or shortcut, e.g. "Home" or "Ctrl+Shift+Esc".</summary>
    Shortcut,

    /// <summary>Type a piece of text.</summary>
    Text,

    /// <summary>Open a program, file or URL.</summary>
    Launch,
}

/// <summary>What a special key does when pressed.</summary>
public sealed record KeyAction
{
    public static readonly KeyAction None = new();

    public KeyActionKind Kind { get; init; } = KeyActionKind.None;

    public string Shortcut { get; init; } = string.Empty;

    public string Text { get; init; } = string.Empty;

    public string Target { get; init; } = string.Empty;

    public static KeyAction ForShortcut(string shortcut) => new() { Kind = KeyActionKind.Shortcut, Shortcut = shortcut };

    public static KeyAction ForText(string text) => new() { Kind = KeyActionKind.Text, Text = text };

    public static KeyAction ForLaunch(string target) => new() { Kind = KeyActionKind.Launch, Target = target };

    /// <summary>The bindings used before the user changes anything: the OMEN key acts as Home again.</summary>
    public static Dictionary<SpecialKey, KeyAction> Defaults() =>
        Enum.GetValues<SpecialKey>().ToDictionary(k => k, k => k == SpecialKey.Omen ? ForShortcut("Home") : None);
}

/// <summary>One key going down or up, for injection with SendInput.</summary>
public readonly record struct KeyStroke(int Vk, bool Up, bool Extended);

/// <summary>Parses and formats shortcuts such as "Ctrl+Shift+Home" (Windows virtual-key codes).</summary>
public static class Shortcut
{
    private const int Ctrl = 0x11;
    private const int ShiftKey = 0x10;
    private const int Alt = 0x12;
    private const int Win = 0x5B;

    private static readonly int[] ModifierOrder = [Ctrl, ShiftKey, Alt, Win];

    private static readonly Dictionary<string, int> Names = BuildNames();

    private static readonly Dictionary<int, string> Display = Names
        .GroupBy(kv => kv.Value)
        .ToDictionary(g => g.Key, g => g.First().Key);

    private static readonly HashSet<int> ExtendedKeys =
    [
        0x21, 0x22, 0x23, 0x24, // PageUp, PageDown, End, Home
        0x25, 0x26, 0x27, 0x28, // arrows
        0x2D, 0x2E, // Insert, Delete
        0x2C, // PrintScreen
        0x5B, 0x5C, 0x5D, // Win, RWin, Apps
        0x6F, 0x90, // numpad divide, NumLock
    ];

    public static bool IsModifier(int vk) => vk is Ctrl or ShiftKey or Alt or Win;

    /// <summary>Keys that need the extended flag so Windows doesn't read them as numpad keys.</summary>
    public static bool IsExtended(int vk) => ExtendedKeys.Contains(vk);

    public static int[] Parse(string text) =>
        TryParse(text) ?? throw new FormatException($"'{text}' is not a valid shortcut.");

    /// <summary>Virtual-key codes in typed order, or null if the text isn't modifiers plus exactly one key.</summary>
    public static int[]? TryParse(string text)
    {
        var parts = text.Split('+').Select(p => p.Trim()).ToArray();
        if (parts.Length == 0 || parts.Any(p => p.Length == 0))
        {
            return null;
        }

        var vks = new List<int>();
        foreach (var part in parts)
        {
            if (!Names.TryGetValue(part, out var vk) || vks.Contains(vk))
            {
                return null;
            }

            vks.Add(vk);
        }

        return vks.Count(v => !IsModifier(v)) == 1 ? vks.ToArray() : null;
    }

    /// <summary>Canonical text: modifiers in Ctrl, Shift, Alt, Win order, then the key.</summary>
    public static string Format(IEnumerable<int> vks)
    {
        var set = vks.Distinct().ToList();
        var ordered = ModifierOrder.Where(set.Contains).Concat(set.Where(v => !IsModifier(v)));
        return string.Join("+", ordered.Select(NameOf));
    }

    public static string NameOf(int vk) => Display.TryGetValue(vk, out var name) ? name : $"0x{vk:X2}";

    /// <summary>Press every key in order, then release in reverse order.</summary>
    public static IReadOnlyList<KeyStroke> Strokes(IReadOnlyList<int> vks) =>
        vks.Select(v => new KeyStroke(v, false, IsExtended(v)))
            .Concat(vks.Reverse().Select(v => new KeyStroke(v, true, IsExtended(v))))
            .ToList();

    private static Dictionary<string, int> BuildNames()
    {
        // First name for each code is the display name.
        var d = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase)
        {
            ["Ctrl"] = Ctrl, ["Control"] = Ctrl,
            ["Shift"] = ShiftKey,
            ["Alt"] = Alt,
            ["Win"] = Win, ["Windows"] = Win,
            ["Home"] = 0x24, ["End"] = 0x23, ["PageUp"] = 0x21, ["PgUp"] = 0x21, ["PageDown"] = 0x22, ["PgDn"] = 0x22,
            ["Insert"] = 0x2D, ["Ins"] = 0x2D, ["Delete"] = 0x2E, ["Del"] = 0x2E,
            ["Left"] = 0x25, ["Up"] = 0x26, ["Right"] = 0x27, ["Down"] = 0x28,
            ["Esc"] = 0x1B, ["Escape"] = 0x1B, ["Enter"] = 0x0D, ["Return"] = 0x0D, ["Tab"] = 0x09, ["Space"] = 0x20,
            ["Backspace"] = 0x08, ["PrintScreen"] = 0x2C, ["PrtSc"] = 0x2C, ["Pause"] = 0x13, ["Apps"] = 0x5D, ["Menu"] = 0x5D,
            ["CapsLock"] = 0x14, ["NumLock"] = 0x90, ["ScrollLock"] = 0x91,
            ["MediaPlayPause"] = 0xB3, ["MediaNext"] = 0xB0, ["MediaPrevious"] = 0xB1, ["MediaStop"] = 0xB2,
            ["VolumeUp"] = 0xAF, ["VolumeDown"] = 0xAE, ["VolumeMute"] = 0xAD,
        };
        for (var c = 'A'; c <= 'Z'; c++)
        {
            d[c.ToString()] = c;
        }

        for (var n = 0; n <= 9; n++)
        {
            d[n.ToString()] = 0x30 + n;
        }

        for (var f = 1; f <= 24; f++)
        {
            d[$"F{f}"] = 0x70 + f - 1;
        }

        return d;
    }
}
