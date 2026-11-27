namespace SequencerLighting.Core.Protocol;

public enum ReplyStatus
{
    Accepted,
    Rejected,

    /// <summary>The keyboard did not answer in time.</summary>
    NoReply,
}

/// <summary>
/// Reads the keyboard's answer to a command. Each command gets an input report on the same
/// interface: [report id, cmd, index, len, 0, 0xEC, status], status 0xAC = accepted, else rejected.
/// </summary>
public static class Reply
{
    private const byte AckMarker = 0xEC;
    private const byte AckOk = 0xAC;

    /// <summary>
    /// The status this input report gives for <paramref name="sent"/>, or null if the report is not
    /// an answer to that command (other traffic on the interface).
    /// </summary>
    public static ReplyStatus? Classify(byte[] sent, byte[] report)
    {
        if (report.Length < 7 || report[5] != AckMarker || report[1] != sent[0] || report[2] != sent[1])
        {
            return null;
        }

        return report[6] == AckOk ? ReplyStatus.Accepted : ReplyStatus.Rejected;
    }

    /// <summary>A short, human-readable name for a command packet.</summary>
    public static string Describe(byte[] packet) => packet[0] switch
    {
        0x09 => "lighting on",
        0x03 when packet[4..26].All(b => b == 0) => "lighting off",
        0x03 when Enum.IsDefined((Effect)packet[1]) => $"effect {EffectInfo.DisplayName((Effect)packet[1])}",
        0x04 when packet[1] == 0 => "custom-colour mode",
        0x04 => "key mask",
        0x05 or 0x06 or 0x07 => "key colours",
        _ => $"command 0x{packet[0]:X2}",
    };
}
