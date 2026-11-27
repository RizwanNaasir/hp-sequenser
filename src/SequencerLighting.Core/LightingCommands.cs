using SequencerLighting.Core.Protocol;

namespace SequencerLighting.Core;

/// <summary>Turns a profile into the packet sequence the keyboard expects.</summary>
public static class LightingCommands
{
    public static IReadOnlyList<byte[]> For(LightingProfile profile) => profile.Mode switch
    {
        LightingMode.Off => [Packets.LightingOff()],
        LightingMode.Effect => [Packets.LightingOn(), Packets.Effect(profile.Effect)],
        LightingMode.Static =>
        [
            Packets.LightingOn(),
            Packets.UserModeOn(),
            Packets.AllKeysChangeable(true),
            .. Packets.StaticColors(profile.StaticLedColors()),
        ],
        _ => throw new ArgumentOutOfRangeException(nameof(profile), profile.Mode, "Unknown mode."),
    };
}
