namespace SequencerLighting.Core.Protocol;

/// <summary>Builds the 64-byte command packets understood by the Sequencer. See docs/protocol.md.</summary>
public static class Packets
{
    public const int PacketSize = 64;
    public const int LedCount = 144;
    public const byte ReportId = 0x01;

    private const byte CmdEffect = 0x03;
    private const byte CmdMode = 0x04;
    private const byte CmdRed = 0x05;
    private const byte CmdGreen = 0x06;
    private const byte CmdBlue = 0x07;
    private const byte CmdPower = 0x09;
    private const byte CmdClearEvent = 0x01;
    private const byte CmdQuery = 0x80;

    public static byte[] LightingOn()
    {
        var p = Header(CmdPower, 0, 1);
        p[4] = 0xFF;
        return p;
    }

    /// <summary>The Hub turns lighting off by sending effect 1 with an all-zero data block.</summary>
    public static byte[] LightingOff() => Header(CmdEffect, 1, 22);

    public static byte[] Effect(EffectSettings settings)
    {
        var p = Header(CmdEffect, (byte)settings.Effect, 22);
        settings.ToDataBlock().CopyTo(p, 4);
        return p;
    }

    public static byte[] UserModeOn()
    {
        var p = Header(CmdMode, 0, 2);
        p[4] = 0xFC;
        p[5] = 0xEA;
        return p;
    }

    /// <summary>Marks every key as changeable (<paramref name="changeable"/>) or locked.</summary>
    public static byte[] AllKeysChangeable(bool changeable)
    {
        var p = Header(CmdMode, 1, 18);
        if (!changeable)
        {
            Array.Fill(p, (byte)0xFF, 4, 18);
        }

        return p;
    }

    /// <summary>Asks the keyboard for state. Index 1 = device info (byte 11 is the effect), 4 = last special-key code.</summary>
    public static byte[] Query(byte index) => Header(CmdQuery, index, 0);

    /// <summary>Clears the special-key (F24) event so the keyboard can report the next one.</summary>
    public static byte[] ClearKeyEvent()
    {
        var p = Header(CmdClearEvent, QueryKeyEvent, 1);
        p[4] = 0xFF;
        return p;
    }

    public const byte QueryDeviceInfo = 1;
    public const byte QueryKeyEvent = 4;

    /// <summary>The nine per-key colour packets (red, green, blue x three pages) for 144 LED slots.</summary>
    public static IReadOnlyList<byte[]> StaticColors(IReadOnlyList<Rgb> leds)
    {
        if (leds.Count != LedCount)
        {
            throw new ArgumentException($"Expected {LedCount} LED colours, got {leds.Count}.");
        }

        var packets = new List<byte[]>(9);
        foreach (var (cmd, channel) in new (byte, Func<Rgb, byte>)[]
                 {
                     (CmdRed, c => c.R), (CmdGreen, c => c.G), (CmdBlue, c => c.B),
                 })
        {
            for (byte page = 0; page < 3; page++)
            {
                var start = page * 60;
                var count = page == 2 ? 24 : 60;
                var p = Header(cmd, page, (byte)count);
                for (var i = 0; i < count; i++)
                {
                    p[4 + i] = channel(leds[start + i]);
                }

                packets.Add(p);
            }
        }

        return packets;
    }

    /// <summary>Wraps a packet into the 65-byte HID output report.</summary>
    public static byte[] ToReport(byte[] packet)
    {
        if (packet.Length != PacketSize)
        {
            throw new ArgumentException($"Packet must be {PacketSize} bytes.");
        }

        var report = new byte[PacketSize + 1];
        report[0] = ReportId;
        packet.CopyTo(report, 1);
        return report;
    }

    private static byte[] Header(byte command, byte index, byte length)
    {
        var p = new byte[PacketSize];
        p[0] = command;
        p[1] = index;
        p[2] = length;
        return p;
    }
}
