using SequencerLighting.Core.Protocol;

namespace SequencerLighting.Core.Tests;

public class ReplyTests
{
    // Input reports as captured from the keyboard: report id, then cmd, index, len, 0, EC, AC|FA.
    private static byte[] Report(params byte[] head)
    {
        var r = new byte[65];
        head.CopyTo(r, 0);
        return r;
    }

    [Fact]
    public void Accepted_reply_for_the_same_command()
    {
        var sent = Packets.Effect(new EffectSettings { Effect = Effect.Starlight, Colors = [Rgb.White] });
        Assert.Equal(ReplyStatus.Accepted, Reply.Classify(sent, Report(0x00, 0x03, 0x02, 0x02, 0x00, 0xEC, 0xAC)));
    }

    [Fact]
    public void Rejected_reply_is_ec_fa()
    {
        var sent = Packets.Effect(new EffectSettings { Effect = Effect.Breathing, Colors = [Rgb.White] });
        Assert.Equal(ReplyStatus.Rejected, Reply.Classify(sent, Report(0x00, 0x03, 0x03, 0x02, 0x00, 0xEC, 0xFA)));
    }

    [Fact]
    public void Reply_for_another_command_or_index_is_ignored()
    {
        var sent = Packets.Effect(new EffectSettings { Effect = Effect.Starlight, Colors = [Rgb.White] });
        Assert.Null(Reply.Classify(sent, Report(0x00, 0x09, 0x00, 0x02, 0x00, 0xEC, 0xAC)));
        Assert.Null(Reply.Classify(sent, Report(0x00, 0x03, 0x03, 0x02, 0x00, 0xEC, 0xAC)));
    }

    [Fact]
    public void Non_ack_report_is_ignored()
    {
        Assert.Null(Reply.Classify(Packets.LightingOn(), Report(0x00, 0x09, 0x00, 0x02, 0x00, 0x00, 0x00)));
        Assert.Null(Reply.Classify(Packets.LightingOn(), new byte[3]));
    }

    [Fact]
    public void Unknown_status_byte_counts_as_rejected()
    {
        Assert.Equal(ReplyStatus.Rejected, Reply.Classify(Packets.LightingOn(), Report(0x00, 0x09, 0x00, 0x02, 0x00, 0xEC, 0x01)));
    }

    [Fact]
    public void Describe_names_effect_packets()
    {
        var sent = Packets.Effect(new EffectSettings { Effect = Effect.LineStreak, Colors = [Rgb.White] });
        Assert.Equal("effect Line Streak", Reply.Describe(sent));
        Assert.Equal("lighting on", Reply.Describe(Packets.LightingOn()));
        Assert.Equal("key colours", Reply.Describe(Packets.StaticColors(new Rgb[144])[0]));
    }
}
