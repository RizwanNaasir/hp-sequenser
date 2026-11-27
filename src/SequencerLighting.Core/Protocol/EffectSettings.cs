namespace SequencerLighting.Core.Protocol;

/// <summary>
/// One animated effect. Either <see cref="Colors"/> (1-4 custom colours) or <see cref="Theme"/> is used:
/// when <see cref="Colors"/> is empty the theme drives the colours.
/// </summary>
public sealed record EffectSettings
{
    public const int MaxColors = 4;

    public Effect Effect { get; init; } = Effect.Wave;

    public IReadOnlyList<Rgb> Colors { get; init; } = [];

    public Theme Theme { get; init; } = Theme.Rainbow;

    public Speed Speed { get; init; } = Speed.Medium;

    public RippleSize Size { get; init; } = RippleSize.Medium;

    public Direction Direction { get; init; } = Direction.LeftToRight;

    /// <summary>
    /// A copy that the keyboard will accept: an unsupported theme (see <see cref="EffectInfo.SupportsTheme"/>)
    /// is replaced by the effect's default theme.
    /// </summary>
    public EffectSettings Normalized() =>
        EffectInfo.SupportsTheme(Effect, Theme) ? this : this with { Theme = EffectInfo.DefaultTheme(Effect) };

    /// <summary>The 22-byte effect block that follows the packet header.</summary>
    public byte[] ToDataBlock()
    {
        if (!EffectInfo.SupportsTheme(Effect, Theme))
        {
            return Normalized().ToDataBlock();
        }

        if (Colors.Count > MaxColors)
        {
            throw new ArgumentException($"At most {MaxColors} custom colours are supported.");
        }

        var d = new byte[22];
        d[0] = 0; // assign colours to all keys
        if (Colors.Count == 0)
        {
            d[1] = (byte)Theme;
            d[2] = 4; // preset
        }
        else
        {
            d[1] = (byte)(Colors.Count > 1 ? 1 : 0);
            d[2] = (byte)(Colors.Count - 1);
            for (var i = 0; i < Colors.Count; i++)
            {
                var o = 6 + (i * 3); // slots 1..4; slot 0 (offset 3) is unused
                d[o] = Colors[i].R;
                d[o + 1] = Colors[i].G;
                d[o + 2] = Colors[i].B;
            }
        }

        d[18] = (byte)Speed;
        d[19] = (byte)Size;
        d[20] = (byte)Direction;
        d[21] = (byte)Speed; // raindrop frequency follows speed, as in the Hub
        return d;
    }
}
