using SequencerLighting.Core.Protocol;

namespace SequencerLighting.Core.Layout;

/// <summary>A two-zone static preset: highlighted keys in one colour, everything else in another.</summary>
public sealed record StaticTemplate(string Name, IReadOnlyList<string> HighlightKeys, Rgb Highlight, Rgb Rest);

/// <summary>The static presets offered by OMEN Gaming Hub for the Sequencer.</summary>
public static class StaticTemplates
{
    public static IReadOnlyList<StaticTemplate> All { get; } =
    [
        new("WASD", ["W", "A", "S", "D"], Rgb.FromHex("#F9350F"), Rgb.FromHex("#0F36FA")),
        new("FPS", ["W", "A", "S", "D", "R", "ShiftL", "CtrlL"], Rgb.FromHex("#F9350F"), Rgb.FromHex("#0FFA36")),
        new("MOBA", ["Q", "W", "E", "R", "1", "2", "3", "4", "5", "6"], Rgb.FromHex("#FAFA0F"), Rgb.FromHex("#BF0FFA")),
        new("MMO", ["1", "2", "3", "4", "5", "6", "W", "A", "S", "D", "ShiftL", "CtrlL"], Rgb.FromHex("#0FD3FA"), Rgb.FromHex("#FFA338")),
        new("P1-P5", ["P1", "P2", "P3", "P4", "P5"], Rgb.FromHex("#FFFFFF"), Rgb.FromHex("#FF0000")),
    ];

    /// <summary>Per-key colours (by key id) for a template.</summary>
    public static Dictionary<string, Rgb> Apply(StaticTemplate template)
    {
        var highlight = new HashSet<string>(template.HighlightKeys, StringComparer.OrdinalIgnoreCase);
        return SequencerLayout.Keys.ToDictionary(
            k => k.Id,
            k => highlight.Contains(k.Id) ? template.Highlight : template.Rest,
            StringComparer.OrdinalIgnoreCase);
    }
}
