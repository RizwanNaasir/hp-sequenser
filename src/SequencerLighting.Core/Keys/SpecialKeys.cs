namespace SequencerLighting.Core.Keys;

/// <summary>Keys that the keyboard reports as F24 plus an event code instead of a normal key.</summary>
public enum SpecialKey
{
    P1,
    P2,
    P3,
    P4,
    P5,

    /// <summary>The OMEN key in the Home position; the Hub uses it to open itself.</summary>
    Omen,
}

public static class SpecialKeys
{
    /// <summary>Windows virtual-key code the keyboard sends for every special key.</summary>
    public const int VkF24 = 0x87;

    /// <summary>Event codes from the Hub's WoodstockHelper: 16-20 = P1-P5, 32 = OMEN key.</summary>
    public static SpecialKey? FromEventCode(byte code) => code switch
    {
        16 => SpecialKey.P1,
        17 => SpecialKey.P2,
        18 => SpecialKey.P3,
        19 => SpecialKey.P4,
        20 => SpecialKey.P5,
        32 => SpecialKey.Omen,
        _ => null,
    };

    /// <summary>Reads the event code from the reply to <c>Packets.Query(QueryKeyEvent)</c>.</summary>
    public static SpecialKey? FromQueryReply(byte[] reply) => reply.Length > 4 ? FromEventCode(reply[4]) : null;

    public static string DisplayName(SpecialKey key) => key == SpecialKey.Omen ? "OMEN key" : key.ToString();
}
