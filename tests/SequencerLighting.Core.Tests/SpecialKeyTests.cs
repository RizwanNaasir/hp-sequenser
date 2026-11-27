using SequencerLighting.Core.Keys;
using SequencerLighting.Core.Protocol;

namespace SequencerLighting.Core.Tests;

public class SpecialKeyTests
{
    [Fact]
    public void Query_packets_match_the_hub()
    {
        Assert.Equal(new byte[] { 0x80, 0x04, 0x00, 0x00 }, Packets.Query(Packets.QueryKeyEvent)[..4]);
        Assert.Equal(new byte[] { 0x80, 0x01, 0x00, 0x00 }, Packets.Query(Packets.QueryDeviceInfo)[..4]);
    }

    [Fact]
    public void Clear_key_event_matches_the_hub()
    {
        Assert.Equal(new byte[] { 0x01, 0x04, 0x01, 0x00, 0xFF }, Packets.ClearKeyEvent()[..5]);
    }

    [Theory]
    [InlineData(16, SpecialKey.P1)]
    [InlineData(17, SpecialKey.P2)]
    [InlineData(18, SpecialKey.P3)]
    [InlineData(19, SpecialKey.P4)]
    [InlineData(20, SpecialKey.P5)]
    [InlineData(32, SpecialKey.Omen)]
    public void Event_codes_map_to_keys(byte code, SpecialKey key)
    {
        Assert.Equal(key, SpecialKeys.FromEventCode(code));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(15)]
    [InlineData(21)]
    [InlineData(0xFF)]
    public void Unknown_event_codes_are_null(byte code)
    {
        Assert.Null(SpecialKeys.FromEventCode(code));
    }

    [Fact]
    public void Event_code_is_read_from_reply_byte_four()
    {
        var reply = new byte[64];
        reply[0] = 0x80;
        reply[1] = 0x04;
        reply[4] = 18;
        Assert.Equal(SpecialKey.P3, SpecialKeys.FromQueryReply(reply));
    }
}
